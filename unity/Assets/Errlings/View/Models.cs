using System.Collections.Generic;
using Errlings.Sim;
using UnityEngine;

namespace Errlings.View
{
    /// <summary>Alle Modelle als Code. Netze werden je Art einmal gebaut und geteilt.</summary>
    public static class Models
    {
        private static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        private static Mesh Get(string key, System.Action<MeshBuilder> build)
        {
            if (Cache.TryGetValue(key, out var m)) return m;
            var b = new MeshBuilder();
            build(b);
            return Cache[key] = b.Build(key);
        }

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Mesh Tree(int variant) => Get("tree" + variant, b =>
        {
            // krummer Stamm mit Wurzeln
            b.Cylinder(V(0, 0, 0), 0.1f, 0.065f, 0.22f, Style.Trunk, 7, Quaternion.Euler(0, 0, 5));
            b.Cylinder(V(-0.02f, 0.21f, 0), 0.066f, 0.05f, 0.24f, Style.Trunk, 7, Quaternion.Euler(0, 0, -6));
            for (int i = 0; i < 3; i++)
                b.Tuft(V(0, 0.07f, 0), 0.045f, 0.16f, Quaternion.Euler(0, i * 120 + 30, 0) * Quaternion.Euler(105, 0, 0), V(0, 0, 0), Style.Trunk);
            if (variant == 0) // runde Laubkrone aus Büscheln
            {
                b.Blob(V(0, 0.68f, 0), V(0.3f, 0.27f, 0.3f), Style.Leaf, 9, 6, 0.1f);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 1.257f;
                    b.Blob(V(Mathf.Cos(a) * 0.23f, 0.62f + (i % 2) * 0.13f, Mathf.Sin(a) * 0.23f), V(0.19f, 0.17f, 0.19f),
                        i % 2 == 0 ? Style.Leaf : Style.LeafLight, 7, 5, 0.12f);
                }
                b.Blob(V(0.03f, 0.93f, 0), V(0.2f, 0.17f, 0.2f), Style.LeafLight, 8, 5, 0.12f);
                for (int i = 0; i < 3; i++)
                    b.Blob(V(Mathf.Cos(i * 2.4f) * 0.33f, 0.68f + i * 0.09f, Mathf.Sin(i * 2.4f) * 0.33f), V(0.035f, 0.035f, 0.035f), Style.Bad, 6, 4);
            }
            else if (variant == 1) // Tanne mit welligen Säumen
            {
                b.Skirt(V(0, 0.28f, 0), 0.42f, 0.46f, Style.Pine, 9);
                b.Skirt(V(0, 0.53f, 0), 0.33f, 0.42f, Style.Pine * 1.07f, 8);
                b.Skirt(V(0, 0.77f, 0), 0.23f, 0.4f, Style.Pine * 1.13f, 7);
                b.Blob(V(0, 1.18f, 0), V(0.04f, 0.045f, 0.04f), Style.LeafLight, 6, 4);
            }
            else // schlanke Birke
            {
                b.Blob(V(0, 0.72f, 0), V(0.26f, 0.34f, 0.26f), Style.LeafLight, 10, 7, 0.14f);
                b.Blob(V(0.04f, 1.03f, -0.02f), V(0.17f, 0.21f, 0.17f), Style.LeafLight, 8, 6, 0.14f);
                b.Blob(V(-0.16f, 0.55f, 0.05f), V(0.16f, 0.15f, 0.16f), Style.Leaf, 7, 5, 0.12f);
            }
        });

        public static Mesh Stump => Get("stump", b => b.Cylinder(V(0, 0, 0), 0.12f, 0.09f, 0.13f, Style.Trunk, 9)
            .Cylinder(V(0, 0.13f, 0), 0.07f, 0.07f, 0.01f, Style.Wood, 9)
            .Cylinder(V(0, 0.14f, 0), 0.035f, 0.035f, 0.005f, Style.WoodDark, 9)
            .Blob(V(0.09f, 0.2f, 0), V(0.07f, 0.09f, 0.07f), Style.LeafLight, 6, 4));

