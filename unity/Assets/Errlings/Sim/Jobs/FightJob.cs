namespace Errlings.Sim
{
    /// <summary>
    /// Greift den nächsten Gegner oder das nächste gegnerische Gebäude an: in der eigenen Umgebung (Notwehr,
    /// Überfall) oder im Umkreis einer <see cref="RaidMark"/>.
    /// </summary>
    public sealed class FightJob : Job
    {
        private readonly Vec2 _post;
        private readonly Job _before;
        private float _attack;
        private float _calm;
        private float _askRation;

        /// <summary>Marke, der dieser Einsatz gilt, oder null.</summary>
        public RaidMark Mark { get; }
        /// <summary>Womit er sich gerade anlegt: true = Gerangel mit einem Errling.</summary>
        public bool Scuffling { get; private set; }

        public FightJob(Vec2 post) { _post = post; }
        public FightJob(RaidMark mark, Job before) { Mark = mark; _post = mark.Position; _before = before; }

        public override JobKind Kind => JobKind.Fight;
        public override string Label => Loc.T("rauft");

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            Scuffling = false;
            if (Mark != null && Mark.Removed) { Resume(sim, e); return true; }

            // Wer zur Marke zieht, nimmt ein Brot mit.
            if (Mark != null && e.RationSeconds <= 0 && (_askRation -= dt) <= 0)
            {
                _askRation = 10f;
                if (sim.TakeFood(e.Faction, e.Position, out _)) e.RationSeconds = Balance.RationSeconds;
                else sim.Complain(e, Loc.T("Ohne Proviant: halbe Kraft"));
            }

            float range = Balance.AttackRange;
            var foe = sim.NearestErrling(1 - e.Faction, e.Position, range, x => x.HeldBy < 0 && !x.IsChild && !x.InTower);
            var house = sim.NearestBuilding(1 - e.Faction, e.Position,
                b => b.Type.Kind != BuildingKind.Harbor && b.DistanceTo(e.Position) <= range);
            if (Mark != null)
            {
                // Zuerst hin zur Marke; dort zählt, was in ihrem Umkreis liegt.
                bool there = Vec2.Distance(e.Position, Mark.Position) <= RaidMark.Radius;
                foe = sim.NearestErrling(1 - e.Faction, Mark.Position, RaidMark.Radius, x => x.HeldBy < 0 && !x.IsChild && !x.InTower)
                      ?? (there ? null : foe != null && Vec2.Distance(e.Position, foe.Position) < 1.5f ? foe : null);
                house = sim.NearestBuilding(1 - e.Faction, Mark.Position,
                    b => b.Type.Kind != BuildingKind.Harbor && b.DistanceTo(Mark.Position) <= RaidMark.Radius);
            }
            if (foe != null && (house == null || Vec2.Distance(e.Position, foe.Position) < house.DistanceTo(e.Position) + 2f))
                house = null;
            if (foe == null && house == null)
            {
                sim.MoveTowards(e, _post, Balance.WalkSpeed, dt);
                _calm += dt;
                return Mark != null || _calm < 20f;
            }
            _calm = 0;
            // Raufbolde werfen doppelt so oft wie gewöhnliche Errlinge.
            float pause = e.IsFighter ? 0.7f : 1.4f;
            float damage = (e.IsFighter ? 3f : 1.5f) * e.Efficiency;
            if (Mark != null && e.RationSeconds <= 0) damage *= Balance.HungryFighting;
            float reach = e.IsFighter ? 2.2f : 0.9f;
            bool near = house != null ? house.DistanceTo(e.Position) <= reach : Vec2.Distance(e.Position, foe.Position) <= reach;
            if (!near)
            {
                var goal = house != null ? sim.ApproachPoint(house, e.Position) : foe.Position;
                sim.MoveTowards(e, goal, Balance.WalkSpeed, dt);
                return true;
            }
            e.Working = true;
            e.Moving = false;
            e.Facing = (house != null ? house.Center : foe.Position) - e.Position;
            Scuffling = house == null;
            _attack -= dt;
            if (_attack > 0) return true;
            _attack = pause;
            sim.Emit(house != null ? SimEventKind.Batter : SimEventKind.Throw, e.Position, e.Faction, e.Id,
                house != null ? house.Center : foe.Position);
            if (house != null) sim.DamageBuilding(house, damage);
            else sim.DamageErrling(foe, damage);
            return true;
        }

        /// <summary>Marke weg: zurück an die alte Arbeit, sofern es die noch gibt.</summary>
        private void Resume(Simulation sim, Errling e)
        {
            var old = _before;
            bool possible = old != null && (old.Building == null || !old.Building.Destroyed);
            sim.SetJob(e, possible ? old : new IdleJob());
        }
    }
}
