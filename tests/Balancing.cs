using System;
using System.Diagnostics;
using System.Linq;
using Errlings.Sim;

/// <summary>Spielt ganze Partien KI gegen KI und zeigt, wie sich Wirtschaft und Laune entwickeln.</summary>
internal static class Balancing
{
    public static bool Verbose;
    public static MapSize Size = MapSize.Mittel;

    public static void Run()
    {
        var pairs = new[] { (Difficulty.Mittel, Difficulty.Mittel), (Difficulty.Schwer, Difficulty.Leicht), (Difficulty.Mittel, Difficulty.Leicht) };
        foreach (var (da, db) in pairs)
            for (int seed = 1; seed <= 6; seed++)
            {
                var sim = new Simulation(new MatchSettings { Seed = seed, Size = Size });
                var ai = new[] { new AiController(0, da), new AiController(1, db) };
                var clock = Stopwatch.StartNew();
                Console.WriteLine($"--- {da} gegen {db}, Karte {seed}");
                int step = 0;
                for (; step < 3600 * 10 && sim.Winner < 0; step++)
                {
                    ai[0].Tick(sim, 0.1f); ai[1].Tick(sim, 0.1f); sim.Advance(0.1f);
                    sim.Events.Clear();
                    if (Verbose && step % 3000 == 0 && step > 0) Report(sim, ai);
                }
                Report(sim, ai);
                Console.WriteLine($"    Sieger: {sim.Winner}, {sim.Time / 60:0} min Spielzeit, Rechenzeit {clock.Elapsed.TotalSeconds:0.0} s");
            }
    }

    private static void Report(Simulation sim, AiController[] ai)
    {
        for (int f = 0; f < 2; f++)
        {
            var people = sim.Errlings.Where(e => e.Faction == f).ToList();
            var houses = sim.Buildings.Where(b => b.Faction == f && b.Type.Kind != BuildingKind.Harbor).ToList();
            Console.WriteLine($"    {sim.Time / 60,3:0} min V{f}: {people.Count,2} Errlinge ({people.Count(e => e.IsFighter)} Raufb.), " +
                $"Laune {(people.Count > 0 ? people.Average(e => e.Mood) : 0):0}, Gebäude {houses.Count(b => b.IsComplete)}/{houses.Count}, " +
                $"RH {sim.TownHall(f)?.Level ?? 0}, Essen {sim.FoodStock(f)}, St {sim.StockOf(f, Good.Log)} Br {sim.StockOf(f, Good.Plank)} " +
                $"Stein {sim.StockOf(f, Good.Stone)} Gold {sim.StockOf(f, Good.Gold)}, Eingriffe/min {ai[f].Actions / Math.Max(1, sim.Time / 60):0.0}");
        }
    }
}
