using System;
using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Was die Tafeln des Spielablaufs vom Spiel wissen und auslösen dürfen.</summary>
    public interface IGameFlow
    {
        Phase Phase { get; }
        MatchSettings Settings { get; }
        SoundDirector Sound { get; }
        bool BothPresent { get; }
        /// <summary>Siegreiche Partei der laufenden Partie.</summary>
        int Winner { get; }
        int FactionOf(int player);
        /// <summary>Zu einer anderen Tafel wechseln, ohne sonst etwas zu ändern.</summary>
        void GoTo(Phase phase);
        /// <summary>Die Tafeln haben sich geändert.</summary>
        void Refresh();
        void ShowTitle();
        void NewLandscape(int seed);
        /// <summary>Schaltet im Hauptmenü zur nächsten Sprache und merkt sie.</summary>
        void NextLanguage();
        void StartTutorial(int chapter);
        void StartMatch(Difficulty difficulty, bool versus);
        void TogglePause();
        void Toast(int player, string text, float seconds);
    }

    /// <summary>Die Tafeln für Start, Einrichtung, Pause, Ende und Rückfragen.</summary>
    public sealed class GameMenus
    {
        private readonly IGameFlow _flow;
        private (string question, Action yes)? _confirm;
        private bool _wantVersus;

        public GameMenus(IGameFlow flow) { _flow = flow; }

        /// <summary>Offene Rückfragen verfallen (neue Landschaft).</summary>
        public void Reset() => _confirm = null;

        private void Ask(string question, Action yes)
        {
            _confirm = (question, yes);
            _flow.Refresh();
        }

        private MenuEntry QuitEntry(string text) =>
            new MenuEntry(text, () => Ask(Loc.T("Wirklich beenden?"), Application.Quit)) { Apart = true };

        public (string title, string body, List<MenuEntry> entries)? Panel(int player)
        {
            if (_confirm.HasValue)
            {
                var (question, yes) = _confirm.Value;
                return (question, "", new List<MenuEntry>
                {
                    new MenuEntry(Loc.T("Nein, zurück"), () => { _confirm = null; _flow.Refresh(); }),
                    new MenuEntry(Loc.T("Ja"), () => { _confirm = null; _flow.Refresh(); yes(); }) { Apart = true }
                });
            }
            switch (_flow.Phase)
            {
                case Phase.Title:
                    return ("Errlings", "", new List<MenuEntry>
                    {
                        new MenuEntry(Loc.T("Tutorial"), () => _flow.GoTo(Phase.Lessons), true, IconKind.Signpost),
                        new MenuEntry(Loc.T("Einmal-Spiel"), () => _flow.GoTo(Phase.Setup), true, IconKind.Island),
                        new MenuEntry(Loc.F("Sprache: {0}", Loc.Name), _flow.NextLanguage),
                        QuitEntry(Loc.T("Beenden"))
                    });
                case Phase.Lessons:
                    var lessons = new List<MenuEntry>();
                    for (int i = 0; i < Play.Tutorial.Chapters.Length; i++)
                    {
                        int chapter = i;
                        lessons.Add(new MenuEntry($"{i + 1}. {Loc.T(Play.Tutorial.Chapters[i])}", () => _flow.StartTutorial(chapter)));
                    }
                    lessons.Add(new MenuEntry(Loc.T("Zurück"), () => _flow.GoTo(Phase.Title)) { Apart = true });
                    return (Loc.T("Tutorial"), Loc.T("Am besten der Reihe nach."), lessons);
                case Phase.Setup:
                    string together = Loc.T("Zusammen gegen den Computer"), against = Loc.T("Gegeneinander");
                    string goal = Loc.T("Vertreibt das Volk mit den roten Halstüchern,\nbevor es euch vertreibt!");
                    string duel = Loc.T("Jeder führt ein eigenes Volk.\nWer vertreibt wen?");
                    var setup = new List<MenuEntry>
                    {
                        new MenuEntry(Loc.T("Karte: ") + Name(_flow.Settings.Size), () =>
                        {
                            _flow.Settings.Size = (MapSize)(((int)_flow.Settings.Size + 1) % 3);
                            _flow.NewLandscape(_flow.Settings.Seed);
                        }),
                        new MenuEntry(_wantVersus ? against : together, () =>
                        {
                            _wantVersus = !_wantVersus;
                            _flow.Refresh();
                        }) { Reserve = new[] { together, against, goal, duel } },
                        // Bleibt auch gegeneinander stehen, damit die Tafel nicht ihre Größe ändert.
                        new MenuEntry(_wantVersus ? Loc.T("Kein Computergegner") : Loc.T("Gegner: ") + Loc.T(_flow.Settings.Difficulty.ToString()), () =>
                        {
                            _flow.Settings.Difficulty = (Difficulty)(((int)_flow.Settings.Difficulty + 1) % 3);
                            _flow.Refresh();
                        }, !_wantVersus)
                    };
                    setup.Add(new MenuEntry(Loc.T("Neue Landschaft"), () => _flow.NewLandscape(UnityEngine.Random.Range(1, 100000))));
                    setup.Add(new MenuEntry(Loc.T("Los geht's!"), () =>
                    {
                        if (_wantVersus && !_flow.BothPresent)
                            _flow.Toast(player, Loc.T("Gegeneinander braucht zwei Brillen."), 5f);
                        else _flow.StartMatch(_flow.Settings.Difficulty, _wantVersus);
                    }, true, IconKind.Hand) { Apart = true });
                    setup.Add(new MenuEntry(Loc.T("Zurück"), () => _flow.GoTo(Phase.Title)) { Apart = true });
                    return (Loc.T("Einmal-Spiel"), _wantVersus ? duel : goal, setup);
                case Phase.Paused:
                    var pause = new List<MenuEntry> { new MenuEntry(Loc.T("Weiterspielen"), _flow.TogglePause) };
                    var sound = _flow.Sound;
                    pause.Add(new MenuEntry(Loc.T("Musik"), null)
                    {
                        Value = () => sound.MusicLevel,
                        Slide = v => sound.MusicLevel = v
                    });
                    if (_flow.Sound.CanSwap)
                        pause.Add(new MenuEntry(Loc.T("Ton der Brillen tauschen"), () =>
                        {
                            _flow.Sound.SwapGlasses();
                            _flow.Sound.For(player, Audio.Sound.Chime); // Hörprobe auf dem neuen Gerät
                        }));
                    pause.Add(new MenuEntry(Loc.T("Partie abbrechen"), () => Ask(Loc.T("Partie abbrechen?"), _flow.ShowTitle)) { Apart = true });
                    pause.Add(QuitEntry(Loc.T("Spiel beenden")));
                    return (Loc.T("Pause"), "", pause);
                case Phase.Over:
                    bool won = _flow.Winner == _flow.FactionOf(player);
                    return (won ? Loc.T("Gewonnen!") : Loc.T("Verloren ..."),
                        !won ? Loc.T("Eure Errlinge sind davongelaufen.")
                        : _flow.Winner == 0 ? Loc.T("Die Roten haben das Weite gesucht.") : Loc.T("Die Blauen haben das Weite gesucht."),
                        new List<MenuEntry> { new MenuEntry(Loc.T("Zum Start"), _flow.ShowTitle), QuitEntry(Loc.T("Beenden")) });
                default: return null;
            }
        }

        private static string Name(MapSize s) => s == MapSize.Klein ? Loc.T("klein") : s == MapSize.Mittel ? Loc.T("mittel") : Loc.T("groß");
    }
}
