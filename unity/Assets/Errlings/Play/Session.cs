using System.Collections.Generic;
using Errlings.Sim;
using Errlings.View;

namespace Errlings.Play
{
    /// <summary>Was ein Spieler an Meldungen bekommt, samt Sperrzeiten, damit sie nicht prasseln.</summary>
    public sealed class Notices
    {
        public readonly List<Alert> Alerts = new List<Alert>();
        public float Alarm, Warning, Defeat, Desert;

        public void Tick(float seconds)
        {
            Alarm -= seconds;
            Warning -= seconds;
            Defeat -= seconds;
            Desert -= seconds;
            for (int i = Alerts.Count - 1; i >= 0; i--)
                if ((Alerts[i].Left -= seconds) <= 0) Alerts.RemoveAt(i);
        }

        /// <summary>Merkt einen Ort vor, auf den der Spieler hingewiesen wird.</summary>
        public void Raise(IconKind icon, Vec2 at)
        {
            var old = Alerts.Find(a => a.Icon == icon && Vec2.Distance(a.At, at) < 8f);
            if (old == null)
            {
                if (Alerts.Count >= Alert.Most) Alerts.RemoveAt(0);
                Alerts.Add(old = new Alert { Icon = icon });
            }
            old.At = at;
            old.Left = 6f;
        }
    }

    /// <summary>
    /// Eine Welt, in der gespielt wird. Gemeinsam und gegeneinander gibt es eine; im Tutorial zu zweit
    /// hat jeder Spieler seine eigene.
    /// </summary>
    public sealed class Session
    {
        public Simulation Sim;
        public WorldView World;
        public AiController Ai;
        public Tutorial Tutorial;
        /// <summary>Ratgeber je Partei, soweit ein Mensch sie führt.</summary>
        public readonly Advisor[] Advisors = new Advisor[2];
        /// <summary>Welche Spieler in dieser Welt sind (Bit je Spieler).</summary>
        public int Players = 3;

        /// <summary>Die Spieler, die in dieser Welt die Partei führen (Bit je Spieler).</summary>
        public int Owners(bool versus, int faction) => versus ? Players & (1 << faction) : faction == 0 ? Players : 0;
    }
}
