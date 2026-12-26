using System;
using System.Collections;
using System.IO;
using System.Linq;
using Errlings.Platform;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>
    /// Automatischer Durchlauf ohne Brillen und stumm: bedient das Spiel mit künstlichen Wand-Eingaben,
    /// prüft die Wirkung, speichert Bilder und beendet sich. Aufruf: Errlings.exe -selftest Ordner
    /// </summary>
    public sealed class SelfTest : MonoBehaviour
    {
        private sealed class ScriptedInput : IPlayerInput
        {
            public Vector3 Eye, Target;
            public WandState State = new WandState { Connected = true };
            public WandState Read()
            {
                State.Aim = new Ray(Eye, Target - Eye);
                return State;
            }
        }

        public GameApp App;
        private readonly ScriptedInput _wand = new ScriptedInput();
        private string _folder;
        private int _failed;
        private PlayerController P => App.Players[0];

        private void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-selftest");
            _folder = i + 1 < args.Length ? args[i + 1] : "selftest";
            Directory.CreateDirectory(_folder);
            P.Input = _wand;
            // Wie in der Brille: Die Bilder zeigen nur, was Spieler 1 sehen darf.
            App.Screen.cullingMask = ~(1 << GameApp.PlayerLayers[1]);
            App.Players[1].Input = null;
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error) { _failed++; File.AppendAllText(Log, "FEHLER " + text + "\n" + stack); }
                // Nach einer Ausnahme läuft die Testfolge nicht weiter: beenden statt hängen.
                if (type == LogType.Exception) Application.Quit(_failed);
            };
            File.WriteAllText(Log, "");
            StartCoroutine(Run());
        }

        private string Log => Path.Combine(_folder, "selftest.txt");

        private void Check(bool ok, string what)
        {
            if (!ok) _failed++;
            File.AppendAllText(Log, (ok ? "ok    " : "FEHLT ") + what + "\n");
        }

        private void Aim(Vector3 target)
        {
            _wand.Eye = App.Screen.transform.position;
            _wand.Target = target;
        }

        private Vector3 Ground(Vec2 p) => App.World.Terrain.World(p);

        private IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        private IEnumerator Click(Vector3 target)
        {
            Aim(target);
            yield return Frames(3);
            _wand.State.Trigger = 1;
            yield return Frames(3);
            _wand.State.Trigger = 0;
            yield return Frames(3);
        }

        private IEnumerator Press(Buttons button)
        {
            _wand.State.Held = button;
            yield return Frames(3);
            _wand.State.Held = Buttons.None;
            yield return Frames(3);
        }

        private IEnumerator Shot(string name)
        {
            yield return Frames(4);
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            App.Screen.targetTexture = target;
            App.Screen.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(_folder, name + ".png"), image.EncodeToPNG());
            App.Screen.targetTexture = null;
            RenderTexture.active = null;
            Destroy(image);
            target.Release();
        }

        /// <summary>Beide greifen gleichzeitig: verschiedene Errlinge ja, denselben nein.</summary>
        /// <summary>Im Systemmenü lässt sich die Musik mit gehaltenem Trigger leiser und lauter ziehen.</summary>
        private IEnumerator MusicSlider()
        {
            float before = App.Sound.MusicLevel;
            App.TogglePause();
            yield return Frames(3);
            var panel = P.ShownGamePanel;
            Aim(panel.SlidePosition(0.5f));
            yield return Frames(3);
            _wand.State.Trigger = 1;
            yield return Frames(3);
            Aim(panel.SlidePosition(0.9f));
            yield return Frames(3);
            Check(Mathf.Abs(App.Sound.MusicLevel - 0.9f) < 0.05f && App.Phase == Phase.Paused,
                $"Musikregler folgt dem Zeiger ({App.Sound.MusicLevel:0.00})");
            _wand.State.Trigger = 0;
            yield return Frames(3);
            Aim(panel.SlidePosition(0.2f) + Vector3.down * 2f); // Zeiger weg vom Knopf
            yield return Shot("00-pause");
            yield return Frames(3);
            App.Sound.MusicLevel = before;
            App.TogglePause();
            yield return Frames(3);
        }

        private IEnumerator TwoPlayers(Simulation sim, Errling busy)
        {
            yield return MusicSlider();
            var second = new ScriptedInput();
            var other = App.Players[1];
            other.Input = second;
            var mine = sim.Errlings.Where(e => e.Faction == 0 && e != busy).Take(2).ToArray();
            var free = sim.Map.FindNear(sim.TownHall(0).Door.ToCell(), 8, sim.Map.IsWalkable).Value;
            mine[0].Position = free.Center + new Vec2(-2f, -1.5f);
            mine[1].Position = free.Center + new Vec2(2f, -1.5f);
            App.TogglePause();   // Errlinge stillhalten
            yield return Frames(3);
            App.TogglePause();
            P.View.Center = other.View.Center = Ground(free.Center);
            P.View.Span = other.View.Span = 11;
            yield return Frames(3);
            second.Eye = App.Screen.transform.position;
            second.Target = Ground(mine[1].Position) + Vector3.up * 0.35f;
            Aim(Ground(mine[0].Position) + Vector3.up * 0.35f);
            yield return Frames(1);
            _wand.State.Trigger = second.State.Trigger = 1;
            yield return Frames(3);
            Check(mine[0].HeldBy == 0 && mine[1].HeldBy == 1, $"Zwei Spieler greifen zugleich ({mine[0].HeldBy}/{mine[1].HeldBy})");
            Check(!sim.Execute(new PickUpErrling(0, 1, mine[0].Id)), "gehaltener Errling ist vergeben");
            _wand.State.Trigger = second.State.Trigger = 0;
            yield return Frames(3);
            Check(mine[0].HeldBy < 0 && mine[1].HeldBy < 0, "beide abgesetzt");
            // Der andere schaut woandershin; wer X hält, sieht dasselbe.
            other.View.Center = Ground(free.Center) + new Vector3(4, 0, 3);
            other.View.Span = 14;
            second.Target = Ground(free.Center + new Vec2(3, 2));
            yield return Frames(10);
            yield return Shot("03-mitspieler");
            yield return Press(Buttons.Overview);
            second.State.Held = Buttons.Overview;
            yield return Frames(3);
            second.State.Held = Buttons.None;
            yield return Press(Buttons.Cancel);
            second.Target = other.ShownMenu.EntryPosition(0);
            _wand.State.Held = Buttons.Peek;
            yield return Frames(70);
            Check(P.Peeking && P.Shown == other.View, "X zeigt den Ausschnitt des anderen");
            Check((P.Deeds & Deed.Peeked) != 0, "Zuschauen wird dem Tutorial gemeldet");
            yield return Shot("03-augen-des-anderen");
            _wand.State.Held = Buttons.None;
            yield return Frames(5);
            Check(!P.Peeking && P.Shown == P.View, "Loslassen führt zurück");
            second.State.Held = Buttons.Cancel;
            yield return Frames(3);
            other.Input = null;
        }

        /// <summary>Zeit für vier Bilder in Brillenauflösung (grober Anhalt für zwei Brillen).</summary>
        private float FourEyes()
        {
            var target = new RenderTexture(1216, 768, 24) { antiAliasing = 4 };
            var probe = new Texture2D(1, 1);
            App.Screen.targetTexture = target;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 10 * 4; i++) App.Screen.Render();
            RenderTexture.active = target;
            probe.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // wartet auf die Grafikkarte
            float ms = (float)clock.Elapsed.TotalMilliseconds / 10f;
            App.Screen.targetTexture = null;
            RenderTexture.active = null;
            target.Release();
            return ms;
        }

        /// <summary>Startmenü, Untermenü und Nachfrage vor dem Beenden.</summary>
        private IEnumerator Menus()
        {
            yield return Frames(10);
            yield return Shot("00-titel");
            var saved = PlayerPrefs.GetInt("sprache", 0);
            foreach (var next in new[] { Language.English, Language.Korean, Language.Deutsch })
            {
                yield return Click(P.ShownGamePanel.EntryPosition(2));
                Check(Loc.Current == next && App.Phase == Phase.Title, "Sprache umgestellt, weiter im Hauptmenü: " + next);
                // Die Tagesanzeige merkt sich ihren Text und muss die neue Sprache trotzdem übernehmen.
                var days = Resources.FindObjectsOfTypeAll<TextMesh>().Where(t => t.transform.parent != null && t.transform.parent.name == "tag" && t.text != "").ToList(); // leer: kein zweiter Spieler
                Check(days.Count > 0 && days.All(t => t.text.StartsWith(Loc.T("Tag "))), "Tagesanzeige in der neuen Sprache: " + string.Join(", ", days.Select(t => t.text)));
                yield return Shot("00-titel-" + next);
                if (next == Language.Deutsch) break;
                yield return Click(P.ShownGamePanel.EntryPosition(1));
                yield return Shot("00-einmal-" + next);
                yield return Click(P.ShownGamePanel.EntryPosition(P.ShownGamePanel.EntryCount - 1));
            }
            PlayerPrefs.SetInt("sprache", saved);
            yield return Click(P.ShownGamePanel.EntryPosition(3));
            yield return Shot("00-nachfrage");
            yield return Click(P.ShownGamePanel.EntryPosition(0));
            Check(App.Phase == Phase.Title, "Beenden fragt nach, „Nein“ führt zurück");
            yield return Click(P.ShownGamePanel.EntryPosition(1));
            Check(App.Phase == Phase.Setup, "Einmal-Spiel öffnet das Untermenü");
            yield return Shot("00-einmal");
            var setup = P.ShownGamePanel;
            var size = new Vector2(setup.Width, setup.Height);
            yield return Click(setup.EntryPosition(1));
            Check(new Vector2(P.ShownGamePanel.Width, P.ShownGamePanel.Height) == size, "Menü behält beim Umschalten seine Größe");
            yield return Shot("m-gegeneinander");
            yield return Click(P.ShownGamePanel.EntryPosition(1));
            yield return Click(P.ShownGamePanel.EntryPosition(5));
            Check(App.Phase == Phase.Title, "Zurück führt zum Start");
            var tune = Audio.SoundBank.Get(Audio.Sound.TitleMusic);
            Check(App.Sound.Track == Audio.Sound.TitleMusic && tune.Length > 40 * Audio.SoundBank.Rate && tune.Any(v => v > 0.3f),
                "am Start liegt die Tanzmusik auf");
            yield return Click(P.ShownGamePanel.EntryPosition(0));
            Check(App.Phase == Phase.Lessons, "Tutorial öffnet die Auswahl der Teile");
            yield return Shot("00-teile");
            yield return Click(P.ShownGamePanel.EntryPosition(0));
            Check(App.Tutorial != null, "Tutorial startet");
        }

        private Errling Worker(Simulation sim) =>
            sim.Errlings.FirstOrDefault(e => e.Faction == 0 && e.Job.Kind == JobKind.Idle && !e.IsChild) ??
            sim.Errlings.First(e => e.Faction == 0 && e.Job.Kind == JobKind.Build);

        private bool Put(Simulation sim, Vec2 where)
        {
            var e = Worker(sim);
            bool ok = sim.Execute(new PickUpErrling(0, 0, e.Id)) && sim.Execute(new DropErrling(0, e.Id, where));
            if (ok && e.Job.Kind == JobKind.Lumber) P.Record(Deed.PlacedLumberjack);
            return ok;
        }

        private Building Plan(Simulation sim, BuildingKind kind)
        {
            var cell = sim.Map.FindNear(sim.TownHall(0).Center.ToCell(), 16, c => sim.CanPlace(kind, c)).Value;
            sim.Execute(new PlaceBuilding(0, kind, cell));
            return sim.Buildings.Last(b => b.Faction == 0 && b.Type.Kind == kind);
        }

        /// <summary>Wartet, bis das Tutorial weiterschaltet; die Partie läuft dabei im Zeitraffer.</summary>
        private IEnumerator Passed(int step)
        {
            for (int i = 0; i < 2000 && App.Tutorial != null && App.Tutorial.Index == step && !App.Tutorial.Solved; i++)
            {
                App.Advance(0.2f);
                yield return null;
            }
            Check(App.Tutorial == null || App.Tutorial.Index > step || App.Tutorial.Solved, $"Tutorial Schritt {step + 1} erfüllbar");
            // Erledigte Aufgaben bleiben stehen, bis jemand „Weiter“ drückt.
            if (App.Tutorial != null && App.Tutorial.Index == step && App.Tutorial.Solved) App.Tutorial.Next();
            yield return Read();
        }

        /// <summary>Wartet Spielzeit ab, nicht Uhrzeit: Unter Last stockt das Bild.</summary>
        private IEnumerator Played(float seconds)
        {
            for (float t = 0; t < seconds; t += Mathf.Min(Time.deltaTime, 0.1f)) yield return null;
        }

        /// <summary>Wartet die Lesepause einer neuen Tutorialtafel ab.</summary>
        private IEnumerator Read()
        {
            while (App.Reading) yield return null;
            yield return Frames(3);
        }

        /// <summary>Während der Lesepause bewirkt nichts etwas.</summary>
        private IEnumerator ReadingLock()
        {
            yield return Frames(20);
            var before = P.View.Center;
            yield return Click(P.ShownLesson.EntryPosition(0));
            _wand.State.Stick = new Vector2(0, 1);
            yield return Frames(30);
            _wand.State.Stick = Vector2.zero;
            Check(App.Reading && App.Tutorial.Index == 0 && (P.View.Center - before).magnitude < 0.01f,
                "neue Tafel: erst lesen, nichts wirkt");
            yield return Shot("t00-lesen");
            float early = P.ShownLesson.Highlighted;
            yield return new WaitForSeconds(1.8f);
            Check(P.ShownLesson.Highlighted > 0 && P.ShownLesson.Highlighted < early - 0.3f,
                $"Rahmen läuft ab ({early:0.00} -> {P.ShownLesson.Highlighted:0.00})");
            yield return Shot("t00-rahmen");
            yield return new WaitForSeconds(1.2f);
            Check(!App.Reading, "Lesepause endet nach 3,5 Sekunden");
            Tutorial.ReadSeconds = 0.3f;
        }

        /// <summary>Spielt das Tutorial einmal durch: jeder Schritt muss sich erfüllen lassen.</summary>
        private IEnumerator TutorialRun()
        {
            var sim = App.Sim;
            var hall = sim.TownHall(0);
            Building field = null, mill = null, bakery = null;
            yield return ReadingLock();
            yield return Shot("t01-willkommen");
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Passed(0);
            yield return Shot("t01b-rahmen");
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Passed(1);
            yield return Frames(5);
            yield return Read();
            _wand.State.Stick = new Vector2(0, 1);
            yield return Passed(2);
            _wand.State.Stick = Vector2.zero;
            var from = P.View.Center;
            _wand.State.Stick = new Vector2(0, 1);
            yield return Frames(30);
            _wand.State.Stick = Vector2.zero;
            Check(P.View.Center.z - from.z > 1f, $"Stick verschiebt die Karte ({from.z:0.0} -> {P.View.Center.z:0.0})");
            // Ziehen mit der Wand: Das zählt nur hier, nicht schon beim Verschieben mit dem Stick.
            var open = sim.Map.FindNear(hall.Center.ToCell(), 12, c => sim.CanPlace(BuildingKind.House, c)).Value;
            P.View.Center = Ground(open.Center);
            yield return Frames(3);
            float panned = P.StickPanned;
            Aim(Ground(open.Center));
            yield return Frames(3);
            _wand.State.Trigger = 1;
            yield return Frames(3);
            _wand.Target += new Vector3(4f, 0, 0);
            yield return Frames(3);
            _wand.State.Trigger = 0;
            yield return Frames(3);
            Check(P.Dragged > 3f && P.StickPanned == panned, $"Ziehen zählt nicht als Stick ({P.Dragged:0.0}, {P.StickPanned - panned:0.0})");
            yield return Passed(3);
            yield return Press(Buttons.StickPress);
            Check(P.Turning, "Stick-Druck schaltet auf Drehen und Zoomen");
            yield return Passed(4);
            float span = P.View.Span;
            _wand.State.Stick = new Vector2(0, 1);
            yield return Passed(5);
            _wand.State.Stick = Vector2.zero;
            Check(P.View.Span < span, "Stick hoch zoomt heran");
            _wand.State.Stick = new Vector2(1, 0);
            yield return Passed(6);
            _wand.State.Stick = Vector2.zero;
            yield return Shot("t06-drehen");
            yield return Press(Buttons.StickPress);
            yield return Passed(7);
            P.View.Yaw = 0;
            Put(sim, sim.Map.NearestNode(NodeKind.Tree, hall.Center, 30).Cell.Center);
            yield return Passed(8);
            int idle = sim.Errlings.Count(e => e.Faction == 0 && !e.IsChild && e.Job.Kind == JobKind.Idle && e.Activity == null);
            Check(idle >= 2, $"an der Stelle gibt es Untätige ({idle})");
            yield return Shot("t09-untaetige");
            yield return Press(Buttons.NextIdle);
            yield return Passed(9);
            Put(sim, sim.Map.NearestNode(NodeKind.Rock, hall.Center, 40).Cell.Center); yield return Passed(10);
            // Von der Hand einen Schritt zurück: die Lupe; dann zwei Sekunden nichts tun.
            yield return Press(Buttons.ToolPrevious);
            yield return Shot("t10-werkzeug");
            Check(P.Tool == Tool.Hand, "Werkzeug gilt noch nicht sofort");
            yield return new WaitForSeconds(2.3f);
            Check(P.Tool == Tool.Lens, "nach zwei Sekunden Ruhe gilt die Lupe (" + P.Tool + ")");
            yield return Passed(11);
            var seen = Worker(sim);
            P.View.Center = Ground(seen.Position); P.View.Span = 11;
            yield return Frames(3);
            Aim(Ground(seen.Position) + Vector3.up * 0.35f);
            yield return Frames(10);
            yield return Shot("t08-lupe");
            Check(App.Tutorial.Index == 12, "Kurzes Zeigen genügt nicht");
            Check(P.ShownCard != null && P.ShownCard.Progressed > 0, "Fortschrittsbalken über der Karte");
            // Dem Errling folgen, bis die fünf Sekunden um sind. Er bleibt dafür stehen: Schlendert er
            // davon oder an einem anderen vorbei, beginnt das Hinsehen von vorn.
            var stay = seen.Position;
            for (float t = 0; t < 6f && App.Tutorial.Index == 12 && !App.Tutorial.Solved; t += Mathf.Min(Time.deltaTime, 0.1f)) // wie im Spiel gekappt
            {
                seen.Position = stay;
                Aim(Ground(seen.Position) + Vector3.up * 0.35f);
                yield return null;
            }
            yield return Frames(30);
            Check(App.Tutorial.Index == 12 && P.LookGoal == 0 && (P.ShownCard == null || P.ShownCard.Progressed == 0),
                "erfüllt: kein Balken mehr");
            yield return Passed(12);
            field = Plan(sim, BuildingKind.Field); yield return Passed(13);
            Put(sim, hall.Center); yield return Passed(14);
            Put(sim, field.Center); yield return Passed(15);
            Put(sim, field.Center); yield return Passed(16);
            mill = Plan(sim, BuildingKind.Sawmill);
            Put(sim, mill.Center); yield return Passed(17);
            Put(sim, mill.Center); yield return Passed(18);
            bakery = Plan(sim, BuildingKind.Bakery);
            Put(sim, bakery.Center);
            yield return Frames(5);
            yield return Shot("t15-bauen");
            yield return Passed(19);
            Put(sim, bakery.Center); yield return Passed(20);
            var dreamer = sim.Errlings.FirstOrDefault(e => e.Faction == 0 && e.Activity != null);
            Check(dreamer != null && sim.Execute(new PokeErrling(0, dreamer.Id)), "Tagträumer zum Kitzeln da");
            P.Record(Deed.Poked);
            yield return Passed(21);
            sim.Execute(new ThreatenErrling(0, sim.Errlings.First(e => e.Faction == 0).Id)); P.Record(Deed.Threatened); yield return Passed(22);
            yield return Press(Buttons.Overview);
            yield return Passed(23);
            yield return Press(Buttons.Cancel);
            Check(sim.Errlings.All(e => !e.IsAsleep), "im Tutorial schläft niemand");
            yield return Frames(5);
            yield return Shot("t22-ende");
            yield return Click(P.ShownLesson.EntryPosition(0));
            Check(App.Tutorial != null && App.Tutorial.Chapter == 1, "weiter mit Teil 2");
        }

        /// <summary>Teil 2: Engpässe, Handel, Aufwertung.</summary>
        private IEnumerator TradingRun()
        {
            var sim = App.Sim;
            var hall = sim.TownHall(0);
            var mill = sim.Buildings.First(b => b.Faction == 0 && b.Type.Kind == BuildingKind.Sawmill);
            var bakery = sim.Buildings.First(b => b.Faction == 0 && b.Type.Kind == BuildingKind.Bakery);
            var field = sim.Buildings.First(b => b.Faction == 0 && b.Type.Kind == BuildingKind.Field);
            var depot = sim.Buildings.First(b => b.Faction == 0 && b.Type.Kind == BuildingKind.Warehouse);
            yield return Frames(30);
            yield return Read();
            yield return Shot("u01-dorf");
            Check(mill.Problem != null && bakery.Problem != null, "beide Engpässe bestehen");
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Passed(0);
            // Lupe aufs Sägewerk
            yield return Press(Buttons.ToolPrevious);
            yield return new WaitForSeconds(2.3f);
            for (float t = 0; t < 5f && App.Tutorial.Index == 1 && !App.Tutorial.Solved; t += Time.deltaTime)
            {
                Aim(App.World.Terrain.World(mill.Center) + Vector3.up * 0.6f);
                yield return null;
            }
            yield return Shot("u02-lupe");
            yield return Passed(1);
            Put(sim, hall.Center); yield return Passed(2);
            Put(sim, field.Center); yield return Passed(3);
            yield return Frames(5);
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Passed(4);
            sim.Execute(new SetDeliveryRoute(0, mill.Id, bakery.Id)); P.Record(Deed.Roped);
            yield return Frames(60);
            Check(App.Tutorial.Solved && App.Tutorial.Index == 5, "Haken, aber die Tafel bleibt stehen");
            Check(App.World.GreyRopes == 1, "falscher Lieferfaden ist grau");
            P.View.Center = Ground(mill.Center); P.View.Span = 16;
            yield return Frames(10);
            yield return Shot("u06-grau");
            yield return Click(P.ShownLesson.EntryPosition(0));
            Check(App.Tutorial.Index == 6, "Weiter führt zur nächsten Aufgabe");
            sim.Execute(new SetDeliveryRoute(0, mill.Id, 0)); yield return Passed(6);
            sim.Execute(new SetDeliveryRoute(0, mill.Id, depot.Id)); yield return Passed(7);
            Check(App.World.GreyRopes == 0, "richtiger Lieferfaden ist farbig");
            var hut = Plan(sim, BuildingKind.FisherHut);
            Put(sim, hut.Center); yield return Passed(8);
            var water = sim.Map.FindNear(hall.Center.ToCell(), 30, c => sim.Map[c].Terrain == TerrainKind.Water &&
                sim.Map.FindNear(c, 2, sim.Map.IsWalkable) != null);
            Put(sim, water.Value.Center); yield return Passed(9);
            Put(sim, hut.Center); yield return Passed(10);
            Put(sim, Plan(sim, BuildingKind.LogPile).Center); yield return Passed(11);
            Put(sim, Plan(sim, BuildingKind.House).Center); yield return Passed(12);
            yield return Frames(5);
            yield return Shot("u12-hafen");
            Put(sim, sim.Harbors[0].Center); yield return Passed(13);
            yield return Passed(14);
            yield return Frames(5);
            yield return Shot("u14-rathaus");
            Check(sim.Execute(new UpgradeTownHall(0)), "Rathaus lässt sich aufwerten");
            yield return Passed(15);
            yield return Frames(5);
            yield return Click(P.ShownLesson.EntryPosition(0));
            Check(App.Tutorial != null && App.Tutorial.Chapter == 2, "weiter mit Teil 3");
        }

        /// <summary>Teil 3: Ausbildung, Turm, Angriff abwehren, Haus einreißen.</summary>
        private IEnumerator FightingRun()
        {
            var sim = App.Sim;
            yield return Frames(30);
            yield return Read();
            yield return Shot("v01-dorf");
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Passed(0);
            var school = Plan(sim, BuildingKind.BrawlSchool);
            for (int i = 0; i < school.Type.MaxBuilders; i++) Put(sim, school.Center);
            yield return Passed(1);
            Put(sim, school.Center);
            Put(sim, school.Center);
            yield return Passed(2);
            // Erklärtafel: was der Krieg kostet.
            yield return Shot("v02-kosten");
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Passed(3);
            var tower = Plan(sim, BuildingKind.Watchtower);
            Put(sim, tower.Center);
            Put(sim, tower.Center);
            yield return Passed(4);
            // Wache: ein Raufbold auf den Turm.
            var keeper = sim.Errlings.First(e => e.Faction == 0 && e.IsFighter);
            sim.Execute(new PickUpErrling(0, 0, keeper.Id));
            sim.Execute(new DropErrling(0, keeper.Id, tower.Center));
            yield return Passed(5);
            // Vorführung: Der Turm vertreibt den Späher allein.
            yield return Frames(20);
            yield return Shot("v05-turm");
            for (int i = 0; i < 200 && App.Tutorial.Index == 6 && !App.Tutorial.Solved; i++) { App.Advance(0.2f); yield return null; }
            yield return Passed(6);
            var foe = sim.Errlings.First(e => e.Faction == 1);
            sim.Execute(new PlaceRaidMark(0, foe.Position));
            for (int round = 0; round < 300 && App.Tutorial.Index == 7 && !App.Tutorial.Solved; round++)
            {
                if (round == 25) yield return Shot("v06-angriff");
                var alive = sim.Errlings.FirstOrDefault(e => e.Faction == 1 && !e.Gone);
                var mark = sim.Marks.Find(m => m.Faction == 0);
                if (alive != null && (mark == null || Vec2.Distance(mark.Position, alive.Position) > 3f))
                {
                    if (mark != null) sim.Execute(new RemoveRaidMark(0, mark.Id));
                    sim.Execute(new PlaceRaidMark(0, alive.Position));
                }
                App.Advance(0.2f);
                yield return null;
            }
            yield return Passed(7);
            foreach (var m in sim.Marks.ToList()) sim.Execute(new RemoveRaidMark(0, m.Id));
            sim.Execute(new PlaceRaidMark(0, sim.TownHall(0).Door));
            sim.Execute(new RemoveRaidMark(0, sim.Marks[0].Id));
            P.Record(Deed.Unmarked);
            yield return Passed(8);
            yield return Frames(20);
            yield return Shot("v07-gegenbesuch");
            var target = sim.Buildings.First(b => b.Faction == 1 && b.Type.Kind == BuildingKind.House);
            sim.Execute(new PlaceRaidMark(0, sim.ApproachPoint(target, sim.TownHall(0).Center)));
            yield return Passed(9);
            var helper = sim.Errlings.First(e => e.Faction == 0 && !e.IsChild && e.HeldBy < 0 && e.Job.Kind != JobKind.Fight && !e.InTower);
            Check(sim.Execute(new JoinRaid(0, helper.Id)), "Verstärkung läuft mit");
            P.Record(Deed.Reinforced);
            yield return Passed(10);
            for (int i = 0; i < 400 && App.Tutorial.Index == 11 && !App.Tutorial.Solved; i++)
            {
                if (i == 40) yield return Shot("v08-abriss");
                App.Advance(0.2f);
                yield return null;
            }
            yield return Passed(11);
            yield return Frames(5);
            Check(App.Tutorial.StepTitle == "Wer liegt vorn?" && P.Power.Visible, "der Kräftebalken wird erklärt und gezeigt");
            yield return Shot("v09-balken");
            // Angreifer zwischen Bäumen: Die Schwerter müssen durchscheinen.
            var home = sim.TownHall(0).Center;
            var tree = sim.Map.NearestNode(NodeKind.Tree, home, 30);
            var spot = tree.Cell.Center + new Vec2(0, 0.9f);
            var raider = sim.AddErrling(1, spot);
            sim.SetJob(raider, new FightJob(spot));
            yield return Frames(20);
            Check(GameObject.Find("icon Raider") != null, "über dem Angreifer schweben gekreuzte Schwerter");
            var back = (P.View.Center, P.View.Span);
            P.View.Center = Ground(spot + new Vec2(3f, 0));
            P.View.Span = 9;
            yield return Frames(30);
            yield return Shot("v10-schwerter");
            (P.View.Center, P.View.Span) = back;
            yield return Frames(30);
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Read();
            yield return Click(P.ShownLesson.EntryPosition(0));
            Check(App.Tutorial != null && App.Tutorial.Chapter == 3, "weiter mit Teil 4");
        }

        /// <summary>Teil 4: Launen und Tageslauf.</summary>
        private IEnumerator MoodRun()
        {
            var sim = App.Sim;
            yield return Frames(30);
            yield return Read();
            yield return Shot("w01-dorf");
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Passed(0);
            yield return Press(Buttons.ToolPrevious);
            yield return new WaitForSeconds(2.3f);
            var seen = sim.Errlings.First(e => e.Faction == 0);
            for (float t = 0; t < 7f && App.Tutorial.Index == 1 && !App.Tutorial.Solved; t += Time.deltaTime)
            {
                P.View.Center = Ground(seen.Position);
                Aim(Ground(seen.Position) + Vector3.up * 0.35f);
                yield return null;
            }
            yield return Passed(1);
            // Der Gelangweilte bekommt eine andere Arbeit.
            var bored = sim.Errlings.First(e => e.Faction == 0 && e.Monotony > Balance.BoredAfterHours);
            sim.Execute(new PickUpErrling(0, 0, bored.Id));
            sim.Execute(new DropErrling(0, bored.Id, sim.Map.NearestNode(NodeKind.Rock, sim.TownHall(0).Center, 40).Cell.Center));
            yield return Passed(2);
            var chatty = sim.Errlings.First(e => e.Activity is GossipActivity);
            sim.Execute(new PokeErrling(0, chatty.Id));
            P.Record(Deed.Poked);
            yield return Passed(3);
            yield return Frames(20);
            yield return Shot("w05-kreuz");
            foreach (var e in sim.Errlings.Where(e => e.Faction == 0 && e.Job.Kind == JobKind.Idle).ToList())
            {
                sim.Execute(new PickUpErrling(0, 0, e.Id));
                sim.Execute(new DropErrling(0, e.Id, sim.Map.NearestNode(NodeKind.Tree, sim.TownHall(0).Center, 30).Cell.Center));
            }
            yield return Passed(4);
            sim.Execute(new PokeErrling(0, sim.Errlings.First(e => e.Faction == 0 && e.Mood < 42).Id));
            yield return Passed(5);
            yield return Frames(5);
            yield return StrictAndKind(sim);
            Check(App.Tutorial.StepTitle == "Der Tageslauf", "nach den Übungen folgt der Tageslauf");
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Passed(12);
            yield return Passed(13);
            yield return Shot("w08-schlaf");
            sim.SkipTo(9.8f);
            yield return Frames(10);
            yield return Shot("w08-nacht");
            Check(App.Sound.Track == Audio.Sound.MusicNight, "nachts läuft die Nachtmusik");
            var sleeper = sim.Errlings.First(e => e.Faction == 0 && e.IsAsleep);
            sim.Execute(new PokeErrling(0, sleeper.Id));
            P.Record(Deed.Woke);
            yield return Passed(14);
            for (int step = 15; App.Tutorial != null && step < 17; step++)
            {
                yield return Read();
                yield return Click(P.ShownLesson.EntryPosition(0));
                yield return Frames(5);
            }
            yield return null;
            Check(App.Phase == Phase.Title && App.Tutorial == null, "Tutorial endet im Startmenü");
            Check(App.Sound.Track == Audio.Sound.TitleMusic, "zurück am Start läuft wieder die Tanzmusik");
        }

        /// <summary>Die Übungen zu Stupsen und Drohen; die Gruppendrohung mit dem Wand selbst.</summary>
        private IEnumerator StrictAndKind(Simulation sim)
        {
            Check(App.Tutorial.StepTitle == "Stupsen oder drohen?", "Stupsen und Drohen werden gegenübergestellt");
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Passed(6);
            foreach (var e in sim.Errlings.Where(e => e.Faction == 0 && e.Job.Kind == JobKind.Idle && !e.IsChild).ToList())
                sim.Execute(new ThreatenErrling(0, e.Id));
            yield return Passed(7);
            Check(App.Tutorial.StepTitle == "Alle auf einmal", "Gruppendrohung wird geübt");
            P.SelectTool(Tool.Fist);
            yield return Frames(3);
            var meeting = sim.TownHall(0).Door + new Vec2(0, -1.5f);
            Aim(Ground(meeting));
            yield return Frames(3);
            _wand.State.Trigger = 1;
            yield return new WaitForSeconds(1.4f);
            yield return Shot("w06-allen-drohen");
            _wand.State.Trigger = 0;
            yield return Passed(8);
            App.Tutorial.DoItForThem(); // dreimal drohen
            yield return Passed(9);
            var scared = sim.Errlings.First(e => e.Faction == 0 && e.FearSeconds > 0);
            sim.Execute(new PokeErrling(0, scared.Id));
            yield return Passed(10);
            yield return Click(P.ShownLesson.EntryPosition(0));
            yield return Read();
        }

        /// <summary>Alle Stimmen lassen sich laden und sind nicht stumm (der Testlauf selbst macht keinen Ton).</summary>
        private void CheckVoices()
        {
            foreach (var sound in new[] { Audio.Sound.Lift, Audio.Sound.Fall, Audio.Sound.Moan })
            for (int voice = 0; voice < Audio.SoundBank.Voices; voice++)
            {
                var data = Audio.SoundBank.Get(sound, voice);
                Check(data.Length > Audio.SoundBank.Rate / 3 && data.Any(v => Mathf.Abs(v) > 0.3f), $"Stimme {sound} {voice} klingt");
            }
        }

        /// <summary>Ein Angler am nächsten Ufer: Er schaut zum Wasser und hält eine Rute.</summary>
        private IEnumerator AnglerShot((Vector3 center, float span) back)
        {
            var sim = App.Sim;
            var angler = sim.Errlings.Last(e => e.Faction == 0 && e.HeldBy < 0 && !e.IsChild);
            var home = sim.TownHall(0).Center.ToCell();
            var water = Enumerable.Range(-20, 41).SelectMany(x => Enumerable.Range(-20, 41)
                    .Select(y => new Cell(home.X + x, home.Y + y)))
                .Where(c => sim.Map.InBounds(c) && sim.Map[c].Terrain == TerrainKind.Water)
                .OrderBy(c => Vec2.Distance(c.Center, home.Center))
                .First(c => { var shore = sim.Map.FindNear(c, 1, sim.Map.IsWalkable); return shore != null; });
            sim.Execute(new PickUpErrling(0, 0, angler.Id));
            sim.Execute(new DropErrling(0, angler.Id, water.Center));
            for (float t = 0; t < 8f && !(angler.Working && angler.Job is FishJob); t += Time.deltaTime) yield return null;
            var toWater = ((FishJob)angler.Job).Water - angler.Position;
            Check(angler.Working && Vec2.Distance(angler.Facing, toWater) < 0.01f, "Angler schaut zum Wasser");
            P.View.Center = Ground(angler.Position);
            P.View.Span = 6;
            yield return Frames(30);
            yield return Shot("03-angler");
            (P.View.Center, P.View.Span) = back;
        }

        private IEnumerator Run()
        {
            CheckVoices();
            yield return Menus();
            yield return TutorialRun();
            yield return TradingRun();
            yield return FightingRun();
            yield return MoodRun();

            App.NewLandscape(7);
            yield return Shot("01-start");

            App.StartMatch(Difficulty.Leicht);
            yield return Frames(10);
            yield return Shot("02-beginn");
            // Ein Fisch mitten im Sprung, zum Anschauen.
            var lake = App.Sim.Map.FindNear(App.Sim.TownHall(0).Center.ToCell(), 30, c => App.Sim.Map[c].Terrain == TerrainKind.Water).Value;
            var back = (P.View.Center, P.View.Span);
            P.View.Center = Ground(lake.Center); P.View.Span = 9;
            yield return Frames(3);
            App.World.Leap(lake.Center);
            yield return new WaitForSeconds(0.25f);
            yield return Shot("01-fisch");
            (P.View.Center, P.View.Span) = back;

            // Errling greifen und auf einen Baum setzen
            var sim = App.Sim;
            var errling = sim.Errlings.First(e => e.Faction == 0);
            var tree = sim.Map.NearestNode(NodeKind.Tree, sim.TownHall(0).Center, 30);
            P.View.Center = Ground(errling.Position);
            P.View.Span = 10;
            yield return Frames(3);
            Aim(Ground(errling.Position) + Vector3.up * 0.35f);
            yield return Frames(3);
            _wand.State.Trigger = 1;
            yield return Frames(3);
            Check(errling.HeldBy == 0, "Errling in der Hand");
            P.View.Center = Ground(tree.Cell.Center);
            yield return Frames(3);
            Aim(Ground(tree.Cell.Center));
            yield return Frames(20);
            yield return Shot("03-tragen");
            _wand.State.Trigger = 0;
            yield return Frames(3);
            Check(errling.Job.Kind == JobKind.Lumber, "Absetzen am Baum ergibt Holzfäller (" + errling.Job.Kind + ")");
            yield return AnglerShot(back: (P.View.Center, P.View.Span));

            yield return TwoPlayers(sim, errling);

            // Karte ziehen (an einer freien Stelle)
            var free = sim.Map.FindNear(sim.TownHall(0).Center.ToCell(), 12, c => sim.CanPlace(BuildingKind.House, c)).Value;
            P.View.Center = Ground(free.Center);
            yield return Frames(3);
            var before = P.View.Center;
            Aim(Ground(free.Center));
            yield return Frames(3);
            _wand.State.Trigger = 1;
            yield return Frames(3);
            _wand.Target += new Vector3(2f, 0, 0);
            yield return Frames(3);
            _wand.State.Trigger = 0;
            yield return Frames(3);
            Check((P.View.Center - before).x < -0.5f, $"Karte ziehen ({before} -> {P.View.Center})");

            // Werkzeugwahl: dreimal Taste 2 = Bauplan, der Trigger gilt sofort
            for (int i = 0; i < 4; i++) yield return Press(Buttons.ToolNext);
            yield return Shot("04-werkzeugwahl");
            yield return Click(P.View.Center);
            Check(P.Tool == Tool.Build, "Werkzeug Bauplan gewählt (" + P.Tool + ")");
            yield return Frames(3);
            if (P.ShownMenu != null)
            {
                P.View.Yaw += 70;
                yield return Frames(4);
                float off = Quaternion.Angle(P.ShownMenu.Root.transform.rotation,
                    Quaternion.LookRotation(P.View.Center - P.Eye, Vector3.up));
                Check(off < 5f, $"Menü bleibt beim Drehen dem Betrachter zugewandt ({off:0}°)");
                P.View.Yaw -= 70;
                yield return Frames(3);
            }
            else Check(false, "Baumenü ist offen");
            // Bauen will gehalten werden: ein Klick genügt nicht.
            yield return Click(P.ShownMenu.EntryPosition(0));
            Check(P.ShownMenu != null, "Kurzer Klick baut noch nichts");
            _wand.State.Trigger = 1;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("05-halten");
            for (float t = 0; t < 3f && P.ShownMenu != null; t += Mathf.Min(Time.deltaTime, 0.1f)) yield return null; // Spielzeit: unter Last stockt das Bild
            Check(P.ShownMenu == null, "Eine Sekunde halten wählt aus");
            _wand.State.Trigger = 0;
            yield return Frames(3);
            yield return Shot("05-baumenue");
            _wand.State.Held = Buttons.Cancel;
            yield return Frames(3);
            _wand.State.Held = Buttons.None;

            // Gebäude planen (direkt per Befehl) und Alltag im Zeitraffer
            App.Sim.Execute(new PlaceBuilding(0, BuildingKind.House, free));
            var helper = new AiController(0, Difficulty.Mittel);
            for (int i = 0; i < 900; i++) { helper.Tick(sim, 0.1f); App.Advance(0.1f); if (i % 100 == 0) yield return null; }
            P.View.Center = Ground(sim.TownHall(0).Center);
            P.View.Span = 14;
            yield return Frames(30);
            yield return Shot("06-alltag");
            P.View.Span = 8;
            yield return Frames(10);
            yield return Shot("07-nah");

            for (int i = 0; i < 4200; i++) { helper.Tick(sim, 0.1f); App.Advance(0.1f); if (i % 200 == 0) yield return null; }
            P.View.Span = 22;
            yield return Frames(30);
            yield return Shot("08-dorf");
            _wand.State.Held = Buttons.Overview;
            yield return Frames(3);
            _wand.State.Held = Buttons.None;
            yield return Shot("09-uebersicht");
            _wand.State.Held = Buttons.Cancel;
            yield return Frames(3);
            _wand.State.Held = Buttons.None;
            P.View.Span = sim.Map.Width * 1.1f;
            P.View.Center = new Vector3(sim.Map.Width / 2f, 0, sim.Map.Height / 2f);
            yield return Frames(10);
            yield return Shot("10-adler");

            float start = Time.realtimeSinceStartup;
            yield return Frames(120);
            File.AppendAllText(Log, $"Bildrate Gesamtansicht: {120f / (Time.realtimeSinceStartup - start):0} B/s\n");
            File.AppendAllText(Log, $"Vier Augenbilder, Gesamtansicht: {FourEyes():0.0} ms\n");
            P.View.Center = Ground(sim.TownHall(0).Center);
            P.View.Span = 14;
            yield return Frames(10);
            yield return Shot("11-spaet");
            File.AppendAllText(Log, $"Vier Augenbilder, Dorf nah: {FourEyes():0.0} ms\n");

            yield return Feedback(App.Sim);
            yield return SplitTutorial();
            yield return VersusMatch();
            yield return SkipThrough();

            File.AppendAllText(Log, _failed == 0 ? "SELBSTTEST BESTANDEN\n" : $"{_failed} Fehler\n");
            Application.Quit(_failed);
        }

        /// <summary>Tutorial zu zweit: zwei Dörfer, jeder lernt für sich, der Blick des anderen zuerst.</summary>
        private IEnumerator SplitTutorial()
        {
            var mate = new ScriptedInput { Eye = App.Screen.transform.position };
            var other = App.Players[1];
            _wand.State = new WandState { Connected = true };
            // Erst allein beginnen, dann kommt der zweite dazu: Er darf nicht im selben Dorf landen.
            other.Input = null;
            yield return Frames(3);
            App.StartTutorial(0);
            yield return Frames(10);
            var alone = App.SimOf(0);
            var lesson = App.SessionOf(0).Tutorial;
            Check(!App.Separate, "allein: ein Dorf");
            other.Input = mate;
            yield return Frames(10);
            Check(App.Separate && App.SimOf(0) == alone && App.SimOf(1) != alone && App.SessionOf(0).Tutorial == lesson,
                "wer dazukommt, bekommt ein eigenes Dorf; der erste macht weiter");
            Check(App.SessionOf(1).Tutorial.Panel().body.Contains("eigenen Karte"), "dem Neuen wird zuerst das X gezeigt");
            mate.Target = App.Screen.transform.position + App.Screen.transform.forward * 30;
            yield return Frames(5);
            App.StartTutorial(0);
            yield return Frames(30);
            Check(App.Separate && App.SimOf(0) != App.SimOf(1), "zwei getrennte Dörfer");
            var theirHall = App.SimOf(1).TownHall(0).Center;
            Check(Vec2.Distance(App.SimOf(0).TownHall(0).Center, theirHall) > 10f && App.SimOf(1).ColorOf(0) == 1 &&
                  App.SimOf(0).ColorOf(0) == 0, "Spieler 2 wohnt am anderen Rathaus und ist rot");
            Check(DayCycle.Darkness(App.SimOf(0).Hour) == 0f && DayCycle.Darkness(App.SimOf(1).Hour) > 0.3f,
                "beim einen ist Tag, beim anderen Abend");
            Check((other.View.Center - Ground(theirHall)).magnitude < 4f, "Spieler 2 beginnt mit Blick auf sein Rathaus");
            Check(App.WorldOf(1).Root.GetComponentsInChildren<MeshRenderer>().All(r => r.gameObject.layer == 11) &&
                  (App.Screen.cullingMask & (1 << 11)) == 0, "das Dorf des anderen ist ohne X unsichtbar");
            var first = App.SessionOf(0).Tutorial;
            var second = App.SessionOf(1).Tutorial;
            Check(first.Panel().body.Contains("eigenen Karte"), "zuerst wird der Blick des anderen vorgestellt");
            Check(Shows(P.ShownLesson, "Zwei Welten"), "nach dem Neustart steht die neue Tafel da, nicht die alte");
            yield return Shot("z01-augen");
            int own = App.Screen.cullingMask;
            _wand.State.Held = Buttons.Peek;
            yield return Frames(20);
            Check(P.Peeking && App.Screen.cullingMask != own, "X zeigt die Welt des anderen");
            yield return Shot("z02-zuschauen");
            for (float t = 0; t < 4f && !first.Solved; t += Mathf.Min(Time.deltaTime, 0.1f)) yield return null;
            _wand.State.Held = Buttons.None;
            yield return new WaitForSeconds(2f);
            Check(first.Solved && !second.Solved && second.Index == 0, "jeder hat seinen eigenen Fortschritt");
            var hall = App.SimOf(0).TownHall(0);
            var tree = App.SimOf(0).Map.NearestNode(NodeKind.Tree, hall.Center, 30).Cell.Center;
            int before = App.SimOf(1).Errlings.Count(e => e.Job.Kind == JobKind.Lumber);
            Put(App.SimOf(0), tree);
            Check(App.SimOf(1).Errlings.Count(e => e.Job.Kind == JobKind.Lumber) == before, "das Dorf des anderen bleibt unberührt");
            // Beide schauen gleichzeitig: Jeder liest genau einen Hinweis, wessen Blick er hat.
            yield return Read();
            _wand.State.Held = Buttons.Peek;
            mate.State.Held = Buttons.Peek;
            yield return Frames(30);
            Check(P.Peeking && other.Peeking && Hints(P) == "Du siehst, was Spieler 2 sieht." &&
                  Hints(other) == "Du siehst, was Spieler 1 sieht.", $"ein Hinweis je Spieler: '{Hints(P)}' / '{Hints(other)}'");
            yield return Shot("z02b-beide-schauen");
            _wand.State.Held = Buttons.None;
            yield return Frames(10);
            Check(other.Peeking && Hints(P) == "" && Hints(other) == "Du siehst, was Spieler 1 sieht.", "nur wer schaut, liest den Hinweis");
            mate.State.Held = Buttons.None;
            yield return Frames(5);
            // Auch das andere Dorf muss sich bis zum Ende durchspielen lassen.
            for (int chapter = 0; chapter < Tutorial.Chapters.Length; chapter++)
            {
                App.StartTutorial(chapter);
                yield return Frames(3);
                var lessons = App.SessionOf(1).Tutorial;
                bool all = true;
                string open = "";
                while (lessons.Index + 1 < lessons.Count)
                {
                    lessons.DoItForThem();
                    App.Advance(1f);
                    for (int i = 0; i < 300 && !lessons.Fulfilled && lessons.StepTitle == "Feierabend"; i++) App.Advance(1f);
                    if (!lessons.Fulfilled) { all = false; open += " " + lessons.StepTitle; }
                    lessons.Next();
                    yield return null;
                }
                Check(all, $"Teil {chapter + 1} im anderen Dorf erfüllbar:{open}");
            }
            // Wer fertig ist, schaut von selbst zu; das Tutorial des anderen läuft weiter.
            var still = App.SessionOf(0).Tutorial;
            App.SessionOf(1).Tutorial.Next();
            yield return Frames(10);
            Check(App.Phase == Phase.Playing && App.SessionOf(0).Tutorial == still && other.Spectating && other.Peeking,
                "nach dem Ende schaut man beim anderen zu");
            mate.State.Held = Buttons.Peek;
            yield return Frames(5);
            Check(!other.Peeking, "X zeigt dem Zuschauer das eigene Dorf");
            mate.State.Held = Buttons.None;
            other.Input = null;
            yield return Frames(3);
        }

        private static bool Shows(FloatingPanel panel, string text) =>
            panel != null && panel.Root.GetComponentsInChildren<TextMesh>().Any(t => t.text.Contains(text));

        /// <summary>Die „Du siehst …“-Zeilen, die ein Spieler vor sich hat.</summary>
        private static string Hints(PlayerController player) => string.Join(" ", UnityEngine.Object.FindObjectsOfType<TextMesh>()
            .Where(t => t.gameObject.layer == player.Layer && t.text.Contains("Du siehst")).Select(t => t.text.Trim()));

        /// <summary>Spieler gegen Spieler: zwei Parteien, kein Computer, kein Zuschauen.</summary>
        private IEnumerator VersusMatch()
        {
            var mate = new ScriptedInput { Eye = App.Screen.transform.position };
            var other = App.Players[1];
            other.Input = mate;
            mate.Target = App.Screen.transform.position + App.Screen.transform.forward * 30;
            App.NewLandscape(7);
            yield return Frames(3);
            App.StartMatch(Difficulty.Mittel, true);
            yield return Frames(30);
            var sim = App.Sim;
            Check(!App.Separate && App.FactionOf(0) == 0 && App.FactionOf(1) == 1, "jeder führt sein Volk");
            Check((other.View.Center - Ground(sim.TownHall(1).Center)).magnitude < 4f, "Spieler 2 beginnt bei seinem Rathaus");
            _wand.State.Held = Buttons.Peek;
            yield return Frames(20);
            Check(!P.Peeking, "Gegeneinander schaut man sich nicht zu");
            _wand.State.Held = Buttons.None;
            int theirs = sim.Errlings.Count(e => e.Faction == 1 && e.Job.Kind != JobKind.Idle);
            App.Advance(20f);
            Check(sim.Errlings.Count(e => e.Faction == 1 && e.Job.Kind != JobKind.Idle) == theirs, "kein Computer spielt mit");
            yield return Frames(10);
            yield return Shot("z03-gegeneinander");
            Check(App.World.Root.GetComponentsInChildren<MeshRenderer>(true).Any(r => r.gameObject.layer == App.Players[1].Layer),
                  "Hinweise des Gegners liegen auf seiner Ebene");
            // Verloren ist, wer weder Häuser noch Errlinge hat.
            foreach (var b in sim.Buildings.Where(b => b.Faction == 1 && b.Type.Kind != BuildingKind.Harbor).ToList()) sim.DamageBuilding(b, 100000);
            foreach (var e in sim.Errlings.Where(e => e.Faction == 1).ToList()) sim.DamageErrling(e, 100000);
            App.Advance(3f);
            yield return Frames(20);
            Check(App.Phase == Phase.Over && App.GamePanel(0).Value.title == "Gewonnen!" &&
                  App.GamePanel(1).Value.title == "Verloren ...", $"Sieg und Niederlage je Spieler ({App.Phase})");
            yield return Shot("z04-ende");
            other.Input = null;
        }

        /// <summary>Alles überspringen: Danach muss jedes Mal der verlangte Stand da sein.</summary>
        private IEnumerator SkipThrough()
        {
            _wand.State = new WandState { Connected = true };
            App.Players[1].Input = null;
            for (int chapter = 0; chapter < Tutorial.Chapters.Length; chapter++)
            {
                App.StartTutorial(chapter);
                yield return Frames(3);
                var lessons = App.Tutorial;
                while (lessons.Index + 1 < lessons.Count)
                {
                    lessons.DoItForThem();
                    App.Advance(1f);
                    // Feierabend: Das Einschlafen dauert von selbst.
                    for (int i = 0; i < 300 && !lessons.Fulfilled && lessons.StepTitle == "Feierabend"; i++) App.Advance(1f);
                    Check(lessons.Fulfilled, $"Teil {chapter + 1}, übersprungen ist erledigt: {lessons.StepTitle}");
                    if (chapter == 0 && lessons.StepTitle == "Holz")
                        Check(App.Sim.Errlings.Any(e => e.Faction == 0 && e.Job.Kind == JobKind.Lumber), "Holzfäller nach Überspringen");
                    lessons.Next();
                    yield return null;
                }
            }
        }

        /// <summary>Rückmeldungen: Töne (nur angefordert, der Test ist stumm), Wegweiser, Schilder.</summary>
        private IEnumerator Feedback(Simulation sim)
        {
            var heard = new System.Collections.Generic.HashSet<Audio.Sound>();
            App.Sound.Requested = s => heard.Add(s);
            foreach (Audio.Sound s in System.Enum.GetValues(typeof(Audio.Sound)))
                Check(Audio.SoundBank.Get(s).Length > 100, "Geräusch vorhanden: " + s);

            // Zurück zur Hand: blättern, der Trigger übernimmt sofort.
            for (int n = 0; n < 12 && P.Tool != Tool.Hand; n++)
            {
                yield return Press(Buttons.ToolNext);
                yield return Click(P.View.Center);
            }
            _wand.State.Held = Buttons.Cancel;
            yield return Frames(3);
            _wand.State.Held = Buttons.None;

            // Vor die Häuser der Roten darf man niemanden setzen: Das muss man hören.
            var one = sim.Errlings.First(e => e.Faction == 0 && !e.IsChild && e.HeldBy < 0 && !e.InTower && !e.IsAsleep);
            P.View.Center = Ground(one.Position);
            P.View.Span = 9;
            yield return Frames(3);
            Aim(Ground(one.Position) + Vector3.up * 0.35f);
            yield return Frames(3);
            _wand.State.Trigger = 1;
            yield return Frames(3);
            Check(one.HeldBy == 0, "Errling zum Absetzen in der Hand (" + P.Tool + ")");
            var foeHall = sim.TownHall(1);
            if (one.HeldBy == 0 && foeHall != null)
            {
                P.View.Center = Ground(foeHall.Center);
                yield return Frames(3);
                Aim(Ground(foeHall.Center));
                yield return Frames(5);
            }
            heard.Clear();
            _wand.State.Trigger = 0;
            yield return Frames(3);
            Check(heard.Contains(Audio.Sound.Nope), "Fehlerton beim abgelehnten Absetzen");

            // Ein eigenes Haus fällt, während man woanders hinschaut.
            var lost = sim.Buildings.First(b => b.Faction == 0 && b.Type.Kind != BuildingKind.TownHall && b.Type.Kind != BuildingKind.Harbor);
            P.View.Center = new Vector3(lost.Center.X + 20, 0, lost.Center.Y + 6);
            P.View.Span = 14;
            yield return Frames(3);
            heard.Clear();
            sim.DamageBuilding(lost, 100000);
            App.Advance(0.1f);
            yield return Frames(3);
            Check(heard.Contains(Audio.Sound.Warning), "Warnton beim zerstörten Haus");
            Check(P.Arrows > 0, "Pfeil zum Ort des Geschehens");
            yield return Shot("12-pfeil");

            var hurt = sim.Errlings.First(e => e.Faction == 0);
            heard.Clear();
            sim.DamageErrling(hurt, 1);
            App.Advance(0.1f);
            Check(heard.Contains(Audio.Sound.Hit), "Treffer ist zu hören");

            var hall = sim.TownHall(0);
            hall.Stored.Add(Good.Log, 40);
            P.View.Center = Ground(hall.Center);
            P.View.Span = 17;
            // Erst wenn die Meldungen weg sind, sieht man das Schild.
            yield return new WaitForSeconds(5f);
            yield return Shot("13-lager-voll");

            // Hasen-Kängurus: ein Feld mit Bauer und Hasen, eines mit Wache, eines mit Zaun.
            // Hasen gibt es nur bei Tag.
            for (int i = 0; i < 400 && sim.Hour > 2f; i++) App.Advance(1f);
            Check(sim.Hour <= 2f, "es wird wieder Morgen");
            var meadow = sim.Map.FindNear(hall.Center.ToCell(), 20, c => sim.CanPlace(BuildingKind.Field, c)).Value;
            var raided = sim.AddBuilding(BuildingKind.Field, 0, meadow, true);
            var watched = sim.AddBuilding(BuildingKind.Field, 0,
                sim.Map.FindNear(meadow, 12, c => sim.CanPlace(BuildingKind.Field, c)).Value, true);
            var fenced = sim.AddBuilding(BuildingKind.Field, 0,
                sim.Map.FindNear(meadow, 12, c => sim.CanPlace(BuildingKind.Field, c)).Value, true);
            fenced.Fenced = true;
            var staff = sim.Errlings.Where(e => e.Faction == 0 && !e.IsChild && e.HeldBy < 0).Take(2).ToArray();
            staff[0].Position = raided.Center;
            staff[1].Position = watched.Center;
            sim.SetJob(staff[0], new WorkshopJob(raided));
            staff[1].IsFighter = true;
            foreach (var e in staff) { e.Activity = null; e.Tiredness = 0; e.CarriedCount = 0; }
            // Nur diese Hasen und als offenes Feld nur dieses eine, sonst hängt das Ergebnis am Zufall der Karte.
            sim.Hares.Hares.Clear();
            foreach (var other in sim.Buildings)
                if (other.Type.Kind == BuildingKind.Field && other != raided && other != watched) other.Fenced = true;
            // Gezählt wird, wer es auf das Feld abgesehen hat: Der Bauer jagt sie, sie sitzen nicht alle still darauf.
            for (int i = 0; i < 3; i++) sim.Hares.Add(raided.Center + new Vec2(i * 0.5f - 0.5f, 0.2f * i));
            sim.Hares.Add(fenced.Center + new Vec2(2f, -1f));
            App.Advance(1f);
            Check(sim.Hares.Hares.Count(h => h.Field == raided) == 3 && fenced.Hares == 0, $"Hasen sitzen auf dem offenen Feld, nicht hinter dem Zaun ({raided.Hares}/{fenced.Hares}; {string.Join(" ", sim.Hares.Hares.Select(h => (h.Field == null ? "-" : h.Field == raided ? "offen" : h.Field == watched ? "bewacht" : "anderes") + "@" + Vec2.Distance(h.Position, raided.Center).ToString("0.0")))})");
            // Erst jetzt die Wache: Sie verscheucht auch Hasen auf dem Nachbarfeld.
            sim.SetJob(staff[1], new FieldGuardJob(watched));
            App.Advance(2f);
            P.View.Center = Ground(new Vec2((raided.Center.X + watched.Center.X + fenced.Center.X) / 3f,
                (raided.Center.Y + watched.Center.Y + fenced.Center.Y) / 3f));
            P.View.Span = 9;
            yield return Frames(20);
            yield return Shot("14-hasen");

            Check(P.Power.Visible && Mathf.Abs(P.Power.Share - Errlings.Logic.Descriptions.PowerShare(sim)) < 0.05f,
                $"Kräftebalken zeigt das Verhältnis ({P.Power.Share:0.00})");

            // Ganz nah am Rathaus: Seine hohe Tafel muss trotzdem ganz im Bild sein.
            P.SelectTool(Tool.Hand);
            P.View.Center = Ground(hall.Center);
            P.View.Span = 7;
            yield return Frames(3);
            yield return Click(Ground(hall.Center));
            var card = P.ShownMenu;
            Check(card != null, "Rathaustafel ist offen");
            if (card != null)
            {
                yield return Frames(10);
                float upper = App.Screen.WorldToViewportPoint(card.Root.transform.TransformPoint(new Vector3(0, card.Height / 2, 0))).y;
                float lower = App.Screen.WorldToViewportPoint(card.Root.transform.TransformPoint(new Vector3(0, -card.Height / 2, 0))).y;
                Check(upper <= 1f && lower >= 0.23f, $"Rathaustafel ganz im Bild ({lower:0.00} bis {upper:0.00})");
                yield return Shot("15-rathaus-nah");
            }

            // Ohne Essen wird die Zahl in der Warenleiste rot.
            foreach (var b in sim.Buildings)
                if (b.Faction == 0)
                    foreach (var g in Errlings.Sim.Goods.All)
                        while (b.Stored.TryRemove(g) || b.Outputs.TryRemove(g)) { }
            yield return Frames(90);
            yield return Shot("16-essen-knapp");

            // Eine Fahne steht erst nach einer Sekunde Halten; kurzes Antippen setzt keine.
            P.CloseMenu();
            P.SelectTool(Tool.Mark);
            P.View.Center = Ground(hall.Center);
            P.View.Span = 14;
            yield return Frames(5);
            int marks = sim.Marks.Count(m => m.Faction == 0);
            var spot = Ground(hall.Center + new Errlings.Sim.Vec2(4, -4));
            yield return Click(spot);
            Check(sim.Marks.Count(m => m.Faction == 0) == marks, "Antippen setzt keine Fahne");
            Aim(spot);
            _wand.State.Trigger = 1;
            yield return Played(0.5f);
            Check(P.Hold.Fraction > 0.3f && P.Hold.Fraction < 0.8f, $"Ladebalken läuft ({P.Hold.Fraction:0.00})");
            yield return Shot("17-fahne-halten");
            yield return Played(0.9f);
            _wand.State.Trigger = 0;
            yield return Frames(3);
            Check(sim.Marks.Count(m => m.Faction == 0) == marks + 1, "nach 1 s steht die Fahne");
            foreach (var m in sim.Marks.Where(m => m.Faction == 0).ToList()) sim.RemoveMark(m);
            // Drohen und Kitzeln: hörbar, und auch mit verrutschtem Zeiger.
            P.SelectTool(Tool.Fist);
            // Möglichst einer, der für sich steht: Im Gedränge trifft die Geste sonst den Nachbarn.
            var victim = sim.Errlings.Where(e => e.Faction == 0 && !e.IsChild && !e.IsAsleep && e.HeldBy < 0 && e.FearSeconds <= 0)
                .OrderByDescending(e => sim.Errlings.Where(o => o != e && !o.Gone).Min(o => Errlings.Sim.Vec2.Distance(o.Position, e.Position))).First();
            victim.Forgive();
            heard.Clear();
            yield return Slip(victim);
            Check(victim.RecentFrights(sim.Time) == 1 && heard.Contains(Audio.Sound.Grumble), $"Drohen trifft trotz Verrutschen und ist zu hören (Opfer {victim.RecentFrights(sim.Time)}, bedroht: " +
                $"{string.Join(",", sim.Errlings.Where(e => e.RecentFrights(sim.Time) > 0).Select(e => e.Id))}, Opfer ist {victim.Id}, " +
                $"Nachbar in {sim.Errlings.Where(o => o != victim && !o.Gone).Min(o => Errlings.Sim.Vec2.Distance(o.Position, victim.Position)):0.0}, gehört: {string.Join(",", heard)})");
            P.SelectTool(Tool.Finger);
            heard.Clear();
            yield return Slip(victim);
            Check(heard.Contains(Audio.Sound.Giggle), "Kitzeln trifft beim ersten Druck");
            App.Sound.Requested = null;
        }

        /// <summary>Zielt auf den Errling und drückt dann ein Stück daneben ab, wie beim Rucken des Wands.</summary>
        private IEnumerator Slip(Errlings.Sim.Errling victim)
        {
            victim.Activity = null;
            Aim(Ground(victim.Position));
            yield return Frames(3);
            Aim(Ground(victim.Position + new Errlings.Sim.Vec2(0.8f, 0)));
            _wand.State.Trigger = 1;
            yield return Frames(3);
            _wand.State.Trigger = 0;
            yield return Frames(3);
        }
    }
}
