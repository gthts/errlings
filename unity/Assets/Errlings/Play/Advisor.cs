using System;
using System.Collections.Generic;
using Errlings.Sim;

namespace Errlings.Play
{
    /// <summary>Gibt Ratschläge, wenn die Lage danach ist: jeden höchstens einmal, mit Abstand.</summary>
    public sealed class Advisor
    {
        private readonly List<(Func<Simulation, int, bool> when, string text)> _tips = new List<(Func<Simulation, int, bool>, string)>
        {
            ((s, f) => s.Time > 12, Loc.T("Hand-Werkzeug: Errling halten und auf Baum, Fels oder Wasser setzen.")),
            ((s, f) => s.Time > 55, Loc.T("Mit dem Bauplan (Taste 1/2) Felder und ein Sägewerk anlegen.")),
            ((s, f) => s.Buildings.Exists(b => b.Faction == f && !b.IsComplete && !b.HasAllMaterials),
                Loc.T("Baustellen brauchen Material: einen Errling aufs Rathaus setzen, er wird Bote.")),
            ((s, f) => s.Errlings.Exists(e => e.Faction == f && e.Activity != null && e.Activity.IsDistraction),
                Loc.T("Abgelenkt! Schnell mit dem Zeigefinger kitzeln, dann arbeitet er weiter.")),
            ((s, f) => s.Errlings.Exists(e => e.Faction == f && e.IsAsleep), Loc.T("Errlinge schlafen nach langer Arbeit. Das ist normal.")),
            ((s, f) => s.Errlings.Exists(e => e.Faction == f && e.Mood < 45),
                Loc.T("Gelbe Haare heißen schlechte Laune: kitzeln oder andere Arbeit geben.")),
            ((s, f) => s.Buildings.Exists(b => b.Faction == f && b.StuckSeconds > Balance.StuckCloudSeconds),
                Loc.T("Gewitterwolke: Mit der Lupe nachsehen, was dem Haus fehlt.")),
            ((s, f) => s.Time > 420 && s.TownHall(f)?.Level == 1,
                Loc.T("Ein Errling am Hafen verdient Gold. Damit lässt sich das Rathaus aufwerten.")),
            ((s, f) => s.TownHall(f)?.Level == 2, Loc.T("Neu: Raufschule und Wachturm. Zeit, an die Nachbarn zu denken!"))
        };
        private float _pause;
        private readonly int _faction;

        public Advisor(int faction) => _faction = faction;

        public string Next(Simulation sim, float dt)
        {
            if ((_pause -= dt) > 0) return null;
            for (int i = 0; i < _tips.Count; i++)
            {
                if (!_tips[i].when(sim, _faction)) continue;
                var text = _tips[i].text;
                _tips.RemoveAt(i);
                _pause = 22f;
                return text;
            }
            _pause = 1f;
            return null;
        }
    }
}
