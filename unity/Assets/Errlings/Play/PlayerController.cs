using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Platform;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Handgriffe, die das Tutorial jedem Spieler einzeln anrechnet.</summary>
    [System.Flags]
    public enum Deed { None = 0, PlacedLumberjack = 1, Poked = 2, Threatened = 4, Roped = 8, Woke = 16, SawOverview = 32, Marked = 64, Unmarked = 128, Reinforced = 256, Peeked = 512, FoundIdle = 1024, ThreatenedMany = 2048 }

    /// <summary>Was die Spieler gemeinsam haben; wird vom Spielablauf bereitgestellt.</summary>
    /// <summary>Ein Ort, an dem etwas passiert, auf den jeder Spieler hingewiesen wird.</summary>
    public sealed class Alert
    {
        public const int Most = 3;
        public IconKind Icon;
        public Vec2 At;
        public float Left;
    }

    /// <summary>
    /// Ein Spieler: Ausschnitt, Werkzeug, Zeiger und eigene Tafeln. Liest sein Eingabegerät und
    /// übersetzt Gesten in Befehle an die Simulation. Beide Spieler wirken unabhängig auf dasselbe Volk.
    /// </summary>
    public sealed class PlayerController : IToolUser
    {
        private int Faction => _host.FactionOf(Player);
        private Simulation Game => _host.SimOf(Player);
        private WorldView Scene => _host.WorldOf(Player);
        private bool MateThere => Mate != null && Mate.Active && _host.CanSee;
        private const float PressAt = 0.55f, ReleaseAt = 0.3f;

        public readonly int Player;
        public readonly int Layer;
        public readonly PlayerView View = new PlayerView();
        public IPlayerInput Input;
        /// <summary>Kopf des Spielers in Weltkoordinaten; danach richten sich alle Schilder.</summary>
        public Vector3 Eye;
        /// <summary>Blickrichtung des Kopfes; danach richtet sich die Modusanzeige.</summary>
        public Quaternion Look = Quaternion.identity;
        /// <summary>Stick dreht und zoomt statt zu verschieben (umschalten durch Stick-Druck).</summary>
        public bool Turning { get; private set; }
        /// <summary>Für übersprungene Tutorial-Aufgaben.</summary>
        public void SetTurning(bool turning) => Turning = turning;
        /// <summary>Zeigt die Lupe gerade auf einen eigenen Errling?</summary>
        public bool Inspecting => _lens.Inspecting;
        /// <summary>Sekunden, die die Lupe schon auf demselben eigenen Errling liegt.</summary>
        public float LookedAtErrling => _look.ErrlingSeconds;
        /// <summary>Eigenes Gebäude unter der Lupe und seit wann.</summary>
        public Building LookedAtBuilding => _look.Building;
        public float BuildingLook => _look.BuildingSeconds;
        /// <summary>Vom Tutorial gesetzt: dann zeigt der Zeiger an, wie lange noch.</summary>
        public float LookGoal;
        /// <summary>Was dieser Spieler seit Beginn des Tutorial-Schritts selbst getan hat.</summary>
        public Deed Deeds { get; private set; }
        public void Record(Deed deed) => Deeds |= deed;
        public void ForgetDeeds() { Deeds = Deed.None; StickPanned = Dragged = 0; }
        /// <summary>Wie weit die Karte seit Beginn des Schritts mit dem Stick bzw. durch Ziehen bewegt wurde.</summary>
        public float StickPanned { get; private set; }
        public float Dragged { get; private set; }
        /// <summary>Offene Tafeln (für Tests).</summary>
        public FloatingPanel ShownGamePanel => _gamePanel;
        public FloatingPanel ShownMenu => _menu;
        public FloatingPanel ShownLesson => _lesson;
        public FloatingPanel ShownCard => _card.Panel;
        /// <summary>Stehende Tafel des Tutorials oder null.</summary>
        private FloatingPanel _lesson;
        private int _lessonRevision = -1;
        public bool Active { get; private set; }
        public PlayerController Mate;
        /// <summary>Hält X: Das eigene Brett zeigt, was der andere sieht.</summary>
        public bool Peeking { get; private set; }
        /// <summary>Fertig mit dem Tutorial: schaut von selbst beim anderen zu, X zeigt dann das eigene Dorf.</summary>
        public bool Spectating;
        /// <summary>Der Ausschnitt, den dieser Spieler gerade sieht.</summary>
        public PlayerView Shown => Peeking ? Mate.View : View;
        /// <summary>Wo der Zeiger steht und was er zeigt, für den Mitspieler.</summary>
        private Presence _presence;
        private bool _locked;
        private float _peekTime;
        private float _menuSize = 0.95f, _menuTall = 12f;
        public Tool Tool { get; private set; } = Tool.Hand;
        public void SelectTool(Tool tool) => Tool = tool;

        private readonly IPlayHost _host;
        private readonly Transform _root;
        private readonly GameObject _cursor, _ring;
        private readonly MeshRenderer _cursorIcon;
        private readonly Note _hint, _hud, _toast;
        private readonly PowerBar _power;
        private readonly HoldBar _holdBar;
        public HoldBar Hold => _holdBar;
        private float _holding;
        void IToolUser.Holding(float fraction) => _holding = fraction;
        public PowerBar Power => _power;

        // Bausteine
        private readonly Dictionary<Tool, PlayerTool> _tools;
        private readonly HandTool _hand;
        private readonly BuildTool _build;
        private readonly RopeTool _rope;
        private readonly LensTool _lens;
        private readonly LookTracker _look = new LookTracker();
        private readonly CardHolder _card;
        private readonly ToolPicker _picker;
        private readonly AlertPointers _alerts;
        private readonly CornerDisplay _corners;
        private readonly MateView _mateView;

        private bool _pressed;
        private MenuEntry _dragging;
        private Buttons _previous;
        private FloatingPanel _menu, _gamePanel;
        /// <summary>Woran das offene Menü hängt; danach wird es in jedem Bild neu ausgerichtet.</summary>
        private Vector3? _menuAt;
        /// <summary>So lange muss der Trigger auf folgenreichen Einträgen bleiben.</summary>
        public const float HoldSeconds = 1f;
        private MenuEntry _charging;
        private float _charge;
        private int _gameRevision = -1;
        private float _toastTime;
        private int _idleCursor;

        public PlayerController(int player, int layer, IPlayHost host)
        {
            Player = player; Layer = layer; _host = host;
            _root = new GameObject("Spieler " + (player + 1)).transform;
            _cursor = new GameObject("zeiger");
            _cursor.transform.SetParent(_root, false);
            var icon = Sprites.Icon(IconKind.Hand, _cursor.transform, 1f, true, 200);
            icon.AddComponent<Billboard>();
            _cursorIcon = icon.GetComponent<MeshRenderer>();
            _ring = Sprites.Icon(IconKind.Ring, _root, 1f, true, 190);
            _ring.transform.localRotation = Quaternion.Euler(90, 0, 0);
            _ring.GetComponent<MeshRenderer>().material.color = player == 0 ? Color.white : Style.Gold;

            _hint = new Note(_root, "hinweis", Sprites.PlaceAlpha);
            _hud = new Note(_root, "anzeige");
            _power = new PowerBar(_root, Layer);
            _holdBar = new HoldBar(_root, Layer);
            _toast = new Note(_root, "meldung");
            _alerts = new AlertPointers(_root, Layer);
            _corners = new CornerDisplay(_root, Layer);
            _mateView = new MateView(_root, Layer);
            _picker = new ToolPicker(_root, Layer);
            _card = new CardHolder(_root, Layer, (panel, above) => Hover(panel, above, 0.7f));
            _hand = new HandTool(this, new BuildingMenu(this), distance => Dragged += distance);
            _build = new BuildTool(this);
            _rope = new RopeTool(this);
            _lens = new LensTool(this, _look, _card, () => LookGoal);
            _tools = new Dictionary<Tool, PlayerTool>
            {
                { Tool.Hand, _hand }, { Tool.Finger, GestureTool.Finger(this) }, { Tool.Fist, GestureTool.Fist(this) },
                { Tool.Mark, new MarkTool(this) }, { Tool.Build, _build }, { Tool.Rope, _rope }, { Tool.Lens, _lens }
            };
            FloatingPanel.SetLayer(_root.gameObject, layer);
        }

        public void Toast(string text, float seconds = 4f)
        {
            _toast.Write(text);
            _toastTime = seconds;
        }

        /// <summary>Alles zurücksetzen (neue Partie).</summary>
        public void Reset(Vec2 home)
        {
            _toastTime = 0; // Meldungen der vorigen Partie gelten nicht mehr.
            CancelAll();
            Tool = Tool.Hand;
            Turning = false;
            Spectating = false;
            LookGoal = 0;
            _look.Clear();
            View.Center = new Vector3(home.X, 0, home.Y);
            View.Span = 16f;
            View.Yaw = 0;
        }

        private void CancelAll()
        {
            CloseMenu();
            _card.Close();
            _picker.Close();
            // Die Hand zuletzt: Sie stellt einen getragenen Errling zurück.
            foreach (var tool in _tools.Values)
                if (tool != _hand) tool.Cancel();
            _hand.Cancel();
        }

        public void CloseMenu() { _menu?.Destroy(); _menu = null; _charging = null; _menuSize = 0.95f; _menuTall = 12f; }

        public void ShowMenu(FloatingPanel panel, Vector3? at)
        {
            CloseMenu();
            _menu = panel;
            _menuAt = at;
            Hover(_menu, at ?? View.Center, _menuSize);
        }

        // ---- Was die Werkzeuge brauchen ---------------------------------------

        int IToolUser.Player => Player;
        int IToolUser.Layer => Layer;
        int IToolUser.Faction => Faction;
        public int EffectLayer => _host.CanSee ? 0 : Layer;
        Simulation IToolUser.Game => Game;
        WorldView IToolUser.Scene => Scene;
        PlayerView IToolUser.View => View;
        Transform IToolUser.Root => _root;
        SoundDirector IToolUser.Sound => _host.Sound;
        bool IToolUser.TriggerHeld => _pressed;

        /// <summary>Das geht gerade nicht: kurzer Fehlerton und ein Verbotszeichen an der Stelle.</summary>
        public void Refuse(Vec2? at = null)
        {
            _host.Sound.For(Player, Sound.Nope);
            if (at.HasValue) Scene.ShowIcon(IconKind.NoStop, at.Value, 1.2f, 0.45f, 0.8f, EffectLayer);
        }

        /// <summary>Sichtbare Pfeile am Rand (für den Selbsttest).</summary>
        public int Arrows => _alerts.Count;

        public void Update(float dt)
        {
            var state = Input != null ? Input.Read() : default;
            Active = state.Connected;
            _root.gameObject.SetActive(Active);
            Scene.HeldPositions[Player] = null;
            _alerts.Update(_host.Alerts(Player), Active && !(Peeking && _host.Separate), Scene, View, Gaze);
            _lens.BeginFrame();
            if (!Active) { _hand.PutBack(); _pressed = false; _previous = Buttons.None; Peeking = false; _presence.Pointer = null; return; }
            _look.Begin();
            _holding = 0;

            bool wasPressed = _pressed;
            _pressed = state.Trigger > (_pressed ? ReleaseAt : PressAt);
            bool down = _pressed && !wasPressed, up = !_pressed && wasPressed;
            var pushed = state.Held & ~_previous;
            _previous = state.Held;

            // Während eine neue Tutorialtafel gelesen wird oder man beim anderen zuschaut, wird nichts bewirkt.
            bool reading = _host.ReadingLeft(Player) > 0 && _gamePanel == null;
            Peeking = !reading && _gamePanel == null && ((state.Held & Buttons.Peek) != 0) != Spectating && MateThere;
            if ((pushed & Buttons.Peek) != 0 && !MateThere)
                Toast(_host.CanSee ? Loc.T("Kein Mitspieler da.") : Loc.T("Gegeneinander schaut man sich nicht zu."), 2f);
            if ((reading || Peeking) && !_locked) CancelAll();
            _locked = reading || Peeking;

            if (_gamePanel == null && !_locked) Navigate(state, pushed, dt);
            var panel = GamePanel();
            bool onGround = Pointing.Ground(state.Aim, Scene.Terrain, out var ground);
            Vector3 cursor = onGround ? ground : state.Aim.GetPoint(View.Span * 0.6f);
            string hint = "";
            _ring.SetActive(onGround && !Peeking);
            _presence.PointerOn = null;

            if (panel != null)
            {
                if (panel.Point(state.Aim, out var at)) { cursor = at; _ring.SetActive(false); _presence.PointerOn = panel.Root; }
                // Ein Regler folgt, solange der auf ihm begonnene Druck anhält.
                if (down) _dragging = panel.Hovered?.Value != null ? panel.Hovered : null;
                if (_dragging != null && _pressed && panel.Hovered == _dragging) panel.Drag();
                else if (down && panel.Hovered != null && panel.Hovered.Value == null) Choose(panel.Hovered);
                SetCursor(IconKind.Finger);
            }
            else
            {
                if ((pushed & Buttons.Menu) != 0) _host.TogglePause();
                if (_locked)
                {
                    Lesson();
                    _look.Clear();
                    SetCursor(IconKind.NoStop);
                    // Kurzes Antippen zählt im Tutorial noch nicht als gesehen.
                    _peekTime = Peeking ? _peekTime + dt : 0;
                    if (_peekTime >= 1f) Record(Deed.Peeked);
                    Place(cursor, "", dt);
                    Publish(onGround && !Peeking, IconKind.NoStop);
                    return;
                }
                _peekTime = 0;
                if ((pushed & Buttons.Overview) != 0) { ShowOverview(); Record(Deed.SawOverview); }
                if ((pushed & Buttons.NextIdle) != 0) JumpToIdle();
                if ((pushed & Buttons.Cancel) != 0) CancelAll();

                bool busy = PickTool(pushed, down, dt);
                var lesson = Lesson();
                if (!busy && _menu == null && !_hand.Busy && lesson != null && lesson.Point(state.Aim, out var on))
                {
                    busy = true;
                    cursor = on; _ring.SetActive(false);
                    _presence.PointerOn = lesson.Root;
                    SetCursor(IconKind.Finger);
                    if (down && lesson.Hovered != null) Choose(lesson.Hovered);
                }
                if (!busy && _menu != null)
                {
                    bool over = _menu.Point(state.Aim, out var at);
                    if (over) { cursor = at; _ring.SetActive(false); _presence.PointerOn = _menu.Root; }
                    if (down)
                    {
                        var entry = _menu.Hovered;
                        if (entry == null) { if (!over) CloseMenu(); }
                        else if (entry.Hold) { _charging = entry; _charge = 0; }
                        else Choose(entry);
                    }
                    Charge(dt);
                    SetCursor(IconKind.Finger);
                }
                else if (!busy && onGround && _host.Playing)
                    hint = UseTool(ground, state.Aim, down, up, dt);
                else SetCursor(Tools.Icon(Tool));
            }
            Place(cursor, hint, dt);
            Publish(onGround || _presence.PointerOn != null, _shownIcon);
        }

        /// <summary>Merkt sich den Zeiger, damit der Mitspieler sieht, wo man gerade ist.</summary>
        private void Publish(bool visible, IconKind icon)
        {
            _presence.Pointer = visible ? _cursor.transform.position : (Vector3?)null;
            _presence.Icon = icon;
        }

        private void ShowMate()
        {
            GameObject[] theirs = null;
            if (Peeking)
                theirs = new[]
                {
                    // Reihenfolge: erst was sich zum Betrachter dreht (siehe MateView).
                    Mate._lesson?.Root, Mate._menu?.Root, Mate._card.Panel?.Root, Mate._picker.Root,
                    Mate.Peeking ? null : Mate._hint.Root, Mate._toast.Root, Mate._build.Preview, Mate._rope.Line
                };
            // Bei getrennten Welten ergibt sein Zeiger nur beim Zuschauen einen Sinn.
            var mate = MateThere ? Mate._presence : default;
            bool show = MateThere && _gamePanel == null && mate.Pointer.HasValue &&
                        (Peeking || !_host.Separate && mate.PointerOn == null);
            _mateView.Update(theirs, show, mate, Gaze, Shown.Span);
        }

        /// <summary>Folgenreiches gilt erst, wenn der Trigger lange genug auf demselben Eintrag bleibt.</summary>
        private void Charge(float dt)
        {
            if (_menu == null || _charging == null) return;
            if (!_pressed || _menu.Hovered != _charging)
            {
                _charging = null;
                _menu.Charge(0);
                return;
            }
            _charge += dt;
            _menu.Charge(_charge / HoldSeconds);
            if (_charge < HoldSeconds) return;
            var entry = _charging;
            _charging = null;
            Choose(entry);
        }

        private void Choose(MenuEntry entry)
        {
            if (!entry.Enabled) { Refuse(); return; }
            _host.Sound.For(Player, Sound.Click);
            var menu = _menu;
            entry.Choose?.Invoke();
            // Ein Eintrag darf ein neues Menü öffnen; sonst schließt sich das alte.
            if (_menu == menu) CloseMenu();
        }

        private FloatingPanel GamePanel()
        {
            var content = _host.GamePanel(Player);
            if (content == null)
            {
                _gamePanel?.Destroy();
                _gamePanel = null;
                _gameRevision = -1;
                return null;
            }
            if (_gamePanel == null || _gameRevision != _host.PanelRevision)
            {
                CancelAll();
                _gamePanel?.Destroy();
                var (title, body, entries) = content.Value;
                _gamePanel = new FloatingPanel(_root, Layer, title, body, entries);
                _gameRevision = _host.PanelRevision;
            }
            Hover(_gamePanel, View.Center, 1f);
            return _gamePanel;
        }

        private FloatingPanel Lesson()
        {
            var content = _host.LessonPanel(Player);
            if (content == null || _lessonRevision != content.Value.revision)
            {
                _lesson?.Destroy();
                _lesson = null;
                _lessonRevision = content?.revision ?? -1;
                if (content != null)
                    _lesson = new FloatingPanel(_root, Layer, content.Value.title, content.Value.body, content.Value.entries,
                        ticked: content.Value.solved);
            }
            return _lesson;
        }

        /// <summary>Richtung zur Brettseite, an der der Spieler steht.</summary>
        private Vector3 Near()
        {
            var local = Quaternion.Euler(0, -Shown.Yaw, 0) * (Eye - Shown.Center);
            var side = Mathf.Abs(local.x) > Mathf.Abs(local.z)
                ? new Vector3(Mathf.Sign(local.x), 0, 0) : new Vector3(0, 0, local.z > 0 ? 1 : -1);
            return Quaternion.Euler(0, Shown.Yaw, 0) * side;
        }

        /// <summary>Alle Tafeln stehen parallel zur Blickachse auf die Kartenmitte, so kippt keine seitlich.</summary>
        private Quaternion Gaze => Quaternion.LookRotation(Shown.Center - Eye, Vector3.up);

        /// <summary>Tafel über einem Punkt schweben lassen, dem Betrachter zugewandt.</summary>
        private void Hover(FloatingPanel panel, Vector3 above, float size, float tall = 12f)
        {
            // Hohe Tafeln werden verkleinert, damit sie ins Blickfeld passen.
            float unit = View.Span * 0.034f * size * Mathf.Min(1f, tall / panel.Height);
            // Nicht über den Brettrand hinaus: dort ist nichts zu sehen.
            var off = above - View.Center;
            float limit = View.Span * 0.22f;
            above.x = View.Center.x + Mathf.Clamp(off.x, -limit, limit);
            above.z = View.Center.z + Mathf.Clamp(off.z, -limit, limit);
            var position = above + Vector3.up * (panel.Height * 0.24f * unit);
            var t = panel.Root.transform;
            t.rotation = Gaze;
            t.position = Fit(position, panel.Height, ref unit);
            t.localScale = Vector3.one * unit;
        }

        /// <summary>Platz der Warenleiste: vorn am Brett, so hoch, dass der Kräftebalken darunter passt.</summary>
        private Vector3 HudAt => Shown.Center + Near() * Shown.Span * 0.43f + Vector3.up * Shown.Span * 0.03f +
                                 Gaze * Vector3.up * (Shown.Span * 0.029f * 0.8f);

        /// <summary>
        /// Schiebt eine Tafel so, dass sie oben und unten nicht aus dem Bild ragt, und verkleinert sie, wenn sie
        /// dafür zu hoch ist. Maßstab ist, wie weit vom Auge aus das Brett nach hinten und vorn zu sehen ist.
        /// </summary>
        private Vector3 Fit(Vector3 position, float height, ref float unit)
        {
            var gaze = Gaze;
            Vector3 ahead = gaze * Vector3.forward, up = gaze * Vector3.up;
            // Höhe im Bild: Abstand zur Blickachse je Entfernung.
            float Seen(Vector3 p) => Vector3.Dot(p - Eye, up) / Mathf.Max(0.01f, Vector3.Dot(p - Eye, ahead));
            var near = Near();
            float top = Seen(View.Center - near * (View.Span * 0.4f)), bottom = Seen(HudAt + gaze * Vector3.up * (Shown.Span * 0.029f * 1.4f));   // darunter liegt die Warenleiste
            float depth = Mathf.Max(0.01f, Vector3.Dot(position - Eye, ahead));
            float middle = Vector3.Dot(position - Eye, up);
            unit = Mathf.Min(unit, (top - bottom) * depth / height);
            float half = height * unit / 2f;
            float fitted = Mathf.Clamp(middle, bottom * depth + half, Mathf.Max(bottom * depth + half, top * depth - half));
            return position + up * (fitted - middle);
        }

        // ---- Ansicht ------------------------------------------------------------

        private void Navigate(WandState state, Buttons pushed, float dt)
        {
            if ((pushed & Buttons.StickPress) != 0)
            {
                Turning = !Turning;
                _host.Sound.For(Player, Sound.Tick);
            }
            var stick = state.Stick;
            if (Turning)
            {
                // Nur die stärkere Richtung zählt, damit beim Drehen nicht nebenbei gezoomt wird.
                if (Mathf.Abs(stick.x) > Mathf.Abs(stick.y)) View.Yaw += stick.x * 80f * dt;
                else View.Span *= Mathf.Exp(-stick.y * 1.5f * dt);
            }
            else if (stick != Vector2.zero)
            {
                // Verschoben wird aus Sicht des Spielers, egal an welcher Brettseite er steht.
                var ahead = View.Center - Eye;
                ahead.y = 0;
                ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector3.forward;
                var right = Vector3.Cross(Vector3.up, ahead);
                var step = (right * stick.x + ahead * stick.y) * (View.Span * 0.6f * dt);
                View.Center += step;
                StickPanned += step.magnitude;
            }
            View.Span *= Mathf.Exp(-state.Wheel * 0.12f);
            View.Clamp(Game.Map.Width, Game.Map.Height);
        }

        private void JumpToIdle()
        {
            var list = Game.Errlings.FindAll(e => e.Faction == Faction && !e.IsChild && e.HeldBy < 0 &&
                (e.Job.Kind == JobKind.Idle && e.Activity == null || e.Activity != null && e.Activity.IsDistraction));
            if (list.Count == 0) { Toast(Loc.T("Alle sind beschäftigt!"), 2f); return; }
            var pick = list[_idleCursor++ % list.Count];
            Record(Deed.FoundIdle);
            View.Center = new Vector3(pick.Position.X, View.Center.y, pick.Position.Y);
            View.Span = Mathf.Min(View.Span, 14f);
            Toast($"{pick.Name}: {(pick.Activity != null ? pick.Activity.Label : pick.Job.Label)}", 2.5f);
        }

        // ---- Werkzeuge ------------------------------------------------------------

        /// <summary>Tasten 1 und 2 blättern durch die Werkzeuge. True, solange das Karussell offen ist.</summary>
        private bool PickTool(Buttons pushed, bool down, float dt)
        {
            int step = ((pushed & Buttons.ToolNext) != 0 ? 1 : 0) - ((pushed & Buttons.ToolPrevious) != 0 ? 1 : 0);
            if (step != 0 && !_hand.Holding)
            {
                if (!_picker.Open)
                {
                    CancelAll();
                    _picker.Show(Tool);
                }
                _picker.Move(step);
                _host.Sound.For(Player, Sound.Tick);
            }
            if (!_picker.Open) return false;

            var chosen = _picker.Update(dt, down, View, Gaze);
            if (chosen.HasValue)
            {
                Tool = chosen.Value;
                _host.Sound.For(Player, Sound.Chime);
                _tools[Tool].Selected();
            }
            return true;
        }

        private string UseTool(Vector3 ground, Ray ray, bool down, bool up, float dt)
        {
            var spot = new Vec2(ground.x, ground.z);
            var aim = new ToolAim
            {
                Ground = ground, Ray = ray, Spot = spot, Down = down, Up = up, Held = _pressed, Dt = dt,
                Errling = _hand.Holding ? null : PickErrling(ray),
                Building = Game.BuildingAt(spot)
            };
            SetCursor(Tools.Icon(Tool));
            return _tools[Tool].Use(aim);
        }

        private Errling PickErrling(Ray aim)
        {
            Errling best = null;
            float bestDist = Mathf.Max(0.42f, View.Span * 0.026f);
            foreach (var e in Game.Errlings)
            {
                if (e.Gone || e.HeldBy >= 0) continue;
                var p = Scene.Terrain.World(e.Position) + Vector3.up * (e.IsAsleep ? 0.15f : 0.35f);
                float d = Vector3.Cross(aim.direction.normalized, p - aim.origin).magnitude;
                // eigene bevorzugen
                if (e.Faction != Faction) d *= 1.3f;
                if (d < bestDist) { bestDist = d; best = e; }
            }
            return best;
        }

        private void ShowOverview()
        {
            var (people, work) = Descriptions.Overview(Game, Faction);
            CloseMenu();
            _menu = new FloatingPanel(_root, Layer, Loc.T("Unser Volk"), people, new List<MenuEntry> { new MenuEntry(Loc.T("Schließen"), null) }, second: work);
            _menuAt = null;
            _menuSize = 1.3f;
            _menuTall = 14f;
            Hover(_menu, View.Center, _menuSize, _menuTall);
        }

        // ---- Zeiger und Anzeigen --------------------------------------------------

        private IconKind _shownIcon;

        public void SetCursor(IconKind kind)
        {
            _shownIcon = kind;
            _cursorIcon.sharedMaterial = Sprites.IconMaterial(kind, true, 200);
        }

        private void Place(Vector3 cursor, string hint, float dt)
        {
            float unit = Shown.Span * 0.045f;
            _cursor.SetActive(!Peeking);
            _cursor.transform.position = cursor + Vector3.up * (_ring.activeSelf ? unit * 0.55f : 0);
            _cursor.transform.localScale = Vector3.one * (unit * (_shownIcon == IconKind.NoStop ? 0.6f : 1f));
            _ring.transform.position = cursor + Vector3.up * 0.04f;
            _ring.transform.localScale = Vector3.one * unit * 0.8f;

            _card.Age(dt);
            _holdBar.Show(_holding, cursor + Vector3.up * unit * 2.6f, Shown.Span * 0.022f, Gaze);
            bool covered = _menu != null || _picker.Open || _gamePanel != null;
            var near = Near();
            if (Peeking)
            {
                _hint.Write(Loc.F("Du siehst, was Spieler {0} sieht.", Mate.Player + 1) + (Spectating ? Loc.T("\nX halten: dein Dorf.") : ""));
                // Hinten über dem Brett: Vorne liegt die Tafel des anderen.
                _hint.Place(Shown.Center - near * Shown.Span * 0.25f + Vector3.up * Shown.Span * 0.13f, Shown.Span * 0.029f, Gaze);
            }
            else
            {
                _hint.Write(covered ? "" : hint);
                _hint.Place(cursor + Vector3.up * unit * 1.5f, Shown.Span * 0.032f, Gaze);
            }

            // Allgemeine Meldungen liegen am Brettrand auf der Seite des Spielers.
            float text = Shown.Span * 0.029f;
            var seen = Peeking ? Mate.Game : Game;
            _hud.Write(_host.GamePanel(Player) == null ? Descriptions.Status(seen, Peeking ? Mate.Faction : Faction) : "");
            var barAt = HudAt;
            _hud.Place(barAt, text, Gaze);
            // Kräfteverhältnis darunter; im Tutorial gibt es keinen Wettstreit.
            bool contest = _host.GamePanel(Player) == null &&
                           (!seen.Settings.Calm || _host.ShowsPowerBar(Peeking ? Mate.Player : Player));
            // Der Balken ist blau gegen rot; im Dorf des zweiten Spielers trägt Volk 0 Rot.
            float share = contest ? Descriptions.PowerShare(seen) : 0;
            _power.Show(contest ? (seen.Settings.OtherSide ? 1f - share : share) : (float?)null,
                barAt - Gaze * Vector3.up * (text * 1.7f), text, Gaze);

            if (_lesson != null)
            {
                bool show = _menu == null && !_picker.Open && _gamePanel == null && !Peeking;
                _lesson.Root.SetActive(show);
                _lesson.Highlight(_host.ReadingLeft(Player));
                float small = View.Span * 0.027f;
                var at = View.Center + near * View.Span * 0.34f + Vector3.up * (View.Span * 0.055f + _lesson.Height * small * 0.5f);
                var t = _lesson.Root.transform;
                t.localScale = Vector3.one * small;
                t.position = at;
                t.rotation = Gaze;
            }

            // Dreht oder verschiebt sich die Karte, müssen offene Tafeln mitkommen und zum Betrachter zeigen.
            if (_menu != null) Hover(_menu, _menuAt ?? View.Center, _menuSize, _menuTall);
            _card.Follow();
            // Offene Menüs sind groß: Die Ecksymbole machen ihnen Platz.
            _corners.Update(_host.GamePanel(Player) == null && (Peeking ? Mate._menu : _menu) == null,
                Peeking ? Mate.Turning : Turning, Peeking ? Mate.Game : Game, Shown, Eye, Near(), Gaze);
            _look.Count(dt);

            if ((_toastTime -= dt) <= 0) _toast.Write("");
            _toast.Visible = !covered && !Peeking;
            var far = _lesson != null ? View.Center - near * View.Span * 0.25f : View.Center + near * View.Span * 0.3f;
            _toast.Place(far + Vector3.up * View.Span * 0.13f, text, Gaze);
            ShowMate();
        }
    }
}
