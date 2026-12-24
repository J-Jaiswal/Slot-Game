using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    // Picks reel outcomes using weighted random selection (no Unity dependencies).
    public class OutcomeGenerator
    {
        private readonly IRandomProvider _random;
        private readonly int[] _weights;
        private readonly int _totalWeight;

        public int SymbolCount => _weights.Length;
        public int TotalWeight => _totalWeight;

        public OutcomeGenerator(IRandomProvider random, IReadOnlyList<int> weights)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            if (weights == null || weights.Count == 0)
            {
                throw new ArgumentException("At least one symbol weight is required.", nameof(weights));
            }

            _random = random;
            _weights = new int[weights.Count];

            // Copy weights so changes outside this class can't break _totalWeight.
            int total = 0;
            for (int i = 0; i < weights.Count; i++)
            {
                if (weights[i] <= 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(weights), "Each symbol weight must be greater than 0.");
                }

                _weights[i] = weights[i];
                total += weights[i];
            }

            _totalWeight = total;
        }

        // Walks cumulative weight buckets to map a roll in [0, _totalWeight) to a symbol index.
        // Example for [6, 5, 3, 2] (total 16): 0..5 -> 0, 6..10 -> 1, 11..13 -> 2, 14..15 -> 3.
        public int PickSymbolIndex()
        {
            int roll = _random.NextInt(0, _totalWeight);
            int runningTotal = 0;

            for (int i = 0; i < _weights.Length; i++)
            {
                runningTotal += _weights[i];
                if (roll < runningTotal)
                {
                    return i;
                }
            }

            // Safety fallback if a custom IRandomProvider returns an out-of-range value.
            return _weights.Length - 1;
        }

        // Rolls each reel independently so one reel never affects the others.
        public int[] GenerateOutcome(int reelCount)
        {
            if (reelCount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(reelCount), "Reel count must be greater than 0.");
            }

            int[] result = new int[reelCount];
            for (int i = 0; i < reelCount; i++)
            {
                result[i] = PickSymbolIndex();
            }

            return result;
        }
    }
}
