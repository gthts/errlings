using System;
using System.Collections.Generic;

namespace Errlings.Sim
{
    /// <summary>Zufall mit festem Startwert, damit Partien reproduzierbar sind.</summary>
    public sealed class Rng
    {
        private readonly Random _random;
        public Rng(int seed) { _random = new Random(seed); }
        public float Value() => (float)_random.NextDouble();
        public float Range(float min, float max) => min + Value() * (max - min);
        public int Range(int min, int maxExclusive) => _random.Next(min, maxExclusive);
        public bool Chance(float probability) => Value() < probability;
        public T Pick<T>(IReadOnlyList<T> list) => list[_random.Next(list.Count)];
    }
}
