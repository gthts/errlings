using System;
using System.Collections.Generic;

namespace Errlings.Sim
{
    public enum Good { Log, Plank, Stone, Grain, Bread, Fish, SmokedFish, Gold }

    public static class Goods
    {
        public static readonly Good[] All = (Good[])Enum.GetValues(typeof(Good));
        private static readonly string[] Names = { "Stämme", "Bretter", "Steine", "Korn", "Brot", "Fisch", "Räucherfisch", "Gold" };
        public static string Name(Good g) => Loc.T(Names[(int)g]);
        public static bool IsFood(Good g) => g == Good.Bread || g == Good.SmokedFish || g == Good.Fish;
    }

    /// <summary>Menge je Ware.</summary>
    public sealed class GoodsBag
    {
        private readonly int[] _counts = new int[Goods.All.Length];

        public GoodsBag() { }
        public GoodsBag(params (Good good, int n)[] items)
        {
            foreach (var (good, n) in items) _counts[(int)good] += n;
        }

        public int this[Good g] => _counts[(int)g];
        public int Total
        {
            get { int sum = 0; foreach (var c in _counts) sum += c; return sum; }
        }
        public void Add(Good g, int n = 1) => _counts[(int)g] = Math.Max(0, _counts[(int)g] + n);
        public bool TryRemove(Good g, int n = 1)
        {
            if (_counts[(int)g] < n) return false;
            _counts[(int)g] -= n;
            return true;
        }
        public bool Contains(GoodsBag other)
        {
            for (int i = 0; i < _counts.Length; i++) if (_counts[i] < other._counts[i]) return false;
            return true;
        }
        public IEnumerable<(Good good, int n)> Items()
        {
            foreach (var g in Goods.All) if (this[g] > 0) yield return (g, this[g]);
        }
    }
}
