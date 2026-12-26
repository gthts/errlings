using System;
using System.Collections.Generic;

namespace Errlings.Audio
{
    public enum Sound
    {
        Chop, Pick, Knock, Splash, Giggle, Grumble, Eek, Pop, Bell, Stork, Throw, Hit, Coin, Horn, Fanfare, Snore, Babble,
        Chime, Click, Tick, Baby, Crumble, Music, TitleMusic,
        /// <summary>Rückmeldungen: abgelehnt, Verlust, Ausbildung, Reparatur, Hunger, kein Sold, Gewitter, Morgen, etwas ist fertig.</summary>
        Nope, Warning, Drill, Mended, Growl, NoPay, Thunder, Morning, Done,
        /// <summary>Errling-Stimmen aus Tondateien (Resources/Stimmen): hochgehoben, losgelassen, Meckern.</summary>
        Lift, Fall, Moan, Yawn,
        /// <summary>Stein klopft auf Stein: ein Haus wird eingerissen.</summary>
        Batter,
        /// <summary>Gerangel zweier Errlinge.</summary>
        Scuffle
    }

    /// <summary>Alle Klänge werden beim Start berechnet (mono, 44,1 kHz).</summary>
    public static class SoundBank
    {
        public const int Rate = 44100;
        /// <summary>Stimmlagen je Laut.</summary>
        public const int Voices = 3;
        /// <summary>Auf die Stimmlage addiert: ein Kind, das höher klingt.</summary>
        public const int ChildVoice = 1000000;
        private const float ChildPitch = 1.35f;
        private static readonly Dictionary<(Sound, int), float[]> Cache = new Dictionary<(Sound, int), float[]>();

        /// <param name="voice">Stimmlage, nur bei Errling-Stimmen von Belang.</param>
        public static float[] Get(Sound s, int voice = 0)
        {
            bool speaks = s >= Sound.Lift && s != Sound.Batter;
            bool child = speaks && voice >= ChildVoice;
            voice = speaks ? voice % ChildVoice % Voices : 0;
            var key = (s, child ? voice + Voices : voice);
            if (!Cache.TryGetValue(key, out var data))
                Cache[key] = data = child ? Higher(Make(s, voice), ChildPitch) : Make(s, voice);
            return data;
        }

        /// <summary>Schneller abgespielt: höher und etwas kürzer.</summary>
        private static float[] Higher(float[] data, float factor)
        {
            var d = new float[(int)((data.Length - 1) / factor)];
            for (int i = 0; i < d.Length; i++)
            {
                float at = i * factor;
                int n = (int)at;
                d[i] = data[n] + (data[n + 1] - data[n]) * (at - n);
            }
            return d;
        }

        private static float[] Gen(float seconds, Func<float, float, float> f)
        {
            var d = new float[(int)(seconds * Rate)];
            for (int i = 0; i < d.Length; i++) d[i] = f(i / (float)Rate, i / (float)d.Length);
            return d;
        }

        private static float Sin(float hz, float t) => (float)Math.Sin(2 * Math.PI * hz * t);

        /// <summary>Gleitender Ton mit sauber aufsummierter Phase.</summary>
        private static float[] Glide(float seconds, Func<float, float> hz, Func<float, float> envelope, float volume)
        {
            var d = new float[(int)(seconds * Rate)];
            double phase = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float u = i / (float)d.Length;
                phase += 2 * Math.PI * hz(u) / Rate;
                d[i] = (float)(Math.Sin(phase) + 0.25 * Math.Sin(phase * 2)) * envelope(u) * volume;
            }
            return d;
        }

        private static float Bump(float u) => (float)Math.Sin(Math.PI * u);

        private static float[] Noise(float seconds, float cutoff, float decay, float volume, int seed)
        {
            var random = new Random(seed);
            float low = 0;
            return Gen(seconds, (t, u) =>
            {
                low += cutoff * ((float)random.NextDouble() * 2 - 1 - low);
                return low * (float)Math.Exp(-t * decay) * volume;
            });
        }

        private static float[] Mix(params float[][] parts)
        {
            int n = 0;
            foreach (var p in parts) n = Math.Max(n, p.Length);
            var d = new float[n];
            foreach (var p in parts)
                for (int i = 0; i < p.Length; i++) d[i] += p[i];
            return d;
        }

        private static float[] Notes(float[] hz, float step, float length, float volume)
        {
            var d = new float[(int)(((hz.Length - 1) * step + length) * Rate)];
            for (int n = 0; n < hz.Length; n++)
            {
                int from = (int)(n * step * Rate);
                for (int i = 0; i < (int)(length * Rate) && from + i < d.Length; i++)
                {
                    float t = i / (float)Rate;
                    d[from + i] += (Sin(hz[n], t) + 0.3f * Sin(hz[n] * 2, t)) * (float)Math.Exp(-t * 5f / length) *
                                   Math.Min(1f, t * 300f) * volume;
                }
            }
            return d;
        }

