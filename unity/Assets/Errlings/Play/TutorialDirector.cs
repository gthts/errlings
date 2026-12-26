using System;
using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Was die Tutorial-Leitung vom Spiel braucht.</summary>
    public interface ITutorialStage
    {
        bool Playing { get; }
        /// <summary>Ist jemand an diesem Platz?</summary>
        bool Present(int player);
        /// <summary>Alle Welten verwerfen und mit einer frischen Übungswelt beginnen.</summary>
        void ResetWorlds();
        /// <summary>Eine weitere Übungswelt, noch nicht eingereiht.</summary>
        /// <param name="otherSide">Am anderen Rathaus und in der anderen Farbe.</param>
        Session CreateLessonWorld(bool otherSide);
        void Play();
        void Refresh();
        void ClearAlerts(int player);
        void ShowTitle();
        void StartTutorial(int chapter);
    }

    /// <summary>
    /// Richtet die Tutorials ein: allein in einem Dorf, zu zweit in zweien, auch wenn der zweite erst später
    /// dazukommt; Kapitelwechsel und Aufhören je Spieler.
    /// </summary>
    public sealed class TutorialDirector
    {
        private readonly ITutorialStage _stage;
        private readonly List<Session> _sessions;
        private readonly PlayerController[] _players;
        private int _soloPlayer;

        public TutorialDirector(ITutorialStage stage, List<Session> sessions, PlayerController[] players)
        {
            _stage = stage;
            _sessions = sessions;
            _players = players;
        }

        public void Start(int chapter)
        {
            _stage.ResetWorlds();
            _soloPlayer = !_stage.Present(0) && _stage.Present(1) ? 1 : 0;
            _stage.Play();
            if (_stage.Present(0) && _stage.Present(1))
            {
                _sessions.Add(_stage.CreateLessonWorld(true));
                for (int p = 0; p < 2; p++) _sessions[p].Players = 1 << p;
            }
            for (int i = 0; i < _sessions.Count; i++) Teach(i, chapter);
            _stage.Refresh();
            Debug.Log(Loc.F("Tutorial {0}: {1}", chapter + 1, (_sessions.Count > 1 ? Loc.T("zwei Dörfer") : Loc.T("ein Dorf"))));
        }

        /// <summary>Kommt während des Tutorials der zweite Spieler dazu, bekommt er sein eigenes Dorf.</summary>
        public void Join()
        {
            if (_sessions.Count > 1 || !_stage.Playing || _sessions[0].Tutorial == null || !_stage.Present(0) || !_stage.Present(1)) return;
            int newcomer = 1 - _soloPlayer;
            // Spieler 1 gehört immer die erste Welt: Kommt er erst jetzt, rückt die vorhandene nach hinten.
            // Auf die Seite, die noch frei ist.
            var own = _stage.CreateLessonWorld(true);
            if (newcomer == 1) _sessions.Add(own);
            else _sessions.Insert(0, own);
            for (int p = 0; p < 2; p++) _sessions[p].Players = 1 << p;
            Teach(newcomer, _sessions[1 - newcomer].Tutorial.Chapter);
            _players[_soloPlayer].Toast(Loc.T("Der zweite Spieler ist da und spielt auf seiner eigenen Karte. Mit X schaut ihr euch zu."), 8f);
            Debug.Log("Tutorial: zweiter Spieler dazugekommen, zwei Dörfer");
        }

        /// <summary>Richtet in einer Welt das Dorf eines Kapitels ein und beginnt die Lektionen.</summary>
        private void Teach(int index, int chapter)
        {
            var s = _sessions[index];
            if (chapter == 1) Scenario.TradingVillage(s.Sim);
            if (chapter == 2) Scenario.Stronghold(s.Sim);
            if (chapter == 3) Scenario.Homestead(s.Sim);
            var hall = s.Sim.TownHall(0).Center;
            var learner = _players[_sessions.Count > 1 ? index : _soloPlayer];
            if (_sessions.Count > 1) learner.Reset(new Vec2(hall.X, hall.Y - 1));
            else foreach (var p in _players) p.Reset(new Vec2(hall.X, hall.Y - 1));
            // Jedes Tutorial hat genau einen Lernenden.
            // Die Welt kann ihren Platz noch wechseln (später Dazugekommene): erst beim Aufruf nachschlagen.
            s.Tutorial = new Tutorial(chapter, s.Sim, new[] { learner }, () => Leave(_sessions.IndexOf(s)),
                next => Continue(_sessions.IndexOf(s), next), _sessions.Count > 1);
            s.Tutorial.OtherBusy = () => OtherBusy(_sessions.IndexOf(s));
        }

        /// <summary>Nur die eigene Welt wechselt das Kapitel; der andere bleibt, wo er ist.</summary>
        private void Continue(int index, int chapter)
        {
            if (_sessions.Count == 1) { _stage.StartTutorial(chapter); return; }
            var old = _sessions[index];
            _players[index].Reset(new Vec2(0, 0));
            old.World.Destroy();
            _sessions[index] = _stage.CreateLessonWorld(old.Sim.Settings.OtherSide);
            _sessions[index].Players = 1 << index;
            _stage.ClearAlerts(index);
            Teach(index, chapter);
        }

        /// <summary>
        /// Lernt der andere noch? Die Brille genügt: Ein abgelegter Controller bricht sein Tutorial nicht ab.
        /// </summary>
        private bool OtherBusy(int index) =>
            _sessions.Count > 1 && _sessions[1 - index].Tutorial != null && _stage.Present(1 - index);

        /// <summary>Wer fertig ist, schaut zu, bis auch der andere fertig ist.</summary>
        private void Leave(int index)
        {
            _sessions[index].Tutorial = null;
            if (!OtherBusy(index)) { _stage.ShowTitle(); return; }
            _players[index].Spectating = true;
            _players[index].Toast(Loc.T("Fertig! Du schaust jetzt dem anderen zu. X halten zeigt dein Dorf."), 8f);
        }
    }
}
