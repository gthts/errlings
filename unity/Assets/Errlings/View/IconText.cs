using System.Collections.Generic;
using Errlings.Sim;
using UnityEngine;

namespace Errlings.View
{
    /// <summary>
    /// Text mit eingestreuten Symbolen: <c>{Log} 16</c> zeigt das Stamm-Symbol vor der Zahl. Die Namen in den
    /// Klammern sind Werte von <see cref="IconKind"/>. Zeilen werden mittig übereinander gesetzt.
    /// </summary>
    public static class IconText
    {
        private const float IconScale = 1.2f, Space = 0.26f, LineGap = 1.18f;

        public static string Of(Good g) => "{" + Icon(g) + "}";

        public static IconKind Icon(Good g)
        {
            switch (g)
            {
                case Good.Log: return IconKind.Log;
                case Good.Plank: return IconKind.Plank;
                case Good.Stone: return IconKind.Stone;
                case Good.Grain: return IconKind.Grain;
                case Good.Bread: return IconKind.Bread;
                case Good.Fish: return IconKind.Fish;
                case Good.SmokedFish: return IconKind.Smoked;
                default: return IconKind.Gold;
            }
        }

        /// <summary>Ersetzt ausgeschriebene Warennamen (Meldungen der Simulation) durch Symbole.</summary>
        public static string Replace(string text)
        {
            foreach (var g in Goods.All)
                if (text.EndsWith(": " + Goods.Name(g))) return text.Substring(0, text.Length - Goods.Name(g).Length) + Of(g);
            return text;
        }

        /// <summary>
        /// Baut den Text neu unter <paramref name="root"/> auf, um dessen Ursprung zentriert.
        /// Liefert Breite und Höhe.
        /// </summary>
        public static Vector2 Build(Transform root, string text, float height, Color color, bool onTop, int order)
        {
            for (int i = root.childCount - 1; i >= 0; i--)
            {
                var child = root.GetChild(i).gameObject;
                child.SetActive(false);
                Object.Destroy(child);
            }
            if (string.IsNullOrEmpty(text)) return Vector2.zero;

            var lines = text.Split('\n');
            float widest = 0;
            var parts = new List<(Transform at, float left, float width)>();
            for (int row = 0; row < lines.Length; row++)
            {
                float y = ((lines.Length - 1) / 2f - row) * height * LineGap;
                float x = 0;
                parts.Clear();
                var pieces = lines[row].Split('{', '}');
                for (int i = 0; i < pieces.Length; i++)
                {
                    var piece = pieces[i];
                    // Ungerade Stücke standen in Klammern: Symbolnamen.
                    if (i % 2 == 1 && System.Enum.TryParse(piece, out IconKind kind))
                    {
                        float size = height * IconScale;
                        var icon = Sprites.Icon(kind, root, size, onTop, order);
                        icon.transform.localPosition = new Vector3(0, y, -0.01f);
                        parts.Add((icon.transform, x, size));
                        x += size;
                        continue;
                    }
                    var words = piece.Trim(' ');
                    if (words.Length == 0) { x += piece.Length * Space * height; continue; }
                    x += (piece.Length - piece.TrimStart(' ').Length) * Space * height;
                    var label = Sprites.Label(words, root, height, color, onTop, TextAnchor.MiddleLeft);
                    label.transform.localPosition = new Vector3(0, y, 0);
                    float width = label.GetComponent<MeshRenderer>().localBounds.size.x;
                    parts.Add((label.transform, x, width));
                    x += width + (piece.Length - piece.TrimEnd(' ').Length) * Space * height;
                }
                widest = Mathf.Max(widest, x);
                foreach (var (at, left, width) in parts)
                {
                    bool centred = at.GetComponent<TextMesh>() == null;
                    var p = at.localPosition;
                    p.x = left - x / 2 + (centred ? width / 2 : 0);
                    at.localPosition = p;
                }
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.gameObject.layer;
            return new Vector2(widest, lines.Length * height * LineGap);
        }
    }

    /// <summary>Ortsschild an Gebäuden und Stapeln: Text mit Symbolen auf durchscheinendem Kärtchen.</summary>
    public sealed class IconSign
    {
        private readonly Transform _content, _card;
        private readonly float _height;
        private string _shown = "";
        private Color _color;

        public IconSign(Transform parent, float height)
        {
            _height = height;
            _card = Sprites.Card(parent, 1, 1, 0.07f, false, 10, Sprites.PlaceAlpha).transform;
            _card.localPosition = new Vector3(0, 0, 0.02f);
            _card.gameObject.SetActive(false);
            _content = new GameObject("inhalt").transform;
            _content.SetParent(parent, false);
        }

        public void Write(string text, Color color)
        {
            text = text ?? "";
            if (text == _shown && color == _color) return;
            _shown = text;
            _color = color;
            var size = IconText.Build(_content, text, _height, color, false, 15);
            _card.gameObject.SetActive(text.Length > 0);
            if (text.Length > 0) Sprites.Resize(_card, size.x + 0.14f, size.y + 0.04f, 0.07f);
        }
    }
}
