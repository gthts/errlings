using System;
using System.Collections.Generic;

namespace Errlings.Sim
{
    public enum Difficulty { Leicht, Mittel, Schwer }

    public sealed class MatchSettings
    {
        public MapSize Size = MapSize.Mittel;
        public Difficulty Difficulty = Difficulty.Mittel;
        public int Seed = 1;
        /// <summary>Errlinge je Volk zu Beginn.</summary>
        public int StartErrlings = 7;
        /// <summary>Tutorial: niemand wird müde, niemand lässt sich ablenken, niemand läuft davon.</summary>
        public bool Calm;
        /// <summary>Volle Lager zu Beginn (Tutorial): Dort soll niemand erst sparen müssen.</summary>
        public bool Stocked;
        /// <summary>
        /// Volk 0 beginnt am anderen Rathaus und trägt die andere Farbe: das Übungsdorf des zweiten Spielers.
        /// </summary>
        public bool OtherSide;
    }

    /// <summary>
    /// Die gesamte Spielwelt einer Partie. Kennt keine Engine: Darstellung liest den Zustand,
    /// Eingaben und Computergegner verändern ihn nur über <see cref="ICommand"/>.
    /// </summary>
    public sealed class Simulation
    {
        public const float Step = 0.1f;

        public readonly MatchSettings Settings;
        public readonly GameMap Map;
        public readonly Rng Rng;
        public readonly List<Errling> Errlings = new List<Errling>();
        public readonly List<Building> Buildings = new List<Building>();
        public readonly AnimalSystem Animals = new AnimalSystem();
        public readonly HareSystem Hares = new HareSystem();
        public readonly Cell[] Starts;
        public readonly Building[] Harbors = new Building[2];
        /// <summary>Meldungen seit dem letzten Abholen.</summary>
        public readonly Queue<SimEvent> Events = new Queue<SimEvent>();
        /// <summary>Beschwerden je Errling (für die Lupe), verfallen nach kurzer Zeit.</summary>
        private readonly Dictionary<int, (string text, float until)> _complaints = new Dictionary<int, (string, float)>();

        /// <summary>Nachwuchs beider Völker.</summary>
        public readonly PopulationSystem Population = new PopulationSystem();
        public float Time { get; private set; }
        public readonly List<RaidMark> Marks = new List<RaidMark>();
        private int _markIds;
        public RaidMark AddMark(int faction, Vec2 position)
        {
            var mark = new RaidMark(++_markIds, faction, position);
            Marks.Add(mark);
            return mark;
        }
        public void RemoveMark(RaidMark mark) { mark.Removed = true; Marks.Remove(mark); }
        private float _clock;
        /// <summary>Tageszeit in Spielstunden, 0 bis <see cref="DayCycle.Hours"/>.</summary>
        public float Hour => (_day / Balance.SecondsPerGameHour + _clock) % DayCycle.Hours;
        /// <summary>Der wievielte Tag läuft (der erste ist 1); ein neuer beginnt mit dem Morgen.</summary>
        public int Day => (int)((_day / Balance.SecondsPerGameHour + _clock) / DayCycle.Hours) + 1;
        /// <summary>Verstrichene Tageszeit; steht in ruhigen Partien (Tutorial), dort bleibt es hell.</summary>
        private float _day;
        /// <summary>Stellt die Uhr vor, ohne dass sonst Zeit vergeht (Tutorial).</summary>
        public void SkipTo(float hour) => _clock = (_clock + hour - Hour + DayCycle.Hours) % DayCycle.Hours;
        /// <summary>-1 solange die Partie läuft, sonst das siegreiche Volk.</summary>
        public int Winner { get; private set; } = -1;

        private readonly Pathfinder _paths;
        private readonly MoodSystem _mood = new MoodSystem();
        /// <summary>Einmal je Spielsekunde, in dieser Reihenfolge.</summary>
        private readonly ISimSystem[] _everySecond;
        private readonly ISimSystem _towers = new WatchtowerSystem();
        private float _accumulator, _secondTimer;
        private int _nextErrlingId = 1, _nextBuildingId = 1;

