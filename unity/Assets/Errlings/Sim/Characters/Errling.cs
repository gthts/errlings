using System.Collections.Generic;

namespace Errlings.Sim
{
    public enum Trait { Tierliebhaber, Tratschtante, Schreckhaft, Traeumer, Fleissig, Schlafmuetze, Fruehaufsteher, Naschkatze, Kitzlig, Sensibel }

    public enum Feeling { Gluecklich, Zufrieden, Gelangweilt, Genervt, Traurig, Veraengstigt, Abgelenkt, Muede }

    public static class Traits
    {
        public static string Name(Trait t)
        {
            switch (t)
            {
                case Trait.Tierliebhaber: return Loc.T("tierlieb");
                case Trait.Tratschtante: return Loc.T("verrückt nach Tratsch");
                case Trait.Schreckhaft: return Loc.T("schreckhaft");
                case Trait.Traeumer: return Loc.T("verträumt");
                case Trait.Fleissig: return Loc.T("fleißig");
                case Trait.Schlafmuetze: return Loc.T("Schlafmütze");
                case Trait.Fruehaufsteher: return Loc.T("Frühaufsteher");
                case Trait.Naschkatze: return Loc.T("Naschkatze");
                case Trait.Kitzlig: return Loc.T("kitzlig");
                default: return Loc.T("sensibel");
            }
        }

        public static string Name(Feeling f)
        {
            switch (f)
            {
                case Feeling.Gluecklich: return Loc.T("glücklich");
                case Feeling.Zufrieden: return Loc.T("zufrieden");
                case Feeling.Gelangweilt: return Loc.T("gelangweilt");
                case Feeling.Genervt: return Loc.T("genervt");
                case Feeling.Traurig: return Loc.T("traurig");
                case Feeling.Veraengstigt: return Loc.T("verängstigt");
                case Feeling.Abgelenkt: return Loc.T("abgelenkt");
                default: return Loc.T("müde");
            }
        }
    }

    /// <summary>
    /// Ein Bewohner. Hält nur Zustand; Verhalten steckt in <see cref="Job"/> (was er tun soll),
    /// <see cref="Activity"/> (was ihn gerade davon abhält) und den Systemen.
    /// </summary>
    public sealed class Errling
    {
        public const float MaxHealth = 30f;

        public readonly int Id;
        /// <summary>Nummer in den Namenslisten.</summary>
        public readonly int NameId;
        public string Name => Names.Get(NameId);
        public readonly Trait Trait;
        public readonly int Faction;

        public Vec2 Position;
        /// <summary>Blickrichtung als Zielpunkt-Differenz.</summary>
        public Vec2 Facing = new Vec2(0, -1);
        /// <summary>0..100</summary>
        public float Mood = 75f;
        /// <summary>Gearbeitete Spielstunden seit dem letzten Schlaf.</summary>
        public float Tiredness;
        /// <summary>Spielstunden ununterbrochen in derselben Art Arbeit.</summary>
        public float Monotony;
        public float Health = MaxHealth;
        public bool IsFighter;
        /// <summary>Sekunden, die der letzte Sold noch reicht (nur Raufbolde).</summary>
        public float PaidSeconds = Balance.PaySeconds;
        /// <summary>Sekunden, die der Proviant noch reicht.</summary>
        public float RationSeconds;
        /// <summary>Sekunden bis erwachsen (0 = erwachsen).</summary>
        public float ChildSeconds;
        /// <summary>Sekunden, in denen eine Drohung nachwirkt.</summary>
        public float ThreatSeconds;
        /// <summary>Sekunden, in denen ein Gerücht im Kopf kreist.</summary>
        public float RumorSeconds;
        public float PokeCooldown;
        public float SinceHit = 999f;
        public int ScareCount;
        /// <summary>Wann ihm zuletzt gedroht wurde.</summary>
        internal readonly List<float> Frights = new List<float>();
        /// <summary>Sekunden, die er noch vor Angst davonläuft.</summary>
        public float FearSeconds;
        /// <summary>Sekunden, in denen er sich nach einer Drohung nicht davonzulaufen traut.</summary>
        public float CowedSeconds;
        /// <summary>Die letzte Arbeit, zu der ihn eine Drohung zurückschickt.</summary>
        internal Job LastJob;

        /// <summary>Vergisst alle Drohungen und hört auf davonzulaufen (Tutorial).</summary>
        public void Forgive()
        {
            Frights.Clear();
            FearSeconds = 0;
            if (Activity is PanicActivity) { Activity = null; Path = null; }
        }

        /// <summary>Drohungen, die ihm noch in den Knochen stecken.</summary>
        public int RecentFrights(float time) => Frights.FindAll(t => time - t < Balance.FrightWindow).Count;
        /// <summary>Noch eine Drohung, und er läuft weg.</summary>
        public bool IsWary(float time) => RecentFrights(time) >= Balance.FrightsToFlee - 1;

        public Good Carried;
        public int CarriedCount;

        public Job Job = new IdleJob();
        /// <summary>Unterbrechung (Schlaf, Ablenkung); null = arbeitet am Job.</summary>
        public Activity Activity;
        /// <summary>Wer ihn gerade in der Hand hält (Spielernummer) oder -1.</summary>
        public int HeldBy = -1;
        public bool Gone;
        /// <summary>Steht oben auf dem Wachturm: unerreichbar, solange der Turm steht.</summary>
        public bool InTower;
        /// <summary>So lange bleibt ein Geweckter auf den Beinen, auch wenn es Nacht ist.</summary>
        public float AwakeSeconds;

        /// <summary>Bewegungszustand, gepflegt von <see cref="Simulation.MoveTowards"/>.</summary>
        internal List<Vec2> Path;
        internal Vec2 PathGoal;
        internal int PathIndex;
        public bool Moving;
        /// <summary>True während sichtbar gearbeitet wird (für Animation und Geräusche).</summary>
        public bool Working;

        public Errling(int id, int name, Trait trait, int faction, Vec2 position)
        {
            Id = id; NameId = name; Trait = trait; Faction = faction; Position = position;
        }

        public bool IsChild => ChildSeconds > 0;
        public bool IsAsleep => Activity is SleepActivity s && s.Asleep;
        public bool CanFight => !IsChild && HeldBy < 0 && !Gone;

        public Feeling Feeling
        {
            get
            {
                if (Activity is PanicActivity) return Feeling.Veraengstigt;
                if (Activity != null && Activity.IsDistraction) return Feeling.Abgelenkt;
                if (Tiredness > Balance.WorkHoursUntilTired - 1f) return Feeling.Muede;
                if (Mood < 25) return Feeling.Traurig;
                if (Mood < 45) return Feeling.Genervt;
                if (Monotony > Balance.BoredAfterHours) return Feeling.Gelangweilt;
                return Mood >= 70 ? Feeling.Gluecklich : Feeling.Zufrieden;
            }
        }

        /// <summary>Arbeitstempo als Faktor (1 = normal).</summary>
        public float Efficiency
        {
            get
            {
                float f = 0.6f + Mood / 100f * 0.6f;
                if (Trait == Trait.Fleissig) f *= 1.15f;
                if (ThreatSeconds > 0) f *= 1.4f;
                if (RumorSeconds > 0) f *= 0.75f;
                if (Tiredness > Balance.WorkHoursUntilTired) f *= 0.6f;
                return f;
            }
        }

        public void ChangeMood(float delta)
        {
            Mood = Mood + delta;
            if (Mood > 100) Mood = 100;
            if (Mood < 0) Mood = 0;
        }
    }
}
