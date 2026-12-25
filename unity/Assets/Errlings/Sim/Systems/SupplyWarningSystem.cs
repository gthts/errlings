using System.Collections.Generic;

namespace Errlings.Sim
{
    /// <summary>
    /// Warnt, bevor es weh tut (1 Aufruf je Sekunde): wenn das Essen knapp wird und wenn eine Baustelle
    /// stillsteht, weil kein Material ankommt. Im Tutorial schweigt es.
    /// </summary>
    public sealed class SupplyWarningSystem : ISimSystem
    {
        private readonly bool[] _foodLow = new bool[2];
        private readonly float[] _quiet = new float[2];
        private sealed class Site { public int Delivered; public float Still; public bool Told; }
        private readonly Dictionary<int, Site> _sites = new Dictionary<int, Site>();

        public void Tick(Simulation sim, float dt)
        {
            if (sim.Settings.Calm) return;
            for (int f = 0; f < 2; f++)
            {
                _quiet[f] -= 1;
                int people = sim.Errlings.FindAll(e => e.Faction == f && !e.Gone).Count;
                int food = sim.FoodStock(f);
                if (!_foodLow[f] && food < people)
                {
                    _foodLow[f] = true;
                    var hall = sim.TownHall(f);
                    if (hall != null) sim.Emit(SimEventKind.FoodLow, hall.Door, f, hall.Id);
                }
                // Erst mit etwas Vorrat wird neu gewarnt, sonst meldet es sich bei jeder Mahlzeit.
                else if (food >= people + Balance.FoodPerChild) _foodLow[f] = false;
            }
            foreach (var b in sim.Buildings)
            {
                if (b.IsComplete || b.Destroyed) continue;
                if (!_sites.TryGetValue(b.Id, out var site)) _sites[b.Id] = site = new Site();
                if (b.HasAllMaterials || b.Materials.Total != site.Delivered)
                {
                    site.Delivered = b.Materials.Total;
                    site.Still = 0;
                    continue;
                }
                site.Still += 1;
                // Höchstens eine Meldung je Minute, auch wenn viele Baupläne warten.
                if (site.Told || site.Still < Balance.SiteStallSeconds || _quiet[b.Faction] > 0) continue;
                foreach (var (good, n) in b.Type.Cost.Items())
                {
                    if (b.Materials[good] >= n) continue;
                    site.Told = true;
                    _quiet[b.Faction] = 60;
                    sim.Emit(SimEventKind.SiteStalled, b.Door, b.Faction, b.Id, detail: (int)good + 1);
                    break;
                }
            }
        }
    }
}
