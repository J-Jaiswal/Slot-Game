using System;

namespace SlotGame.Core
{
    // Default RNG implementation using C#'s System.Random.
    public class SystemRandomProvider : IRandomProvider
    {
        private readonly Random _random;

        public SystemRandomProvider()
        {
            _random = new Random();
        }

        // Seeded constructor for reproducible rolls while debugging.
        public SystemRandomProvider(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }
    }
}
