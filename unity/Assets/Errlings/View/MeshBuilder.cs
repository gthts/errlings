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

        public MeshBuilder Box(Vector3 center, Vector3 size, Color color, float yaw = 0f)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            var h = size * 0.5f;
            Vector3 P(int x, int y, int z) => center + q * new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), color);
            Quad(P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1), color);
            Quad(P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), color);
            Quad(P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), color);
            Quad(P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), color);
            Quad(P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), color);
            return this;
        }

        /// <summary>Kegelstumpf entlang der Y-Achse (rTop = 0 ergibt einen Kegel).</summary>
        public MeshBuilder Cylinder(Vector3 bottom, float rBottom, float rTop, float height, Color color, int sides = 8,
            Quaternion? tilt = null)
        {
            var q = tilt ?? Quaternion.identity;
            Vector3 P(float a, float r, float y) => bottom + q * new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
                if (rTop > 0.001f)
                {
                    Quad(P(a, rBottom, 0), P(a, rTop, height), P(b, rTop, height), P(b, rBottom, 0), color);
                    Tri(P(0, 0, height), P(b, rTop, height), P(a, rTop, height), color);
                }
                else Tri(P(a, rBottom, 0), P(0, 0, height), P(b, rBottom, 0), color);
                Tri(P(0, 0, 0), P(a, rBottom, 0), P(b, rBottom, 0), color);
            }
            return this;
        }

        /// <summary>Niedrig aufgelöstes Ellipsoid.</summary>
        public MeshBuilder Blob(Vector3 center, Vector3 radius, Color color, int sides = 10, int rings = 6)
        {
            Vector3 P(int i, int j)
            {
                float a = i * Mathf.PI * 2 / sides, b = -Mathf.PI / 2 + j * Mathf.PI / rings;
                return center + Vector3.Scale(radius, new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)));
            }
            for (int j = 0; j < rings; j++)
            for (int i = 0; i < sides; i++)
            {
                if (j == 0) Tri(P(i, 0), P(i, 1), P(i + 1, 1), color);
                else if (j == rings - 1) Tri(P(i, j), P(i, j + 1), P(i + 1, j), color);
                else Quad(P(i, j), P(i, j + 1), P(i + 1, j + 1), P(i + 1, j), color);
            }
            return this;
        }

        /// <summary>Satteldach: First entlang X.</summary>
        public MeshBuilder Roof(Vector3 baseCenter, float width, float depth, float height, Color color)
        {
            float w = width / 2, d = depth / 2;
            var a = baseCenter + new Vector3(-w, 0, -d);
            var b = baseCenter + new Vector3(w, 0, -d);
            var c = baseCenter + new Vector3(w, 0, d);
            var e = baseCenter + new Vector3(-w, 0, d);
            var r1 = baseCenter + new Vector3(-w, height, 0);
            var r2 = baseCenter + new Vector3(w, height, 0);
            Quad(a, r1, r2, b, color);
            Quad(c, r2, r1, e, color);
            Tri(a, e, r1, color);
            Tri(b, r2, c, color);
            Quad(a, b, c, e, color);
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
