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

        /// <summary>Die Welten: eine gemeinsame, im Tutorial zu zweit eine je Spieler.</summary>
        private readonly List<Session> _sessions = new List<Session>();
        private static readonly int[] WorldLayers = { 10, 11 };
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
        private bool _wantVersus;
        private int _soloPlayer;
        public SoundDirector Sound { get; private set; }
        public bool Playing => Phase == Phase.Playing;
        public Phase Phase { get; private set; }
        public int PanelRevision { get; private set; }
        public readonly PlayerController[] Players = new PlayerController[2];
        public Camera Screen { get; private set; }

        private readonly MatchSettings _settings = new MatchSettings();
        private TiltFiveRig _rig;
        private IPlayerInput _mouse;
        private readonly IPlayerInput[] _wands = new IPlayerInput[2];
        private bool _testRun;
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

        /// <summary>
        /// Feste kleine Karte, ruhige Errlinge, untätiger Gegner. Zu zweit bekommt jeder seine eigene Welt
        /// und lernt in seinem Tempo.
        /// </summary>
        public void StartTutorial(int chapter)
        {
            NewLandscape(7, MapSize.Klein, true);
            _soloPlayer = !Present(0) && Present(1) ? 1 : 0;
            Phase = Phase.Playing;
            if (Present(0) && Present(1))
            {
                _sessions.Add(Create(7, MapSize.Klein, true));
                for (int p = 0; p < 2; p++) _sessions[p].Players = 1 << p;
            }
            for (int i = 0; i < _sessions.Count; i++) Teach(i, chapter);
            PanelRevision++;
            Debug.Log($"Tutorial {chapter + 1}: {(Separate ? "zwei Dörfer" : "ein Dorf")}");
        }

        /// <summary>
        /// Ist jemand an diesem Platz? Die Brille genügt: Der Wand gilt erst, wenn er einmal erfasst wurde, und
        /// das kann beim Zweiten dauern.
        /// </summary>
        private bool Present(int player) => Players[player].Active || _rig != null && _rig.Connected(player);

        /// <summary>Kommt während des Tutorials der zweite Spieler dazu, bekommt er sein eigenes Dorf.</summary>
        private void Join()
        {
            if (Separate || Phase != Phase.Playing || Tutorial == null || !Present(0) || !Present(1)) return;
            int newcomer = 1 - _soloPlayer;
            // Spieler 1 gehört immer die erste Welt: Kommt er erst jetzt, rückt die vorhandene nach hinten.
            var own = Create(7, MapSize.Klein, true);
            if (newcomer == 1) _sessions.Add(own);
            else _sessions.Insert(0, own);
            for (int p = 0; p < 2; p++) _sessions[p].Players = 1 << p;
            Teach(newcomer, _sessions[1 - newcomer].Tutorial.Chapter);
            Players[_soloPlayer].Toast("Der zweite Spieler ist da und hat sein eigenes Dorf. Mit X schaut ihr euch zu.", 8f);
            Debug.Log("Tutorial: zweiter Spieler dazugekommen, zwei Dörfer");
        }

        /// <summary>Richtet in einer Welt das Dorf eines Kapitels ein und beginnt die Lektionen.</summary>
        private void Teach(int index, int chapter)
        {
            var s = _sessions[index];
            if (chapter == 1) Scenario.TradingVillage(s.Sim);
            if (chapter == 2) Scenario.Stronghold(s.Sim);
            if (chapter == 3) Scenario.Homestead(s.Sim);
            var hall = s.Sim.TownHall(0).Center;
            var learner = Players[Separate ? index : _soloPlayer];
            if (Separate) learner.Reset(new Vec2(hall.X, hall.Y - 1));
            else foreach (var p in Players) p.Reset(new Vec2(hall.X, hall.Y - 1));
            // Jedes Tutorial hat genau einen Lernenden.
            // Die Welt kann ihren Platz noch wechseln (später Dazugekommene): erst beim Aufruf nachschlagen.
            s.Tutorial = new Tutorial(chapter, s.Sim, new[] { learner }, () => Leave(_sessions.IndexOf(s)),
                next => Continue(_sessions.IndexOf(s), next), Separate);
        }

        /// <summary>Nur die eigene Welt wechselt das Kapitel; der andere bleibt, wo er ist.</summary>
        private void Continue(int index, int chapter)
        {
            if (!Separate) { StartTutorial(chapter); return; }
            var old = _sessions[index];
            Players[index].Reset(new Vec2(0, 0));
            old.World.Destroy();
            _sessions[index] = Create(7, MapSize.Klein, true);
            _sessions[index].Players = 1 << index;
            _notices[index].Alerts.Clear();
            Teach(index, chapter);
        }

        /// <summary>Wer aufhört, darf weiterspielen und helfen, bis auch der andere fertig ist.</summary>
        private void Leave(int index)
        {
            _sessions[index].Tutorial = null;
            // Auf eine Brille, die niemand benutzt, wird nicht gewartet.
            if (!Separate || _sessions[1 - index].Tutorial == null || !Players[1 - index].Active) ShowTitle();
            else Players[index].Toast("Fertig! Mit X kannst du dem anderen helfen.", 8f);
        }

        private Session Create(int seed, MapSize size, bool calm)
        {
            var sim = new Simulation(new MatchSettings
            {
                Size = size, Seed = seed, Difficulty = _settings.Difficulty, Calm = calm
            });
            var s = new Session { Sim = sim, World = new WorldView(sim) };
            s.World.Splashed = at => { Sound.Focus(s.Sim, s.Players, Versus); Sound.At(Audio.Sound.Splash, at, 0.3f); };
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
            _confirm = null;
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
                p.Toast("Setzt eure Errlinge an die Arbeit! Stick: Karte schieben. 1/2: Werkzeug. Y: Untätige finden." +
                        (versus ? "" : " X: Blick des anderen."), 9f);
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

        public (string title, string body, List<MenuEntry> entries, int revision, bool solved)? LessonPanel(int player)
        {
            var lessons = SessionOf(player)?.Tutorial;
            return lessons == null || Phase != Phase.Playing ? ((string, string, List<MenuEntry>, int, bool)?)null : lessons.Panel();
        }

        /// <summary>Lesepause in der ersten Welt (für Tests).</summary>
        public bool Reading => ReadingLeft(0) > 0;

        public float ReadingLeft(int player)
        {
            var lessons = SessionOf(player)?.Tutorial;
            return lessons != null && Phase == Phase.Playing ? lessons.ReadingLeft : 0;
        }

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
                    const string together = "Zusammen gegen den Computer", against = "Gegeneinander";
                    const string goal = "Vertreibt das Volk mit den roten Halstüchern,\nbevor es euch vertreibt!";
                    const string duel = "Jeder führt ein eigenes Volk.\nWer vertreibt wen?";
                    var setup = new List<MenuEntry>
                    {
                        new MenuEntry("Karte: " + Name(_settings.Size), () =>
                        {
                            _settings.Size = (MapSize)(((int)_settings.Size + 1) % 3);
                            NewLandscape(_settings.Seed);
                        }),
                        new MenuEntry(_wantVersus ? against : together, () =>
                        {
                            _wantVersus = !_wantVersus;
                            PanelRevision++;
                        }) { Reserve = new[] { together, against, goal, duel } },
                        // Bleibt auch gegeneinander stehen, damit die Tafel nicht ihre Größe ändert.
                        new MenuEntry(_wantVersus ? "Kein Computergegner" : "Gegner: " + _settings.Difficulty, () =>
                        {
                            _settings.Difficulty = (Difficulty)(((int)_settings.Difficulty + 1) % 3);
                            PanelRevision++;
                        }, !_wantVersus)
                    };
                    setup.Add(new MenuEntry("Neue Landschaft", () => NewLandscape(UnityEngine.Random.Range(1, 100000))));
                    setup.Add(new MenuEntry("Los geht's!", () =>
                    {
                        if (_wantVersus && !(Present(0) && Present(1)))
                            Players[player].Toast("Gegeneinander braucht zwei Brillen.", 5f);
                        else StartMatch(_settings.Difficulty, _wantVersus);
                    }, true, IconKind.Hand) { Apart = true });
                    setup.Add(new MenuEntry("Zurück", () => { Phase = Phase.Title; PanelRevision++; }) { Apart = true });
                    return ("Einmal-Spiel", _wantVersus ? duel : goal, setup);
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
                    bool won = Sim.Winner == FactionOf(player);
                    return (won ? "Gewonnen!" : "Verloren ...",
                        !won ? "Eure Errlinge sind davongelaufen."
                        : Sim.Winner == 0 ? "Die Roten haben das Weite gesucht." : "Die Blauen haben das Weite gesucht.",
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
                // Kopie: Das Ende eines Schritts kann die Welten austauschen.
                foreach (var s in _sessions.ToArray())
                {
                    for (int f = 0; f < 2; f++)
                    {
                        var tip = s.Advisors[f]?.Next(s.Sim, dt);
                        if (tip != null) Tell(Owners(s, f), tip, 8f);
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

            Join();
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
                while (s.Sim.Events.Count > 0) Handle(s, s.Sim.Events.Dequeue());
            }
        }

        /// <summary>Die Spieler, die in dieser Welt die Partei führen (Bit je Spieler).</summary>
        private int Owners(Session s, int faction) =>
            Versus ? s.Players & (1 << faction) : faction == 0 ? s.Players : 0;

        /// <summary>Ein Verlust: Warnton, Meldung und Wegweiser.</summary>
        private void Loss(int owners, string text, Vec2 at, Func<Notices, bool> quiet)
        {
            for (int p = 0; p < 2; p++)
            {
                if ((owners & (1 << p)) == 0) continue;
                var n = _notices[p];
                n.Raise(IconKind.Alarm, at);
                if (n.Warning <= 0) { n.Warning = 4f; Sound.For(p, Audio.Sound.Warning); }
                if (!quiet(n)) Players[p].Toast(text, 4f);
            }
        }

        private void Handle(Session s, SimEvent ev)
        {
            Sound.Handle(ev);
            var world = s.World;
            int own = Owners(s, ev.Faction);
            // Gegeneinander sieht nur der Besitzer, was in seinem Dorf vorgeht.
            int secret = Versus ? PlayerLayers[ev.Faction & 1] : 0;
            void Note(IconKind icon, float height, float size, float life, string text = null)
            {
                if (own == 0) return;
                world.ShowIcon(icon, ev.Position, height, size, life, secret);
                if (text != null) Tell(own, text);
            }
            switch (ev.Kind)
            {
                case SimEventKind.Batter:
                case SimEventKind.Throw:
                    world.Throw(ev.Position, ev.Target);
                    // Gemeint ist ein Angriff auf uns, nicht ein gegnerischer Turm, der sich wehrt.
                    int victim = 1 - ev.Faction;
                    int hit = Owners(s, victim);
                    if (hit == 0 || s.Sim.NearestBuilding(victim, ev.Target, b => b.DistanceTo(ev.Target) < 8f) == null) break;
                    for (int p = 0; p < 2; p++)
                    {
                        if ((hit & (1 << p)) == 0) continue;
                        var n = _notices[p];
                        n.Raise(IconKind.FoeFlag, ev.Target);
                        if (n.Alarm > 0) continue;
                        n.Alarm = 45f;
                        Players[p].Toast(ev.Faction == 1 ? "Die Roten greifen an!" : "Die Blauen greifen an!", 4f);
                        Sound.For(p, Audio.Sound.Horn);
                    }
                    break;
                case SimEventKind.BuildingFinished:
                    world.Dust(ev.Position, 10, 1f);
                    break;
                case SimEventKind.BuildingDestroyed:
                    world.Dust(ev.Position, 18, 1.2f);
                    if (own != 0 && ev.Detail > 0)
                        Loss(own, $"{BuildingCatalog.Get((BuildingKind)(ev.Detail - 1)).Name} zerstört!", ev.Position, n => false);
                    break;
                case SimEventKind.TreeFelled:
                case SimEventKind.Harvested:
                    world.Dust(ev.Position, 2, 0.2f);
                    break;
                case SimEventKind.Born:
                    Note(IconKind.Heart, 1.4f, 0.7f, 3f, "Nachwuchs!");
                    break;
                case SimEventKind.Eat:
                    world.ShowIcon(IconKind.Food, ev.Position, 0.9f, 0.35f);
                    Sound.At(Audio.Sound.Chime, ev.Position, 0.3f);
                    break;
                case SimEventKind.Trained:
                    Note(IconKind.Fist, 1.2f, 0.6f, 2.5f, "Ein neuer Raufbold!");
                    break;
                case SimEventKind.Unpaid:
                    Note(IconKind.Fist, 1.3f, 0.5f, 3f, "Kein Gold für den Sold: Ein Raufbold hört auf!");
                    break;
                case SimEventKind.Repaired:
                    world.Dust(ev.Position, 8, 1f);
                    break;
                case SimEventKind.Hungry:
                    Note(IconKind.Food, 1.3f, 0.5f, 3f, "Jemand hat nichts zu essen!");
                    break;
                case SimEventKind.Defeated:
                    world.Dust(ev.Position, 6, 0.3f);
                    Loss(own, "Ein Errling wurde vertrieben!", ev.Position, n =>
                    {
                        if (n.Defeat > 0) return true;
                        n.Defeat = 8f;
                        return false;
                    });
                    break;
                case SimEventKind.Deserted:
                    Loss(own, $"Arbeiter laufen davon: {BuildingCatalog.Get((BuildingKind)(ev.Detail - 1)).Name} klemmt.", ev.Position, n =>
                    {
                        if (n.Desert > 0) return true;
                        n.Desert = 8f;
                        return false;
                    });
                    break;
                case SimEventKind.Hurt:
                    world.Dust(ev.Position, 3, 0.15f);
                    break;
                case SimEventKind.PaySoon:
                    for (int p = 0; p < 2; p++)
                        if ((own & (1 << p)) != 0) _notices[p].Raise(IconKind.Gold, ev.Position);
                    if (own != 0) Tell(own, "Der Sold wird knapp: In einer Minute hört ein Raufbold auf.", 6f);
                    break;
                case SimEventKind.Produced:
                    var made = s.Sim.FindBuilding(ev.SubjectId)?.Type.Recipe;
                    if (made != null) Note(IconText.Icon(made.Output), 1.5f, 0.34f, 1.1f);
                    break;
                case SimEventKind.Delivered:
                    Note(IconText.Icon((Good)ev.Detail), 1.3f, 0.3f, 1f);
                    break;
                case SimEventKind.Victory:
                    if (Separate) break;
                    Phase = Phase.Over;
                    PanelRevision++;
                    break;
            }
        }

        private void Tell(int players, string text, float seconds = 4f)
        {
            for (int p = 0; p < 2; p++)
                if ((players & (1 << p)) != 0) Players[p].Toast(text, seconds);
        }
    }
}
