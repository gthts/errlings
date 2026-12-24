using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Errlings.Sim;

/// <summary>
/// Viele Partien KI gegen KI: Wie entwickeln sich die Vorräte, wo stockt es, was bleibt liegen?
/// Aufruf: tools\test.ps1 oekonomie
/// </summary>
internal static class Oekonomie
{
    private static readonly Good[] Stocks = { Good.Log, Good.Plank, Good.Stone, Good.Grain, Good.Bread, Good.Fish, Good.SmokedFish, Good.Gold };
    private static readonly string[] States =
    {
        "gar nichts zu essen", "Baustelle wartet auf Stamm", "Baustelle wartet auf Brett", "Baustelle wartet auf Stein",
        "Sägewerk ohne Stamm", "Bäckerei ohne Korn", "Räucherei ohne Fisch", "Werkstatt: Ausgang voll",
        "eine Ware 40 oder mehr", "kein Lagerplatz für eine Ware", "kein Bote", "mehr als ein Drittel untätig",
        "  voll: Feld", "  voll: Sägewerk", "  voll: Bäckerei", "  voll: Räucherei",
        "  40 oder mehr: Stamm", "  40 oder mehr: Brett", "  40 oder mehr: Stein", "  40 oder mehr: Korn", "  40 oder mehr: Brot", "  40 oder mehr: Fisch",
        "Bäckerei fehlt (zerstört/nie da)", "Bäckerei steht ohne Bäcker", "Brot liegt in der Bäckerei fest",
        "  ohne Essen, Korn vorhanden", "  ohne Essen, ohne Bäckerei", "  ohne Essen, ohne Bäcker", "  ohne Essen, ohne Bote",
    };

    /// <summary>Ein Zustand eines Volkes in einer Minute.</summary>
    private sealed class Sample
    {
        public int Minute, People, Idle, Carriers, Buildings;
        public int[] Stock = new int[8];
        public bool[] State = new bool[29];
        public int[] Jobs = new int[Enum.GetValues(typeof(JobKind)).Length];
    }

    private sealed class Game
    {
        public string Name;
        public int Winner;
        public float Minutes;
        public List<Sample> Samples = new List<Sample>();
    }

    public static void Run()
    {
        var pairs = new[] { (Difficulty.Mittel, Difficulty.Mittel), (Difficulty.Schwer, Difficulty.Schwer),
                            (Difficulty.Leicht, Difficulty.Leicht), (Difficulty.Schwer, Difficulty.Leicht),
                            (Difficulty.Mittel, Difficulty.Leicht) };
        var sizes = new[] { MapSize.Klein, MapSize.Mittel };
        var settings = (from pair in pairs from size in sizes from seed in Enumerable.Range(1, 10)
                        select (pair.Item1, pair.Item2, size, seed)).ToList();
        var games = new Game[settings.Count];
        // Nur wenige Fäden: Nebenher läuft womöglich ein Spiel.
        int next = -1;
        var workers = Enumerable.Range(0, Math.Max(1, Environment.ProcessorCount - 2)).Select(_ => new Thread(() =>
        {
            for (int i; (i = Interlocked.Increment(ref next)) < settings.Count;)
                games[i] = Play(settings[i].Item1, settings[i].Item2, settings[i].size, settings[i].seed);
        })).ToList();
        workers.ForEach(w => w.Start());
        workers.ForEach(w => w.Join());
        Print(games);
    }

    private static Game Play(Difficulty a, Difficulty b, MapSize size, int seed)
    {
        var sim = new Simulation(new MatchSettings { Seed = seed, Size = size });
        var ai = new[] { new AiController(0, a), new AiController(1, b) };
        var game = new Game { Name = $"{a}/{b} {size} {seed}" };
        for (int step = 1; step <= 3600 * 10 && sim.Winner < 0; step++)
        {
            ai[0].Tick(sim, 0.1f); ai[1].Tick(sim, 0.1f); sim.Advance(0.1f);
            sim.Events.Clear();
            if (step % 600 != 0 || sim.Winner >= 0) continue;
            for (int f = 0; f < 2; f++)
                if (sim.TownHall(f) != null) game.Samples.Add(Look(sim, f, step / 600));
        }
        game.Winner = sim.Winner;
        game.Minutes = sim.Time / 60;
        return game;
    }

