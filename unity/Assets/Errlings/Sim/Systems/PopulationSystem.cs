namespace Errlings.Sim
{
    /// <summary>Nachwuchs: braucht freie Betten, Essensvorrat und halbwegs gute Laune.</summary>
    public sealed class PopulationSystem : ISimSystem
    {
        private readonly float[] _progress = new float[2];
        private const float SecondsPerChild = 110f;

        public void Tick(Simulation sim, float dt)
        {
            for (int f = 0; f < 2; f++)
            {
                int beds = 0, people = 0;
                float mood = 0;
                Building house = null;
                foreach (var b in sim.Buildings)
                {
                    if (b.Faction != f || !b.IsComplete || b.Destroyed) continue;
                    beds += b.Type.Beds;
                    if (b.Type.Kind == BuildingKind.House) house = house == null || sim.Rng.Chance(0.5f) ? b : house;
                }
                foreach (var e in sim.Errlings)
                    if (e.Faction == f && !e.Gone) { people++; mood += e.Mood; }
                if (house == null || people < 2 || people >= beds || people >= Balance.MaxErrlingsPerFaction) continue;
                mood /= people;
                if (mood < 50 || sim.FoodStock(f) < people + Balance.FoodPerChild) continue;
                _progress[f] += mood > 70 ? 1.3f : 1f;
                if (_progress[f] < SecondsPerChild) continue;
                _progress[f] = 0;
                // Das Kind will versorgt sein.
                for (int i = 0; i < Balance.FoodPerChild; i++) sim.TakeFood(f, house.Center, out _);
                var child = sim.AddErrling(f, house.Door);
                child.ChildSeconds = Balance.ChildSeconds;
                child.Tiredness = 0;
                sim.Emit(SimEventKind.Born, house.Door, f, child.Id);
            }
        }
    }
}