        public static Mesh Rock(int variant) => Get("rock" + variant, b =>
        {
            b.Blob(V(0, 0.16f, 0), V(0.4f, 0.32f, 0.35f), Style.Rock, 9, 6, 0.18f);
            b.Blob(V(variant == 0 ? 0.25f : -0.22f, 0.09f, 0.2f), V(0.22f, 0.18f, 0.2f), Style.Stone, 8, 5, 0.18f);
            b.Blob(V(variant == 1 ? 0.3f : -0.3f, 0.04f, -0.18f), V(0.11f, 0.08f, 0.1f), Style.Stone, 6, 4, 0.2f);
            if (variant == 2) b.Blob(V(0.05f, 0.42f, -0.05f), V(0.2f, 0.19f, 0.2f), Style.Rock, 8, 5, 0.2f);
            // Moos und ein Halm
            b.Blob(V(-0.08f, 0.43f, 0.03f), V(0.14f, 0.045f, 0.12f), Style.LeafLight, 7, 4, 0.25f);
            b.Tuft(V(-0.34f, 0, 0.16f), 0.025f, 0.2f, Quaternion.Euler(0, 0, 18), V(0, 0, 45), Style.Leaf);
        });

        // ---- Errling ------------------------------------------------------------

        public static Mesh ErrlingBody(int faction, bool fighter, bool asleep = false) => Get("body" + faction + fighter + asleep, b =>
        {
            b.Blob(V(0, 0.19f, 0), V(0.14f, 0.15f, 0.12f), Style.Faction[faction], 10, 6);   // Kittel
            b.Blob(V(0, 0.41f, 0), V(0.165f, 0.15f, 0.15f), Style.Skin, 12, 8);              // Kopf
            foreach (float s in new[] { -1f, 1f })
            {
                if (asleep) // geschlossene Lider
                    b.Blob(V(0.062f * s, 0.425f, 0.148f), V(0.038f, 0.008f, 0.012f), Style.Ink, 8, 4);
                else
                {
                    b.Blob(V(0.062f * s, 0.43f, 0.13f), V(0.04f, 0.048f, 0.026f), Style.White, 8, 6);
                    b.Blob(V(0.058f * s, 0.425f, 0.155f), V(0.02f, 0.027f, 0.012f), Style.Ink, 6, 4);
                }
                b.Blob(V(0.1f * s, 0.375f, 0.118f), V(0.028f, 0.017f, 0.012f), Style.Bad, 6, 4);  // Bäckchen
                b.Blob(V(0.16f * s, 0.42f, 0f), V(0.03f, 0.05f, 0.035f), Style.Skin, 6, 4);       // Ohren
            }
            b.Blob(V(0, 0.385f, 0.15f), V(0.026f, 0.022f, 0.022f), Style.Skin, 6, 4);             // Nase
            b.Cylinder(V(0, 0.285f, 0), 0.115f, 0.1f, 0.045f, Style.Faction[faction] * 0.85f, 10);
            if (fighter) // Kochtopf als Helm
                b.Cylinder(V(0, 0.51f, -0.02f), 0.13f, 0.11f, 0.08f, Style.Stone, 10).Box(V(0.16f, 0.55f, -0.02f), V(0.1f, 0.025f, 0.03f), Style.Stone);
        });

        public static Mesh Hair(bool sad) => Get(sad ? "hairSad" : "hair", b =>
        {
            var c = sad ? Style.HairSad : Style.Hair;
            b.Blob(V(0, 0.015f, -0.02f), V(0.13f, 0.06f, 0.12f), c, 9, 4);
            for (int i = -2; i <= 2; i++)
                b.Tuft(V(i * 0.035f, 0.03f, -0.02f), 0.042f, 0.2f - Mathf.Abs(i) * 0.03f,
                    Quaternion.Euler(i % 2 * 14f - 8f, 0, -i * 24f), V(sad ? 90 : -18, 0, -i * (sad ? 45 : 16)), c);
            b.Tuft(V(0, 0.02f, -0.07f), 0.035f, 0.12f, Quaternion.Euler(-40, 0, 0), V(-40, 0, 0), c);
        });

