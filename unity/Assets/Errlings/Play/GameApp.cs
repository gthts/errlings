using System;
using System.Collections.Generic;
using System.Linq;
using Errlings.Audio;
using Errlings.Platform;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    public enum Phase { Title, Lessons, Setup, Playing, Paused, Over }

    /// <summary>
    /// Spielablauf: Startmenü mit Landschaftsvorschau, Partie, Pause, Ende. Läuft bewusst nach dem
    /// TiltFiveManager2, damit Wand-Lage und Brett zum selben Bild gehören (Karte ziehen).
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class GameApp : MonoBehaviour, IPlayHost
    {
        public static readonly int[] PlayerLayers = { 8, 9 };

        public Simulation Sim { get; private set; }
        public WorldView World { get; private set; }
        public SoundDirector Sound { get; private set; }
        public bool Playing => Phase == Phase.Playing;
        public Phase Phase { get; private set; }
        public int PanelRevision { get; private set; }
        public readonly PlayerController[] Players = new PlayerController[2];
        public Camera Screen { get; private set; }

        private readonly MatchSettings _settings = new MatchSettings();
        private AiController _ai;
        private TiltFiveRig _rig;
        private IPlayerInput _mouse;
        private readonly IPlayerInput[] _wands = new IPlayerInput[2];
        private bool _testRun;
        private float _alarmPause, _lossPause, _defeatPause, _desertPause;
        private readonly List<Alert> _alerts = new List<Alert>();
        public IReadOnlyList<Alert> Alerts => _alerts;

        /// <summary>Merkt einen Ort vor, auf den die Spieler hingewiesen werden.</summary>
        private void Raise(IconKind icon, Vec2 at)
        {
            var old = _alerts.Find(a => a.Icon == icon && Vec2.Distance(a.At, at) < 8f);
            if (old == null)
            {
                if (_alerts.Count >= Alert.Most) _alerts.RemoveAt(0);
                _alerts.Add(old = new Alert { Icon = icon });
            }
            old.At = at;
            old.Left = 6f;
        }

        /// <summary>Ein Verlust: Warnton, Meldung und Wegweiser.</summary>
        private void Loss(string text, Vec2 at, ref float pause)
        {
            Raise(IconKind.Alarm, at);
            if (_lossPause <= 0) { _lossPause = 4f; Sound.For(-1, Audio.Sound.Warning); }
            if (pause > 0) return;
            pause = 8f;
            Tell(text);
        }
        private Advisor _advisor;
        public Tutorial Tutorial { get; private set; }
        private (string question, Action yes)? _confirm;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Errlings").AddComponent<GameApp>();

        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            _testRun = args.Contains("-selftest");
            bool mute = _testRun || args.Contains("-stumm");
            // Testläufe belegen keine Brillen; -mitbrillen nur für die Prüfung des SDK-Starts ohne angesteckte Brille.
            bool glasses = !args.Contains("-ohnebrille") && (!_testRun || args.Contains("-mitbrillen"));
            Application.targetFrameRate = 60;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadows = ShadowQuality.Disable;
            Application.runInBackground = true;

            Screen = new GameObject("Bildschirm").AddComponent<Camera>();
            Screen.clearFlags = CameraClearFlags.SolidColor;
            Screen.backgroundColor = new Color(0.16f, 0.14f, 0.18f);
            Screen.gameObject.AddComponent<AudioListener>();
            _mouse = new MouseInput(Screen);

            if (glasses)
            {
                try
                {
                    _rig = new TiltFiveRig(Screen, PlayerLayers);
                    for (int i = 0; i < 2; i++) _wands[i] = _rig.Input(i);
                }
                catch (Exception ex) { Debug.LogWarning("Tilt Five nicht verfügbar: " + ex.Message); }
            }
            Sound = new SoundDirector(mute, glasses, gameObject);
            for (int i = 0; i < 2; i++) Players[i] = new PlayerController(i, PlayerLayers[i], this);
            Players[0].Mate = Players[1];
            Players[1].Mate = Players[0];

            _settings.Seed = UnityEngine.Random.Range(1, 100000);
            ShowTitle();
            if (_testRun) gameObject.AddComponent<SelfTest>().App = this;
        }

        private void OnApplicationQuit() => Sound.Shutdown();

        // ---- Ablauf -----------------------------------------------------------

        public void ShowTitle()
        {
            NewLandscape(UnityEngine.Random.Range(1, 100000));
            Phase = Phase.Title;
        }

        /// <summary>Feste kleine Karte, ruhige Errlinge, untätiger Gegner. Teil 0 bis 2.</summary>
        public void StartTutorial(int chapter)
        {
            var normal = _settings.Size;
            _settings.Size = MapSize.Klein;
            _settings.Calm = true;
            NewLandscape(7);
            _settings.Size = normal;
            Phase = Phase.Playing;
            if (chapter == 1) Scenario.TradingVillage(Sim);
            if (chapter == 2) Scenario.Stronghold(Sim);
            if (chapter == 3) Scenario.Homestead(Sim);
            var hall = Sim.TownHall(0).Center;
            foreach (var p in Players) p.Reset(new Vec2(hall.X, hall.Y - 1));
            _ai = null;
            _advisor = null;
            Tutorial = new Tutorial(chapter, Sim, Players, ShowTitle, StartTutorial);
            PanelRevision++;
        }

        /// <summary>Neue Welt als Vorschau hinter dem Startmenü.</summary>
        public void NewLandscape(int seed)
        {
            _settings.Seed = seed;
            _confirm = null;
            Tutorial = null;
            World?.Destroy();
            foreach (var p in Players) p.Reset(new Vec2(0, 0));
            Sim = new Simulation(new MatchSettings
            {
                Size = _settings.Size, Seed = seed, Difficulty = _settings.Difficulty, Calm = _settings.Calm
            });
            _settings.Calm = false;
            World = new WorldView(Sim);
            _alerts.Clear();
            World.Splashed = at => Sound.At(Audio.Sound.Splash, at, 0.3f);
            foreach (var p in Players)
            {
                p.Reset(new Vec2(Sim.Map.Width / 2f, Sim.Map.Height / 2f));
                p.View.Span = Sim.Map.Width * 0.9f;
            }
            Phase = Phase.Setup;
            PanelRevision++;
        }

        public void StartMatch(Difficulty difficulty)
        {
            _settings.Difficulty = difficulty;
            _ai = new AiController(1, difficulty);
            Tutorial = null;
            Phase = Phase.Playing;
            PanelRevision++;
            var hall = Sim.TownHall(0).Center;
            _advisor = new Advisor();
            foreach (var p in Players)
            {
                p.Reset(new Vec2(hall.X + (p.Player == 0 ? 0 : 1), hall.Y - 1));
                p.Toast("Setzt eure Errlinge an die Arbeit! Stick: Karte schieben. 1/2: Werkzeug. Y: Untätige finden. X: Blick des anderen.", 9f);
            }
        }

        public void TogglePause()
        {
            if (Phase == Phase.Playing) Phase = Phase.Paused;
            else if (Phase == Phase.Paused) Phase = Phase.Playing;
            PanelRevision++;
        }

        private void Ask(string question, Action yes)
        {
            _confirm = (question, yes);
            PanelRevision++;
        }

        private MenuEntry QuitEntry(string text) =>
            new MenuEntry(text, () => Ask("Wirklich beenden?", Application.Quit)) { Apart = true };

        public (string title, string body, List<MenuEntry> entries, int revision, bool together)? LessonPanel(int player) =>
            Tutorial == null || Phase != Phase.Playing ? ((string, string, List<MenuEntry>, int, bool)?)null : Tutorial.Panel(player);

        public float ReadingLeft => Tutorial != null && Phase == Phase.Playing ? Tutorial.ReadingLeft : 0;
        public bool Reading => ReadingLeft > 0;

        public (string title, string body, List<MenuEntry> entries)? GamePanel(int player)
        {
            if (_confirm.HasValue)
            {
                var (question, yes) = _confirm.Value;
                return (question, "", new List<MenuEntry>
                {
                    new MenuEntry("Nein, zurück", () => { _confirm = null; PanelRevision++; }),
                    new MenuEntry("Ja", () => { _confirm = null; PanelRevision++; yes(); }) { Apart = true }
                });
            }
            switch (Phase)
            {
                case Phase.Title:
                    return ("Errlings", "", new List<MenuEntry>
                    {
                        new MenuEntry("Tutorial", () => { Phase = Phase.Lessons; PanelRevision++; }, true, IconKind.Finger),
                        new MenuEntry("Einmal-Spiel", () => { Phase = Phase.Setup; PanelRevision++; }, true, IconKind.Hand),
                        QuitEntry("Beenden")
                    });
                case Phase.Lessons:
                    var lessons = new List<MenuEntry>();
                    for (int i = 0; i < Play.Tutorial.Chapters.Length; i++)
                    {
                        int chapter = i;
                        lessons.Add(new MenuEntry($"{i + 1}. {Play.Tutorial.Chapters[i]}", () => StartTutorial(chapter)));
                    }
                    lessons.Add(new MenuEntry("Zurück", () => { Phase = Phase.Title; PanelRevision++; }) { Apart = true });
                    return ("Tutorial", "Am besten der Reihe nach.", lessons);
                case Phase.Setup:
                    return ("Einmal-Spiel", "Vertreibt das Volk mit den roten Halstüchern,\nbevor es euch vertreibt!", new List<MenuEntry>
                    {
                        new MenuEntry("Karte: " + Name(_settings.Size), () =>
                        {
                            _settings.Size = (MapSize)(((int)_settings.Size + 1) % 3);
                            NewLandscape(_settings.Seed);
                        }),
                        new MenuEntry("Gegner: " + _settings.Difficulty, () =>
                        {
                            _settings.Difficulty = (Difficulty)(((int)_settings.Difficulty + 1) % 3);
                            PanelRevision++;
                        }),
                        new MenuEntry("Neue Landschaft", () => NewLandscape(UnityEngine.Random.Range(1, 100000))),
                        new MenuEntry("Los geht's!", () => StartMatch(_settings.Difficulty), true, IconKind.Hand) { Apart = true },
                        new MenuEntry("Zurück", () => { Phase = Phase.Title; PanelRevision++; }) { Apart = true }
                    });
                case Phase.Paused:
                    var pause = new List<MenuEntry> { new MenuEntry("Weiterspielen", TogglePause) };
                    if (Sound.CanSwap)
                        pause.Add(new MenuEntry("Ton der Brillen tauschen", () =>
                        {
                            Sound.SwapGlasses();
                            Sound.For(player, Audio.Sound.Chime); // Hörprobe auf dem neuen Gerät
                        }));
                    pause.Add(new MenuEntry("Zurück zum Start", () => Ask("Partie abbrechen?", ShowTitle)) { Apart = true });
                    pause.Add(QuitEntry("Spiel beenden"));
                    return ("Pause", "", pause);
                case Phase.Over:
                    bool won = Sim.Winner == 0;
                    return (won ? "Gewonnen!" : "Verloren ...",
                        won ? "Die Roten haben das Weite gesucht." : "Eure Errlinge sind davongelaufen.",
                        new List<MenuEntry> { new MenuEntry("Zum Start", ShowTitle), QuitEntry("Beenden") });
                default: return null;
            }
        }

        private static string Name(MapSize s) => s == MapSize.Klein ? "klein" : s == MapSize.Mittel ? "mittel" : "groß";

        // ---- Takt -------------------------------------------------------------

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (Phase == Phase.Playing)
            {
                Advance(dt);
                var tip = _advisor?.Next(Sim, dt);
                if (tip != null) Tell(tip, 8f);
                if (Tutorial != null && Tutorial.Update(dt)) Sound.For(-1, Audio.Sound.Chime);
            }

            bool anyWand = false;
            for (int i = 0; i < 2; i++)
            {
                bool glasses = _rig != null && _rig.Connected(i);
                var p = Players[i];
                if (_testRun) { /* Eingabe setzt der Selbsttest */ }
                else if (glasses) { p.Input = _wands[i]; anyWand = true; }
                else if (i == 0) p.Input = _mouse;
                else p.Input = null;
                if (glasses && _rig.TryEye(i, out var eye, out var look)) { p.Eye = eye; p.Look = look; }
                else if (!glasses) { p.Eye = Screen.transform.position; p.Look = Screen.transform.rotation; }
                p.Update(dt);
                if (glasses) _rig.ApplyView(i, p.Shown.Center, p.Shown.Span, p.Shown.Yaw);
                Sound.Listeners[i] = new Listener { Active = p.Active, Center = new Vec2(p.Shown.Center.x, p.Shown.Center.z), Span = p.Shown.Span };
            }
            if (!anyWand) Players[0].Shown.ApplyTo(Screen);

            Measure();
            World.Update(Phase == Phase.Paused ? 0 : dt);
            Sound.Update(Sim, Playing, dt);
        }

        private float _measureTime;
        private int _frames;

        /// <summary>Alle 10 s eine Zeile ins Player.log: Bildrate, Brillen, Größe der Partie.</summary>
        private void Measure()
        {
            _frames++;
            _measureTime += Time.unscaledDeltaTime;
            if (_measureTime < 10f) return;
            Debug.Log($"Messung: {_frames / _measureTime:0} B/s, Brille 1 {(_rig != null && _rig.Connected(0) ? "ja" : "nein")}, " +
                      $"Brille 2 {(_rig != null && _rig.Connected(1) ? "ja" : "nein")}, Errlinge {Sim.Errlings.Count}, " +
                      $"Gebäude {Sim.Buildings.Count}, Ausschnitt {Players[0].View.Span:0}");
            _frames = 0;
            _measureTime = 0;
        }

        /// <summary>Rechnet die Partie weiter und verteilt die Meldungen.</summary>
        public void Advance(float seconds)
        {
            _ai?.Tick(Sim, seconds);
            Sim.Advance(seconds);
            _alarmPause -= seconds;
            _lossPause -= seconds;
            _defeatPause -= seconds;
            _desertPause -= seconds;
            for (int i = _alerts.Count - 1; i >= 0; i--)
                if ((_alerts[i].Left -= seconds) <= 0) _alerts.RemoveAt(i);
            while (Sim.Events.Count > 0) Handle(Sim.Events.Dequeue());
        }

        private void Handle(SimEvent ev)
        {
            Sound.Handle(ev);
            switch (ev.Kind)
            {
                case SimEventKind.Batter:
                case SimEventKind.Throw:
                    World.Throw(ev.Position, ev.Target);
                    // Gemeint ist ein Angriff auf uns, nicht ein roter Turm, der sich wehrt.
                    if (ev.Faction == 1 && Sim.NearestBuilding(0, ev.Target, b => b.DistanceTo(ev.Target) < 8f) != null)
                    {
                        Raise(IconKind.FoeFlag, ev.Target);
                        if (_alarmPause > 0) break;
                        _alarmPause = 45f;
                        Tell("Die Roten greifen an!");
                        Sound.For(-1, Audio.Sound.Horn);
                    }
                    break;
                case SimEventKind.BuildingFinished:
                    World.Dust(ev.Position, 10, 1f);
                    break;
                case SimEventKind.BuildingDestroyed:
                    World.Dust(ev.Position, 18, 1.2f);
                    if (ev.Faction == 0 && ev.Detail > 0)
                    {
                        float now = 0;
                        Loss($"{BuildingCatalog.Get((BuildingKind)(ev.Detail - 1)).Name} zerstört!", ev.Position, ref now);
                    }
                    break;
                case SimEventKind.TreeFelled:
                case SimEventKind.Harvested:
                    World.Dust(ev.Position, 2, 0.2f);
                    break;
                case SimEventKind.Born:
                    if (ev.Faction == 0) { World.ShowIcon(IconKind.Heart, ev.Position, 1.4f, 0.7f, 3f); Tell("Nachwuchs!"); }
                    break;
                case SimEventKind.Eat:
                    World.ShowIcon(IconKind.Food, ev.Position, 0.9f, 0.35f);
                    Sound.At(Audio.Sound.Chime, ev.Position, 0.3f);
                    break;
                case SimEventKind.Trained:
                    if (ev.Faction == 0) { World.ShowIcon(IconKind.Fist, ev.Position, 1.2f, 0.6f, 2.5f); Tell("Ein neuer Raufbold!"); }
                    break;
                case SimEventKind.Unpaid:
                    if (ev.Faction == 0) { World.ShowIcon(IconKind.Fist, ev.Position, 1.3f, 0.5f, 3f); Tell("Kein Gold für den Sold: Ein Raufbold hört auf!"); }
                    break;
                case SimEventKind.Repaired:
                    World.Dust(ev.Position, 8, 1f);
                    break;
                case SimEventKind.Hungry:
                    if (ev.Faction == 0) { World.ShowIcon(IconKind.Food, ev.Position, 1.3f, 0.5f, 3f); Tell("Jemand hat nichts zu essen!"); }
                    break;
                case SimEventKind.Defeated:
                    World.Dust(ev.Position, 6, 0.3f);
                    if (ev.Faction == 0) Loss("Ein Errling wurde vertrieben!", ev.Position, ref _defeatPause);
                    break;
                case SimEventKind.Deserted:
                    if (ev.Faction == 0)
                        Loss($"Arbeiter laufen davon: {BuildingCatalog.Get((BuildingKind)(ev.Detail - 1)).Name} klemmt.", ev.Position, ref _desertPause);
                    break;
                case SimEventKind.Hurt:
                    World.Dust(ev.Position, 3, 0.15f);
                    break;
                case SimEventKind.PaySoon:
                    if (ev.Faction == 0) { Raise(IconKind.Gold, ev.Position); Tell("Der Sold wird knapp: In einer Minute hört ein Raufbold auf.", 6f); }
                    break;
                case SimEventKind.Produced:
                    var made = Sim.FindBuilding(ev.SubjectId)?.Type.Recipe;
                    if (ev.Faction == 0 && made != null) World.ShowIcon(IconText.Icon(made.Output), ev.Position, 1.5f, 0.34f, 1.1f);
                    break;
                case SimEventKind.Delivered:
                    if (ev.Faction == 0) World.ShowIcon(IconText.Icon((Good)ev.Detail), ev.Position, 1.3f, 0.3f, 1f);
                    break;
                case SimEventKind.Victory:
                    Phase = Phase.Over;
                    PanelRevision++;
                    break;
            }
        }

        private void Tell(string text, float seconds = 4f)
        {
            foreach (var p in Players) p.Toast(text, seconds);
        }
    }
}
