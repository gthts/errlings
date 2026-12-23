using System;
using System.Collections.Generic;

namespace Errlings.Sim
{
    /// <summary>A* über das Feldraster (8 Richtungen). Ziel darf selbst unbegehbar sein (Haus, Fels).</summary>
    public sealed class Pathfinder
    {
        private readonly GameMap _map;
        private readonly float[] _cost;
        private readonly int[] _from;
        private readonly int[] _stamp;
        private readonly bool[] _closed;
        private int _run;
        private readonly List<(float f, int i)> _heap = new List<(float, int)>();

        public Pathfinder(GameMap map)
        {
            _map = map;
            int n = map.Width * map.Height;
            _cost = new float[n]; _from = new int[n]; _stamp = new int[n]; _closed = new bool[n];
        }

        /// <summary>Wegpunkte von start nach goal oder null, wenn nicht erreichbar.</summary>
        public List<Vec2> Find(Vec2 start, Vec2 goal)
        {
            var s = start.ToCell();
            var g = goal.ToCell();
            if (!_map.InBounds(s) || !_map.InBounds(g)) return null;
            _run++;
            _heap.Clear();
            int w = _map.Width;
            int si = s.Y * w + s.X, gi = g.Y * w + g.X;
            Touch(si); _cost[si] = 0; _from[si] = -1;
            Push(0, si);
            while (_heap.Count > 0)
            {
                int i = Pop();
                if (i == gi) return Reconstruct(i, goal);
                if (_closed[i]) continue;
                _closed[i] = true;
                int cx = i % w, cy = i / w;
                for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    var c = new Cell(cx + dx, cy + dy);
                    if (!_map.InBounds(c)) continue;
                    int ni = c.Y * w + c.X;
                    if (ni != gi && !_map.IsWalkable(c)) continue;
                    // Keine Ecken schneiden.
                    if (dx != 0 && dy != 0 && ni != gi &&
                        (!_map.IsWalkable(new Cell(cx + dx, cy)) || !_map.IsWalkable(new Cell(cx, cy + dy)))) continue;
                    Touch(ni);
                    float step = (dx != 0 && dy != 0) ? 1.414f : 1f;
                    if (_map[c].Node != null) step *= 1.6f;
                    float nc = _cost[i] + step;
                    if (nc >= _cost[ni]) continue;
                    _cost[ni] = nc; _from[ni] = i; _closed[ni] = false;
                    float h = Math.Max(Math.Abs(c.X - g.X), Math.Abs(c.Y - g.Y));
                    Push(nc + h, ni);
                }
            }
            return null;
        }

        private void Touch(int i)
        {
            if (_stamp[i] == _run) return;
            _stamp[i] = _run; _cost[i] = float.MaxValue; _closed[i] = false;
        }

        private List<Vec2> Reconstruct(int i, Vec2 goal)
        {
            var path = new List<Vec2>();
            while (_from[i] >= 0)
            {
                path.Add(new Cell(i % _map.Width, i / _map.Width).Center);
                i = _from[i];
            }
            path.Reverse();
            if (path.Count > 0) path[path.Count - 1] = goal; else path.Add(goal);
            return path;
        }

        private void Push(float f, int i)
        {
            _heap.Add((f, i));
            int c = _heap.Count - 1;
            while (c > 0)
            {
                int p = (c - 1) / 2;
                if (_heap[p].f <= _heap[c].f) break;
                (_heap[p], _heap[c]) = (_heap[c], _heap[p]);
                c = p;
            }
        }

        private int Pop()
        {
            int result = _heap[0].i;
            _heap[0] = _heap[_heap.Count - 1];
            _heap.RemoveAt(_heap.Count - 1);
            int p = 0;
            while (true)
            {
                int c = p * 2 + 1;
                if (c >= _heap.Count) break;
                if (c + 1 < _heap.Count && _heap[c + 1].f < _heap[c].f) c++;
                if (_heap[p].f <= _heap[c].f) break;
                (_heap[p], _heap[c]) = (_heap[c], _heap[p]);
                p = c;
            }
            return result;
        }
    }
}