        public static Mesh Foot => Get("foot", b => b.Blob(V(0, 0.03f, 0.02f), V(0.05f, 0.033f, 0.075f), Style.WoodDark, 8, 4));

        public static Mesh Arm => Get("arm", b => b.Cylinder(V(0, -0.11f, 0), 0.028f, 0.035f, 0.11f, Style.Skin, 6)
            .Blob(V(0, -0.12f, 0), V(0.036f, 0.036f, 0.036f), Style.Skin, 6, 4));

        public static Mesh Tool(JobKind job) => Get("tool" + job, b =>
        {
            switch (job)
            {
                case JobKind.Lumber:
                    b.Box(V(0, 0.06f, 0), V(0.025f, 0.24f, 0.025f), Style.Wood).Box(V(0, 0.17f, 0.05f), V(0.03f, 0.09f, 0.09f), Style.Stone);
                    break;
                case JobKind.Mine:
                    b.Box(V(0, 0.06f, 0), V(0.025f, 0.24f, 0.025f), Style.Wood).Box(V(0, 0.17f, 0), V(0.03f, 0.035f, 0.21f), Style.Rock);
                    break;
                case JobKind.Build:
                    b.Box(V(0, 0.04f, 0), V(0.025f, 0.18f, 0.025f), Style.Wood).Box(V(0, 0.13f, 0), V(0.05f, 0.05f, 0.11f), Style.WoodDark);
                    break;
                case JobKind.Fish: // geschulterte Rute mit Rolle
                    b.Cylinder(V(0, -0.02f, 0), 0.016f, 0.006f, 0.68f, Style.WoodDark, 5, Quaternion.Euler(24, 0, 0))
                        .Blob(V(0.03f, 0.07f, 0.04f), V(0.035f, 0.035f, 0.035f), Style.RoofBlue, 6, 4);
                    break;
                case JobKind.Workshop:
                    b.Box(V(0, 0.08f, 0), V(0.022f, 0.3f, 0.022f), Style.Wood).Box(V(0, 0.22f, 0.04f), V(0.11f, 0.025f, 0.07f), Style.Stone);
                    break;
                default: // Matschschleuder
                    b.Box(V(0, 0.05f, 0), V(0.025f, 0.14f, 0.025f), Style.WoodDark).Blob(V(0, 0.14f, 0), V(0.05f, 0.05f, 0.05f), Style.Trunk, 6, 4);
                    break;
            }
        });

        /// <summary>Ausgeworfene Rute in Rumpf-Koordinaten; die Spitze liegt bei <see cref="RodTip"/>.</summary>
        public static Mesh Rod => Get("angelrute", b =>
        {
            var from = V(0.03f, 0.2f, 0.08f);
            var way = RodTip - from;
            b.Cylinder(from, 0.022f, 0.008f, way.magnitude, Style.WoodDark, 6, Quaternion.FromToRotation(Vector3.up, way))
                .Blob(V(0.07f, 0.27f, 0.17f), V(0.04f, 0.04f, 0.04f), Style.RoofBlue, 6, 4);
        });
        public static readonly Vector3 RodTip = V(0.03f, 0.74f, 0.58f);

        /// <summary>Angelschnur von 0 bis 1 entlang +y, zum Strecken zwischen Rutenspitze und Schwimmer.</summary>
        public static Mesh FishingLine => Get("schnur", b => b.Box(V(0, 0.5f, 0), V(0.008f, 1f, 0.008f), Style.White));

        /// <summary>Rot-weißer Schwimmer.</summary>
        public static Mesh Bobber => Get("schwimmer", b =>
        {
            b.Blob(V(0, 0.015f, 0), V(0.05f, 0.04f, 0.05f), Style.White, 8, 5);
            b.Blob(V(0, 0.055f, 0), V(0.042f, 0.035f, 0.042f), Style.Bad, 8, 5);
        });

        /// <summary>Springender Fisch, Nase in Richtung +z.</summary>
        public static Mesh Fish => Get("sprungfisch", b =>
        {
            b.Blob(V(0, 0, 0.02f), V(0.07f, 0.09f, 0.17f), Style.Fish, 8, 5);
            b.Blob(V(0, 0, -0.19f), V(0.02f, 0.11f, 0.06f), Style.RoofBlue, 6, 4);
        });

