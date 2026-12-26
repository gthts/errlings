using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Bauplan wählen, als Schemen über die Karte führen und absetzen.</summary>
    public sealed class BuildTool : PlayerTool
    {
        private BuildingKind? _placing;
        /// <summary>Der Schemen (für den Mitspieler) oder null.</summary>
        public GameObject Preview { get; private set; }

        public BuildTool(IToolUser user) : base(user) { }

        public override void Selected() => OpenMenu();

        public override void Cancel()
        {
            _placing = null;
            if (Preview != null) Object.Destroy(Preview);
        }

        private void OpenMenu()
        {
            var sim = User.Game;
            var entries = new List<MenuEntry>();
            foreach (var type in BuildingCatalog.All)
            {
                if (!type.Buildable) continue;
                var kind = type.Kind;
                entries.Add(new MenuEntry(Descriptions.BuildEntry(sim, User.Faction, type), () => StartPlacing(kind),
                    sim.IsUnlocked(kind, User.Faction)));
            }
            foreach (var entry in entries) entry.Hold = true;
            User.ShowMenu(new FloatingPanel(User.Root, User.Layer, Loc.T("Was bauen wir?"), "", entries), null);
        }

        private void StartPlacing(BuildingKind kind)
        {
            _placing = kind;
            if (Preview != null) Object.Destroy(Preview);
            Preview = MeshBuilder.Spawn("vorschau", Models.Building(kind, User.Game.ColorOf(User.Faction)), User.Root, Style.Ghost);
            FloatingPanel.SetLayer(Preview, User.Layer);
        }

        public override string Use(in ToolAim aim)
        {
            var spot = aim.Spot;
            bool down = aim.Down;
            if (_placing == null)
            {
                if (down) OpenMenu();
                return Loc.T("Trigger: Bauplan öffnen");
            }
            var sim = User.Game;
            var type = BuildingCatalog.Get(_placing.Value);
            var origin = new Vec2(spot.X - type.Size / 2f + 0.5f, spot.Y - type.Size / 2f + 0.5f).ToCell();
            bool far = !sim.InBuildReach(User.Faction, type.Kind, origin);
            bool fits = !far && sim.CanPlace(type.Kind, origin);
            var center = new Vec2(origin.X + type.Size / 2f, origin.Y + type.Size / 2f);
            Preview.transform.position = User.Scene.Terrain.World(center);
            bool poor = fits && sim.PoorSoil(type.Kind, origin);
            var block = new MaterialPropertyBlock();
            block.SetColor("_Tint", !fits ? new Color(1f, 0.55f, 0.55f, 0.55f)
                : poor ? new Color(1f, 0.82f, 0.35f, 0.65f) : new Color(0.75f, 1f, 0.75f, 0.6f));
            Preview.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            if (down && sim.Execute(new PlaceBuilding(User.Faction, type.Kind, origin)))
            {
                Object.Destroy(Preview);
                _placing = null;
                return "";
            }
            if (down) User.Refuse(spot);
            return far ? Loc.T("zu weit von euren Häusern") : !fits ? Loc.T("hier ist kein Platz") : poor ? Loc.T("Feld: brauner Boden, halber Ertrag") : type.Name + Loc.T(" hier planen");
        }
    }
}
