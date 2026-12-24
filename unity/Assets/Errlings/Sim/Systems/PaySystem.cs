namespace Errlings.Sim
{
    /// <summary>
    /// Sold (1 Aufruf je Sekunde): Jeder Raufbold kostet ein Gold je Spieltag. Bleibt er aus, hängt er
    /// das Raufen an den Nagel.
    /// </summary>
    public static class PaySystem
    {
        public static void Tick(Simulation sim)
        {
            foreach (var e in sim.Errlings)
            {
                if (e.Gone || !e.IsFighter) continue;
                if (--e.PaidSeconds > 0)
                {
                    // Eine Minute vorher warnen, falls dann nichts in der Kasse wäre.
                    if (e.PaidSeconds <= 60f && e.PaidSeconds > 59f && sim.StockOf(e.Faction, Good.Gold) == 0)
                        sim.Emit(SimEventKind.PaySoon, e.Position, e.Faction, e.Id);
                    continue;
                }
                if (sim.TakeGood(e.Faction, Good.Gold)) { e.PaidSeconds = Balance.PaySeconds; continue; }
                e.IsFighter = false;
                sim.Emit(SimEventKind.Unpaid, e.Position, e.Faction, e.Id);
            }
        }
    }
}