        public static Mesh Cargo(Good g) => Get("cargo" + g, b =>
        {
            var c = Style.Of(g);
            switch (g)
            {
                case Good.Log:
                    b.Cylinder(V(-0.19f, 0.05f, 0), 0.05f, 0.05f, 0.38f, c, 7, Quaternion.Euler(0, 0, -90));
                    break;
                case Good.Plank:
                    for (int i = 0; i < 3; i++) b.Box(V(0, 0.02f + i * 0.035f, 0), V(0.34f, 0.028f, 0.1f), c, i * 6 - 6);
                    break;
                case Good.Stone:
                    b.Blob(V(0, 0.07f, 0), V(0.11f, 0.08f, 0.09f), c, 6, 4);
                    break;
                case Good.Grain:
                    b.Cylinder(V(0, 0, 0), 0.05f, 0.09f, 0.17f, c, 7).Box(V(0, 0.07f, 0), V(0.13f, 0.02f, 0.13f), Style.RoofRed);
                    break;
                case Good.Bread:
                    b.Blob(V(0, 0.06f, 0), V(0.12f, 0.065f, 0.075f), c, 8, 5);
                    break;
                case Good.Gold:
                    b.Blob(V(0, 0.07f, 0), V(0.09f, 0.08f, 0.09f), c, 8, 5).Cylinder(V(0, 0.13f, 0), 0.03f, 0.055f, 0.05f, c, 7);
                    break;
                default:
                    b.Blob(V(0, 0.05f, 0), V(0.12f, 0.05f, 0.035f), c, 8, 5).Cylinder(V(-0.1f, 0.05f, 0), 0.05f, 0f, 0.08f, c, 4, Quaternion.Euler(0, 0, 90));
                    break;
            }
        });

        public static Mesh Cart => Get("cart", b =>
        {
            b.Box(V(0, 0.19f, 0), V(0.34f, 0.12f, 0.44f), Style.Wood).Box(V(0, 0.29f, 0), V(0.28f, 0.1f, 0.36f), Style.Paper);
            foreach (float s in new[] { -1f, 1f })
                b.Cylinder(V(0.19f * s - 0.02f, 0.11f, -0.04f), 0.11f, 0.11f, 0.04f, Style.WoodDark, 10, Quaternion.Euler(0, 0, -90));
        });

        /// <summary>Lattenzaun rund um ein Feld (2×2 Felder).</summary>
        public static Mesh Fence => Get("fence", b =>
        {
            for (int side = 0; side < 4; side++)
            {
                var q = Quaternion.Euler(0, side * 90f, 0);
                for (int i = 0; i < 6; i++)
                    b.Box(q * V(-0.98f + i * 0.392f, 0.17f, 0.98f), V(0.07f, 0.34f, 0.07f), Style.Wood);
                foreach (float y in new[] { 0.12f, 0.26f })
                    b.Box(q * V(0, y, 0.98f), side % 2 == 0 ? V(1.96f, 0.045f, 0.035f) : V(0.035f, 0.045f, 1.96f), Style.WoodDark);
            }
        });

        /// <summary>Hasen-Känguru, Blick nach +Z: lange Ohren, große Hinterläufe, kräftiger Schwanz.</summary>
        public static Mesh Hare => Get("hare", b =>
        {
            var fur = Color.Lerp(Style.Wood, Style.Wall, 0.35f);
            b.Blob(V(0, 0.2f, -0.02f), V(0.13f, 0.16f, 0.15f), fur, 10, 6);
            b.Blob(V(0, 0.17f, 0.07f), V(0.08f, 0.11f, 0.07f), Style.Paper, 8, 5);
            b.Blob(V(0, 0.39f, 0.08f), V(0.09f, 0.085f, 0.095f), fur, 10, 6);
            b.Blob(V(0, 0.36f, 0.17f), V(0.025f, 0.02f, 0.02f), Style.Bad, 6, 4);
            foreach (float s in new[] { -1f, 1f })
            {
                b.Blob(V(0.06f * s, 0.54f, 0.04f), V(0.028f, 0.11f, 0.022f), fur, 8, 5);
                b.Blob(V(0.043f * s, 0.41f, 0.15f), V(0.016f, 0.02f, 0.012f), Style.Ink, 6, 4);
                b.Blob(V(0.1f * s, 0.1f, -0.06f), V(0.055f, 0.09f, 0.09f), fur, 8, 5);
                b.Blob(V(0.1f * s, 0.025f, 0.05f), V(0.04f, 0.025f, 0.11f), Style.WoodDark, 8, 4);
                b.Blob(V(0.075f * s, 0.21f, 0.11f), V(0.025f, 0.05f, 0.03f), Style.WoodDark, 6, 4);
            }
            b.Cylinder(V(0, 0.09f, -0.13f), 0.055f, 0.015f, 0.26f, fur, 7, Quaternion.Euler(-105, 0, 0));
        });

