using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Was ein Spieler dem anderen zeigt: seinen Zeiger und, beim Zuschauen, seine Tafeln.</summary>
    public struct Presence
    {
        /// <summary>Wo der Zeiger steht. Null: nichts zu sehen.</summary>
        public Vector3? Pointer;
        public IconKind Icon;
        /// <summary>Liegt der Zeiger auf einer eigenen Tafel, dann auf welcher.</summary>
        public GameObject PointerOn;
    }

    /// <summary>
    /// Zeigt den Mitspieler: sein Werkzeug halbdurchsichtig an seinem Ort, beim Zuschauen auch seine Tafeln,
    /// Hinweise und Baupläne, alle beweglichen zum eigenen Kopf gedreht.
    /// </summary>
    public sealed class MateView
    {
        /// <summary>So viele Gegenstände kann man beim anderen sehen; die ersten <see cref="Turned"/> drehen sich mit.</summary>
        public const int Objects = 8;
        private const int Turned = 6;

        private readonly Transform _root;
        private readonly int _layer;
        private readonly GameObject _ghost;
        private readonly Mirror[] _mirrors = new Mirror[Objects];

        public MateView(Transform root, int layer)
        {
            _root = root;
            _layer = layer;
            _ghost = Sprites.Icon(IconKind.Hand, root, 1f, true, 195);
            _ghost.AddComponent<Billboard>();
            _ghost.SetActive(false);
            for (int i = 0; i < _mirrors.Length; i++) _mirrors[i] = new Mirror();
        }

        /// <param name="theirs">Seine sichtbaren Gegenstände, oder null, wenn man nicht zuschaut.</param>
        /// <param name="show">Darf sein Zeiger erscheinen?</param>
        public void Update(GameObject[] theirs, bool show, Presence mate, Quaternion facing, float span)
        {
            bool peeking = theirs != null;
            GameObject under = null;
            for (int i = 0; i < _mirrors.Length; i++)
            {
                var source = theirs != null ? theirs[i] : null;
                _mirrors[i].Show(source, _root, _layer, i < Turned ? facing : (Quaternion?)null);
                if (source != null && source == mate.PointerOn) under = _mirrors[i].Copy?.gameObject;
            }

            _ghost.SetActive(show);
            if (!show) return;
            var at = mate.Pointer.Value;
            // Auf einer Tafel liegt sein Zeiger an derselben Stelle der gedrehten Kopie.
            if (under != null) at = under.transform.TransformPoint(mate.PointerOn.transform.InverseTransformPoint(at));
            _ghost.transform.position = at;
            _ghost.transform.localScale = Vector3.one * (span * 0.045f * (mate.Icon == IconKind.NoStop ? 0.6f : 1f));
            _ghost.GetComponent<MeshRenderer>().sharedMaterial =
                Sprites.IconMaterial(mate.Icon, true, 195, peeking ? 1f : 0.5f);
        }
    }
}
