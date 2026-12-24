using System;
using TiltFive;
using UnityEngine;
using T5Input = TiltFive.Input;

namespace Errlings.Platform
{
    /// <summary>
    /// Bis zu zwei Brillen samt Wands über <see cref="TiltFiveManager2"/>. Jeder Spieler hat ein eigenes
    /// Spielbrett in der Welt; Verschieben, Zoomen und Drehen bewegt nur das eigene Brett.
    /// </summary>
    public sealed class TiltFiveRig
    {
        /// <summary>Breite der Spielfläche in Metern (Brett LE).</summary>
        public const float BoardMeters = 0.7f;

        private readonly TiltFiveManager2 _manager;
        private readonly GameBoard[] _boards = new GameBoard[2];
        private readonly Camera[] _heads = new Camera[2];

        private sealed class WandInput : IPlayerInput
        {
            private readonly TiltFiveRig _rig;
            private readonly int _player;
            private readonly StickCalibrator _stick = new StickCalibrator();
            public WandInput(TiltFiveRig rig, int player) { _rig = rig; _player = player; }
            private Ray _aim;
            private bool _seen;

            public WandState Read()
            {
                var index = Index(_player);
                var s = new WandState();
                if (!Player.IsConnected(index) || !T5Input.TryGetStickTilt(out var tilt, ControllerIndex.Right, index)) return s;
                // Ohne Verfolgung liefert das SDK eine Null-Lage: dann bleibt der Zeiger, wo er zuletzt war.
                if (Wand.IsTracked(ControllerIndex.Right, index))
                {
                    var position = Wand.GetPosition(ControllerIndex.Right, ControllerPosition.Aim, index);
                    var rotation = Wand.GetRotation(ControllerIndex.Right, index);
                    _aim = new Ray(position, rotation * Vector3.forward);
                    _seen = true;
                }
                if (!_seen) return s;
                s.Connected = true;
                s.Aim = _aim;
                s.Trigger = T5Input.GetTrigger(ControllerIndex.Right, index);
                s.Stick = _stick.Apply(tilt, Time.unscaledDeltaTime);
                if (Held(T5Input.WandButton.One, index)) s.Held |= Buttons.ToolPrevious;
                if (Held(T5Input.WandButton.Two, index)) s.Held |= Buttons.ToolNext;
                if (Held(T5Input.WandButton.Three, index)) s.Held |= Buttons.StickPress;
                if (Held(T5Input.WandButton.A, index)) s.Held |= Buttons.Cancel;
                if (Held(T5Input.WandButton.B, index)) s.Held |= Buttons.Overview;
                if (Held(T5Input.WandButton.X, index)) s.Held |= Buttons.Peek;
                if (Held(T5Input.WandButton.Y, index)) s.Held |= Buttons.NextIdle;
                // Das Menü liegt nur auf der Systemtaste, damit es niemand versehentlich öffnet.
                if (Held(T5Input.WandButton.T5, index)) s.Held |= Buttons.Menu;
                return s;
            }

            private static bool Held(T5Input.WandButton b, PlayerIndex p) => T5Input.GetButton(b, ControllerIndex.Right, p);
        }

        public static PlayerIndex Index(int player) => player == 0 ? PlayerIndex.One : PlayerIndex.Two;