        public Simulation(MatchSettings settings)
        {
            Settings = settings;
            var generated = MapGenerator.Generate(settings.Size, settings.Seed);
            Map = generated.Map;
            Starts = generated.Starts;
            var harbors = generated.Harbors;
            if (settings.OtherSide)
            {
                Starts = new[] { Starts[1], Starts[0] };
                harbors = new[] { harbors[1], harbors[0] };
            }
            Rng = new Rng(settings.Seed * 31 + 5);
            _paths = new Pathfinder(Map);
            var rules = new System.Collections.Generic.List<ISimSystem>
                { new RaidSystem(), new StuckSystem(), Population, new PaySystem(), new SupplyWarningSystem() };
            rules.Add(new DefeatSystem());
            rules.Add(new PracticeStoreSystem());
            _everySecond = rules.ToArray();

            for (int f = 0; f < 2; f++)
            {
                var hall = AddBuilding(BuildingKind.TownHall, f, Starts[f], complete: true);
                hall.Stored.Add(Good.Log, settings.Stocked ? 16 : Balance.StartLogs);
                hall.Stored.Add(Good.Plank, settings.Stocked ? 4 : 0);
                hall.Stored.Add(Good.Stone, settings.Stocked ? 12 : Balance.StartStone);
                hall.Stored.Add(Good.Bread, settings.Stocked ? 24 : Balance.StartBread);
                Harbors[f] = AddBuilding(BuildingKind.Harbor, f, harbors[f], complete: true);
                for (int i = 0; i < settings.StartErrlings; i++)
                {
                    var p = hall.Door + new Vec2((i % 4) - 1.5f, -0.6f - (i / 4) * 0.8f);
                    AddErrling(f, Map.IsWalkable(p.ToCell()) ? p : hall.Door);
                }
            }
            Events.Clear();
        }

        /// <summary>Farbe eines Volks (0 blau, 1 rot); die Darstellung und die Texte richten sich danach.</summary>
        public int ColorOf(int faction) => Settings.OtherSide ? 1 - faction : faction;

        // ---- Takt -------------------------------------------------------------

        /// <summary>Rechnet in festen Schritten, unabhängig von der Bildrate.</summary>
        public void Advance(float seconds)
        {
            _accumulator += seconds;
            while (_accumulator >= Step)
            {
                _accumulator -= Step;
                Tick(Step);
            }
        }

        private void Tick(float dt)
        {
            if (Winner >= 0) return;
            Time += dt;
            if (!Settings.Calm) _day += dt;
            Animals.Tick(this, dt);
            GuardFields();
            Hares.Tick(this, dt);

            for (int i = 0; i < Errlings.Count; i++)
            {
                var e = Errlings[i];
                e.Moving = false;
                e.Working = false;
                e.InTower = false;
                if (e.Gone || e.HeldBy >= 0) continue;
                _mood.Tick(this, e, dt);
                if (e.Activity != null)
                {
                    var activity = e.Activity;
                    if (!activity.Tick(this, e, dt) && e.Activity == activity) EndActivity(e);
                }
                else
                {
                    var job = e.Job;
                    if (!job.Tick(this, e, dt) && e.Job == job) SetJob(e, new IdleJob());
                }
            }

            foreach (var b in Buildings) b.SinceHit += dt;
            _secondTimer += dt;
            if (_secondTimer >= 1f)
            {
                _secondTimer -= 1f;
                foreach (var system in _everySecond) system.Tick(this, 1f);
                Regrow();
            }
            _towers.Tick(this, dt);
            Errlings.RemoveAll(e => e.Gone);
            Buildings.RemoveAll(b => b.Destroyed);
        }

        /// <summary>Welche Felder hat gerade eine wache Wache?</summary>
        private void GuardFields()
        {
            foreach (var b in Buildings) b.Guarded = false;
            foreach (var e in Errlings)
                if (e.Job is FieldGuardJob guard && guard.OnDuty && e.Activity == null && e.HeldBy < 0 && !e.Gone &&
                    guard.Building.Covers(e.Position, 0.3f))
                    guard.Building.Guarded = true;
        }

