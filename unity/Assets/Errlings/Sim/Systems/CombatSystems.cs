namespace Errlings.Sim
{
    /// <summary>Bemannte Wachtürme bewerfen Gegner in Reichweite.</summary>
    public sealed class WatchtowerSystem : ISimSystem
    {
        public const float Range = 6f;

        public void Tick(Simulation sim, float dt)
        {
            foreach (var b in sim.Buildings)
            {
                if (b.Destroyed || !b.IsComplete || b.Type.Kind != BuildingKind.Watchtower) continue;
                b.ShootCooldown -= dt;
                if (b.ShootCooldown > 0) continue;
                var guard = sim.Errlings.Find(e => !e.Gone && e.InTower && e.Job.Building == b);
                if (guard == null) continue;
                var foe = sim.NearestErrling(1 - b.Faction, b.Center, Range, e => e.HeldBy < 0 && !e.IsChild && !e.InTower);
                if (foe == null) continue;
                // Ohne Steine keine Matschkugeln: Aus einem Stein werden zwei.
                if (b.Shots == 0)
                {
                    if (!b.Inputs.TryRemove(Good.Stone)) continue;
                    b.Shots = Balance.ThrowsPerStone;
                }
                b.Shots--;
                // Ein Raufbold wirft doppelt so schnell.
                b.ShootCooldown = guard.IsFighter ? 1f : 2f;
                sim.Emit(SimEventKind.Throw, b.Center, b.Faction, b.Id, foe.Position);
                sim.DamageErrling(foe, 4f);
            }
        }
    }

    /// <summary>Sieg und Niederlage.</summary>
    public sealed class DefeatSystem : ISimSystem
    {
        private readonly int[] _abandoned = new int[2];

        public void Tick(Simulation sim, float dt)
        {
            for (int f = 0; f < 2; f++)
            {
                bool people = sim.Errlings.Exists(e => e.Faction == f && !e.Gone);
                bool houses = sim.Buildings.Exists(b => b.Faction == f && !b.Destroyed && b.Type.Kind != BuildingKind.Harbor);
                // Verlassene Häuser verfallen nach kurzer Zeit.
                _abandoned[f] = people ? 0 : _abandoned[f] + 1;
                if (!people && (!houses || _abandoned[f] > 10)) sim.Win(1 - f);
            }
        }
    }
}
