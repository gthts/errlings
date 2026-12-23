using System.Collections.Generic;
using UnityEngine;

namespace Errlings.View
{
    public enum IconKind { Hand, Fist, Finger, Grab, Build, Rope, Lens, Cloud, Sleep, Alarm, Heart, Talk, Dream, Animal, Angry, Food, Dot, Ring, Card }

    /// <summary>
    /// Zeichnet Symbole zur Laufzeit: Formen werden als Abstandsfelder vereinigt, mit Tuscherand und
    /// Schraffur versehen. So braucht das Spiel keine Bilddateien.
    /// </summary>
    public static class Icons
    {
        private const int Size = 128;
        private static readonly Dictionary<IconKind, Texture2D> Cache = new Dictionary<IconKind, Texture2D>();

        private struct Shape
        {
            public Vector2 A, B;
            public float Radius;
            public Color Color;
        }

        public static Texture2D Get(IconKind kind)
        {
            if (!Cache.TryGetValue(kind, out var tex)) Cache[kind] = tex = Draw(kind);
            return tex;
        }

        // Koordinaten 0..100, Ursprung unten links
        private static List<Shape> Shapes(IconKind kind)
        {
            var list = new List<Shape>();
            void Cap(float ax, float ay, float bx, float by, float r, Color c) =>
                list.Add(new Shape { A = new Vector2(ax, ay), B = new Vector2(bx, by), Radius = r, Color = c });
            void Disc(float x, float y, float r, Color c) => Cap(x, y, x, y, r, c);
            var skin = Style.Skin; var w = Style.White;
            switch (kind)
            {
                case IconKind.Hand:
                    Cap(50, 34, 50, 42, 20, skin);
                    Cap(34, 46, 28, 74, 7, skin); Cap(45, 52, 43, 85, 7, skin);
                    Cap(56, 52, 58, 85, 7, skin); Cap(66, 46, 73, 74, 7, skin); Cap(32, 32, 16, 48, 7.5f, skin);
                    break;
                case IconKind.Grab:
                    Cap(48, 36, 54, 46, 21, skin);
                    Cap(36, 52, 36, 62, 8, skin); Cap(48, 56, 48, 68, 8, skin); Cap(60, 56, 60, 68, 8, skin);
                    Cap(71, 50, 72, 60, 8, skin); Cap(30, 36, 44, 32, 8, skin);
                    break;
                case IconKind.Finger:
                    Cap(52, 30, 52, 40, 19, skin); Cap(42, 46, 30, 86, 8, skin);
                    Cap(53, 52, 53, 58, 7.5f, skin); Cap(64, 50, 65, 55, 7.5f, skin); Cap(72, 42, 73, 47, 7, skin);
                    break;
                case IconKind.Fist:
                    Cap(40, 44, 60, 44, 22, skin);
                    Cap(32, 58, 32, 66, 9, skin); Cap(46, 62, 46, 70, 9, skin); Cap(60, 62, 60, 70, 9, skin);
                    Cap(72, 56, 72, 62, 8, skin); Cap(44, 14, 56, 14, 12, Style.Bad);
                    break;
                case IconKind.Build:
                    Cap(22, 24, 78, 24, 5, Style.Wood); Cap(24, 26, 24, 50, 5, Style.Wall); Cap(76, 26, 76, 50, 5, Style.Wall);
                    Cap(24, 30, 76, 30, 10, Style.Wall); Cap(24, 46, 76, 46, 8, Style.Wall);
                    Cap(14, 54, 50, 82, 7, Style.RoofRed); Cap(50, 82, 86, 54, 7, Style.RoofRed); Cap(34, 62, 66, 62, 9, Style.RoofRed);
                    Disc(50, 68, 9, Style.RoofRed);
                    break;
                case IconKind.Rope:
                    Cap(16, 24, 38, 56, 6, Style.Wood); Cap(38, 56, 62, 34, 6, Style.Wood); Cap(62, 34, 84, 72, 6, Style.Wood);
                    Disc(16, 24, 11, Style.RoofBlue); Disc(84, 74, 11, Style.RoofRed);
                    break;
                case IconKind.Lens:
                    Cap(58, 44, 84, 18, 8, Style.WoodDark); Disc(42, 60, 29, Style.Wood); Disc(42, 60, 20, Style.Water);
                    Disc(35, 68, 5, w);
                    break;
                case IconKind.Cloud:
                    var grey = new Color(0.62f, 0.62f, 0.72f);
                    Disc(36, 62, 18, grey); Disc(56, 68, 22, grey); Disc(72, 58, 16, grey); Cap(30, 56, 72, 54, 13, grey);
                    Cap(52, 42, 42, 28, 4, Style.Gold); Cap(42, 28, 54, 28, 4, Style.Gold); Cap(54, 28, 46, 10, 4, Style.Gold);
                    break;
                case IconKind.Sleep:
                    Cap(20, 50, 46, 50, 5, Style.RoofBlue); Cap(46, 50, 20, 20, 5, Style.RoofBlue); Cap(20, 20, 46, 20, 5, Style.RoofBlue);
                    Cap(56, 84, 76, 84, 4, Style.RoofBlue); Cap(76, 84, 56, 62, 4, Style.RoofBlue); Cap(56, 62, 76, 62, 4, Style.RoofBlue);
                    break;
                case IconKind.Alarm:
                    Cap(50, 84, 50, 44, 10, Style.Bad); Disc(50, 18, 11, Style.Bad);
                    break;
                case IconKind.Heart:
                    Disc(36, 62, 20, Style.Bad); Disc(64, 62, 20, Style.Bad); Cap(36, 52, 50, 30, 11, Style.Bad);
                    Cap(64, 52, 50, 30, 11, Style.Bad); Disc(50, 46, 16, Style.Bad);
                    break;
                case IconKind.Talk:
                    Cap(30, 62, 70, 62, 22, w); Cap(32, 46, 20, 18, 6, w);
                    Disc(32, 62, 5, Style.Ink); Disc(50, 62, 5, Style.Ink); Disc(68, 62, 5, Style.Ink);
                    break;
                case IconKind.Dream:
                    Disc(36, 62, 18, w); Disc(58, 68, 20, w); Disc(70, 54, 15, w); Cap(34, 54, 68, 52, 13, w);
                    Disc(34, 28, 8, w); Disc(20, 14, 5, w);
                    break;
                case IconKind.Animal:
                    Cap(30, 44, 60, 40, 14, w); Cap(60, 46, 68, 72, 6, w); Disc(70, 76, 10, w); Cap(74, 76, 94, 66, 3.5f, Style.Bad);
                    Cap(38, 32, 34, 10, 3, Style.Bad); Cap(52, 30, 56, 10, 3, Style.Bad); Cap(30, 46, 10, 58, 6, Style.Ink);
                    break;
                case IconKind.Angry:
                    Cap(22, 78, 44, 64, 7, Style.Bad); Cap(78, 78, 56, 64, 7, Style.Bad); Cap(22, 22, 44, 36, 7, Style.Bad);
                    Cap(78, 22, 56, 36, 7, Style.Bad);
                    break;
                case IconKind.Food:
                    Cap(34, 46, 66, 46, 22, Style.Bread); Cap(36, 54, 44, 66, 3, Style.Wall); Cap(52, 54, 60, 66, 3, Style.Wall);
                    break;
                case IconKind.Dot:
                    Disc(50, 50, 40, Style.White);
                    break;
                default:
                    Disc(50, 50, 45, Style.White);
                    break;
            }
            return list;
        }

