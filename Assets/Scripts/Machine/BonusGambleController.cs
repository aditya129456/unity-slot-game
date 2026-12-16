using SlotGame.Core;

namespace SlotGame.Machine
{
    /// <summary>
    /// Encapsulates the Double-or-Nothing bonus mini-game offered after standard/big wins.
    /// Uses the same IRandomProvider abstraction for fair 50/50 resolution.
    /// </summary>
    public sealed class BonusGambleController
    {
        private readonly IRandomProvider _random;

        public BonusGambleController(IRandomProvider random)
        {
            _random = random;
        }

        /// <summary>
        /// Resolves a fair 50/50 coin flip using unbiased RNG.
        /// </summary>
        public bool PlayDoubleOrNothing(out int rolledFace)
        {
            rolledFace = _random.NextInt(0, 2);
            return rolledFace == 1;
        }
    }
}
