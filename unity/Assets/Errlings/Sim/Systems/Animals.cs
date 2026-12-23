using System.Collections.Generic;

namespace Errlings.Sim
{
    public enum AnimalKind { Storch, Schmetterling }

    /// <summary>Durchziehendes Tier, das Tierliebhaber ablenkt.</summary>
    public sealed class Animal
    {
        public readonly int Id;
        public readonly AnimalKind Kind;
        public Vec2 Position;
        public readonly Vec2 Velocity;
        public float Life;
        public Animal(int id, AnimalKind kind, Vec2 position, Vec2 velocity, float life)
        {
            Id = id; Kind = kind; Position = position; Velocity = velocity; Life = life;
        }
        public bool Gone => Life <= 0;
    }

    public sealed class AnimalSystem
    {
        public readonly List<Animal> Animals = new List<Animal>();
        private float _nextStork = 50f, _nextButterfly = 25f;
        private int _nextId = 1;

        public void Tick(Simulation sim, float dt)
        {
            _nextStork -= dt;
            _nextButterfly -= dt;
            if (_nextStork <= 0)
            {
                _nextStork = sim.Rng.Range(70f, 130f);
                // Der Storch fliegt über ein bewohntes Fleckchen.
                if (sim.Errlings.Count > 0)
                {
                    var target = sim.Rng.Pick(sim.Errlings).Position;
                    var dir = sim.Rng.Chance(0.5f) ? new Vec2(1.6f, 0.3f) : new Vec2(-1.6f, -0.3f);
                    var a = new Animal(_nextId++, AnimalKind.Storch, target - dir * 12f, dir, 24f);
                    Animals.Add(a);
                    sim.Emit(SimEventKind.Stork, target, -1, a.Id);
                }
            }
            if (_nextButterfly <= 0 && sim.Errlings.Count > 0)
            {
                _nextButterfly = sim.Rng.Range(30f, 60f);
                var p = sim.Rng.Pick(sim.Errlings).Position + new Vec2(sim.Rng.Range(-3f, 3f), sim.Rng.Range(-3f, 3f));
                Animals.Add(new Animal(_nextId++, AnimalKind.Schmetterling, p,
                    new Vec2(sim.Rng.Range(-0.4f, 0.4f), sim.Rng.Range(-0.4f, 0.4f)), 20f));
            }
            for (int i = Animals.Count - 1; i >= 0; i--)
            {
                var a = Animals[i];
                a.Position += a.Velocity * dt;
                a.Life -= dt;
                if (a.Gone) Animals.RemoveAt(i);
            }
        }
    }
}
