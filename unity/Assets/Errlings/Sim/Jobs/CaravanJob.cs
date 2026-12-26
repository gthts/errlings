namespace Errlings.Sim
{
    /// <summary>Karawane: Güter im Lager abholen, zum Hafen bringen, auf das Gold warten, heimtragen.</summary>
    public sealed class CaravanJob : Job
    {
        private enum Step { Load, Out, Wait, Home }
        private readonly Building _harbor;
        private Step _step = Step.Load;
        private Building _store;
        private float _wait;
        private int _value;

        public CaravanJob(Building harbor) { _harbor = harbor; }
        public override JobKind Kind => JobKind.Caravan;
        public override Building Building => _harbor;
        public override string Label => Loc.T("führt eine Karawane");
        public override Job Again(Simulation sim, Errling e) => _harbor.Destroyed ? null : new CaravanJob(_harbor);
        /// <summary>True, solange der Bollerwagen mitgezogen wird.</summary>
        public bool HasCart => _step == Step.Out || _step == Step.Wait;

        // Überschüsse zuerst; Essen wird nur im Überfluss verkauft.
        private static readonly Good[] Tradable = { Good.Plank, Good.Stone, Good.SmokedFish, Good.Bread, Good.Grain };

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            switch (_step)
            {
                case Step.Load:
                    if (_store == null || _store.Destroyed)
                        _store = sim.NearestBuilding(e.Faction, e.Position, b => b.IsComplete && TradableIn(b) >= Balance.CaravanGoods);
                    if (_store == null) { sim.Complain(e, Loc.T("Zu wenig Waren für die Karawane")); return true; }
                    if (!sim.MoveTowards(e, _store.Door, Balance.WalkSpeed, dt)) return true;
                    if (TradableIn(_store) < Balance.CaravanGoods) { _store = null; return true; }
                    int left = Balance.CaravanGoods;
                    _value = 0;
                    foreach (var g in Tradable)
                    {
                        int n = System.Math.Min(left, _store.Stored[g]);
                        _store.Stored.TryRemove(g, n);
                        _value += n * (g == Good.Grain ? 1 : 2);
                        left -= n;
                    }
                    _step = Step.Out;
                    return true;
                case Step.Out:
                    if (sim.MoveTowards(e, _harbor.Door, Balance.CarrySpeed, dt))
                    {
                        _step = Step.Wait; _wait = Balance.CaravanSeconds;
                        sim.Emit(SimEventKind.ShipHorn, _harbor.Center, e.Faction, _harbor.Id);
                    }
                    return true;
                case Step.Wait:
                    _wait -= dt;
                    if (_wait > 0) return true;
                    e.Carried = Good.Gold;
                    e.CarriedCount = System.Math.Max(1, _value / 2);
                    _step = Step.Home;
                    _store = null;
                    return true;
                default:
                    if (_store == null || _store.Destroyed)
                        _store = sim.NearestBuilding(e.Faction, e.Position, b => b.Type.Kind == BuildingKind.TownHall);
                    if (_store == null) return false;
                    if (sim.MoveTowards(e, _store.Door, Balance.CarrySpeed, dt))
                    {
                        _store.Stored.Add(Good.Gold, e.CarriedCount);
                        sim.Emit(SimEventKind.Gold, _store.Center, e.Faction, _store.Id);
                        e.CarriedCount = 0;
                        _step = Step.Load;
                        _store = null;
                    }
                    return true;
            }
        }

        private static int TradableIn(Building b)
        {
            int n = 0;
            foreach (var g in Tradable) n += b.Stored[g];
            return n;
        }
    }
}
