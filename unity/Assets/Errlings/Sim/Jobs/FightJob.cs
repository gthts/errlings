namespace Errlings.Sim
{
    /// <summary>Greift den nächsten Gegner oder das nächste gegnerische Gebäude in der Umgebung an.</summary>
    public sealed class FightJob : Job
    {
        private Vec2 _post;
        private float _attack;
        private float _calm;
        public FightJob(Vec2 post) { _post = post; }
        public override JobKind Kind => JobKind.Fight;
        public override string Label => "rauft";

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            float range = Balance.AttackRange;
            var foe = sim.NearestErrling(1 - e.Faction, e.Position, range, x => x.HeldBy < 0 && !x.IsChild);
            var house = sim.NearestBuilding(1 - e.Faction, e.Position,
                b => b.Type.Kind != BuildingKind.Harbor && b.DistanceTo(e.Position) <= range);
            if (foe != null && (house == null || Vec2.Distance(e.Position, foe.Position) < house.DistanceTo(e.Position) + 2f))
                house = null;
            if (foe == null && house == null)
            {
                sim.MoveTowards(e, _post, Balance.WalkSpeed, dt);
                _calm += dt;
                return _calm < 20f;
            }
            _calm = 0;
            float damage = (e.IsFighter ? 4f : 1.1f) * e.Efficiency;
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
            _attack -= dt;
            if (_attack > 0) return true;
            _attack = 1f;
            sim.Emit(SimEventKind.Throw, e.Position, e.Faction, e.Id, house != null ? house.Center : foe.Position);
            if (house != null) sim.DamageBuilding(house, damage);
            else sim.DamageErrling(foe, damage);
            return true;
        }
    }
}
