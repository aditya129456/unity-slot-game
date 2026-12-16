using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Deterministic seeded random provider for unit tests and reproducible simulations.
    /// </summary>
    public sealed class SeededRandomProvider : IRandomProvider
    {
        private readonly Random _random;

        public SeededRandomProvider(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException("maxExclusive", "maxExclusive must be greater than minInclusive.");
            }

            return _random.Next(minInclusive, maxExclusive);
        }
    }
}
