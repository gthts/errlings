using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Logic;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>Errlinge tragen, die Karte ziehen, Häuser antippen.</summary>
    public sealed class HandTool : PlayerTool
    {
        private readonly BuildingMenu _menus;
        private readonly System.Action<float> _dragged;
        private int _held;                  // Errling in der Hand (Id)
        private Vec2 _heldFrom;
        private Vector3? _grab;             // gegriffener Geländepunkt beim Kartenziehen

        public HandTool(IToolUser user, BuildingMenu menus, System.Action<float> dragged) : base(user)
        {
            _menus = menus;
            _dragged = dragged;
        }

        /// <summary>Hält die Hand einen Errling?</summary>
        public bool Holding => _held != 0;
        /// <summary>Mitten in einer Geste: nichts anderes anfassen.</summary>
        public bool Busy => Holding || _grab.HasValue;

        public override void Cancel()
        {
            _grab = null;
            PutBack();
        }

        /// <summary>Den getragenen Errling dorthin zurückstellen, wo er war.</summary>
        public void PutBack()
        {
            if (_held == 0) return;
            var e = User.Game.FindErrling(_held);
            if (e != null)
            {
                e.HeldBy = -1;
                e.Position = _heldFrom;
                User.Sound.For(User.Player, Sound.Fall, 0.8f, e.Id + (e.IsChild ? SoundBank.ChildVoice : 0));
            }
            _held = 0;
        }

        public override string Use(in ToolAim aim)
        {
            var sim = User.Game;
            var spot = aim.Spot;
            var ground = aim.Ground;
            var errling = aim.Errling;
            var building = aim.Building;
            bool down = aim.Down, up = aim.Up;
            if (_held != 0)
            {
                var e = sim.FindErrling(_held);
                if (e == null) { _held = 0; return ""; }
                User.SetCursor(IconKind.Grab);
                User.Scene.HeldPositions[User.Player] = ground + Vector3.up * 0.9f;
                var choice = DropRules.Evaluate(sim, e, spot);
                if (up)
                {
                    if (sim.Execute(new DropErrling(User.Faction, e.Id, spot)))
                    {
                        User.Sound.For(User.Player, Sound.Fall, 0.8f, e.Id + (e.IsChild ? SoundBank.ChildVoice : 0));
                        if (e.Job.Kind == JobKind.Lumber) User.Record(Deed.PlacedLumberjack);
                        User.Scene.Dust(spot, 4, 0.2f);
                        _held = 0;
                    }
                    else { User.Refuse(spot); PutBack(); }
                    return "";
                }
                return $"{e.Name}: {choice.Hint}";
            }
            if (_grab.HasValue)
            {
                User.SetCursor(IconKind.Grab);
                if (up || !User.TriggerHeld) { _grab = null; return ""; }
                var delta = _grab.Value - ground;
                delta.y = 0;
                User.View.Center += delta;
                _dragged(delta.magnitude);
                User.View.Clamp(sim.Map.Width, sim.Map.Height);
                return "";
            }
            if (errling != null && errling.Faction == User.Faction)
            {
                bool sleeping = errling.IsAsleep;
                if (down && sim.Execute(new PickUpErrling(User.Faction, User.Player, errling.Id)))
                {
                    if (sleeping) User.Record(Deed.Woke);
                    _held = errling.Id;
                    _heldFrom = errling.Position;
                    User.Sound.For(User.Player, Sound.Lift, 0.8f, errling.Id + (errling.IsChild ? SoundBank.ChildVoice : 0));
                    User.CloseMenu();
                }
                return errling.Name;
            }
            if (building != null && building.Faction == User.Faction)
            {
                if (down) _menus.Open(building);
                return building.Type.Name;
            }
            if (down) _grab = ground;
            return "";
        }
    }
}
