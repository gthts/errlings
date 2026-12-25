using System;
using Errlings.Logic;
using Errlings.Sim;

/// <summary>Tests der Darstellungslogik, die ohne Unity auskommt.</summary>
internal static class LogikTests
{
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static Building Raise(Simulation sim, BuildingKind kind, bool complete)
    {
        var hall = sim.TownHall(0).Origin;
        var spot = sim.Map.FindNear(new Cell(hall.X, hall.Y - 5), 16, c => sim.CanPlace(kind, c));
        return sim.AddBuilding(kind, 0, spot.Value, complete);
    }

    public static void Looking()
    {
        var look = new LookTracker();
        void Frame(int errling, float dt) { look.Begin(); if (errling != 0) look.Point(errling); look.Count(dt); }
        Frame(1, 1f); Frame(1, 1f);
        Check(look.ErrlingSeconds == 2f, "zählt nicht");
        Frame(0, 0.3f); Frame(1, 1f);
        Check(look.ErrlingSeconds == 3f, "kurzer Aussetzer unterbricht");
        Frame(2, 1f);
        Check(look.ErrlingSeconds == 1f, "anderer Errling beginnt nicht neu");
        Frame(0, 0.7f);
        Check(look.ErrlingSeconds == 0f, "langes Wegsehen zählt weiter");

        var sim = new Simulation(new MatchSettings { Seed = 3 });
        var hall = sim.TownHall(0);
        look.Begin(); look.Point(hall); look.Count(1f);
        look.Begin(); look.Point(hall); look.Count(1f);
        Check(look.Building == hall && look.BuildingSeconds == 2f, "Haus zählt nicht");
        look.Begin(); look.Count(0.7f);
        Check(look.Building == null, "Haus bleibt stehen");
        look.Begin(); look.Point(hall); look.Count(1f);
        look.Clear();
        Check(look.Building == null && look.BuildingSeconds == 0, "Leeren");
    }

    public static void Texts()
    {
        var sim = new Simulation(new MatchSettings { Seed = 3, Stocked = true });
        Check(Descriptions.Bar(0.5f) == "■■■■□□□□" && Descriptions.Bar(2f) == "■■■■■■■■" && Descriptions.Bar(-1f) == "□□□□□□□□", "Balken");
        var e = sim.Errlings[0];
        Check(Descriptions.Describe(sim, e).StartsWith("Wesen: " + Traits.Name(e.Trait) + "\nist "), "Errling");
        var hall = Descriptions.Describe(sim, sim.TownHall(0));
        Check(hall.Contains("Boten im Dorf: 0") && hall.Contains("{Log} Stämme: 16"), "Rathaus: " + hall);
        Check(Descriptions.Describe(sim, Raise(sim, BuildingKind.Sawmill, false)).Contains("im Bau: 0 %"), "Baustelle");
        var home = Descriptions.Describe(sim, Raise(sim, BuildingKind.House, true));
        Check(home.Contains("Nachwuchs unterwegs"), "Wohnhaus: " + home);
        foreach (var x in sim.Errlings) if (x.Faction == 0) x.ChangeMood(-100);
        Check(Descriptions.Children(sim, 0).Contains("Laune zu schlecht (0 von 50)"), "Kein Nachwuchs: " + Descriptions.Children(sim, 0));
        Check(Descriptions.Describe(sim, Raise(sim, BuildingKind.Field, true)).Contains("Bauern: 0/2") &&
              Descriptions.Describe(sim, sim.Buildings[sim.Buildings.Count - 1]).Contains("Kaningos-Schreck: 0/1"), "Feldtafel");
        var (people, work) = Descriptions.Overview(sim, 0);
        Check(people.Contains("Errlinge: 7") && people.Contains("Gegner: 7") && work.StartsWith("Boten 0"), "Übersicht");
        var status = Descriptions.Status(sim, 0);
        Check(status.StartsWith("{Log} 16") && status.Contains("{Person} 7") && status.Contains("{Store} "), "Kopfzeile: " + status);
        Check(Descriptions.BuildEntry(sim, 0, BuildingCatalog.Get(BuildingKind.Watchtower)).Contains("("), "gesperrter Bau");
        Check(Descriptions.BuildEntry(sim, 0, BuildingCatalog.Get(BuildingKind.Field)).Contains("{"), "Baukosten");
        Check(GoodTokens.Replace("Kein Platz: " + Goods.Name(Good.Log)) == "Kein Platz: {Log}", "Ersetzen");
        Check(GoodTokens.Of(Good.SmokedFish) == "{Smoked}", "Räucherfisch");
    }
}