        /// <summary>Wegpunkte um Wasser und Häuser herum oder null, wenn nicht erreichbar.</summary>
        public List<Vec2> FindWay(Vec2 from, Vec2 to) => _paths.Find(from, to);

        // ---- Errlinge -----------------------------------------------------------

        public Errling AddErrling(int faction, Vec2 position)
        {
            int id = _nextErrlingId++;
            var trait = (Trait)Rng.Range(0, Enum.GetValues(typeof(Trait)).Length);
            var e = new Errling(id, Names.Next(Rng, id, n => Errlings.Exists(o => !o.Gone && o.NameId == n)), trait, faction, position);
            // Unterschiedlich ausgeschlafen starten, sonst geht das ganze Volk gleichzeitig ins Bett.
            e.Tiredness = Rng.Range(0f, 4.5f);
            Errlings.Add(e);
            return e;
        }

        public Errling FindErrling(int id) => Errlings.Find(e => e.Id == id && !e.Gone);

        public Errling NearestErrling(int faction, Vec2 from, float radius, Func<Errling, bool> predicate = null)
        {
            Errling best = null;
            float bestDist = radius;
            foreach (var e in Errlings)
            {
                if (e.Faction != faction || e.Gone) continue;
                float d = Vec2.Distance(from, e.Position);
                if (d >= bestDist || (predicate != null && !predicate(e))) continue;
                best = e; bestDist = d;
            }
            return best;
        }

        public void SetJob(Errling e, Job job)
        {
            // Gemerkt wird, was er zuletzt getan hat; Raufen ist kein Beruf.
            if (e.Job.Kind != JobKind.Idle && e.Job.Kind != JobKind.Fight) e.LastJob = e.Job;
            e.Job.Abort(this, e);
            if (e.Job.Kind != job.Kind) e.Monotony = 0;
            e.Job = job;
            e.Path = null;
        }

        public void Interrupt(Errling e, Activity activity)
        {
            e.Activity = activity;
            e.Path = null;
        }

        private void EndActivity(Errling e)
        {
            var activity = e.Activity;
            e.Activity = null;
            e.Path = null;
            if (!activity.IsDistraction) return;
            // Errlinge sind doof: nach der Ablenkung ist der Auftrag meist vergessen.
            float remember = e.Trait == Trait.Fleissig ? 0.7f : e.Mood > 70 ? 0.35f : 0.1f;
            if (e.ThreatSeconds > 0) remember += 0.3f;
            if (!Rng.Chance(remember)) SetJob(e, new IdleJob());
        }

        public void WokeUp(Errling e, bool rested)
        {
            Emit(SimEventKind.WakeUp, e.Position, e.Faction, e.Id);
            // Ausgeschlafen und gut gelaunt findet man meistens zur Arbeit zurück.
            float remember = e.Mood > 70 ? 0.85f : e.Mood > 45 ? 0.6f : 0.25f;
            if (!rested) remember = 1f;
            if (!Rng.Chance(remember)) SetJob(e, new IdleJob());
        }

        /// <summary>Errling läuft Richtung Ziel; true, wenn er angekommen ist.</summary>
        public bool MoveTowards(Errling e, Vec2 goal, float speed, float dt)
        {
            if (Vec2.Distance(e.Position, goal) < 0.12f) { e.Path = null; return true; }
            if (e.Path == null || Vec2.Distance(e.PathGoal, goal) > 0.7f || e.PathIndex >= e.Path.Count)
            {
                e.Path = _paths.Find(e.Position, goal) ?? new List<Vec2> { goal };
                e.PathGoal = goal;
                e.PathIndex = 0;
            }
            float move = speed * dt * (e.IsChild ? 0.8f : 1f);
            while (move > 0 && e.PathIndex < e.Path.Count)
            {
                var next = e.Path[e.PathIndex];
                var diff = next - e.Position;
                float d = diff.Length;
                if (d > 0.001f) e.Facing = diff;
                if (d <= move) { e.Position = next; move -= d; e.PathIndex++; }
                else { e.Position += diff * (move / d); move = 0; }
            }
            e.Moving = true;
            return Vec2.Distance(e.Position, goal) < 0.12f;
        }

