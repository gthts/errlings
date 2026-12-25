using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;

namespace Errlings.Play
{
    /// <summary>
    /// Eine Geste an einem Errling: kitzeln (Zeigefinger) oder drohen (Faust). Die Faust droht beim Loslassen
    /// einem Einzelnen, nach einer Sekunde Halten allen im Umkreis.
    /// </summary>
    public sealed class GestureTool : PlayerTool
    {
        private const float TapSeconds = 0.3f, GroupSeconds = 1f;

        private readonly bool _tickles;
        private float _held;
        private bool _charging;
        private int _target;

        private GestureTool(IToolUser user, bool tickles) : base(user) => _tickles = tickles;

        public static GestureTool Finger(IToolUser user) => new GestureTool(user, true);
        public static GestureTool Fist(IToolUser user) => new GestureTool(user, false);

        public override void Cancel() => _charging = false;

        public override string Use(in ToolAim aim)
        {
            var errling = aim.Errling;
            if (_tickles)
            {
                if (aim.Down && errling != null) Tickle(errling);
            }
            else Fist(aim);
            if (errling == null) return _charging && _held > TapSeconds ? "allen drohen" : "";
            if (errling.Faction != User.Faction) return "Gegner";
            string mood = errling.FearSeconds > 0 ? "verängstigt" :
                          !_tickles && errling.IsWary(User.Game.Time) ? "noch einmal drohen: läuft weg" : Traits.Name(errling.Feeling);
            return $"{errling.Name} ({mood})";
        }

        private void Tickle(Errling errling)
        {
            bool own = errling.Faction == User.Faction;
            bool slept = own && errling.IsAsleep;
            if (!User.Game.Execute(new PokeErrling(User.Faction, errling.Id))) { User.Refuse(errling.Position); return; }
            if (slept) User.Record(Deed.Woke);
            if (own) User.Record(Deed.Poked);
            User.Scene.Tickle(errling.Id);
            User.Scene.ShowIcon(IconKind.Heart, errling.Position, 1.1f, 0.45f, layer: User.EffectLayer);
        }

        private void Fist(in ToolAim aim)
        {
            if (aim.Down)
            {
                _charging = true;
                _held = 0;
                _target = aim.Errling?.Id ?? 0;
            }
            if (!_charging) return;
            if (aim.Held)
            {
                _held += aim.Dt;
                if (_held > TapSeconds) User.Holding((_held - TapSeconds) / (GroupSeconds - TapSeconds));
                if (_held < GroupSeconds) return;
                _charging = false;
                if (User.Game.Execute(new ThreatenGroup(User.Faction, aim.Spot)))
                {
                    User.Record(Deed.ThreatenedMany);
                    Done(aim.Spot, 2f);
                }
                else User.Refuse(aim.Spot);
                return;
            }
            // Losgelassen: kurz angetippt gilt dem Einen, abgebrochenes Halten niemandem.
            _charging = false;
            var one = User.Game.FindErrling(_target);
            if (_held > TapSeconds || one == null) return;
            if (User.Game.Execute(new ThreatenErrling(User.Faction, one.Id))) Done(one.Position, 1.1f);
            else User.Refuse(one.Position);
        }

        private void Done(Vec2 at, float size)
        {
            User.Record(Deed.Threatened);
            User.Scene.ShowIcon(IconKind.Alarm, at, size, 0.45f, layer: User.EffectLayer);
        }
    }
}
