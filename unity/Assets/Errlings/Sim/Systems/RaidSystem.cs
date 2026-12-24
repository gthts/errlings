namespace Errlings.Sim
{
    /// <summary>
    /// Schickt Raufbolde zur nächsten Marke ihres Volks. Ein Volk ohne einen einzigen Raufbold wehrt sich
    /// notgedrungen mit bis zu vier gewöhnlichen Errlingen. Schläfer folgen erst, wenn man sie weckt.
    /// </summary>
    public sealed class RaidSystem : ISimSystem
    {
        private const int Militia = 4;

        public void Tick(Simulation sim, float dt)
        {
            if (sim.Marks.Count == 0) return;
            for (int faction = 0; faction < 2; faction++)
            {
                if (!sim.Marks.Exists(m => m.Faction == faction)) continue;
                bool trained = sim.Errlings.Exists(e => e.Faction == faction && !e.Gone && e.IsFighter);
                int going = sim.Errlings.FindAll(e => e.Faction == faction && e.Job is FightJob f && f.Mark != null).Count;
                foreach (var e in sim.Errlings)
                {
                    if (e.Faction != faction || e.Gone || e.IsChild || e.HeldBy >= 0 || e.Activity != null) continue;
                    if (e.Job.Kind == JobKind.Fight || e.Job.Kind == JobKind.Guard) continue;
                    if (trained ? !e.IsFighter : going >= Militia) continue;
                    RaidMark nearest = null;
                    foreach (var m in sim.Marks)
                        if (m.Faction == faction &&
                            (nearest == null || Vec2.Distance(m.Position, e.Position) < Vec2.Distance(nearest.Position, e.Position)))
                            nearest = m;
                    sim.SetJob(e, new FightJob(nearest, e.Job));
                    going++;
                }
            }
        }
    }
}
