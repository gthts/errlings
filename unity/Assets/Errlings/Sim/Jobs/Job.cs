namespace Errlings.Sim
{
    public enum JobKind { Idle, Lumber, Mine, Fish, Workshop, Build, Carrier, Caravan, Fight, Train, Guard, FieldGuard }

    /// <summary>
    /// Arbeitsauftrag, den der Spieler durch Absetzen erteilt. Jede Unterklasse steuert ihren Errling
    /// selbst; <see cref="Tick"/> liefert false, wenn der Auftrag erledigt oder unmöglich ist.
    /// </summary>
    public abstract class Job
    {
        public abstract JobKind Kind { get; }
        public abstract string Label { get; }
        /// <summary>Gebäude, zu dem der Auftrag gehört (für Belegungsgrenzen), sonst null.</summary>
        public virtual Building Building => null;
        public abstract bool Tick(Simulation sim, Errling e, float dt);
        /// <summary>Derselbe Auftrag noch einmal, oder null, wenn er nicht mehr geht.</summary>
        public virtual Job Again(Simulation sim, Errling e) => null;
        /// <summary>Wird gerufen, wenn der Errling den Auftrag verliert (Zusagen freigeben).</summary>
        public virtual void Abort(Simulation sim, Errling e) { }
    }

    /// <summary>Nichts zu tun: ein bisschen herumschlendern.</summary>
    public sealed class IdleJob : Job
    {
        private Vec2? _goal;
        private float _wait = 2f;
        public override JobKind Kind => JobKind.Idle;
        public override string Label => Loc.T("hat nichts zu tun");

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            if (_goal.HasValue)
            {
                if (sim.MoveTowards(e, _goal.Value, Balance.WalkSpeed * 0.5f, dt)) _goal = null;
                return true;
            }
            _wait -= dt;
            if (_wait <= 0)
            {
                _wait = sim.Rng.Range(2f, 7f);
                var g = e.Position + new Vec2(sim.Rng.Range(-1.5f, 1.5f), sim.Rng.Range(-1.5f, 1.5f));
                if (sim.Map.IsWalkable(g.ToCell())) _goal = g;
            }
            return true;
        }
    }
}
