using System;
using System.Collections.Generic;

namespace Errlings.Sim
{
    /// <summary>
    /// Vorbereitete Dörfer für die Tutorial-Teile 2 und 3: fertige Häuser, verteilte Arbeit und gezielt
    /// eingebaute Probleme. Aufgebaut wird auf einer frisch erzeugten Landschaft.
    /// </summary>
    public static class Scenario
    {
        /// <summary>Teil 2: Das Sägewerk quillt über, der Bäckerei fehlt Korn, es gibt keinen Boten.</summary>
        public static void TradingVillage(Simulation sim)
        {
            var hall = Stock(sim, planks: 30, stone: 30, logs: 30, bread: 24);
            var mill = Build(sim, 0, BuildingKind.Sawmill, -5, 0);
            var bakery = Build(sim, 0, BuildingKind.Bakery, 5, -1);
            Build(sim, 0, BuildingKind.Field, 4, 4);
            Build(sim, 0, BuildingKind.House, -5, -4);
            Build(sim, 0, BuildingKind.Warehouse, 0, 5);
            Settle(sim, 12);

            Employ(sim, new WorkshopJob(mill), mill.Door);
            Employ(sim, new WorkshopJob(bakery), bakery.Door);
            Gather(sim, hall);
            mill.Outputs.Add(Good.Plank, mill.Type.OutputCapacity);
            // Die Wolken sollen sofort zu sehen sein, nicht erst nach einer Minute.
            Cloud(mill, Loc.T("Ausgang voll"));
            Cloud(bakery, Loc.T("Es fehlt: ") + Goods.Name(Good.Grain));
        }

        /// <summary>Teil 3: ein gut versorgtes Dorf mit aufgewertetem Rathaus, noch ohne Verteidigung.</summary>
        public static void Stronghold(Simulation sim)
        {
            var hall = Stock(sim, planks: 30, stone: 30, logs: 20, bread: 40);
            hall.Level = 2;
            var mill = Build(sim, 0, BuildingKind.Sawmill, -5, 0);
            var bakery = Build(sim, 0, BuildingKind.Bakery, 5, -1);
            var field = Build(sim, 0, BuildingKind.Field, 4, 4);
            Build(sim, 0, BuildingKind.House, -5, -4);
            Build(sim, 0, BuildingKind.House, -5, 4);
            Build(sim, 0, BuildingKind.Warehouse, 0, 5);
            Settle(sim, 16);

            Employ(sim, new WorkshopJob(mill), mill.Door);
            Employ(sim, new WorkshopJob(bakery), bakery.Door);
            Employ(sim, new WorkshopJob(field), field.Door);
            Employ(sim, new CarrierJob(null), hall.Door);
            Employ(sim, new CarrierJob(null), hall.Door);
            Gather(sim, hall);
        }

        /// <summary>Teil 4: ein kleines Dorf, in dem jeder eine Arbeit hat.</summary>
        public static void Homestead(Simulation sim)
        {
            var hall = Stock(sim, planks: 12, stone: 20, logs: 16, bread: 40);
            var mill = Build(sim, 0, BuildingKind.Sawmill, -5, 0);
            var bakery = Build(sim, 0, BuildingKind.Bakery, 5, -1);
            var field = Build(sim, 0, BuildingKind.Field, 4, 4);
            Build(sim, 0, BuildingKind.House, -5, -4);
            Build(sim, 0, BuildingKind.House, -5, 4);
            Settle(sim, 9);

            Employ(sim, new WorkshopJob(mill), mill.Door);
            Employ(sim, new WorkshopJob(bakery), bakery.Door);
            Employ(sim, new WorkshopJob(field), field.Door);
            Employ(sim, new CarrierJob(null), hall.Door);
            Employ(sim, new CarrierJob(null), hall.Door);
            Gather(sim, hall);
            Gather(sim, hall);
        }

