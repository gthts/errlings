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
    public sealed class GameApp : MonoBehaviour, IPlayHost, IGameFlow, ITutorialStage
    {
        public static readonly int[] PlayerLayers = { 8, 9 };

        /// <summary>Die Welten: eine gemeinsame, im Tutorial zu zweit eine je Spieler.</summary>
        private readonly List<Session> _sessions = new List<Session>();
        private static readonly int[] WorldLayers = { 10, 11 };
        /// <summary>Tageszeit im Übungsdorf des zweiten Spielers: deutlich Abend, aber noch gut zu sehen.</summary>
        private const float OtherEvening = 8.4f;
        /// <summary>Die erste (meist einzige) Welt.</summary>
        public Simulation Sim => _sessions.Count > 0 ? _sessions[0].Sim : null;
        public WorldView World => _sessions.Count > 0 ? _sessions[0].World : null;
        public Tutorial Tutorial => _sessions.Count > 0 ? _sessions[0].Tutorial : null;
        public bool Separate => _sessions.Count > 1;
        /// <summary>Spieler gegen Spieler: Jeder führt eine Partei, keiner sieht dem anderen zu.</summary>
        public bool Versus { get; private set; }
        public Session SessionOf(int player) => _sessions.Count == 0 ? null : _sessions[Separate ? player : 0];
        public Simulation SimOf(int player) => SessionOf(player)?.Sim;
        public WorldView WorldOf(int player) => SessionOf(player)?.World;
        public int FactionOf(int player) => Versus ? player : 0;
        public bool CanSee => !Versus;
        public IReadOnlyList<Alert> Alerts(int player) => _notices[player].Alerts;
        private readonly Notices[] _notices = { new Notices(), new Notices() };
        private GameMenus _menus;
        private EventPresenter _events;
        private TutorialDirector _director;
        public SoundDirector Sound { get; private set; }
        public bool Playing => Phase == Phase.Playing;
        public Phase Phase { get; private set; }
        public int PanelRevision { get; private set; }
        public readonly PlayerController[] Players = new PlayerController[2];
        public Camera Screen { get; private set; }

        private readonly MatchSettings _settings = new MatchSettings { Size = MapSize.Klein, Difficulty = Difficulty.Leicht };
        private TiltFiveRig _rig;
        private IPlayerInput _mouse;
        private readonly IPlayerInput[] _wands = new IPlayerInput[2];
        private bool _testRun;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Errlings").AddComponent<GameApp>();

        private void Awake()
        {
            var args = Environment.GetCommandLineArgs();
            _testRun = args.Contains("-selftest");
            bool mute = _testRun || args.Contains("-stumm");
            // Testläufe belegen keine Brillen; -mitbrillen nur für die Prüfung des SDK-Starts ohne angesteckte Brille.
            bool glasses = !args.Contains("-ohnebrille") && (!_testRun || args.Contains("-mitbrillen"));
            // Testläufe prüfen die deutschen Texte, was auch immer gemerkt ist; -englisch für die Bilder der Projektseite.
            Loc.Current = _testRun ? (args.Contains("-englisch") ? Language.English : Language.Deutsch) : (Language)Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, 0), 0, 2);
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

            _menus = new GameMenus(this);
            _events = new EventPresenter(Sound, Players, _notices, GameOver);
            _director = new TutorialDirector(this, _sessions, Players);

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

        public void StartTutorial(int chapter) => _director.Start(chapter);

        /// <summary>
        /// Ist jemand an diesem Platz? Die Brille genügt: Der Wand gilt erst, wenn er einmal erfasst wurde, und
        /// das kann beim Zweiten dauern.
        /// </summary>
        public bool Present(int player) => Players[player].Active || _rig != null && _rig.Connected(player);

        public bool BothPresent => Present(0) && Present(1);

        // ---- Für Menüs und Tutorial-Leitung ------------------------------------

        MatchSettings IGameFlow.Settings => _settings;
        public int Winner => Sim.Winner;
        public void GoTo(Phase phase) { Phase = phase; PanelRevision++; }
        public void Refresh() => PanelRevision++;

        private const string LanguageKey = "sprache";

        public void NextLanguage()
        {
            Loc.Current = (Language)(((int)Loc.Current + 1) % 3);
            PlayerPrefs.SetInt(LanguageKey, (int)Loc.Current);
            NewLandscape(_settings.Seed); // Schilder der Welt dahinter neu schreiben
            Phase = Phase.Title;
            PanelRevision++;
        }
        public void Toast(int player, string text, float seconds) => Players[player].Toast(text, seconds);
        void ITutorialStage.ResetWorlds() => NewLandscape(7, MapSize.Klein, true);
        Session ITutorialStage.CreateLessonWorld(bool otherSide) => Create(7, MapSize.Klein, true, otherSide);
        void ITutorialStage.Play() => Phase = Phase.Playing;
        void ITutorialStage.ClearAlerts(int player) => _notices[player].Alerts.Clear();

        private Session Create(int seed, MapSize size, bool calm, bool otherSide = false)
        {
            var sim = new Simulation(new MatchSettings
            {
                Size = size, Seed = seed, Difficulty = _settings.Difficulty, Calm = calm, Stocked = calm, OtherSide = otherSide
            });
            // Abendlicht: So sieht man beim Zuschauen sofort, dass es nicht die eigene Welt ist.
            if (otherSide) sim.SkipTo(OtherEvening);
            var s = new Session { Sim = sim, World = new WorldView(sim) };
            s.World.Splashed = at => { Sound.Focus(s.Sim, s.Players, Versus); Sound.At(Audio.Sound.Splash, at, 0.15f); };
            return s;
        }

        /// <summary>Neue Welt als Vorschau hinter dem Startmenü.</summary>
        public void NewLandscape(int seed)
        {
            _settings.Seed = seed;
            NewLandscape(seed, _settings.Size, false);
        }

        private void NewLandscape(int seed, MapSize size, bool calm)
        {
            _menus.Reset();
            foreach (var p in Players) p.Reset(new Vec2(0, 0));
            foreach (var s in _sessions) s.World.Destroy();
            _sessions.Clear();
            Versus = false;
            Sound.Forget();
            _sessions.Add(Create(seed, size, calm));
            foreach (var n in _notices) n.Alerts.Clear();
            foreach (var p in Players)
            {
                p.Reset(new Vec2(Sim.Map.Width / 2f, Sim.Map.Height / 2f));
                p.View.Span = Sim.Map.Width * 0.9f;
            }
            Phase = Phase.Setup;
            PanelRevision++;
        }

        public void StartMatch(Difficulty difficulty) => StartMatch(difficulty, false);

        public void StartMatch(Difficulty difficulty, bool versus)
        {
            _settings.Difficulty = difficulty;
            Versus = versus;
            var s = _sessions[0];
            s.Ai = versus ? null : new AiController(1, difficulty);
            s.Tutorial = null;
            s.Advisors[0] = new Advisor(0);
            s.Advisors[1] = versus ? new Advisor(1) : null;
            if (versus) s.World.Secret = PlayerLayers;
            Phase = Phase.Playing;
            PanelRevision++;
            foreach (var p in Players)
            {
                var hall = s.Sim.TownHall(FactionOf(p.Player)).Center;
                p.Reset(new Vec2(hall.X + (!versus && p.Player == 1 ? 1 : 0), hall.Y - 1));
                p.Toast(Loc.T("Setzt eure Errlinge an die Arbeit! Stick: Karte schieben. 1/2: Werkzeug. Y: Untätige finden.") +
                        (versus ? "" : Loc.T(" X: Blick des anderen.")), 9f);
            }
        }

        public void TogglePause()
        {
            if (Phase == Phase.Playing) Phase = Phase.Paused;
            else if (Phase == Phase.Paused) Phase = Phase.Playing;
            PanelRevision++;
        }

        public (string title, string body, List<MenuEntry> entries, int revision, bool solved)? LessonPanel(int player)
        {
            var lessons = SessionOf(player)?.Tutorial;
            return lessons == null || Phase != Phase.Playing ? ((string, string, List<MenuEntry>, int, bool)?)null : lessons.Panel();
        }

        /// <summary>Lesepause in der ersten Welt (für Tests).</summary>
        public bool Reading => ReadingLeft(0) > 0;

        public bool ShowsPowerBar(int player) => SessionOf(player)?.Tutorial?.ShowsPowerBar == true;

        public float ReadingLeft(int player)
        {
            var lessons = SessionOf(player)?.Tutorial;
            return lessons != null && Phase == Phase.Playing ? lessons.ReadingLeft : 0;
        }

        public (string title, string body, List<MenuEntry> entries)? GamePanel(int player) => _menus.Panel(player);

        // ---- Takt -------------------------------------------------------------

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (Phase == Phase.Playing)
            {
                Advance(dt);
                // Kopie: Das Ende eines Schritts kann die Welten austauschen.
                foreach (var s in _sessions.ToArray())
                {
                    for (int f = 0; f < 2; f++)
                    {
                        var tip = s.Advisors[f]?.Next(s.Sim, dt);
                        if (tip != null) _events.Tell(s.Owners(Versus, f), tip, 8f);
                    }
                    if (s.Tutorial != null && s.Tutorial.Update(dt))
                    {
                        Sound.Focus(s.Sim, s.Players, Versus);
                        Sound.For(-1, Audio.Sound.Chime);
                    }
                }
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

            _director.Join();
            ApplyMasks();

            Measure();
            for (int i = 0; i < _sessions.Count; i++)
            {
                var s = _sessions[i];
                s.World.Layer = Separate ? WorldLayers[i] : 0;
                s.World.Update(Phase == Phase.Paused ? 0 : dt);
                Sound.Focus(s.Sim, s.Players, Versus);
                Sound.Ambient(s.Sim, Playing, dt);
            }
            Sound.AtStart = Phase == Phase.Title || Phase == Phase.Lessons || Phase == Phase.Setup;
            Sound.AtNight = !Sound.AtStart && DayCycle.IsNight(Sim.Hour);
            Sound.Update(dt);
        }

        /// <summary>
        /// Was jede Kamera sehen darf: nie die Ebene des anderen Spielers, bei getrennten Welten nur die,
        /// in die der Spieler gerade schaut (beim X-Blick die des anderen).
        /// </summary>
        private void ApplyMasks()
        {
            for (int i = 0; i < 2; i++)
            {
                int hidden = 1 << PlayerLayers[1 - i];
                if (Separate) hidden |= 1 << WorldLayers[Players[i].Peeking ? i : 1 - i];
                _rig?.SetMask(i, ~hidden);
                if (i == 0) Screen.cullingMask = ~hidden;
            }
        }

        /// <summary>Tag und Nacht richten sich je Kamera nach der Welt, die sie zeigt.</summary>
        private void Daylight(Camera camera)
        {
            if (!Separate) return;
            int world = (camera.cullingMask & (1 << WorldLayers[0])) != 0 ? 0 : 1;
            Shader.SetGlobalFloat("_Night", DayCycle.Darkness(_sessions[world].Sim.Hour));
        }

        private void OnEnable() => Camera.onPreRender += Daylight;
        private void OnDisable() => Camera.onPreRender -= Daylight;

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
            foreach (var n in _notices) n.Tick(seconds);
            foreach (var s in _sessions.ToArray())
            {
                s.Ai?.Tick(s.Sim, seconds);
                s.Sim.Advance(seconds);
                Sound.Focus(s.Sim, s.Players, Versus);
                while (s.Sim.Events.Count > 0) _events.Present(s, s.Sim.Events.Dequeue(), Versus);
            }
        }

        private void GameOver()
        {
            // Im Tutorial zu zweit endet nichts, nur weil in einem Übungsdorf jemand verliert.
            if (Separate) return;
            Phase = Phase.Over;
            PanelRevision++;
        }
    }
}