        private static float Distance(Vector2 p, Shape s)
        {
            var ab = s.B - s.A;
            float t = ab.sqrMagnitude < 0.001f ? 0 : Mathf.Clamp01(Vector2.Dot(p - s.A, ab) / ab.sqrMagnitude);
            return (p - (s.A + ab * t)).magnitude - s.Radius;
        }

        private static Texture2D Draw(IconKind kind)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[Size * Size];
            var shapes = Shapes(kind);
            const float ink = 4.2f;
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) * (100f / Size);
                float wobble = (Mathf.PerlinNoise(p.x * 0.14f, p.y * 0.14f) - 0.5f) * 2.4f;
                var color = new Color(0, 0, 0, 0);
                if (kind == IconKind.Ring)
                {
                    float ring = Mathf.Abs((p - new Vector2(50, 50)).magnitude - 40 + wobble) - 4f;
                    color = new Color(Style.White.r, Style.White.g, Style.White.b, Mathf.Clamp01(-ring + 0.5f));
                }
                else if (kind == IconKind.Card)
                {
                    var q = new Vector2(Mathf.Abs(p.x - 50) - 40, Mathf.Abs(p.y - 50) - 40);
                    float d = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - 8 + wobble * 0.6f;
                    if (d < 0) color = d > -2.2f ? Style.Ink : Style.Paper;
                }
                else
                {
                    // spätere Formen liegen oben und bekommen ihren eigenen Rand
                    foreach (var s in shapes)
                    {
                        float d = Distance(p, s) + wobble * 0.5f;
                        if (d > ink * 0.5f) continue;
                        if (d > -ink * 0.5f)
                        {
                            if (color.a < 0.5f) color = Style.Ink;
                        }
                        else color = s.Color;
                    }
                    // Schattenschraffur unten rechts
                    if (color.a > 0 && color != Style.Ink && p.x - p.y > 12 && Mathf.Repeat((p.x + p.y) + wobble, 9f) < 2.2f)
                        color = Color.Lerp(color, Style.Ink, 0.22f);
                }
                pixels[y * Size + x] = color;
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