        public void Complain(Errling e, string text) => _complaints[e.Id] = (text, Time + 3f);

        public string ComplaintOf(Errling e) =>
            _complaints.TryGetValue(e.Id, out var c) && c.until > Time ? c.text : null;

        // ---- Gebäude ------------------------------------------------------------

        public Building AddBuilding(BuildingKind kind, int faction, Cell origin, bool complete)
        {
            var type = BuildingCatalog.Get(kind);
            var b = new Building(_nextBuildingId++, type, faction, origin, complete) { Poor = PoorSoil(kind, origin) };
            Buildings.Add(b);
            for (int dx = 0; dx < type.Size; dx++)
            for (int dy = 0; dy < type.Size; dy++)
            {
                var c = new Cell(origin.X + dx, origin.Y + dy);
                if (!Map.InBounds(c)) continue;
                var t = Map[c];
                if (t.Node != null) Map.RemoveNode(t.Node);
                t.Building = b;
                if (t.Terrain == TerrainKind.Water) t.Terrain = TerrainKind.Sand;
            }
            return b;
        }

        /// <summary>Freie, ebene Fläche ohne Fundstellen und mit Luft zum Vorbeilaufen.</summary>
        /// <summary>Liegt der Punkt nahe genug an einem fertigen Haus dieses Volks? Schemen zählen nicht.</summary>
        public bool WithinReach(int faction, Vec2 at, float reach) =>
            Buildings.Exists(b => b.Faction == faction && !b.Destroyed && b.IsComplete && b.DistanceTo(at) <= reach);

        /// <summary>Darf dieses Volk hier bauen, was die Entfernung angeht?</summary>
        public bool InBuildReach(int faction, BuildingKind kind, Cell origin)
        {
            float half = BuildingCatalog.Get(kind).Size / 2f;
            return WithinReach(faction, new Vec2(origin.X + half, origin.Y + half), Balance.BuildReach);
        }

        /// <summary>Führt vom eigenen Rathaus (sonst vom Start) ein Fußweg dorthin?</summary>
        public bool ReachableOnFoot(int faction, Cell to) =>
            _paths.Find(TownHall(faction)?.Door ?? Starts[faction].Center, to.Center) != null;

        public bool CanPlace(BuildingKind kind, Cell origin)
        {
            int size = BuildingCatalog.Get(kind).Size;
            for (int dx = -1; dx <= size; dx++)
            for (int dy = -1; dy <= size; dy++)
            {
                var c = new Cell(origin.X + dx, origin.Y + dy);
                bool inside = dx >= 0 && dy >= 0 && dx < size && dy < size;
                if (!Map.InBounds(c)) return false;
                var t = Map[c];
                if (t.Building != null) return false;
                if (inside && (t.Terrain == TerrainKind.Water || t.Node != null)) return false;
            }
            return true;
        }

        /// <summary>Stünde dieses Gebäude als Feld überwiegend auf magerem Hügelboden?</summary>
        public bool PoorSoil(BuildingKind kind, Cell origin)
        {
            if (kind != BuildingKind.Field) return false;
            int size = BuildingCatalog.Get(kind).Size, hill = 0;
            for (int dx = 0; dx < size; dx++)
            for (int dy = 0; dy < size; dy++)
            {
                var c = new Cell(origin.X + dx, origin.Y + dy);
                if (Map.InBounds(c) && Map[c].Terrain == TerrainKind.Hill) hill++;
            }
            return hill * 2 > size * size;
        }

        public bool IsUnlocked(BuildingKind kind, int faction)
        {
            var type = BuildingCatalog.Get(kind);
            var hall = TownHall(faction);
            if (hall == null || hall.Level < type.RequiredTownHallLevel) return false;
            return type.RequiredBuilding == null ||
                   Buildings.Exists(b => b.Faction == faction && b.IsComplete && !b.Destroyed && b.Type.Kind == type.RequiredBuilding);
        }

