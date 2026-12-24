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
                if (e.Gone || !e.IsFighter || --e.PaidSeconds > 0) continue;
                if (sim.TakeGood(e.Faction, Good.Gold)) { e.PaidSeconds = Balance.PaySeconds; continue; }
                e.IsFighter = false;
                sim.Emit(SimEventKind.Unpaid, e.Position, e.Faction, e.Id);
            }
        }
    }
}
