using Errlings.Sim;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Teil 1: Bedienung und der Kreislauf vom Baum bis zum Brot.</summary>
    public sealed partial class Tutorial
    {
        private void Distract()
        {
            var e = _sim.Errlings.Find(x => x.Faction == 0 && x.Activity == null && x.HeldBy < 0 && !x.IsChild);
            if (e != null) _sim.Interrupt(e, new DaydreamActivity());
        }

        /// <summary>Sorgt dafür, dass so viele Errlinge ohne Arbeit herumstehen, die Y finden kann.</summary>
        private void LeaveIdle(int count)
        {
            bool Grown(Errling e) => e.Faction == 0 && !e.IsChild && e.HeldBy < 0 && e.Activity == null;
            int missing = count - _sim.Errlings.FindAll(e => Grown(e) && e.Job.Kind == JobKind.Idle).Count;
            foreach (var e in _sim.Errlings.FindAll(e => Grown(e) && e.Job.Kind != JobKind.Idle))
            {
                if (missing-- <= 0) return;
                _sim.SetJob(e, new IdleJob());
            }
        }

        private void Basics()
        {
            Personal(Loc.T("Zwei Welten"), Loc.T("Jeder spielt auf seiner eigenen Karte.\nWas du tust, ändert beim anderen nichts.\nSpieler 1 (blau) hat heller Tag,\nSpieler 2 (rot) hat Abend.\nDen anderen siehst du nur, solange du\nX hältst: seine Karte und seinen Zeiger."),
                p => (p.Deeds & Deed.Peeked) != 0).Pairs = true;
            Add(Loc.T("Willkommen!"), Loc.T("Die kleinen Wesen mit den grünen Haaren\nsind eure Errlinge. Ich zeige euch,\nwie man sie versorgt.\nZielt auf „Weiter“ und drückt den Trigger."));
            Add(Loc.T("Der orangene Rahmen"), Loc.T("Eine neue Aufgabe trägt zuerst einen\norangenen Rahmen, der langsam abläuft.\nSolange zählt nichts, was ihr tut:\nLest in Ruhe, ohne euch zu verklicken."));
            Personal(Loc.T("Umsehen"), Loc.T("Bewegt den Stick:\ndie Karte verschiebt sich."),
                p => p.StickPanned > 3f);
            Personal(Loc.T("Karte ziehen"), Loc.T("Zeigt mit der Hand auf eine freie Stelle,\nhaltet den Trigger und zieht."),
                p => p.Dragged > 3f);
            With(Personal(Loc.T("Stick umschalten"), Loc.T("Drückt auf den Stick. Das Zeichen in der\nEcke rechts wird zum Kreispfeil."),
                p => p.Turning), () => Each(p => p.SetTurning(true)));
            Personal(Loc.T("Näher und weiter"), Loc.T("Stick nach oben holt euch heran,\nnach unten hebt euch in die Höhe."),
                p => Mathf.Abs(Mathf.Log(p.View.Span / _spans[p.Player])) > 0.25f);
            Personal(Loc.T("Drehen"), Loc.T("Stick nach links oder rechts\ndreht die Karte."),
                p => Mathf.Abs(Mathf.DeltaAngle(p.View.Yaw, _yaws[p.Player])) > 30f);
            With(Personal(Loc.T("Zurück zum Verschieben"), Loc.T("Drückt noch einmal auf den Stick."),
                p => !p.Turning), () => Each(p => p.SetTurning(false)));
            With(Personal(Loc.T("Holz"), Loc.T("Greift einen Errling (Trigger halten)\nund setzt ihn auf einen Baum."),
                p => (p.Deeds & Deed.PlacedLumberjack) != 0), () => Gather(JobKind.Lumber, NodeKind.Tree));
            var idle = Personal(Loc.T("Untätige finden"), Loc.T("Wer soll als Nächstes ran? Drückt Y: Die Ansicht springt zu\neinem, der nichts tut. Noch einmal Y zeigt den\nnächsten."),
                p => (p.Deeds & Deed.FoundIdle) != 0);
            idle.Enter = () => LeaveIdle(2);
            // Gibt der andere ihnen inzwischen Arbeit, muss trotzdem jemand zu finden sein.
            idle.Keep = () => { if (Waiting(p => true)) LeaveIdle(1); };
            With(Add(Loc.T("Steine"), Loc.T("Setzt einen zweiten Errling\nauf einen grauen Felsen."), () => Working(JobKind.Mine)), () => Gather(JobKind.Mine, NodeKind.Rock));
            With(Personal(Loc.T("Werkzeug wählen"), Loc.T("Tasten 1 und 2 blättern durch die\nWerkzeuge. Bleibt bei der Lupe stehen,\nnach zwei Sekunden habt ihr sie."),
                p => p.Tool == Tool.Lens), () => Each(p => p.SelectTool(Tool.Lens)));
            Personal(Loc.T("Nachsehen"), Loc.T("Zeigt fünf Sekunden lang mit der Lupe\nauf denselben Errling. Gelbes Haar\nheißt: Er ist unzufrieden."),
                p => p.LookedAtErrling >= LookSeconds).Keep = AskToLook;
            With(Add(Loc.T("Ein Feld planen"), Loc.T("Wählt das Werkzeug Bauplan,\ndann „Feld“, und setzt es\nauf eine freie Wiese."),
                () => Has(BuildingKind.Field, false)), () => Plot(BuildingKind.Field));
            With(Add(Loc.T("Material holen"), Loc.T("Eine Baustelle braucht Material.\nSetzt einen Errling auf das Rathaus:\nEr wird Bote und trägt Waren.\nMehrere Boten tragen mehr."),
                () => Working(JobKind.Carrier) || Has(BuildingKind.Field, true)), () => Fetch());
            With(Add(Loc.T("Bauen"), Loc.T("Setzt einen Errling (Hand-Werkzeug)\nauf die Baustelle, bis das Feld fertig ist.\nZu zweit geht es schneller: Setzt ruhig\nnoch einen dazu."),
                () => Has(BuildingKind.Field, true)), () => Ensure(BuildingKind.Field));
            With(Add(Loc.T("Korn"), Loc.T("Setzt einen Errling auf das Feld.\nEr baut Getreide an."), () => WorksAt(BuildingKind.Field)), () => Staff(BuildingKind.Field));
            With(Add(Loc.T("Sägewerk"), Loc.T("Plant ein Sägewerk und baut es.\nDer Bote bringt das Material,\nein Errling auf der Baustelle baut."),
                () => Has(BuildingKind.Sawmill, true)), () => Ensure(BuildingKind.Sawmill));
            With(Add(Loc.T("Bretter"), Loc.T("Setzt einen Errling ins Sägewerk.\nDer Bote bringt ihm Stämme."), () => WorksAt(BuildingKind.Sawmill)), () => Staff(BuildingKind.Sawmill));
            With(Add(Loc.T("Bäckerei"), Loc.T("Jetzt könnt ihr eine Bäckerei\nplanen und bauen."), () => Has(BuildingKind.Bakery, true)), () => Ensure(BuildingKind.Bakery));
            With(Add(Loc.T("Brot"), Loc.T("Setzt einen Errling in die Bäckerei.\nAus Korn wird Brot: Damit ist der\nKreislauf geschlossen!"),
                () => WorksAt(BuildingKind.Bakery)), () => Staff(BuildingKind.Bakery));
            var dream = Personal(Loc.T("Abgelenkt!"), Loc.T("Ein Errling träumt vor sich hin.\nWählt den Zeigefinger und kitzelt ihn.\nY bringt euch hin."),
                p => (p.Deeds & Deed.Poked) != 0);
            dream.Skip = () => Settle(_sim.Errlings.Find(e => e.Faction == 0 && e.Activity is DaydreamActivity));
            dream.Enter = Distract;
            // Die Tagträumerei vergeht von selbst: dann träumt der Nächste.
            dream.Keep = () =>
            {
                if (Waiting(p => true) && !_sim.Errlings.Exists(e => e.Faction == 0 && e.Activity is DaydreamActivity)) Distract();
            };
            Personal(Loc.T("Streng sein"), Loc.T("Ein Tipp mit der Faust: Er schafft mehr\nund geht zurück an die Arbeit. Dreimal\nkurz nacheinander, und er läuft weg."),
                p => (p.Deeds & Deed.Threatened) != 0);
            Personal(Loc.T("Überblick"), Loc.T("Taste B zeigt „Unser Volk“: wer was tut,\nLaune und Vorräte. Oben links zeigen\nSonne und Mond die Tageszeit."),
                p => (p.Deeds & Deed.SawOverview) != 0);
            Add(Loc.T("Grundlagen geschafft!"), Loc.T("Ihr kennt jetzt die Grundlagen.\nTeil 2 zeigt Engpässe und Handel,\nTeil 3 Streit und Türme."));
        }
    }
}
