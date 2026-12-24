using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    // Read-only result returned after evaluating a spin.
    public readonly struct SpinPayout
    {
        public bool IsWin { get; }
        public int WinningSymbolIndex { get; }
        public int Multiplier { get; }
        public int Amount { get; }

        public SpinPayout(bool isWin, int winningSymbolIndex, int multiplier, int amount)
        {
            IsWin = isWin;
            WinningSymbolIndex = winningSymbolIndex;
            Multiplier = multiplier;
            Amount = amount;
        }

        public static SpinPayout Loss => new SpinPayout(false, -1, 0, 0);
    }

    // Checks the middle row and calculates bet * multiplier when all symbols match.
    public class PayoutEvaluator
    {
        private readonly int[] _multipliers;

        public PayoutEvaluator(IReadOnlyList<int> multipliers)
        {
            if (multipliers == null || multipliers.Count == 0)
            {
                throw new ArgumentException("At least one payout multiplier is required.", nameof(multipliers));
            }

            // Defensive copy so external edits don't alter payout rules mid-game.
            _multipliers = new int[multipliers.Count];
            for (int i = 0; i < multipliers.Count; i++)
            {
                if (multipliers[i] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(multipliers), "Multipliers cannot be negative.");
                }

                _multipliers[i] = multipliers[i];
            }
        }

        // Expects one symbol index per reel from the middle row only.
        public SpinPayout Evaluate(IReadOnlyList<int> middleRowSymbols, int bet)
        {
            if (middleRowSymbols == null || middleRowSymbols.Count == 0)
            {
                throw new ArgumentException("Middle row symbols cannot be null or empty.", nameof(middleRowSymbols));
            }

            if (bet <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bet), "Bet must be greater than 0.");
            }

            int firstSymbol = middleRowSymbols[0];
            if (firstSymbol < 0 || firstSymbol >= _multipliers.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(middleRowSymbols), "Symbol index is out of range.");
            }

            // Finish checking every index even after a mismatch so bad data still throws.
            bool allMatch = true;
            for (int i = 1; i < middleRowSymbols.Count; i++)
            {
                int current = middleRowSymbols[i];
                if (current < 0 || current >= _multipliers.Length)
                {
                    throw new ArgumentOutOfRangeException(nameof(middleRowSymbols), "Symbol index is out of range.");
                }

                if (current != firstSymbol)
                {
                    allMatch = false;
                }
            }

            if (!allMatch)
            {
                return SpinPayout.Loss;
            }

            int multiplier = _multipliers[firstSymbol];
            int winAmount = bet * multiplier;

            return new SpinPayout(true, firstSymbol, multiplier, winAmount);
        }
    }
}
