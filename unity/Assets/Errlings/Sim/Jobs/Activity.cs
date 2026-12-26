namespace Errlings.Sim
{
    /// <summary>
    /// Unterbrechung der Arbeit (Schlaf, Ablenkung). <see cref="Tick"/> liefert false, wenn sie vorbei ist.
    /// Ablenkungen kosten den Auftrag, falls niemand rechtzeitig stupst.
    /// </summary>
    public abstract class Activity
    {
        public virtual bool IsDistraction => true;
        public abstract string Label { get; }
        public abstract bool Tick(Simulation sim, Errling e, float dt);
    }

    public sealed class SleepActivity : Activity
    {
        private float _slept;
        public bool Asleep { get; private set; }
        /// <summary>Gewähltes Schlafhaus (null, wenn es keines gibt).</summary>
        public Building Home { get; private set; }
        public float HoursSlept => _slept / Balance.SecondsPerGameHour;
        public override bool IsDistraction => false;
        public override string Label => Asleep ? Loc.T("schläft") : Loc.T("geht heim");

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            if (!Asleep)
            {
                if (Home == null || Home.Destroyed) Home = sim.FindHome(e);
                // Jeder hat sein eigenes Plätzchen vor der Tür.
                var bed = Home == null ? e.Position
                    : Home.Door + new Vec2((e.Id % 4 - 1.5f) * 0.65f, -0.2f - e.Id / 4 % 3 * 0.55f);
                if (Home != null && !sim.Map.IsWalkable(bed.ToCell())) bed = Home.Door;
                if (Home == null || sim.MoveTowards(e, bed, Balance.WalkSpeed, dt))
                {
                    Asleep = true;
                    sim.Eat(e, Home);
                }
                return true;
            }
            _slept += dt * (e.Trait == Trait.Fruehaufsteher ? 1.35f : e.Trait == Trait.Schlafmuetze ? 0.7f : 1f);
            if (HoursSlept < Balance.SleepHours) return true;
            e.Tiredness = 0;
            e.Monotony = 0;
            e.ChangeMood(6);
            sim.WokeUp(e, rested: true);
            return false;
        }
    }

    /// <summary>Zwei Tratschende stehen beisammen.</summary>
    public sealed class GossipActivity : Activity
    {
        public readonly Errling Partner;
        private float _left;
        public GossipActivity(Errling partner, float seconds) { Partner = partner; _left = seconds; }
        public override string Label => Loc.T("tratscht mit ") + Partner.Name;
        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            e.Facing = Partner.Position - e.Position;
            _left -= dt;
            if (_left > 0) return true;
            e.RumorSeconds = Balance.RumorSeconds;
            return false;
        }
    }

    public sealed class WatchAnimalActivity : Activity
    {
        private readonly Animal _animal;
        private float _left = 22f;
        public WatchAnimalActivity(Animal animal) { _animal = animal; }
        public override string Label => _animal.Kind == AnimalKind.Storch ? Loc.T("guckt dem Storch nach") : Loc.T("jagt einen Schmetterling");
        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            _left -= dt;
            if (Vec2.Distance(e.Position, _animal.Position) > 1f && !_animal.Gone)
                Follow(sim, e, dt);
            e.ChangeMood(dt * 0.3f);
            return _left > 0 && !_animal.Gone;
        }

        /// <summary>Tiere fliegen, Errlinge nicht: Am Ufer bleibt er stehen und guckt nur noch.</summary>
        private void Follow(Simulation sim, Errling e, float dt)
        {
            var before = e.Position;
            sim.MoveTowards(e, _animal.Position, Balance.WalkSpeed * 0.8f, dt);
            if (sim.Map.IsWalkable(e.Position.ToCell()) || !sim.Map.IsWalkable(before.ToCell())) return;
            e.Position = before;
            e.Path = null;
            e.Moving = false;
        }
    }

    public sealed class DaydreamActivity : Activity
    {
        private float _left = 18f;
        public override string Label => Loc.T("träumt vor sich hin");
        public override bool Tick(Simulation sim, Errling e, float dt) => (_left -= dt) > 0;
    }

    /// <summary>Weglaufen: nach Schreck oder weil die Arbeit zu lange klemmt.</summary>
    public sealed class PanicActivity : Activity
    {
        private readonly Vec2 _goal;
        private readonly string _label;
        private float _left;
        public PanicActivity(Vec2 goal, string label, float seconds = 14f) { _goal = goal; _label = label; _left = seconds; }
        public override string Label => _label;
        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            sim.MoveTowards(e, _goal, Balance.WalkSpeed * 1.3f, dt);
            return (_left -= dt) > 0;
        }
    }
}
