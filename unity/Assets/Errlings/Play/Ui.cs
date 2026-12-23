using System;
using System.Collections.Generic;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    public sealed class MenuEntry
    {
        public string Text;
        public IconKind? Icon;
        public bool Enabled = true;
        public Action Choose;
        /// <summary>Zusätzlicher Abstand darüber, damit man nicht versehentlich danebengreift.</summary>
        public bool Apart;
        public MenuEntry(string text, Action choose, bool enabled = true, IconKind? icon = null)
        {
            Text = text; Choose = choose; Enabled = enabled; Icon = icon;
        }
    }

    /// <summary>
    /// Schwebende Tafel eines Spielers (nur in seiner Brille sichtbar): Überschrift, Text und wählbare
    /// Einträge. Bedient wird durch Zielen und Trigger. Maße in Tafel-Einheiten; die Breite folgt dem Text.
    /// </summary>
    public sealed class FloatingPanel
    {
        private const float Line = 1.0f, Row = 1.55f, Gap = 1.1f, MinWidth = 11f;

        public readonly GameObject Root;
        private readonly List<MenuEntry> _entries;
        private readonly List<(float y, Transform mark)> _rows = new List<(float, Transform)>();
        public int Hover { get; private set; } = -1;
        public float Height { get; }
        public float Width { get; }

        public FloatingPanel(Transform parent, int layer, string title, string body, List<MenuEntry> entries = null)
        {
            _entries = entries ?? new List<MenuEntry>();
            Root = new GameObject("tafel " + title);
            Root.transform.SetParent(parent, false);
            int lines = string.IsNullOrEmpty(body) ? 0 : body.Split('\n').Length;
            int apart = _entries.FindAll(e => e.Apart).Count;
            Height = 2.1f + lines * Line + _entries.Count * Row + apart * Gap + 0.5f;

            float widest = 0;
            TextMesh Write(string text, float size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, float extra = 0)
            {
                var label = Sprites.Label(text, Root.transform, size, color, true, anchor);
                widest = Mathf.Max(widest, label.GetComponent<MeshRenderer>().localBounds.size.x + extra);
                return label;
            }

            float y = Height / 2 - 1.1f;
            Write(title, 1.15f, Style.Ink).transform.localPosition = new Vector3(0, y, 0);
            y -= 1.0f;
            if (lines > 0)
            {
                Write(body, 0.75f, Style.Ink, TextAnchor.UpperCenter).transform.localPosition = new Vector3(0, y + 0.35f, 0);
                y -= lines * Line;
            }
            var marks = new List<Transform>();
            var icons = new List<Transform>();
            foreach (var entry in _entries)
            {
                if (entry.Apart) y -= Gap;
                y -= Row / 2;
                var mark = Sprites.Icon(IconKind.Card, Root.transform, 1f, true, 105);
                mark.transform.localPosition = new Vector3(0, y, 0);
                marks.Add(mark.transform);
                _rows.Add((y, mark.transform));
                var color = entry.Enabled ? Style.Ink : new Color(0.55f, 0.5f, 0.55f);
                Write(entry.Text, 0.85f, color, extra: entry.Icon.HasValue ? 2.6f : 0.6f)
                    .transform.localPosition = new Vector3(entry.Icon.HasValue ? 0.6f : 0, y, 0);
                if (entry.Icon.HasValue)
                {
                    var icon = Sprites.Icon(entry.Icon.Value, Root.transform, 1.3f, true, 110);
                    icon.transform.localPosition = new Vector3(0, y, 0);
                    icons.Add(icon.transform);
                }
                y -= Row / 2;
            }

            Width = Mathf.Max(MinWidth, widest + 1.2f);
            foreach (var mark in marks)
            {
                mark.localScale = new Vector3(Width * 0.92f, Row * 0.98f, 1);
                mark.gameObject.SetActive(false);
            }
            foreach (var icon in icons) icon.localPosition = new Vector3(-Width * 0.4f, icon.localPosition.y, 0);
            var card = Sprites.Icon(IconKind.Card, Root.transform, 1f, true, 100);
            card.transform.localScale = new Vector3(Width * 1.04f, Height * 1.04f, 1);
            SetLayer(Root, layer);
        }

        public static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        /// <summary>Zielt der Strahl auf die Tafel? Merkt sich den Eintrag darunter.</summary>
        public bool Point(Ray ray, out Vector3 hit)
        {
            Hover = -1;
            hit = default;
            var plane = new Plane(Root.transform.forward, Root.transform.position);
            bool over = false;
            if (plane.Raycast(ray, out float d))
            {
                hit = ray.GetPoint(d);
                var local = Root.transform.InverseTransformPoint(hit);
                over = Mathf.Abs(local.x) < Width / 2 && Mathf.Abs(local.y) < Height / 2;
                if (over)
                    for (int i = 0; i < _rows.Count; i++)
                        if (_entries[i].Enabled && Mathf.Abs(local.y - _rows[i].y) < Row / 2) Hover = i;
            }
            for (int i = 0; i < _rows.Count; i++) _rows[i].mark.gameObject.SetActive(i == Hover);
            return over;
        }

        public MenuEntry Hovered => Hover >= 0 ? _entries[Hover] : null;

        /// <summary>Bildschirm-Mittelpunkt eines Eintrags (für Tests).</summary>
        public Vector3 EntryPosition(int index) => Root.transform.TransformPoint(new Vector3(0, _rows[index].y, 0));

        public void Destroy() => UnityEngine.Object.Destroy(Root);
    }

    public enum Tool { Hand, Finger, Fist, Build, Rope, Lens }

    public static class Tools
    {
        public static readonly Tool[] All = (Tool[])Enum.GetValues(typeof(Tool));

        public static IconKind Icon(Tool t)
        {
            switch (t)
            {
                case Tool.Hand: return IconKind.Hand;
                case Tool.Finger: return IconKind.Finger;
                case Tool.Fist: return IconKind.Fist;
                case Tool.Build: return IconKind.Build;
                case Tool.Rope: return IconKind.Rope;
                default: return IconKind.Lens;
            }
        }

        public static string Caption(Tool t)
        {
            switch (t)
            {
                case Tool.Hand: return "Hand: greifen und ziehen";
                case Tool.Finger: return "Zeigefinger: kitzeln";
                case Tool.Fist: return "Faust: drohen";
                case Tool.Build: return "Bauplan: Gebäude planen";
                case Tool.Rope: return "Lieferfaden: Waren lenken";
                default: return "Lupe: nachsehen";
            }
        }
    }

    /// <summary>Werkzeugwahl: große Symbole ziehen seitlich vorbei, das mittlere wird gewählt.</summary>
    public sealed class ToolCarousel
    {
        public readonly GameObject Root;
        private readonly Transform[] _icons;
        private readonly TextMesh _caption;
        private float _shown;
        private int _index;

        public Tool Selected => Tools.All[((_index % Tools.All.Length) + Tools.All.Length) % Tools.All.Length];

        public ToolCarousel(Transform parent, int layer, Tool current)
        {
            Root = new GameObject("werkzeugwahl");
            Root.transform.SetParent(parent, false);
            _index = (int)current;
            _shown = _index;
            _icons = new Transform[Tools.All.Length];
            for (int i = 0; i < _icons.Length; i++)
                _icons[i] = Sprites.Icon(Tools.Icon(Tools.All[i]), Root.transform, 1f, true, 110).transform;
            var plate = Sprites.Icon(IconKind.Card, Root.transform, 1f, true, 100);
            plate.transform.localScale = new Vector3(14f, 1.6f, 1);
            plate.transform.localPosition = new Vector3(0, -2.8f, 0);
            _caption = Sprites.Label("", Root.transform, 0.9f, Style.Ink, true);
            _caption.transform.localPosition = new Vector3(0, -2.8f, 0);
            FloatingPanel.SetLayer(Root, layer);
            Animate(10f);
        }

        public void Move(int direction) => _index += direction;

        public void Animate(float dt)
        {
            _shown = Mathf.Lerp(_shown, _index, 1f - Mathf.Exp(-14f * dt));
            int n = _icons.Length;
            for (int i = 0; i < n; i++)
            {
                float offset = Mathf.Repeat(i - _shown + n / 2f, n) - n / 2f;
                float near = 1f - Mathf.Clamp01(Mathf.Abs(offset));
                _icons[i].localPosition = new Vector3(offset * 3.2f, near * 0.3f, 0);
                _icons[i].localScale = Vector3.one * (2f + near * 1.6f);
                _icons[i].gameObject.SetActive(Mathf.Abs(offset) < 2.2f);
            }
            _caption.text = Tools.Caption(Selected);
        }

        public void Destroy() => UnityEngine.Object.Destroy(Root);
    }
}