        public static Mesh StorkBody => Get("stork", b =>
        {
            b.Blob(V(0, 0, 0), V(0.14f, 0.12f, 0.3f), Style.White, 10, 6);
            b.Cylinder(V(0, 0.02f, 0.24f), 0.04f, 0.035f, 0.24f, Style.White, 6, Quaternion.Euler(50, 0, 0));
            b.Blob(V(0, 0.2f, 0.44f), V(0.065f, 0.06f, 0.075f), Style.White, 8, 5);
            b.Cylinder(V(0, 0.19f, 0.5f), 0.025f, 0f, 0.22f, Style.Bad, 5, Quaternion.Euler(100, 0, 0));
            b.Cylinder(V(0.04f, -0.03f, -0.2f), 0.012f, 0.012f, 0.36f, Style.Bad, 4, Quaternion.Euler(-95, 0, 0));
            b.Cylinder(V(-0.04f, -0.03f, -0.2f), 0.012f, 0.012f, 0.36f, Style.Bad, 4, Quaternion.Euler(-95, 0, 0));
        });

        public static Mesh StorkWing => Get("wing", b => b.Box(V(0.27f, 0, 0), V(0.54f, 0.025f, 0.22f), Style.White)
            .Box(V(0.6f, 0, -0.03f), V(0.16f, 0.022f, 0.15f), Style.Ink));

        public static Mesh ButterflyWing => Get("bwing", b => b.Blob(V(0.07f, 0, 0), V(0.07f, 0.008f, 0.06f), Style.RoofViolet, 8, 4));

        /// <summary>Sägeblatt mit Zähnen, Drehachse X.</summary>
        public static Mesh SawBlade => Get("blade", b =>
        {
            b.Cylinder(V(0.02f, 0, 0), 0.27f, 0.27f, 0.04f, Style.Stone, 12, Quaternion.Euler(0, 0, 90));
            for (int i = 0; i < 8; i++)
            {
                var q = Quaternion.Euler(i * 45f, 0, 0);
                b.Cylinder(q * V(0, 0.26f, 0), 0.045f, 0f, 0.09f, Style.Stone, 3, q);
            }
            b.Box(V(0.025f, 0, 0), V(0.03f, 0.1f, 0.1f), Style.WoodDark);
        });

        public static Mesh Smoke => Get("smoke", b => b.Blob(V(0, 0, 0), V(0.12f, 0.1f, 0.12f), Style.White, 8, 5));

        // ---- Gebäude (Ursprung = Mitte der Grundfläche) -------------------------

        private static void House(MeshBuilder b, float w, float d, float h, Color wall, Color roof, float roofHeight)
        {
            b.Box(V(0, h / 2, 0), V(w, h, d), wall);
            b.Roof(V(0, h, 0), w + 0.25f, d + 0.3f, roofHeight, roof);
            b.Box(V(0, 0.22f, -d / 2 - 0.02f), V(0.3f, 0.44f, 0.05f), Style.WoodDark);
            foreach (float s in new[] { -1f, 1f })
                b.Box(V(s * w * 0.3f, h * 0.6f, -d / 2 - 0.015f), V(0.22f, 0.22f, 0.04f), Style.Water)
                    .Box(V(s * w * 0.3f, h * 0.6f, -d / 2 - 0.04f), V(0.02f, 0.22f, 0.02f), Style.WoodDark);
        }

