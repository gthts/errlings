namespace Errlings.Sim
{
    /// <summary>Sammeln: Fundstelle suchen, abbauen, zum nächsten Lager tragen, wiederholen.</summary>
    public abstract class GatherJob : Job
    {
        private enum Step { Find, Walk, Work, Deliver }
        private Step _step = Step.Find;
        private float _work;
        private Building _store;
        protected Vec2 Spot;

        protected abstract Good Product { get; }
        protected abstract float Seconds { get; }
        protected virtual int Load => 1;

        protected abstract bool FindSpot(Simulation sim, Errling e, out Vec2 stand);
        protected virtual bool SpotStillValid(Simulation sim) => true;
        protected virtual void Harvest(Simulation sim) { }
        /// <summary>Während der Arbeit, z. B. um sich zur Fundstelle zu drehen.</summary>
        protected virtual void Working(Errling e) { }

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            switch (_step)
            {
                case Step.Find:
                    if (e.CarriedCount > 0) { _step = Step.Deliver; return true; }
                    if (!FindSpot(sim, e, out Spot)) return false;
                    _step = Step.Walk;
                    return true;
                case Step.Walk:
                    if (!SpotStillValid(sim)) { _step = Step.Find; return true; }
                    if (sim.MoveTowards(e, Spot, Balance.WalkSpeed, dt)) { _step = Step.Work; _work = 0; }
                    return true;
                case Step.Work:
                    if (!SpotStillValid(sim)) { _step = Step.Find; return true; }
                    // Wer inzwischen woanders steht (abgelenkt, zurückgestupst), geht erst wieder hin.
                    if (Vec2.Distance(e.Position, Spot) > 0.3f) { _step = Step.Walk; return true; }
                    e.Working = true;
                    Working(e);
                    _work += dt * e.Efficiency;
                    if (_work >= Seconds)
                    {
                        Harvest(sim);
                        e.Carried = Product;
                        e.CarriedCount = Load;
                        sim.Emit(SimEventKind.Harvested, e.Position, e.Faction, e.Id);
                        _step = Step.Deliver;
                        _store = null;
                    }
                    return true;
                default:
                    if (_store == null || _store.Destroyed || !Accepts(_store) && _store.Demand(Product) == 0)
                    {
                        // Sind die Lager voll, geht die Last dorthin, wo sie gebraucht wird.
                        _store = FindStore(sim, e) ?? sim.NearestBuilding(e.Faction, e.Position, b => b.Demand(Product) > 0);
                        if (_store == null) { sim.Complain(e, Loc.T("Kein Platz im Lager")); return true; }
                    }
                    if (sim.MoveTowards(e, _store.Door, Balance.CarrySpeed, dt))
                    {
                        _store.Receive(e.Carried, e.CarriedCount);
                        e.CarriedCount = 0;
                        _step = Step.Find;
                    }
                    return true;
            }
        }

        private bool Accepts(Building b) => b.FreeStorage(Product) > 0;

        protected virtual Building FindStore(Simulation sim, Errling e) =>
            sim.NearestBuilding(e.Faction, e.Position, Accepts);
    }

    public sealed class LumberJob : GatherJob
    {
        private ResourceNode _tree;
        private Vec2 _anchor;
        public LumberJob(Vec2 anchor) { _anchor = anchor; }
        public override Job Again(Simulation sim, Errling e) => new LumberJob(_anchor);
        public override JobKind Kind => JobKind.Lumber;
        public override string Label => Loc.T("fällt Bäume");
        protected override Good Product => Good.Log;
        protected override float Seconds => 7f;

        protected override bool FindSpot(Simulation sim, Errling e, out Vec2 stand)
        {
            _tree = sim.Map.NearestNode(NodeKind.Tree, _anchor, 9f);
            stand = _tree != null ? _tree.Cell.Center + new Vec2(0.3f, -0.2f) : default;
            if (_tree != null) _anchor = _tree.Cell.Center;
            return _tree != null;
        }

        protected override bool SpotStillValid(Simulation sim) => _tree != null && _tree.Usable;

        protected override void Harvest(Simulation sim)
        {
            if (--_tree.Amount <= 0) sim.FellTree(_tree);
        }
    }

    public sealed class MineJob : GatherJob
    {
        private ResourceNode _rock;
        private Vec2 _anchor;
        public MineJob(Vec2 anchor) { _anchor = anchor; }
        public override Job Again(Simulation sim, Errling e) => new MineJob(_anchor);
        public override JobKind Kind => JobKind.Mine;
        public override string Label => Loc.T("klopft Steine");
        protected override Good Product => Good.Stone;
        protected override float Seconds => 9f;

        protected override bool FindSpot(Simulation sim, Errling e, out Vec2 stand)
        {
            _rock = sim.Map.NearestNode(NodeKind.Rock, _anchor, 9f);
            stand = default;
            if (_rock == null) return false;
            var cell = sim.Map.FindNear(_rock.Cell, 2, sim.Map.IsWalkable);
            if (cell == null) return false;
            var c = _rock.Cell.Center;
            var n = cell.Value.Center;
            stand = new Vec2(c.X + (n.X - c.X) * 0.65f, c.Y + (n.Y - c.Y) * 0.65f);
            _anchor = c;
            return true;
        }

        protected override bool SpotStillValid(Simulation sim) => _rock != null && _rock.Usable;

        protected override void Harvest(Simulation sim)
        {
            if (--_rock.Amount <= 0) sim.Map.RemoveNode(_rock);
        }
    }

    public sealed class FishJob : GatherJob
    {
        private readonly Vec2 _shore;
        public Vec2 Water { get; }
        public FishJob(Vec2 shore, Vec2 water) { _shore = shore; Water = water; }
        public override Job Again(Simulation sim, Errling e) => new FishJob(_shore, Water);
        public override JobKind Kind => JobKind.Fish;
        public override string Label => Loc.T("angelt");
        protected override Good Product => Good.Fish;
        protected override float Seconds => 11f;

        protected override bool FindSpot(Simulation sim, Errling e, out Vec2 stand)
        {
            stand = _shore;
            return true;
        }

        protected override void Working(Errling e) => e.Facing = Water - e.Position;
        protected override void Harvest(Simulation sim) => sim.Emit(SimEventKind.Splash, Water, -1, 0);

        // Zuerst zur Fischerhütte, sonst ins Lager.
        protected override Building FindStore(Simulation sim, Errling e) =>
            sim.NearestBuilding(e.Faction, e.Position, b => b.Type.Kind == BuildingKind.FisherHut && b.IsComplete && b.Demand(Good.Fish) > 0)
            ?? base.FindStore(sim, e);
    }
}
