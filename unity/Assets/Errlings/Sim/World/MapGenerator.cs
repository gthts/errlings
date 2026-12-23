using System;

namespace Errlings.Sim
{
    public sealed class GeneratedMap
    {
        public GameMap Map;
        /// <summary>Linke untere Ecke des Rathauses je Volk (0 = Spieler, 1 = Computer).</summary>
        public Cell[] Starts;
        /// <summary>Linke untere Ecke des Hafens je Volk.</summary>
        public Cell[] Harbors;
        public int Seed;
    }

    /// <summary>
    /// Erzeugt Landschaften aus Rauschfunktionen. Die zweite Hälfte ist die punktgespiegelte erste,
    /// damit beide Völker dieselben Chancen haben.
    /// </summary>
    public static class MapGenerator
    {
        public static int Side(MapSize size) => size == MapSize.Klein ? 40 : size == MapSize.Mittel ? 56 : 72;

        public static GeneratedMap Generate(MapSize size, int seed)
        {
            for (int attempt = 0; ; attempt++)
            {
                var result = TryGenerate(size, seed + attempt * 7919);
                var path = new Pathfinder(result.Map);
                var a = result.Starts[0];
                var b = result.Starts[1];
                bool connected = path.Find(Below(a), Below(b)) != null;
                for (int i = 0; i < 2 && connected; i++)
                    connected = path.Find(Below(result.Starts[i]), Below(result.Harbors[i])) != null;
                if (connected || attempt > 60)
                {
                    result.Seed = seed;
                    return result;
                }
            }
        }

        private static Vec2 Below(Cell c) => new Vec2(c.X + 1f, c.Y - 0.4f);

        private static GeneratedMap TryGenerate(MapSize size, int seed)
        {
            int n = Side(size);
            var map = new GameMap(n, n);
            var rng = new Rng(seed);
            float ox = rng.Range(0f, 500f), oy = rng.Range(0f, 500f);

            var starts = new[] { new Cell(n / 5, n / 5), Mirror(new Cell(n / 5 + 2, n / 5 + 2), n) };
            var harbors = new[] { new Cell(3, n * 3 / 5), Mirror(new Cell(4, n * 3 / 5 + 1), n) };

            // Gelände (erste Hälfte berechnen, zweite spiegeln)
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var c = new Cell(x, y);
                if (y * n + x > n * n / 2) continue;
                float h = Noise(ox + x * 0.085f, oy + y * 0.085f);
                float moist = Noise(ox + 77 + x * 0.12f, oy + 31 + y * 0.12f);
                float edge = Math.Min(Math.Min(x, y), Math.Min(n - 1 - x, n - 1 - y));
                if (edge < 4) h -= (4 - edge) * 0.09f;           // Meer am Rand
                var tile = map[c];
                if (h < 0.34f) { tile.Terrain = TerrainKind.Water; tile.Height = 0f; }
                else if (h < 0.39f) { tile.Terrain = TerrainKind.Sand; tile.Height = 0.08f; }
                else
                {
                    tile.Terrain = h > 0.66f ? TerrainKind.Hill : moist > 0.56f ? TerrainKind.Meadow : TerrainKind.Grass;
                    tile.Height = 0.15f + Math.Max(0, h - 0.55f) * 2.2f;
                }
                var m = map[Mirror(c, n)];
                m.Terrain = tile.Terrain; m.Height = tile.Height;
            }

            foreach (var s in starts) Flatten(map, new Cell(s.X + 1, s.Y + 1), 5);

            // Hafenbuchten
            for (int i = 0; i < 2; i++)
            {
                var hb = harbors[i];
                for (int y = hb.Y - 2; y <= hb.Y + 3; y++)
                for (int x = hb.X - 2; x <= hb.X + 3; x++)
                {
                    var c = new Cell(x, y);
                    if (!map.InBounds(c)) continue;
                    bool seaward = i == 0 ? x < hb.X : x > hb.X + 1;
                    map[c].Terrain = seaward ? TerrainKind.Water : TerrainKind.Sand;
                    map[c].Height = seaward ? 0f : 0.1f;
                }
            }

