using Errlings.Sim;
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
        /// <summary>Texte, für die die Tafel Platz freihält, damit sie beim Umschalten nicht pumpt.</summary>
        public string[] Reserve;
        /// <summary>Folgenreich: erst nach zwei Sekunden gehaltenem Trigger ausgeführt.</summary>
        public bool Hold;
        /// <summary>Schieberegler: liest den Wert (0 bis 1). Null bei gewöhnlichen Einträgen.</summary>
        public Func<float> Value;
        public Action<float> Slide;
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
        private GameObject _frame;
        private static Material _frameMaterial;

        public readonly GameObject Root;
        private readonly List<MenuEntry> _entries;
        private readonly List<(float y, Transform mark)> _rows = new List<(float, Transform)>();
        public int Hover { get; private set; } = -1;
        public float Height { get; }
        public float Width { get; }

        /// <param name="second">Zweite Textspalte rechts neben dem Text.</param>
        public FloatingPanel(Transform parent, int layer, string title, string body, List<MenuEntry> entries = null,
            float alpha = 1f, string second = null, bool ticked = false)
        {
            _entries = entries ?? new List<MenuEntry>();
            Root = new GameObject("tafel " + title);
            Root.transform.SetParent(parent, false);
            int lines = string.IsNullOrEmpty(body) ? 0 : body.Split('\n').Length;
            if (second != null) lines = Mathf.Max(lines, second.Split('\n').Length);
            int apart = _entries.FindAll(e => e.Apart).Count;
            Height = 2.1f + lines * Line + _entries.Count * Row + apart * Gap + 0.5f;

            float widest = 0;
            Transform Write(string text, float size, Color color, float extra = 0)
            {
                var line = new GameObject("zeile").transform;
                line.SetParent(Root.transform, false);
                var measured = IconText.Build(line, text, size, color, true, 115);
                widest = Mathf.Max(widest, measured.x + extra);
                return line;
            }

            float y = Height / 2 - 1.1f;
            Write(title, 1.15f, Style.Ink).localPosition = new Vector3(0, y, 0);
            y -= 1.0f;
            if (lines > 0)
            {
                // Zwei Spalten: beide so breit wie die breitere, dazwischen etwas Luft.
                float before = widest;
                widest = 0;
                var left = Write(body, 0.75f, Style.Ink);
                var right = second == null ? null : Write(second, 0.75f, Style.Ink);
                float column = widest;
                widest = Mathf.Max(before, right == null ? column : column * 2 + 1.4f);
                float x = right == null ? 0 : column / 2 + 0.7f;
                left.localPosition = new Vector3(-x, y + 0.35f - (body.Split('\n').Length) * Line / 2, 0);
                if (right != null) right.localPosition = new Vector3(x, y + 0.35f - (second.Split('\n').Length) * Line / 2, 0);
                y -= lines * Line;
            }
            var marks = new List<Transform>();
            var icons = new List<Transform>();
            foreach (var entry in _entries)
            {
                if (entry.Apart) y -= Gap;
                y -= Row / 2;
                var mark = Sprites.Card(Root.transform, 1, 1, 0.4f, true, 105);
                mark.transform.localPosition = new Vector3(0, y, 0);
                marks.Add(mark.transform);
                _rows.Add((y, mark.transform));
                var color = entry.Enabled ? Style.Ink : new Color(0.55f, 0.5f, 0.55f);
                // Was gehalten werden muss, trägt am linken Rand das Zeichen dafür.
                var picture = entry.Icon ?? (entry.Hold && entry.Enabled ? IconKind.Hold : (IconKind?)null);
                var label = Write(entry.Text, 0.85f, color,
                    extra: entry.Value != null ? Track + 2f : picture.HasValue ? 2.8f : 0.6f);
                label.localPosition = new Vector3(picture.HasValue ? 0.7f : 0, y, 0);
                if (entry.Value != null) _sliders.Add((entry, y, label, null, null));
                if (picture.HasValue)
                {
                    var icon = Sprites.Icon(picture.Value, Root.transform, entry.Hold ? 1.5f : 1.3f, true, 110);
                    icon.transform.localPosition = new Vector3(0, y, 0);
                    icons.Add(icon.transform);
                }
                y -= Row / 2;
            }

            foreach (var entry in _entries)
                foreach (var text in entry.Reserve ?? new string[0])
                {
                    var unseen = Write(text, 0.85f, Style.Ink, extra: 0.6f).gameObject;
                    unseen.SetActive(false);
                    UnityEngine.Object.Destroy(unseen);
                }
            Width = Mathf.Max(MinWidth, widest + 1.2f);
            if (ticked)
            {
                // Großer Haken über der rechten oberen Ecke: erledigt, der Text bleibt lesbar.
                var tick = Sprites.Icon(IconKind.Check, Root.transform, 3.4f, true, 130);
                tick.transform.localPosition = new Vector3(Width / 2 - 0.5f, Height / 2 - 0.4f, -0.05f);
            }
            foreach (var mark in marks)
            {
                Sprites.Resize(mark, Width * 0.92f, Row * 0.98f, 0.4f);
                mark.gameObject.SetActive(false);
            }
            foreach (var icon in icons) icon.localPosition = new Vector3(1.25f - Width / 2, icon.localPosition.y, 0);
            // Regler: Beschriftung links, Schiene mit Knopf rechts.
            for (int i = 0; i < _sliders.Count; i++)
            {
                var (entry, row, label, _, __) = _sliders[i];
                label.localPosition = new Vector3(2.2f - Width / 2, row, 0);
                var track = Sprites.Card(Root.transform, Track, 0.25f, 0.12f, true, 107).transform;
                track.localPosition = new Vector3(TrackX, row, 0);
                var groove = Sprites.Card(Root.transform, Track + 0.15f, 0.4f, 0.2f, true, 106).transform;
                groove.localPosition = new Vector3(TrackX, row, 0);
                var knob = Sprites.Card(Root.transform, 0.6f, 1.1f, 0.3f, true, 112).transform;
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_Tint", new Color(1f, 0.52f, 0.08f));
                knob.GetComponent<MeshRenderer>().SetPropertyBlock(tint);
                _sliders[i] = (entry, row, label, knob, groove);
            }
            Knobs();
            Sprites.Card(Root.transform, Width, Height, 0.9f, true, 100, alpha);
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
                _pointerX = local.x;
                if (over)
                    for (int i = 0; i < _rows.Count; i++)
                        if (_entries[i].Enabled && Mathf.Abs(local.y - _rows[i].y) < Row / 2) Hover = i;
            }
            for (int i = 0; i < _rows.Count; i++) _rows[i].mark.gameObject.SetActive(i == Hover);
            Knobs();
            return over;
        }

        private const float Track = 6f;
        private float TrackX => Width / 2 - Track / 2 - 0.8f;
        private readonly List<(MenuEntry entry, float y, Transform label, Transform knob, Transform groove)> _sliders =
            new List<(MenuEntry, float, Transform, Transform, Transform)>();
        private float _pointerX;

        private void Knobs()
        {
            foreach (var s in _sliders)
                if (s.knob != null)
                    s.knob.localPosition = new Vector3(TrackX - Track / 2 + Track * Mathf.Clamp01(s.entry.Value()), s.y, -0.02f);
        }

        /// <summary>Weltposition auf der Schiene des ersten Reglers (für den Selbsttest).</summary>
        public Vector3 SlidePosition(float value) =>
            Root.transform.TransformPoint(new Vector3(TrackX - Track / 2 + Track * value, _sliders[0].y, 0));

        /// <summary>Stellt den Regler unter dem Zeiger dorthin, wohin gezielt wird.</summary>
        public void Drag()
        {
            var entry = Hovered;
            if (entry?.Value == null) return;
            entry.Slide(Mathf.Clamp01((_pointerX - TrackX) / Track + 0.5f));
            Knobs();
        }

        public int EntryCount => _entries.Count;

        public MenuEntry Hovered => Hover >= 0 ? _entries[Hover] : null;

        /// <summary>
        /// Oranger Rahmen um eine neue Tafel, die erst gelesen werden will. Er läuft wie ein umgekehrter
        /// Fortschrittsbalken ab: Von oben Mitte verschwindet er im Uhrzeigersinn.
        /// </summary>
        /// <param name="left">Noch übriger Anteil, 1 = ganz, 0 = aus.</param>
        public void Highlight(float left)
        {
            Highlighted = Mathf.Clamp01(left);
            if (Highlighted <= 0) { if (_frame != null) _frame.SetActive(false); return; }
            if (_frame == null)
            {
                if (_frameMaterial == null)
                {
                    _frameMaterial = new Material(Shader.Find("Errlings/Flat")) { mainTexture = Texture2D.whiteTexture, renderQueue = 3101 };
                    _frameMaterial.SetFloat("_ZTest", 8);
                    _frameMaterial.SetColor("_Tint", new Color(1f, 0.52f, 0.08f));
                }
                _frame = MeshBuilder.Spawn("rahmen", new Mesh(), Root.transform, _frameMaterial);
                SetLayer(_frame, Root.layer);
            }
            _frame.SetActive(true);
            FillFrame(_frame.GetComponent<MeshFilter>().sharedMesh, Highlighted);
        }

        /// <summary>Anteil des Rahmens, der gerade zu sehen ist.</summary>
        public float Highlighted { get; private set; }

        /// <summary>Zeichnet vom Umlauf nur den hinteren Teil: die Strecke von 1 - left bis 1.</summary>
        private void FillFrame(Mesh mesh, float left)
        {
            const float thick = 0.45f;
            float x = Width / 2 + thick / 2, y = Height / 2 + thick / 2;
            var path = new[]
            {
                new Vector2(0, y), new Vector2(x, y), new Vector2(x, -y), new Vector2(-x, -y), new Vector2(-x, y), new Vector2(0, y)
            };
            float total = 4 * (x + y), from = total * (1 - left), walked = 0;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int i = 0; i + 1 < path.Length; i++)
            {
                float length = Vector2.Distance(path[i], path[i + 1]);
                float start = Mathf.Max(0, from - walked);
                walked += length;
                if (start >= length) continue;
                var along = (path[i + 1] - path[i]) / length;
                var side = new Vector2(-along.y, along.x) * (thick / 2);
                // Etwas länger als die Seite, damit die Ecken geschlossen sind.
                Vector2 a = path[i] + along * (start > 0 ? start : -thick / 2), b = path[i + 1] + along * (thick / 2);
                int n = vertices.Count;
                vertices.Add(a + side); vertices.Add(b + side); vertices.Add(b - side); vertices.Add(a - side);
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            var colors = new Color[vertices.Count];
            for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
            mesh.colors = colors;
            mesh.uv = new Vector2[vertices.Count];
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
        }

        private GameObject _progress;
        private Transform _progressFill;
        /// <summary>Stand des angezeigten Fortschrittsbalkens, 0 wenn keiner zu sehen ist.</summary>
        public float Progressed { get; private set; }

        /// <summary>Fortschrittsbalken über der Tafel, damit er ihren Inhalt nicht verdeckt; unter 0 aus.</summary>
        public void Progress(float fraction, string label)
        {
            Progressed = Mathf.Max(0, fraction);
            if (fraction < 0) { if (_progress != null) _progress.SetActive(false); return; }
            const float width = 11f, height = 1.5f;
            if (_progress == null)
            {
                _progress = new GameObject("fortschritt");
                _progress.transform.SetParent(Root.transform, false);
                _progress.transform.localPosition = new Vector3(0, Height / 2 + height * 0.75f, 0);
                Sprites.Card(_progress.transform, width, height, 0.5f, true, 100);
                if (_fillMaterial == null) MakeFillMaterial();
                var fill = Sprites.Card(_progress.transform, 1, 1, 0.4f, true, 106);
                fill.GetComponent<MeshRenderer>().sharedMaterial = _fillMaterial;
                _progressFill = fill.transform;
                var line = new GameObject("zeile").transform;
                line.SetParent(_progress.transform, false);
                IconText.Build(line, label, 0.8f, Style.Ink, true, 115);
                SetLayer(_progress, Root.layer);
            }
            float full = width - 0.3f, done = Mathf.Max(0.8f, full * Mathf.Clamp01(fraction));
            Sprites.Resize(_progressFill, done, height - 0.3f, 0.4f);
            _progressFill.localPosition = new Vector3((done - full) / 2, 0, 0);
            _progress.SetActive(true);
        }

        private static void MakeFillMaterial()
        {
            _fillMaterial = new Material(Sprites.IconMaterial(IconKind.Card, true, 106));
            _fillMaterial.SetColor("_Tint", Style.Good);
        }

        private Transform _fill;
        private static Material _fillMaterial;

        /// <summary>Ladebalken über dem Eintrag unter dem Zeiger; 0 blendet ihn aus.</summary>
        public void Charge(float fraction)
        {
            if (fraction <= 0 || Hover < 0) { if (_fill != null) _fill.gameObject.SetActive(false); return; }
            if (_fill == null)
            {
                if (_fillMaterial == null) MakeFillMaterial();
                var card = Sprites.Card(Root.transform, 1, 1, 0.4f, true, 106);
                card.GetComponent<MeshRenderer>().sharedMaterial = _fillMaterial;
                SetLayer(card, Root.layer);
                _fill = card.transform;
            }
            float full = Width * 0.92f, width = Mathf.Max(0.8f, full * Mathf.Clamp01(fraction));
            Sprites.Resize(_fill, width, Row * 0.98f, 0.4f);
            _fill.localPosition = new Vector3((width - full) / 2, _rows[Hover].y, 0);
            _fill.gameObject.SetActive(true);
        }

        /// <summary>Bildschirm-Mittelpunkt eines Eintrags (für Tests).</summary>
        public Vector3 EntryPosition(int index) => Root.transform.TransformPoint(new Vector3(0, _rows[index].y, 0));

        public void Destroy() => UnityEngine.Object.Destroy(Root);
    }

    public enum Tool { Hand, Finger, Fist, Mark, Build, Rope, Lens }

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
                case Tool.Mark: return IconKind.Flag;
                case Tool.Build: return IconKind.Build;
                case Tool.Rope: return IconKind.Rope;
                default: return IconKind.Lens;
            }
        }

        public static string Caption(Tool t)
        {
            switch (t)
            {
                case Tool.Hand: return Loc.T("Hand: greifen und ziehen");
                case Tool.Finger: return Loc.T("Zeigefinger: kitzeln");
                case Tool.Fist: return Loc.T("Faust: drohen");
                case Tool.Mark: return Loc.T("Raufmarke: Raufbolde schicken");
                case Tool.Build: return Loc.T("Bauplan: Gebäude planen");
                case Tool.Rope: return Loc.T("Lieferfaden: Waren lenken");
                default: return Loc.T("Lupe: nachsehen");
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
            var plate = Sprites.Card(Root.transform, 14f, 1.6f, 0.45f, true, 100);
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
