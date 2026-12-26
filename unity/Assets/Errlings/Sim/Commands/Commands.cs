namespace Errlings.Sim
{
    /// <summary>
    /// Eine Handlung eines Volks. Spieler und Computergegner benutzen dieselben Befehle,
    /// der Gegner kann also nicht schummeln.
    /// </summary>
    public interface ICommand
    {
        bool Execute(Simulation sim);
    }

    /// <summary>Errling in die Hand nehmen.</summary>
    public sealed class PickUpErrling : ICommand
    {
        private readonly int _faction, _hand, _errling;
        public PickUpErrling(int faction, int hand, int errling) { _faction = faction; _hand = hand; _errling = errling; }
        public bool Execute(Simulation sim)
        {
            var e = sim.FindErrling(_errling);
            if (e == null || e.Faction != _faction || e.HeldBy >= 0) return false;
            if (e.Activity is SleepActivity sleep && sleep.Asleep) Wake.Apply(sim, e, sleep);
            e.HeldBy = _hand;
            return true;
        }
    }

    /// <summary>Errling absetzen; der Ort bestimmt den neuen Auftrag.</summary>
    public sealed class DropErrling : ICommand
    {
        private readonly int _faction, _errling;
        private readonly Vec2 _position;
        public DropErrling(int faction, int errling, Vec2 position) { _faction = faction; _errling = errling; _position = position; }

        public bool Execute(Simulation sim)
        {
            var e = sim.FindErrling(_errling);
            if (e == null || e.Faction != _faction) return false;
            var choice = DropRules.Evaluate(sim, e, _position);
            if (!choice.Allowed) return false;
            e.HeldBy = -1;
            e.Position = choice.Stand;
            e.Activity = null;
            sim.SetJob(e, choice.Job);
            return true;
        }
    }

    /// <summary>Kitzeln: hebt die Laune, holt aus Ablenkungen zurück, weckt Schläfer.</summary>
    public sealed class PokeErrling : ICommand
    {
        private readonly int _faction, _errling;
        public PokeErrling(int faction, int errling) { _faction = faction; _errling = errling; }
        public bool Execute(Simulation sim)
        {
            var e = sim.FindErrling(_errling);
            if (e == null || e.Faction != _faction || e.HeldBy >= 0) return false;
            if (e.Activity is SleepActivity sleep)
            {
                if (sleep.Asleep) Wake.Apply(sim, e, sleep);
                return true;
            }
            // Zu häufiges Kitzeln nervt.
            if (e.PokeCooldown > 0) e.ChangeMood(e.Trait == Trait.Kitzlig ? 0 : -3);
            else
            {
                e.ChangeMood(e.Trait == Trait.Kitzlig ? 22 : 12);
                e.Monotony = System.Math.Max(0, e.Monotony - 2f);
            }
            e.PokeCooldown = 20f;
            e.RumorSeconds = 0;
            // Der Auftrag bleibt: Stupsen holt ihn zurück an die Arbeit.
            if (e.Activity != null) { e.Activity = null; e.Path = null; }
            sim.Emit(SimEventKind.Giggle, e.Position, e.Faction, e.Id);
            return true;
        }
    }

    /// <summary>Mit der Faust drohen: mehr Konzentration, weniger Laune.</summary>
    public sealed class ThreatenErrling : ICommand
    {
        private readonly int _faction, _errling;
        public ThreatenErrling(int faction, int errling) { _faction = faction; _errling = errling; }
        public bool Execute(Simulation sim)
        {
            var e = sim.FindErrling(_errling);
            if (e == null || e.Faction != _faction || e.HeldBy >= 0 || e.IsAsleep || e.FearSeconds > 0) return false;
            e.ChangeMood(e.Trait == Trait.Sensibel ? -20 : -10);
            e.Frights.RemoveAll(t => sim.Time - t >= Balance.FrightWindow);
            e.Frights.Add(sim.Time);
            if (e.Frights.Count >= Balance.FrightsToFlee) { Flee(sim, e); return true; }
            e.ThreatSeconds = e.CowedSeconds = Balance.ThreatSeconds;
            e.RumorSeconds = 0;
            if (e.Activity != null && (e.Activity.IsDistraction || e.Activity is PanicActivity)) { e.Activity = null; e.Path = null; }
            // Wer nichts zu tun hat, geht zurück an seine letzte Arbeit.
            if (e.Job.Kind == JobKind.Idle && !e.IsChild)
            {
                var again = e.LastJob?.Again(sim, e);
                if (again != null) sim.SetJob(e, again);
            }
            sim.Emit(SimEventKind.Scare, e.Position, e.Faction, e.Id);
            // Schreckhafte in der Nähe nehmen Reißaus.
            foreach (var other in sim.Errlings)
                if (other.Trait == Trait.Schreckhaft && other.Faction == _faction && other.HeldBy < 0 && other.Activity == null &&
                    Vec2.Distance(other.Position, e.Position) < 2.5f && (other != e || ++other.ScareCount % 2 == 0))
                    sim.Interrupt(other, new PanicActivity(other.Position + (other.Position - e.Position) * 2f + new Vec2(2, 1), Loc.T("ist erschrocken")));
            return true;
        }

        private static void Flee(Simulation sim, Errling e)
        {
            e.Frights.Clear();
            e.ThreatSeconds = e.CowedSeconds = 0;
            e.FearSeconds = Balance.FleeSeconds;
            var away = e.Position + new Vec2(sim.Rng.Range(-9f, 9f), sim.Rng.Range(-9f, 9f));
            if (!sim.Map.InBounds(away.ToCell()) || !sim.Map.IsWalkable(away.ToCell())) away = e.Position;
            sim.SetJob(e, new IdleJob());
            sim.Interrupt(e, new PanicActivity(away, Loc.T("läuft vor Angst davon"), Balance.FleeSeconds));
            sim.Emit(SimEventKind.Scare, e.Position, e.Faction, e.Id);
        }
    }

    /// <summary>Allen eigenen Errlingen im Umkreis auf einmal drohen.</summary>
    public sealed class ThreatenGroup : ICommand
    {
        private readonly int _faction;
        private readonly Vec2 _centre;
        public ThreatenGroup(int faction, Vec2 centre) { _faction = faction; _centre = centre; }
        public bool Execute(Simulation sim)
        {
            bool any = false;
            foreach (var e in sim.Errlings.FindAll(e => e.Faction == _faction && !e.IsChild && !e.Gone &&
                                                        Vec2.Distance(e.Position, _centre) <= Balance.GroupThreatRadius))
                any |= new ThreatenErrling(_faction, e.Id).Execute(sim);
            return any;
        }
    }

    /// <summary>Raufmarke setzen.</summary>
    public sealed class PlaceRaidMark : ICommand
    {
        private readonly int _faction;
        private readonly Vec2 _position;
        public PlaceRaidMark(int faction, Vec2 position) { _faction = faction; _position = position; }
        public bool Execute(Simulation sim)
        {
            if (!sim.Map.InBounds(_position.ToCell())) return false;
            if (!sim.WithinReach(_faction, _position, Balance.FlagReach)) return false;
            if (sim.Marks.FindAll(m => m.Faction == _faction).Count >= RaidMark.PerFaction) return false;
            var at = _position;
            if (!sim.Map.IsWalkable(at.ToCell()))
            {
                var c = sim.Map.FindNear(at.ToCell(), 3, sim.Map.IsWalkable);
                if (c == null) return false;
                at = c.Value.Center;
            }
            sim.AddMark(_faction, at);
            return true;
        }
    }

    /// <summary>Raufmarke wieder entfernen; die Raufbolde kehren zurück.</summary>
    public sealed class RemoveRaidMark : ICommand
    {
        private readonly int _faction, _mark;
        public RemoveRaidMark(int faction, int mark) { _faction = faction; _mark = mark; }
        public bool Execute(Simulation sim)
        {
            var mark = sim.Marks.Find(m => m.Id == _mark && m.Faction == _faction);
            if (mark == null) return false;
            sim.RemoveMark(mark);
            return true;
        }
    }

    /// <summary>Verstärkung: ein Errling läuft zur nächsten Raufmarke, auch wenn er kein Raufbold ist.</summary>
    public sealed class JoinRaid : ICommand
    {
        private readonly int _faction, _errling;
        public JoinRaid(int faction, int errling) { _faction = faction; _errling = errling; }
        public bool Execute(Simulation sim)
        {
            var e = sim.FindErrling(_errling);
            if (e == null || e.Faction != _faction || e.HeldBy >= 0 || e.IsChild || e.IsAsleep) return false;
            if (e.Job.Kind == JobKind.Fight) return false;
            RaidMark nearest = null;
            foreach (var m in sim.Marks)
                if (m.Faction == _faction &&
                    (nearest == null || Vec2.Distance(m.Position, e.Position) < Vec2.Distance(nearest.Position, e.Position)))
                    nearest = m;
            if (nearest == null) return false;
            e.Activity = null;
            sim.SetJob(e, new FightJob(nearest, e.Job));
            return true;
        }
    }

    internal static class Wake
    {
        public static void Apply(Simulation sim, Errling e, SleepActivity sleep)
        {
            float rested = System.Math.Min(1f, sleep.HoursSlept / Balance.SleepHours);
            e.Tiredness = Balance.WorkHoursUntilTired * 0.75f * (1f - rested);
            e.ChangeMood(e.Trait == Trait.Schlafmuetze ? -18 : -10);
            e.Activity = null;
            e.Path = null;
            e.AwakeSeconds = Balance.WokenSeconds;
            sim.WokeUp(e, rested: false);
        }
    }

    /// <summary>Gebäude als Schemen planen.</summary>
    public sealed class PlaceBuilding : ICommand
    {
        private readonly int _faction;
        private readonly BuildingKind _kind;
        private readonly Cell _origin;
        public PlaceBuilding(int faction, BuildingKind kind, Cell origin) { _faction = faction; _kind = kind; _origin = origin; }
        public bool Execute(Simulation sim)
        {
            var type = BuildingCatalog.Get(_kind);
            if (!type.Buildable || !sim.IsUnlocked(_kind, _faction) || !sim.CanPlace(_kind, _origin)) return false;
            if (!sim.InBuildReach(_faction, _kind, _origin)) return false;
            var b = sim.AddBuilding(_kind, _faction, _origin, complete: false);
            sim.Emit(SimEventKind.BuildingPlaced, b.Center, _faction, b.Id);
            return true;
        }
    }

    /// <summary>Gebäude abreißen; Lagerbestände gehen ins Rathaus.</summary>
    public sealed class DemolishBuilding : ICommand
    {
        private readonly int _faction, _building;
        public DemolishBuilding(int faction, int building) { _faction = faction; _building = building; }
        public bool Execute(Simulation sim)
        {
            var b = sim.FindBuilding(_building);
            if (b == null || b.Faction != _faction || b.Type.Kind == BuildingKind.TownHall || b.Type.Kind == BuildingKind.Harbor) return false;
            var hall = sim.TownHall(_faction);
            if (hall != null)
                foreach (var bag in new[] { b.Materials, b.Inputs, b.Outputs, b.Stored })
                    foreach (var (good, n) in bag.Items()) hall.Stored.Add(good, n);
            sim.RemoveBuilding(b);
            return true;
        }
    }

    /// <summary>Lieferfaden von einem Gebäude zu einem anderen ziehen (to = 0 löst ihn).</summary>
    public sealed class SetDeliveryRoute : ICommand
    {
        private readonly int _faction, _from, _to;
        public SetDeliveryRoute(int faction, int from, int to) { _faction = faction; _from = from; _to = to; }
        public bool Execute(Simulation sim)
        {
            var from = sim.FindBuilding(_from);
            if (from == null || from.Faction != _faction) return false;
            var to = sim.FindBuilding(_to);
            if (to != null && (to.Faction != _faction || to == from)) return false;
            from.DeliveryTarget = to;
            return true;
        }
    }

    /// <summary>Zaun um ein eigenes Feld; die Bretter werden sofort aus den Lagern genommen.</summary>
    public sealed class BuildFence : ICommand
    {
        private readonly int _faction, _field;
        public BuildFence(int faction, int field) { _faction = faction; _field = field; }

        public static bool Affordable(Simulation sim, int faction) =>
            sim.StockOf(faction, Good.Plank) >= Balance.FencePlanks;

        public bool Execute(Simulation sim)
        {
            var field = sim.FindBuilding(_field);
            if (field == null || field.Faction != _faction || field.Type.Kind != BuildingKind.Field ||
                !field.IsComplete || field.Fenced || !Affordable(sim, _faction)) return false;
            for (int i = 0; i < Balance.FencePlanks; i++) sim.TakeGood(_faction, Good.Plank);
            field.Fenced = true;
            foreach (var hare in sim.Hares.Hares)
                if (hare.Field == field || field.Covers(hare.Position)) sim.Hares.Scare(sim, hare, field.Center);
            return true;
        }
    }

    /// <summary>Rathaus aufwerten; die Waren werden sofort aus den Lagern genommen.</summary>
    public sealed class UpgradeTownHall : ICommand
    {
        public static readonly GoodsBag Cost = new GoodsBag((Good.Plank, 8), (Good.Stone, 6), (Good.Gold, 6));
        private readonly int _faction;
        public UpgradeTownHall(int faction) { _faction = faction; }

        public static bool Affordable(Simulation sim, int faction)
        {
            foreach (var (good, n) in Cost.Items()) if (sim.StockOf(faction, good) < n) return false;
            return true;
        }

        public bool Execute(Simulation sim)
        {
            var hall = sim.TownHall(_faction);
            if (hall == null || hall.Level >= 2 || !Affordable(sim, _faction)) return false;
            foreach (var (good, n) in Cost.Items())
            {
                int left = n;
                foreach (var b in sim.Buildings)
                {
                    if (b.Faction != _faction) continue;
                    while (left > 0 && (b.Stored.TryRemove(good) || b.Outputs.TryRemove(good))) left--;
                }
            }
            hall.Level = 2;
            sim.Emit(SimEventKind.Upgrade, hall.Center, _faction, hall.Id);
            return true;
        }
    }
}