        public Building TownHall(int faction) =>
            Buildings.Find(b => b.Faction == faction && !b.Destroyed && b.Type.Kind == BuildingKind.TownHall);

        public Building FindBuilding(int id) => Buildings.Find(b => b.Id == id && !b.Destroyed);

        public Building BuildingAt(Vec2 p)
        {
            var c = p.ToCell();
            return Map.InBounds(c) ? Map[c].Building : null;
        }

        public Building NearestBuilding(int faction, Vec2 from, Func<Building, bool> predicate)
        {
            Building best = null;
            float bestDist = float.MaxValue;
            foreach (var b in Buildings)
            {
                if (b.Faction != faction || b.Destroyed) continue;
                float d = Vec2.Distance(from, b.Center);
                if (d >= bestDist || !predicate(b)) continue;
                best = b; bestDist = d;
            }
            return best;
        }

        public int CountJobs(Building b, JobKind kind)
        {
            int n = 0;
            foreach (var e in Errlings) if (!e.Gone && e.Job.Kind == kind && e.Job.Building == b) n++;
            return n;
        }

        public Vec2 ApproachPoint(Building b, Vec2 from)
        {
            float x = Math.Max(b.Origin.X - 0.4f, Math.Min(from.X, b.Origin.X + b.Type.Size + 0.4f));
            float y = Math.Max(b.Origin.Y - 0.4f, Math.Min(from.Y, b.Origin.Y + b.Type.Size + 0.4f));
            return new Vec2(x, y);
        }

        public void FinishBuilding(Building b)
        {
            // Was noch fehlt, bringt auch den Zustand mit: ein fertiges Haus ist heil.
            b.Health = Math.Min(b.Type.Health,
                b.Health + Math.Max(0f, 1f - b.Progress) * b.Type.Health * (1f - Balance.BuildHealthStart));
            b.Progress = 1f;
            // Restmaterial wird verbaut.
            foreach (var (good, n) in b.Type.Cost.Items()) b.Materials.TryRemove(good, n);
            Emit(SimEventKind.BuildingFinished, b.Center, b.Faction, b.Id);
        }

        public void DamageBuilding(Building b, float damage)
        {
            if (b.Destroyed || b.Type.Kind == BuildingKind.Harbor) return;
            b.Health -= damage;
            b.SinceHit = 0;
            if (b.Health <= 0) RemoveBuilding(b);
        }

        public void RemoveBuilding(Building b)
        {
            b.Destroyed = true;
            for (int dx = 0; dx < b.Type.Size; dx++)
            for (int dy = 0; dy < b.Type.Size; dy++)
            {
                var c = new Cell(b.Origin.X + dx, b.Origin.Y + dy);
                if (Map.InBounds(c) && Map[c].Building == b) Map[c].Building = null;
            }
            Emit(SimEventKind.BuildingDestroyed, b.Center, b.Faction, b.Id, detail: b.Health <= 0 ? (int)b.Type.Kind + 1 : 0);
        }

        public void DamageErrling(Errling e, float damage)
        {
            e.Health -= damage;
            e.SinceHit = 0;
            Emit(SimEventKind.Hurt, e.Position, e.Faction, e.Id);
            // Ein Angriff reißt Schläfer aus dem Schlaf, entsprechend gelaunt.
            if (e.Activity is SleepActivity sleep && sleep.Asleep) Wake.Apply(this, e, sleep);
            // Wer angegriffen wird und nicht rauft, läuft erschrocken davon – außer Raufbolde, die wehren sich.
            if (e.Health <= 0)
            {
                SetJob(e, new IdleJob());
                e.Gone = true;
                Emit(SimEventKind.Defeated, e.Position, e.Faction, e.Id);
                return;
            }
            if (e.Job.Kind == JobKind.Fight || e.IsAsleep || e.IsChild) return;
            if (e.IsFighter) { e.Activity = null; SetJob(e, new FightJob(e.Position)); }
        }

        // ---- Versorgung -------------------------------------------------------

