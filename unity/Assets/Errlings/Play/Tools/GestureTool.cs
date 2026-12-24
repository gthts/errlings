using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Eine Geste an einem Errling: kitzeln (Zeigefinger) oder drohen (Faust).</summary>
    public sealed class GestureTool : PlayerTool
    {
        private readonly System.Func<int, int, ICommand> _command;
        private readonly Deed _deed;
        private readonly IconKind _effect;
        private readonly bool _tickles;

        private GestureTool(IToolUser user, System.Func<int, int, ICommand> command, Deed deed, IconKind effect, bool tickles) : base(user)
        {
            _command = command;
            _deed = deed;
            _effect = effect;
            _tickles = tickles;
        }

        public static GestureTool Finger(IToolUser user) =>
            new GestureTool(user, (faction, id) => new PokeErrling(faction, id), Deed.Poked, IconKind.Heart, true);

        public static GestureTool Fist(IToolUser user) =>
            new GestureTool(user, (faction, id) => new ThreatenErrling(faction, id), Deed.Threatened, IconKind.Alarm, false);

        public override string Use(in ToolAim aim)
        {
            var errling = aim.Errling;
            if (errling == null) return "";
            if (aim.Down)
            {
                bool own = errling.Faction == User.Faction;
                bool slept = own && errling.IsAsleep;
                if (!User.Game.Execute(_command(User.Faction, errling.Id))) User.Refuse(errling.Position);
                else
                {
                    if (slept && _tickles) User.Record(Deed.Woke);
                    if (own) User.Record(_deed);
                    if (_tickles) User.Scene.Tickle(errling.Id);
                    User.Scene.ShowIcon(_effect, errling.Position, 1.1f, 0.45f, layer: User.EffectLayer);
                }
            }
            return errling.Faction == User.Faction ? $"{errling.Name} ({Traits.Name(errling.Feeling)})" : "Gegner";
        }
    }
}
