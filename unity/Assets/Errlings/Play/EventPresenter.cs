using System;
using System.Collections.Generic;
using Errlings.Audio;
using Errlings.Sim;
using Errlings.View;
using UnityEngine;

namespace Errlings.Play
{
    /// <summary>
    /// Macht aus den Meldungen der Simulation, was die Spieler sehen und hören: Symbole in der Welt,
    /// Staub, Warnungen, Wegweiser und Ratschläge.
    /// </summary>
    public sealed class EventPresenter
    {
        private readonly SoundDirector _sound;
        private readonly PlayerController[] _players;
        private readonly Notices[] _notices;
        private readonly Action _victory;

        public EventPresenter(SoundDirector sound, PlayerController[] players, Notices[] notices, Action victory)
        {
            _sound = sound;
            _players = players;
            _notices = notices;
            _victory = victory;
        }

        public void Tell(int players, string text, float seconds = 4f)
        {
            for (int p = 0; p < 2; p++)
                if ((players & (1 << p)) != 0) _players[p].Toast(text, seconds);
        }

        /// <summary>Ein Verlust: Warnton, Meldung und Wegweiser.</summary>
        private void Loss(int owners, string text, Vec2 at, Func<Notices, bool> quiet)
        {
            for (int p = 0; p < 2; p++)
            {
                if ((owners & (1 << p)) == 0) continue;
                var n = _notices[p];
                n.Raise(IconKind.Alarm, at);
                if (n.Warning <= 0) { n.Warning = 4f; _sound.For(p, Audio.Sound.Warning); }
                if (!quiet(n)) _players[p].Toast(text, 4f);
            }
        }

        public void Present(Session s, SimEvent ev, bool versus)
        {
            _sound.Handle(ev);
            var world = s.World;
            int own = s.Owners(versus, ev.Faction);
            // Gegeneinander sieht nur der Besitzer, was in seinem Dorf vorgeht.
            int secret = versus ? GameApp.PlayerLayers[ev.Faction & 1] : 0;
            void Note(IconKind icon, float height, float size, float life, string text = null)
            {
                if (own == 0) return;
                world.ShowIcon(icon, ev.Position, height, size, life, secret);
                if (text != null) Tell(own, text);
            }
            switch (ev.Kind)
            {
                case SimEventKind.Batter:
                case SimEventKind.Throw:
                    world.Throw(ev.Position, ev.Target);
                    // Gemeint ist ein Angriff auf uns, nicht ein gegnerischer Turm, der sich wehrt.
                    int victim = 1 - ev.Faction;
                    int hit = s.Owners(versus, victim);
                    if (hit == 0 || s.Sim.NearestBuilding(victim, ev.Target, b => b.DistanceTo(ev.Target) < 8f) == null) break;
                    for (int p = 0; p < 2; p++)
                    {
                        if ((hit & (1 << p)) == 0) continue;
                        var n = _notices[p];
                        n.Raise(IconKind.FoeFlag, ev.Target);
                        if (n.Alarm > 0) continue;
                        n.Alarm = 45f;
                        _players[p].Toast(s.Sim.ColorOf(ev.Faction) == 1 ? Loc.T("Die Roten greifen an!") : Loc.T("Die Blauen greifen an!"), 4f);
                        _sound.For(p, Audio.Sound.HornAlarm);
                    }
                    break;
                case SimEventKind.BuildingFinished:
                    world.Dust(ev.Position, 10, 1f);
                    break;
                case SimEventKind.BuildingDestroyed:
                    world.Dust(ev.Position, 18, 1.2f);
                    if (own != 0 && ev.Detail > 0)
                        Loss(own, Loc.F("{0} zerstört!", BuildingCatalog.Get((BuildingKind)(ev.Detail - 1)).Name), ev.Position, n => false);
                    break;
                case SimEventKind.TreeFelled:
                case SimEventKind.Harvested:
                    world.Dust(ev.Position, 2, 0.2f);
                    break;
                case SimEventKind.Born:
                    Note(IconKind.Heart, 1.4f, 0.7f, 3f, Loc.T("Nachwuchs!"));
                    break;
                case SimEventKind.Eat:
                    world.ShowIcon(IconKind.Food, ev.Position, 0.9f, 0.35f);
                    _sound.At(Audio.Sound.Chime, ev.Position, 0.3f);
                    break;
                case SimEventKind.Trained:
                    Note(IconKind.Fist, 1.2f, 0.6f, 2.5f, Loc.T("Ein neuer Raufbold!"));
                    break;
                case SimEventKind.Unpaid:
                    Note(IconKind.Fist, 1.3f, 0.5f, 3f, Loc.T("Kein Gold für den Sold: Ein Raufbold hört auf!"));
                    break;
                case SimEventKind.Repaired:
                    world.Dust(ev.Position, 8, 1f);
                    break;
                case SimEventKind.Hungry:
                    Note(IconKind.Food, 1.3f, 0.5f, 3f, Loc.T("Jemand hat nichts zu essen!"));
                    break;
                case SimEventKind.FoodLow:
                    Note(IconKind.Food, 1.5f, 0.7f, 4f, Loc.T("Das Essen wird knapp!"));
                    break;
                case SimEventKind.SiteStalled:
                    var site = s.Sim.FindBuilding(ev.SubjectId)?.Type.Name;
                    var good = (Good)(ev.Detail - 1);
                    if (site == null) break;
                    Note(IconText.Icon(good), 1.5f, 0.7f, 4f, Loc.F("Baustelle {0} steht still. Es fehlt: {1}", site, Goods.Name(good)));
                    break;
                case SimEventKind.Defeated:
                    world.Dust(ev.Position, 6, 0.3f);
                    Loss(own, Loc.T("Ein Errling wurde vertrieben!"), ev.Position, n =>
                    {
                        if (n.Defeat > 0) return true;
                        n.Defeat = 8f;
                        return false;
                    });
                    break;
                case SimEventKind.Deserted:
                    Loss(own, Loc.F("Arbeiter laufen davon: {0} klemmt.", BuildingCatalog.Get((BuildingKind)(ev.Detail - 1)).Name), ev.Position, n =>
                    {
                        if (n.Desert > 0) return true;
                        n.Desert = 8f;
                        return false;
                    });
                    break;
                case SimEventKind.Hurt:
                    world.Dust(ev.Position, 3, 0.15f);
                    break;
                case SimEventKind.PaySoon:
                    for (int p = 0; p < 2; p++)
                        if ((own & (1 << p)) != 0) _notices[p].Raise(IconKind.Gold, ev.Position);
                    if (own != 0) Tell(own, Loc.T("Der Sold wird knapp: In einer Minute hört ein Raufbold auf."), 6f);
                    break;
                case SimEventKind.Produced:
                    var made = s.Sim.FindBuilding(ev.SubjectId)?.Type.Recipe;
                    if (made != null) Note(IconText.Icon(made.Output), 1.5f, 0.34f, 1.1f);
                    break;
                case SimEventKind.Delivered:
                    Note(IconText.Icon((Good)ev.Detail), 1.3f, 0.3f, 1f);
                    break;
                case SimEventKind.Victory:
                    _victory();
                    break;
            }
        }
    }
}