        /// <param name="spectator">Bildschirmkamera: zeigt die Sicht von Spieler 1.</param>
        public TiltFiveRig(Camera spectator, int[] playerLayers)
        {
            var go = new GameObject("TiltFive");
            go.SetActive(false); // erst einrichten, dann starten
            UnityEngine.Object.DontDestroyOnLoad(go);
            _manager = go.AddComponent<TiltFiveManager2>();
            _manager.supportedPlayerCount = 2;
            if (_manager.spectatorSettings == null) _manager.spectatorSettings = new SpectatorSettings();
            if (_manager.graphicsSettings == null) _manager.graphicsSettings = new GraphicsSettings();
            if (_manager.logSettings == null) _manager.logSettings = new TiltFive.Logging.LogSettings();
            _manager.spectatorSettings.spectatorCamera = spectator;
            _manager.spectatorSettings.spectatedPlayer = PlayerIndex.One;
            _manager.spectatorSettings.cullingMask = ~(1 << playerLayers[1]);
            // Weltmaßstab: beim Herauszoomen liegen viele Einheiten zwischen Kopf und Brett.
            _manager.spectatorSettings.nearClipPlane = 0.3f;
            _manager.spectatorSettings.farClipPlane = 1000f;

            for (int i = 0; i < 2; i++)
            {
                var settings = i == 0 ? _manager.playerOneSettings : _manager.playerTwoSettings;
                _boards[i] = new GameObject("Brett " + (i + 1)).AddComponent<GameBoard>();
                _boards[i].transform.SetParent(go.transform, false);
                _heads[i] = new GameObject("Kopf " + (i + 1)).AddComponent<Camera>();
                _heads[i].transform.SetParent(go.transform, false);
                _heads[i].clearFlags = CameraClearFlags.SolidColor;
                _heads[i].backgroundColor = Color.black;
                _heads[i].targetDisplay = 7; // nie auf den Bildschirm
                _heads[i].allowHDR = false;
                _heads[i].allowMSAA = true;

                int mask = ~(1 << playerLayers[1 - i]);
                _heads[i].cullingMask = mask;
                settings.glassesSettings.headPoseCamera = _heads[i];
                settings.glassesSettings.cullingMask = mask;
                settings.glassesSettings.usePreviewPose = false;
                settings.glassesSettings.nearClipPlane = 0.3f;
                settings.glassesSettings.farClipPlane = 1000f;
                settings.gameboardSettings.currentGameBoard = _boards[i];
                settings.gameboardSettings.copyPlayerOneGameboard = false;
                settings.scaleSettings.contentScaleUnit = LengthUnit.Meters;
                settings.scaleSettings.contentScaleRatio = 1f;
            }
            go.SetActive(true);
        }

        /// <summary>Welche Ebenen die Brille eines Spielers zeigt; der Bildschirm folgt Spieler 1.</summary>
        public void SetMask(int player, int mask)
        {
            if (_heads[player].cullingMask == mask) return;
            _heads[player].cullingMask = mask;
            var settings = player == 0 ? _manager.playerOneSettings : _manager.playerTwoSettings;
            settings.glassesSettings.cullingMask = mask;
            if (player == 0) _manager.spectatorSettings.cullingMask = mask;
        }

        public bool Connected(int player)
        {
            try { return Player.IsConnected(Index(player)); }
            catch (Exception) { return false; }
        }

        /// <summary>Kopfposition und Blickrichtung aus der Brillenverfolgung, in Weltkoordinaten.</summary>
        public bool TryEye(int player, out Vector3 eye, out Quaternion look)
        {
            bool ok = Glasses.TryGetPose(Index(player), out var pose) && pose.position != Vector3.zero;
            eye = pose.position;
            look = pose.rotation;
            return ok;
        }
        public IPlayerInput Input(int player) => new WandInput(this, player);

        /// <summary>Legt das Brett so, dass <paramref name="span"/> Welteinheiten auf die Spielfläche passen.</summary>
        public void ApplyView(int player, Vector3 center, float span, float yaw)
        {
            var board = _boards[player].transform;
            board.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
            // Welteinheiten je Meter messen statt die Skalenrichtung des SDK anzunehmen.
            float wanted = span / BoardMeters;
            float current = UnitsPerMeter(player);
            if (current < 0.0001f) return;
            if (Mathf.Abs(current - wanted) >= wanted * 0.001f)
            {
                float before = board.localScale.x;
                board.localScale = Vector3.one * (before * 2f);
                bool proportional = UnitsPerMeter(player) > current;
                board.localScale = Vector3.one * (proportional ? before * wanted / current : before * current / wanted);
            }
            // Die Blickmitte gehört in die Mitte der Fläche, nicht in den Ursprung des Bretts.
            board.position = center - board.rotation * SurfaceCenter(player) * UnitsPerMeter(player);
        }

        /// <summary>Ursprung zur Flächenmitte in Metern; beim XE-Brett nicht null.</summary>
        private static Vector3 SurfaceCenter(int player)
        {
            if (!TiltFive.GameBoard.TryGetGameboardType(Index(player), out var type) || type == GameboardType.GameboardType_None
                || !TiltFive.GameBoard.TryGetGameboardExtents(type, out var extents)) return Vector3.zero;
            var offset = extents.GetPhysicalCenterPositionInGameboardSpace();
            offset.y = 0;
            return offset;
        }

        private float UnitsPerMeter(int player)
        {
            var board = _boards[player];
            return board.TransformPoint(Vector3.right, Index(player), out var world)
                ? (world - board.transform.position).magnitude : 0f;
        }
    }
}
