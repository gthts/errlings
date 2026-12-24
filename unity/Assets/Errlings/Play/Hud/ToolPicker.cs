using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Das Karussell der Werkzeuge: blättern, nach kurzer Ruhe gilt das mittlere.</summary>
    public sealed class ToolPicker
    {
        private const float SettleSeconds = 2f;
        private readonly Transform _root;
        private readonly int _layer;
        private ToolCarousel _carousel;
        private float _time;

        public ToolPicker(Transform root, int layer) { _root = root; _layer = layer; }

        public bool Open => _carousel != null;
        public GameObject Root => _carousel?.Root;

        public void Show(Tool current) => _carousel = new ToolCarousel(_root, _layer, current);

        public void Move(int step)
        {
            _carousel.Move(step);
            _time = SettleSeconds;
        }

        /// <summary>Liefert das gewählte Werkzeug, sobald die Wahl gilt, sonst null.</summary>
        public Tool? Update(float dt, bool confirm, PlayerView view, Quaternion gaze)
        {
            _carousel.Animate(dt);
            var t = _carousel.Root.transform;
            t.localScale = Vector3.one * (view.Span * 0.036f);
            t.position = view.Center + Vector3.up * (view.Span * 0.2f);
            t.rotation = gaze;
            _time -= dt;
            if (!confirm && _time > 0) return null;
            var chosen = _carousel.Selected;
            Close();
            return chosen;
        }

        public void Close()
        {
            _carousel?.Destroy();
            _carousel = null;
        }
    }
}
