using System;

namespace Errlings.Sim
{
    /// <summary>Punkt/Richtung auf der Karte in Feld-Einheiten (x = Ost, y = Nord).</summary>
    public readonly struct Vec2
    {
        public readonly float X, Y;
        public Vec2(float x, float y) { X = x; Y = y; }
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Y + b.Y);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Y - b.Y);
        public static Vec2 operator *(Vec2 a, float f) => new Vec2(a.X * f, a.Y * f);
        public float Length => (float)Math.Sqrt(X * X + Y * Y);
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;
        public Cell ToCell() => new Cell((int)Math.Floor(X), (int)Math.Floor(Y));
        public override string ToString() => $"({X:0.0}|{Y:0.0})";
    }

    /// <summary>Ganzzahlige Feldkoordinate.</summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X, Y;
        public Cell(int x, int y) { X = x; Y = y; }
        public Vec2 Center => new Vec2(X + 0.5f, Y + 0.5f);
        public bool Equals(Cell o) => X == o.X && Y == o.Y;
        public override bool Equals(object o) => o is Cell c && Equals(c);
        public override int GetHashCode() => X * 4096 + Y;
        public override string ToString() => $"[{X},{Y}]";
    }
}
