using System;
using System.Diagnostics;
using System.Linq;
using Errlings.Sim;

/// <summary>Tests der Simulation ohne Unity. Aufruf: tools\test.ps1 [balance [klein|gross]|oekonomie]</summary>
internal static class Program
{
    private static int _failed;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (args.Contains("oekonomie")) { Oekonomie.Run(); return 0; }
        if (args.Contains("balance")) { Balancing.Verbose = args.Contains("-v"); Balancing.Size = args.Contains("gross") ? MapSize.Gross : args.Contains("klein") ? MapSize.Klein : MapSize.Mittel; Balancing.Run(); return 0; }
        Run("Karten sind reproduzierbar und begehbar", Maps);
        Run("Absetzen bestimmt die Arbeit", Drops);
        Run("Holzfäller liefert Stämme", Lumber);
        Run("Bauen mit Bote und Bauarbeitern", Building);
        Run("Klemmt 60/180 s", Stuck);
        Run("Stupsen, Drohen, Wecken", Hands);
        Run("Nachts wird geschlafen", Night);
        Run("Raufmarken und Turmwache", Raids);
        Run("Ausbildung, Sold und Proviant kosten", WarCosts);
        Run("Turmmunition und Reparatur", Upkeep);
        Run("Lagergrenze je Ware, Kinder essen mit", Stores);
        Run("Wecken hält vor, Nachtangriff nur auf Schwer", NightRaid);
        Run("Computer jagt Versprengte und holt Verstärkung", Hunt);
        Run("Partie KI gegen KI läuft", Match);
        Run("Fertiggestellte Häuser sind heil", Finished);
        Run("Hinsehen wird gezählt", LogikTests.Looking);
        Run("Beschreibungstexte", LogikTests.Texts);
        Run("Übungsdorf am anderen Rathaus", OtherSide);
        Run("Partien beginnen knapp, das Tutorial gefüllt", StartStock);
        Run("Computer kommt mit knappem Start zurecht", Scarcity);
        Run("Übungsdorf läuft nicht voll", PracticeStore);
        Run("Volles Lager blockiert niemanden", FullStore);
        Run("Lagerhaus hat eine Grenze je Ware", DepotLimit);
        Run("Computer baut Lager, wenn das Rathaus voll wird", AiStores);
        Run("Leichter Gegner zieht nach dem Überfall wieder ab", GentleRaid);
        Run("Brauner Boden gibt halben Feldertrag", PoorSoil);
        Run("Boten beliefern Baustellen vor Werkstätten", SitesFirst);
        Run("Hasen-Kängurus fressen die Ernte, Wache und Zaun helfen", Hares);
        Run("Kaningos finden auf kleinen Karten zu den Feldern", HaresFindFields);
        Run("Warnung bei knappem Essen und stillstehender Baustelle", SupplyWarnings);
        Run("Drohen: zurück an die Arbeit, Angst, Gruppe", Threats);
        Run("Zaunbau sperrt keine Kaningos ein", FenceFreesHares);
        Run("Abgelenkte bleiben an Land und angeln erst wieder am Ufer", AnglerStaysAshore);
        Run("Fahnen und Baupläne nur nahe eigener Häuser", FlagsNearHome);
        Run("Computer rückt mit Vorposten vor", Outposts);
        Run("Jeder Text hat Englisch und Koreanisch", Translations);
        Run("Jeder Errling hat seinen eigenen Namen", UniqueNames);
        Run("Verhalten unverändert", () => Verhalten.Check("tests/verhalten.txt"));
        Console.WriteLine(_failed == 0 ? "ALLE TESTS BESTANDEN" : _failed + " Test(s) fehlgeschlagen");
        return _failed;
    }

    private static void Run(string name, Action test)
    {
        try { test(); Console.WriteLine("ok    " + name); }
        catch (Exception ex) { _failed++; Console.WriteLine("FEHLT " + name + ": " + ex.Message + "\n" + ex.StackTrace); }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static Simulation NewSim(int seed = 3) => new Simulation(new MatchSettings { Seed = seed, Stocked = true });

    private static void Run(Simulation sim, float seconds, Action<Simulation> keep = null)
    {
        for (float t = 0; t < seconds; t += 1f) { keep?.Invoke(sim); sim.Advance(1f); }
    }

    /// <summary>Hält die Errlinge für gezielte Tests bei der Sache.</summary>
    private static void Calm(Simulation sim)
    {
        sim.Animals.Animals.Clear();
        foreach (var e in sim.Errlings) { e.ThreatSeconds = 5; e.Tiredness = 0; e.Mood = 80; }
    }

    private static void PoorSoil()
    {
        var sim = NewSim();
        var at = sim.Map.FindNear(sim.TownHall(0).Center.ToCell(), 16, c => sim.CanPlace(BuildingKind.Field, c)).Value;
        int size = BuildingCatalog.Get(BuildingKind.Field).Size;
        for (int dx = 0; dx < size; dx++)
        for (int dy = 0; dy < size; dy++) sim.Map[new Cell(at.X + dx, at.Y + dy)].Terrain = TerrainKind.Hill;
        Check(sim.PoorSoil(BuildingKind.Field, at), "Hügelboden gilt nicht als mager");
        Check(!sim.PoorSoil(BuildingKind.House, at), "nur Felder leiden unter magerem Boden");
        Check(sim.AddBuilding(BuildingKind.Field, 0, at, true).Poor, "das Feld merkt sich den Boden nicht");

        // Auf allen Karten: Der Computer legt Felder auf grünen Boden.
        int fields = 0, poor = 0;
        for (int seed = 1; seed <= 8; seed++)
        {
            var match = new Simulation(new MatchSettings { Seed = seed });
            var ai = new[] { new AiController(0, Difficulty.Mittel), new AiController(1, Difficulty.Mittel) };
            for (int step = 0; step < 9000; step++) { ai[0].Tick(match, 0.1f); ai[1].Tick(match, 0.1f); match.Advance(0.1f); match.Events.Clear(); }
            foreach (var b in match.Buildings)
                if (b.Type.Kind == BuildingKind.Field) { fields++; if (b.Poor) poor++; }
        }
        Check(poor * 10 <= fields, $"{poor} von {fields} Feldern auf magerem Boden");

        int hill = 0, land = 0;
        for (int seed = 1; seed <= 20; seed++)
        {
            var map = new Simulation(new MatchSettings { Seed = seed }).Map;
            for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                var t = map[new Cell(x, y)].Terrain;
                if (t == TerrainKind.Water) continue;
                land++;
                if (t == TerrainKind.Hill) hill++;
            }
        }
        Console.WriteLine($"      Hügelboden: {100 * hill / land} % des Landes; magere Felder: {poor} von {fields}");
    }

    // Gemeldet: Ein geplantes Wohnhaus bekam ewig kein Holz, alles ging ins Sägewerk – auch mit Lieferfaden.
    private static void SitesFirst()
    {
        foreach (bool line in new[] { false, true })
        {
            var sim = NewSim();
            var hall = sim.TownHall(0);
            Building Put(BuildingKind kind, Vec2 near, bool complete) =>
                sim.AddBuilding(kind, 0, sim.Map.FindNear(near.ToCell(), 20, c => sim.CanPlace(kind, c)).Value, complete);
            var mill = Put(BuildingKind.Sawmill, hall.Center, true);
            var pile = Put(BuildingKind.LogPile, hall.Center, true);
            var house = Put(BuildingKind.House, hall.Center + new Vec2(9, 0), false);
            hall.Stored.Add(Good.Log, 20);
            pile.Stored.Add(Good.Log, 20);
            if (line) Check(new SetDeliveryRoute(0, pile.Id, house.Id).Execute(sim), "Faden abgelehnt");
            var carrier = sim.Errlings.Find(e => e.Faction == 0);
            foreach (var e in sim.Errlings) if (e != carrier) e.HeldBy = 99;
            Send(sim, carrier, hall.Center);
            Check(carrier.Job.Kind == JobKind.Carrier, "kein Bote");
            // Das Sägewerk verbraucht laufend: Sein Eingang ist nie dauerhaft voll.
            Run(sim, 120, s => { Calm(s); mill.Inputs.TryRemove(Good.Log, mill.Inputs[Good.Log]); });
            Check(house.Materials[Good.Log] == 4,
                $"Wohnhaus hat nach 2 min {house.Materials[Good.Log]} von 4 Stämmen (Faden: {line})");
        }
    }

    private static void Hares()
    {
        // Ein Feld mit Bauer, dazu die angegebene Zahl Hasen; Ergebnis: geerntetes Korn in 3 Minuten.
        (int grain, Errling farmer, Building field, Simulation sim) Harvest(int hares, bool fence = false, bool guard = false, int visitEvery = 0)
        {
            var sim = NewSim();
            var at = sim.Map.FindNear(sim.TownHall(0).Center.ToCell(), 16, c => sim.CanPlace(BuildingKind.Field, c)).Value;
            var field = sim.AddBuilding(BuildingKind.Field, 0, at, true);
            field.Poor = false;
            var people = sim.Errlings.FindAll(e => e.Faction == 0);
            foreach (var e in sim.Errlings) if (e != people[0] && e != people[1]) e.HeldBy = 99;
            people[1].HeldBy = 99;
            Send(sim, people[0], field.Center);
            Check(people[0].Job.Kind == JobKind.Workshop, "kein Bauer");
            if (fence)
            {
                sim.TownHall(0).Stored.Add(Good.Plank, Balance.FencePlanks);
                int before = sim.StockOf(0, Good.Plank);
                Check(sim.Execute(new BuildFence(0, field.Id)), "Zaun abgelehnt");
                Check(before - sim.StockOf(0, Good.Plank) == Balance.FencePlanks, "Zaun kostet nicht seine Bretter");
            }
            if (guard)
            {
                people[1].HeldBy = -1;
                people[1].IsFighter = true;
                Send(sim, people[1], field.Center);
                Check(people[1].Job.Kind == JobKind.FieldGuard, "Raufbold bewacht das Feld nicht");
            }
            int grain = 0;
            for (int i = 0; i < hares; i++) sim.Hares.Add(field.Center + new Vec2(i * 0.3f - 0.3f, 0));
            int second = 0;
            Run(sim, 180, s =>   // bis kurz vor der Dämmerung
            {
                // Ruhe wie in Calm, nur die Laune bleibt, wie sie ist.
                var moods = s.Errlings.ConvertAll(x => x.Mood);
                Calm(s);
                for (int i = 0; i < moods.Count && i < s.Errlings.Count; i++) s.Errlings[i].Mood = moods[i];
                if (visitEvery > 0 && ++second % visitEvery == 0) s.Hares.Add(field.Center + new Vec2(2.5f, 0));
                grain += field.Outputs[Good.Grain];
                field.Outputs.TryRemove(Good.Grain, field.Outputs[Good.Grain]);
                // Die Hasen bleiben für die Dauer der Messung hungrig.
                foreach (var h in s.Hares.Hares) if (h.Field == field) h.Stay = 100;
            });
            return (grain, people[0], field, sim);
        }

        var none = Harvest(0);
        var one = Harvest(1);
        var three = Harvest(3);
        var fenced = Harvest(3, fence: true);
        var guarded = Harvest(3, guard: true);
        Console.WriteLine($"      Korn in 3 min: ohne {none.grain}, 1 Hase {one.grain}, 3 Hasen {three.grain}, " +
                          $"Zaun {fenced.grain}, Wache {guarded.grain}");
        Check(one.grain < none.grain, "ein Hase frisst nichts");
        Check(three.grain <= 2 && three.field.Hares == 3, "bei drei Hasen wird noch geerntet");
        Check(three.farmer.Mood < none.farmer.Mood - 20, "das Hinterherrennen schlägt nicht auf die Laune");
        Check(fenced.grain == none.grain && fenced.field.Hares == 0, "Zaun hält nicht dicht");
        Check(guarded.grain >= none.grain - 4 && guarded.field.Hares == 0, "Wache vertreibt die Hasen nicht");

        // Ohne Nachschub an Hasen wird der Wache langweilig.
        var bored = Harvest(0, guard: true);
        var busy = Harvest(0, guard: true, visitEvery: 30);
        float Watch(Simulation sim) => sim.Errlings.Find(e => e.Job.Kind == JobKind.FieldGuard).Mood;
        Check(Watch(bored.sim) < Watch(busy.sim) - 5, $"Wache ohne Hasen bleibt guter Dinge ({Watch(bored.sim)} / {Watch(busy.sim)})");

        // Im laufenden Spiel kommen sie von selbst, aber nicht gleich am Anfang und nicht im Tutorial.
        var match = new Simulation(new MatchSettings { Seed = 4 });
        Run(match, Balance.HareFirstSeconds - 5);
        Check(match.Hares.Hares.Count == 0, "schon am Anfang Hasen");
        int most = 0;
        Run(match, 900, s => most = Math.Max(most, s.Hares.Hares.Count));
        Check(most >= 3, $"höchstens {most} Hasen unterwegs");
        var calm = new Simulation(new MatchSettings { Seed = 4, Calm = true });
        Run(calm, 900);
        Check(calm.Hares.Hares.Count == 0, "Hasen im Tutorial");
    }

    // Gemeldet: Auf kleinen Karten irrten sie umher und kamen nie an der Landenge vorbei.
    private static void HaresFindFields()
    {
        int visited = 0;
        const int maps = 16;
        for (int seed = 1; seed <= maps; seed++)
        {
            var sim = new Simulation(new MatchSettings { Seed = seed, Size = MapSize.Klein });
            var at = sim.Map.FindNear(sim.TownHall(0).Center.ToCell(), 16, c => sim.CanPlace(BuildingKind.Field, c)).Value;
            var field = sim.AddBuilding(BuildingKind.Field, 0, at, true);
            bool seen = false;
            Run(sim, 900, s => seen |= field.Hares > 0);
            if (seen) visited++;
        }
        Console.WriteLine($"      Kleine Karten mit Besuch am Feld: {visited} von {maps}");
        Check(visited >= maps * 3 / 4, $"nur {visited} von {maps} Feldern besucht");
    }

    private static void SupplyWarnings()
    {
        var sim = new Simulation(new MatchSettings { Seed = 3 });
        var at = sim.Map.FindNear(sim.TownHall(0).Center.ToCell(), 16, c => sim.CanPlace(BuildingKind.House, c)).Value;
        sim.AddBuilding(BuildingKind.House, 0, at, false);
        // Alle Vorräte weg.
        foreach (var b in sim.Buildings)
            if (b.Faction == 0)
                foreach (var g in Goods.All)
                    while (b.Stored.TryRemove(g) || b.Outputs.TryRemove(g)) { }
        int food = 0, stalled = 0;
        Run(sim, 300, s =>
        {
            foreach (var ev in s.Events)
            {
                if (ev.Faction != 0) continue;
                if (ev.Kind == SimEventKind.FoodLow) food++;
                if (ev.Kind == SimEventKind.SiteStalled) stalled++;
            }
            s.Events.Clear();
        });
        Check(food == 1, $"Essenswarnung {food} mal statt einmal");
        Check(stalled == 1, $"Baustellenwarnung {stalled} mal statt einmal");
        Check(Errlings.Logic.Descriptions.Status(sim, 0).Contains("<color="), "Essenszahl ist nicht rot");
    }

    private static void Threats()
    {
        var sim = new Simulation(new MatchSettings { Seed = 3, Calm = true });
        var e = sim.Errlings.Find(x => x.Faction == 0);
        var tree = sim.Map.NearestNode(NodeKind.Tree, e.Position, 40).Cell.Center;
        sim.SetJob(e, new LumberJob(tree));
        sim.SetJob(e, new IdleJob());
        Check(sim.Execute(new ThreatenErrling(0, e.Id)) && e.Job.Kind == JobKind.Lumber, "geht nicht zurück an die Arbeit");
        sim.Execute(new ThreatenErrling(0, e.Id));
        Check(e.IsWary(sim.Time), "nach zwei Drohungen nicht verschreckt");
        sim.Execute(new ThreatenErrling(0, e.Id));
        Check(e.FearSeconds > 0 && e.Job.Kind == JobKind.Idle && e.Activity is PanicActivity, "läuft nicht weg");
        Check(!sim.Execute(new ThreatenErrling(0, e.Id)), "Verängstigten lässt sich noch drohen");
        var other = sim.Errlings.Find(x => x.Faction == 0 && x != e);
        other.ThreatSeconds = 0;
        Check(sim.Execute(new ThreatenGroup(0, other.Position)) && other.ThreatSeconds > 100, "Gruppendrohung wirkt nicht");
    }

    private static void FenceFreesHares()
    {
        var sim = new Simulation(new MatchSettings { Seed = 3, Stocked = true });
        var at = sim.Map.FindNear(sim.TownHall(0).Center.ToCell(), 16, c => sim.CanPlace(BuildingKind.Field, c)).Value;
        var field = sim.AddBuilding(BuildingKind.Field, 0, at, true);
        var hare = sim.Hares.Add(field.Center);
        sim.TownHall(0).Stored.Add(Good.Plank, Balance.FencePlanks);
        Check(sim.Execute(new BuildFence(0, field.Id)), "Zaun lässt sich nicht bauen");
        Run(sim, 30, s => { });
        Check(!field.Covers(hare.Position), "Kaningo sitzt noch im Zaun");
    }

    private static void Maps()
    {
        foreach (MapSize size in Enum.GetValues(typeof(MapSize)))
            for (int seed = 1; seed <= 8; seed++)
            {
                var a = MapGenerator.Generate(size, seed);
                var b = MapGenerator.Generate(size, seed);
                Check(a.Map.Nodes.Count == b.Map.Nodes.Count, "nicht reproduzierbar");
                var sim = new Simulation(new MatchSettings { Size = size, Seed = seed });
                var path = new Pathfinder(sim.Map);
                for (int f = 0; f < 2; f++)
                {
                    var door = sim.TownHall(f).Door;
                    Check(path.Find(door, sim.Harbors[f].Door) != null, $"Hafen {f} unerreichbar ({size}, {seed})");
                    Check(sim.Map.NearestNode(NodeKind.Tree, door, 14) != null, "kein Baum");
                    Check(sim.Map.NearestNode(NodeKind.Rock, door, 14) != null, "kein Fels");
                }
                Check(path.Find(sim.TownHall(0).Door, sim.TownHall(1).Door) != null, $"Völker getrennt ({size}, {seed})");
            }
    }

    private static void Finished()
    {
        var sim = NewSim();
        foreach (var kind in new[] { BuildingKind.Field, BuildingKind.Sawmill })
        {
            var hall = sim.TownHall(0).Origin;
            var spot = sim.Map.FindNear(new Cell(hall.X, hall.Y - 5), 16, c => sim.CanPlace(kind, c));
            var site = sim.AddBuilding(kind, 0, spot.Value, complete: false);
            sim.FinishBuilding(site);
            Check(site.IsComplete && !site.IsDamaged, "nach dem Fertigstellen beschädigt: " + kind);
            Check(DropRules.Evaluate(sim, sim.Errlings[0], site.Center).Job.Kind == JobKind.Workshop, "keine Arbeit: " + kind);
        }
    }

    private static void StartStock()
    {
        var match = new Simulation(new MatchSettings { Seed = 3 });
        Check(match.StockOf(0, Good.Log) == Balance.StartLogs && match.StockOf(0, Good.Plank) == 0 &&
              match.StockOf(1, Good.Stone) == Balance.StartStone && match.FoodStock(1) == Balance.StartBread, "Partie");
        Check(match.StockOf(0, Good.Log) >= BuildingCatalog.Get(BuildingKind.Field).Cost[Good.Log], "kein Feld möglich");
        var lesson = new Simulation(new MatchSettings { Seed = 3, Stocked = true });
        Check(lesson.StockOf(0, Good.Log) == 16 && lesson.FoodStock(0) == 24, "Tutorial");
    }

    /// <summary>Mit vollen Lagern fiel nie auf, dass er Bauarbeiter ohne Material warten ließ.</summary>
    private static void Scarcity()
    {
        for (int seed = 1; seed <= 4; seed++)
        {
            var sim = new Simulation(new MatchSettings { Seed = seed });
            var ai = new[] { new AiController(0, Difficulty.Schwer), new AiController(1, Difficulty.Leicht) };
            for (int step = 0; step < 15 * 600; step++)
            {
                ai[0].Tick(sim, 0.1f); ai[1].Tick(sim, 0.1f); sim.Advance(0.1f);
                sim.Events.Clear();
            }
            for (int f = 0; f < 2; f++)
                foreach (var kind in new[] { BuildingKind.Sawmill, BuildingKind.Bakery })
                    Check(sim.Buildings.Exists(b => b.Faction == f && b.Type.Kind == kind && b.IsComplete),
                        $"Karte {seed}: nach 15 min kein {kind} bei Volk {f}");
        }
    }

    private static void PracticeStore()
    {
        var sim = new Simulation(new MatchSettings { Seed = 7, Size = MapSize.Klein, Calm = true, Stocked = true });
        Scenario.TradingVillage(sim);
        var hall = sim.TownHall(0).Center;
        foreach (var e in sim.Errlings.FindAll(e => e.Faction == 0 && e.Job.Kind == JobKind.Idle).GetRange(0, 2))
            if (sim.Execute(new PickUpErrling(0, 1, e.Id))) sim.Execute(new DropErrling(0, e.Id, hall));
        for (int minute = 0; minute < 40; minute++) { sim.Advance(60f); sim.Events.Clear(); }
        var mill = sim.Buildings.Find(b => b.Faction == 0 && b.Type.Kind == BuildingKind.Sawmill);
        var depot = sim.Buildings.Find(b => b.Faction == 0 && b.Type.Kind == BuildingKind.Warehouse);
        Check(!mill.Jammed, "Sägewerk klemmt nach 40 Minuten");
        Check(depot.FreeStorage(Good.Log) + sim.TownHall(0).FreeStorage(Good.Log) > 0, "Lager voll");
    }

    private static void FullStore()
    {
        var sim = NewSim(7);
        var hall = sim.TownHall(0);
        foreach (var g in new[] { Good.Log, Good.Stone, Good.Plank, Good.Bread })
            hall.Stored.Add(g, 40);
        var mine = sim.Errlings.FindAll(e => e.Faction == 0 && !e.IsChild);
        // Zwei Boten mit Fracht, für die nirgends Platz ist.
        for (int i = 0; i < 2; i++)
        {
            Send(sim, mine[i], hall.Center);
            Check(mine[i].Job.Kind == JobKind.Carrier, "kein Bote");
            mine[i].Carried = Good.Plank; mine[i].CarriedCount = 2;
        }
        var spot = sim.Map.FindNear(hall.Center.ToCell(), 12, c => sim.CanPlace(BuildingKind.House, c) && sim.Map.IsWalkable(new Cell(c.X, c.Y - 1)));
        Check(sim.Execute(new PlaceBuilding(0, BuildingKind.House, spot.Value)), "kein Bauplatz");
        var house = sim.Buildings[sim.Buildings.Count - 1];
        Send(sim, mine[2], house.Center);
        for (int minute = 0; minute < 5; minute++) sim.Advance(60f);
        Check(house.IsComplete, "Haus nicht gebaut");
        Check(mine[0].CarriedCount == 0 || mine[0].Carried != Good.Plank, "Bote hängt mit seiner Fracht fest");
    }

    private static void Send(Simulation sim, Errling e, Vec2 to)
    {
        if (sim.Execute(new PickUpErrling(0, 1, e.Id))) sim.Execute(new DropErrling(0, e.Id, to));
    }

    private static void DepotLimit()
    {
        var sim = NewSim(7);
        Scenario.TradingVillage(sim);
        var depot = sim.Buildings.Find(b => b.Faction == 0 && b.Type.Kind == BuildingKind.Warehouse);
        depot.Stored.Add(Good.Grain, 40);
        Check(depot.FreeStorage(Good.Grain) == 0, "Korn belegt mehr als seine Grenze");
        Check(depot.FreeStorage(Good.Bread) == 40, "kein Platz für Brot");
    }

    private static void AiStores()
    {
        var sim = new Simulation(new MatchSettings { Seed = 2 });
        var ai = new AiController(0, Difficulty.Schwer);
        for (int step = 0; step < 15 * 600; step++)
        {
            if (step % 600 == 0) sim.TownHall(0).Stored.Add(Good.Stone, Math.Max(0, 40 - sim.TownHall(0).Stored[Good.Stone]));
            ai.Tick(sim, 0.1f); sim.Advance(0.1f); sim.Events.Clear();
        }
        Check(sim.Buildings.Exists(b => b.Faction == 0 && b.Type.Kind == BuildingKind.Warehouse), "kein Lagerhaus");
    }

    private static void OtherSide()
    {
        var here = new Simulation(new MatchSettings { Seed = 7, Size = MapSize.Klein });
        var there = new Simulation(new MatchSettings { Seed = 7, Size = MapSize.Klein, OtherSide = true });
        for (int f = 0; f < 2; f++)
        {
            Check(there.TownHall(f).Origin.Equals(here.TownHall(1 - f).Origin), "Rathaus nicht getauscht");
            Check(there.Harbors[f].Origin.Equals(here.Harbors[1 - f].Origin), "Hafen nicht getauscht");
            Check(there.ColorOf(f) == 1 - f && here.ColorOf(f) == f, "Farbe");
        }
        Scenario.Stronghold(there);
        Check(there.Buildings.Exists(b => b.Faction == 0 && b.Type.Kind == BuildingKind.Sawmill), "Dorf fehlt");
    }

    private static void Drops()
    {
        var sim = NewSim();
        var e = sim.Errlings[0];
        var tree = sim.Map.NearestNode(NodeKind.Tree, sim.TownHall(0).Center, 30);
        Check(DropRules.Evaluate(sim, e, tree.Cell.Center).Job.Kind == JobKind.Lumber, "Baum");
        var rock = sim.Map.NearestNode(NodeKind.Rock, sim.TownHall(0).Center, 30);
        Check(DropRules.Evaluate(sim, e, rock.Cell.Center).Job.Kind == JobKind.Mine, "Fels");
        Check(DropRules.Evaluate(sim, e, sim.TownHall(0).Center).Job.Kind == JobKind.Carrier, "Rathaus");
        Check(DropRules.Evaluate(sim, e, sim.Harbors[0].Center).Job.Kind == JobKind.Caravan, "Hafen");
        Check(!DropRules.Evaluate(sim, e, sim.TownHall(1).Center).Allowed, "Gegner");
    }

    private static void Assign(Simulation sim, Errling e, Vec2 p)
    {
        Check(sim.Execute(new PickUpErrling(e.Faction, 0, e.Id)), "greifen");
        Check(sim.Execute(new DropErrling(e.Faction, e.Id, p)), "absetzen " + DropRules.Evaluate(sim, e, p).Hint);
    }

    private static void Lumber()
    {
        var sim = NewSim();
        var tree = sim.Map.NearestNode(NodeKind.Tree, sim.TownHall(0).Center, 30);
        int before = sim.StockOf(0, Good.Log);
        Assign(sim, sim.Errlings[0], tree.Cell.Center);
        Run(sim, 90, Calm);
        Check(sim.StockOf(0, Good.Log) > before, "keine Stämme angekommen");
    }

    /// <summary>Ein fertiger Holzstapel neben dem Punkt: Von dort reichen Fahnen und Baupläne bis hierher.</summary>
    private static void Reach(Simulation sim, int faction, Vec2 at) =>
        sim.AddBuilding(BuildingKind.LogPile, faction,
            sim.Map.FindNear(at.ToCell(), 8, c => sim.CanPlace(BuildingKind.LogPile, c)).Value, complete: true);

    private static void FlagsNearHome()
    {
        var sim = NewSim();
        var hall = sim.TownHall(0);
        var far = sim.TownHall(1).Door;
        Check(!sim.Execute(new PlaceRaidMark(0, far)), "Fahne beim Gegner gesetzt");
        var spot = sim.Map.FindNear(far.ToCell(), 12, c => sim.CanPlace(BuildingKind.LogPile, c)).Value;
        Check(!sim.Execute(new PlaceBuilding(0, BuildingKind.LogPile, spot)), "Bauplan beim Gegner");
        var near = Spot(sim, BuildingKind.LogPile);
        Check(sim.Execute(new PlaceBuilding(0, BuildingKind.LogPile, near)), "Bauplan daheim abgelehnt");
        // Ein Schemen reicht nicht weiter, erst das fertige Haus.
        var ghost = sim.Buildings.Last();
        var beyond = ghost.Center + (ghost.Center - hall.Center) * (11f / Vec2.Distance(ghost.Center, hall.Center));
        bool before = sim.WithinReach(0, beyond, Balance.FlagReach);
        ghost.Progress = 1f;
        Check(sim.WithinReach(0, beyond, Balance.FlagReach) || before, "fertiges Haus reicht nicht weiter");
        Reach(sim, 0, far);
        Check(sim.Execute(new PlaceRaidMark(0, far)), "Fahne trotz Vorposten abgelehnt");
    }

    private static void Outposts()
    {
        var sim = NewSim();
        var ai = new AiController(1, Difficulty.Schwer);
        Run(sim, ai.Profile.FirstAttack + 5);
        for (int i = 0; i < 10; i++) sim.AddErrling(1, sim.TownHall(1).Door).IsFighter = true;
        sim.SkipTo(DayCycle.Dawn + 2f);
        bool marked = false;
        for (int t = 0; t < 10 * 900 && !marked; t++)
        {
            ai.Tick(sim, 0.1f); sim.Advance(0.1f); sim.Events.Clear();
            marked = sim.Marks.Exists(m => m.Faction == 1 &&
                                          Vec2.Distance(m.Position, sim.TownHall(0).Center) < 12);
        }
        Check(marked, "Computer kommt mit Vorposten nicht bis ans Dorf");
    }

    /// <summary>Sucht im Quelltext alle Loc.T/Loc.F und die Namen, die erst beim Anzeigen übersetzt werden.</summary>
    private static void Translations()
    {
        var keys = new System.Collections.Generic.HashSet<string>();
        foreach (var file in System.IO.Directory.GetFiles("unity/Assets/Errlings", "*.cs", System.IO.SearchOption.AllDirectories))
        {
            var text = System.IO.File.ReadAllText(file);
            foreach (var mark in new[] { "Loc.T(\"", "Loc.F(\"" })
                for (int at = text.IndexOf(mark, StringComparison.Ordinal); at >= 0; at = text.IndexOf(mark, at + 1, StringComparison.Ordinal))
                {
                    var key = new System.Text.StringBuilder();
                    for (int i = at + mark.Length; text[i] != '"'; i++)
                        key.Append(text[i] != '\\' ? text[i] : text[++i] == 'n' ? '\n' : text[i]);
                    keys.Add(key.ToString());
                }
        }
        foreach (var good in Goods.All) keys.Add(Goods.Name(good));
        foreach (var type in BuildingCatalog.All) { keys.Add(type.Name); keys.Add(type.Description); }
        Check(keys.Count > 300, "zu wenige Texte gefunden: " + keys.Count);
        var missing = keys.Where(k => !Loc.Has(k)).ToList();
        Check(missing.Count == 0, "ohne Übersetzung: " + string.Join(" | ", missing));
        foreach (var key in keys)
            foreach (var language in new[] { Language.English, Language.Korean })
            {
                Loc.Current = language;
                var other = Loc.T(key);
                Loc.Current = Language.Deutsch;
                for (int i = 0; i < 6; i++)
                    Check(key.Contains("{" + i + "}") == other.Contains("{" + i + "}"), "Platzhalter in: " + other);
            }
    }

    private static void UniqueNames()
    {
        Check(Names.Count >= 2 * Balance.MaxErrlingsPerFaction, "weniger Namen als Errlinge: " + Names.Count);
        foreach (var language in new[] { Language.Deutsch, Language.English, Language.Korean })
        {
            Loc.Current = language;
            var all = Enumerable.Range(0, Names.Count).Select(Names.Get).ToList();
            Loc.Current = Language.Deutsch;
            Check(all.Distinct().Count() == Names.Count, "doppelt in der Liste: " + language);
        }
        for (int seed = 1; seed <= 20; seed++)
        {
            var sim = NewSim(seed);
            while (sim.Errlings.Count < Names.Count) sim.AddErrling(sim.Errlings.Count % 2, sim.TownHall(0).Door);
            Check(sim.Errlings.Select(e => e.Name).Distinct().Count() == Names.Count, "Namen doppelt, Karte " + seed);
        }
    }

    private static Cell Spot(Simulation sim, BuildingKind kind) =>
        sim.Map.FindNear(sim.TownHall(0).Center.ToCell(), 20, c => sim.CanPlace(kind, c)).Value;

    private static void Building()
    {
        var sim = NewSim();
        Check(sim.Execute(new PlaceBuilding(0, BuildingKind.Sawmill, Spot(sim, BuildingKind.Sawmill))), "platzieren");
        var site = sim.Buildings.Last();
        var mine = sim.Errlings.Where(x => x.Faction == 0).ToList();
        Assign(sim, mine[0], sim.TownHall(0).Center);
        Assign(sim, mine[1], site.Center);
        Assign(sim, mine[2], site.Center);
        Check(!DropRules.Evaluate(sim, mine[3], site.Center).Allowed, "Bauarbeiter-Grenze");
        Run(sim, 180, Calm);
        Check(site.IsComplete, $"nicht fertig ({site.Progress:P0}, {site.Problem}, {site.Materials.Total})");
        Assign(sim, mine[1], site.Center);
        Run(sim, 120, Calm);
        Check(sim.StockOf(0, Good.Plank) > 4, "keine Bretter");
    }

    private static void Stuck()
    {
        var sim = NewSim();
        var bakery = sim.AddBuilding(BuildingKind.Bakery, 0, Spot(sim, BuildingKind.Bakery), complete: true);
        var e = sim.Errlings[0];
        Assign(sim, e, bakery.Center);
        Run(sim, 70, Calm);
        Check(bakery.Problem != null && bakery.StuckSeconds > 60, "kein Problem erkannt");
        Run(sim, 130, Calm);
        Check(e.Job.Kind == JobKind.Idle, "Arbeiter blieb");
    }

    private static void Hands()
    {
        var sim = NewSim();
        var e = sim.Errlings[0];
        e.Mood = 50;
        sim.Execute(new PokeErrling(0, e.Id));
        Check(e.Mood > 55, "Stupsen");
        sim.Execute(new ThreatenErrling(0, e.Id));
        Check(e.ThreatSeconds > 0 && e.Efficiency > 1f, "Drohen");
        e.Tiredness = 8;
        e.ThreatSeconds = 0;
        Run(sim, 40);
        Check(e.IsAsleep, "schläft nicht");
        float mood = e.Mood;
        sim.Execute(new PokeErrling(0, e.Id));
        Check(!e.IsAsleep && e.Mood < mood, "Wecken");
    }

    private static void Night()
    {
        var sim = NewSim();
        Calm(sim);
        var e = sim.Errlings[0];
        e.Tiredness = Balance.TiredEnoughForNight + 0.5f;
        Run(sim, 5);
        Check(!(e.Activity is SleepActivity), "schläft schon am Tag");
        sim.SkipTo(DayCycle.Nightfall + 0.1f);
        Run(sim, 2);
        Check(e.Activity is SleepActivity, "geht nachts nicht schlafen");
        Check(DayCycle.Darkness(3) == 0 && DayCycle.Darkness(10) == 1, "Dämmerung");
    }

    private static void Raids()
    {
        var sim = NewSim();
        Calm(sim);
        var enemy = sim.TownHall(1);
        var e = sim.Errlings.Find(x => x.Faction == 0);
        e.IsFighter = true;
        Check(!DropRules.Evaluate(sim, e, enemy.Center).Allowed, "Absetzen beim Gegner");
        Reach(sim, 0, enemy.Door);
        Check(sim.Execute(new PlaceRaidMark(0, enemy.Door)), "Marke setzen");
        Run(sim, 2);
        Check(e.Job is FightJob, "Raufbold folgt der Marke nicht");
        Check(!sim.Errlings.Exists(x => x.Faction == 0 && x != e && x.Job.Kind == JobKind.Fight), "Gewöhnliche folgen mit");
        var helper = sim.Errlings.Find(x => x.Faction == 0 && x != e);
        Check(sim.Execute(new JoinRaid(0, helper.Id)) && helper.Job is FightJob, "Verstärkung");
        Check(sim.Execute(new RemoveRaidMark(0, sim.Marks[0].Id)), "Marke entfernen");
        Run(sim, 2);
        Check(e.Job.Kind != JobKind.Fight, "rauft ohne Marke weiter");

        var tower = Scenario.Build(sim, 0, BuildingKind.Watchtower, 4, 0);
        var foe = sim.Errlings.Find(x => x.Faction == 1);
        sim.Events.Clear();
        foe.Position = tower.Door;
        Run(sim, 3);
        Check(foe.Health >= Errling.MaxHealth, "leerer Turm wirft");
        foe.Position = sim.Starts[1].Center;
        tower.Inputs.Add(Good.Stone, 6);
        Check(sim.Execute(new PickUpErrling(0, 0, e.Id)) && sim.Execute(new DropErrling(0, e.Id, tower.Center)), "Turm besetzen");
        Run(sim, 20);
        Check(e.InTower, "Wache nicht oben");
        foe.Position = tower.Door;
        float health = foe.Health;
        Run(sim, 3);
        Check(foe.Gone || foe.Health < health, "bemannter Turm wirft nicht");
    }

    private static void WarCosts()
    {
        var sim = NewSim();
        Calm(sim);
        var school = Scenario.Build(sim, 0, BuildingKind.BrawlSchool, 4, 0);
        var e = sim.Errlings[0];
        Assign(sim, e, school.Center);
        Run(sim, 45, Calm);
        Check(!e.IsFighter, "Ausbildung ohne Material");
        school.Inputs.Add(Good.Plank, 3);
        school.Inputs.Add(Good.Bread, 2);
        Run(sim, 45, Calm);
        Check(e.IsFighter && school.Inputs.Total == 0, "Ausbildung verbraucht nichts");

        var hall = sim.TownHall(0);
        hall.Stored.Add(Good.Gold, 1);
        e.PaidSeconds = 1;
        Run(sim, 3, Calm);
        Check(e.IsFighter && hall.Stored[Good.Gold] == 0, "Sold nicht bezahlt");
        e.PaidSeconds = 1;
        Run(sim, 3, Calm);
        Check(!e.IsFighter, "bleibt ohne Sold Raufbold");

        int food = sim.FoodStock(0);
        Reach(sim, 0, sim.TownHall(1).Door);
        sim.Execute(new PlaceRaidMark(0, sim.TownHall(1).Door));
        sim.Execute(new JoinRaid(0, e.Id));
        sim.Advance(1f);
        Check(e.RationSeconds > 0 && sim.FoodStock(0) < food, "kein Proviant genommen");
    }

    private static void Upkeep()
    {
        var sim = NewSim();
        Calm(sim);
        var tower = Scenario.Build(sim, 0, BuildingKind.Watchtower, 4, 0);
        var guard = sim.Errlings[0];
        Assign(sim, guard, tower.Center);
        Run(sim, 15, Calm);
        var foe = sim.Errlings.Find(x => x.Faction == 1);
        foe.Position = tower.Door;
        Run(sim, 3);
        Check(foe.Health >= Errling.MaxHealth, "Turm wirft ohne Steine");
        tower.Inputs.Add(Good.Stone, 1);
        foe.Position = tower.Door;
        Run(sim, 8, s => foe.Position = tower.Door);
        Check(foe.Health == Errling.MaxHealth - 4f * Balance.ThrowsPerStone, "Würfe je Stein: " + foe.Health);
        foe.Position = sim.Starts[1].Center;

        var mill = Scenario.Build(sim, 0, BuildingKind.Sawmill, -5, 0);
        sim.DamageBuilding(mill, mill.Type.Health * 0.6f);
        Check(mill.IsDamaged && mill.Demand(Good.Log) > 0, "kein Reparaturbedarf");
        var builder = sim.Errlings[1];
        Run(sim, 10, Calm);
        Assign(sim, builder, mill.Center);
        Check(builder.Job.Kind == JobKind.Build, "repariert nicht");
        Assign(sim, sim.Errlings[2], sim.TownHall(0).Center);
        Run(sim, 180, Calm);
        Check(mill.Health >= mill.Type.Health && mill.Materials.Total == 0, $"nicht geflickt ({mill.Health}, {mill.Problem})");
    }

    private static void Stores()
    {
        var sim = NewSim();
        var hall = sim.TownHall(0);
        hall.Stored.Add(Good.Log, 40 - hall.Stored[Good.Log]);
        Check(hall.FreeStorage(Good.Log) == 0 && hall.FreeStorage(Good.Stone) > 0, "Grenze je Ware");

        Scenario.Build(sim, 0, BuildingKind.House, -5, -4);
        int people = sim.Errlings.Count(x => x.Faction == 0), food = sim.FoodStock(0);
        for (int t = 0; t < 200 && sim.Errlings.Count(x => x.Faction == 0) == people; t++) Run(sim, 1, Calm);
        Check(sim.Errlings.Count(x => x.Faction == 0) > people, "kein Kind");
        Check(sim.FoodStock(0) <= food - Balance.FoodPerChild, "Kind isst nichts");
    }

    private static void NightRaid()
    {
        foreach (var level in new[] { Difficulty.Mittel, Difficulty.Schwer })
        {
            var sim = NewSim();
            var ai = new AiController(1, level);
            Run(sim, ai.Profile.FirstAttack + 5);
            for (int i = 0; i < 10; i++)
            {
                var e = sim.AddErrling(1, sim.TownHall(1).Door);
                e.IsFighter = true;
                e.Tiredness = 6;
            }
            Reach(sim, 1, sim.TownHall(0).Center);
            sim.SkipTo(DayCycle.Nightfall + 0.1f);
            Run(sim, 20);
            var troop = sim.Errlings.FindAll(e => e.Faction == 1 && e.IsFighter);
            Check(troop.FindAll(e => e.IsAsleep).Count >= 8, "Truppe schläft nicht");
            for (int t = 0; t < 200; t++) { ai.Tick(sim, 0.1f); sim.Advance(0.1f); }
            bool attacked = sim.Marks.Exists(m => m.Faction == 1);
            Check(attacked == (level == Difficulty.Schwer), "Nachtangriff auf " + level + ": " + attacked);
            if (attacked) Check(troop.FindAll(e => e.Job is FightJob).Count >= 6, "Geweckte ziehen nicht los");
        }
    }

    private static void GentleRaid()
    {
        var sim = NewSim();
        var ai = new AiController(1, Difficulty.Leicht);
        Check(ai.Profile.FirstAttack >= 30 * 60, "leichter Gegner kommt zu früh");
        Run(sim, ai.Profile.FirstAttack + 5);
        for (int i = 0; i < 6; i++) sim.AddErrling(1, sim.TownHall(1).Door).IsFighter = true;
        // Der Vorposten steht etwas abseits, sonst gilt jeder Dorfbewohner daneben als Eindringling.
        var home = sim.TownHall(0).Center;
        Reach(sim, 1, home + (sim.TownHall(1).Center - home) * (12f / Vec2.Distance(home, sim.TownHall(1).Center)));
        sim.SkipTo(DayCycle.Dawn + 2f);
        int before = sim.Buildings.Count(b => b.Faction == 0 && !b.Destroyed), most = 0;
        float since = -1, lasted = 0;
        for (int t = 0; t < 10 * 260; t++)
        {
            ai.Tick(sim, 0.1f); sim.Advance(0.1f); sim.Events.Clear();
            bool raiding = sim.Marks.Exists(m => m.Faction == 1);
            if (raiding && since < 0) since = sim.Time;
            if (!raiding && since >= 0 && lasted == 0) lasted = sim.Time - since;
            most = Math.Max(most, sim.Errlings.Count(e => e.Faction == 1 && e.Job.Kind == JobKind.Fight));
        }
        Check(since >= 0, "kein Überfall");
        Check(lasted > 0 && lasted < 140, "Überfall endet nicht: " + lasted);
        Check(!sim.Marks.Exists(m => m.Faction == 1), "Marke bleibt stehen");
        Check(sim.Errlings.Count(e => e.Faction == 1 && e.Job.Kind == JobKind.Fight) == 0, "Trupp zieht nicht heim");
        Console.WriteLine($"    Überfall {lasted:0} s, {most} Mann, Häuser {before} -> {sim.Buildings.Count(b => b.Faction == 0 && !b.Destroyed)}");
    }

    private static void AnglerStaysAshore()
    {
        var sim = NewSim();
        Calm(sim);
        var home = sim.TownHall(0).Center.ToCell();
        bool Open(Cell c)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (!sim.Map.InBounds(new Cell(c.X + dx, c.Y + dy)) || sim.Map[new Cell(c.X + dx, c.Y + dy)].Terrain != TerrainKind.Water) return false;
            return true;
        }
        var deep = sim.Map.FindNear(home, 30, Open).Value;
        var shore = sim.Map.FindNear(deep, 8, sim.Map.IsWalkable).Value.Center;
        var e = sim.Errlings.First(x => x.Faction == 0);

        e.Position = shore;
        e.Activity = null;
        var stork = new Animal(999, AnimalKind.Storch, deep.Center, new Vec2(0, 0), 60f);
        sim.Animals.Animals.Add(stork);
        e.Activity = new WatchAnimalActivity(stork);
        for (int t = 0; t < 100; t++)
        {
            sim.Advance(0.1f);
            Check(sim.Map.IsWalkable(e.Position.ToCell()), "läuft aufs Wasser: " + e.Position.X + "/" + e.Position.Y);
        }

        e.Activity = null;
        e.Path = null;
        sim.SetJob(e, new FishJob(shore, deep.Center));
        for (int t = 0; t < 100 && !e.Working; t++) sim.Advance(0.1f);
        Check(e.Working, "angelt nicht");
        e.Position = sim.TownHall(0).Door; // abgelenkt fortgelaufen, dann gestupst
        e.Path = null;
        for (int t = 0; t < 300; t++)
        {
            sim.Advance(0.1f);
            Check(!e.Working || Vec2.Distance(e.Position, shore) < 0.35f, "angelt fern vom Ufer");
            if (e.Working) return;
        }
        throw new Exception("kehrt nicht ans Wasser zurück");
    }

    private static void Hunt()
    {
        var sim = NewSim();
        foreach (var b in sim.Buildings.Where(b => b.Faction == 0 && b.Type.Kind != BuildingKind.Harbor).ToList())
            sim.RemoveBuilding(b);
        for (int i = 0; i < 5; i++) sim.AddErrling(1, sim.TownHall(1).Door);
        var ai = new AiController(1, Difficulty.Mittel);
        int most = 0;
        for (int t = 0; t < 600 * 10 && sim.Winner < 0; t++)
        {
            ai.Tick(sim, 0.1f); sim.Advance(0.1f);
            sim.Events.Clear();
            if (t % 10 == 0) most = Math.Max(most, sim.Errlings.Count(e => e.Faction == 1 && e.Job.Kind == JobKind.Fight));
        }
        Check(most > 4, "keine Verstärkung: " + most);
        Check(sim.Winner == 1, "Versprengte nicht vertrieben: " + sim.Errlings.Count(e => e.Faction == 0));
    }

    private static void Match()
    {
        var sim = NewSim(11);
        var a = new AiController(0, Difficulty.Mittel);
        var b = new AiController(1, Difficulty.Mittel);
        for (int t = 0; t < 600 * 10 && sim.Winner < 0; t++)
        {
            a.Tick(sim, 0.1f); b.Tick(sim, 0.1f); sim.Advance(0.1f);
            sim.Events.Clear();
        }
        Check(sim.Buildings.Count(x => x.Faction == 0 && x.IsComplete) >= 4, "KI baut nicht");
    }
}
