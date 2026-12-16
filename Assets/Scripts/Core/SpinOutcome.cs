using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Immutable summary of a single 3-reel spin evaluation, including payout breakdown and bonus triggers.
    /// </summary>
    [Serializable]
    public sealed class SpinOutcome
    {
        public SymbolType[] Reels { get; private set; }
        public int BetAmount { get; private set; }
        public int BaseMultiplier { get; private set; }
        public int BonusMultiplier { get; private set; }
        public int TotalPayout { get; private set; }
        public int FreeSpinsAwarded { get; private set; }
        public WinTier Tier { get; private set; }
        public string Description { get; private set; }
        public bool UsedWildSubstitution { get; private set; }
        public bool WasFreeSpin { get; private set; }
        public bool IsNearMiss { get; private set; }

        public bool IsWin
        {
            get { return TotalPayout > 0 || FreeSpinsAwarded > 0; }
        }

        public SpinOutcome(
            SymbolType[] reels,
            int betAmount,
            int baseMultiplier,
            int bonusMultiplier,
            int totalPayout,
            int freeSpinsAwarded,
            WinTier tier,
            string description,
            bool usedWildSubstitution,
            bool wasFreeSpin,
            bool isNearMiss)
        {
            Reels = reels;
            BetAmount = betAmount;
            BaseMultiplier = baseMultiplier;
            BonusMultiplier = bonusMultiplier;
            TotalPayout = totalPayout;
            FreeSpinsAwarded = freeSpinsAwarded;
            Tier = tier;
            Description = description;
            UsedWildSubstitution = usedWildSubstitution;
            WasFreeSpin = wasFreeSpin;
            IsNearMiss = isNearMiss;
        }
    }
}