    private static Sample Look(Simulation sim, int f, int minute)
    {
        var people = sim.Errlings.Where(e => e.Faction == f && !e.Gone && !e.IsChild).ToList();
        var buildings = sim.Buildings.Where(b => b.Faction == f && !b.Destroyed && b.Type.Kind != BuildingKind.Harbor).ToList();
        var s = new Sample
        {
            Minute = minute, People = people.Count, Buildings = buildings.Count,
            Idle = people.Count(e => e.Job.Kind == JobKind.Idle), Carriers = people.Count(e => e.Job.Kind == JobKind.Carrier),
        };
        foreach (var e in people) s.Jobs[(int)e.Job.Kind]++;
        for (int i = 0; i < Stocks.Length; i++) s.Stock[i] = sim.StockOf(f, Stocks[i]);

        bool Waits(Good g) => buildings.Any(b => !b.IsComplete && b.Materials[g] < b.Type.Cost[g]) && sim.StockOf(f, g) == 0;
        bool Starved(BuildingKind kind, Good input) =>
            buildings.Any(b => b.IsComplete && b.Type.Kind == kind && b.Inputs[input] == 0 && !b.Jammed);
        bool NoRoom(Good g) => sim.StockOf(f, g) > 0 && !buildings.Any(b => b.FreeStorage(g) > 0);

        bool Full(BuildingKind kind) => buildings.Any(b => b.Type.Kind == kind && b.Jammed);
        bool AtLimit(Good g) => sim.StockOf(f, g) >= 40;
        var bakery = buildings.FirstOrDefault(b => b.IsComplete && b.Type.Kind == BuildingKind.Bakery);
        bool hungry = sim.FoodStock(f) == 0;
        bool noBaker = bakery != null && sim.CountJobs(bakery, JobKind.Workshop) == 0;

        s.State = new[]
        {
            sim.FoodStock(f) == 0,
            Waits(Good.Log), Waits(Good.Plank), Waits(Good.Stone),
            Starved(BuildingKind.Sawmill, Good.Log), Starved(BuildingKind.Bakery, Good.Grain), Starved(BuildingKind.FisherHut, Good.Fish),
            buildings.Any(b => b.Jammed),
            Stocks.Any(g => sim.StockOf(f, g) >= 40),
            Stocks.Any(NoRoom),
            s.Carriers == 0,
            people.Count > 0 && s.Idle * 3 > people.Count,
            Full(BuildingKind.Field), Full(BuildingKind.Sawmill), Full(BuildingKind.Bakery), Full(BuildingKind.FisherHut),
            AtLimit(Good.Log), AtLimit(Good.Plank), AtLimit(Good.Stone), AtLimit(Good.Grain), AtLimit(Good.Bread), AtLimit(Good.Fish),
            bakery == null, noBaker, bakery != null && bakery.Outputs[Good.Bread] > 0,
            hungry && sim.StockOf(f, Good.Grain) > 0, hungry && bakery == null, hungry && noBaker, hungry && s.Carriers == 0,
        };
        return s;
    }

    private static void Print(Game[] games)
    {
        var all = games.SelectMany(g => g.Samples).ToList();
        Console.WriteLine($"{games.Length} Partien, {all.Count} Messpunkte (je Volk und Minute)");
        Console.WriteLine($"Dauer: Mittel {games.Average(g => g.Minutes):0} min, {games.Min(g => g.Minutes):0}–{games.Max(g => g.Minutes):0}; " +
                          $"ohne Sieger nach 60 min: {games.Count(g => g.Winner < 0)}; Sieger Blau {games.Count(g => g.Winner == 0)}, Rot {games.Count(g => g.Winner == 1)}");

        var mirrored = games.Where(g => g.Name.StartsWith("Mittel/Mittel") || g.Name.StartsWith("Schwer/Schwer") || g.Name.StartsWith("Leicht/Leicht")).ToList();
        Console.WriteLine($"Gleich starke Gegner ({mirrored.Count} Partien): Blau {mirrored.Count(g => g.Winner == 0)}, Rot {mirrored.Count(g => g.Winner == 1)}");

        var phases = new[] { (1, 5), (6, 10), (11, 20), (21, 30), (31, 45), (46, 60) };
        Console.WriteLine("\nVorrat in Lagern und Ausgängen, Median (90-%-Wert)");
        Console.WriteLine("Minuten   " + string.Concat(Stocks.Select(g => Goods.Name(g).PadLeft(14))) + "   Volk Häuser Boten untätig");
        foreach (var (from, to) in phases)
        {
            var part = all.Where(s => s.Minute >= from && s.Minute <= to).ToList();
            if (part.Count == 0) continue;
            var line = $"{from,2}-{to,-2}     ";
            for (int i = 0; i < Stocks.Length; i++)
            {
                var sorted = part.Select(s => s.Stock[i]).OrderBy(x => x).ToList();
                line += $"{sorted[sorted.Count / 2]} ({sorted[sorted.Count * 9 / 10]})".PadLeft(14);
            }
            Console.WriteLine(line + $"   {part.Average(s => s.People),4:0} {part.Average(s => s.Buildings),6:0} " +
                              $"{part.Average(s => s.Carriers),5:0.0} {part.Average(s => s.Idle),7:0.0}");
        }

        Console.WriteLine("\nAnteil der Minuten mit diesem Zustand (%), in Klammern: Partien, in denen er 5 Minuten am Stück anhält");
        Console.WriteLine("".PadRight(34) + string.Concat(phases.Select(p => $"{p.Item1}-{p.Item2}".PadLeft(8))) + "   Partien");
        for (int k = 0; k < States.Length; k++)
        {
            var line = States[k].PadRight(34);
            foreach (var (from, to) in phases)
            {
                var part = all.Where(s => s.Minute >= from && s.Minute <= to).ToList();
                line += (part.Count == 0 ? "-" : $"{100.0 * part.Count(s => s.State[k]) / part.Count:0}").PadLeft(8);
            }
            Console.WriteLine(line + $"   {games.Count(g => Streak(g, k, 5)),7}");
        }

        Console.WriteLine("\nArbeit, mittlere Zahl Errlinge je Volk");
        var kinds = (JobKind[])Enum.GetValues(typeof(JobKind));
        foreach (var (from, to) in phases)
        {
            var part = all.Where(s => s.Minute >= from && s.Minute <= to).ToList();
            if (part.Count == 0) continue;
            Console.WriteLine($"{from,2}-{to,-2}  " + string.Join("  ", kinds.Select(k => $"{k} {part.Average(s => s.Jobs[(int)k]):0.0}")));
        }
    }

    /// <summary>Hält der Zustand bei einem Volk so viele Minuten ohne Unterbrechung an?</summary>
    private static bool Streak(Game game, int state, int minutes)
    {
        // Je Minute stehen beide Völker nacheinander in der Liste.
        var run = new Dictionary<int, int>();
        int lastMinute = 0, side = 0;
        foreach (var s in game.Samples)
        {
            side = s.Minute == lastMinute ? 1 : 0;
            lastMinute = s.Minute;
            run.TryGetValue(side, out var n);
            run[side] = s.State[state] ? n + 1 : 0;
            if (run[side] >= minutes) return true;
        }
        return false;
    }
}
