using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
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

            return _weights.Length - 1;
        }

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