        private static float[] Make(Sound s, int voice)
        {
            switch (s)
            {
                case Sound.Chop: return Mix(Noise(0.16f, 0.25f, 30, 0.9f, 1), Gen(0.12f, (t, u) => Sin(170, t) * (float)Math.Exp(-t * 35) * 0.5f));
                case Sound.Pick: return Mix(Noise(0.05f, 0.8f, 80, 0.4f, 2), Gen(0.2f, (t, u) => (Sin(1870, t) + Sin(2660, t)) * (float)Math.Exp(-t * 28) * 0.18f));
                case Sound.Knock: return Gen(0.12f, (t, u) => (Sin(420, t) + 0.5f * Sin(610, t)) * (float)Math.Exp(-t * 45) * 0.45f);
                case Sound.Splash: return Noise(0.5f, 0.35f, 7, 0.55f, 3);
                case Sound.Giggle:
                    return Glide(0.55f, u => 650 + 320 * u + 190 * (float)Math.Sin(u * 38), u => Bump(u) * (0.35f + 0.65f * Math.Abs((float)Math.Sin(u * 22))), 0.3f);
                case Sound.Grumble: return Glide(0.6f, u => 210 - 90 * u + 25 * (float)Math.Sin(u * 45), Bump, 0.4f);
                case Sound.Eek: return Glide(0.3f, u => 800 + 900 * Bump(u), Bump, 0.3f);
                case Sound.Pop: return Glide(0.1f, u => 300 + 700 * u, Bump, 0.35f);
                case Sound.Bell: return Notes(new[] { 784f, 988f, 1175f }, 0.13f, 0.6f, 0.2f);
                case Sound.Stork:
                    var clack = new float[(int)(Rate * 0.9f)];
                    for (int i = 0; i < 9; i++)
                    {
                        var one = Noise(0.04f, 0.6f, 120, 0.7f, 20 + i);
                        Array.Copy(one, 0, clack, (int)(i * 0.085f * Rate), one.Length);
                    }
                    return clack;
                case Sound.Throw: return Noise(0.22f, 0.12f, 14, 0.5f, 7);
                case Sound.Hit: return Mix(Noise(0.15f, 0.15f, 25, 1.1f, 4), Glide(0.15f, u => 180 - 100 * u, u => 1 - u, 0.3f));
                case Sound.Coin: return Notes(new[] { 1568f, 2093f }, 0.07f, 0.35f, 0.16f);
                case Sound.Horn: return Glide(1.2f, u => u < 0.45f ? 196 : 247, u => Math.Min(1f, Bump(u) * 3), 0.25f);
                case Sound.Fanfare: return Notes(new[] { 523f, 659f, 784f, 1047f, 784f, 1047f }, 0.17f, 0.7f, 0.22f);
                case Sound.Snore: return Glide(1.1f, u => 95 + 25 * u, u => Bump(u) * (0.6f + 0.4f * (float)Math.Sin(u * 180)), 0.22f);
                case Sound.Babble:
                    return Glide(0.7f, u => 420 + 160 * (float)Math.Sin(u * 57) + 90 * (float)Math.Sin(u * 131), u => Bump(u) * Math.Abs((float)Math.Sin(u * 26)), 0.22f);
                case Sound.Chime: return Notes(new[] { 880f, 1319f }, 0.09f, 0.45f, 0.18f);
                case Sound.Click: return Gen(0.04f, (t, u) => Sin(1200, t) * (1 - u) * 0.25f);
                case Sound.Tick: return Gen(0.03f, (t, u) => Sin(900, t) * (1 - u) * 0.16f);
                case Sound.Baby: return Notes(new[] { 1047f, 1319f, 1568f, 1319f }, 0.1f, 0.3f, 0.15f);
                case Sound.Crumble: return Mix(Noise(1.1f, 0.08f, 3.5f, 1.8f, 5), Noise(0.6f, 0.4f, 8, 0.5f, 6));
                case Sound.Nope: return Mix(Glide(0.09f, u => 230, Bump, 0.35f), Delayed(0.11f, Glide(0.13f, u => 170, Bump, 0.35f)));
                case Sound.Warning: return Notes(new[] { 880f, 622f, 880f, 622f }, 0.16f, 0.22f, 0.24f);
                case Sound.Drill: return Notes(new[] { 392f, 523f, 659f }, 0.09f, 0.22f, 0.2f);
                case Sound.Mended: return Mix(Make(Sound.Knock, 0), Delayed(0.14f, Make(Sound.Knock, 0)), Delayed(0.3f, Notes(new[] { 988f }, 0.1f, 0.3f, 0.14f)));
                case Sound.Growl: return Glide(0.8f, u => 85 + 30 * (float)Math.Sin(u * 21), u => Bump(u) * (0.6f + 0.4f * (float)Math.Sin(u * 90)), 0.4f);
                case Sound.NoPay: return Notes(new[] { 659f, 523f, 392f }, 0.14f, 0.35f, 0.2f);
                case Sound.Thunder: return Mix(Noise(1.6f, 0.025f, 1.8f, 3.2f, 12), Delayed(0.35f, Noise(1f, 0.02f, 2.5f, 2.4f, 13)));
                case Sound.Morning: return Notes(new[] { 659f, 880f, 1047f, 1319f }, 0.16f, 0.6f, 0.14f);
                case Sound.Done: return Notes(new[] { 1319f }, 0.1f, 0.18f, 0.14f);
                case Sound.TitleMusic: return Recorded("Musik/startbild");
                case Sound.Lift: return Recorded("Stimmen/oooo" + voice);
                case Sound.Fall: return Recorded("Stimmen/aaaa" + voice);
                case Sound.Moan: return Recorded("Stimmen/meckern" + voice);
                case Sound.Yawn: return Recorded("Stimmen/gaehnen" + voice);
                case Sound.Batter:
                    return Mix(Noise(0.07f, 0.45f, 55, 1.1f, 8),
                        Gen(0.14f, (t, u) => (Sin(150, t) + 0.6f * Sin(330, t)) * (float)Math.Exp(-t * 40) * 0.35f));
                case Sound.Scuffle:
                    // Dumpfe Püffe und dazwischen empörtes Keuchen.
                    return Mix(Noise(0.14f, 0.12f, 28, 1.3f, 9), Delayed(0.17f, Noise(0.12f, 0.2f, 32, 1.1f, 10)),
                        Delayed(0.36f, Noise(0.15f, 0.1f, 26, 1.4f, 11)),
                        Delayed(0.06f, Snip(Recorded("Stimmen/meckern" + voice), 0.22f, 0.5f)),
                        Delayed(0.3f, Snip(Recorded("Stimmen/aaaa" + (voice + 1) % Voices), 0.2f, 0.4f)));
                default: return Music();
            }
        }

