using Errlings.Sim;

namespace Errlings.Play
{
    /// <summary>
    /// Überspringen heißt: Die Aufgabe wird trotzdem erledigt, nur eben vom Tutorial. So finden spätere
    /// Aufgaben alles vor, worauf sie aufbauen (Gebäude, besetzte Arbeit, Waren).
    /// </summary>
    public sealed partial class Tutorial
    {
        /// <summary>Stellt ein eigenes Gebäude fertig hin; eine begonnene Baustelle wird vollendet.</summary>
        private Building Ensure(BuildingKind kind)
        {
            var done = _sim.Buildings.Find(b => b.Faction == 0 && !b.Destroyed && b.Type.Kind == kind && b.IsComplete);
            if (done != null) return done;
            var site = Own(kind);
            if (site == null) return Scenario.Build(_sim, 0, kind, 0, -5);
            _sim.FinishBuilding(site);
            return site;
        }

        /// <summary>Legt eine Baustelle an, falls es das Haus noch gar nicht gibt.</summary>
        private void Plot(BuildingKind kind)
        {
            if (Has(kind, false)) return;
            var hall = _sim.TownHall(0).Origin;
            var spot = _sim.Map.FindNear(new Cell(hall.X, hall.Y - 5), 16,
                c => _sim.CanPlace(kind, c) && _sim.Map.IsWalkable(new Cell(c.X, c.Y - 1)));
            if (spot != null) _sim.AddBuilding(kind, 0, spot.Value, complete: false);
        }

        /// <summary>Setzt einen Errling dorthin, so als hätte ein Spieler ihn getragen.</summary>
        private void Send(Vec2 place)
        {
            bool Free(Errling x) => x.Faction == 0 && !x.IsChild && x.HeldBy < 0 && !x.Gone && !x.InTower;
            var e = _sim.Errlings.Find(x => Free(x) && x.Job.Kind == JobKind.Idle) ??
                    _sim.Errlings.Find(x => Free(x) && (x.Job.Kind == JobKind.Lumber || x.Job.Kind == JobKind.Mine)) ??
                    _sim.Errlings.Find(Free);
            if (e == null) return;
            var choice = DropRules.Evaluate(_sim, e, place);
            if (!choice.Allowed) return;
            e.Activity = null;
            e.Position = choice.Stand;
            _sim.SetJob(e, choice.Job);
        }

        /// <summary>Besetzt ein Haus (wenn nötig erst gebaut), falls dort niemand arbeitet.</summary>
        private void Staff(BuildingKind kind)
        {
            var building = Ensure(kind);
            if (building != null && !WorksAt(kind)) Send(building.Center);
        }

        private void Fetch()
        {
            if (!Working(JobKind.Carrier)) Send(_sim.TownHall(0).Center);
        }

        private void Gather(JobKind job, NodeKind kind)
        {
            if (Working(job)) return;
            var node = _sim.Map.NearestNode(kind, _sim.TownHall(0).Center, 40);
            if (node != null) Send(node.Cell.Center);
        }

        private void Fish()
        {
            if (Working(JobKind.Fish)) return;
            var water = _sim.Map.FindNear(_sim.TownHall(0).Center.ToCell(), 40, c =>
                _sim.Map[c].Terrain == TerrainKind.Water && _sim.Map.FindNear(c, 2, _sim.Map.IsWalkable) != null);
            if (water != null) Send(water.Value.Center);
        }

        /// <summary>Gibt genau diesem Errling Arbeit an einem Baum oder Fels.</summary>
        private void Reassign(Errling e, NodeKind kind)
        {
            var node = _sim.Map.NearestNode(kind, e.Position, 40);
            if (node == null) return;
            var choice = DropRules.Evaluate(_sim, e, node.Cell.Center);
            if (!choice.Allowed) return;
            e.Activity = null;
            e.Position = choice.Stand;
            _sim.SetJob(e, choice.Job);
        }

        private void Settle(Errling e)
        {
            if (e != null) e.Activity = null;
        }
    }
}
