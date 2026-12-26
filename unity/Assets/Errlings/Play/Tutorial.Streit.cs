using System.Collections.Generic;
using Errlings.Sim;

namespace Errlings.Play
{
    /// <summary>Teil 3: Raufbolde ausbilden, Wachturm, einen Angriff abwehren, selbst einreißen.</summary>
    public sealed partial class Tutorial
    {
        private List<Errling> _raiders = new List<Errling>();
        private Building _outpost;

        private void Fighting()
        {
            Add(Loc.T("Die Roten"), Loc.T("Irgendwann kommen die Nachbarn mit den\nroten Halstüchern. Euer Dorf ist reich,\naber noch wehrlos.")).Enter = () => Show(_sim.TownHall(0).Center, 18);
            Add(Loc.T("Raufschule"), Loc.T("Plant eine Raufschule und baut sie.\nMehr Errlinge auf der Baustelle: es\ngeht schneller."),
                () => Has(BuildingKind.BrawlSchool, true)).Skip = () => Finish(BuildingKind.BrawlSchool);
            Add(Loc.T("Raufbolde"), Loc.T("Setzt zwei Errlinge in die Raufschule.\nBoten bringen Bretter und Brot: ohne\ndie keine Ausbildung."),
                () => Fighters() >= 2).Skip = () =>
                {
                    foreach (var e in _sim.Errlings)
                        if (e.Faction == 0 && !e.IsChild && Fighters() < 2) e.IsFighter = true;
                };
            Add(Loc.T("Krieg kostet"), Loc.T("Raufbolde wollen jeden Tag 1 Gold Sold,\nsonst hören sie auf. Wer raufen\ngeht, nimmt ein Brot mit. Schäden\nflickt man: Errlinge auf das Haus setzen,\nauch mehrere. Das Material bringt ein Bote."));
            Add(Loc.T("Wachturm"), Loc.T("Baut einen Wachturm. Er wirft mit\nMatsch und Steinen, die ein Bote\nbringen muss."),
                () => Has(BuildingKind.Watchtower, true)).Skip = () => Finish(BuildingKind.Watchtower);
            var watch = Add(Loc.T("Turmwache"), Loc.T("Ohne Wache wirft der Turm nicht. Setzt\neinen Errling hinein, am besten einen\nRaufbold: Er wirft doppelt so schnell\n(zwei Matschkugeln über dem Turm)."),
                () => _sim.Errlings.Exists(e => e.Faction == 0 && e.InTower));
            watch.Enter = () => Show(Own(BuildingKind.Watchtower)?.Center ?? _sim.TownHall(0).Center, 14);
            watch.Skip = ManTower;

            var demo = Add(Loc.T("Der Turm wirft"), Loc.T("Ein Späher der Roten kommt. Seht zu,\nwie eure Wache ihn mit Matsch\nvertreibt."),
                () => _raiders.TrueForAll(e => e.Gone));
            demo.Enter = () =>
            {
                ManTower();
                var tower = Own(BuildingKind.Watchtower);
                _raiders = Scenario.Raiders(_sim, 1);
                if (tower == null) return;
                // Er startet knapp außer Reichweite und geht geradewegs auf den Turm los.
                var from = _sim.Map.FindNear(new Cell((int)tower.Center.X + 7, (int)tower.Center.Y), 8, _sim.Map.IsWalkable);
                if (from != null) _raiders[0].Position = from.Value.Center;
                _sim.SetJob(_raiders[0], new FightJob(tower.Door));
                Show(tower.Center, 16);
            };
            demo.Keep = () =>
            {
                foreach (var e in _raiders)
                    if (!e.Gone && e.Job.Kind == JobKind.Idle && Own(BuildingKind.Watchtower) != null)
                        _sim.SetJob(e, new FightJob(Own(BuildingKind.Watchtower).Door));
            };
            demo.Skip = () => { foreach (var e in _raiders) e.Gone = true; };

            var raid = Add(Loc.T("Sie kommen!"), Loc.T("Haltet mit der Raufmarke (Fahne) den\nTrigger bei den Roten, bis sie steht.\nDie Raufbolde laufen hin. Vertreibt alle drei!"),
                () => _raiders.TrueForAll(e => e.Gone));
            raid.Enter = () =>
            {
                _raiders = Scenario.Raiders(_sim, 3);
                Show(_raiders[0].Position, 18);
            };
            // Wer die Lust verliert, wird wieder losgeschickt.
            raid.Keep = () =>
            {
                foreach (var e in _raiders)
                    if (!e.Gone && e.HeldBy < 0 && e.Job.Kind == JobKind.Idle) _sim.SetJob(e, new FightJob(_sim.TownHall(0).Door));
            };
            raid.Skip = () => { foreach (var e in _raiders) e.Gone = true; };

            var unmark = Personal(Loc.T("Marke entfernen"), Loc.T("Zeigt mit dem Fahnen-Werkzeug auf eine\nMarke und haltet: Sie verschwindet, die\nRaufbolde gehen zurück an die Arbeit.\nIst keine da, setzt erst eine."),
                p => (p.Deeds & Deed.Unmarked) != 0);
            unmark.Skip = () => { foreach (var m in _sim.Marks.FindAll(m => m.Faction == 0)) _sim.RemoveMark(m); };
            unmark.Enter = () => Show(_sim.Marks.Find(m => m.Faction == 0)?.Position ?? _sim.TownHall(0).Center, 16);

            var attack = Add(Loc.T("Gegenbesuch"), Loc.T("Die Roten haben ein Haus zu nah gebaut.\nHaltet eine Fahne daran. Hinsetzen könnt\nihr dort niemanden."),
                () => _outpost.Destroyed || _sim.Marks.Exists(m => m.Faction == 0 && _outpost.DistanceTo(m.Position) <= RaidMark.Radius));
            attack.Enter = () =>
            {
                foreach (var m in _sim.Marks.FindAll(m => m.Faction == 0)) _sim.RemoveMark(m);
                _outpost = Scenario.Outpost(_sim);
                Show(_outpost.Center, 16);
            };
            // Wie gefordert: eine Fahne ans Haus. Eingerissen wird erst später.
            attack.Skip = () => _sim.Execute(new PlaceRaidMark(0, _sim.ApproachPoint(_outpost, _sim.TownHall(0).Center)));

            var more = Personal(Loc.T("Verstärkung"), Loc.T("Wenige brauchen lange. Tippt mit dem\nFahnen-Werkzeug auf weitere Errlinge:\nSie laufen mit. Y hilft, Untätige zu\nfinden."),
                p => (p.Deeds & Deed.Reinforced) != 0);
            more.Skip = () => { var helper = Worker(JobKind.Idle); if (helper != null) _sim.Execute(new JoinRaid(0, helper.Id)); };
            more.Enter = () => Show(_sim.TownHall(0).Center, 18);

            var fall = Add(Loc.T("Bis es fällt"), Loc.T("Jeder Helfer zählt, Raufbolde aber\nviel mehr: Sie werfen doppelt so oft\nund härter. Bildet für große Angriffe\nmehr in der Raufschule aus."),
                () => _outpost.Destroyed);
            fall.Enter = () => Show(_outpost.Center, 16);
            fall.Skip = () => _sim.RemoveBuilding(_outpost);

            Add(Loc.T("Wer liegt vorn?"), Loc.T("Im Spiel steht unter den Vorräten ein\nBalken: Blau links, Rot rechts. Je länger\neine Farbe, desto stärker das Dorf. Es\nzählen Errlinge, Häuser und vor allem\nRaufbolde.")).Enter = () => Show(_sim.TownHall(0).Center);
            _powerFrom = _steps.Count - 1;

            Add(Loc.T("Gut gerauft!"), Loc.T("Im Spiel gewinnt, wer beim anderen alle\nHäuser und Errlinge vertreibt. Vergesst\ndie Marken nicht wieder. Viel Glück!")).Enter = () =>
            {
                foreach (var m in _sim.Marks.FindAll(m => m.Faction == 0)) _sim.RemoveMark(m);
                Show(_sim.TownHall(0).Center);
            };
        }

        /// <summary>Sorgt für eine Wache im Turm (beim Überspringen und vor der Vorführung).</summary>
        private void ManTower()
        {
            var tower = Own(BuildingKind.Watchtower);
            if (tower == null) return;
            // Für die Vorführung liegt genug Munition bereit.
            if (tower.Inputs[Good.Stone] < 6) tower.Inputs.Add(Good.Stone, 6 - tower.Inputs[Good.Stone]);
            if (_sim.CountJobs(tower, JobKind.Guard) > 0) return;
            var e = _sim.Errlings.Find(x => x.Faction == 0 && x.IsFighter && x.HeldBy < 0) ??
                    _sim.Errlings.Find(x => x.Faction == 0 && !x.IsChild && x.HeldBy < 0);
            if (e == null) return;
            _sim.SetJob(e, new GuardJob(tower));
            e.Position = tower.Door;
        }

        private int Fighters() => _sim.Errlings.FindAll(e => e.Faction == 0 && e.IsFighter).Count;

        private void Finish(BuildingKind kind)
        {
            if (Has(kind, true)) return;
            var site = Own(kind);
            if (site != null) _sim.FinishBuilding(site);
            else Scenario.Build(_sim, 0, kind, 0, -5);
        }
    }
}