        private static float[] Recorded(string name)
        {
            var clip = UnityEngine.Resources.Load<UnityEngine.AudioClip>(name);
            if (clip == null) throw new InvalidOperationException("Tondatei fehlt: " + name);
            var data = new float[clip.samples * clip.channels];
            clip.GetData(data, 0);
            return data;
        }

        private static float[] Delayed(float seconds, float[] data)
        {
            var d = new float[(int)(seconds * Rate) + data.Length];
            Array.Copy(data, 0, d, d.Length - data.Length, data.Length);
            return d;
        }

        /// <summary>Kurzes Stück vom Anfang, weich ausgeblendet.</summary>
        private static float[] Snip(float[] data, float seconds, float volume)
        {
            var d = new float[Math.Min(data.Length, (int)(seconds * Rate))];
            for (int i = 0; i < d.Length; i++) d[i] = data[i] * volume * Math.Min(1f, (d.Length - i) / (Rate * 0.05f));
            return d;
        }

        /// <summary>Ruhige Spieluhr in Pentatonik, als Schleife.</summary>
        private static float[] Music()
        {
            float[] scale = { 262f, 294f, 330f, 392f, 440f, 523f, 587f, 659f };
            var random = new Random(11);
            const float beat = 0.55f;
            const int beats = 64;
            var d = new float[(int)(beats * beat * Rate)];
            void Note(float at, float hz, float length, float volume)
            {
                int from = (int)(at * Rate);
                for (int i = 0; i < (int)(length * Rate); i++)
                {
                    float t = i / (float)Rate;
                    d[(from + i) % d.Length] += Sin(hz, t) * (float)Math.Exp(-t * 4f / length) * Math.Min(1f, t * 200f) * volume;
                }
            }
            int pos = 2;
            for (int i = 0; i < beats; i++)
            {
                if (i % 4 == 0) Note(i * beat, scale[new[] { 0, 3, 4, 2 }[(i / 8) % 4]] / 2, 2.4f, 0.16f);
                if (random.NextDouble() < 0.7)
                {
                    pos = Math.Max(0, Math.Min(scale.Length - 1, pos + random.Next(-2, 3)));
                    Note(i * beat, scale[pos], 1.3f, 0.09f);
                }
            }
            return d;
        }
    }
}