        /// <summary>Nächstes Haus mit freiem Bett, notfalls das nächste überhaupt.</summary>
        public Building FindHome(Errling e)
        {
            return NearestBuilding(e.Faction, e.Position, b => b.IsComplete && Sleepers(b) < b.Type.Beds)
                   ?? NearestBuilding(e.Faction, e.Position, b => b.IsComplete && b.Type.Beds > 0);
        }

        private int Sleepers(Building house)
        {
            int n = 0;
            foreach (var e in Errlings) if (!e.Gone && e.Activity is SleepActivity s && s.Home == house) n++;
            return n;
        }

        public int FoodStock(int faction)
        {
            int n = 0;
            foreach (var b in Buildings)
            {
                if (b.Faction != faction || b.Destroyed) continue;
                foreach (var g in Goods.All)
                    if (Goods.IsFood(g)) n += b.Stored[g] + (b.Type.Recipe != null && b.Type.Recipe.Output == g ? b.Outputs[g] : 0);
            }
            return n;
        }

        public int StockOf(int faction, Good g)
        {
            int n = 0;
            foreach (var b in Buildings)
                if (b.Faction == faction && !b.Destroyed) n += b.Stored[g] + b.Outputs[g];
            return n;
        }

        public void Eat(Errling e, Building home)
        {
            int portions = e.Trait == Trait.Naschkatze ? 2 : 1;
            var from = e.Position;
            for (int i = 0; i < portions; i++)
            {
                if (!TakeFood(e.Faction, from, out var food))
                {
                    e.ChangeMood(-Balance.HungryMoodPenalty);
                    Emit(SimEventKind.Hungry, e.Position, e.Faction, e.Id);
                    return;
                }
                e.ChangeMood(food == Good.Fish ? 3 : 9);
            }
            Emit(SimEventKind.Eat, e.Position, e.Faction, e.Id);
        }

        /// <summary>Nimmt eine Portion aus dem nächsten Vorrat; Brot zuerst, roher Fisch zuletzt.</summary>
        public bool TakeFood(int faction, Vec2 from, out Good food)
        {
            foreach (var g in new[] { Good.Bread, Good.SmokedFish, Good.Fish })
            {
                var larder = NearestBuilding(faction, from, b => b.Stored[g] > 0 || (b.Type.Recipe?.Output == g && b.Outputs[g] > 0));
                if (larder == null) continue;
                if (!larder.Stored.TryRemove(g)) larder.Outputs.TryRemove(g);
                food = g;
                return true;
            }
            food = default;
            return false;
        }

        /// <summary>Nimmt ein Stück aus irgendeinem Lager oder Ausgang des Volks.</summary>
        public bool TakeGood(int faction, Good good)
        {
            foreach (var b in Buildings)
                if (b.Faction == faction && !b.Destroyed && (b.Stored.TryRemove(good) || b.Outputs.TryRemove(good))) return true;
            return false;
        }

        // ---- Sonstiges ----------------------------------------------------------

        public void FellTree(ResourceNode tree)
        {
            // Der Stumpf treibt neu aus.
            tree.Amount = 4;
            tree.Growth = 0f;
            Emit(SimEventKind.TreeFelled, tree.Cell.Center, -1, tree.Id);
        }

        private void Regrow()
        {
            foreach (var n in Map.Nodes)
                if (n.Kind == NodeKind.Tree && n.Growth < 1f) n.Growth = Math.Min(1f, n.Growth + 1f / 240f);
        }

        public void Win(int faction)
        {
            if (Winner >= 0) return;
            Winner = faction;
            Emit(SimEventKind.Victory, TownHall(faction)?.Center ?? Starts[faction].Center, faction, faction);
        }

        public void Emit(SimEventKind kind, Vec2 position, int faction, int subject, Vec2 target = default, int detail = 0)
        {
            if (Events.Count > 500) Events.Dequeue();
            Events.Enqueue(new SimEvent(kind, position, faction, subject, target, detail));
        }

        public bool Execute(ICommand command) => Winner < 0 && command.Execute(this);
    }
}
