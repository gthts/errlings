using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Errlings.Sim;

/// <summary>
/// Fingerabdruck ganzer Partien (Computer gegen Computer): Ein Umbau darf am Verhalten nichts ändern. Die
/// Sollwerte stehen in tests/verhalten.txt; nach einer gewollten Regeländerung löscht man die Datei.
/// </summary>
internal static class Verhalten
{
    public static void Check(string file)
    {
        var games = new[] { (1, Difficulty.Mittel, Difficulty.Mittel), (2, Difficulty.Schwer, Difficulty.Leicht), (3, Difficulty.Schwer, Difficulty.Schwer), (5, Difficulty.Leicht, Difficulty.Mittel) };
        // Jede Partie ist eine eigene Welt: nebeneinander gerechnet dauert es nur so lange wie die längste.
        var results = new List<string>[games.Length];
        var threads = games.Select((g, i) => new System.Threading.Thread(() => results[i] = Play(g.Item1, g.Item2, g.Item3))).ToList();
        threads.ForEach(t => t.Start());
        threads.ForEach(t => t.Join());
        var actual = results.SelectMany(r => r).ToArray();
        if (!File.Exists(file)) { File.WriteAllLines(file, actual); Console.WriteLine("      Sollwerte neu angelegt: " + file); return; }
        var expected = File.ReadAllLines(file);
        for (int i = 0; i < Math.Max(expected.Length, actual.Length); i++)
        {
            var a = i < actual.Length ? actual[i] : "(fehlt)";
            var e = i < expected.Length ? expected[i] : "(fehlt)";
            if (a != e) throw new Exception($"Verhalten weicht ab: erwartet \"{e}\", ist \"{a}\"");
        }
    }

    private static List<string> Play(int seed, Difficulty a, Difficulty b)
    {
        var lines = new List<string>();
        var sim = new Simulation(new MatchSettings { Seed = seed });
        var ai = new[] { new AiController(0, a), new AiController(1, b) };
        var events = new int[64];
        for (int step = 1; step <= 40 * 600 && sim.Winner < 0; step++)
        {
            ai[0].Tick(sim, 0.1f); ai[1].Tick(sim, 0.1f); sim.Advance(0.1f);
            foreach (var e in sim.Events) events[(int)e.Kind]++;
            sim.Events.Clear();
            if (step % 3000 == 0)
                lines.Add($"Karte {seed}, {step / 600} min: {Hash(sim, events):x16} ({sim.Errlings.Count} Errlinge, {sim.Buildings.Count} Gebäude, {ai[0].Actions}+{ai[1].Actions} Eingriffe)");
        }
        lines.Add($"Karte {seed}: Sieger {sim.Winner}");
        return lines;
    }

    private static ulong Hash(Simulation sim, int[] events)
    {
        var s = new StringBuilder();
        void Add(params object[] values)
        {
            foreach (var v in values)
                s.Append(v is float f ? f.ToString("0.###", CultureInfo.InvariantCulture) : v?.ToString()).Append('|');
        }
        foreach (var e in sim.Errlings)
            Add(e.Id, e.Faction, e.Position.X, e.Position.Y, e.Job.Kind, e.Activity?.GetType().Name, e.Mood, e.Tiredness, e.Health, e.IsFighter, e.IsChild);
        foreach (var x in sim.Buildings)
        {
            Add(x.Id, x.Type.Kind, x.Faction, x.Origin.X, x.Origin.Y, x.Progress, x.Health, x.Level, x.Production);
            foreach (var g in Goods.All) Add(x.Stored[g], x.Inputs[g], x.Outputs[g], x.Materials[g]);
        }
        foreach (var m in sim.Marks) Add(m.Id, m.Faction, m.Position.X, m.Position.Y);
        Add(string.Join(",", events), sim.Animals.Animals.Count, sim.Winner);
        ulong hash = 14695981039346656037UL;
        foreach (var c in s.ToString()) hash = (hash ^ c) * 1099511628211UL;
        return hash;
    }
}
