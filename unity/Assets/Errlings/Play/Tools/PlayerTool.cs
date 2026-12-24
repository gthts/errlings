using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Was ein Werkzeug von dem Spieler braucht, der es führt.</summary>
    public interface IToolUser
    {
        int Player { get; }
        int Layer { get; }
        int Faction { get; }
        /// <summary>Ebene für Symbole in der Welt: gegeneinander sieht sie nur, wer sie auslöst.</summary>
        int EffectLayer { get; }
        Simulation Game { get; }
        WorldView Scene { get; }
        PlayerView View { get; }
        Transform Root { get; }
        SoundDirector Sound { get; }
        bool TriggerHeld { get; }
        void Record(Deed deed);
        /// <summary>Das geht gerade nicht: Fehlerton und Verbotszeichen.</summary>
        void Refuse(Vec2? at = null);
        void Toast(string text, float seconds = 4f);
        void SetCursor(IconKind kind);
        /// <summary>Menü öffnen; ohne Ankerpunkt schwebt es über der Kartenmitte.</summary>
        void ShowMenu(FloatingPanel panel, Vector3? at);
        void CloseMenu();
    }

    /// <summary>Wohin der Wand in diesem Bild zeigt.</summary>
    public struct ToolAim
    {
        public Vector3 Ground;
        public Ray Ray;
        public Vec2 Spot;
        /// <summary>Errling unter dem Zeiger (nicht, solange einer in der Hand ist).</summary>
        public Errling Errling;
        public Building Building;
        public bool Down, Up;
    }

    /// <summary>Ein Werkzeug. Neue Werkzeuge kommen als weitere Klasse dazu, ohne den Spieler zu ändern.</summary>
    public abstract class PlayerTool
    {
        protected readonly IToolUser User;
        protected PlayerTool(IToolUser user) { User = user; }

        /// <summary>Benutzt das Werkzeug und liefert den Hinweis am Zeiger.</summary>
        public abstract string Use(in ToolAim aim);
        /// <summary>Frisch gewählt.</summary>
        public virtual void Selected() { }
        /// <summary>Angefangenes verwerfen.</summary>
        public virtual void Cancel() { }
    }
}
