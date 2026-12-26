using System;

namespace Errlings.Sim
{
    /// <summary>Basis für Aufträge an einem Gebäude: hingehen und dort bleiben.</summary>
    public abstract class BuildingJob : Job
    {
        protected readonly Building Target;
        protected BuildingJob(Building target) { Target = target; }

        /// <summary>Steht das Haus noch und ist der Platz frei?</summary>
        protected bool Vacant(Simulation sim, int places) => !Target.Destroyed && sim.CountJobs(Target, Kind) < places;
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
        public override Job Again(Simulation sim, Errling e) =>
            (!Target.IsComplete || Target.IsDamaged) && Vacant(sim, Target.Type.MaxBuilders) ? new BuildJob(Target) : null;
        public override JobKind Kind => JobKind.Build;
        public override string Label => (Target.IsComplete ? Loc.T("repariert: ") : Loc.T("baut: ")) + Target.Type.Name;

        protected override bool AtWork(Simulation sim, Errling e, float dt)
        {
            if (Target.IsComplete) return Repair(sim, e, dt);
            if (!Target.HasAllMaterials) return true;
            e.Working = true;
            float step = dt * e.Efficiency / Target.Type.BuildSeconds;
            Target.Progress += step;
            Target.Health = System.Math.Min(Target.Type.Health,
                Target.Health + step * Target.Type.Health * (1f - Balance.BuildHealthStart));
            if (Target.IsComplete) sim.FinishBuilding(Target);
            return true;
        }

        /// <summary>Flickt ein beschädigtes Haus, sobald das Material da ist und nicht mehr darauf eingeschlagen wird.</summary>
        private bool Repair(Simulation sim, Errling e, float dt)
        {
            if (Target.Health >= Target.Type.Health) return false;
            if (!Target.HasRepairMaterials || Target.SinceHit < 8f) return true;
            e.Working = true;
            Target.Health += dt * e.Efficiency / Target.Type.BuildSeconds * Target.Type.Health;
            if (Target.Health < Target.Type.Health) return true;
            Target.Health = Target.Type.Health;
            foreach (var g in Goods.All) Target.Materials.TryRemove(g, Target.Materials[g]);
            sim.Emit(SimEventKind.Repaired, Target.Center, Target.Faction, Target.Id);
            return false;
        }
    }

    /// <summary>Steht oben im Wachturm; nur dann wirft der Turm.</summary>
    public sealed class GuardJob : BuildingJob
    {
        public GuardJob(Building target) : base(target) { }
        public override Job Again(Simulation sim, Errling e) =>
            Vacant(sim, Target.Type.MaxWorkers) ? new GuardJob(Target) : null;
        public override JobKind Kind => JobKind.Guard;
        public override string Label => Loc.T("hält Wache");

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
        public override Job Again(Simulation sim, Errling e) =>
            Vacant(sim, Target.Type.MaxWorkers) ? new WorkshopJob(Target) : null;
        public override JobKind Kind => JobKind.Workshop;
        public override string Label =>
            _chasing ? Loc.T("jagt Kaningos vom Feld") :
            Target.Type.Kind == BuildingKind.Field ? (Target.Poor ? Loc.T("bestellt mageren Boden") : Loc.T("bestellt das Feld")) : Loc.T("arbeitet: ") + Target.Type.Name;

        private bool _chasing;

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            _chasing = !Target.Destroyed && Target.Hares >= Balance.HaresToRuin && Target.Covers(e.Position, 0.3f);
            if (!_chasing) return base.Tick(sim, e, dt);
            // Zu viele Hasen: Der Bauer rennt nur noch dem nächsten hinterher und ärgert sich.
            Hare nearest = null;
            foreach (var h in sim.Hares.Hares)
                if (h.Field == Target && h.OnField &&
                    (nearest == null || Vec2.Distance(h.Position, e.Position) < Vec2.Distance(nearest.Position, e.Position))) nearest = h;
            if (nearest != null)
            {
                sim.MoveTowards(e, nearest.Position, Balance.WalkSpeed, dt);
                // Kurz vor dem Zupacken hüpft der Hase quer übers Feld.
                if (Vec2.Distance(e.Position, nearest.Position) < 0.45f) nearest.Goal = null;
            }
            e.ChangeMood(-Balance.ChaseMoodPerSecond * dt);
            return true;
        }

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
            Target.Production += dt * e.Efficiency / (recipe.Seconds * (Target.Poor ? Balance.PoorSoilSlowdown : 1f))
                                * Math.Max(0f, 1f - Target.Hares / (float)Balance.HaresToRuin);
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
        /// <summary>Was eine Ausbildung kostet.</summary>
        public static readonly GoodsBag Cost = new GoodsBag((Good.Plank, 3), (Good.Bread, 2));
        private float _trained;
        private bool _paid;
        public TrainJob(Building target) : base(target) { }
        public override Job Again(Simulation sim, Errling e) =>
            !e.IsFighter && Vacant(sim, Target.Type.MaxWorkers) ? new TrainJob(Target) : null;
        public override JobKind Kind => JobKind.Train;
        public override string Label => Loc.T("übt das Raufen");

        protected override bool AtWork(Simulation sim, Errling e, float dt)
        {
            if (e.IsFighter) return false;
            if (!_paid)
            {
                if (!Target.Inputs.Contains(Cost)) return true;
                foreach (var (good, n) in Cost.Items()) Target.Inputs.TryRemove(good, n);
                _paid = true;
            }
            e.Working = true;
            _trained += dt * e.Efficiency;
            if (_trained < 30f) return true;
            e.IsFighter = true;
            e.PaidSeconds = Balance.PaySeconds;
            _paid = false;
            sim.Emit(SimEventKind.Trained, e.Position, e.Faction, e.Id);
            return false;
        }

        public override void Abort(Simulation sim, Errling e)
        {
            // Abgebrochene Ausbildung: Das Material bleibt in der Schule.
            if (!_paid) return;
            foreach (var (good, n) in Cost.Items()) Target.Inputs.Add(good, n);
            _paid = false;
        }
    }
}
