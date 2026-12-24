using System.Collections.Generic;
using Errlings.Sim;
using UnityEngine;

namespace Errlings.Audio
{
    /// <summary>Wo ein Spieler gerade hinschaut; danach richtet sich, was er hört.</summary>
    public struct Listener
    {
        public bool Active;
        public Vec2 Center;
        public float Span;
    }

    /// <summary>
    /// Verteilt Geräusche: nah am Blickpunkt und nah herangezoomt ist laut, aus der Adlerperspektive fast
    /// still. Mit Brillen bekommt jede ihre eigene Mischung, sonst spielt der normale Ausgang.
    /// </summary>
    public sealed class SoundDirector
    {
        private const float Master = 0.7f, MusicVolume = 0.35f;
        private readonly bool _mute;
        private readonly GlassesMixer _glasses;
        private readonly AudioSource _source, _music;
        private readonly Dictionary<(Sound, int), AudioClip> _clips = new Dictionary<(Sound, int), AudioClip>();
        /// <summary>Wann aus einem verstopften Haus wieder gemeckert wird (je Gebäude-Id).</summary>
        private readonly Dictionary<int, float> _moanIn = new Dictionary<int, float>();
        public readonly Listener[] Listeners = new Listener[2];
        private float _scan, _work, _scuffle;
        private bool _night;
        private readonly Dictionary<int, float> _rumbleIn = new Dictionary<int, float>();
        /// <summary>Meldet jedes angeforderte Geräusch, auch stumm (für den Selbsttest).</summary>
        public System.Action<Sound> Requested;
        /// <summary>Gähner mit Restzeit, damit abends nicht alle im selben Augenblick gähnen.</summary>
        private readonly List<(float wait, Vec2 at, int voice)> _yawns = new List<(float, Vec2, int)>();

        public SoundDirector(bool mute, bool glasses, GameObject host)
        {
            _mute = mute;
            if (mute) { AudioListener.volume = 0; return; }
            if (glasses) _glasses = new GlassesMixer();
            _source = host.AddComponent<AudioSource>();
            _music = host.AddComponent<AudioSource>();
            _music.clip = Clip(Sound.Music);
            _music.loop = true;
            _music.volume = MusicVolume;
            _music.Play();
        }

        public void Shutdown() => _glasses?.Dispose();

        // Windows verrät nicht, welches Tongerät zu welchem Spieler gehört.
        private const string SwapKey = "ton.tausch";
        private int _swap = PlayerPrefs.GetInt(SwapKey, 0);
        private int Speaker(int player) => _glasses.Count > 1 ? player ^ _swap : player;

        public bool CanSwap => _glasses != null && _glasses.Count > 1;

        public void SwapGlasses()
        {
            _swap ^= 1;
            PlayerPrefs.SetInt(SwapKey, _swap);
        }

        private AudioClip Clip(Sound s, int voice = 0)
        {
            if (_clips.TryGetValue((s, voice), out var c)) return c;
            var data = SoundBank.Get(s, voice);
            c = AudioClip.Create(s.ToString(), data.Length, 1, SoundBank.Rate, false);
            c.SetData(data, 0);
            return _clips[(s, voice)] = c;
        }

        private bool UsesGlasses => _glasses != null && _glasses.Count > 0;

        private float Loudness(int player, Vec2 at)
        {
            var l = Listeners[player];
            if (!l.Active) return 0;
            float near = Mathf.InverseLerp(l.Span * 0.8f, l.Span * 0.25f, Vec2.Distance(at, l.Center));
            float zoom = Mathf.InverseLerp(34f, 11f, l.Span);
            return near * Mathf.Lerp(0.06f, 1f, zoom);
        }

