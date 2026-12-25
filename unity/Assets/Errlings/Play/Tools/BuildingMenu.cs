using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Das Menü eines eigenen Hauses: ansehen, aufwerten, Faden lösen, abreißen.</summary>
    public sealed class BuildingMenu
    {
        private readonly IToolUser _user;
        public BuildingMenu(IToolUser user) { _user = user; }

        public void Open(Building b)
        {
            var sim = _user.Game;
            var entries = new List<MenuEntry>();
            string body = Descriptions.Describe(sim, b);
            if (b.Type.Kind == BuildingKind.TownHall && b.Level < 2)
            {
                string cost = "";
                foreach (var (good, n) in UpgradeTownHall.Cost.Items()) cost += $"{n} {GoodTokens.Of(good)}  ";
                body += "\nAufwerten kostet: " + cost;
                entries.Add(new MenuEntry("Rathaus aufwerten", () =>
                {
                    if (!sim.Execute(new UpgradeTownHall(_user.Faction))) { _user.Refuse(); _user.Toast("Dafür fehlen noch Waren."); }
                }, UpgradeTownHall.Affordable(sim, _user.Faction)));
            }
            if (b.Type.Kind == BuildingKind.Field && b.IsComplete && !b.Fenced)
                entries.Add(new MenuEntry($"Zaun bauen: {Balance.FencePlanks} {GoodTokens.Of(Good.Plank)}", () =>
                {
                    if (!sim.Execute(new BuildFence(_user.Faction, b.Id))) { _user.Refuse(); _user.Toast("Dafür fehlen noch Bretter."); }
                }, BuildFence.Affordable(sim, _user.Faction)));
            if (b.DeliveryTarget != null)
                entries.Add(new MenuEntry("Lieferfaden lösen", () => sim.Execute(new SetDeliveryRoute(_user.Faction, b.Id, 0))));
            if (b.Type.Kind != BuildingKind.TownHall && b.Type.Kind != BuildingKind.Harbor)
                entries.Add(new MenuEntry(b.IsComplete ? "Abreißen" : "Bauplan verwerfen", () => sim.Execute(new DemolishBuilding(_user.Faction, b.Id))));
            // Alles, was etwas verändert, will gehalten werden; Schließen nicht.
            if (entries.Count > 0) body += "\nZum Ausführen den Trigger halten.";
            foreach (var entry in entries) entry.Hold = true;
            entries.Add(new MenuEntry("Schließen", null));
            _user.ShowMenu(new FloatingPanel(_user.Root, _user.Layer, b.Type.Name, body, entries),
                _user.Scene.Terrain.World(b.Center) + Vector3.up * 1.2f);
        }
    }
}