        /// <summary>Ein kleiner Trupp der Roten, der auf das Rathaus losgeht (geschwächt, zum Üben).</summary>
        public static List<Errling> Raiders(Simulation sim, int count)
        {
            var hall = sim.TownHall(0);
            var from = Towards(sim, 11);
            var raiders = new List<Errling>();
            for (int i = 0; i < count; i++)
            {
                var cell = sim.Map.FindNear(new Cell(from.X + i, from.Y), 10, sim.Map.IsWalkable) ?? from;
                var e = sim.AddErrling(1, cell.Center);
                e.Health = 14f;
                sim.SetJob(e, new FightJob(hall.Door));
                raiders.Add(e);
            }
            return raiders;
        }

        /// <summary>Ein vorgeschobenes Haus der Roten, das man einreißen kann.</summary>
        public static Building Outpost(Simulation sim)
        {
            var at = Towards(sim, 13);
            var origin = sim.Map.FindNear(at, 20, c => sim.CanPlace(BuildingKind.House, c)) ?? at;
            return sim.AddBuilding(BuildingKind.House, 1, origin, complete: true);
        }

        /// <summary>Stellt ein Gebäude fertig in die Nähe des Rathauses.</summary>
        public static Building Build(Simulation sim, int faction, BuildingKind kind, int dx, int dy)
        {
            var hall = sim.TownHall(faction).Origin;
            var spot = sim.Map.FindNear(new Cell(hall.X + dx, hall.Y + dy), 16,
                c => sim.CanPlace(kind, c) && sim.Map.IsWalkable(new Cell(c.X, c.Y - 1)));
            return spot == null ? null : sim.AddBuilding(kind, faction, spot.Value, complete: true);
        }

        private static Cell Towards(Simulation sim, int distance)
        {
            var own = sim.Starts[0];
            var other = sim.Starts[1];
            float dx = other.X - own.X, dy = other.Y - own.Y;
            float length = Math.Max(1f, (float)Math.Sqrt(dx * dx + dy * dy));
            return new Cell(own.X + (int)(dx / length * distance), own.Y + (int)(dy / length * distance));
        }

        private static Building Stock(Simulation sim, int planks, int stone, int logs, int bread)
        {
            var hall = sim.TownHall(0);
            foreach (var (good, n) in new[] { (Good.Plank, planks), (Good.Stone, stone), (Good.Log, logs), (Good.Bread, bread) })
                if (n > hall.Stored[good]) hall.Stored.Add(good, n - hall.Stored[good]);
            return hall;
        }

        private static void Settle(Simulation sim, int people)
        {
            var door = sim.TownHall(0).Door;
            for (int i = sim.Errlings.FindAll(e => e.Faction == 0).Count; i < people; i++)
            {
                var p = door + new Vec2(i % 5 - 2f, -1.4f - i % 2 * 0.7f);
                sim.AddErrling(0, sim.Map.IsWalkable(p.ToCell()) ? p : door);
            }
        }

        private static void Gather(Simulation sim, Building hall)
        {
            var tree = sim.Map.NearestNode(NodeKind.Tree, hall.Center, 30);
            var rock = sim.Map.NearestNode(NodeKind.Rock, hall.Center, 40);
            if (tree != null) Employ(sim, new LumberJob(tree.Cell.Center), tree.Cell.Center);
            if (rock != null) Employ(sim, new MineJob(rock.Cell.Center), rock.Cell.Center);
        }

        private static void Employ(Simulation sim, Job job, Vec2 at)
        {
            var e = sim.Errlings.Find(x => x.Faction == 0 && x.Job.Kind == JobKind.Idle && !x.IsChild);
            if (e == null) return;
            var cell = sim.Map.IsWalkable(at.ToCell()) ? at.ToCell() : sim.Map.FindNear(at.ToCell(), 3, sim.Map.IsWalkable) ?? at.ToCell();
            e.Position = cell.Equals(at.ToCell()) ? at : cell.Center;
            sim.SetJob(e, job);
        }

        private static void Cloud(Building b, string problem)
        {
            b.Problem = problem;
            b.StuckSeconds = Balance.StuckCloudSeconds + 1;
        }
    }
}