        /// <summary>Geräusch an einem Ort der Welt.</summary>
        public void At(Sound s, Vec2 at, float volume = 1f, int voice = 0)
        {
            Requested?.Invoke(s);
            if (_mute) return;
            if (UsesGlasses)
            {
                for (int p = 0; p < 2; p++)
                {
                    float v = Loudness(p, at) * volume * Master;
                    if (v > 0.02f) _glasses.Play(Speaker(p), SoundBank.Get(s, voice), v);
                }
                return;
            }
            float loud = Mathf.Max(Loudness(0, at), Loudness(1, at)) * volume * Master;
            if (loud > 0.02f) _source.PlayOneShot(Clip(s, voice), loud);
        }

        /// <summary>Bedienton oder Meldung für einen Spieler (-1 = beide).</summary>
        public void For(int player, Sound s, float volume = 1f, int voice = 0)
        {
            Requested?.Invoke(s);
            if (_mute) return;
            if (!UsesGlasses) { _source.PlayOneShot(Clip(s, voice), volume * Master); return; }
            for (int p = 0; p < 2; p++)
                if (player < 0 || player == p) _glasses.Play(Speaker(p), SoundBank.Get(s, voice), volume * Master);
        }

        public void Update(Simulation sim, bool playing, float dt)
        {
            if (_mute) return;
            if (_glasses != null)
            {
                _scan -= dt;
                if (_scan <= 0) { _scan = 3f; _glasses.Scan(); }
                for (int p = 0; p < 2; p++) _glasses.Music(p, SoundBank.Get(Sound.Music), MusicVolume * Master);
                _music.volume = UsesGlasses ? 0 : MusicVolume;
            }
            if (playing)
            {
                Complain(sim, dt);
                Rumble(sim, dt);
                bool night = DayCycle.IsNight(sim.Hour);
                if (_night && !night) For(-1, Sound.Morning);
                _night = night;
                Yawn(dt);
                Scuffle(sim, dt);
            }
            _work -= dt;
            if (!playing || _work > 0) return;
            _work = 0.16f;
            // Arbeitsgeräusche: ab und zu ein zufälliger fleißiger Errling.
            for (int i = 0; i < 4 && sim.Errlings.Count > 0; i++)
            {
                var e = sim.Errlings[Random.Range(0, sim.Errlings.Count)];
                if (e.IsAsleep) { if (Random.value < 0.08f) At(Sound.Snore, e.Position, 0.6f); continue; }
                if (e.Activity is GossipActivity) { if (Random.value < 0.3f) At(Sound.Babble, e.Position, 0.7f); continue; }
                if (!e.Working || Random.value > 0.45f) continue;
                switch (e.Job.Kind)
                {
                    case JobKind.Lumber: At(Sound.Chop, e.Position, 0.8f); break;
                    case JobKind.Mine: At(Sound.Pick, e.Position, 0.7f); break;
                    case JobKind.Build:
                    case JobKind.Workshop: At(Sound.Knock, e.Position, 0.6f); break;
                    case JobKind.Fish: if (Random.value < 0.15f) At(Sound.Splash, e.Position, 0.5f); break;
                }
            }
        }

        /// <summary>Wer wegen Warenstau nicht weiterarbeiten kann, meckert alle paar Sekunden.</summary>
        private void Complain(Simulation sim, float dt)
        {
            foreach (var b in sim.Buildings)
            {
                if (b.Faction != 0 || !b.Jammed) continue;
                _moanIn.TryGetValue(b.Id, out float wait);
                if ((wait -= dt) <= 0)
                {
                    var worker = sim.Errlings.Find(e => !e.Gone && e.HeldBy < 0 && e.Activity == null &&
                                                        e.Job.Kind == JobKind.Workshop && e.Job.Building == b);
                    if (worker != null) At(Sound.Moan, worker.Position, 0.9f, worker.Id);
                    wait = Random.Range(5f, 8f);
                }
                _moanIn[b.Id] = wait;
            }
        }

