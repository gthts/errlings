namespace Errlings.Sim
{
    /// <summary>Ergebnis einer Absetz-Prüfung: was würde der Errling hier tun?</summary>
    public readonly struct DropChoice
    {
        public readonly bool Allowed;
        public readonly Job Job;
        public readonly Vec2 Stand;
        /// <summary>Text am Cursor.</summary>
        public readonly string Hint;
        public DropChoice(bool allowed, Job job, Vec2 stand, string hint) { Allowed = allowed; Job = job; Stand = stand; Hint = hint; }
    }

    /// <summary>Ordnet einem Ort die passende Arbeit zu (Vorschau am Cursor und Ausführung).</summary>
    public static class DropRules
    {
        /// <summary>So nah an gegnerischen Häusern kann man niemanden absetzen.</summary>
        public const float EnemyGround = 6f;

        public static DropChoice Evaluate(Simulation sim, Errling e, Vec2 p)
        {
            var cell = p.ToCell();
            if (!sim.Map.InBounds(cell)) return No(p, Loc.T("außerhalb der Karte"));
            var building = sim.Map[cell].Building;

            if (e.IsChild) return Walkable(sim, p, new IdleJob(), Loc.T("noch zu klein zum Arbeiten"));

            // Niemand lässt sich vor die Häuser der Gegner tragen: Dorthin geht es nur zu Fuß, per Raufmarke.
            if (sim.NearestBuilding(1 - e.Faction, p, b => b.Type.Kind != BuildingKind.Harbor && b.DistanceTo(p) < EnemyGround) != null)
                return No(p, Loc.T("zu nah am Gegner: Raufmarke setzen"));

            // Ein angeschlagenes Haus will erst geflickt werden.
            if (building != null && building.Faction == e.Faction && building.IsDamaged && building.SinceHit > 8f)
                return Limited(sim, e, building, JobKind.Build, building.Type.MaxBuilders, new BuildJob(building),
                    building.Door, Loc.T("reparieren: ") + building.Type.Name);

            // Ein fertiger Turm will eine Wache.
            if (building != null && building.Faction == e.Faction && building.IsComplete && building.Type.Kind == BuildingKind.Watchtower)
                return Limited(sim, e, building, JobKind.Guard, building.Type.MaxWorkers, new GuardJob(building), building.Door, Loc.T("Wache halten"));

            if (building != null && building.Faction == e.Faction) return OnBuilding(sim, e, building, p);

            var node = NodeNear(sim, p);
            if (node != null && node.Kind == NodeKind.Tree) return Walkable(sim, p, new LumberJob(node.Cell.Center), Loc.T("Holz hacken"));
            if (node != null) return Walkable(sim, p, new MineJob(node.Cell.Center), Loc.T("Steine klopfen"));

            if (sim.Map[cell].Terrain == TerrainKind.Water)
            {
                var shore = sim.Map.FindNear(cell, 3, sim.Map.IsWalkable);
                if (shore == null) return No(p, Loc.T("zu tief!"));
                var s = shore.Value.Center;
                var w = cell.Center;
                var stand = new Vec2((s.X * 2 + w.X) / 3f, (s.Y * 2 + w.Y) / 3f);
                if (!sim.Map.IsWalkable(stand.ToCell())) stand = s;
                return new DropChoice(true, new FishJob(stand, w), stand, Loc.T("angeln"));
            }
            return Walkable(sim, p, new IdleJob(), Loc.T("absetzen"));
        }

        private static DropChoice OnBuilding(Simulation sim, Errling e, Building b, Vec2 p)
        {
            var type = b.Type;
            var door = b.Door;
            if (type.Kind == BuildingKind.Harbor)
                return b.Faction == e.Faction ? new DropChoice(true, new CaravanJob(b), door, Loc.T("Karawane führen")) : No(p, Loc.T("fremder Hafen"));

            if (!b.IsComplete)
                return Limited(sim, e, b, JobKind.Build, type.MaxBuilders, new BuildJob(b), door, Loc.T("bauen: ") + type.Name);

            if (type.Kind == BuildingKind.BrawlSchool)
                return e.IsFighter ? new DropChoice(true, new IdleJob(), door, Loc.T("ist schon Raufbold"))
                    : Limited(sim, e, b, JobKind.Train, type.MaxWorkers, new TrainJob(b), door, Loc.T("raufen lernen"));

            if (type.Kind == BuildingKind.Field && e.IsFighter)
                return Limited(sim, e, b, JobKind.FieldGuard, 1, new FieldGuardJob(b), door, Loc.T("Feld bewachen"));

            if (type.Recipe != null)
            {
                // Rechte Gebäudehälfte mit fertiger Ware: Bote. Sonst drinnen arbeiten.
                bool onOutput = b.Outputs.Total > 0 && p.X > b.Origin.X + type.Size * 0.75f;
                if (onOutput) return new DropChoice(true, new CarrierJob(b), door, Loc.T("Waren wegbringen"));
                return Limited(sim, e, b, JobKind.Workshop, type.MaxWorkers, new WorkshopJob(b), door,
                    type.Kind == BuildingKind.Field ? Loc.T("Feld bestellen") : Loc.T("arbeiten: ") + type.Name);
            }

            if (type.IsStorage) return new DropChoice(true, new CarrierJob(null), door, Loc.T("Bote: Waren verteilen"));
            return new DropChoice(true, new IdleJob(), door, Loc.T("ausruhen"));
        }

        private static DropChoice Limited(Simulation sim, Errling e, Building b, JobKind kind, int max, Job job, Vec2 stand, string hint)
        {
            int current = sim.CountJobs(b, kind) - (e.Job.Kind == kind && e.Job.Building == b ? 1 : 0);
            if (current >= max) return new DropChoice(false, null, stand, Loc.T("schon voll besetzt"));
            return new DropChoice(true, job, stand, hint);
        }

        private static ResourceNode NodeNear(Simulation sim, Vec2 p)
        {
            ResourceNode best = null;
            float bestDist = 1.0f;
            var c = p.ToCell();
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                var n = new Cell(c.X + dx, c.Y + dy);
                if (!sim.Map.InBounds(n) || sim.Map[n].Node == null || !sim.Map[n].Node.Usable) continue;
                float d = Vec2.Distance(p, n.Center);
                if (d < bestDist) { bestDist = d; best = sim.Map[n].Node; }
            }
            return best;
        }

        private static DropChoice Walkable(Simulation sim, Vec2 p, Job job, string hint)
        {
            if (sim.Map.IsWalkable(p.ToCell())) return new DropChoice(true, job, p, hint);
            var c = sim.Map.FindNear(p.ToCell(), 2, sim.Map.IsWalkable);
            return c == null ? No(p, Loc.T("hier geht das nicht")) : new DropChoice(true, job, c.Value.Center, hint);
        }

        private static DropChoice No(Vec2 p, string hint) => new DropChoice(false, null, p, hint);
    }
}