        public static Mesh Building(BuildingKind kind, int faction, int level = 1) => Get("b" + kind + faction + level, b =>
        {
            var flag = Style.Faction[faction];
            void Flag(float x, float z, float height)
            {
                b.Cylinder(V(x, 0, z), 0.025f, 0.02f, height, Style.WoodDark, 5);
                b.Box(V(x + 0.17f, height - 0.11f, z), V(0.34f, 0.2f, 0.02f), flag);
            }
            switch (kind)
            {
                case BuildingKind.TownHall:
                    House(b, 2.3f, 1.8f, 1.1f, Style.Wall, Style.RoofRed, 0.8f);
                    b.Box(V(0, 1.6f, 0), V(0.66f, 1.1f, 0.66f), Style.WallWarm);
                    b.Cylinder(V(0, 2.15f, 0), 0.55f, 0f, 0.7f, flag, 4, Quaternion.Euler(0, 45, 0));
                    b.Blob(V(0, 1.9f, -0.35f), V(0.19f, 0.19f, 0.04f), Style.White, 10, 6);
                    Flag(1.25f, -1.0f, 1.6f);
                    if (level > 1)
                    {
                        b.Box(V(-0.85f, 1.1f, 0.3f), V(0.5f, 2.2f, 0.5f), Style.Wall).Cylinder(V(-0.85f, 2.2f, 0.3f), 0.43f, 0f, 0.6f, Style.Gold, 8);
                        Flag(-1.25f, -1.0f, 1.6f);
                    }
                    break;
                case BuildingKind.House:
                    House(b, 1.5f, 1.3f, 0.75f, Style.Wall, Style.RoofStraw, 0.65f);
                    b.Box(V(0.45f, 1.2f, 0.2f), V(0.2f, 0.45f, 0.2f), Style.Stone);
                    Flag(0.85f, -0.75f, 0.8f);
                    break;
                case BuildingKind.Field:
                    b.Box(V(0, 0.015f, 0), V(1.9f, 0.05f, 1.9f), Style.Trunk);
                    foreach (float x in new[] { -0.95f, 0.95f })
                    foreach (float z in new[] { -0.95f, -0.32f, 0.32f, 0.95f })
                        b.Box(V(x, 0.11f, z), V(0.06f, 0.22f, 0.06f), Style.Wood);
                    Flag(-0.95f, 0.95f, 0.55f);
                    break;
                case BuildingKind.LogPile:
                    b.Box(V(0, 0.02f, 0), V(1.8f, 0.04f, 1.5f), Style.Sand);
                    foreach (float x in new[] { -0.8f, 0.8f })
                    foreach (float z in new[] { -0.55f, 0.55f })
                        b.Cylinder(V(x, 0, z), 0.05f, 0.05f, 0.55f, Style.WoodDark, 6);
                    Flag(0.88f, -0.7f, 0.75f);
                    break;
                case BuildingKind.Warehouse:
                    House(b, 1.75f, 1.5f, 0.9f, Style.Wood, Style.RoofBlue, 0.55f);
                    b.Box(V(0.65f, 0.14f, -0.92f), V(0.26f, 0.28f, 0.26f), Style.WallWarm, 15f);
                    Flag(-0.95f, -0.85f, 1f);
                    break;
                case BuildingKind.Sawmill:
                    b.Box(V(-0.35f, 0.4f, 0.1f), V(1.0f, 0.8f, 1.3f), Style.Wood);
                    b.Roof(V(-0.35f, 0.8f, 0.1f), 1.2f, 1.6f, 0.45f, Style.RoofViolet);
                    b.Box(V(0.55f, 0.2f, 0), V(0.65f, 0.08f, 1.3f), Style.WoodDark);
                    b.Cylinder(V(0.55f, 0.33f, -0.6f), 0.11f, 0.11f, 1.05f, Style.Trunk, 8, Quaternion.Euler(90, 0, 0));
                    Flag(-0.95f, -0.8f, 1.1f);
                    break;
                case BuildingKind.Bakery:
                    House(b, 1.55f, 1.4f, 0.85f, Style.WallWarm, Style.RoofRed, 0.55f);
                    b.Blob(V(0.75f, 0.15f, 0.3f), V(0.38f, 0.45f, 0.38f), Style.Stone, 10, 6);
                    b.Cylinder(V(0.75f, 0.5f, 0.3f), 0.09f, 0.08f, 0.75f, Style.Stone, 7);
                    b.Blob(V(-0.6f, 0.95f, -0.78f), V(0.22f, 0.13f, 0.07f), Style.Bread, 8, 5);
                    Flag(-0.95f, -0.8f, 0.9f);
                    break;
                case BuildingKind.FisherHut:
                    House(b, 1.4f, 1.2f, 0.7f, Style.Fish, Style.RoofBlue, 0.55f);
                    for (int i = 0; i < 4; i++)
                        b.Blob(V(0.82f, 0.45f, -0.45f + i * 0.28f), V(0.03f, 0.12f, 0.06f), Style.Fish * 0.9f, 6, 4);
                    b.Box(V(0.82f, 0.6f, -0.05f), V(0.04f, 0.04f, 1.2f), Style.WoodDark);
                    foreach (float z in new[] { -0.65f, 0.55f }) b.Box(V(0.82f, 0.3f, z), V(0.05f, 0.6f, 0.05f), Style.WoodDark);
                    Flag(-0.85f, -0.75f, 0.9f);
                    break;
                case BuildingKind.BrawlSchool:
                    b.Box(V(0, 0.03f, 0), V(2.8f, 0.06f, 2.8f), Style.Sand);
                    House(b, 1.6f, 0.9f, 0.8f, Style.Wall, flag, 0.5f);
                    for (int i = -1; i <= 1; i++)
                    {
                        b.Cylinder(V(i * 0.85f, 0, -1.1f), 0.04f, 0.04f, 0.5f, Style.WoodDark, 5);
                        b.Blob(V(i * 0.85f, 0.56f, -1.1f), V(0.15f, 0.17f, 0.15f), Style.RoofStraw, 8, 5);
                    }
                    Flag(1.25f, 1.0f, 1.5f);
                    break;
                case BuildingKind.Watchtower:
                    foreach (float x in new[] { -0.45f, 0.45f })
                    foreach (float z in new[] { -0.45f, 0.45f })
                        b.Cylinder(V(x * 1.25f, 0, z * 1.25f), 0.09f, 0.07f, 1.4f, Style.Wood, 6, Quaternion.Euler(-z * 12f, 0, x * 12f));
                    b.Box(V(0, 1.42f, 0), V(1.15f, 0.14f, 1.15f), Style.WoodDark);
                    b.Box(V(0, 1.65f, 0), V(0.9f, 0.34f, 0.9f), Style.Stone);
                    b.Cylinder(V(0, 1.95f, 0), 0.82f, 0f, 0.6f, flag, 4, Quaternion.Euler(0, 45, 0));
                    break;
                default: // Hafen
                    b.Box(V(0, 0.07f, 0), V(1.9f, 0.1f, 1.9f), Style.Wood);
                    for (int i = -3; i <= 3; i++) b.Box(V(i * 0.27f, 0.125f, 0), V(0.02f, 0.01f, 1.9f), Style.WoodDark);
                    float sea = faction == 0 ? -1f : 1f;
                    b.Blob(V(sea * 2.0f, 0.18f, 0.1f), V(0.45f, 0.26f, 0.95f), Style.WoodDark, 10, 6);
                    b.Cylinder(V(sea * 2.0f, 0.2f, 0.1f), 0.04f, 0.03f, 1.4f, Style.Wood, 6);
                    b.Box(V(sea * 2.0f, 1.15f, 0.1f), V(0.04f, 0.7f, 0.85f), Style.Paper);
                    b.Box(V(0.5f, 0.26f, 0.5f), V(0.3f, 0.3f, 0.3f), Style.WallWarm, 20f);
                    Flag(-0.8f, -0.8f, 1.2f);
                    break;
            }
        });
    }
}
