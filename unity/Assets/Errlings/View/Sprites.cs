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

        public static Material IconMaterial(IconKind kind, bool onTop, int order = 0)
        {
            var key = (kind, onTop, order);
            if (Materials.TryGetValue(key, out var m)) return m;
            m = new Material(Shader.Find("Errlings/Flat")) { mainTexture = Icons.Get(kind), renderQueue = 3000 + order };
            m.SetFloat("_ZTest", onTop ? 8 : 4);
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

    /// <summary>Dreht sich für jede Kamera (auch jedes Brillenauge) zum Betrachter.</summary>
    public sealed class Billboard : MonoBehaviour
    {
        private static readonly System.Collections.Generic.List<Billboard> All = new System.Collections.Generic.List<Billboard>();
        private static bool _hooked;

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
            var rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up);
            foreach (var b in All) b.transform.rotation = rotation;
        }
    }
}
