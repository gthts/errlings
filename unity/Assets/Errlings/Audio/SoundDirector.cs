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
        private const float FadeSeconds = 1.5f;
        /// <summary>Die aufgenommene Musik ist von sich aus lauter als die gerechnete Spieluhr.</summary>
        private const float TitleVolume = 0.2f;
        private readonly bool _mute;
        private readonly GlassesMixer _glasses;
        private readonly AudioSource _source, _music;
        private readonly Dictionary<(Sound, int), AudioClip> _clips = new Dictionary<(Sound, int), AudioClip>();
        public readonly Listener[] Listeners = new Listener[2];
        private float _scan;

        /// <summary>Was je Welt gemerkt wird.</summary>
        private sealed class Ambience
        {
            public float Work, Scuffle;
            public bool Night;
            /// <summary>Wann aus einem verstopften Haus wieder gemeckert bzw. gegrollt wird (je Gebäude-Id).</summary>
            public float MoanGap, UhohGap;
            public readonly Dictionary<int, float> Moan = new Dictionary<int, float>(), Rumble = new Dictionary<int, float>();
            /// <summary>Gähner mit Restzeit, damit abends nicht alle im selben Augenblick gähnen.</summary>
            public readonly List<(float wait, Vec2 at, int voice)> Yawns = new List<(float, Vec2, int)>();
        }

        private readonly Dictionary<Simulation, Ambience> _worlds = new Dictionary<Simulation, Ambience>();
        private Ambience _here = new Ambience();
        private int _audience = 3;
        private bool _versus;

        /// <summary>Ab jetzt geht es um diese Welt und die Spieler darin (Bit je Spieler).</summary>
        public void Focus(Simulation sim, int players, bool versus)
        {
            if (!_worlds.TryGetValue(sim, out _here)) _worlds[sim] = _here = new Ambience();
            _audience = players;
            _versus = versus;
        }

        public void Forget() => _worlds.Clear();

        /// <summary>Die Spieler, denen die Partei hier gehört.</summary>
        private int Owners(int faction) => _versus ? _audience & (1 << faction) : faction == 0 ? _audience : 0;

        /// <summary>Meldet jedes angeforderte Geräusch, auch stumm (für den Selbsttest).</summary>
        public System.Action<Sound> Requested;

        public SoundDirector(bool mute, bool glasses, GameObject host)
        {
            _mute = mute;
            if (mute) { AudioListener.volume = 0; return; }
            if (glasses) _glasses = new GlassesMixer();
            _source = host.AddComponent<AudioSource>();
            _music = host.AddComponent<AudioSource>();
            _music.loop = true;
        }

        public void Shutdown() => _glasses?.Dispose();

        // Windows verrät nicht, welches Tongerät zu welchem Spieler gehört.
        private const string SwapKey = "ton.tausch";
        private int _swap = PlayerPrefs.GetInt(SwapKey, 0);
        private int Speaker(int player) => _glasses.Count > 1 ? player ^ _swap : player;

        private const string MusicKey = "ton.musik";
        private float _musicLevel = PlayerPrefs.GetFloat(MusicKey, 0.5f);

        /// <summary>Lautstärke der Hintergrundmusik, 0 bis 1; die Mitte ist die Vorgabe.</summary>
        public float MusicLevel
        {
            get => _musicLevel;
            set
            {
                _musicLevel = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicKey, _musicLevel);
            }
        }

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
        public void At(Sound s, Vec2 at, float volume = 1f, int voice = 0) => At(_audience, s, at, volume, voice);

        private void At(int players, Sound s, Vec2 at, float volume = 1f, int voice = 0)
        {
            if (players == 0) return;
            Requested?.Invoke(s);
            if (_mute) return;
            if (UsesGlasses)
            {
                for (int p = 0; p < 2; p++)
                {
                    if ((players & (1 << p)) == 0) continue;
                    float v = Loudness(p, at) * volume * Master;
                    if (v > 0.02f) _glasses.Play(Speaker(p), SoundBank.Get(s, voice), v);
                }
                return;
            }
            float loud = Mathf.Max((players & 1) != 0 ? Loudness(0, at) : 0, (players & 2) != 0 ? Loudness(1, at) : 0) * volume * Master;
            if (loud > 0.02f) _source.PlayOneShot(Clip(s, voice), loud);
        }

        /// <summary>Bedienton oder Meldung für einen Spieler (-1 = alle in dieser Welt).</summary>
        public void For(int player, Sound s, float volume = 1f, int voice = 0)
        {
            Requested?.Invoke(s);
            if (_mute) return;
            if (!UsesGlasses) { _source.PlayOneShot(Clip(s, voice), volume * Master); return; }
            for (int p = 0; p < 2; p++)
                if (player < 0 ? (_audience & (1 << p)) != 0 : player == p) _glasses.Play(Speaker(p), SoundBank.Get(s, voice), volume * Master);
        }

        /// <summary>Vor der Partie (Start, Lektionswahl, Einrichtung) läuft die Startmusik.</summary>
        public bool AtStart;
        /// <summary>In der Welt ist gerade Nacht.</summary>
        public bool AtNight;

        public Sound Track => AtStart ? Sound.TitleMusic : AtNight ? Sound.MusicNight : Sound.Music;

        private Sound _playing;
        private float _fade = 1;

        /// <summary>Musik und Tongeräte; einmal je Bild.</summary>
        public void Update(float dt)
        {
            if (_mute) return;
            // Ein anderes Stück wird erst leise ausgeblendet.
            bool change = _music.clip == null || _playing != Track;
            _fade = Mathf.Clamp01(_fade + (change ? -dt : dt) / FadeSeconds);
            if (change && (_fade <= 0 || _music.clip == null))
            {
                _playing = Track;
                _music.clip = Clip(_playing);
                _music.Play();
            }
            float volume = (_playing == Sound.TitleMusic ? TitleVolume : MusicVolume) * _fade * MusicLevel * 2f;
            _music.volume = UsesGlasses ? 0 : volume;
            if (_glasses != null)
            {
                _scan -= dt;
                if (_scan <= 0) { _scan = 3f; _glasses.Scan(); }
                for (int p = 0; p < 2; p++) _glasses.Music(p, SoundBank.Get(_playing), volume * Master);
            }
        }

        /// <summary>Geräusche der Welt, auf die <see cref="Focus"/> zeigt.</summary>
        public void Ambient(Simulation sim, bool playing, float dt)
        {
            if (_mute) return;
            if (playing)
            {
                Complain(sim, dt);
                Rumble(sim, dt);
                bool night = DayCycle.IsNight(sim.Hour);
                if (_here.Night && !night) For(-1, Sound.Morning);
                _here.Night = night;
                Yawn(dt);
                Scuffle(sim, dt);
            }
            _here.Work -= dt;
            if (!playing || _here.Work > 0) return;
            _here.Work = 0.16f;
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
                    case JobKind.Fish: if (Random.value < 0.15f) At(Sound.Splash, e.Position, 0.25f); break;
                }
            }
        }

        /// <summary>
        /// Wer wegen Warenstau nicht weiterarbeiten kann, meckert ab und zu: je Haus alle halbe Minute, und auch
        /// bei vielen klemmenden Häusern nie öfter als alle zwölf Sekunden.
        /// </summary>
        private void Complain(Simulation sim, float dt)
        {
            _here.MoanGap -= dt;
            foreach (var b in sim.Buildings)
            {
                if (Owners(b.Faction) == 0 || !b.Jammed) continue;
                _here.Moan.TryGetValue(b.Id, out float wait);
                if ((wait -= dt) <= 0 && _here.MoanGap <= 0)
                {
                    _here.MoanGap = 12f;
                    var worker = sim.Errlings.Find(e => !e.Gone && e.HeldBy < 0 && e.Activity == null &&
                                                        e.Job.Kind == JobKind.Workshop && e.Job.Building == b);
                    if (worker != null) At(Owners(b.Faction), Sound.Moan, worker.Position, 0.9f, worker.Id);
                    wait = Random.Range(25f, 40f);
                }
                _here.Moan[b.Id] = wait;
            }
        }

        /// <summary>Über eigenen Gewitterwolken grollt es ab und zu leise.</summary>
        private void Rumble(Simulation sim, float dt)
        {
            _here.UhohGap -= dt;
            foreach (var b in sim.Buildings)
            {
                if (Owners(b.Faction) == 0) continue;
                if (b.StuckSeconds < Balance.StuckCloudSeconds) { _here.Rumble.Remove(b.Id); continue; }
                if (!_here.Rumble.TryGetValue(b.Id, out float wait))
                {
                    // Eine neue Wolke: erst „oh-oh“, das Grollen folgt.
                    if (_here.UhohGap <= 0)
                    {
                        Tell(Owners(b.Faction), Sound.Uhoh, 0.7f);
                        _here.UhohGap = 20f;
                    }
                    wait = 3f;
                }
                if ((wait -= dt) <= 0)
                {
                    At(Owners(b.Faction), Sound.Thunder, b.Center, 0.7f);
                    wait = Random.Range(12f, 18f);
                }
                _here.Rumble[b.Id] = wait;
            }
        }

        private void Yawn(float dt)
        {
            for (int i = _here.Yawns.Count - 1; i >= 0; i--)
            {
                var y = _here.Yawns[i];
                y.wait -= dt;
                if (y.wait <= 0) { At(Sound.Yawn, y.at, 0.8f, y.voice); _here.Yawns.RemoveAt(i); }
                else _here.Yawns[i] = y;
            }
        }

        private void Scuffle(Simulation sim, float dt)
        {
            if ((_here.Scuffle -= dt) > 0) return;
            var brawlers = sim.Errlings.FindAll(e => e.Job is FightJob f && f.Scuffling);
            if (brawlers.Count == 0) return;
            _here.Scuffle = Random.Range(0.45f, 0.75f);
            var one = brawlers[Random.Range(0, brawlers.Count)];
            At(Sound.Scuffle, one.Position, 0.9f, one.Id);
        }

        private void Tell(int players, Sound s, float volume = 1f)
        {
            for (int p = 0; p < 2; p++)
                if ((players & (1 << p)) != 0) For(p, s, volume);
        }

        /// <summary>Meldungen der Simulation vertonen.</summary>
        public void Handle(SimEvent ev)
        {
            switch (ev.Kind)
            {
                case SimEventKind.Splash: At(Sound.Splash, ev.Position, 0.45f); break;
                // Wer selbst kitzelt, hört es vom Werkzeug, auch von weit weg.
                case SimEventKind.Giggle: if (Owners(ev.Faction) == 0) At(Sound.Giggle, ev.Position); break;
                case SimEventKind.Grumble: At(Sound.Grumble, ev.Position); break;
                case SimEventKind.Scare: At(Sound.Eek, ev.Position); break;
                case SimEventKind.WakeUp: At(Sound.PopWake, ev.Position); break;
                case SimEventKind.TreeFelled: At(Sound.Crumble, ev.Position, 0.5f); break;
                case SimEventKind.BuildingDestroyed: At(Sound.Crumble, ev.Position); break;
                case SimEventKind.BuildingPlaced: At(Sound.PopSite, ev.Position); break;
                case SimEventKind.BuildingFinished:
                case SimEventKind.Upgrade: Tell(Owners(ev.Faction), Sound.Bell); break;
                case SimEventKind.Born: Tell(Owners(ev.Faction), Sound.Baby); break;
                case SimEventKind.Stork: At(Sound.Stork, ev.Position); break;
                case SimEventKind.Throw: At(Sound.Throw, ev.Position); break;
                case SimEventKind.Batter: At(Sound.Batter, ev.Target, 0.7f); break;
                case SimEventKind.Yawn: _here.Yawns.Add((Random.Range(0f, 2.5f), ev.Position, ev.SubjectId)); break;
                case SimEventKind.Defeated: At(Sound.Grumble, ev.Position); break;
                case SimEventKind.Hurt: At(Sound.Hit, ev.Position, 0.6f); break;
                case SimEventKind.Trained: Tell(Owners(ev.Faction), Sound.Drill); break;
                case SimEventKind.Repaired: Tell(Owners(ev.Faction), Sound.Mended); break;
                case SimEventKind.FoodLow:
                case SimEventKind.Hungry: Tell(Owners(ev.Faction), Sound.Growl, 0.6f); break;
                case SimEventKind.Unpaid: Tell(Owners(ev.Faction), Sound.NoPay); break;
                case SimEventKind.PaySoon: Tell(Owners(ev.Faction), Sound.NoPay, 0.6f); break;
                case SimEventKind.Produced:
                case SimEventKind.Delivered: At(Owners(ev.Faction), Sound.Done, ev.Position, 0.35f); break;
                case SimEventKind.Gold: Tell(Owners(ev.Faction), Sound.Coin); break;
                case SimEventKind.ShipHorn: At(Sound.HornCaravan, ev.Position); break;
                case SimEventKind.Victory:
                    if (!_versus) { For(-1, ev.Faction == 0 ? Sound.Fanfare : Sound.Grumble); break; }
                    For(ev.Faction, Sound.Fanfare);
                    For(1 - ev.Faction, Sound.Grumble);
                    break;
            }
        }
    }
}
