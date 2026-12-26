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
        /// <summary>Fahnen setzen und entfernen verlangt Halten: So entsteht keine, wenn man nur knapp danebentippt.</summary>
        public const float HoldSeconds = 1f;

        private bool _charging;
        private float _held;
        private Vec2 _start;

        public MarkTool(IToolUser user) : base(user) { }

        public override void Cancel() => _charging = false;

        /// <summary>True in dem Augenblick, in dem lange genug an derselben Stelle gehalten wurde.</summary>
        private bool Held(in ToolAim aim)
        {
            if (aim.Down) { _charging = true; _held = 0; _start = aim.Spot; }
            if (!_charging) return false;
            if (!aim.Held || Vec2.Distance(aim.Spot, _start) > 1.2f) { _charging = false; return false; }
            _held += aim.Dt;
            User.Holding(_held / HoldSeconds);
            if (_held < HoldSeconds) return false;
            _charging = false;
            return true;
        }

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
                _charging = false;
                if (errling.IsAsleep)
                {
                    if (down) User.Refuse(errling.Position);
                    return Loc.F("{0} schläft", errling.Name);
                }
                if (down && sim.Execute(new JoinRaid(User.Faction, errling.Id)))
                {
                    User.Record(Deed.Reinforced);
                    User.Scene.ShowIcon(IconKind.Flag, errling.Position, 1.1f, 0.45f, layer: User.EffectLayer);
                    User.Sound.For(User.Player, Sound.Chime);
                }
                return Loc.F("{0}: mitkommen!", errling.Name);
            }
            var at = own.Find(m => Vec2.Distance(m.Position, spot) < 1.5f);
            if (at != null)
            {
                if (Held(aim) && sim.Execute(new RemoveRaidMark(User.Faction, at.Id)))
                {
                    User.Record(Deed.Unmarked);
                    User.Sound.For(User.Player, Sound.Click);
                }
                return Loc.T("Marke entfernen: halten");
            }
            if (own.Count >= RaidMark.PerFaction)
            {
                _charging = false;
                if (down) User.Refuse(spot);
                return Loc.F("höchstens {0} Marken", RaidMark.PerFaction);
            }
            if (!sim.WithinReach(User.Faction, spot, Balance.FlagReach))
            {
                _charging = false;
                if (down) User.Refuse(spot);
                return Loc.T("zu weit von euren Häusern");
            }
            if (Held(aim))
            {
                if (sim.Execute(new PlaceRaidMark(User.Faction, spot)))
                {
                    User.Record(Deed.Marked);
                    User.Sound.For(User.Player, Sound.Chime);
                }
                else User.Refuse(spot);
            }
            return Loc.T("Raufmarke setzen: halten");
        }
    }
}
