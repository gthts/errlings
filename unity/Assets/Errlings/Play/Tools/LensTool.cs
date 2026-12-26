using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Lupe: Karte über Errling oder Haus und Zählen, wie lange hingesehen wird.</summary>
    public sealed class LensTool : PlayerTool
    {
        private readonly LookTracker _look;
        private readonly CardHolder _card;
        private readonly System.Func<float> _goal;
        private int _target;

        public LensTool(IToolUser user, LookTracker look, CardHolder card, System.Func<float> goal) : base(user)
        {
            _look = look;
            _card = card;
            _goal = goal;
        }

        /// <summary>Zeigt die Karte gerade einen eigenen Errling?</summary>
        public bool Inspecting { get; private set; }
        public void BeginFrame() => Inspecting = false;
        public override void Cancel() => _target = 0;

        public override string Use(in ToolAim aim)
        {
            var sim = User.Game;
            var errling = aim.Errling;
            var building = aim.Building;
            if (aim.Down) _target = errling != null ? errling.Id : 0;
            // Gezählt wird nur, worauf wirklich gezeigt wird, nicht die festgehaltene Karte.
            if (errling != null && errling.Faction == User.Faction) _look.Point(errling.Id);
            else if (errling == null && building != null && building.Faction == User.Faction) _look.Point(building);
            var shown = errling ?? sim.FindErrling(_target);
            if (shown != null)
            {
                bool own = shown.Faction == User.Faction;
                Inspecting = own;
                _card.Show(shown.Name, own ? Descriptions.Describe(sim, shown) : Loc.T("gehört zum Gegner\nist ") + Traits.Name(shown.Feeling),
                    User.Scene.Terrain.World(shown.Position) + Vector3.up * 1.6f);
                // Der Balken sitzt über der Karte, damit man sie dabei lesen kann.
                float goal = _goal();
                bool wanted = errling != null && errling.Faction == User.Faction && goal > 0 && _look.ErrlingSeconds < goal;
                _card.Panel.Progress(wanted ? _look.ErrlingSeconds / goal : -1, Loc.T("Weiter draufhalten"));
                return "";
            }
            if (building != null)
                _card.Show(building.Type.Name, building.Faction == User.Faction ? Descriptions.Describe(sim, building)
                    : Loc.F("gehört zum Gegner\nZustand {0} %", $"{100 * building.Health / building.Type.Health:0}"),
                    User.Scene.Terrain.World(building.Center) + Vector3.up * 1.5f);
            return "";
        }
    }
}
