using UnityEngine;

namespace Errlings.View
{
    /// <summary>Pastellpalette und gemeinsame Materialien.</summary>
    public static class Style
    {
        public static readonly Color Grass = Hex(0xB7D99A), Meadow = Hex(0xC9E09C), Hill = Hex(0xCDB48A), Sand = Hex(0xEEDDB0),
            Water = Hex(0x9CCBE0), WaterDeep = Hex(0x8ABBD8), Trunk = Hex(0xB08A6E), Leaf = Hex(0x8FC48A), LeafLight = Hex(0xAED691),
            Pine = Hex(0x7DB39A), Rock = Hex(0xBFBFCB), Wall = Hex(0xF4E6CE), WallWarm = Hex(0xEFD3BC), Wood = Hex(0xC9A27E),
            WoodDark = Hex(0xA5806A), RoofRed = Hex(0xE5A29A), RoofBlue = Hex(0x9FB5DC), RoofStraw = Hex(0xE8CF8E),
            RoofViolet = Hex(0xBFAAD4), Stone = Hex(0xC8C4CC), Skin = Hex(0xF6D2C0), Hair = Hex(0x7FCB6B), HairSad = Hex(0xB5BE72),
            Ink = Hex(0x4A3B45), Paper = Hex(0xFBF3E2), Gold = Hex(0xF2CE6B), Bread = Hex(0xDDAA68), Fish = Hex(0x9FB8CC),
            Grain = Hex(0xF0D675), Good = Hex(0x8CC084), Bad = Hex(0xE08C86), White = Hex(0xFFFCF6);

        /// <summary>Halstuchfarbe je Volk: 0 = Spieler (Himmelblau), 1 = Computer (Koralle).</summary>
        public static readonly Color[] Faction = { Hex(0x7FA8E0), Hex(0xE8897C) };

        private static Material _sketch, _ghost, _terrain, _foliage;

        /// <summary>Wie <see cref="Sketch"/>, wiegt sich aber im Wind.</summary>
        public static Material Foliage
        {
            get
            {
                if (_foliage == null)
                {
                    _foliage = new Material(Sketch);
                    _foliage.SetFloat("_Sway", 0.045f);
                }
                return _foliage;
            }
        }

        public static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

        public static Material Sketch
        {
            get
            {
                if (_sketch == null) _sketch = new Material(Shader.Find("Errlings/Sketch")) { enableInstancing = true };
                return _sketch;
            }
        }

        public static Material Terrain
        {
            get
            {
                if (_terrain == null)
                {
                    _terrain = new Material(Shader.Find("Errlings/Sketch"));
                    _terrain.SetFloat("_Outline", 0f);
                }
                return _terrain;
            }
        }

        public static Material Ghost
        {
            get
            {
                if (_ghost == null) _ghost = new Material(Shader.Find("Errlings/Ghost")) { enableInstancing = true };
                return _ghost;
            }
        }

        public static Color Of(Errlings.Sim.Good g)
        {
            switch (g)
            {
                case Errlings.Sim.Good.Log: return Trunk;
                case Errlings.Sim.Good.Plank: return Wood;
                case Errlings.Sim.Good.Stone: return Rock;
                case Errlings.Sim.Good.Grain: return Grain;
                case Errlings.Sim.Good.Bread: return Bread;
                case Errlings.Sim.Good.Fish: return Fish;
                case Errlings.Sim.Good.SmokedFish: return WallWarm;
                default: return Gold;
            }
        }
    }
}
