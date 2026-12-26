namespace Errlings.Sim
{
    /// <summary>
    /// Bote: bringt Waren dorthin, wo sie fehlen. Mit <c>source</c> holt er nur dort ab, sonst sucht er
    /// selbst. Der Lieferfaden des Quellgebäudes hat Vorrang.
    /// </summary>
    public sealed class CarrierJob : Job
    {
        private readonly Building _source;
        private Building _from, _to;
        private Good _good;
        private int _amount;
        private float _idle;
        /// <summary>Abschlag in Feldern Weg: je kleiner, desto dringender.</summary>
        private const int SitePriority = -40, LinePriority = -60;

        public CarrierJob(Building source) { _source = source; }
        public override JobKind Kind => JobKind.Carrier;
        public override Building Building => _source;
        public override Job Again(Simulation sim, Errling e) =>
            _source != null && _source.Destroyed ? null : new CarrierJob(_source);
        public override string Label => _source == null ? Loc.T("bringt Waren") : Loc.T("trägt aus: ") + _source.Type.Name;

        public override bool Tick(Simulation sim, Errling e, float dt)
        {
            if (_source != null && _source.Destroyed) return false;
            if (_to != null && _to.Destroyed) Release(e);

            if (e.CarriedCount > 0)
            {
                if (_to == null)
                {
                    _to = sim.NearestBuilding(e.Faction, e.Position, b => b.Demand(e.Carried) > 0)
                          ?? sim.NearestBuilding(e.Faction, e.Position, b => b.FreeStorage(e.Carried) > 0)
                          // Alles voll: obendrauf legen. Sonst stünde der Bote für immer mit seiner Last da
                          // und belieferte auch keine Baustelle mehr.
                          ?? sim.NearestBuilding(e.Faction, e.Position, b => b.IsComplete && !b.IsDamaged && b.Type.Stores(e.Carried));
                    if (_to == null) { sim.Complain(e, Loc.T("Kein Platz im Lager")); return true; }
                    _good = e.Carried; _amount = e.CarriedCount;
                    _to.Incoming.Add(_good, _amount);
                }
                if (sim.MoveTowards(e, _to.Door, Balance.CarrySpeed, dt))
                {
                    _to.Incoming.Add(_good, -_amount);
                    _to.Receive(e.Carried, e.CarriedCount);
                    sim.Emit(SimEventKind.Delivered, _to.Center, e.Faction, _to.Id, detail: (int)e.Carried);
                    e.CarriedCount = 0;
                    _to = null;
                }
                return true;
            }

            if (_from == null)
            {
                _idle -= dt;
                if (_idle > 0)
                {
                    if (_source != null) sim.MoveTowards(e, _source.Door, Balance.WalkSpeed, dt);
                    return true;
                }
                if (!Plan(sim, e)) { _idle = 2f; return true; }
            }

            if (_from.Destroyed || Available(_from, _good) == 0) { Release(e); return true; }
            if (sim.MoveTowards(e, _from.Door, Balance.WalkSpeed, dt))
            {
                int take = System.Math.Min(_amount, Available(_from, _good));
                if (!_from.Outputs.TryRemove(_good, take)) _from.Stored.TryRemove(_good, take);
                _to.Incoming.Add(_good, take - _amount);
                _amount = take;
                e.Carried = _good;
                e.CarriedCount = take;
                _from = null;
            }
            return true;
        }

        private static int Available(Building b, Good g) => b.Outputs[g] > 0 ? b.Outputs[g] : b.Stored[g];

        /// <summary>Wählt Abholort, Ware und Ziel.</summary>
        private bool Plan(Simulation sim, Errling e)
        {
            Building bestFrom = null, bestTo = null;
            Good bestGood = default;
            float bestScore = float.MaxValue;
            foreach (var from in sim.Buildings)
            {
                if (from.Faction != e.Faction || !from.IsComplete) continue;
                if (_source != null && from != _source) continue;
                foreach (var g in Goods.All)
                {
                    bool output = from.Outputs[g] > 0;
                    bool stored = from.Stored[g] > 0;
                    if (!output && !stored) continue;
                    var to = from.DeliveryTarget;
                    int priority = 0;
                    if (to == null || to.Destroyed || (to.Demand(g) == 0 && to.FreeStorage(g) == 0))
                    {
                        // Baustellen zuerst, auch wenn eine Werkstatt näher liegt: Die hat immer Bedarf,
                        // sonst käme beim Bau nie etwas an.
                        to = sim.NearestBuilding(e.Faction, from.Center, b => b != from && !b.IsComplete && b.Demand(g) > 0);
                        if (to != null) priority = SitePriority;
                        else to = sim.NearestBuilding(e.Faction, from.Center, b => b != from && b.Demand(g) > 0);
                    }
                    // Ein gespannter Faden zu jemandem, der wartet, geht allem anderen vor.
                    else if (to.Demand(g) > 0) priority = LinePriority;
                    // Nur fertige Ausgaben wandern ohne Bedarf ins Lager, sonst pendelt man sinnlos.
                    if (to == null && output)
                    {
                        to = sim.NearestBuilding(e.Faction, from.Center, b => b != from && b.FreeStorage(g) > 0);
                        priority = 15;
                    }
                    if (to == null) continue;
                    float score = Vec2.Distance(e.Position, from.Center) + Vec2.Distance(from.Center, to.Center) + priority;
                    if (output) score -= from.Outputs[g] * 2;
                    if (score < bestScore) { bestScore = score; bestFrom = from; bestTo = to; bestGood = g; }
                }
            }
            if (bestFrom == null) return false;
            _from = bestFrom; _to = bestTo; _good = bestGood;
            int wanted = System.Math.Max(_to.Demand(_good), _to.FreeStorage(_good) > 0 ? Balance.CarryLoad : 0);
            _amount = System.Math.Max(1, System.Math.Min(Balance.CarryLoad, System.Math.Min(wanted, Available(_from, _good))));
            _to.Incoming.Add(_good, _amount);
            return true;
        }

        private void Release(Errling e)
        {
            if (_to != null) _to.Incoming.Add(_good, -_amount);
            _to = null; _from = null;
        }

        public override void Abort(Simulation sim, Errling e) => Release(e);
    }
}
