namespace SlotGame.Core
{
    /// <summary>
    /// Abstraction over random integer generation.
    /// Allows swapping cryptographic RNG in production with deterministic seeded RNG in automated tests.
    /// </summary>
    public interface IRandomProvider
    {
        /// <summary>
        /// Returns a uniformly distributed integer in the half-open interval [minInclusive, maxExclusive).
        /// </summary>
        int NextInt(int minInclusive, int maxExclusive);
    }
}
