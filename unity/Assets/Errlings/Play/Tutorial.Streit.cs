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
            Add("Die Roten", "Irgendwann kommen die Nachbarn mit den\nroten Halstüchern. Euer Dorf ist reich,\naber noch wehrlos.").Enter = () => Show(_sim.TownHall(0).Center, 18);
            Add("Raufschule", "Plant eine Raufschule und baut sie.\nMehr Errlinge auf der Baustelle: es\ngeht schneller.",
                () => Has(BuildingKind.BrawlSchool, true)).Skip = () => Finish(BuildingKind.BrawlSchool);
            Add("Raufbolde", "Setzt zwei Errlinge in die Raufschule.\nNach der Ausbildung teilen sie viel\nkräftiger aus.",
                () => Fighters() >= 2).Skip = () =>
                {
                    foreach (var e in _sim.Errlings)
                        if (e.Faction == 0 && !e.IsChild && Fighters() < 2) e.IsFighter = true;
                };
            Add("Wachturm", "Baut einen Wachturm. Er bewirft jeden\nRoten in der Nähe mit Matsch.",
                () => Has(BuildingKind.Watchtower, true)).Skip = () => Finish(BuildingKind.Watchtower);

            var raid = Add("Sie kommen!", "Setzt eure Raufbolde (oder andere)\ndirekt neben die Roten, dann raufen sie.\nVertreibt alle drei!",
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

            var attack = Add("Gegenbesuch", "Die Roten haben ein Haus zu nah gebaut.\nSetzt Errlinge daneben, bis es einstürzt.",
                () => _outpost.Destroyed);
            attack.Enter = () =>
            {
                _outpost = Scenario.Outpost(_sim);
                Show(_outpost.Center, 16);
            };
            attack.Skip = () => _sim.RemoveBuilding(_outpost);

            Add("Gut gerauft!", "Im Spiel gewinnt, wer beim anderen alle\nHäuser und Errlinge vertreibt. Türme\nstellt man dorthin, wo die Roten\nherkommen. Viel Glück!").Enter = () => Show(_sim.TownHall(0).Center);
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
