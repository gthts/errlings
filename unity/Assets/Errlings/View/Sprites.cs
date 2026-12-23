using UnityEngine;

namespace Errlings.View
{
    /// <summary>Flache Elemente: Symbol-Bildchen und Beschriftungen.</summary>
    public static class Sprites
    {
        private static Mesh _quad;
        private static Font _font;
        private static Material _text, _textOnTop;

        public static Font Font
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        public static Mesh Quad
        {
            get
            {
                if (_quad != null) return _quad;
                _quad = new Mesh
                {
                    vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f), new Vector3(0.5f, -0.5f) },
                    uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) },
                    colors = new[] { Color.white, Color.white, Color.white, Color.white },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
                return _quad;
            }
        }

        private static readonly System.Collections.Generic.Dictionary<(IconKind, bool, int), Material> Materials =
            new System.Collections.Generic.Dictionary<(IconKind, bool, int), Material>();

        public static Material IconMaterial(IconKind kind, bool onTop, int order = 0, float alpha = 1f)
        {
            var key = (kind, onTop, order * 1000 + Mathf.RoundToInt(alpha * 100));
            if (Materials.TryGetValue(key, out var m)) return m;
            m = new Material(Shader.Find("Errlings/Flat")) { mainTexture = Icons.Get(kind), renderQueue = 3000 + order };
            m.SetFloat("_ZTest", onTop ? 8 : 4);
            m.SetColor("_Tint", new Color(1, 1, 1, alpha));
            return Materials[key] = m;
        }

        public static GameObject Icon(IconKind kind, Transform parent, float size, bool onTop = false, int order = 0)
        {
            var go = MeshBuilder.Spawn("icon " + kind, Quad, parent, IconMaterial(kind, onTop, order));
            go.transform.localScale = Vector3.one * size;
            return go;
        }

        private static Material TextMaterial(bool onTop)
        {
            if (_text == null)
            {
                _text = new Material(Shader.Find("Errlings/Text")) { mainTexture = Font.material.mainTexture, renderQueue = 3020 };
                _textOnTop = new Material(_text) { renderQueue = 3120 };
                _textOnTop.SetFloat("_ZTest", 8);
                // Der Atlas wird beim Nachladen von Zeichen neu angelegt.
                UnityEngine.Font.textureRebuilt += f =>
                {
                    if (f != Font) return;
                    _text.mainTexture = f.material.mainTexture;
                    _textOnTop.mainTexture = f.material.mainTexture;
                };
            }
            return onTop ? _textOnTop : _text;
        }

        private static readonly System.Collections.Generic.Dictionary<Vector3Int, Mesh> Cards =
            new System.Collections.Generic.Dictionary<Vector3Int, Mesh>();

        /// <summary>
        /// Kärtchen beliebiger Größe. Der gezeichnete Rand bleibt überall gleich dick, weil nur die Mitte
        /// gestreckt wird (Neun-Teile-Netz).
        /// </summary>
        public static GameObject Card(Transform parent, float width, float height, float border, bool onTop, int order, float alpha = 1f)
        {
            var go = Icon(IconKind.Card, parent, 1f, onTop, order);
            go.GetComponent<MeshRenderer>().sharedMaterial = IconMaterial(IconKind.Card, onTop, order, alpha);
            Resize(go.transform, width, height, border);
            return go;
        }

        public static void Resize(Transform card, float width, float height, float border)
        {
            const float step = 0.05f, slice = 0.17f;
            border = Mathf.Min(border, width / 2, height / 2);
            var key = new Vector3Int(Mathf.CeilToInt(width / step), Mathf.CeilToInt(height / step), Mathf.RoundToInt(border / step * 4));
            if (!Cards.TryGetValue(key, out var mesh))
            {
                float w = key.x * step / 2, h = key.y * step / 2;
                float[] xs = { -w, -w + border, w - border, w }, ys = { -h, -h + border, h - border, h };
                float[] uv = { 0, slice, 1 - slice, 1 };
                var v = new Vector3[16];
                var t = new Vector2[16];
                var c = new Color[16];
                for (int i = 0; i < 16; i++)
                {
                    v[i] = new Vector3(xs[i % 4], ys[i / 4]);
                    t[i] = new Vector2(uv[i % 4], uv[i / 4]);
                    c[i] = Color.white;
                }
                var tris = new System.Collections.Generic.List<int>();
                for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                {
                    int a = y * 4 + x;
                    tris.AddRange(new[] { a, a + 4, a + 5, a, a + 5, a + 1 });
                }
                Cards[key] = mesh = new Mesh { name = "karte", vertices = v, uv = t, colors = c, triangles = tris.ToArray() };
            }
            card.GetComponent<MeshFilter>().sharedMesh = mesh;
            card.localScale = Vector3.one;
        }

        /// <summary>Deckkraft der Schilder, die an Gebäuden und Errlingen hängen.</summary>
        public const float PlaceAlpha = 0.55f;

        /// <summary>Durchscheinendes Kärtchen hinter einem Text; nach jeder Textänderung erneut aufrufen.</summary>
        public static void Backing(TextMesh text)
        {
            var card = text.transform.childCount > 0
                ? text.transform.GetChild(0) : Card(text.transform, 1, 1, 0.07f, false, 10, PlaceAlpha).transform;
            var bounds = text.GetComponent<MeshRenderer>().localBounds;
            card.gameObject.SetActive(text.text.Length > 0);
            card.localPosition = bounds.center + new Vector3(0, 0, 0.02f);
            Resize(card, bounds.size.x + 0.14f, bounds.size.y * 1.08f, 0.07f);
        }

        /// <summary>Text mit der Zeilenhöhe <paramref name="height"/> in Welteinheiten.</summary>
        public static TextMesh Label(string text, Transform parent, float height, Color color, bool onTop = false,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("text");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMesh>();
            t.font = Font;
            t.fontSize = 56;
            t.characterSize = height * 10f / 56f;
            t.anchor = anchor;
            t.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
            t.color = color;
            t.text = text;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = TextMaterial(onTop);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }
    }

    /// <summary>
    /// Dreht sich für jede Kamera (auch jedes Brillenauge) zum Betrachter. Maßgeblich ist die
    /// Sichtmatrix, mit der wirklich gerendert wird, nicht die Lage des Kamera-Objekts.
    /// </summary>
    public sealed class Billboard : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<Billboard> All = new System.Collections.Generic.List<Billboard>();
        private static bool _hooked;

        /// <summary>Höhe des Textes in Welteinheiten; größer 0: aus der Ferne mitwachsen, damit er lesbar bleibt.</summary>
        public float TextHeight;
        private Vector3 _scale;

        private void Awake() => _scale = transform.localScale;

        private void OnEnable()
        {
            All.Add(this);
            if (_hooked) return;
            _hooked = true;
            Camera.onPreCull += Face;
        }

        private void OnDisable() => All.Remove(this);

        private static void Face(Camera cam)
        {
            var view = cam.cameraToWorldMatrix;
            Vector3 eye = view.GetColumn(3);
            var rotation = Quaternion.LookRotation(-(Vector3)view.GetColumn(2), view.GetColumn(1));
            foreach (var b in All)
            {
                b.transform.rotation = rotation;
                if (b.TextHeight <= 0) continue;
                float grow = Vector3.Distance(eye, b.transform.position) * 0.019f / b.TextHeight;
                b.transform.localScale = b._scale * Mathf.Clamp(grow, 1f, 2f);
            }
        }
    }
}
