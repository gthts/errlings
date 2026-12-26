namespace Errlings.Sim
{
    /// <summary>
    /// Ein Raufbold wacht über ein Feld: Er läuft mit ausgebreiteten Armen hin und her, und kein Hasen-Känguru
    /// traut sich heran. Kommt lange keines vorbei, wird ihm das fad.
    /// </summary>
    public sealed class FieldGuardJob : BuildingJob
    {
        private bool _right;
        private float _quiet;
        public FieldGuardJob(Building target) : base(target) { }
        public override Job Again(Simulation sim, Errling e) =>
            !Target.Fenced && Vacant(sim, 1) ? new FieldGuardJob(Target) : null;
        public override JobKind Kind => JobKind.FieldGuard;
        public override string Label => Loc.T("wacht über das Feld");
        /// <summary>Steht er auf dem Feld und fuchtelt?</summary>
        public bool OnDuty { get; private set; }

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            if (Target.Destroyed) return false;
            float half = Target.Type.Size * 0.4f;
            var goal = Target.Center + new Vec2(_right ? half : -half, 0);
            if (sim.MoveTowards(e, goal, Balance.WalkSpeed * 0.7f, dt)) _right = !_right;
            OnDuty = Target.Covers(e.Position, 0.3f);
            // Er läuft seitwärts, die Arme quer zum Weg: So sieht man sie ausgebreitet.
            if (OnDuty) e.Facing = new Vec2(0, -1);
            if (OnDuty) AtWork(sim, e, dt);
            return true;
        }

        protected override bool AtWork(Simulation sim, Errling e, float dt)
        {
            _quiet += dt;
            foreach (var h in sim.Hares.Hares)
                if (Vec2.Distance(h.Position, Target.Center) < Balance.GuardSightRange)
                {
                    _quiet = 0;
                    if (!h.Fleeing) sim.Hares.Scare(sim, h, Target.Center);
                }
            if (_quiet > Balance.GuardBoredSeconds) e.ChangeMood(-Balance.GuardBoredomPerSecond * dt);
            return true;
        }
    }
}
