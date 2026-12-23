using Errlings.Sim;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Teil 1: Bedienung und der Kreislauf vom Baum bis zum Brot.</summary>
    public sealed partial class Tutorial
    {
        private bool _tickled;

        public void OnEvent(SimEvent ev)
        {
            if (ev.Kind == SimEventKind.Giggle && ev.Faction == 0) _tickled = true;
        }

        private void Distract()
        {
            var e = _sim.Errlings.Find(x => x.Faction == 0 && x.Activity == null && x.HeldBy < 0 && !x.IsChild);
            if (e != null) _sim.Interrupt(e, new DaydreamActivity());
        }

        private void Basics()
        {
            Add("Willkommen!", "Die kleinen Wesen mit den grünen Haaren\nsind eure Errlinge. Ich zeige euch,\nwie man sie versorgt.\nZielt auf „Weiter“ und drückt den Trigger.");
            Add("Umsehen", "Bewegt den Stick:\ndie Karte verschiebt sich.",
                () => Any(p => (p.View.Center - _centers[p.Player]).magnitude > 3f));
            Add("Karte ziehen", "Zeigt mit der Hand auf eine freie Stelle,\nhaltet den Trigger und zieht.",
                () => Any(p => (p.View.Center - _centers[p.Player]).magnitude > 3f));
            Add("Stick umschalten", "Drückt auf den Stick. Oben rechts steht\ndann „Drehen + Zoom“.",
                () => Any(p => p.Turning));
            Add("Näher und weiter", "Stick nach oben holt euch heran,\nnach unten hebt euch in die Höhe.",
                () => Any(p => Mathf.Abs(Mathf.Log(p.View.Span / _spans[p.Player])) > 0.25f));
            Add("Drehen", "Stick nach links oder rechts\ndreht die Karte.",
                () => Any(p => Mathf.Abs(Mathf.DeltaAngle(p.View.Yaw, _yaws[p.Player])) > 30f));
            Add("Zurück zum Verschieben", "Drückt noch einmal auf den Stick.",
                () => Any(p => !p.Turning));
            Add("Holz", "Greift einen Errling (Trigger halten)\nund setzt ihn auf einen Baum.\nX springt zu einem, der nichts tut.",
                () => Working(JobKind.Lumber));
            Add("Steine", "Setzt einen zweiten Errling\nauf einen grauen Felsen.", () => Working(JobKind.Mine));
            Add("Werkzeug wählen", "Tasten 1 und 2 blättern durch die\nWerkzeuge. Bleibt bei der Lupe stehen,\nnach zwei Sekunden habt ihr sie.",
                () => Any(p => p.Tool == Tool.Lens));
            Add("Nachsehen", "Zeigt fünf Sekunden lang mit der Lupe\nauf denselben Errling. Sein Haar verrät\ndie Laune: hängt es, ist er unzufrieden.",
                () => Any(p => p.LookedAtErrling >= LookSeconds)).Keep = () => { foreach (var p in _players) p.LookGoal = LookSeconds; };
            Add("Ein Feld planen", "Wählt das Werkzeug Bauplan,\ndann „Feld“, und setzt es\nauf eine freie Wiese.",
                () => Has(BuildingKind.Field, false));
            Add("Material holen", "Eine Baustelle braucht Material.\nSetzt einen Errling auf das Rathaus:\nEr wird Bote und trägt Waren.",
                () => Working(JobKind.Carrier) || Has(BuildingKind.Field, true));
            Add("Bauen", "Setzt einen Errling (Hand-Werkzeug)\nauf die Baustelle, bis das Feld fertig ist.",
                () => Has(BuildingKind.Field, true));
            Add("Korn", "Setzt einen Errling auf das Feld.\nEr baut Getreide an.", () => WorksAt(BuildingKind.Field));
            Add("Sägewerk", "Plant ein Sägewerk und baut es.\nDer Bote bringt das Material,\nein Errling auf der Baustelle baut.",
                () => Has(BuildingKind.Sawmill, true));
            Add("Bretter", "Setzt einen Errling ins Sägewerk.\nDer Bote bringt ihm Stämme.", () => WorksAt(BuildingKind.Sawmill));
            Add("Bäckerei", "Jetzt könnt ihr eine Bäckerei\nplanen und bauen.", () => Has(BuildingKind.Bakery, true));
            Add("Brot", "Setzt einen Errling in die Bäckerei.\nAus Korn wird Brot: Damit ist der\nKreislauf geschlossen!",
                () => WorksAt(BuildingKind.Bakery));
            Add("Abgelenkt!", "Ein Errling träumt vor sich hin.\nWählt den Zeigefinger und kitzelt ihn.\nX bringt euch hin.",
                () => _tickled);
            var dream = _steps[_steps.Count - 1];
            dream.Enter = Distract;
            // Die Tagträumerei vergeht von selbst: dann träumt der Nächste.
            dream.Keep = () =>
            {
                if (!_tickled && !_sim.Errlings.Exists(e => e.Faction == 0 && e.Activity is DaydreamActivity)) Distract();
            };
            Add("Streng sein", "Mit der Faust droht ihr einem Errling.\nEr passt dann besser auf,\nist aber beleidigt.",
                () => _sim.Errlings.Exists(e => e.Faction == 0 && e.ThreatSeconds > 0));
            Add("Grundlagen geschafft!", "Ihr kennt jetzt die Grundlagen.\nTeil 2 zeigt Engpässe und Handel,\nTeil 3 Streit und Türme.");
        }
    }
}