            // Wälder und Felsen
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                if (y * n + x > n * n / 2) continue;
                var c = new Cell(x, y);
                float forest = Noise(ox + 200 + x * 0.16f, oy + 100 + y * 0.16f);
                float stony = Noise(ox + 400 + x * 0.2f, oy + 300 + y * 0.2f);
                NodeKind? kind = null;
                if (forest > 0.62f && rng.Chance(0.75f)) kind = NodeKind.Tree;
                else if (stony > 0.73f && rng.Chance(0.6f)) kind = NodeKind.Rock;
                else if (rng.Chance(0.015f)) kind = NodeKind.Tree;
                if (kind == null) continue;
                PlacePair(map, rng, kind.Value, c, n, starts, harbors);
            }

            // Jedes Volk bekommt sicher Wald, Steine und einen Teich in Reichweite.
            var home = starts[0];
            Pond(map, new Cell(home.X + 7, home.Y - 2), n);
            for (int i = 0; i < 26; i++)
                PlacePair(map, rng, NodeKind.Tree, new Cell(home.X - 6 + rng.Range(0, 4), home.Y + rng.Range(-3, 6)), n, starts, harbors);
            for (int i = 0; i < 9; i++)
                PlacePair(map, rng, NodeKind.Rock, new Cell(home.X + rng.Range(-1, 3), home.Y + 7 + rng.Range(0, 3)), n, starts, harbors);

            return new GeneratedMap { Map = map, Starts = starts, Harbors = harbors };
        }

        private static Cell Mirror(Cell c, int n) => new Cell(n - 1 - c.X, n - 1 - c.Y);

        private static void Pond(GameMap map, Cell center, int n)
        {
            for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
            {
                var c = new Cell(center.X + dx, center.Y + dy);
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (!map.InBounds(c) || d > 3.2f) continue;
                foreach (var cell in new[] { c, Mirror(c, n) })
                {
                    var t = map[cell];
                    if (t.Node != null) map.RemoveNode(t.Node);
                    t.Terrain = d < 2.2f ? TerrainKind.Water : TerrainKind.Sand;
                    t.Height = d < 2.2f ? 0f : 0.08f;
                }
            }
        }

        private static void Flatten(GameMap map, Cell center, int radius)
        {
            for (int dy = -radius; dy <= radius; dy++)
            for (int dx = -radius; dx <= radius; dx++)
            {
                var c = new Cell(center.X + dx, center.Y + dy);
                if (!map.InBounds(c) || dx * dx + dy * dy > radius * radius) continue;
                map[c].Terrain = TerrainKind.Grass;
                map[c].Height = 0.15f;
            }
        }

        private static void PlacePair(GameMap map, Rng rng, NodeKind kind, Cell c, int n, Cell[] starts, Cell[] harbors)
        {
            float variant = rng.Value();
            foreach (var cell in new[] { c, Mirror(c, n) })
            {
                if (!map.InBounds(cell)) continue;
                var t = map[cell];
                if (t.Node != null || t.Terrain == TerrainKind.Water || t.Terrain == TerrainKind.Sand) continue;
                if (Near(cell, starts, 5) || Near(cell, harbors, 4)) continue;
                map.AddNode(kind, cell, kind == NodeKind.Tree ? 4 : 30, variant);
            }
        }

        private static bool Near(Cell c, Cell[] points, int radius)
        {
            foreach (var p in points)
                if (Math.Abs(c.X - (p.X + 1)) <= radius && Math.Abs(c.Y - (p.Y + 1)) <= radius) return true;
            return false;
        }

        // Wertrauschen mit zwei Oktaven
        private static float Noise(float x, float y) => Value(x, y) * 0.7f + Value(x * 2.3f + 19, y * 2.3f + 7) * 0.3f;

        private static float Value(float x, float y)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(xi, yi), b = Hash(xi + 1, yi), c = Hash(xi, yi + 1), d = Hash(xi + 1, yi + 1);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
            }
        }
    }
}
