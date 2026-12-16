using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Immutable configuration metadata for a single slot symbol.
    /// Kept independent of UnityEngine so core probability and payout math can be unit-tested cleanly.
    /// </summary>
    [Serializable]
    public class SymbolDefinition
    {
        public SymbolType Type;
        public string DisplayName;
        public int Weight;
        public int ThreeOfAKindMultiplier;
        public bool IsWild;

        public SymbolDefinition() { }

        public SymbolDefinition(
            SymbolType type,
            string displayName,
            int weight,
            int threeOfAKindMultiplier,
            bool isWild = false)
        {
            if (weight <= 0)
            {
                throw new ArgumentOutOfRangeException("weight", "Symbol weight must be positive.");
            }

            if (threeOfAKindMultiplier < 0)
            {
                throw new ArgumentOutOfRangeException("threeOfAKindMultiplier", "Multiplier cannot be negative.");
            }

            Type = type;
            DisplayName = displayName;
            Weight = weight;
            ThreeOfAKindMultiplier = threeOfAKindMultiplier;
            IsWild = isWild;
        }
    }
}
