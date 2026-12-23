using UnityEngine;

namespace Errlings.Platform
{
    [System.Flags]
    public enum Buttons { None = 0, ToolPrevious = 1, ToolNext = 2, Cancel = 4, Overview = 8, NextIdle = 16, Menu = 32, StickPress = 64, Peek = 128 }

    /// <summary>Momentaufnahme eines Eingabegeräts in Weltkoordinaten.</summary>
    public struct WandState
    {
        public bool Connected;
        public Ray Aim;
        public float Trigger;
        public Vector2 Stick;
        /// <summary>Nur Maus: Mausrad zoomt direkt.</summary>
        public float Wheel;
        public Buttons Held;
    }

    /// <summary>Quelle für einen Spieler: Wand, Maus oder Testskript.</summary>
    public interface IPlayerInput
    {
        WandState Read();
    }

    /// <summary>
    /// Hält die Ruhelage des Sticks sauber: kleine, ruhige Ausschläge gelten als neue Mitte,
    /// darüber liegt eine Totzone.
    /// </summary>
    public sealed class StickCalibrator
    {
        private const float RestRadius = 0.25f, DeadZone = 0.2f;
        private Vector2 _center, _last;
        private float _still;

        public Vector2 Apply(Vector2 raw, float dt)
        {
            _still = (raw - _last).sqrMagnitude < 0.0004f && raw.magnitude < RestRadius ? _still + dt : 0;
            _last = raw;
            if (_still > 0.5f) _center = Vector2.Lerp(_center, raw, dt * 2f);
            var v = raw - _center;
            float m = v.magnitude;
            return m < DeadZone ? Vector2.zero : v / m * Mathf.Clamp01((m - DeadZone) / (1f - DeadZone));
        }
    }

    /// <summary>Maus und Tastatur als Ersatz-Wand (zum Ausprobieren ohne Brille).</summary>
    public sealed class MouseInput : IPlayerInput
    {
        private readonly Camera _camera;
        public MouseInput(Camera camera) { _camera = camera; }

        public WandState Read()
        {
            var s = new WandState { Connected = true, Aim = _camera.ScreenPointToRay(Input.mousePosition) };
            s.Trigger = Input.GetMouseButton(0) ? 1f : 0f;
            s.Wheel = Input.mouseScrollDelta.y;
            if (Input.GetKey(KeyCode.Alpha1) || Input.GetKey(KeyCode.Q)) s.Held |= Buttons.ToolPrevious;
            if (Input.GetKey(KeyCode.Alpha2) || Input.GetKey(KeyCode.E)) s.Held |= Buttons.ToolNext;
            if (Input.GetKey(KeyCode.F) || Input.GetMouseButton(2)) s.Held |= Buttons.StickPress;
            if (Input.GetMouseButton(1) || Input.GetKey(KeyCode.Space)) s.Held |= Buttons.Cancel;
            if (Input.GetKey(KeyCode.B)) s.Held |= Buttons.Overview;
            if (Input.GetKey(KeyCode.Y) || Input.GetKey(KeyCode.Tab)) s.Held |= Buttons.NextIdle;
            if (Input.GetKey(KeyCode.X)) s.Held |= Buttons.Peek;
            if (Input.GetKey(KeyCode.Escape)) s.Held |= Buttons.Menu;
            s.Stick = new Vector2((Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0),
                (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0));
            return s;
        }
    }
}
