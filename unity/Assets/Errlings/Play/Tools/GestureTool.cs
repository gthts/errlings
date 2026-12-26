using Errlings.Audio;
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
        /// <summary>Bis dahin zählt Loslassen als Antippen; der Ladebalken erscheint schon nach der halben Zeit.</summary>
        private const float TapSeconds = 0.6f, BarAfter = 0.3f, GroupSeconds = 1f;

        private readonly bool _tickles;
        private float _held;
        private bool _charging;
        private int _target;
        // Beim Abziehen ruckt der Wand: Ein Druck gilt auch dem, auf den man eben noch gezeigt hat.
        private const float GraceSeconds = 0.35f, GraceDistance = 1.5f;
        private int _near;
        private float _away, _pending;

        private GestureTool(IToolUser user, bool tickles) : base(user) => _tickles = tickles;

        public static GestureTool Finger(IToolUser user) => new GestureTool(user, true);
        public static GestureTool Fist(IToolUser user) => new GestureTool(user, false);

        public override void Cancel()
        {
            _charging = false;
            _pending = 0;
        }

        public override string Use(in ToolAim aim)
        {
            var errling = aim.Errling;
            var target = Target(aim);
            if (_tickles)
            {
                // Ein Druck knapp daneben wartet kurz, ob der Errling gleich unter den Zeiger kommt.
                if (aim.Down) _pending = GraceSeconds;
                if (_pending > 0 && target != null) { _pending = 0; Tickle(target); }
                else _pending -= aim.Dt;
            }
            else Fist(aim, target);
            if (errling == null) return _charging && _held > BarAfter ? Loc.T("allen drohen") : "";
            if (errling.Faction != User.Faction) return Loc.T("Gegner");
            string mood = errling.FearSeconds > 0 ? Loc.T("verängstigt") :
                          !_tickles && errling.IsWary(User.Game.Time) ? Loc.T("noch einmal drohen: läuft weg") : Traits.Name(errling.Feeling);
            return $"{errling.Name} ({mood})";
        }

        /// <summary>Wem eine Geste jetzt gilt: dem unter dem Zeiger oder dem, der es eben noch war.</summary>
        private Errling Target(in ToolAim aim)
        {
            if (aim.Errling != null)
            {
                _near = aim.Errling.Id;
                _away = 0;
                return aim.Errling;
            }
            _away += aim.Dt;
            var last = _away <= GraceSeconds ? User.Game.FindErrling(_near) : null;
            return last != null && !last.Gone && last.HeldBy < 0 && Vec2.Distance(last.Position, aim.Spot) <= GraceDistance ? last : null;
        }

        private void Tickle(Errling errling)
        {
            bool own = errling.Faction == User.Faction;
            bool slept = own && errling.IsAsleep;
            if (!User.Game.Execute(new PokeErrling(User.Faction, errling.Id))) { User.Refuse(errling.Position); return; }
            if (slept) User.Record(Deed.Woke);
            if (own)
            {
                User.Record(Deed.Poked);
                User.Sound.For(User.Player, Sound.Giggle);
            }
            User.Scene.Tickle(errling.Id);
            User.Scene.ShowIcon(IconKind.Heart, errling.Position, 1.2f, 0.65f, layer: User.EffectLayer);
        }

        private void Fist(in ToolAim aim, Errling target)
        {
            if (aim.Down)
            {
                _charging = true;
                _held = 0;
                _target = target?.Id ?? 0;
            }
            if (!_charging) return;
            if (_target == 0 && _held <= TapSeconds && target != null) _target = target.Id;
            if (aim.Held)
            {
                _held += aim.Dt;
                if (_held > BarAfter) User.Holding((_held - BarAfter) / (GroupSeconds - BarAfter));
                if (_held < GroupSeconds) return;
                _charging = false;
                if (User.Game.Execute(new ThreatenGroup(User.Faction, aim.Spot)))
                {
                    User.Record(Deed.ThreatenedMany);
                    foreach (var e in User.Game.Errlings)
                        if (e.Faction == User.Faction && !e.Gone && Vec2.Distance(e.Position, aim.Spot) <= Balance.GroupThreatRadius)
                            User.Scene.Flinch(e.Id);
                    Done(aim.Spot, 1.3f);
                }
                else User.Refuse(aim.Spot);
                return;
            }
            // Losgelassen: kurz angetippt gilt dem Einen, abgebrochenes Halten niemandem.
            _charging = false;
            var one = User.Game.FindErrling(_target);
            if (_held > TapSeconds || one == null) return;
            if (!User.Game.Execute(new ThreatenErrling(User.Faction, one.Id))) { User.Refuse(one.Position); return; }
            User.Scene.Flinch(one.Id);
            Done(one.Position, 0.8f);
            if (one.IsWary(User.Game.Time)) User.Toast(Loc.F("{0} zittert: Noch eine Drohung, und er läuft weg.", one.Name), 4f);
        }

        /// <summary>Drohen muss man merken: Faust über dem Kopf und ein Murren, gleich wie weit man weg ist.</summary>
        private void Done(Vec2 at, float size)
        {
            User.Record(Deed.Threatened);
            User.Sound.For(User.Player, Sound.Grumble);
            User.Scene.ShowIcon(IconKind.Fist, at, 1.3f, size, layer: User.EffectLayer);
        }
    }
}
