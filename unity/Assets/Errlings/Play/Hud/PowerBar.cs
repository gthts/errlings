using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Schmaler Balken unter der Warenleiste: blau (links) gegen rot (rechts), je nach Stärke.</summary>
    public sealed class PowerBar
    {
        private const float Width = 12f, Height = 0.55f;
        private readonly GameObject _root;
        private readonly Transform _blue, _red;

        public PowerBar(Transform parent, int layer)
        {
            _root = new GameObject("kraefte");
            _root.transform.SetParent(parent, false);
            Sprites.Card(_root.transform, Width + 0.25f, Height + 0.25f, 0.2f, true, 115);
            _blue = Part(Style.Faction[0]);
            _red = Part(Style.Faction[1]);
            FloatingPanel.SetLayer(_root, layer);
            _root.SetActive(false);
        }

        private Transform Part(Color color)
        {
            var card = Sprites.Card(_root.transform, 1, 1, 0.15f, true, 118);
            var material = new Material(Sprites.IconMaterial(IconKind.Card, true, 118));
            material.SetColor("_Tint", color);
            card.GetComponent<MeshRenderer>().sharedMaterial = material;
            return card.transform;
        }

        /// <summary>Gezeigter Anteil von Blau, für Tests.</summary>
        public float Share { get; private set; }
        public bool Visible => _root.activeSelf;

        /// <param name="share">Anteil von Blau, oder null zum Ausblenden.</param>
        public void Show(float? share, Vector3 position, float unit, Quaternion rotation)
        {
            _root.SetActive(share.HasValue);
            if (!share.HasValue) return;
            Share = share.Value;
            _root.transform.position = position;
            _root.transform.localScale = Vector3.one * unit;
            _root.transform.rotation = rotation;
            // Auch ein fast ausgelöschtes Volk behält ein Zipfelchen.
            float blue = Mathf.Clamp(Width * Share, 0.4f, Width - 0.4f);
            Sprites.Resize(_blue, blue, Height, 0.15f);
            Sprites.Resize(_red, Width - blue, Height, 0.15f);
            _blue.localPosition = new Vector3((blue - Width) / 2, 0, 0);
            _red.localPosition = new Vector3(blue / 2, 0, 0);
        }
    }
}
