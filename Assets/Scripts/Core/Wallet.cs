using System;

namespace SlotGame.Core
{
    // Tracks the player's credits and prevents spending more than available.
    public class Wallet
    {
        // Public read, private write so only Wallet methods can change the balance.
        public int Credits { get; private set; }

        public Wallet(int startingCredits)
        {
            if (startingCredits < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingCredits), "Starting credits cannot be negative.");
            }

            Credits = startingCredits;
        }

        public bool CanAfford(int amount)
        {
            return amount > 0 && Credits >= amount;
        }

        // Deducts amount and returns true if affordable; otherwise leaves Credits unchanged.
        public bool TrySpend(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Spend amount must be greater than 0.");
            }

            if (Credits < amount)
            {
                return false;
            }

            Credits -= amount;
            return true;
        }

        public void Add(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Amount to add cannot be negative.");
            }

            Credits += amount;
        }

        public void Reset(int startingCredits)
        {
            if (startingCredits < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingCredits), "Starting credits cannot be negative.");
            }

            Credits = startingCredits;
        }
    }
}
