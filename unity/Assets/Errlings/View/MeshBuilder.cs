using System.Collections.Generic;
using UnityEngine;

namespace Errlings.View
{
    /// <summary>Baut Netze mit Eckfarben aus einfachen Körpern. Alle Figuren und Häuser entstehen so.</summary>
    public sealed class MeshBuilder
    {
        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Vector3> _n = new List<Vector3>();
        private readonly List<Color> _c = new List<Color>();
        private readonly List<int> _t = new List<int>();

        private void Tri(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            var n = Vector3.Cross(b - a, c - a).normalized;
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c);
            _n.Add(n); _n.Add(n); _n.Add(n);
            _c.Add(color); _c.Add(color); _c.Add(color);
            _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
        }

        public MeshBuilder Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
        {
            Tri(a, b, c, color);
            Tri(a, c, d, color);
            return this;
        }

        private void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Color color)
        {
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c);
            _n.Add(na); _n.Add(nb); _n.Add(nc);
            _c.Add(color); _c.Add(color); _c.Add(color);
            _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
        }

        private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Color color)
        {
            Tri(a, b, c, na, nb, nc, color);
            Tri(a, c, d, na, nc, nd, color);
        }

        /// <summary>Sanftes, wiederholbares Rauschen in -0,5..0,5: macht Formen leicht unregelmäßig.</summary>
        private static float Wobble(Vector3 p, float frequency) =>
            Mathf.PerlinNoise(p.x * frequency + p.y * frequency * 0.7f + 11.3f, p.z * frequency - p.y * frequency * 0.5f + 4.1f) - 0.5f;

        /// <summary>Quader mit gerundeten, leicht krummen Kanten; sehr dünne Teile bleiben schlicht.</summary>
        public MeshBuilder Box(Vector3 center, Vector3 size, Color color, float yaw = 0f)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var h = size * 0.5f;
            float thinnest = Mathf.Min(size.x, size.y, size.z);
            float r = thinnest < 0.06f ? 0f : Mathf.Min(0.07f, thinnest * 0.3f);
            float crooked = r > 0 ? Mathf.Min(0.035f, thinnest * 0.08f) : 0f;
            var inner = h - Vector3.one * r;

            float[] Steps(float half) => r > 0
                ? new[] { -half, -half + r * 0.4f, -half + r, -half * 0.3f, half * 0.3f, half - r, half - r * 0.4f, half }
                : new[] { -half, half };

            Vector3 Shape(Vector3 p, out Vector3 normal)
            {
                var core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                normal = (p - core).normalized;
                var at = r > 0 ? core + normal * r : p;
                at += new Vector3(Wobble(at + center, 3.1f), Wobble(at - center, 2.7f) * 0.5f, Wobble(at + center * 2f, 3.6f)) * crooked;
                return center + q * at;
            }

            void Face(Vector3 n, Vector3 u, Vector3 v)
            {
                float Half(Vector3 axis) => Mathf.Abs(Vector3.Dot(axis, h));
                var us = Steps(Half(u));
                var vs = Steps(Half(v));
                for (int i = 0; i + 1 < us.Length; i++)
                for (int j = 0; j + 1 < vs.Length; j++)
                {
                    Vector3 P(int a, int b) => n * Half(n) + u * us[a] + v * vs[b];
                    var p0 = Shape(P(i, j), out var n0);
                    var p1 = Shape(P(i, j + 1), out var n1);
                    var p2 = Shape(P(i + 1, j + 1), out var n2);
                    var p3 = Shape(P(i + 1, j), out var n3);
                    if (r > 0) Quad(p0, p1, p2, p3, q * n0, q * n1, q * n2, q * n3, color);
                    else Quad(p0, p1, p2, p3, color);
                }
            }

            Face(Vector3.up, Vector3.right, Vector3.forward);
            Face(Vector3.down, Vector3.forward, Vector3.right);
            Face(Vector3.back, Vector3.right, Vector3.up);
            Face(Vector3.forward, Vector3.up, Vector3.right);
            Face(Vector3.left, Vector3.up, Vector3.forward);
            Face(Vector3.right, Vector3.forward, Vector3.up);
            return this;
        }

        /// <summary>Kegelstumpf entlang der Y-Achse (rTop = 0 ergibt einen Kegel). Bis 4 Seiten kantig, sonst rund.</summary>
        public MeshBuilder Cylinder(Vector3 bottom, float rBottom, float rTop, float height, Color color, int sides = 8,
            Quaternion? tilt = null)
        {
            var q = tilt ?? Quaternion.identity;
            bool round = sides > 4;
            if (round) sides = Mathf.Max(sides + 4, 12);
            Vector3 P(float a, float r, float y) => bottom + q * new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            Vector3 N(float a) => q * new Vector3(Mathf.Cos(a) * height, rBottom - rTop, Mathf.Sin(a) * height).normalized;
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
                if (rTop > 0.001f)
                {
                    if (round) Quad(P(a, rBottom, 0), P(a, rTop, height), P(b, rTop, height), P(b, rBottom, 0), N(a), N(a), N(b), N(b), color);
                    else Quad(P(a, rBottom, 0), P(a, rTop, height), P(b, rTop, height), P(b, rBottom, 0), color);
                    Tri(P(0, 0, height), P(b, rTop, height), P(a, rTop, height), color);
                }
                else if (round) Tri(P(a, rBottom, 0), P(0, 0, height), P(b, rBottom, 0), N(a), N((a + b) / 2), N(b), color);
                else Tri(P(a, rBottom, 0), P(0, 0, height), P(b, rBottom, 0), color);
                Tri(P(0, 0, 0), P(a, rBottom, 0), P(b, rBottom, 0), color);
            }
            return this;
        }

        /// <summary>Weiches, leicht knubbeliges Ellipsoid. <paramref name="lump"/> ist die Unregelmäßigkeit.</summary>
        public MeshBuilder Blob(Vector3 center, Vector3 radius, Color color, int sides = 10, int rings = 6, float lump = 0.05f)
        {
            // Winzige Teile (Augen, Nasen) brauchen wenig Ecken und keine Beulen.
            bool tiny = Mathf.Max(radius.x, radius.y, radius.z) < 0.055f;
            if (!tiny) { sides = Mathf.Max(sides + 3, 12); rings = Mathf.Max(rings + 2, 8); }
            else lump = 0;

            Vector3 Dir(int i, int j)
            {
                float a = (i % sides) * Mathf.PI * 2 / sides, b = -Mathf.PI / 2 + j * Mathf.PI / rings;
                float c = j == 0 || j == rings ? 0 : Mathf.Cos(b);
                return new Vector3(Mathf.Cos(a) * c, Mathf.Sin(b), Mathf.Sin(a) * c);
            }
            Vector3 P(Vector3 d) => center + Vector3.Scale(radius, d) * (1f + Wobble(d + center * 1.3f, 2.4f) * lump * 2f);
            Vector3 N(Vector3 d) => new Vector3(d.x / radius.x, d.y / radius.y, d.z / radius.z).normalized;

            for (int j = 0; j < rings; j++)
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = Dir(i, j), b = Dir(i, j + 1), c = Dir(i + 1, j + 1), d = Dir(i + 1, j);
                if (j == 0) Tri(P(a), P(b), P(c), N(a), N(b), N(c), color);
                else if (j == rings - 1) Tri(P(a), P(b), P(d), N(a), N(b), N(d), color);
                else Quad(P(a), P(b), P(c), P(d), N(a), N(b), N(c), N(d), color);
            }
            return this;
        }

        /// <summary>Gebogene Spitze: Haarbüschel, Halme, Tannenzweige.</summary>
        public MeshBuilder Tuft(Vector3 root, float radius, float length, Quaternion tilt, Vector3 bend, Color color)
        {
            const int parts = 4;
            var at = root;
            var q = tilt;
            for (int i = 0; i < parts; i++)
            {
                float r0 = radius * (1f - (float)i / parts), r1 = radius * (1f - (float)(i + 1) / parts);
                Cylinder(at, r0, r1, length / parts * 1.08f, color, 6, q);
                at += q * Vector3.up * (length / parts);
                q = Quaternion.Euler(bend / parts) * q;
            }
            return this;
        }

        /// <summary>Kegel mit welligem, hängendem Saum (Tannen, Strohdächer).</summary>
        public MeshBuilder Skirt(Vector3 bottom, float radius, float height, Color color, int waves = 8)
        {
            int sides = waves * 4;
            var top = bottom + Vector3.up * height;
            Vector3 Rim(int i)
            {
                float a = i * Mathf.PI * 2 / sides;
                float wave = Mathf.Abs(Mathf.Sin(a * waves / 2f));
                float r = radius * (0.86f + 0.2f * wave);
                return bottom + new Vector3(Mathf.Cos(a) * r, (0.1f - 0.16f * wave) * height, Mathf.Sin(a) * r);
            }
            Vector3 N(int i)
            {
                float a = i * Mathf.PI * 2 / sides;
                return new Vector3(Mathf.Cos(a) * height, radius, Mathf.Sin(a) * height).normalized;
            }
            for (int i = 0; i < sides; i++)
            {
                Tri(Rim(i), top, Rim(i + 1), N(i), Vector3.up, N(i + 1), color);
                Tri(bottom, Rim(i), Rim(i + 1), color);
            }
            return this;
        }

        /// <summary>Geschwungenes Satteldach aus Schindelreihen, First entlang X.</summary>
        public MeshBuilder Roof(Vector3 baseCenter, float width, float depth, float height, Color color)
        {
            const int rows = 5, columns = 9;
            float w = width / 2, d = depth / 2;

            // t = 0 an der Traufe, 1 am First; die Fläche hängt leicht durch.
            Vector3 P(float x, float t, float side, float lift)
            {
                var p = baseCenter + new Vector3(x, height * t - height * 0.13f * Mathf.Sin(t * Mathf.PI) + lift, side * d * (1f - t));
                p.y += Wobble(p, 2.2f) * 0.06f + (t > 0.99f ? Mathf.Cos(x / w * 1.5f) * -0.05f + 0.05f : 0);
                p.x += Wobble(p, 3.7f) * 0.04f;
                return p;
            }

            foreach (float side in new[] { -1f, 1f })
                for (int row = 0; row < rows; row++)
                {
                    float t0 = (float)row / rows, t1 = (row + 1f) / rows;
                    var shade = color * (row % 2 == 0 ? 0.94f : 1.04f);
                    shade.a = 1;
                    // Unterlage in Schindelschatten, damit zwischen den Reihen nichts durchscheint.
                    var bed = color * 0.78f;
                    bed.a = 1;
                    Quad(P(-side * -w, t0, side, -0.035f), P(-side * -w, t1, side, -0.035f),
                        P(-side * w, t1, side, -0.035f), P(-side * w, t0, side, -0.035f), bed);
                    for (int c = 0; c < columns; c++)
                    {
                        float x0 = -side * (-w + width * c / columns), x1 = -side * (-w + width * (c + 1) / columns);
                        // Jede zweite Schindel hängt etwas tiefer.
                        float drop = (c + row) % 2 == 0 ? -0.22f / rows : 0;
                        float low = row == 0 ? t0 : t0 + drop;
                        var a = P(x0, low, side, 0.03f);
                        var b = P(x0, t1, side, 0f);
                        var e = P(x1, t1, side, 0f);
                        var f = P(x1, low, side, 0.03f);
                        Quad(a, b, e, f, shade);
                    }
                }

            // Giebel
            foreach (float end in new[] { -1f, 1f })
            {
                var middle = baseCenter + new Vector3(end * w * 0.93f, 0, 0);
                var outline = new List<Vector3>();
                for (int i = 0; i <= rows; i++) outline.Add(P(end * w * 0.93f, (float)i / rows, 1f, -0.02f));
                for (int i = rows - 1; i >= 0; i--) outline.Add(P(end * w * 0.93f, (float)i / rows, -1f, -0.02f));
                for (int i = 0; i < outline.Count; i++)
                {
                    var a = outline[i];
                    var b = outline[(i + 1) % outline.Count];
                    if (end < 0) Tri(middle, a, b, color * 0.9f);
                    else Tri(middle, b, a, color * 0.9f);
                }
            }
            Quad(P(-w, 0, -1, 0), P(w, 0, -1, 0), P(w, 0, 1, 0), P(-w, 0, 1, 0), color * 0.8f);
            return this;
        }

        public Mesh Build(string name = "mesh")
        {
            // Gemittelte Normalen je Position: damit die Kontur an Kanten nicht aufreißt.
            var sum = new Dictionary<Vector3Int, Vector3>();
            var seen = new HashSet<(Vector3Int, Vector3Int)>();
            Vector3Int Key(Vector3 p, float f) => new Vector3Int(Mathf.RoundToInt(p.x * f), Mathf.RoundToInt(p.y * f), Mathf.RoundToInt(p.z * f));
            for (int i = 0; i < _v.Count; i++)
            {
                var k = Key(_v[i], 1000);
                if (!seen.Add((k, Key(_n[i], 100)))) continue;
                sum.TryGetValue(k, out var s);
                sum[k] = s + _n[i];
            }
            var smooth = new List<Vector3>(_v.Count);
            foreach (var p in _v) smooth.Add(sum[Key(p, 1000)].normalized);

            var mesh = new Mesh { name = name };
            if (_v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(_v);
            mesh.SetNormals(_n);
            mesh.SetColors(_c);
            mesh.SetUVs(2, smooth);
            mesh.SetTriangles(_t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>GameObject mit diesem Netz.</summary>
        public static GameObject Spawn(string name, Mesh mesh, Transform parent, Material material = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material != null ? material : Style.Sketch;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }
}
