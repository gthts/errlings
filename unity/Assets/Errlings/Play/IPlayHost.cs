using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Sim;
using Errlings.View;

namespace Errlings.Play
{
    /// <summary>In welcher Welt ein Spieler steht und was er vom anderen sehen darf.</summary>
    public interface IPlayWorlds
    {
        /// <summary>Die Welt, in der der Spieler spielt, und welche Partei er führt.</summary>
        Simulation SimOf(int player);
        WorldView WorldOf(int player);
        int FactionOf(int player);
        /// <summary>Darf man Blick und Zeiger des anderen sehen? Gegeneinander nicht.</summary>
        bool CanSee { get; }
        /// <summary>Hat jeder seine eigene Welt?</summary>
        bool Separate { get; }
    }

    /// <summary>Die Tafeln, die der Spielablauf einem Spieler vorlegt.</summary>
    public interface IPlayPanels
    {
        /// <summary>Tafel des Spielablaufs (Start, Pause, Ende) oder null.</summary>
        (string title, string body, List<MenuEntry> entries)? GamePanel(int player);
        /// <summary>Ändert sich, wenn die Spielablauf-Tafel neu aufgebaut werden muss.</summary>
        int PanelRevision { get; }
        /// <summary>Stehende Tutorial-Tafel, die das Spielen nicht sperrt, oder null.</summary>
        (string title, string body, List<MenuEntry> entries, int revision, bool solved)? LessonPanel(int player);
        /// <summary>
        /// Eine neue Tafel will gelesen werden: Solange bewirken die Spieler nichts. Übriger Anteil, 0 bis 1.
        /// </summary>
        float ReadingLeft(int player);
        /// <summary>Will das Tutorial dieses Spielers den Kräftebalken zeigen?</summary>
        bool ShowsPowerBar(int player);
    }

    /// <summary>Alles, was ein <see cref="PlayerController"/> vom Spiel braucht.</summary>
    public interface IPlayHost : IPlayWorlds, IPlayPanels
    {
        IReadOnlyList<Alert> Alerts(int player);
        SoundDirector Sound { get; }
        /// <summary>True, solange die Partie läuft (nicht Startmenü, Pause oder Ende).</summary>
        bool Playing { get; }
        void TogglePause();
    }
}
