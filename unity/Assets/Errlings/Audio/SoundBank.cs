using System;
using System.Collections.Generic;

namespace Errlings.Audio
{
    public enum Sound
    {
        Chop, Pick, Knock, Splash, Giggle, Grumble, Eek, PopSite, PopWake, Bell, Stork, Throw, Hit, Coin, HornCaravan, HornAlarm, Fanfare, Snore, Babble,
        Chime, Click, Tick, Baby, Crumble, Music, MusicNight, TitleMusic,
        /// <summary>Etwas geht schief.</summary>
        Uhoh,
        /// <summary>Rückmeldungen: abgelehnt, Verlust, Ausbildung, Reparatur, Hunger, kein Sold, Gewitter, Morgen, etwas ist fertig.</summary>
        Nope, Warning, Drill, Mended, Growl, NoPay, Thunder, Morning, Done,
        /// <summary>Errling-Laute in drei Stimmlagen: hochgehoben, losgelassen, Meckern, Gähnen.</summary>
        Lift, Fall, Moan, Yawn,
        /// <summary>Stein klopft auf Stein: ein Haus wird eingerissen.</summary>
        Batter,
        /// <summary>Gerangel zweier Errlinge.</summary>
        Scuffle
    }

    /// <summary>
    /// Alle Klänge (mono, 44,1 kHz): die meisten aus Tondateien in <c>Resources/Klang</c>, ein paar kurze
    /// Bedien- und Arbeitsgeräusche gerechnet.
    /// </summary>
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
            bool speaks = Speaks(s);
            bool child = speaks && voice >= ChildVoice;
            voice = speaks ? voice % ChildVoice % Voices : 0;
            var key = (s, child ? voice + Voices : voice);
            if (!Cache.TryGetValue(key, out var data))
                Cache[key] = data = child ? Higher(Make(s, voice), ChildPitch) : Make(s, voice);
            return data;
        }

        private static bool Speaks(Sound s) =>
            s == Sound.Lift || s == Sound.Fall || s == Sound.Moan || s == Sound.Yawn || s == Sound.Scuffle;

        private static string FileName(Sound s, int voice)
        {
            switch (s)
            {
                case Sound.PopSite: return "pop-bauplatz";
                case Sound.PopWake: return "pop-aufwachen";
                case Sound.HornCaravan: return "horn-karawane";
                case Sound.HornAlarm: return "horn-alarm";
                case Sound.MusicNight: return "music-nacht";
                case Sound.Uhoh: return "oh-oh";
                default: return s.ToString().ToLowerInvariant() + (Speaks(s) ? "-" + voice : "");
            }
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
                case Sound.Stork:
                    var clack = new float[(int)(Rate * 0.9f)];
                    for (int i = 0; i < 9; i++)
                    {
                        var one = Noise(0.04f, 0.6f, 120, 0.7f, 20 + i);
                        Array.Copy(one, 0, clack, (int)(i * 0.085f * Rate), one.Length);
                    }
                    return clack;
                case Sound.Coin: return Notes(new[] { 1568f, 2093f }, 0.07f, 0.35f, 0.16f);
                case Sound.Click: return Gen(0.04f, (t, u) => Sin(1200, t) * (1 - u) * 0.25f);
                case Sound.Tick: return Gen(0.03f, (t, u) => Sin(900, t) * (1 - u) * 0.16f);
                case Sound.Nope: return Mix(Glide(0.09f, u => 230, Bump, 0.35f), Delayed(0.11f, Glide(0.13f, u => 170, Bump, 0.35f)));
                case Sound.TitleMusic: return Recorded("Musik/startbild");
                case Sound.Scuffle:
                    // Dumpfe Püffe und dazwischen empörtes Keuchen.
                    return Mix(Noise(0.14f, 0.12f, 28, 1.3f, 9), Delayed(0.17f, Noise(0.12f, 0.2f, 32, 1.1f, 10)),
                        Delayed(0.36f, Noise(0.15f, 0.1f, 26, 1.4f, 11)),
                        Delayed(0.06f, Snip(Recorded("Stimmen/meckern" + voice), 0.22f, 0.5f)),
                        Delayed(0.3f, Snip(Recorded("Stimmen/aaaa" + (voice + 1) % Voices), 0.2f, 0.4f)));
                default: return Recorded("Klang/" + FileName(s, voice));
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
    }
}
