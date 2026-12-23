using System;
using System.Collections.Generic;
using Errlings.Sim;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>
    /// Führt Schritt für Schritt durch Bedienung und Wirtschaftskreislauf. Jeder Schritt wartet, bis einer
    /// der Spieler ihn ausgeführt hat (reine Erklärungen: „Weiter“). Überspringen geht immer.
    /// </summary>
    public sealed class Tutorial
    {
        private sealed class Step
        {
            public string Title, Text;
            public Func<bool> Done;
            public Action Enter;
        }

        private readonly Simulation _sim;
        private readonly PlayerController[] _players;
        private readonly Action _finish;
        private readonly List<Step> _steps = new List<Step>();
        private readonly Vector3[] _centers = new Vector3[2];
        private readonly float[] _spans = new float[2], _yaws = new float[2];
        private bool _tickled;
        private float _praise;
        private int _revision;

        public int Index { get; private set; }
        public int Count => _steps.Count;

        public Tutorial(Simulation sim, PlayerController[] players, Action finish)
        {
            _sim = sim;
            _players = players;
            _finish = finish;
            Script();
            Enter();
        }

        private void Add(string title, string text, Func<bool> done = null, Action enter = null) =>
            _steps.Add(new Step { Title = title, Text = text, Done = done, Enter = enter });

        private void Script()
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
            Add("Nachsehen", "Zeigt mit der Lupe auf einen Errling.\nSein Haar verrät die Laune schon von\nweitem: hängt es, ist er unzufrieden.",
                () => Any(p => p.Inspecting));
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
                () => _tickled, Distract);
            Add("Streng sein", "Mit der Faust droht ihr einem Errling.\nEr passt dann besser auf,\nist aber beleidigt.",
                () => _sim.Errlings.Exists(e => e.Faction == 0 && e.ThreatSeconds > 0));
            Add("Feierabend", "Im echten Spiel werden Errlinge müde,\ngehen heim und essen. Wohnhäuser geben\nBetten und Nachwuchs. Danach muss man\nmanche wieder an die Arbeit setzen.");
            Add("Gewitterwolken", "Eine Wolke über einem Haus heißt:\nDa klemmt etwas. Seht mit der Lupe nach,\nsonst laufen die Arbeiter davon.");
            Add("Gold und Kampf", "Ein Errling am Hafen verdient Gold.\nDamit wertet ihr das Rathaus auf und baut\nRaufschule und Wachturm. Raufbolde neben\ngegnerischen Häusern reißen sie ein.");
            Add("Geschafft!", "Jetzt könnt ihr ein Einmal-Spiel wagen.\nDer Menü-Knopf (Y) pausiert jederzeit.");
        }

        private bool Any(Func<PlayerController, bool> test)
        {
            foreach (var p in _players)
                if (p.Active && test(p)) return true;
            return false;
        }

        private bool Working(JobKind kind) => _sim.Errlings.Exists(e => e.Faction == 0 && e.Job.Kind == kind);

        private bool WorksAt(BuildingKind kind) => _sim.Errlings.Exists(e =>
            e.Faction == 0 && e.Job.Kind == JobKind.Workshop && e.Job.Building != null && e.Job.Building.Type.Kind == kind);

        private bool Has(BuildingKind kind, bool complete) =>
            _sim.Buildings.Exists(b => b.Faction == 0 && b.Type.Kind == kind && (b.IsComplete || !complete));

        private void Distract()
        {
            var e = _sim.Errlings.Find(x => x.Faction == 0 && x.Activity == null && x.HeldBy < 0 && !x.IsChild);
            if (e != null) _sim.Interrupt(e, new DaydreamActivity());
        }

        private void Enter()
        {
            _revision++;
            _tickled = false;
            _praise = 0;
            foreach (var p in _players)
            {
                _centers[p.Player] = p.View.Center;
                _spans[p.Player] = p.View.Span;
                _yaws[p.Player] = p.View.Yaw;
            }
            _steps[Index].Enter?.Invoke();
        }

        public void Next()
        {
            if (Index + 1 >= _steps.Count) { _finish(); return; }
            Index++;
            Enter();
        }

        public void OnEvent(SimEvent ev)
        {
            if (ev.Kind == SimEventKind.Giggle && ev.Faction == 0) _tickled = true;
        }

        /// <summary>True in dem Augenblick, in dem ein Schritt erledigt wurde.</summary>
        public bool Update(float dt)
        {
            var step = _steps[Index];
            if (_praise > 0)
            {
                if ((_praise -= dt) <= 0) Next();
                return false;
            }
            // Die Tagträumerei vergeht von selbst: dann träumt der Nächste.
            if (step.Enter != null && !_tickled &&
                !_sim.Errlings.Exists(e => e.Faction == 0 && e.Activity is DaydreamActivity)) step.Enter();
            if (step.Done == null || !step.Done()) return false;
            _praise = 1.5f;
            _revision++;
            return true;
        }

        public (string title, string body, List<MenuEntry> entries, int revision) Panel()
        {
            var step = _steps[Index];
            var entries = new List<MenuEntry>();
            if (_praise <= 0)
                entries.Add(new MenuEntry(Index + 1 == _steps.Count ? "Fertig" : step.Done == null ? "Weiter" : "Überspringen", Next));
            string title = _praise > 0 ? "Prima!" : $"{Index + 1}/{_steps.Count}  {step.Title}";
            return (title, step.Text, entries, _revision);
        }
    }
}
