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
            P.Head = App.Screen;
            App.Players[1].Input = null;
            Application.logMessageReceived += (text, stack, type) =>
            {
                if (type == LogType.Exception || type == LogType.Error) { _failed++; File.AppendAllText(Log, "FEHLER " + text + "\n" + stack); }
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
        private IEnumerator TwoPlayers(Simulation sim, Errling busy)
        {
            var second = new ScriptedInput();
            var other = App.Players[1];
            other.Input = second;
            other.Head = App.Screen;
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

        private IEnumerator Run()
        {
            App.NewLandscape(7);
            yield return Shot("01-start");

            App.StartMatch(Difficulty.Leicht);
            yield return Frames(10);
            yield return Shot("02-beginn");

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

            // Werkzeugwahl: dreimal nach rechts = Bauplan
            for (int i = 0; i < 3; i++)
            {
                _wand.State.Stick = new Vector2(1, 0);
                yield return Frames(3);
                _wand.State.Stick = Vector2.zero;
                yield return Frames(8);
            }
            yield return Shot("04-werkzeugwahl");
            yield return Click(P.View.Center);
            Check(P.Tool == Tool.Build, "Werkzeug Bauplan gewählt (" + P.Tool + ")");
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

            File.AppendAllText(Log, _failed == 0 ? "SELBSTTEST BESTANDEN\n" : $"{_failed} Fehler\n");
            Application.Quit(_failed);
        }
    }
}