        /// <summary>Über eigenen Gewitterwolken grollt es ab und zu leise.</summary>
        private void Rumble(Simulation sim, float dt)
        {
            foreach (var b in sim.Buildings)
            {
                if (b.Faction != 0 || b.StuckSeconds < Balance.StuckCloudSeconds) continue;
                _rumbleIn.TryGetValue(b.Id, out float wait);
                if ((wait -= dt) <= 0)
                {
                    At(Sound.Thunder, b.Center, 0.7f);
                    wait = Random.Range(12f, 18f);
                }
                _rumbleIn[b.Id] = wait;
            }
        }

        private void Yawn(float dt)
        {
            for (int i = _yawns.Count - 1; i >= 0; i--)
            {
                var y = _yawns[i];
                y.wait -= dt;
                if (y.wait <= 0) { At(Sound.Yawn, y.at, 0.8f, y.voice); _yawns.RemoveAt(i); }
                else _yawns[i] = y;
            }
        }

        private void Scuffle(Simulation sim, float dt)
        {
            if ((_scuffle -= dt) > 0) return;
            var brawlers = sim.Errlings.FindAll(e => e.Job is FightJob f && f.Scuffling);
            if (brawlers.Count == 0) return;
            _scuffle = Random.Range(0.45f, 0.75f);
            var one = brawlers[Random.Range(0, brawlers.Count)];
            At(Sound.Scuffle, one.Position, 0.9f, one.Id);
        }

        /// <summary>Meldungen der Simulation vertonen.</summary>
        public void Handle(SimEvent ev)
        {
            switch (ev.Kind)
            {
                case SimEventKind.Splash: At(Sound.Splash, ev.Position); break;
                case SimEventKind.Giggle: At(Sound.Giggle, ev.Position); break;
                case SimEventKind.Grumble: At(Sound.Grumble, ev.Position); break;
                case SimEventKind.Scare: At(Sound.Eek, ev.Position); break;
                case SimEventKind.WakeUp: At(Sound.Pop, ev.Position); break;
                case SimEventKind.TreeFelled: At(Sound.Crumble, ev.Position, 0.5f); break;
                case SimEventKind.BuildingDestroyed: At(Sound.Crumble, ev.Position); break;
                case SimEventKind.BuildingPlaced: At(Sound.Pop, ev.Position); break;
                case SimEventKind.BuildingFinished:
                case SimEventKind.Upgrade: if (ev.Faction == 0) For(-1, Sound.Bell); break;
                case SimEventKind.Born: if (ev.Faction == 0) For(-1, Sound.Baby); break;
                case SimEventKind.Stork: At(Sound.Stork, ev.Position); break;
                case SimEventKind.Throw: At(Sound.Throw, ev.Position); break;
                case SimEventKind.Batter: At(Sound.Batter, ev.Target, 0.7f); break;
                case SimEventKind.Yawn: _yawns.Add((Random.Range(0f, 2.5f), ev.Position, ev.SubjectId)); break;
                case SimEventKind.Defeated: At(Sound.Grumble, ev.Position); break;
                case SimEventKind.Hurt: At(Sound.Hit, ev.Position, 0.6f); break;
                case SimEventKind.Trained: if (ev.Faction == 0) For(-1, Sound.Drill); break;
                case SimEventKind.Repaired: if (ev.Faction == 0) For(-1, Sound.Mended); break;
                case SimEventKind.Hungry: if (ev.Faction == 0) For(-1, Sound.Growl, 0.6f); break;
                case SimEventKind.Unpaid: if (ev.Faction == 0) For(-1, Sound.NoPay); break;
                case SimEventKind.PaySoon: if (ev.Faction == 0) For(-1, Sound.NoPay, 0.6f); break;
                case SimEventKind.Produced:
                case SimEventKind.Delivered: if (ev.Faction == 0) At(Sound.Done, ev.Position, 0.35f); break;
                case SimEventKind.Gold: if (ev.Faction == 0) For(-1, Sound.Coin); break;
                case SimEventKind.ShipHorn: At(Sound.Horn, ev.Position); break;
                case SimEventKind.Victory: For(-1, ev.Faction == 0 ? Sound.Fanfare : Sound.Grumble); break;
            }
        }
    }
}
