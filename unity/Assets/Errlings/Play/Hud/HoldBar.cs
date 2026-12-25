using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Ladebalken am Zeiger, solange eine Geste gehalten werden muss.</summary>
    public sealed class HoldBar
    {
        private const float Width = 4f, Height = 0.7f;
        private readonly GameObject _root;
        private readonly Transform _fill;

        public HoldBar(Transform parent, int layer)
        {
            _root = new GameObject("halten");
            _root.transform.SetParent(parent, false);
            Sprites.Card(_root.transform, Width + 0.25f, Height + 0.25f, 0.25f, true, 122);
            var fill = Sprites.Card(_root.transform, 1, 1, 0.2f, true, 124);
            var material = new Material(Sprites.IconMaterial(IconKind.Card, true, 124));
            material.SetColor("_Tint", Style.Good);
            fill.GetComponent<MeshRenderer>().sharedMaterial = material;
            _fill = fill.transform;
            FloatingPanel.SetLayer(_root, layer);
            _root.SetActive(false);
        }

        /// <summary>Gezeigter Stand, 0 wenn aus.</summary>
        public float Fraction { get; private set; }

        public void Show(float fraction, Vector3 position, float unit, Quaternion rotation)
        {
            Fraction = Mathf.Clamp01(fraction);
            _root.SetActive(fraction > 0);
            if (fraction <= 0) return;
            _root.transform.position = position;
            _root.transform.localScale = Vector3.one * unit;
            _root.transform.rotation = rotation;
            float done = Mathf.Max(0.4f, Width * Fraction);
            Sprites.Resize(_fill, done, Height, 0.2f);
            _fill.localPosition = new Vector3((done - Width) / 2, 0, 0);
        }
    }
}
