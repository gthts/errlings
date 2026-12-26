using System;
using System.Collections.Generic;

namespace Errlings.Sim
{
    /// <summary>Fähigkeiten des Gegners je Schwierigkeitsgrad: er ist schneller und entschlossener.</summary>
    public sealed class AiProfile
    {
        public float ThinkSeconds;
        public int ActionsPerThought;
        /// <summary>Früheste Sekunde eines Angriffs.</summary>
        public float FirstAttack;
        public float AttackPause;
        public int AttackSize;
        public bool UsesThreats;
        /// <summary>Überfällt Schlafende, wenn die Gelegenheit günstig ist.</summary>
        public bool NightRaids;
        /// <summary>Raufbolde, die der Gegner heranzieht.</summary>
        public int Army;
        /// <summary>So lange bleibt ein Überfall nach der Ankunft, dann zieht der Trupp heim; 0 = bis alles liegt.</summary>
        public float RaidSeconds;
        /// <summary>Zieht sich der Krieg, ruft er das ganze Volk zur Fahne.</summary>
        public bool Relentless = true;

        public static AiProfile For(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Leicht:
                    return new AiProfile { ThinkSeconds = 12f, ActionsPerThought = 1, FirstAttack = 35 * 60, AttackPause = 480, AttackSize = 3, Army = 3,
                        RaidSeconds = 40f, Relentless = false };
                case Difficulty.Mittel:
                    return new AiProfile { ThinkSeconds = 3.5f, ActionsPerThought = 1, FirstAttack = 18 * 60, AttackPause = 220, AttackSize = 6, Army = 8 };
                default:
                    return new AiProfile { ThinkSeconds = 1.8f, ActionsPerThought = 2, FirstAttack = 17 * 60, AttackPause = 150, AttackSize = 8, Army = 12, UsesThreats = true, NightRaids = true };
            }
        }
    }

    /// <summary>
    /// Regelbasierter Gegner. Er sieht den Spielzustand, handelt aber ausschließlich über Befehle
    /// mit begrenzter Geschwindigkeit. Auch als Autopilot für Balancing-Tests verwendbar.
    /// </summary>
    public sealed class AiController
    {
        private readonly int _faction;
        public readonly AiProfile Profile;
        private float _timer, _nextAttack;
        /// <summary>Bis dahin werden die eigenen Raufbolde für einen Nachtangriff geweckt.</summary>
        private float _wakeUntil;
        private int _budget;
        /// <summary>Marke des laufenden Überfalls und wann er abgebrochen wird.</summary>
        private RaidMark _raid;
        private float _raidEnds;
        private bool _arrived;
        private const int Hand = 10;

        public AiController(int faction, Difficulty difficulty)
        {
            _faction = faction;
            Profile = AiProfile.For(difficulty);
            _nextAttack = Profile.FirstAttack;
        }

        /// <summary>Zahl der bisher ausgeführten Eingriffe (Messgröße für das Balancing).</summary>
        public int Actions { get; private set; }

        public void Tick(Simulation sim, float dt)
        {
            Withdraw(sim);
            _timer -= dt;
            if (_timer > 0 || sim.Winner >= 0) return;
            _timer = Profile.ThinkSeconds;
            _budget = Profile.ActionsPerThought;
            var hall = sim.TownHall(_faction);
            if (hall == null) { LastStand(sim); return; }

            Defend(sim, hall);
            if (_budget > 0) Plan(sim, hall);
            Attack(sim);
            Reinforce(sim);
            NightRaid(sim);
            ProtectFields(sim);
            Assign(sim, hall);
            Care(sim);
        }

        private void Do(Simulation sim, ICommand command)
        {
            if (!sim.Execute(command)) return;
            _budget--;
            Actions++;
        }

        private List<Errling> Mine(Simulation sim, Func<Errling, bool> predicate = null) =>
            sim.Errlings.FindAll(e => e.Faction == _faction && !e.Gone && !e.IsChild && e.HeldBy < 0 && (predicate == null || predicate(e)));

        private bool Move(Simulation sim, Errling e, Vec2 to)
        {
            var choice = DropRules.Evaluate(sim, e, to);
            if (!choice.Allowed || !sim.Execute(new PickUpErrling(_faction, Hand, e.Id))) return false;
            sim.Execute(new DropErrling(_faction, e.Id, to));
            _budget--;
            Actions++;
            return true;
        }

        private void Care(Simulation sim)
        {
            foreach (var e in Mine(sim))
            {
                if (_budget <= 0) return;
                bool distracted = e.Activity != null && e.Activity.IsDistraction;
                if (distracted && e.Job.Kind != JobKind.Idle)
                    Do(sim, Profile.UsesThreats && e.Mood > 88 ? (ICommand)new ThreatenErrling(_faction, e.Id) : new PokeErrling(_faction, e.Id));
                else if (e.Mood < 30 && e.Activity == null && e.Job.Kind != JobKind.Idle && e.PokeCooldown <= 0)
                    Do(sim, new PokeErrling(_faction, e.Id));
            }
        }

        /// <summary>Sitzen Hasen auf einem eigenen Feld: Zaun bauen, sonst einen freien Raufbold hinstellen.</summary>
        private void ProtectFields(Simulation sim)
        {
            foreach (var field in sim.Buildings)
            {
                if (_budget <= 0) return;
                if (field.Faction != _faction || field.Type.Kind != BuildingKind.Field || field.Hares < 2) continue;
                // Die Bretter für die Backstube gehen vor.
                if (Count(sim, BuildingKind.Bakery) > 0 && BuildFence.Affordable(sim, _faction))
                    Do(sim, new BuildFence(_faction, field.Id));
                else if (sim.CountJobs(field, JobKind.FieldGuard) == 0)
                {
                    var fighter = Mine(sim, e => e.IsFighter && e.Job.Kind == JobKind.Idle && e.Activity == null);
                    if (fighter.Count > 0) Move(sim, fighter[0], field.Center);
                }
            }
        }

        // ---- Bauplanung ---------------------------------------------------------

        private int Count(Simulation sim, BuildingKind kind) =>
            sim.Buildings.FindAll(b => b.Faction == _faction && !b.Destroyed && b.Type.Kind == kind).Count;

        private void Plan(Simulation sim, Building hall)
        {
            if (sim.Buildings.FindAll(b => b.Faction == _faction && !b.IsComplete).Count >= 2) return;
            int people = Mine(sim).Count;
            int beds = 0;
            foreach (var b in sim.Buildings) if (b.Faction == _faction) beds += b.Type.Beds;

            BuildingKind? wanted = null;
            if (Count(sim, BuildingKind.Field) < 1) wanted = BuildingKind.Field;
            else if (Count(sim, BuildingKind.Sawmill) < 1) wanted = BuildingKind.Sawmill;
            else if (Count(sim, BuildingKind.House) < 1) wanted = BuildingKind.House;
            else if (Count(sim, BuildingKind.Bakery) < 1) wanted = BuildingKind.Bakery;
            else if (Crowded(sim, hall) && Count(sim, BuildingKind.Warehouse) < 1) wanted = BuildingKind.Warehouse;
            else if (FarFromWood(sim, hall) && Count(sim, BuildingKind.LogPile) < 1) wanted = BuildingKind.LogPile;
            else if (beds <= people + 1 && Count(sim, BuildingKind.House) < 4) wanted = BuildingKind.House;
            // Felder richten sich nach den Backstuben: Mehr Korn, als sie verbacken, füllt nur das Lager.
            else if (Count(sim, BuildingKind.Field) < 2 * Count(sim, BuildingKind.Bakery) && sim.StockOf(_faction, Good.Grain) < 8) wanted = BuildingKind.Field;
            else if (Count(sim, BuildingKind.Bakery) < 2 && sim.StockOf(_faction, Good.Grain) > 24 && sim.FoodStock(_faction) < people) wanted = BuildingKind.Bakery;
            else if (hall.Level >= 2 && Count(sim, BuildingKind.BrawlSchool) < 1) wanted = BuildingKind.BrawlSchool;
            else if (hall.Level >= 2 && Count(sim, BuildingKind.Watchtower) < 2) wanted = BuildingKind.Watchtower;

            if (hall.Level < 2 && people >= 9 && UpgradeTownHall.Affordable(sim, _faction)) { Do(sim, new UpgradeTownHall(_faction)); return; }
            if (wanted == null || !sim.IsUnlocked(wanted.Value, _faction)) return;
            var spot = FindSpot(sim, wanted.Value, hall);
            if (spot != null) Do(sim, new PlaceBuilding(_faction, wanted.Value, spot.Value));
        }

        private Cell? FindSpot(Simulation sim, BuildingKind kind, Building hall)
        {
            var center = hall.Center.ToCell();
            // Der Holzstapel gehört an den Wald.
            if (kind == BuildingKind.LogPile)
            {
                var wood = sim.Map.NearestNode(NodeKind.Tree, hall.Center, 30);
                if (wood != null) center = wood.Cell;
            }
            // Türme stehen in Richtung des Gegners.
            if (kind == BuildingKind.Watchtower)
            {
                var other = sim.Starts[1 - _faction];
                center = new Cell(center.X + Math.Sign(other.X - center.X) * 5, center.Y + Math.Sign(other.Y - center.Y) * 5);
            }
            bool Fits(Cell c) => sim.CanPlace(kind, c) && sim.InBuildReach(_faction, kind, c) &&
                                 sim.Map.IsWalkable(new Cell(c.X, c.Y - 1));
            // Felder kommen auf grünen Boden, solange welcher in der Nähe ist.
            return sim.Map.FindNear(center, 16, c => Fits(c) && !sim.PoorSoil(kind, c)) ?? sim.Map.FindNear(center, 16, Fits);
        }

        /// <summary>Nimmt irgendein Lager diese Ware noch an?</summary>
        private bool Room(Simulation sim, Good g) =>
            sim.Buildings.Exists(b => b.Faction == _faction && !b.Destroyed && b.FreeStorage(g) > 0);

        /// <summary>Liegt im Rathaus von einer Ware so viel, wie hineingeht?</summary>
        private bool Crowded(Simulation sim, Building hall)
        {
            foreach (var g in Goods.All)
                if (g != Good.Log && hall.Stored[g] >= hall.Type.PerGoodCapacity - Balance.CarryLoad) return true;
            return false;
        }

        /// <summary>Laufen die Holzfäller weit, oder ist für Stämme kein Platz mehr?</summary>
        private bool FarFromWood(Simulation sim, Building hall)
        {
            var wood = sim.Map.NearestNode(NodeKind.Tree, hall.Center, 30);
            return wood != null && Vec2.Distance(wood.Cell.Center, hall.Center) > 7f ||
                   hall.Stored[Good.Log] >= hall.Type.PerGoodCapacity - Balance.CarryLoad;
        }

        // ---- Arbeit zuteilen ----------------------------------------------------

        private void Assign(Simulation sim, Building hall)
        {
            int guard = 0;
            while (_budget > 0 && guard++ < 4)
            {
                var free = Mine(sim, e => e.Job.Kind == JobKind.Idle && e.Activity == null);
                Errling worker = free.Count > 0 ? free[0] : null;
                if (worker == null) worker = Spare(sim);
                if (worker == null) return;
                // Geht der dringendste Wunsch nicht (voll, unerreichbar), kommt der nächste dran.
                bool placed = false;
                foreach (var want in Needs(sim, hall))
                    if (Move(sim, worker, want)) { placed = true; break; }
                if (!placed) return;
            }
        }

        /// <summary>Fehlt den eigenen Baustellen mehr von dieser Ware, als im Lager liegt?</summary>
        private bool Lacking(Simulation sim, Good g)
        {
            int wanted = 0;
            foreach (var b in sim.Buildings)
                if (b.Faction == _faction && !b.IsComplete) wanted += b.Demand(g);
            return wanted > sim.StockOf(_faction, g);
        }

        /// <summary>Lohnt sich hier ein Bauarbeiter: Ist alles Material da, unterwegs oder im Lager?</summary>
        private bool Buildable(Simulation sim, Building site)
        {
            foreach (var g in Goods.All)
                if (site.Demand(g) > sim.StockOf(_faction, g)) return false;
            return true;
        }

        /// <summary>Hat die Werkstatt Rohstoff, oder liegt welcher bereit? Sonst stünde man dort nur herum.</summary>
        private bool Supplied(Simulation sim, Building workshop)
        {
            foreach (var (good, n) in workshop.Type.Recipe.Inputs.Items())
                if (workshop.Inputs[good] < n && workshop.Incoming[good] == 0 && sim.StockOf(_faction, good) == 0) return false;
            return true;
        }

        /// <summary>Wen kann man am ehesten abziehen? Wartende zuerst, dann überzählige Sammler.</summary>
        private Errling Spare(Simulation sim)
        {
            var busy = Mine(sim, e => e.Activity == null);
            var waiting = busy.Find(e => e.Job.Building != null && e.Job.Building.StuckSeconds > 20 &&
                                         (e.Job.Kind == JobKind.Build || e.Job.Kind == JobKind.Workshop));
            if (waiting != null) return waiting;
            // Wer sein Sammelgut nirgends mehr loswird, hat anderswo mehr zu tun.
            var stuffed = busy.Find(e => (e.Job.Kind == JobKind.Lumber || e.Job.Kind == JobKind.Mine) && sim.ComplaintOf(e) != null);
            if (stuffed != null) return stuffed;
            var idling = busy.Find(e => e.Job.Kind == JobKind.Build && !e.Job.Building.IsComplete && !Buildable(sim, e.Job.Building));
            if (idling != null) return idling;
            bool noStone = (sim.StockOf(_faction, Good.Stone) < 4 || Lacking(sim, Good.Stone)) && !busy.Exists(e => e.Job.Kind == JobKind.Mine);
            bool noWood = (sim.StockOf(_faction, Good.Log) < 2 || Lacking(sim, Good.Log)) && !busy.Exists(e => e.Job.Kind == JobKind.Lumber);
            if (noStone || noWood)
                return busy.Find(e => e.Job.Kind == (noStone ? JobKind.Lumber : JobKind.Mine) ||
                                      e.Job.Kind == JobKind.Fish && sim.FoodStock(_faction) >= Mine(sim).Count);
            return busy.Find(e => (e.Job.Kind == JobKind.Lumber || e.Job.Kind == JobKind.Mine) && e.Monotony > Balance.BoredAfterHours);
        }

        private IEnumerable<Vec2> Needs(Simulation sim, Building hall)
        {
            var mine = Mine(sim);
            int Jobs(JobKind k) => mine.FindAll(e => e.Job.Kind == k).Count;
            int carriers = Jobs(JobKind.Carrier);
            var sites = sim.Buildings.FindAll(b => b.Faction == _faction && !b.IsComplete);

            if (carriers < 1) yield return hall.Center;

            // Knappheit: zuerst beschaffen, was den Baustellen fehlt, und etwas zu essen.
            var wood = sim.Map.NearestNode(NodeKind.Tree, hall.Center, 30);
            var stone = sim.Map.NearestNode(NodeKind.Rock, hall.Center, 30);
            if (wood != null && Lacking(sim, Good.Log) && Jobs(JobKind.Lumber) < 2) yield return wood.Cell.Center;
            if (stone != null && Lacking(sim, Good.Stone) && Jobs(JobKind.Mine) < 2) yield return stone.Cell.Center;
            // Bretter entstehen nur, wenn jemand im Sägewerk steht.
            if (Lacking(sim, Good.Plank))
                foreach (var b in sim.Buildings)
                    if (b.Faction == _faction && b.IsComplete && b.Type.Kind == BuildingKind.Sawmill &&
                        sim.CountJobs(b, JobKind.Workshop) < 1 && !b.Jammed && Supplied(sim, b)) yield return b.Center;
            if (sim.FoodStock(_faction) < mine.Count / 2 && Jobs(JobKind.Fish) < 2)
            {
                var shore = sim.Map.FindNear(hall.Center.ToCell(), 18, c => sim.Map[c].Terrain == TerrainKind.Water);
                if (shore != null) yield return shore.Value.Center;
            }
            foreach (var tower in sim.Buildings)
                if (tower.Faction == _faction && tower.IsComplete && tower.Type.Kind == BuildingKind.Watchtower &&
                    sim.CountJobs(tower, JobKind.Guard) < 1) yield return tower.Center;
            foreach (var hurt in sim.Buildings)
                if (hurt.Faction == _faction && hurt.IsDamaged && hurt.SinceHit > 8f &&
                    sim.CountJobs(hurt, JobKind.Build) < 1) yield return hurt.Center;
            foreach (var site in sites)
                if (sim.CountJobs(site, JobKind.Build) < site.Type.MaxBuilders && Buildable(sim, site)) yield return site.Center;

            var quarry = sim.Map.NearestNode(NodeKind.Rock, hall.Center, 30);
            if (quarry != null && sim.StockOf(_faction, Good.Stone) < 4 && Jobs(JobKind.Mine) < 1) yield return quarry.Cell.Center;

            int food = sim.FoodStock(_faction);
            // Backstube und Räucherei zuerst: Ohne Essen läuft nichts.
            var workshops = sim.Buildings.FindAll(b => b.Faction == _faction && b.IsComplete && b.Type.Recipe != null);
            workshops.Sort((x, y) => (Goods.IsFood(y.Type.Recipe.Output) ? 1 : 0) - (Goods.IsFood(x.Type.Recipe.Output) ? 1 : 0));
            foreach (var b in workshops)
            {
                if (sim.CountJobs(b, JobKind.Workshop) >= 1 || b.Jammed || !Supplied(sim, b)) continue;
                if (b.Type.Kind == BuildingKind.Sawmill && sim.StockOf(_faction, Good.Plank) > 20) continue;
                if (b.Type.Kind == BuildingKind.Field && (sim.StockOf(_faction, Good.Grain) > 24 || b.Hares >= Balance.HaresToRuin)) continue;
                yield return b.Center;
            }
            if (carriers < 1 + mine.Count / 6) yield return hall.Center;

            // Raufbolde wollen Sold: Dafür muss dauerhaft eine Karawane laufen.
            int fighters = mine.FindAll(e => e.IsFighter).Count;
            var school = sim.Buildings.Find(b => b.Faction == _faction && b.IsComplete && b.Type.Kind == BuildingKind.BrawlSchool);
            int gold = sim.StockOf(_faction, Good.Gold);
            if (school != null && gold < fighters * 2 + 4 && Jobs(JobKind.Caravan) < 1)
                yield return sim.Harbors[_faction].Center;

            bool logs = sim.StockOf(_faction, Good.Log) < 12, stones = sim.StockOf(_faction, Good.Stone) < 14;
            var tree = sim.Map.NearestNode(NodeKind.Tree, hall.Center, 30);
            var rock = sim.Map.NearestNode(NodeKind.Rock, hall.Center, 30);
            bool woodRoom = Room(sim, Good.Log), stoneRoom = Room(sim, Good.Stone);
            if (tree != null && woodRoom && (Jobs(JobKind.Lumber) < 1 || logs && Jobs(JobKind.Lumber) < 3)) yield return tree.Cell.Center;
            if (rock != null && stoneRoom && (Jobs(JobKind.Mine) < 1 || stones && Jobs(JobKind.Mine) < 3)) yield return rock.Cell.Center;

            if (food < mine.Count * 2 && Jobs(JobKind.Fish) < 2)
            {
                var water = sim.Map.FindNear(hall.Center.ToCell(), 18, c => sim.Map[c].Terrain == TerrainKind.Water);
                if (water != null) yield return water.Value.Center;
            }
            int surplus = sim.StockOf(_faction, Good.Stone) + sim.StockOf(_faction, Good.Plank) + Math.Max(0, food - mine.Count * 2);
            if (hall.Level < 2 && mine.Count >= 9 && Jobs(JobKind.Caravan) < 1 && surplus > 18) yield return sim.Harbors[_faction].Center;

            if (school != null && fighters < Profile.Army && (gold > fighters || fighters < 3) &&
                sim.CountJobs(school, JobKind.Train) < school.Type.MaxWorkers) yield return school.Center;

            if (tree != null && woodRoom && Jobs(JobKind.Lumber) < 3) yield return tree.Cell.Center;
            if (rock != null && stoneRoom) yield return rock.Cell.Center;
            if (tree != null && woodRoom) yield return tree.Cell.Center;
        }

        // ---- Kampf --------------------------------------------------------------

        /// <summary>Zur Verteidigung eine Marke zum Eindringling; sie verfällt, wenn dort Ruhe ist.</summary>
        private void Defend(Simulation sim, Building hall)
        {
            foreach (var mark in sim.Marks.FindAll(m => m.Faction == _faction))
            {
                bool quiet = sim.NearestErrling(1 - _faction, mark.Position, RaidMark.Radius) == null &&
                             sim.NearestBuilding(1 - _faction, mark.Position,
                                 b => b.Type.Kind != BuildingKind.Harbor && b.DistanceTo(mark.Position) <= RaidMark.Radius) == null;
                if (quiet) sim.Execute(new RemoveRaidMark(_faction, mark.Id));
            }
            Errling intruder = null;
            foreach (var b in sim.Buildings)
            {
                if (b.Faction != _faction) continue;
                intruder = sim.NearestErrling(1 - _faction, b.Center, 5f);
                if (intruder != null) break;
            }
            if (intruder == null || Marked(sim, intruder.Position)) return;
            Do(sim, new PlaceRaidMark(_faction, intruder.Position));
        }

        private bool Marked(Simulation sim, Vec2 at) =>
            sim.Marks.Exists(m => m.Faction == _faction && Vec2.Distance(m.Position, at) <= RaidMark.Radius);

        /// <summary>Dauert der Krieg schon doppelt so lange wie die Schonzeit, muss er entschieden werden.</summary>
        private bool Desperate(Simulation sim) => Profile.Relentless && sim.Time > Profile.FirstAttack * 2;

        private bool HasHouses(Simulation sim, int faction) =>
            sim.Buildings.Exists(b => b.Faction == faction && !b.Destroyed && b.Type.Kind != BuildingKind.Harbor);

        /// <summary>Wohin als Nächstes: das nächste Haus, sonst der nächste übrige Errling.</summary>
        private Vec2? Target(Simulation sim, Vec2 from)
        {
            var house = sim.NearestBuilding(1 - _faction, from, b => b.Type.Kind != BuildingKind.Harbor);
            if (house != null) return sim.ApproachPoint(house, from);
            var straggler = sim.NearestErrling(1 - _faction, from, float.MaxValue, x => !x.IsChild && x.HeldBy < 0);
            return straggler?.Position;
        }

        /// <summary>
        /// Holt gewöhnliche Errlinge zur Fahne, wie ein Spieler mit dem Fahnen-Werkzeug: wenn die Gegner
        /// kein Haus mehr haben oder der Krieg sich zieht. Zwei bleiben daheim.
        /// </summary>
        private void Reinforce(Simulation sim)
        {
            if (!sim.Marks.Exists(m => m.Faction == _faction)) return;
            if (!Desperate(sim) && HasHouses(sim, 1 - _faction)) return;
            var home = Mine(sim, e => e.Job.Kind != JobKind.Fight && e.Job.Kind != JobKind.Guard && !e.IsAsleep);
            // Zählt nicht gegen die Eingriffe: Sonst käme der Trupp nie zusammen.
            for (int i = 0; i < home.Count - 2; i++)
                if (sim.Execute(new JoinRaid(_faction, home[i].Id))) Actions++;
        }

        private void Attack(Simulation sim)
        {
            // Ohne Häuser gibt es nur noch Versprengte: nachsetzen, ohne Pause und Mindeststärke.
            if (!HasHouses(sim, 1 - _faction))
            {
                var last = Target(sim, sim.Starts[_faction].Center);
                if (last != null) Raid(sim, last.Value);
                return;
            }
            // Nachts schläft die Truppe: Angriffe beginnen bei Tag.
            if (sim.Time < _nextAttack || DayCycle.IsNight(sim.Hour)) return;
            bool desperate = Desperate(sim);
            var fighters = Mine(sim, e => e.Job.Kind != JobKind.Fight && e.Job.Kind != JobKind.Guard && !e.IsAsleep &&
                                          (e.IsFighter || desperate));
            // Ist das eigene Volk geschrumpft, muss am Ende auch ein kleiner Trupp reichen.
            int needed = desperate ? Math.Min(Profile.AttackSize, Math.Max(1, Mine(sim).Count - 2)) : Profile.AttackSize;
            if (fighters.Count < needed) return;
            // Kein Angriff gegen eine klare Übermacht.
            int foes = sim.Errlings.FindAll(e => e.Faction != _faction && e.IsFighter).Count;
            if (!desperate && fighters.Count < foes) return;
            var target = Target(sim, sim.TownHall(_faction).Center);
            if (target == null) return;
            if (Reachable(sim, target.Value)) _nextAttack = sim.Time + Profile.AttackPause;
            Raid(sim, target.Value);
        }

        /// <summary>
        /// Nachts, wenn beim Gegner kaum jemand Wache hält, die eigene Truppe aus den Betten holen und
        /// losschlagen. Die Geweckten sind danach schlecht gelaunt, das ist der Preis.
        /// </summary>
        private void NightRaid(Simulation sim)
        {
            if (!Profile.NightRaids) return;
            var troop = Mine(sim, e => e.IsFighter && e.Job.Kind != JobKind.Guard);
            if (sim.Time < _wakeUntil)
            {
                foreach (var e in troop)
                    if (_budget > 0 && e.IsAsleep) Do(sim, new PokeErrling(_faction, e.Id));
                return;
            }
            // Früh genug in der Nacht, und erst nach der Schonzeit.
            if (!DayCycle.IsNight(sim.Hour) || sim.Hour > DayCycle.Dawn - 1f || sim.Time < _nextAttack) return;
            if (troop.Count < Profile.AttackSize - 2) return;
            int awake = sim.Errlings.FindAll(e => e.Faction != _faction && e.IsFighter && !e.IsAsleep).Count;
            int towers = sim.Errlings.FindAll(e => e.Faction != _faction && e.InTower && e.Activity == null).Count;
            if (awake + 3 * towers > troop.Count / 2) return;
            var target = sim.NearestBuilding(1 - _faction, sim.TownHall(_faction).Center, b => b.Type.Kind != BuildingKind.Harbor);
            if (target == null) return;
            // Zu weit weg: erst einen Vorposten setzen, die Truppe schläft weiter.
            var spot = sim.ApproachPoint(target, sim.TownHall(_faction).Center);
            if (!Reachable(sim, spot)) { Advance(sim, spot); return; }
            _nextAttack = sim.Time + Profile.AttackPause;
            _wakeUntil = sim.Time + 30f;
            Raid(sim, spot);
        }

        private void LastStand(Simulation sim)
        {
            var target = Target(sim, sim.Starts[_faction].Center);
            if (target != null) Raid(sim, target.Value);
            Reinforce(sim);
        }

        private bool Reachable(Simulation sim, Vec2 at) => sim.WithinReach(_faction, at, Balance.FlagReach);

        /// <summary>
        /// Das Ziel liegt außer Reichweite: mit dem billigsten Haus, dem Holzstapel, ein Stück darauf zurücken.
        /// Immer nur eine solche Baustelle zugleich.
        /// </summary>
        private void Advance(Simulation sim, Vec2 to)
        {
            const BuildingKind kind = BuildingKind.LogPile;
            // Vor gegnerischen Häusern lässt sich niemand absetzen: Dort bliebe die Baustelle für immer leer.
            bool Free(Vec2 at) => sim.NearestBuilding(1 - _faction, at,
                e => e.Type.Kind != BuildingKind.Harbor && e.DistanceTo(at) < DropRules.EnemyGround + 1f) == null;
            if (sim.Buildings.Exists(b => b.Faction == _faction && b.Type.Kind == kind && !b.IsComplete && Free(b.Center))) return;
            Cell? best = null;
            float bestDistance = float.MaxValue;
            for (int y = 0; y < sim.Map.Height; y++)
            for (int x = 0; x < sim.Map.Width; x++)
            {
                var c = new Cell(x, y);
                float d = Vec2.Distance(c.Center, to);
                if (d < bestDistance && Free(c.Center) && sim.InBuildReach(_faction, kind, c) && sim.CanPlace(kind, c) &&
                    sim.Map.IsWalkable(new Cell(x, y - 1)) && sim.ReachableOnFoot(_faction, new Cell(x, y - 1)))
                {
                    best = c;
                    bestDistance = d;
                }
            }
            if (best != null) Do(sim, new PlaceBuilding(_faction, kind, best.Value));
        }

        private void Raid(Simulation sim, Vec2 at)
        {
            if (Marked(sim, at)) return;
            if (!Reachable(sim, at)) { Advance(sim, at); return; }
            var old = sim.Marks.FindAll(m => m.Faction == _faction);
            if (old.Count >= RaidMark.PerFaction) sim.Execute(new RemoveRaidMark(_faction, old[0].Id));
            Do(sim, new PlaceRaidMark(_faction, at));
            var placed = sim.Marks.FindLast(m => m.Faction == _faction);
            if (placed == null || old.Contains(placed)) return;
            _raid = placed;
            _arrived = false;
            // Falls niemand ankommt, verfällt die Marke trotzdem.
            _raidEnds = sim.Time + Profile.RaidSeconds + 90f;
        }

        /// <summary>Wer nicht bis zum Letzten kämpft, holt seine Fahne nach einer Weile wieder ein.</summary>
        private void Withdraw(Simulation sim)
        {
            if (Profile.RaidSeconds <= 0 || _raid == null) return;
            if (!_arrived && sim.Errlings.Exists(e => e.Faction == _faction && e.Job is FightJob f && f.Mark == _raid &&
                                                      Vec2.Distance(e.Position, _raid.Position) <= RaidMark.Radius))
            {
                _arrived = true;
                _raidEnds = sim.Time + Profile.RaidSeconds;
            }
            if (sim.Time < _raidEnds && !_raid.Removed) return;
            if (!_raid.Removed) sim.Execute(new RemoveRaidMark(_faction, _raid.Id));
            _raid = null;
        }
    }
}
