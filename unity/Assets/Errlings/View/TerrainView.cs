using Errlings.Sim;
using UnityEngine;

namespace Errlings.View
{
    /// <summary>Gelände und Wasser; liefert auch die Höhe für alles, was darauf steht.</summary>
    public sealed class TerrainView
    {
        private readonly GameMap _map;
        private readonly float[,] _corner;

        public TerrainView(GameMap map, Transform parent)
        {
            _map = map;
            _corner = new float[map.Width + 1, map.Height + 1];
            for (int x = 0; x <= map.Width; x++)
            for (int y = 0; y <= map.Height; y++)
            {
                float sum = 0;
                int n = 0;
                bool water = false;
                for (int dx = -1; dx <= 0; dx++)
                for (int dy = -1; dy <= 0; dy++)
                {
                    var c = new Cell(x + dx, y + dy);
                    if (!map.InBounds(c)) continue;
                    water |= map[c].Terrain == TerrainKind.Water;
                    sum += map[c].Height;
                    n++;
                }
                // Ufer fallen zum Wasser ab
                _corner[x, y] = water || n == 0 ? 0 : sum / n;
            }
            Build(parent);
        }

        public float HeightAt(float x, float z)
        {
            x = Mathf.Clamp(x, 0, _map.Width - 0.001f);
            z = Mathf.Clamp(z, 0, _map.Height - 0.001f);
            int xi = (int)x, zi = (int)z;
            float fx = x - xi, fz = z - zi;
            float a = Mathf.Lerp(_corner[xi, zi], _corner[xi + 1, zi], fx);
            float b = Mathf.Lerp(_corner[xi, zi + 1], _corner[xi + 1, zi + 1], fx);
            return Mathf.Max(0f, Mathf.Lerp(a, b, fz));
        }

        public Vector3 World(Vec2 p) => new Vector3(p.X, HeightAt(p.X, p.Y), p.Y);

        private const int TexelsPerCell = 8;

        /// <summary>
        /// Weichgezeichnete Anteile je Geländeart (R Wasser, G Sand, B Wiese, A Hügel). Der Boden-Shader
        /// zieht daraus die Grenzen; die Glocke rundet die Ecken der Felder ab.
        /// </summary>
        private Texture2D Fields()
        {
            int w = _map.Width * TexelsPerCell, h = _map.Height * TexelsPerCell;
            var pixels = new Color32[w * h];
            for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
            {
                float x = (px + 0.5f) / TexelsPerCell, y = (py + 0.5f) / TexelsPerCell;
                float total = 0, water = 0, sand = 0, meadow = 0, hill = 0;
                for (int cx = (int)x - 1; cx <= (int)x + 1; cx++)
                for (int cy = (int)y - 1; cy <= (int)y + 1; cy++)
                {
                    float dx = x - cx - 0.5f, dy = y - cy - 0.5f;
                    float weight = Mathf.Exp(-(dx * dx + dy * dy) / 0.36f);
                    var kind = _map[Mathf.Clamp(cx, 0, _map.Width - 1), Mathf.Clamp(cy, 0, _map.Height - 1)].Terrain;
                    total += weight;
                    if (kind == TerrainKind.Water) water += weight;
                    else if (kind == TerrainKind.Sand) sand += weight;
                    else if (kind == TerrainKind.Meadow) meadow += weight;
                    else if (kind == TerrainKind.Hill) hill += weight;
                }
                float s = 255f / total;
                pixels[py * w + px] = new Color32((byte)(water * s), (byte)(sand * s), (byte)(meadow * s), (byte)(hill * s));
            }
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false, true)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private Material Painted()
        {
            var m = new Material(Shader.Find("Errlings/Ground")) { mainTexture = null };
            m.SetTexture("_Field", Fields());
            m.SetVector("_Size", new Vector4(_map.Width, _map.Height, 0, 0));
            // Als Vektoren, damit die Farben genau wie die Eckfarben der Modelle wirken.
            m.SetVector("_Grass", Style.Grass);
            m.SetVector("_Meadow", Style.Meadow);
            m.SetVector("_Hill", Style.Hill);
            m.SetVector("_Sand", Style.Sand);
            m.SetVector("_Water", Style.Water);
            m.SetVector("_Deep", Style.WaterDeep);
            m.SetVector("_Ink", Style.Ink);
            m.SetVector("_White", Style.White);
            return m;
        }

        private void Build(Transform parent)
        {
            // In Kacheln zerlegt, damit beim Heranzoomen nur das Sichtbare gezeichnet wird.
            const int chunk = 12;
            var material = Painted();
            for (int cx = 0; cx < _map.Width; cx += chunk)
            for (int cy = 0; cy < _map.Height; cy += chunk)
            {
                var ground = new MeshBuilder();
                for (int x = cx; x < Mathf.Min(cx + chunk, _map.Width); x++)
                for (int y = cy; y < Mathf.Min(cy + chunk, _map.Height); y++)
                    ground.Quad(new Vector3(x, _corner[x, y], y), new Vector3(x, _corner[x, y + 1], y + 1),
                        new Vector3(x + 1, _corner[x + 1, y + 1], y + 1), new Vector3(x + 1, _corner[x + 1, y], y), Color.white);
                MeshBuilder.Spawn("boden", ground.Build(), parent, material);
            }
            // Kartenrand als Papierkante
            var frame = new MeshBuilder();
            float w = _map.Width, h = _map.Height;
            frame.Box(new Vector3(w / 2, -0.2f, -0.25f), new Vector3(w + 1f, 0.4f, 0.5f), Style.Paper)
                .Box(new Vector3(w / 2, -0.2f, h + 0.25f), new Vector3(w + 1f, 0.4f, 0.5f), Style.Paper)
                .Box(new Vector3(-0.25f, -0.2f, h / 2), new Vector3(0.5f, 0.4f, h), Style.Paper)
                .Box(new Vector3(w + 0.25f, -0.2f, h / 2), new Vector3(0.5f, 0.4f, h), Style.Paper);
            MeshBuilder.Spawn("rand", frame.Build(), parent);
        }
    }
}
