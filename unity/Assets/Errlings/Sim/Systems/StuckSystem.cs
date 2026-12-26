namespace Errlings.Sim
{
    /// <summary>
    /// Erkennt klemmende Gebäude (1 Aufruf je Sekunde). Ab 60 s Gewitterwolke, ab 120 s schlechte
    /// Laune, ab 180 s laufen die Arbeiter davon.
    /// </summary>
    public sealed class StuckSystem : ISimSystem
    {
        public void Tick(Simulation sim, float dt)
        {
            foreach (var b in sim.Buildings)
            {
                if (b.Destroyed) continue;
                b.Problem = Diagnose(sim, b);
                b.StuckSeconds = b.Problem == null ? 0 : b.StuckSeconds + 1;
                if (b.StuckSeconds < Balance.StuckMoodSeconds || sim.Settings.Calm) continue;
                foreach (var e in sim.Errlings)
                {
                    if (e.Gone || e.Job.Building != b || e.Activity != null) continue;
                    e.ChangeMood(-0.4f);
                    // Wem gerade gedroht wurde, der traut sich nicht davon.
                    if (b.StuckSeconds < Balance.StuckQuitSeconds || e.CowedSeconds > 0) continue;
                    var away = b.Door + new Vec2(sim.Rng.Range(-7f, 7f), sim.Rng.Range(-7f, 7f));
                    if (!sim.Map.IsWalkable(away.ToCell())) away = b.Door;
                    sim.SetJob(e, new IdleJob());
                    sim.Interrupt(e, new PanicActivity(away, Loc.T("hat die Nase voll")));
                    sim.Emit(SimEventKind.Grumble, e.Position, e.Faction, e.Id);
                    sim.Emit(SimEventKind.Deserted, e.Position, e.Faction, b.Id, detail: (int)b.Type.Kind + 1);
                }
            }
        }

        private static string Diagnose(Simulation sim, Building b)
        {
            if (!b.IsComplete)
            {
                if (b.HasAllMaterials) return null;
                foreach (var (good, n) in b.Type.Cost.Items())
                    if (b.Materials[good] < n) return Loc.T("Es fehlt: ") + Goods.Name(good);
                return null;
            }
            if (b.Health < b.Type.Health && !b.HasRepairMaterials && sim.CountJobs(b, JobKind.Build) > 0)
                foreach (var g in Goods.All)
                    if (b.Materials[g] < b.RepairNeed(g)) return Loc.T("Es fehlt: ") + Goods.Name(g);
            if (b.Type.Kind == BuildingKind.Watchtower && b.Shots == 0 && b.Inputs[Good.Stone] == 0 &&
                sim.CountJobs(b, JobKind.Guard) > 0) return Loc.T("Es fehlt: ") + Goods.Name(Good.Stone);
            if (b.Type.Kind == BuildingKind.BrawlSchool && sim.CountJobs(b, JobKind.Train) > 0)
                foreach (var (good, n) in TrainJob.Cost.Items())
                    if (b.Inputs[good] < n) return Loc.T("Es fehlt: ") + Goods.Name(good);
            var recipe = b.Type.Recipe;
            if (recipe == null) return null;
            if (b.Jammed) return Loc.T("Ausgang voll");
            if (b.Production >= 0 || b.Inputs.Contains(recipe.Inputs)) return null;
            if (sim.CountJobs(b, JobKind.Workshop) == 0) return null;
            foreach (var (good, _) in recipe.Inputs.Items()) return Loc.T("Es fehlt: ") + Goods.Name(good);
            return null;
        }
    }
}
