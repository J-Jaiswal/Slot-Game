using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Data
{
    // Holds the symbols, starting credits, and bet options for the game.
    [CreateAssetMenu(fileName = "PaytableData", menuName = "Slot Game/Paytable Data")]
    public class PaytableData : ScriptableObject
    {
        [Header("Symbols")]
        [SerializeField] private List<SymbolData> _symbols = new List<SymbolData>();

        [Header("Economy")]
        [SerializeField, Min(0)] private int _startingCredits = 1000;
        [SerializeField] private int[] _betOptions = new int[] { 10, 50, 100 };
        [SerializeField, Min(1)] private int _bigWinMultiplier = 150;

        public IReadOnlyList<SymbolData> Symbols => _symbols;
        public int StartingCredits => _startingCredits;
        public IReadOnlyList<int> BetOptions => _betOptions;
        public int BigWinMultiplier => _bigWinMultiplier;

        public int MinimumBet
        {
            get
            {
                if (_betOptions == null || _betOptions.Length == 0)
                {
                    return 0;
                }

                int min = _betOptions[0];
                for (int i = 1; i < _betOptions.Length; i++)
                {
                    if (_betOptions[i] < min)
                    {
                        min = _betOptions[i];
                    }
                }

                return min;
            }
        }

        public SymbolData GetSymbol(int index)
        {
            return _symbols[index];
        }

        // Convert to plain int arrays so Core classes don't depend on Unity types.
        public int[] GetWeights()
        {
            int[] weights = new int[_symbols.Count];
            for (int i = 0; i < _symbols.Count; i++)
            {
                weights[i] = _symbols[i].Weight;
            }

            return weights;
        }

        public int[] GetMultipliers()
        {
            int[] multipliers = new int[_symbols.Count];
            for (int i = 0; i < _symbols.Count; i++)
            {
                multipliers[i] = _symbols[i].PayoutMultiplier;
            }

            return multipliers;
        }
    }
}
