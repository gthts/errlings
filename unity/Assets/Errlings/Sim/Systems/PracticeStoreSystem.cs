namespace Errlings.Sim
{
    /// <summary>
    /// Übungsdörfer laufen nie voll: Wer lange über einer Tafel sitzt, fände sonst ein stehendes Dorf vor
    /// (Lager voll, Ausgänge voll, niemand holt ab). Was von einer Ware über das Maß hinausgeht, verschwindet.
    /// </summary>
    public sealed class PracticeStoreSystem : ISimSystem
    {
        /// <summary>So viel je Ware und Volk bleibt liegen; vier Waren füllen Rathaus und Lagerhaus nicht.</summary>
        public const int Limit = 40;

        public void Tick(Simulation sim, float dt)
        {
            if (!sim.Settings.Calm) return;
            for (int f = 0; f < 2; f++)
                foreach (var g in Goods.All)
                {
                    int surplus = sim.StockOf(f, g) - Limit;
                    foreach (var b in sim.Buildings)
                    {
                        if (surplus <= 0) break;
                        if (b.Faction != f) continue;
                        int take = System.Math.Min(surplus, b.Stored[g]);
                        if (take > 0 && b.Stored.TryRemove(g, take)) surplus -= take;
                    }
                }
        }
    }
}
