using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Lieferfaden spannen: erst das liefernde, dann das empfangende Haus.</summary>
    public sealed class RopeTool : PlayerTool
    {
        private Building _ropeFrom;
        /// <summary>Der Faden am Zeiger (für den Mitspieler) oder null.</summary>
        public GameObject Line { get; private set; }

        public RopeTool(IToolUser user) : base(user) { }

        public override void Cancel()
        {
            _ropeFrom = null;
            if (Line != null) Object.Destroy(Line);
        }

        public override string Use(in ToolAim aim)
        {
            var ground = aim.Ground;
            var building = aim.Building;
            bool down = aim.Down;
            if (_ropeFrom != null && _ropeFrom.Destroyed) _ropeFrom = null;
            if (Line != null) Object.Destroy(Line);
            Line = null;
            if (_ropeFrom == null)
            {
                if (building == null || building.Faction != User.Faction)
                {
                    if (down) User.Refuse();
                    return Loc.T("Trigger auf das Gebäude, das liefern soll");
                }
                if (down) _ropeFrom = building;
                return Loc.T("von: ") + building.Type.Name;
            }
            Line = User.Scene.Rope(User.Scene.Terrain.World(_ropeFrom.Door), ground);
            FloatingPanel.SetLayer(Line, User.Layer);
            if (building == null || building.Faction != User.Faction || building == _ropeFrom)
            {
                if (down) User.Refuse();
                return Loc.T("... wohin?");
            }
            if (down)
            {
                if (User.Game.Execute(new SetDeliveryRoute(User.Faction, _ropeFrom.Id, building.Id))) User.Record(Deed.Roped);
                User.Sound.For(User.Player, Sound.Chime);
                _ropeFrom = null;
                Object.Destroy(Line);
                User.Toast(Loc.T("Faden gespannt. Ein Bote trägt die Waren dorthin."));
                return "";
            }
            return Loc.T("nach: ") + building.Type.Name;
        }
    }
}
