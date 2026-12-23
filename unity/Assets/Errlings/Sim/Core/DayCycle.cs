namespace Errlings.Sim
{
    /// <summary>
    /// Der gemeinsame Tageslauf in Spielstunden. Ein Tag hat zwölf davon (fünf Minuten): acht zum Arbeiten,
    /// dann Dämmerung und eine Nacht, so lang wie ein Errling schläft. Stunde 0 ist der Morgen.
    /// </summary>
    public static class DayCycle
    {
        public const float Hours = 12f;
        /// <summary>Ab hier dämmert es.</summary>
        public const float Dusk = 7.5f;
        /// <summary>Ab hier ist Nacht: wer genug getan hat, geht schlafen.</summary>
        public const float Nightfall = 8.5f;
        /// <summary>Ab hier wird es wieder hell.</summary>
        public const float Dawn = 11f;

        public static bool IsNight(float hour) => hour >= Nightfall && hour < Dawn;

        /// <summary>0 = heller Tag, 1 = tiefe Nacht; dazwischen Dämmerung.</summary>
        public static float Darkness(float hour)
        {
            if (hour < Dusk) return 0;
            if (hour < Nightfall + 0.5f) return (hour - Dusk) / (Nightfall + 0.5f - Dusk);
            if (hour < Dawn) return 1;
            return (Hours - hour) / (Hours - Dawn);
        }
    }
}
