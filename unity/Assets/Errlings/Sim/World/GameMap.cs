using System;
using System.Collections.Generic;

namespace Errlings.Sim
{
    public enum TerrainKind { Water, Sand, Grass, Meadow, Hill }
    public enum NodeKind { Tree, Rock }
    public enum MapSize { Klein, Mittel, Gross }

    /// <summary>Abbaubares Naturobjekt (Baum oder Felsen) auf einem Feld.</summary>
    public sealed class ResourceNode
    {
        public readonly int Id;
        public readonly NodeKind Kind;
        public readonly Cell Cell;
        public int Amount;
        /// <summary>0..1; Bäume wachsen nach, erst ab 1 kann gefällt werden.</summary>
        public float Growth = 1f;
        public readonly float Variant;
        public ResourceNode(int id, NodeKind kind, Cell cell, int amount, float variant)
        {
            Id = id; Kind = kind; Cell = cell; Amount = amount; Variant = variant;
        }
        public bool Usable => Amount > 0 && Growth >= 1f;
    }

    public sealed class Tile
    {
        public TerrainKind Terrain = TerrainKind.Grass;
        /// <summary>Geländehöhe (nur Darstellung), Wasser liegt bei 0.</summary>
        public float Height;
        public ResourceNode Node;
        public Building Building;
    }

    public sealed class GameMap
    {
        public readonly int Width, Height;
        private readonly Tile[] _tiles;
        public readonly List<ResourceNode> Nodes = new List<ResourceNode>();
        private int _nextNodeId = 1;

        public GameMap(int width, int height)
        {
            Width = width; Height = height;
            _tiles = new Tile[width * height];
            for (int i = 0; i < _tiles.Length; i++) _tiles[i] = new Tile();
        }

        public bool InBounds(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;
        public Tile this[Cell c] => _tiles[c.Y * Width + c.X];
        public Tile this[int x, int y] => _tiles[y * Width + x];

        /// <summary>Errlinge laufen durch Wald und über Felder, nicht durch Wasser, Felsen oder Häuser.</summary>
        public bool IsWalkable(Cell c)
        {
            if (!InBounds(c)) return false;
            var t = this[c];
            if (t.Terrain == TerrainKind.Water) return false;
            if (t.Node != null && t.Node.Kind == NodeKind.Rock) return false;
            return t.Building == null || t.Building.Type.Walkable;
        }

        public ResourceNode AddNode(NodeKind kind, Cell c, int amount, float variant)
        {
            var node = new ResourceNode(_nextNodeId++, kind, c, amount, variant);
            this[c].Node = node;
            Nodes.Add(node);
            return node;
        }

        public void RemoveNode(ResourceNode node)
        {
            this[node.Cell].Node = null;
            Nodes.Remove(node);
        }

        public ResourceNode NearestNode(NodeKind kind, Vec2 from, float radius)
        {
            ResourceNode best = null;
            float bestDist = radius;
            foreach (var n in Nodes)
            {
                if (n.Kind != kind || !n.Usable) continue;
                float d = Vec2.Distance(from, n.Cell.Center);
                if (d < bestDist) { bestDist = d; best = n; }
            }
            return best;
        }

        /// <summary>Nächstes Feld, das die Bedingung erfüllt (ringförmige Suche).</summary>
        public Cell? FindNear(Cell origin, int radius, Func<Cell, bool> predicate)
        {
            for (int r = 0; r <= radius; r++)
            {
                Cell? best = null;
                float bestDist = float.MaxValue;
                for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    var c = new Cell(origin.X + dx, origin.Y + dy);
                    if (!InBounds(c) || !predicate(c)) continue;
                    float d = dx * dx + dy * dy;
                    if (d < bestDist) { bestDist = d; best = c; }
                }
                if (best.HasValue) return best;
            }
            return null;
        }
    }
}
