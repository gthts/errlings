using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Die kurzlebige Karte der Lupe: bleibt, solange sie angefordert wird.</summary>
    public sealed class CardHolder
    {
        private readonly Transform _root;
        private readonly int _layer;
        private readonly System.Action<FloatingPanel, Vector3> _hover;
        private string _text;
        private Vector3 _at;
        private float _time;

        public FloatingPanel Panel { get; private set; }

        public CardHolder(Transform root, int layer, System.Action<FloatingPanel, Vector3> hover)
        {
            _root = root;
            _layer = layer;
            _hover = hover;
        }

        public void Show(string title, string body, Vector3 above)
        {
            if (Panel == null || _text != title + body)
            {
                Close();
                Panel = new FloatingPanel(_root, _layer, title, body, null, 0.65f);
                _text = title + body;
            }
            _at = above;
            _hover(Panel, above);
            _time = 0.25f;
        }

        public void Close() { Panel?.Destroy(); Panel = null; }

        /// <summary>Lässt unbenutzte Karten verschwinden.</summary>
        public void Age(float dt) { if (Panel != null && (_time -= dt) <= 0) Close(); }

        /// <summary>Folgt der Karte, wenn sich die Ansicht dreht oder verschiebt.</summary>
        public void Follow() { if (Panel != null) _hover(Panel, _at); }
    }
}
