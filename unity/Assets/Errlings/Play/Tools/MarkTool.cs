using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Raufmarken setzen und entfernen, Errlinge als Verstärkung antippen.</summary>
    public sealed class MarkTool : PlayerTool
    {
        public MarkTool(IToolUser user) : base(user) { }

        public override string Use(in ToolAim aim)
        {
            var sim = User.Game;
            var spot = aim.Spot;
            var errling = aim.Errling;
            bool down = aim.Down;
            var own = sim.Marks.FindAll(m => m.Faction == User.Faction);
            // Auf einen Errling gezeigt, während eine Fahne steht: Er kommt als Verstärkung mit.
            if (own.Count > 0 && errling != null && errling.Faction == User.Faction && !errling.IsChild &&
                errling.Job.Kind != JobKind.Fight)
            {
                if (errling.IsAsleep)
                {
                    if (down) User.Refuse(errling.Position);
                    return $"{errling.Name} schläft";
                }
                if (down && sim.Execute(new JoinRaid(User.Faction, errling.Id)))
                {
                    User.Record(Deed.Reinforced);
                    User.Scene.ShowIcon(IconKind.Flag, errling.Position, 1.1f, 0.45f, layer: User.EffectLayer);
                    User.Sound.For(User.Player, Sound.Chime);
                }
                return $"{errling.Name}: mitkommen!";
            }
            var at = own.Find(m => Vec2.Distance(m.Position, spot) < 1.5f);
            if (at != null)
            {
                if (down && sim.Execute(new RemoveRaidMark(User.Faction, at.Id)))
                {
                    User.Record(Deed.Unmarked);
                    User.Sound.For(User.Player, Sound.Click);
                }
                return "Marke entfernen";
            }
            if (own.Count >= RaidMark.PerFaction)
            {
                if (down) User.Refuse(spot);
                return $"höchstens {RaidMark.PerFaction} Marken";
            }
            if (down && sim.Execute(new PlaceRaidMark(User.Faction, spot)))
            {
                User.Record(Deed.Marked);
                User.Sound.For(User.Player, Sound.Chime);
            }
            else if (down) User.Refuse(spot);
            return "Raufmarke setzen";
        }
    }
}
