using System;

namespace Errlings.Audio
{
    /// <summary>
    /// Die Stimmen der Errlinge, errechnet statt aufgenommen: Obertöne eines Grundtons, gewichtet nach den
    /// Formanten des jeweiligen Vokals. Hoch gelegt, damit es nach kleinem Wesen klingt.
    /// </summary>
    internal static class Voice
    {
        /// <summary>Drei Stimmlagen, damit nicht alle gleich klingen.</summary>
        private static readonly float[] Pitch = { 0.86f, 1f, 1.17f };
        public const int Count = 3;

        /// <summary>„Oooo“: hochgehoben, das Gleichgewicht geht verloren (die Stimme eiert immer stärker).</summary>
        public static float[] Lift(int voice)
        {
            float b = 430f * Pitch[voice % Count];
            return Sing(0.9f,
                (u, t) => b * (1f + 0.28f * u + (0.03f + 0.11f * u) * (float)Math.Sin(2 * Math.PI * 5.5f * t)),
                u => (520f, 900f), u => Envelope(u, 0.08f, 0.3f));
        }

        /// <summary>„Aaaa“: losgelassen, die Stimme stürzt ab.</summary>
        public static float[] Fall(int voice)
        {
            float b = 450f * Pitch[voice % Count];
            return Sing(0.75f,
                (u, t) => b * (1.45f - 0.8f * u * (float)Math.Sqrt(u) + 0.025f * (float)Math.Sin(2 * Math.PI * 9f * t)),
                u => (1000f, 1550f), u => Envelope(u, 0.04f, 0.35f));
        }

        /// <summary>Meckern: drei mürrische „mä“, jedes fällt ab.</summary>
        public static float[] Moan(int voice)
        {
            float b = 340f * Pitch[voice % Count];
            float Syllable(float u) => u * 3f - (float)Math.Floor(u * 3f);
            return Sing(1.05f,
                (u, t) => b * (1.12f - 0.22f * Syllable(u) - 0.1f * u) * (1f + 0.035f * (float)Math.Sin(2 * Math.PI * 31f * t)),
                // Jede Silbe beginnt mit geschlossenem Mund (m) und öffnet sich zum ä.
                u => Syllable(u) < 0.18f ? (300f, 1000f) : (760f, 1750f),
                u => Envelope(Syllable(u), 0.12f, 0.3f));
        }

        private static float Envelope(float u, float attack, float release) =>
            Math.Max(0f, Math.Min(1f, Math.Min(u / attack, (1f - u) / release)));

        private static float[] Sing(float seconds, Func<float, float, float> pitch,
            Func<float, (float, float)> vowel, Func<float, float> envelope)
        {
            var d = new float[(int)(seconds * SoundBank.Rate)];
            double phase = 0;
            float f1 = 0, f2 = 0, peak = 0.001f;
            for (int i = 0; i < d.Length; i++)
            {
                float u = i / (float)d.Length, t = i / (float)SoundBank.Rate;
                float hz = pitch(u, t);
                phase += 2 * Math.PI * hz / SoundBank.Rate;
                var (to1, to2) = vowel(u);
                // Mund gleitet, statt zu springen.
                if (i == 0) { f1 = to1; f2 = to2; }
                f1 += (to1 - f1) * 0.004f;
                f2 += (to2 - f2) * 0.004f;
                double sum = 0;
                for (int k = 1; k <= 12 && k * hz < 5000f; k++)
                {
                    float f = k * hz;
                    float gain = Resonance(f, f1, 110f) + 0.6f * Resonance(f, f2, 150f) + 0.12f * Resonance(f, 3200f, 350f) + 0.02f;
                    sum += Math.Sin(k * phase) * gain / Math.Sqrt(k);
                }
                d[i] = (float)sum * envelope(u);
                peak = Math.Max(peak, Math.Abs(d[i]));
            }
            for (int i = 0; i < d.Length; i++) d[i] *= 0.55f / peak;
            return d;
        }

        private static float Resonance(float f, float center, float width)
        {
            float x = (f - center) / width;
            return 1f / (1f + x * x);
        }
    }
}
