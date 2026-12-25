namespace Errlings.Sim
{
    /// <summary>Was ein Volk für Nachwuchs hat und was ihm dazu fehlt.</summary>
    public struct Offspring
    {
        public int People, Beds, Food;
        /// <summary>Laune im Schnitt.</summary>
        public float Mood;
        /// <summary>Ein fertiges Wohnhaus, sonst null.</summary>
        public Building House;

        public bool NoBed => People >= Beds;
        public bool Crowded => People >= Balance.MaxErrlingsPerFaction;
        public bool BadMood => Mood < Balance.ChildMood;
        public int FoodNeeded => People + Balance.FoodPerChild;
        public bool Hungry => Food < FoodNeeded;
        public bool Possible => House != null && People >= 2 && !NoBed && !Crowded && !BadMood && !Hungry;
    }

    /// <summary>Nachwuchs: braucht ein Wohnhaus, freie Betten, Essensvorrat und halbwegs gute Laune.</summary>
    public sealed class PopulationSystem : ISimSystem
    {
        private readonly float[] _progress = new float[2];
        private const float SecondsPerChild = 110f;

        /// <summary>Wie weit das nächste Kind gediehen ist, 0 bis 1.</summary>
        public float Progress(int faction) => _progress[faction] / SecondsPerChild;

        public static Offspring Look(Simulation sim, int faction)
        {
            var look = new Offspring();
            foreach (var b in sim.Buildings)
            {
                if (b.Faction != faction || !b.IsComplete || b.Destroyed) continue;
                look.Beds += b.Type.Beds;
                if (b.Type.Kind == BuildingKind.House) look.House = b;
            }
            foreach (var e in sim.Errlings)
                if (e.Faction == faction && !e.Gone) { look.People++; look.Mood += e.Mood; }
            if (look.People > 0) look.Mood /= look.People;
            look.Food = sim.FoodStock(faction);
            return look;
        }

        public void Tick(Simulation sim, float dt)
        {
            for (int f = 0; f < 2; f++)
            {
                var look = Look(sim, f);
                if (!look.Possible) continue;
                _progress[f] += look.Mood > 70 ? 1.3f : 1f;
                if (_progress[f] < SecondsPerChild) continue;
                _progress[f] = 0;
                // Irgendeines der Wohnhäuser.
                var houses = sim.Buildings.FindAll(b => b.Faction == f && b.IsComplete && !b.Destroyed &&
                                                        b.Type.Kind == BuildingKind.House);
                var house = houses[(int)sim.Rng.Range(0, houses.Count - 0.001f)];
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
