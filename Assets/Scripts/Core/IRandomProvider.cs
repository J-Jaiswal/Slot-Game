namespace SlotGame.Core
{
    // Interface for random number generation so tests can swap in a fake RNG.
    public interface IRandomProvider
    {
        // Returns a random int >= minInclusive and < maxExclusive.
        int NextInt(int minInclusive, int maxExclusive);
    }
}
