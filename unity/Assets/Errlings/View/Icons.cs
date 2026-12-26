using System.Collections.Generic;
using UnityEngine;

namespace Errlings.View
{
    public enum IconKind { Hand, Fist, Finger, Grab, Build, Rope, Lens, Cloud, Sleep, Alarm, Heart, Talk, Dream, Animal, Angry, Food, Dot, Ring, Card,
        Log, Plank, Stone, Grain, Bread, Fish, Smoked, Gold, Person, Idle, StickPan, StickTurn, Store, Missing, DialDay, DialNight, Sun, Moon, Flag, Mud, MudFast, FoeFlag, NoStop, PlayerOne, PlayerTwo, Pointer, Check, Hold, Raider, RaiderBlue, Signpost, Island }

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
            // Kopf eines Errlings mit grünem Schopf, für Zählungen
            void Head(float x, float y)
            {
                Cap(x, y + 22, x, y + 42, 8, Style.Hair); Cap(x - 10, y + 20, x - 22, y + 34, 7, Style.Hair);
                Cap(x + 10, y + 20, x + 22, y + 34, 7, Style.Hair);
                Disc(x, y, 27, skin); Disc(x - 10, y + 2, 5.5f, Style.Ink); Disc(x + 10, y + 2, 5.5f, Style.Ink);
                Disc(x, y - 11, 5.5f, Style.Bad);
            }
            switch (kind)
            {
                case IconKind.Log:
                    Cap(28, 36, 62, 56, 21, Style.Trunk); Disc(66, 58, 21, Style.Wood); Disc(66, 58, 9, Style.WoodDark);
                    break;
                case IconKind.Plank:
                    Cap(17, 24, 75, 40, 10, Style.Wood); Cap(25, 46, 83, 62, 10, Style.Wall); Cap(17, 68, 75, 84, 10, Style.Wood);
                    break;
                case IconKind.Stone:
                    Cap(22, 28, 44, 28, 14, Style.Rock); Cap(30, 34, 40, 50, 13, Style.Rock);
                    Cap(58, 28, 80, 28, 14, Style.Stone); Cap(66, 34, 74, 46, 11, Style.Stone);
                    Cap(48, 50, 56, 72, 15, Style.Stone); Cap(40, 58, 54, 60, 11, Style.Rock);
                    break;
                case IconKind.Grain:
                    Cap(50, 12, 50, 62, 5, Style.Trunk);
                    Cap(32, 40, 44, 50, 9, Style.Grain); Cap(68, 40, 56, 50, 9, Style.Grain);
                    Cap(30, 60, 43, 70, 9, Style.Grain); Cap(70, 60, 57, 70, 9, Style.Grain);
                    Cap(50, 72, 50, 86, 10, Style.Grain);
                    break;
                case IconKind.Bread:
                    Cap(34, 48, 66, 48, 27, Style.Bread);
                    Cap(34, 56, 42, 70, 6, Style.Wall); Cap(50, 56, 58, 70, 6, Style.Wall); Cap(66, 54, 72, 64, 6, Style.Wall);
                    break;
                case IconKind.Fish:
                    Cap(68, 50, 86, 70, 9, Style.Fish); Cap(68, 50, 86, 30, 9, Style.Fish);
                    Cap(34, 50, 56, 50, 22, Style.Fish); Disc(30, 55, 6, Style.Ink);
                    break;
                case IconKind.Smoked:
                    Cap(68, 36, 86, 54, 9, Style.Bread); Cap(68, 36, 86, 18, 9, Style.Bread);
                    Cap(34, 36, 56, 36, 21, Style.Bread); Disc(30, 41, 6, Style.Ink);
                    Cap(36, 68, 46, 78, 6, Style.Stone); Cap(46, 78, 38, 90, 6, Style.Stone);
                    Cap(60, 68, 70, 78, 6, Style.Stone); Cap(70, 78, 62, 90, 6, Style.Stone);
                    break;
                case IconKind.Gold:
                    Disc(50, 50, 36, Style.Gold); Disc(50, 50, 23, Style.Grain); Cap(50, 40, 50, 60, 7, Style.Gold);
                    break;
                case IconKind.Person:
                    Head(50, 34);
                    break;
                case IconKind.StickPan: // Stick-Modus Verschieben: vier Pfeile
                    Disc(50, 50, 48, Style.Ink); Disc(50, 50, 43, Style.White);
                    Cap(50, 20, 50, 80, 4.5f, Style.Ink); Cap(20, 50, 80, 50, 4.5f, Style.Ink);
                    foreach (var (x, y, dx, dy) in new[] { (50, 84, 0, 1), (50, 16, 0, -1), (84, 50, 1, 0), (16, 50, -1, 0) })
                    {
                        Cap(x, y, x - dx * 11 + dy * 11, y - dy * 11 + dx * 11, 4.5f, Style.Ink);
                        Cap(x, y, x - dx * 11 - dy * 11, y - dy * 11 - dx * 11, 4.5f, Style.Ink);
                    }
                    Disc(50, 50, 10, Style.RoofBlue);
                    break;
                case IconKind.StickTurn: // Drehen und Zoomen: Kreispfeil um eine Lupe mit Plus
                    Disc(50, 50, 48, Style.Ink); Disc(50, 50, 43, Style.White);
                    for (int a = 20; a < 300; a += 20)
                    {
                        float a0 = a * Mathf.Deg2Rad, a1 = (a + 20) * Mathf.Deg2Rad;
                        Cap(50 + 32 * Mathf.Cos(a0), 50 + 32 * Mathf.Sin(a0), 50 + 32 * Mathf.Cos(a1), 50 + 32 * Mathf.Sin(a1), 4.5f, Style.Ink);
                    }
                    Cap(66, 22, 53, 27, 4.5f, Style.Ink); Cap(66, 22, 68, 36, 4.5f, Style.Ink);
                    Disc(47, 53, 16, Style.RoofBlue); Cap(57, 43, 65, 35, 5, Style.Ink);
                    Cap(40, 53, 54, 53, 3, Style.White); Cap(47, 46, 47, 60, 3, Style.White);
                    break;
                case IconKind.Hold: // Trigger halten: die Wand, darunter ein Ladebalken
                {
                    // Die Wand liegt schräg, Spitze nach rechts oben; Maße entlang ihrer Achse.
                    const float cos = 0.848f, sin = 0.530f, scale = 0.85f;
                    void Part(float ax, float ay, float bx, float by, float r, Color c)
                    {
                        Vector2 At(float x, float y) => new Vector2(50 + ((x - 7) * cos - y * sin) * scale, 62 + ((x - 7) * sin + y * cos) * scale);
                        Vector2 a = At(ax, ay), b = At(bx, by);
                        Cap(a.x, a.y, b.x, b.y, r * scale, c);
                    }
                    var body = new Color(0.89f, 0.89f, 0.93f);
                    var trigger = new Color(0.93f, 0.48f, 0.36f);
                    var dark = new Color(0.23f, 0.19f, 0.22f);
                    Part(34, 0, 66, 0, 4.5f, Style.Ink);                 // Spitze
                    Part(8, -16, 14, -25, 8, trigger);                   // Trigger unten
                    Part(-41, 0, 19, 0, 16, body);
                    Part(-2, 0, 19, 0, 10.5f, dark);
                    Part(14, 0, 14, 0, 8, Style.Gold);                   // Stick
                    foreach (var (x, y) in new[] { (-41, 0), (-25, 0), (-33, 7), (-33, -7) }) Part(x, y, x, y, 4.5f, dark);
                    Cap(18, 14, 82, 14, 10, Style.White);
                    Cap(19, 14, 55, 14, 6, trigger);
                    break;
                }
                case IconKind.Check: // erledigt
                    var done = new Color(0.33f, 0.68f, 0.36f);
                    Cap(18, 52, 40, 28, 13, done); Cap(40, 28, 84, 76, 13, done);
                    break;
                case IconKind.Pointer: // Pfeil nach oben: dort passiert etwas
                    Cap(50, 12, 50, 52, 12, Style.Bad); Cap(50, 84, 22, 52, 11, Style.Bad);
                    Cap(50, 84, 78, 52, 11, Style.Bad); Cap(50, 70, 50, 50, 14, Style.Bad);
                    break;
                case IconKind.NoStop: // Halteverbot: erst lesen
                    Disc(50, 50, 48, Style.Ink); Disc(50, 50, 44, Style.Bad); Disc(50, 50, 33, Style.RoofBlue);
                    Cap(26, 26, 74, 74, 6, Style.Bad); Cap(26, 74, 74, 26, 6, Style.Bad);
                    break;
                case IconKind.PlayerOne: // Brustbild mit einem bzw. zwei Punkten
                    Cap(32, 24, 68, 24, 20, Style.RoofBlue); Disc(50, 66, 22, Style.RoofBlue);
                    Disc(50, 24, 8, Style.White);
                    break;
                case IconKind.PlayerTwo:
                    Cap(32, 24, 68, 24, 20, Style.Gold); Disc(50, 66, 22, Style.Gold);
                    Disc(38, 24, 7, Style.Ink); Disc(62, 24, 7, Style.Ink);
                    break;
                case IconKind.Signpost: // Wegweiser: hier geht es zum Tutorial
                    Cap(50, 8, 50, 84, 6, Style.WoodDark);
                    Cap(30, 72, 68, 72, 11, Style.Gold); Cap(68, 72, 80, 72, 6, Style.Gold); Cap(80, 72, 89, 72, 2, Style.Gold);
                    Cap(70, 46, 32, 46, 11, Style.LeafLight); Cap(32, 46, 20, 46, 6, Style.LeafLight); Cap(20, 46, 11, 46, 2, Style.LeafLight);
                    break;
                case IconKind.Island: // Insel mit roter Fahne: ein Einmal-Spiel
                    Cap(20, 18, 80, 18, 14, Style.Water);
                    Cap(34, 27, 66, 27, 13, Style.Grass); Cap(44, 34, 56, 34, 11, Style.Grass);
                    Cap(48, 34, 48, 90, 3.5f, Style.WoodDark);
                    Cap(55, 82, 76, 76, 6, Style.Bad); Cap(55, 72, 66, 74, 6, Style.Bad);
                    break;
                case IconKind.Store: // Kiste: Lagerplatz
                    Cap(30, 30, 70, 30, 14, Style.WoodDark); Cap(30, 66, 70, 66, 14, Style.WoodDark);
                    Cap(30, 48, 70, 48, 20, Style.Wood);
                    Cap(28, 30, 72, 66, 5, Style.WoodDark); Cap(28, 66, 72, 30, 5, Style.WoodDark);
                    break;
                case IconKind.Missing: // rotes X: hier fehlt ein Arbeiter
                    Cap(24, 24, 76, 76, 15, Style.Ink); Cap(24, 76, 76, 24, 15, Style.Ink);
                    Cap(24, 24, 76, 76, 10, Style.Bad); Cap(24, 76, 76, 24, 10, Style.Bad);
                    break;
                case IconKind.DialDay: // Tagesuhr: Himmel mit Wiese, darauf wandert die Sonne
                    Disc(50, 50, 48, Style.Ink); Disc(50, 50, 43, Style.Water);
                    Cap(24, 24, 76, 24, 11, Style.Grass);
                    break;
                case IconKind.DialNight:
                    Disc(50, 50, 48, Style.Ink); Disc(50, 50, 43, new Color(0.34f, 0.36f, 0.58f));
                    Disc(26, 66, 3, w); Disc(68, 74, 3, w); Disc(52, 56, 2.5f, w);
                    Cap(24, 24, 76, 24, 11, Style.Pine);
                    break;
                case IconKind.Sun:
                    for (int a = 0; a < 360; a += 45)
                    {
                        float dx = Mathf.Cos(a * Mathf.Deg2Rad), dy = Mathf.Sin(a * Mathf.Deg2Rad);
                        Cap(50 + dx * 32, 50 + dy * 32, 50 + dx * 42, 50 + dy * 42, 5, Style.Gold);
                    }
                    Disc(50, 50, 24, Style.Gold);
                    break;
                case IconKind.Moon: // Sichel aus kurzen Bögen
                    for (int a = 100; a <= 260; a += 20)
                        Disc(62 + Mathf.Cos(a * Mathf.Deg2Rad) * 28, 50 + Mathf.Sin(a * Mathf.Deg2Rad) * 28,
                            15 - Mathf.Abs(a - 180) * 0.11f, Style.Paper);
                    break;
                case IconKind.Flag: // Raufmarke: eigene Fahne grün, die des Gegners rot
                case IconKind.FoeFlag:
                    var cloth = kind == IconKind.Flag ? Style.Hex(0x3F9E55) : Style.Bad;
                    Cap(26, 10, 26, 88, 5, Style.WoodDark);
                    Cap(36, 74, 70, 68, 13, cloth); Cap(36, 62, 62, 64, 9, cloth);
                    Disc(26, 90, 7, Style.Gold);
                    break;
                case IconKind.Mud: // Wurftempo der Turmwache: eine Matschkugel ...
                    Disc(62, 50, 20, Style.Trunk); Disc(68, 57, 6, Style.Wood);
                    Cap(14, 50, 30, 50, 4, Style.Ink);
                    break;
                case IconKind.MudFast: // ... oder, beim Raufbold, gleich zwei mit Schwung
                    Disc(66, 68, 17, Style.Trunk); Disc(70, 74, 5, Style.Wood);
                    Disc(70, 30, 17, Style.Trunk); Disc(74, 36, 5, Style.Wood);
                    Cap(12, 72, 38, 70, 5, Style.Ink); Cap(20, 52, 44, 50, 5, Style.Ink); Cap(12, 30, 40, 30, 5, Style.Ink);
                    break;
                case IconKind.Idle: // Errling mit Fragezeichen: hat nichts zu tun
                    Head(34, 32);
                    Cap(66, 82, 78, 88, 6, Style.RoofBlue); Cap(78, 88, 87, 77, 6, Style.RoofBlue);
                    Cap(87, 77, 76, 64, 6, Style.RoofBlue); Disc(75, 48, 7, Style.RoofBlue);
                    break;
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
                case IconKind.Raider: // gekreuzte Schwerter über allen, die zum Raufen unterwegs sind
                case IconKind.RaiderBlue:
                    var blade = kind == IconKind.Raider ? Style.Bad : Style.Hex(0x3F6FC4);
                    foreach (var side in new[] { -1f, 1f })
                    {
                        float X(float x) => 50 + side * x;
                        Cap(X(-16), 38, X(28), 82, 5.5f, blade); // Klinge
                        Cap(X(28), 82, X(36), 90, 2.5f, blade); // Spitze
                        Cap(X(-30), 50, X(-4), 24, 6, Style.Gold); // Parierstange
                        Cap(X(-17), 37, X(-32), 22, 4.5f, Style.WoodDark); // Griff
                        Disc(X(-35), 19, 8, Style.Gold); // Knauf
                    }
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
                    Cap(38, 30, 62, 30, 19, Style.RoofRed); Cap(19, 48, 81, 48, 9, Style.Wall);
                    Cap(36, 66, 44, 76, 5.5f, Style.Stone); Cap(44, 76, 37, 88, 5.5f, Style.Stone);
                    Cap(58, 66, 66, 76, 5.5f, Style.Stone); Cap(66, 76, 59, 88, 5.5f, Style.Stone);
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
