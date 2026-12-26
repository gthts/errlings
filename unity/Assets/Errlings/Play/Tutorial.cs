using System;
using System.Collections.Generic;
using Errlings.Sim;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>
    /// Führt Schritt für Schritt durch ein Thema. Jeder Schritt wartet, bis einer der Spieler ihn ausgeführt
    /// hat (reine Erklärungen: „Weiter“). Zu zweit hat jeder sein eigenes Tutorial in seiner
    /// eigenen Welt; teilen sich doch zwei eine Welt, führt jeder die Bedienschritte selbst aus. Überspringen geht immer. Die Lektionen der drei Teile stehen in
    /// den Dateien Tutorial.*.cs.
    /// </summary>
    public sealed partial class Tutorial
    {
        public static readonly string[] Chapters = { "Grundlagen", "Handel und Engpässe", "Streit und Türme", "Launen und Feierabend" };
        /// <summary>So lange muss die Lupe auf demselben Errling oder Haus bleiben.</summary>
        public const float LookSeconds = 5f, BuildingLookSeconds = 3f;
        /// <summary>So lange will eine neue Tafel gelesen werden; der Selbsttest verkürzt das.</summary>
        public static float ReadSeconds = 3.5f;
        private float _reading;
        /// <summary>Lesepause: Nichts, was die Spieler tun, erfüllt jetzt schon die Aufgabe.</summary>
        public bool Reading => _reading > 0;
        /// <summary>Übriger Anteil der Lesepause, 0 bis 1.</summary>
        public float ReadingLeft => Reading ? Mathf.Clamp01(_reading / ReadSeconds) : 0;

        private sealed class Step
        {
            public string Title, Text;
            public Func<bool> Done;
            /// <summary>Gesetzt bei Bedienschritten: gilt für jeden Spieler einzeln.</summary>
            public Func<PlayerController, bool> Each;
            /// <summary>Einmal beim Betreten.</summary>
            public Action Enter;
            /// <summary>Jeden Takt, solange der Schritt offen ist.</summary>
            public Action Keep;
            /// <summary>Beim Überspringen: nachholen, was spätere Schritte brauchen.</summary>
            public Action Skip;
            /// <summary>Nur sinnvoll mit zwei Spielern; allein wird der Schritt ausgelassen.</summary>
            public bool Pairs;
        }

        private readonly Simulation _sim;
        private readonly PlayerController[] _players;
        private readonly Action _finish;
        private readonly Action<int> _continue;
        private readonly List<Step> _steps = new List<Step>();
        private readonly float[] _spans = new float[2], _yaws = new float[2];
        /// <summary>Die Aufgabe ist erfüllt; die Tafel bleibt mit Haken stehen, bis jemand „Weiter“ drückt.</summary>
        public bool Solved { get; private set; }
        /// <summary>Wer den laufenden Bedienschritt schon geschafft hat.</summary>
        private readonly bool[] _passed = new bool[2];
        private int _revision;
        /// <summary>Über alle Tutorials eindeutig: sonst bliebe nach einem Neustart die alte Tafel stehen.</summary>
        private static int _serial;
        /// <summary>Spielt noch jemand mit (in seiner eigenen Welt)?</summary>
        private readonly bool _pairs;

        public int Chapter { get; }
        public int Index { get; private set; }
        public int Count => _steps.Count;

        private int _powerFrom = int.MaxValue;
        /// <summary>Ab der Erklärung zeigt auch das Tutorial den Kräftebalken.</summary>
        public bool ShowsPowerBar => Index >= _powerFrom;
        /// <summary>Lernt der andere noch in seinem eigenen Dorf? Dann schaut man nach dem Ende zu.</summary>
        public Func<bool> OtherBusy;

        public Tutorial(int chapter, Simulation sim, PlayerController[] players, Action finish, Action<int> next, bool pairs)
        {
            Chapter = chapter;
            _sim = sim;
            _players = players;
            _finish = finish;
            _continue = next;
            _pairs = pairs;
            if (chapter == 0) Basics();
            else if (chapter == 1) Trading();
            else if (chapter == 2) Fighting();
            else Moods();
            if (!_pairs) _steps.RemoveAll(s => s.Pairs);
            Enter();
        }

        private Step Add(string title, string text, Func<bool> done = null)
        {
            var step = new Step { Title = title, Text = text, Done = done };
            _steps.Add(step);
            return step;
        }

        private static Step With(Step step, Action instead)
        {
            step.Skip = instead;
            return step;
        }

        private void Each(Action<PlayerController> act)
        {
            foreach (var p in _players) act(p);
        }

        /// <summary>Erledigt die laufende Aufgabe anstelle des Spielers, ohne weiterzublättern.</summary>
        public void DoItForThem() => _steps[Index].Skip?.Invoke();

        /// <summary>Ist der Stand der Welt so, wie die laufende Aufgabe ihn verlangt? (für Tests)</summary>
        public bool Fulfilled => _steps[Index].Each != null || (_steps[Index].Done?.Invoke() ?? true);
        public string StepTitle => _steps[Index].Title;

        private Step Personal(string title, string text, Func<PlayerController, bool> each)
        {
            var step = Add(title, text);
            step.Each = each;
            step.Done = () =>
            {
                bool all = true, someone = false;
                foreach (var p in _players)
                {
                    if (!p.Active) continue;
                    someone = true;
                    if (!_passed[p.Player] && each(p)) { _passed[p.Player] = true; p.LookGoal = 0; _revision = ++_serial; }
                    all &= _passed[p.Player];
                }
                return someone && all;
            };
            return step;
        }

        /// <summary>Den Fortschritt beim Hinsehen bekommt nur, wer den Schritt noch vor sich hat.</summary>
        private void AskToLook()
        {
            foreach (var p in _players) p.LookGoal = _passed[p.Player] ? 0 : LookSeconds;
        }

        private bool Waiting(Func<PlayerController, bool> test)
        {
            foreach (var p in _players)
                if (p.Active && !_passed[p.Player] && test(p)) return true;
            return false;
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

        private Building Own(BuildingKind kind) => _sim.Buildings.Find(b => b.Faction == 0 && b.Type.Kind == kind);

        /// <summary>Alle Spieler schauen dorthin; das Ziel liegt etwas hinter der Mitte, frei von der Tafel.</summary>
        private void Show(Vec2 place, float span = 16f)
        {
            foreach (var p in _players)
            {
                var target = new Vector3(place.X, p.View.Center.y, place.Y);
                var toPlayer = p.Eye - target;
                toPlayer.y = 0;
                p.View.Center = target + toPlayer.normalized * (span * 0.15f);
                p.View.Span = span;
            }
        }

        private void Enter()
        {
            _revision = ++_serial;
            Solved = false;
            _reading = ReadSeconds;
            var step = _steps[Index];
            step.Enter?.Invoke();
            foreach (var p in _players)
            {
                _spans[p.Player] = p.View.Span;
                _yaws[p.Player] = p.View.Yaw;
                p.ForgetDeeds();
                p.LookGoal = 0;
                _passed[p.Player] = false;
            }
        }

        public void Next()
        {
            if (Index + 1 >= _steps.Count) { _finish(); return; }
            Index++;
            Enter();
        }

        private void SkipStep()
        {
            if (_steps[Index].Skip != null)
            {
                DoItForThem();
                Each(p => p.Toast(Loc.T("Übersprungen: Das habe ich für dich erledigt."), 3f));
            }
            Next();
        }

        /// <summary>True in dem Augenblick, in dem ein Schritt erledigt wurde.</summary>
        public bool Update(float dt)
        {
            var step = _steps[Index];
            if (Solved) return false;
            step.Keep?.Invoke();
            if (_reading > 0)
            {
                _reading -= dt;
                return false;
            }
            if (step.Done == null || !step.Done()) return false;
            Solved = true;
            foreach (var p in _players) p.LookGoal = 0;
            _revision = ++_serial;
            return true;
        }

        /// <summary>Wer selbst die roten Halstücher trägt, hat blaue Nachbarn.</summary>
        private string Neighbours(string text) =>
            _sim.Settings.OtherSide ? text.Replace(Loc.T("Roten"), Loc.T("Blauen")).Replace(Loc.T("roten"), Loc.T("blauen")) : text;

        public (string title, string body, List<MenuEntry> entries, int revision, bool solved) Panel()
        {
            var step = _steps[Index];
            var entries = new List<MenuEntry>();
            bool last = Index + 1 == _steps.Count;
            if (last && Chapter + 1 < Chapters.Length)
                entries.Add(new MenuEntry(Loc.T("Weiter mit Teil ") + (Chapter + 2), () => _continue(Chapter + 1)));
            if (last) entries.Add(new MenuEntry(OtherBusy?.Invoke() == true ? Loc.T("Zuschauen") : Loc.T("Zum Start"), _finish));
            else if (step.Done == null || Solved) entries.Add(new MenuEntry(Loc.T("Weiter"), Next));
            else entries.Add(new MenuEntry(Loc.T("Überspringen"), SkipStep));
            return ($"{Index + 1}/{_steps.Count}  {Neighbours(step.Title)}", Neighbours(step.Text), entries, _revision, Solved);
        }
    }
}
