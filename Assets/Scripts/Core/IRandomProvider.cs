namespace SlotGame.Core
{
    public interface IRandomProvider
    {
        int NextInt(int minInclusive, int maxExclusive);
    }
}
