namespace Errlings.Sim
{
    /// <summary>Basis für Aufträge an einem Gebäude: hingehen und dort bleiben.</summary>
    public abstract class BuildingJob : Job
    {
        protected readonly Building Target;
        protected BuildingJob(Building target) { Target = target; }
        public override Building Building => Target;

        /// <summary>Stehplatz rund um bzw. auf dem Gebäude, je Errling verschieden.</summary>
        protected Vec2 Station(Errling e)
        {
            float a = e.Id * 2.4f;
            float r = Target.Type.Size * 0.5f;
            if (Target.Type.Walkable)
                return Target.Center + new Vec2((float)System.Math.Cos(a) * r * 0.55f, (float)System.Math.Sin(a) * r * 0.55f);
            return Target.Door + new Vec2(((e.Id % 3) - 1) * 0.55f, -0.05f * (e.Id % 2));
        }

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            if (Target.Destroyed) return false;
            if (!sim.MoveTowards(e, Station(e), Balance.WalkSpeed, dt)) return true;
            e.Facing = Target.Center - e.Position;
            return AtWork(sim, e, dt);
        }

        protected abstract bool AtWork(Simulation sim, Errling e, float dt);
    }

    /// <summary>Baut an einer Baustelle, sobald das Material vollständig geliefert ist.</summary>
    public sealed class BuildJob : BuildingJob
    {
        public BuildJob(Building target) : base(target) { }
        public override JobKind Kind => JobKind.Build;
        public override string Label => "baut: " + Target.Type.Name;

        protected override bool AtWork(Simulation sim, Errling e, float dt)
        {
            if (Target.IsComplete) return false;
            if (!Target.HasAllMaterials) return true;
            e.Working = true;
            float step = dt * e.Efficiency / Target.Type.BuildSeconds;
            Target.Progress += step;
            Target.Health = System.Math.Min(Target.Type.Health,
                Target.Health + step * Target.Type.Health * (1f - Balance.BuildHealthStart));
            if (Target.IsComplete) sim.FinishBuilding(Target);
            return true;
        }
    }

    /// <summary>Steht oben im Wachturm; nur dann wirft der Turm.</summary>
    public sealed class GuardJob : BuildingJob
    {
        public GuardJob(Building target) : base(target) { }
        public override JobKind Kind => JobKind.Guard;
        public override string Label => "hält Wache";

        protected override bool AtWork(Simulation sim, Errling e, float dt)
        {
            e.InTower = true;
            return true;
        }
    }

    /// <summary>Arbeitet in einer Werkstatt oder auf einem Feld nach dem Rezept des Gebäudes.</summary>
    public sealed class WorkshopJob : BuildingJob
    {
        public WorkshopJob(Building target) : base(target) { }
        public override JobKind Kind => JobKind.Workshop;
        public override string Label =>
            Target.Type.Kind == BuildingKind.Field ? "bestellt das Feld" : "arbeitet: " + Target.Type.Name;

        protected override bool AtWork(Simulation sim, Errling e, float dt)
        {
            var recipe = Target.Type.Recipe;
            if (!Target.IsComplete || recipe == null) return false;
            if (Target.Production < 0)
            {
                if (Target.Outputs[recipe.Output] + recipe.Amount > Target.Type.OutputCapacity) return true;
                if (!Target.Inputs.Contains(recipe.Inputs)) return true;
                foreach (var (good, n) in recipe.Inputs.Items()) Target.Inputs.TryRemove(good, n);
                Target.Production = 0;
            }
            e.Working = true;
            Target.Production += dt * e.Efficiency / recipe.Seconds;
            if (Target.Production >= 1f)
            {
                Target.Production = -1f;
                Target.Outputs.Add(recipe.Output, recipe.Amount);
                sim.Emit(SimEventKind.Produced, Target.Center, Target.Faction, Target.Id);
            }
            return true;
        }
    }

    /// <summary>Ausbildung zum Raufbold: ein Weilchen üben, dann dauerhaft kampfstark.</summary>
    public sealed class TrainJob : BuildingJob
    {
        private float _trained;
        public TrainJob(Building target) : base(target) { }
        public override JobKind Kind => JobKind.Train;
        public override string Label => "übt das Raufen";

        protected override bool AtWork(Simulation sim, Errling e, float dt)
        {
            if (e.IsFighter) return false;
            e.Working = true;
            _trained += dt * e.Efficiency;
            if (_trained < 30f) return true;
            e.IsFighter = true;
            sim.Emit(SimEventKind.Trained, e.Position, e.Faction, e.Id);
            return false;
        }
    }
}
