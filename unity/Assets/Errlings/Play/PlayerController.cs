using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Platform;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Handgriffe, die das Tutorial jedem Spieler einzeln anrechnet.</summary>
    [System.Flags]
    public enum Deed { None = 0, PlacedLumberjack = 1, Poked = 2, Threatened = 4, Roped = 8, Woke = 16, SawOverview = 32, Marked = 64, Unmarked = 128, Reinforced = 256, Peeked = 512, FoundIdle = 1024 }

    /// <summary>Was die Spieler gemeinsam haben; wird vom Spielablauf bereitgestellt.</summary>
    /// <summary>Ein Ort, an dem etwas passiert, auf den jeder Spieler hingewiesen wird.</summary>
    public sealed class Alert
    {
        public const int Most = 3;
        public IconKind Icon;
        public Vec2 At;
        public float Left;
    }

    public interface IPlayHost
    {
        IReadOnlyList<Alert> Alerts(int player);
        /// <summary>Die Welt, in der der Spieler spielt, und welche Partei er führt.</summary>
        Simulation SimOf(int player);
        WorldView WorldOf(int player);
        int FactionOf(int player);
        /// <summary>Darf man Blick und Zeiger des anderen sehen? Gegeneinander nicht.</summary>
        bool CanSee { get; }
        /// <summary>Hat jeder seine eigene Welt?</summary>
        bool Separate { get; }
        SoundDirector Sound { get; }
        /// <summary>True, solange die Partie läuft (nicht Startmenü, Pause oder Ende).</summary>
        bool Playing { get; }
        /// <summary>Tafel des Spielablaufs (Start, Pause, Ende) oder null.</summary>
        (string title, string body, List<MenuEntry> entries)? GamePanel(int player);
        /// <summary>Stehende Tutorial-Tafel, die das Spielen nicht sperrt, oder null.</summary>
        (string title, string body, List<MenuEntry> entries, int revision, bool solved)? LessonPanel(int player);
        /// <summary>Eine neue Tafel will gelesen werden: Die Spieler können solange nichts bewirken.</summary>
        /// <summary>Übriger Anteil dieser Lesepause, 0 bis 1.</summary>
        float ReadingLeft(int player);
        /// <summary>Ändert sich, wenn die Spielablauf-Tafel neu aufgebaut werden muss.</summary>
        int PanelRevision { get; }
        void TogglePause();
    }

    /// <summary>
    /// Ein Spieler: Ausschnitt, Werkzeug, Zeiger und eigene Tafeln. Liest sein Eingabegerät und
    /// übersetzt Gesten in Befehle an die Simulation. Beide Spieler wirken unabhängig auf dasselbe Volk.
    /// </summary>
    public sealed class PlayerController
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
        public bool Inspecting { get; private set; }
        /// <summary>Sekunden, die die Lupe schon auf demselben eigenen Errling liegt.</summary>
        public float LookedAtErrling { get; private set; }
        /// <summary>Eigenes Gebäude unter der Lupe und seit wann.</summary>
        public Building LookedAtBuilding { get; private set; }
        public float BuildingLook { get; private set; }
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
        public FloatingPanel ShownCard => _card;
        /// <summary>Stehende Tafel des Tutorials oder null.</summary>
        private FloatingPanel _lesson;
        private int _lessonRevision = -1;
        public bool Active { get; private set; }
        public PlayerController Mate;
        /// <summary>Hält X: Das eigene Brett zeigt, was der andere sieht.</summary>
        public bool Peeking { get; private set; }
        /// <summary>Der Ausschnitt, den dieser Spieler gerade sieht.</summary>
        public PlayerView Shown => Peeking ? Mate.View : View;
        /// <summary>Wo der Zeiger steht und was er zeigt, für den Mitspieler. Null: nichts zu sehen.</summary>
        private Vector3? _pointer;
        private IconKind _pointerIcon;
        /// <summary>Liegt der Zeiger auf einer eigenen Tafel, dann auf welcher.</summary>
        private GameObject _pointerOn;
        private readonly GameObject _ghost;
        private readonly Mirror[] _mirrors = new Mirror[8];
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
        private GameObject _mode, _dial, _star;
        private int _pointedErrling, _lookedBefore;
        private Building _pointedBuilding, _houseBefore;
        private float _lookGap, _buildingGap;

        private bool _pressed;
        private Buttons _previous;
                private int _held;                  // Errling in der Hand (Id)
        private Vec2 _heldFrom;
        private Vector3? _grab;             // gegriffener Geländepunkt beim Kartenziehen
        private ToolCarousel _carousel;
        private float _carouselTime;
        private FloatingPanel _menu, _card, _gamePanel;
        /// <summary>Woran die offenen Tafeln hängen; danach werden sie in jedem Bild neu ausgerichtet.</summary>
        private Vector3? _menuAt, _cardAt;
        /// <summary>So lange muss der Trigger auf folgenreichen Einträgen bleiben.</summary>
        public const float HoldSeconds = 1f;
        private MenuEntry _charging;
        private float _charge;
        private int _gameRevision = -1;
        private BuildingKind? _placing;
        private GameObject _preview;
        private Building _ropeFrom;
        private GameObject _ropeLine;
        private float _toastTime, _cardTime;
        private int _lensTarget, _idleCursor;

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

            _ghost = Sprites.Icon(IconKind.Hand, _root, 1f, true, 195);
            _ghost.AddComponent<Billboard>();
            _ghost.SetActive(false);
            for (int i = 0; i < _mirrors.Length; i++) _mirrors[i] = new Mirror();

            _hint = new Note(_root, "hinweis", Sprites.PlaceAlpha);
            _hud = new Note(_root, "anzeige");
            _toast = new Note(_root, "meldung");
            _mode = Sprites.Icon(IconKind.StickPan, _root, 1f, true, 105);
            FloatingPanel.SetLayer(_mode, Layer);
            _dial = Sprites.Icon(IconKind.DialDay, _root, 1f, true, 104);
            _star = Sprites.Icon(IconKind.Sun, _dial.transform, 0.52f, true, 106);
            FloatingPanel.SetLayer(_dial, Layer);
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
            _held = 0;
            Tool = Tool.Hand;
            Turning = false;
            LookGoal = 0;
            LookedAtErrling = BuildingLook = 0;
            LookedAtBuilding = null;
            View.Center = new Vector3(home.X, 0, home.Y);
            View.Span = 16f;
            View.Yaw = 0;
        }

        private void CancelAll()
        {
            CloseMenu();
            CloseCard();
            _carousel?.Destroy();
            _carousel = null;
            _placing = null;
            if (_preview != null) Object.Destroy(_preview);
            _ropeFrom = null;
            if (_ropeLine != null) Object.Destroy(_ropeLine);
            _grab = null;
            _lensTarget = 0;
            PutBack();
        }

        private void PutBack()
        {
            if (_held == 0) return;
            var e = Game.FindErrling(_held);
            if (e != null)
            {
                e.HeldBy = -1;
                e.Position = _heldFrom;
                _host.Sound.For(Player, Sound.Fall, 0.8f, e.Id);
            }
            _held = 0;
        }

        private void CloseMenu() { _menu?.Destroy(); _menu = null; _charging = null; _menuSize = 0.95f; _menuTall = 12f; }
        private void CloseCard() { _card?.Destroy(); _card = null; }

        private readonly (GameObject arrow, GameObject icon)[] _pointers = new (GameObject, GameObject)[Alert.Most];
        /// <summary>Sichtbare Pfeile am Rand (für den Selbsttest).</summary>
        public int Arrows { get; private set; }

        /// <summary>Weist auf Orte hin: im Ausschnitt mit einem Symbol darüber, sonst mit einem Pfeil am Rand.</summary>
        private void PointAtAlerts()
        {
            var alerts = _host.Alerts(Player);
            Arrows = 0;
            for (int i = 0; i < _pointers.Length; i++)
            {
                var (arrow, icon) = _pointers[i];
                if (i >= alerts.Count || !Active || Peeking && _host.Separate)
                {
                    if (arrow != null) { arrow.SetActive(false); icon.SetActive(false); }
                    continue;
                }
                var alert = alerts[i];
                if (arrow == null)
                {
                    arrow = Sprites.Icon(IconKind.Pointer, _root, 1f, onTop: true, order: 20);
                    icon = Sprites.Icon(alert.Icon, _root, 1f, onTop: true, order: 21);
                    FloatingPanel.SetLayer(arrow, Layer);
                    FloatingPanel.SetLayer(icon, Layer);
                    _pointers[i] = (arrow, icon);
                }
                arrow.SetActive(true);
                icon.SetActive(true);
                icon.GetComponent<MeshRenderer>().sharedMaterial = Sprites.IconMaterial(alert.Icon, true, 21);
                var at = Scene.Terrain.World(alert.At);
                var way = at - View.Center;
                way.y = 0;
                float size = View.Span * 0.06f;
                bool outside = way.magnitude > View.Span * 0.42f;
                var spot = at + Vector3.up * (size * 1.6f);
                arrow.SetActive(outside);
                if (outside)
                {
                    Arrows++;
                    var dir = way.normalized;
                    var edge = View.Center + dir * (View.Span * 0.34f) + Vector3.up * (size * 1.2f);
                    float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.12f;
                    arrow.transform.position = edge + dir * size;
                    arrow.transform.rotation = Quaternion.Euler(90, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0);
                    arrow.transform.localScale = Vector3.one * (size * pulse);
                    spot = edge - dir * (size * 0.3f);
                }
                icon.transform.position = spot;
                icon.transform.rotation = Gaze;
                icon.transform.localScale = Vector3.one * size;
            }
        }

        /// <summary>Das geht gerade nicht: kurzer Fehlerton und ein Verbotszeichen an der Stelle.</summary>
        private void Refuse(Vec2? at = null)
        {
            _host.Sound.For(Player, Sound.Nope);
            if (at.HasValue) Scene.ShowIcon(IconKind.NoStop, at.Value, 1.2f, 0.45f, 0.8f, _host.CanSee ? 0 : Layer);
        }

        public void Update(float dt)
        {
            var state = Input != null ? Input.Read() : default;
            Active = state.Connected;
            _root.gameObject.SetActive(Active);
            Scene.HeldPositions[Player] = null;
            PointAtAlerts();
            if (!Active) { PutBack(); _pressed = false; _previous = Buttons.None; Inspecting = false; Peeking = false; _pointer = null; return; }
            Inspecting = false;
            _lookedBefore = _pointedErrling;
            _houseBefore = _pointedBuilding;
            _pointedErrling = 0;
            _pointedBuilding = null;

            bool wasPressed = _pressed;
            _pressed = state.Trigger > (_pressed ? ReleaseAt : PressAt);
            bool down = _pressed && !wasPressed, up = !_pressed && wasPressed;
            var pushed = state.Held & ~_previous;
            _previous = state.Held;

            // Während eine neue Tutorialtafel gelesen wird oder man beim anderen zuschaut, wird nichts bewirkt.
            bool reading = _host.ReadingLeft(Player) > 0 && _gamePanel == null;
            Peeking = !reading && _gamePanel == null && (state.Held & Buttons.Peek) != 0 && MateThere;
            if ((pushed & Buttons.Peek) != 0 && !MateThere)
                Toast(_host.CanSee ? "Kein Mitspieler da." : "Gegeneinander schaut man sich nicht zu.", 2f);
            if ((reading || Peeking) && !_locked) CancelAll();
            _locked = reading || Peeking;

            if (_gamePanel == null && !_locked) Navigate(state, pushed, dt);
            var panel = GamePanel();
            bool onGround = Pointing.Ground(state.Aim, Scene.Terrain, out var ground);
            Vector3 cursor = onGround ? ground : state.Aim.GetPoint(View.Span * 0.6f);
            string hint = "";
            _ring.SetActive(onGround && !Peeking);
            _pointerOn = null;

            if (panel != null)
            {
                if (panel.Point(state.Aim, out var at)) { cursor = at; _ring.SetActive(false); _pointerOn = panel.Root; }
                if (down && panel.Hovered != null) Choose(panel.Hovered);
                SetCursor(IconKind.Finger);
            }
            else
            {
                if ((pushed & Buttons.Menu) != 0) _host.TogglePause();
                if (_locked)
                {
                    Lesson();
                    LookedAtErrling = BuildingLook = 0;
                    LookedAtBuilding = null;
                    SetCursor(IconKind.NoStop);
                    // Kurzes Antippen zählt im Tutorial noch nicht als gesehen.
                    _peekTime = Peeking ? _peekTime + dt : 0;
                    if (_peekTime >= 1f) Record(Deed.Peeked);
                    Place(cursor, "", dt);
                    Publish(cursor, onGround && !Peeking, IconKind.NoStop);
                    return;
                }
                _peekTime = 0;
                if ((pushed & Buttons.Overview) != 0) { ShowOverview(); Record(Deed.SawOverview); }
                if ((pushed & Buttons.NextIdle) != 0) JumpToIdle();
                if ((pushed & Buttons.Cancel) != 0) CancelAll();

                bool busy = PickTool(pushed, down, dt);
                var lesson = Lesson();
                if (!busy && _menu == null && _held == 0 && !_grab.HasValue && lesson != null && lesson.Point(state.Aim, out var on))
                {
                    busy = true;
                    cursor = on; _ring.SetActive(false);
                    _pointerOn = lesson.Root;
                    SetCursor(IconKind.Finger);
                    if (down && lesson.Hovered != null) Choose(lesson.Hovered);
                }
                if (!busy && _menu != null)
                {
                    bool over = _menu.Point(state.Aim, out var at);
                    if (over) { cursor = at; _ring.SetActive(false); _pointerOn = _menu.Root; }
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
                    hint = UseTool(ground, state.Aim, down, up);
                else SetCursor(Tools.Icon(Tool));
            }
            Place(cursor, hint, dt);
            Publish(cursor, onGround || _pointerOn != null, _shownIcon);
        }

        /// <summary>Merkt sich den Zeiger, damit der Mitspieler sieht, wo man gerade ist.</summary>
        private void Publish(Vector3 cursor, bool visible, IconKind icon)
        {
            _pointer = visible ? _cursor.transform.position : (Vector3?)null;
            _pointerIcon = icon;
        }

        /// <summary>
        /// Zeigt den Mitspieler: sein Werkzeug halbdurchsichtig an seinem Ort, beim Zuschauen auch seine Tafeln,
        /// Hinweise und Baupläne, alle beweglichen zum eigenen Kopf gedreht.
        /// </summary>
        private void ShowMate()
        {
            bool there = MateThere && _gamePanel == null;
            Quaternion? facing = Gaze;
            GameObject[] theirs = null;
            if (Peeking)
                theirs = new[]
                {
                    Mate._lesson?.Root, Mate._menu?.Root, Mate._card?.Root, Mate._carousel?.Root,
                    Mate._hint.Root, Mate._toast.Root, Mate._preview, Mate._ropeLine
                };
            GameObject under = null;
            for (int i = 0; i < _mirrors.Length; i++)
            {
                var source = theirs != null ? theirs[i] : null;
                _mirrors[i].Show(source, _root, Layer, i < 6 ? facing : null);
                if (source != null && source == Mate._pointerOn) under = _mirrors[i].Copy?.gameObject;
            }

            // Bei getrennten Welten ergibt sein Zeiger nur beim Zuschauen einen Sinn.
            bool show = there && Mate._pointer.HasValue && (Peeking || !_host.Separate && Mate._pointerOn == null);
            _ghost.SetActive(show);
            if (!show) return;
            var at = Mate._pointer.Value;
            // Auf einer Tafel liegt sein Zeiger an derselben Stelle der gedrehten Kopie.
            if (under != null) at = under.transform.TransformPoint(Mate._pointerOn.transform.InverseTransformPoint(at));
            _ghost.transform.position = at;
            _ghost.transform.localScale = Vector3.one * (Shown.Span * 0.045f * (Mate._pointerIcon == IconKind.NoStop ? 0.6f : 1f));
            _ghost.GetComponent<MeshRenderer>().sharedMaterial =
                Sprites.IconMaterial(Mate._pointerIcon, true, 195, Peeking ? 1f : 0.5f);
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
            t.localScale = Vector3.one * unit;
            t.position = position;
            t.rotation = Gaze;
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
            if (list.Count == 0) { Toast("Alle sind beschäftigt!", 2f); return; }
            var pick = list[_idleCursor++ % list.Count];
            Record(Deed.FoundIdle);
            View.Center = new Vector3(pick.Position.X, View.Center.y, pick.Position.Y);
            View.Span = Mathf.Min(View.Span, 14f);
            Toast($"{pick.Name}: {(pick.Activity != null ? pick.Activity.Label : pick.Job.Label)}", 2.5f);
        }

        // ---- Werkzeugwahl ---------------------------------------------------------

        private const float SettleSeconds = 2f;

        /// <summary>
        /// Tasten 1 und 2 blättern durch die Werkzeuge. Nach zwei Sekunden Ruhe (oder mit dem Trigger) gilt
        /// das Werkzeug in der Mitte.
        /// </summary>
        private bool PickTool(Buttons pushed, bool down, float dt)
        {
            int step = ((pushed & Buttons.ToolNext) != 0 ? 1 : 0) - ((pushed & Buttons.ToolPrevious) != 0 ? 1 : 0);
            if (step != 0 && _held == 0)
            {
                if (_carousel == null)
                {
                    CancelAll();
                    _carousel = new ToolCarousel(_root, Layer, Tool);
                }
                _carousel.Move(step);
                _carouselTime = SettleSeconds;
                _host.Sound.For(Player, Sound.Tick);
            }
            if (_carousel == null) return false;

            _carousel.Animate(dt);
            float unit = View.Span * 0.036f;
            var t = _carousel.Root.transform;
            t.localScale = Vector3.one * unit;
            t.position = View.Center + Vector3.up * (View.Span * 0.2f);
            t.rotation = Gaze;
            _carouselTime -= dt;
            if (down || _carouselTime <= 0)
            {
                Tool = _carousel.Selected;
                _host.Sound.For(Player, Sound.Chime);
                _carousel.Destroy();
                _carousel = null;
                if (Tool == Tool.Build) OpenBuildMenu();
            }
            return true;
        }

        // ---- Werkzeuge ------------------------------------------------------------

        private string UseTool(Vector3 ground, Ray aim, bool down, bool up)
        {
            var sim = Game;
            var spot = new Vec2(ground.x, ground.z);
            var errling = _held == 0 ? PickErrling(aim) : null;
            var building = sim.BuildingAt(spot);
            SetCursor(Tools.Icon(Tool));

            switch (Tool)
            {
                case Tool.Hand: return UseHand(ground, spot, errling, building, down, up);
                case Tool.Finger:
                case Tool.Fist:
                    if (errling == null) return "";
                    if (down)
                    {
                        bool slept = errling.Faction == Faction && errling.IsAsleep;
                        ICommand command = Tool == Tool.Finger
                            ? new PokeErrling(Faction, errling.Id) : (ICommand)new ThreatenErrling(Faction, errling.Id);
                        if (!sim.Execute(command)) Refuse(errling.Position);
                        else
                        {
                            if (slept && Tool == Tool.Finger) Record(Deed.Woke);
                            if (errling.Faction == Faction) Record(Tool == Tool.Finger ? Deed.Poked : Deed.Threatened);
                            if (Tool == Tool.Finger) Scene.Tickle(errling.Id);
                            Scene.ShowIcon(Tool == Tool.Finger ? IconKind.Heart : IconKind.Alarm, errling.Position, 1.1f, 0.45f, layer: _host.CanSee ? 0 : Layer);
                        }
                    }
                    return errling.Faction == Faction ? $"{errling.Name} ({Traits.Name(errling.Feeling)})" : "Gegner";
                case Tool.Mark: return UseMark(spot, errling, down);
                case Tool.Build: return UseBuild(spot, down);
                case Tool.Rope: return UseRope(ground, building, down);
                default: return UseLens(errling, building, down);
            }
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

        private string UseHand(Vector3 ground, Vec2 spot, Errling errling, Building building, bool down, bool up)
        {
            var sim = Game;
            if (_held != 0)
            {
                var e = sim.FindErrling(_held);
                if (e == null) { _held = 0; return ""; }
                SetCursor(IconKind.Grab);
                Scene.HeldPositions[Player] = ground + Vector3.up * 0.9f;
                var choice = DropRules.Evaluate(sim, e, spot);
                if (up)
                {
                    if (sim.Execute(new DropErrling(Faction, e.Id, spot)))
                    {
                        _host.Sound.For(Player, Sound.Fall, 0.8f, e.Id);
                        if (e.Job.Kind == JobKind.Lumber) Record(Deed.PlacedLumberjack);
                        Scene.Dust(spot, 4, 0.2f);
                        _held = 0;
                    }
                    else { Refuse(spot); PutBack(); }
                    return "";
                }
                return $"{e.Name}: {choice.Hint}";
            }
            if (_grab.HasValue)
            {
                SetCursor(IconKind.Grab);
                if (up || !_pressed) { _grab = null; return ""; }
                var delta = _grab.Value - ground;
                delta.y = 0;
                View.Center += delta;
                Dragged += delta.magnitude;
                View.Clamp(sim.Map.Width, sim.Map.Height);
                return "";
            }
            if (errling != null && errling.Faction == Faction)
            {
                bool sleeping = errling.IsAsleep;
                if (down && sim.Execute(new PickUpErrling(Faction, Player, errling.Id)))
                {
                    if (sleeping) Record(Deed.Woke);
                    _held = errling.Id;
                    _heldFrom = errling.Position;
                    _host.Sound.For(Player, Sound.Lift, 0.8f, errling.Id);
                    CloseMenu();
                }
                return errling.Name;
            }
            if (building != null && building.Faction == Faction)
            {
                if (down) OpenBuildingMenu(building);
                return building.Type.Name;
            }
            if (down) _grab = ground;
            return "";
        }

        // ---- Raufmarken -----------------------------------------------------------

        private string UseMark(Vec2 spot, Errling errling, bool down)
        {
            var sim = Game;
            var own = sim.Marks.FindAll(m => m.Faction == Faction);
            // Auf einen Errling gezeigt, während eine Fahne steht: Er kommt als Verstärkung mit.
            if (own.Count > 0 && errling != null && errling.Faction == Faction && !errling.IsChild &&
                errling.Job.Kind != JobKind.Fight)
            {
                if (errling.IsAsleep)
                {
                    if (down) Refuse(errling.Position);
                    return $"{errling.Name} schläft";
                }
                if (down && sim.Execute(new JoinRaid(Faction, errling.Id)))
                {
                    Record(Deed.Reinforced);
                    Scene.ShowIcon(IconKind.Flag, errling.Position, 1.1f, 0.45f, layer: _host.CanSee ? 0 : Layer);
                    _host.Sound.For(Player, Sound.Chime);
                }
                return $"{errling.Name}: mitkommen!";
            }
            var at = own.Find(m => Vec2.Distance(m.Position, spot) < 1.5f);
            if (at != null)
            {
                if (down && sim.Execute(new RemoveRaidMark(Faction, at.Id)))
                {
                    Record(Deed.Unmarked);
                    _host.Sound.For(Player, Sound.Click);
                }
                return "Marke entfernen";
            }
            if (own.Count >= RaidMark.PerFaction)
            {
                if (down) Refuse(spot);
                return $"höchstens {RaidMark.PerFaction} Marken";
            }
            if (down && sim.Execute(new PlaceRaidMark(Faction, spot)))
            {
                Record(Deed.Marked);
                _host.Sound.For(Player, Sound.Chime);
            }
            else if (down) Refuse(spot);
            return "Raufmarke setzen";
        }

        // ---- Bauen ----------------------------------------------------------------

        private void OpenBuildMenu()
        {
            var sim = Game;
            var entries = new List<MenuEntry>();
            foreach (var type in BuildingCatalog.All)
            {
                if (!type.Buildable) continue;
                bool unlocked = sim.IsUnlocked(type.Kind, Faction);
                string text = type.Name + "   ";
                if (unlocked)
                    foreach (var (good, n) in type.Cost.Items()) text += $"{n} {IconText.Of(good)}  ";
                else
                    text += type.RequiredTownHallLevel > 1 ? "(Rathaus aufwerten)" : $"(erst {BuildingCatalog.Get(type.RequiredBuilding.Value).Name})";
                var kind = type.Kind;
                entries.Add(new MenuEntry(text, () => StartPlacing(kind), unlocked));
            }
            foreach (var entry in entries) entry.Hold = true;
            CloseMenu();
            _menu = new FloatingPanel(_root, Layer, "Was bauen wir?", "Trigger halten, bis der Balken voll ist.", entries);
            _menuAt = null;
            Hover(_menu, View.Center, 0.95f);
        }

        private void StartPlacing(BuildingKind kind)
        {
            _placing = kind;
            if (_preview != null) Object.Destroy(_preview);
            _preview = MeshBuilder.Spawn("vorschau", Models.Building(kind, Faction), _root, Style.Ghost);
            FloatingPanel.SetLayer(_preview, Layer);
        }

        private string UseBuild(Vec2 spot, bool down)
        {
            if (_placing == null)
            {
                if (down) OpenBuildMenu();
                return "Trigger: Bauplan öffnen";
            }
            var sim = Game;
            var type = BuildingCatalog.Get(_placing.Value);
            var origin = new Vec2(spot.X - type.Size / 2f + 0.5f, spot.Y - type.Size / 2f + 0.5f).ToCell();
            bool fits = sim.CanPlace(type.Kind, origin);
            var center = new Vec2(origin.X + type.Size / 2f, origin.Y + type.Size / 2f);
            _preview.transform.position = Scene.Terrain.World(center);
            var block = new MaterialPropertyBlock();
            block.SetColor("_Tint", fits ? new Color(0.75f, 1f, 0.75f, 0.6f) : new Color(1f, 0.55f, 0.55f, 0.55f));
            _preview.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            if (down && sim.Execute(new PlaceBuilding(Faction, type.Kind, origin)))
            {
                Object.Destroy(_preview);
                _placing = null;
                return "";
            }
            if (down) Refuse(spot);
            return fits ? type.Name + " hier planen" : "hier ist kein Platz";
        }

        private void OpenBuildingMenu(Building b)
        {
            var sim = Game;
            var entries = new List<MenuEntry>();
            string body = Describe(b);
            if (b.Type.Kind == BuildingKind.TownHall && b.Level < 2)
            {
                string cost = "";
                foreach (var (good, n) in UpgradeTownHall.Cost.Items()) cost += $"{n} {IconText.Of(good)}  ";
                body += "\nAufwerten kostet: " + cost;
                entries.Add(new MenuEntry("Rathaus aufwerten", () =>
                {
                    if (!sim.Execute(new UpgradeTownHall(Faction))) { Refuse(); Toast("Dafür fehlen noch Waren."); }
                }, UpgradeTownHall.Affordable(sim, Faction)));
            }
            if (b.DeliveryTarget != null)
                entries.Add(new MenuEntry("Lieferfaden lösen", () => sim.Execute(new SetDeliveryRoute(Faction, b.Id, 0))));
            if (b.Type.Kind != BuildingKind.TownHall && b.Type.Kind != BuildingKind.Harbor)
                entries.Add(new MenuEntry(b.IsComplete ? "Abreißen" : "Bauplan verwerfen", () => sim.Execute(new DemolishBuilding(Faction, b.Id))));
            // Alles, was etwas verändert, will gehalten werden; Schließen nicht.
            if (entries.Count > 0) body += "\nZum Ausführen den Trigger halten.";
            foreach (var entry in entries) entry.Hold = true;
            entries.Add(new MenuEntry("Schließen", null));
            CloseMenu();
            _menu = new FloatingPanel(_root, Layer, b.Type.Name, body, entries);
            _menuAt = Scene.Terrain.World(b.Center) + Vector3.up * 1.2f;
            Hover(_menu, _menuAt.Value, 0.95f);
        }

        private string UseRope(Vector3 ground, Building building, bool down)
        {
            if (_ropeFrom != null && _ropeFrom.Destroyed) _ropeFrom = null;
            if (_ropeLine != null) Object.Destroy(_ropeLine);
            _ropeLine = null;
            if (_ropeFrom == null)
            {
                if (building == null || building.Faction != Faction)
                {
                    if (down) Refuse();
                    return "Trigger auf das Gebäude, das liefern soll";
                }
                if (down) _ropeFrom = building;
                return "von: " + building.Type.Name;
            }
            _ropeLine = Scene.Rope(Scene.Terrain.World(_ropeFrom.Door), ground);
            if (!_host.CanSee) FloatingPanel.SetLayer(_ropeLine, Layer);
            FloatingPanel.SetLayer(_ropeLine, Layer);
            if (building == null || building.Faction != Faction || building == _ropeFrom)
            {
                if (down) Refuse();
                return "... wohin?";
            }
            if (down)
            {
                if (Game.Execute(new SetDeliveryRoute(Faction, _ropeFrom.Id, building.Id))) Record(Deed.Roped);
                _host.Sound.For(Player, Sound.Chime);
                _ropeFrom = null;
                Object.Destroy(_ropeLine);
                Toast("Faden gespannt. Ein Bote trägt die Waren dorthin.");
                return "";
            }
            return "nach: " + building.Type.Name;
        }

        // ---- Nachsehen ------------------------------------------------------------

        private static string Bar(float fraction)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(fraction * 8), 0, 8);
            return new string('■', n) + new string('□', 8 - n);
        }

        private string Describe(Errling e)
        {
            var doing = e.Activity != null ? e.Activity.Label : e.Job.Label;
            var text = $"Wesen: {Traits.Name(e.Trait)}\nist {Traits.Name(e.Feeling)}\nLaune  {Bar(e.Mood / 100f)}\n" +
                       $"Kraft   {Bar(1f - e.Tiredness / Balance.WorkHoursUntilTired)}\n{doing}";
            if (e.IsFighter) text += $"\nRaufbold, Sold für {Mathf.Max(0.1f, e.PaidSeconds / 60f):0.0} min";
            if (e.Job is FightJob fight && fight.Mark != null && e.RationSeconds <= 0) text += "\nohne Proviant: halbe Kraft";
            if (e.IsChild) text += "\nnoch ein Kind";
            if (e.Activity == null && e.Monotony > Balance.BoredAfterHours) text += "\nwill mal was anderes tun";
            if (e.RumorSeconds > 0) text += "\ngrübelt über ein Gerücht";
            var complaint = Game.ComplaintOf(e);
            if (complaint != null) text += "\n" + complaint;
            return text;
        }

        private int Jobs(JobKind kind) => Game.Errlings.FindAll(e => e.Faction == Faction && e.Job.Kind == kind).Count;

        private string Describe(Building b)
        {
            var text = b.Type.Description;
            if (!b.IsComplete) text += $"\nim Bau: {b.Progress * 100:0} %";
            else if (b.Type.Beds > 0) text += $"\n{b.Type.Beds} Betten";
            if (b.Type.MaxWorkers > 0 && b.IsComplete)
            {
                var kind = b.Type.Kind == BuildingKind.BrawlSchool ? JobKind.Train :
                           b.Type.Kind == BuildingKind.Watchtower ? JobKind.Guard : JobKind.Workshop;
                text += $"\n{(kind == JobKind.Guard ? "Wache" : "Arbeiter")} {Game.CountJobs(b, kind)}/{b.Type.MaxWorkers}";
            }
            if (b.Type.IsStorage)
            {
                text += $"\nBoten im Dorf: {Jobs(JobKind.Carrier)}";
                text += $"\nLager {b.Stored.Total}/{b.Type.StorageCapacity}";
                if (b.Type.PerGoodCapacity > 0) text += $"\nje Ware höchstens {b.Type.PerGoodCapacity}";
                foreach (var (good, n) in b.Stored.Items()) text += $"\n{IconText.Of(good)} {Goods.Name(good)}: {n}";
            }
            if (b.Type.Kind == BuildingKind.BrawlSchool)
            {
                text += "\nAusbildung je:";
                foreach (var (good, n) in TrainJob.Cost.Items()) text += $" {n} {IconText.Of(good)}";
                text += "\nSold: 1 {Gold} je Tag";
            }
            if (b.Type.Kind == BuildingKind.Watchtower) text += $"\n1 {{Stone}} = {Balance.ThrowsPerStone} Würfe";
            if (b.IsComplete && b.Type.Supplies.Total > 0)
            {
                text += "\nVorrat:";
                foreach (var (good, _) in b.Type.Supplies.Items()) text += $" {b.Inputs[good]} {IconText.Of(good)}";
            }
            if (b.IsDamaged)
            {
                text += $"\nbeschädigt: {100 * b.Health / b.Type.Health:0} %\nReparatur:";
                foreach (var g in Goods.All)
                    if (b.RepairNeed(g) > 0) text += $" {b.RepairNeed(g)} {IconText.Of(g)}";
            }
            if (b.Problem != null) text += "\n" + IconText.Replace(b.Problem);
            return text;
        }

        private string UseLens(Errling errling, Building building, bool down)
        {
            var sim = Game;
            if (down) _lensTarget = errling != null ? errling.Id : 0;
            // Gezählt wird nur, worauf wirklich gezeigt wird, nicht die festgehaltene Karte.
            if (errling != null && errling.Faction == Faction) _pointedErrling = errling.Id;
            else if (errling == null && building != null && building.Faction == Faction) _pointedBuilding = building;
            var shown = errling ?? sim.FindErrling(_lensTarget);
            if (shown != null)
            {
                Inspecting = shown.Faction == Faction;
                Card(shown.Name, shown.Faction == Faction ? Describe(shown) : "gehört zum Gegner\nist " + Traits.Name(shown.Feeling),
                    Scene.Terrain.World(shown.Position) + Vector3.up * 1.6f);
                // Der Balken sitzt über der Karte, damit man sie dabei lesen kann.
                bool wanted = errling != null && errling.Faction == Faction && LookGoal > 0 && LookedAtErrling < LookGoal;
                _card.Progress(wanted ? LookedAtErrling / LookGoal : -1, "Weiter draufhalten");
                return "";
            }
            if (building != null)
                Card(building.Type.Name, building.Faction == Faction ? Describe(building) : $"gehört zum Gegner\nZustand {100 * building.Health / building.Type.Health:0} %",
                    Scene.Terrain.World(building.Center) + Vector3.up * 1.5f);
            return "";
        }

        private string _cardText;

        private void Card(string title, string body, Vector3 above)
        {
            if (_card == null || _cardText != title + body)
            {
                CloseCard();
                _card = new FloatingPanel(_root, Layer, title, body, null, 0.65f);
                _cardText = title + body;
            }
            _cardAt = above;
            Hover(_card, above, 0.7f);
            _cardTime = 0.25f;
        }

        private void ShowOverview()
        {
            var sim = Game;
            var mine = sim.Errlings.FindAll(e => e.Faction == Faction);
            int idle = 0, asleep = 0, distracted = 0, unhappy = 0, fighters = 0;
            float mood = 0;
            foreach (var e in mine)
            {
                mood += e.Mood;
                if (e.IsAsleep) asleep++;
                else if (e.Activity != null && e.Activity.IsDistraction) distracted++;
                else if (e.Job.Kind == JobKind.Idle && !e.IsChild) idle++;
                if (e.Mood < 45) unhappy++;
                if (e.IsFighter) fighters++;
            }
            int enemy = sim.Errlings.FindAll(e => e.Faction != Faction).Count;
            string people = $"Errlinge: {mine.Count}\nRaufbolde: {fighters}\nohne Arbeit: {idle}\nabgelenkt: {distracted}\n" +
                            $"schlafen: {asleep}\nschlecht gelaunt: {unhappy}\nLaune  {Bar(mine.Count > 0 ? mood / mine.Count / 100f : 0)}\n" +
                            $"Essen im Vorrat: {sim.FoodStock(Faction)}\nGegner: {enemy}";
            string work = $"Boten {Jobs(JobKind.Carrier)} · Bau {Jobs(JobKind.Build)}\nHolz {Jobs(JobKind.Lumber)} · Stein {Jobs(JobKind.Mine)}\n \n" +
                          "{Log} Stämme  {Plank} Bretter\n{Stone} Steine  {Grain} Korn\n{Bread} Brot  {Fish} Fisch\n" +
                          "{Smoked} Räucherfisch  {Gold} Gold\n{Food} Essen  {Person} Errlinge\n{Idle} ohne Arbeit  {Store} Lager";
            CloseMenu();
            _menu = new FloatingPanel(_root, Layer, "Unser Volk", people, new List<MenuEntry> { new MenuEntry("Schließen", null) }, second: work);
            _menuAt = null;
            _menuSize = 1.3f;
            _menuTall = 14f;
            Hover(_menu, View.Center, _menuSize, _menuTall);
        }

        // ---- Zeiger und Anzeigen --------------------------------------------------

        private IconKind _shownIcon;

        private void SetCursor(IconKind kind)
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

            if (_card != null && (_cardTime -= dt) <= 0) CloseCard();
            bool covered = _menu != null || _carousel != null || _gamePanel != null;
            var near = Near();
            if (Peeking)
            {
                _hint.Write($"Du siehst, was Spieler {Mate.Player + 1} sieht.");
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
            _hud.Write(_host.GamePanel(Player) == null ? Status() : "");
            _hud.Place(Shown.Center + near * Shown.Span * 0.43f + Vector3.up * Shown.Span * 0.03f, text, Gaze);

            if (_lesson != null)
            {
                bool show = _menu == null && _carousel == null && _gamePanel == null && !Peeking;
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
            if (_card != null && _cardAt.HasValue) Hover(_card, _cardAt.Value, 0.7f);
            PlaceCorners();
            CountLooking(_lookedBefore, _houseBefore, dt);

            if ((_toastTime -= dt) <= 0) _toast.Write("");
            _toast.Visible = !covered && !Peeking;
            var far = _lesson != null ? View.Center - near * View.Span * 0.25f : View.Center + near * View.Span * 0.3f;
            _toast.Place(far + Vector3.up * View.Span * 0.13f, text, Gaze);
            ShowMate();
        }

        /// <summary>
        /// Modusanzeige und Tagesuhr sitzen, vom Spieler aus gesehen, fest über der rechten und der linken
        /// hinteren Brettecke. Sie schweben hoch in der Luft, denn die Landschaft wirkt wie ein Diorama unter
        /// dem Brett. Damit sie dort trotzdem auf dem Brett zu sehen sind, liegen sie auf der Sichtlinie vom
        /// Auge zur Ecke.
        /// </summary>
        private void PlaceCorners()
        {
            // Offene Menüs sind groß: Die Ecksymbole machen ihnen Platz.
            bool show = _host.GamePanel(Player) == null && (Peeking ? Mate._menu : _menu) == null;
            _mode.SetActive(show);
            _dial.SetActive(show && Game != null);
            PlaceAtCorner(_mode.transform, 1);
            _mode.GetComponent<MeshRenderer>().sharedMaterial =
                Sprites.IconMaterial((Peeking ? Mate.Turning : Turning) ? IconKind.StickTurn : IconKind.StickPan, true, 105);
            if (Game == null) return;

            // Sonne bzw. Mond ziehen im Bogen von links nach rechts über das Zifferblatt.
            PlaceAtCorner(_dial.transform, -1);
            float hour = Game.Hour;
            bool night = DayCycle.IsNight(hour) || hour >= DayCycle.Dawn;
            float gone = night ? (hour - DayCycle.Nightfall) / (DayCycle.Hours - DayCycle.Nightfall) : hour / DayCycle.Nightfall;
            float angle = Mathf.PI * (1f - Mathf.Clamp01(gone));
            _star.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.27f, Mathf.Sin(angle) * 0.34f - 0.1f, 0);
            _dial.GetComponent<MeshRenderer>().sharedMaterial =
                Sprites.IconMaterial(night ? IconKind.DialNight : IconKind.DialDay, true, 104);
            _star.GetComponent<MeshRenderer>().sharedMaterial =
                Sprites.IconMaterial(night ? IconKind.Moon : IconKind.Sun, true, 106);
        }

        private void PlaceAtCorner(Transform t, int side)
        {
            var far = -Near();
            var right = Vector3.Cross(Vector3.up, far);
            var corner = Shown.Center + right * (Shown.Span * 0.56f * side) + far * (Shown.Span * 0.4f);
            float above = Mathf.Max(0.01f, Eye.y - corner.y);
            float height = Mathf.Min(Shown.Span * 0.3f, above * 0.45f);
            float nearer = height / above; // Anteil des Wegs von der Ecke zum Auge
            t.position = Vector3.Lerp(corner, Eye, nearer);
            t.rotation = Gaze;
            // Näher am Auge entsprechend kleiner, damit sie gleich groß erscheint.
            t.localScale = Vector3.one * (Shown.Span * 0.085f * (1f - nearer));
        }

        /// <summary>Kurze Aussetzer (Errling läuft weiter, Hand zittert) unterbrechen die Zählung nicht.</summary>
        private void CountLooking(int errlingBefore, Building houseBefore, float dt)
        {
            const float Forgive = 0.6f;
            if (_pointedErrling != 0)
            {
                if (errlingBefore != 0 && errlingBefore != _pointedErrling) LookedAtErrling = 0;
                LookedAtErrling += dt;
                _lookGap = 0;
            }
            else if ((_lookGap += dt) > Forgive) LookedAtErrling = 0;
            else _pointedErrling = errlingBefore;

            if (_pointedBuilding != null)
            {
                if (_pointedBuilding != LookedAtBuilding) BuildingLook = 0;
                LookedAtBuilding = _pointedBuilding;
                BuildingLook += dt;
                _buildingGap = 0;
            }
            else if ((_buildingGap += dt) > Forgive) { BuildingLook = 0; LookedAtBuilding = null; }
        }

        /// <summary>Belegter und gesamter Lagerplatz aller eigenen Lager.</summary>
        private string StoreUse(Simulation sim)
        {
            int used = 0, room = 0;
            foreach (var b in sim.Buildings)
                if (b.Faction == Faction && b.IsComplete && b.Type.IsStorage)
                {
                    used += b.Stored.Total;
                    room += b.Type.StorageCapacity;
                }
            return $"{{Store}} {used}/{room}";
        }

        private string Status()
        {
            var sim = Game;
            var mine = sim.Errlings.FindAll(e => e.Faction == Faction);
            int idle = mine.FindAll(e => !e.IsChild && e.Job.Kind == JobKind.Idle && e.Activity == null).Count;
            return $"{{Log}} {sim.StockOf(Faction, Good.Log)}   {{Plank}} {sim.StockOf(Faction, Good.Plank)}   " +
                   $"{{Stone}} {sim.StockOf(Faction, Good.Stone)}   {{Gold}} {sim.StockOf(Faction, Good.Gold)}\n" +
                   $"{{Food}} {sim.FoodStock(Faction)}   {{Person}} {mine.Count}   {{Idle}} {idle}   {StoreUse(sim)}";
        }
    }
}
