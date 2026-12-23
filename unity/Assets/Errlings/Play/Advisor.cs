using System;
using System.Collections.Generic;
using Errlings.Sim;

namespace Errlings.Play
{
    /// <summary>Gibt Ratschläge, wenn die Lage danach ist: jeden höchstens einmal, mit Abstand.</summary>
    public sealed class Advisor
    {
        private readonly List<(Func<Simulation, bool> when, string text)> _tips = new List<(Func<Simulation, bool>, string)>
        {
            (s => s.Time > 12, "Hand-Werkzeug: Errling halten und auf Baum, Fels oder Wasser setzen."),
            (s => s.Time > 55, "Mit dem Bauplan (Taste 1/2) Felder und ein Sägewerk anlegen."),
            (s => s.Buildings.Exists(b => b.Faction == 0 && !b.IsComplete && !b.HasAllMaterials),
                "Baustellen brauchen Material: einen Errling aufs Rathaus setzen, er wird Bote."),
            (s => s.Errlings.Exists(e => e.Faction == 0 && e.Activity != null && e.Activity.IsDistraction),
                "Abgelenkt! Schnell mit dem Zeigefinger kitzeln, dann arbeitet er weiter."),
            (s => s.Errlings.Exists(e => e.Faction == 0 && e.IsAsleep), "Errlinge schlafen nach langer Arbeit. Das ist normal."),
            (s => s.Errlings.Exists(e => e.Faction == 0 && e.Mood < 45),
                "Hängende Haare heißen schlechte Laune: kitzeln oder andere Arbeit geben."),
            (s => s.Buildings.Exists(b => b.Faction == 0 && b.StuckSeconds > Balance.StuckCloudSeconds),
                "Gewitterwolke: Mit der Lupe nachsehen, was dem Haus fehlt."),
            (s => s.Time > 420 && s.TownHall(0)?.Level == 1,
                "Ein Errling am Hafen verdient Gold. Damit lässt sich das Rathaus aufwerten."),
            (s => s.TownHall(0)?.Level == 2, "Neu: Raufschule und Wachturm. Zeit, an die Roten zu denken!")
        };
        private float _pause;

        public string Next(Simulation sim, float dt)
        {
            if ((_pause -= dt) > 0) return null;
            for (int i = 0; i < _tips.Count; i++)
            {
                if (!_tips[i].when(sim)) continue;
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
