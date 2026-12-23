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
                _corner[x, y] = water ? -0.04f : n > 0 ? sum / n : 0;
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

        private static Color Tone(TerrainKind k)
        {
            switch (k)
            {
                case TerrainKind.Water: return Style.Sand;
                case TerrainKind.Sand: return Style.Sand;
                case TerrainKind.Meadow: return Style.Meadow;
                case TerrainKind.Hill: return Style.Hill;
                default: return Style.Grass;
            }
        }

        private static float Jitter(int x, int y) => Mathf.PerlinNoise(x * 0.63f + 3.1f, y * 0.63f + 7.7f) - 0.5f;

        private void Build(Transform parent)
        {
            // In Kacheln zerlegt, damit beim Heranzoomen nur das Sichtbare gezeichnet wird.
            const int chunk = 12;
            var details = new System.Random(5);
            for (int cx = 0; cx < _map.Width; cx += chunk)
            for (int cy = 0; cy < _map.Height; cy += chunk)
            {
                var ground = new MeshBuilder();
                var water = new MeshBuilder();
                var deco = new MeshBuilder();
                for (int x = cx; x < Mathf.Min(cx + chunk, _map.Width); x++)
                for (int y = cy; y < Mathf.Min(cy + chunk, _map.Height); y++)
                {
                    var kind = _map[x, y].Terrain;
                    var color = Tone(kind) * (1f + Jitter(x, y) * 0.13f);
                    color.a = 1;
                    ground.Quad(new Vector3(x, _corner[x, y], y), new Vector3(x, _corner[x, y + 1], y + 1),
                        new Vector3(x + 1, _corner[x + 1, y + 1], y + 1), new Vector3(x + 1, _corner[x + 1, y], y), color);
                    if (kind == TerrainKind.Water)
                    {
                        var wc = Color.Lerp(Style.Water, Style.WaterDeep, Jitter(x + 40, y) + 0.5f);
                        water.Quad(new Vector3(x, 0.03f, y), new Vector3(x, 0.03f, y + 1), new Vector3(x + 1, 0.03f, y + 1),
                            new Vector3(x + 1, 0.03f, y), wc);
                        if (details.Next(5) == 0)
                            deco.Box(new Vector3(x + (float)details.NextDouble(), 0.035f, y + (float)details.NextDouble()),
                                new Vector3(0.35f, 0.006f, 0.035f), Style.White);
                    }
                    else if (kind != TerrainKind.Sand && details.Next(kind == TerrainKind.Meadow ? 2 : 6) == 0)
                    {
                        var p = World(new Vec2(x + (float)details.NextDouble(), y + (float)details.NextDouble()));
                        if (kind == TerrainKind.Meadow && details.Next(3) == 0)
                            deco.Blob(p + Vector3.up * 0.05f, Vector3.one * 0.045f,
                                details.Next(2) == 0 ? Style.White : Style.RoofViolet, 6, 4);
                        else
                            for (int i = -1; i <= 1; i++)
                                deco.Cylinder(p + new Vector3(i * 0.05f, 0, 0), 0.018f, 0f, 0.11f + 0.04f * (i == 0 ? 1 : 0),
                                    Style.LeafLight, 4, Quaternion.Euler(0, 0, -i * 22f));
                    }
                }
                MeshBuilder.Spawn("boden", ground.Build(), parent, Style.Terrain);
                MeshBuilder.Spawn("wasser", water.Build(), parent, Style.Terrain);
                MeshBuilder.Spawn("gras", deco.Build(), parent, Style.Terrain);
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
