using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Evaluates 3-reel outcomes against the slot machine paytable,
    /// supporting core 3-of-a-kind matches, Wild Star substitution + 2x multiplier,
    /// 2-Cherry consolation payouts, and Free Spin bonus triggers.
    /// </summary>
    public sealed class PaytableEvaluator
    {
        public const int ReelCount = 3;
        public const int TwoCherryMultiplier = 1;
        public const int WildSubstitutionBonusMultiplier = 1;
        public const int FreeSpinPayoutMultiplier = 2;
        public const int TwoWildFreeSpins = 2;
        public const int ThreeWildFreeSpins = 5;

        private readonly Dictionary<SymbolType, SymbolDefinition> _definitions;

        public PaytableEvaluator(IEnumerable<SymbolDefinition> definitions)
        {
            if (definitions == null)
            {
                throw new ArgumentNullException("definitions");
            }

            _definitions = new Dictionary<SymbolType, SymbolDefinition>();
            foreach (SymbolDefinition def in definitions)
            {
                _definitions[def.Type] = def;
            }
        }

        /// <summary>
        /// Builds the default balanced symbol configuration and payout multipliers.
        /// </summary>
        public static List<SymbolDefinition> CreateDefaultDefinitions()
        {
            return new List<SymbolDefinition>
            {
                new SymbolDefinition(SymbolType.Cherry, "Cherry", 36, 4, false),
                new SymbolDefinition(SymbolType.Bell, "Golden Bell", 28, 6, false),
                new SymbolDefinition(SymbolType.TripleBar, "Triple BAR", 20, 10, false),
                new SymbolDefinition(SymbolType.Seven, "Lucky 7", 11, 25, false),
                new SymbolDefinition(SymbolType.WildStar, "Wild Star", 5, 40, true)
            };
        }

        /// <summary>
        /// Evaluates a 3-symbol payline and returns a complete payout & bonus breakdown.
        /// </summary>
        public SpinOutcome Evaluate(SymbolType[] reels, int betAmount, bool isFreeSpin)
        {
            if (reels == null || reels.Length != ReelCount)
            {
                throw new ArgumentException("PaytableEvaluator requires exactly 3 reel symbols.", "reels");
            }
            if (betAmount <= 0)
            {
                throw new ArgumentOutOfRangeException("betAmount", "Bet amount must be positive.");
            }

            int wildCount = 0;
            SymbolType? firstNonWild = null;
            bool allNonWildsMatch = true;

            for (int i = 0; i < ReelCount; i++)
            {
                SymbolDefinition def = GetDefinition(reels[i]);
                if (def.IsWild)
                {
                    wildCount++;
                }
                else if (!firstNonWild.HasValue)
                {
                    firstNonWild = reels[i];
                }
                else if (firstNonWild.Value != reels[i])
                {
                    allNonWildsMatch = false;
                }
            }

            // Bonus Free Spins: 2 Wild Stars -> +2 Free Spins, 3 Wild Stars -> +5 Free Spins.
            int freeSpinsAwarded = 0;
            if (wildCount == 2)
            {
                freeSpinsAwarded = TwoWildFreeSpins;
            }
            else if (wildCount >= 3)
            {
                freeSpinsAwarded = ThreeWildFreeSpins;
            }

            // Case 1: Pure 3-of-a-kind Wild Stars -> Mega Wild Jackpot.
            if (wildCount == ReelCount)
            {
                SymbolDefinition wildDef = GetDefinition(SymbolType.WildStar);
                int bonusMult = isFreeSpin ? FreeSpinPayoutMultiplier : 1;
                int total = betAmount * wildDef.ThreeOfAKindMultiplier * bonusMult;
                return new SpinOutcome(
                    reels,
                    betAmount,
                    wildDef.ThreeOfAKindMultiplier,
                    bonusMult,
                    total,
                    freeSpinsAwarded,
                    WinTier.Jackpot,
                    string.Format("MEGA WILD JACKPOT! +{0}G & {1} FREE SPINS!", total, freeSpinsAwarded),
                    false,
                    isFreeSpin,
                    false);
            }

            // Case 2: All 3 reels match (either naturally or completed via Wild substitution).
            if (allNonWildsMatch && firstNonWild.HasValue)
            {
                SymbolDefinition matchedDef = GetDefinition(firstNonWild.Value);
                bool usedWild = wildCount > 0;
                int bonusMult = 1;
                if (usedWild)
                {
                    bonusMult *= WildSubstitutionBonusMultiplier;
                }
                if (isFreeSpin)
                {
                    bonusMult *= FreeSpinPayoutMultiplier;
                }

                int total = betAmount * matchedDef.ThreeOfAKindMultiplier * bonusMult;
                WinTier tier = DetermineWinTier(matchedDef.Type, usedWild);

                string label = usedWild
                    ? string.Format("WILD {0} TRIPLE! ({1}x) +{2}G", matchedDef.DisplayName.ToUpperInvariant(), bonusMult, total)
                    : string.Format("TRIPLE {0}! +{1}G", matchedDef.DisplayName.ToUpperInvariant(), total);

                if (freeSpinsAwarded > 0)
                {
                    label = string.Format("{0} (+{1} FREE SPINS!)", label, freeSpinsAwarded);
                }

                return new SpinOutcome(
                    reels,
                    betAmount,
                    matchedDef.ThreeOfAKindMultiplier,
                    bonusMult,
                    total,
                    freeSpinsAwarded,
                    tier,
                    label,
                    usedWild,
                    isFreeSpin,
                    false);
            }

            // Case 3: Consolation win — 2 Cherries anywhere on the payline (or Cherry + Wild already covered above when only 1 non-wild).
            int cherryCount = 0;
            for (int i = 0; i < ReelCount; i++)
            {
                if (reels[i] == SymbolType.Cherry)
                {
                    cherryCount++;
                }
            }

            if (cherryCount == 2)
            {
                int bonusMult = isFreeSpin ? FreeSpinPayoutMultiplier : 1;
                int total = betAmount * TwoCherryMultiplier * bonusMult;
                return new SpinOutcome(
                    reels,
                    betAmount,
                    TwoCherryMultiplier,
                    bonusMult,
                    total,
                    freeSpinsAwarded,
                    WinTier.Consolation,
                    string.Format("DOUBLE CHERRY! +{0}G", total),
                    false,
                    isFreeSpin,
                    IsNearMissPair(reels));
            }

            // Case 4: No line payout (though 2 Wilds wouldn't hit here because allNonWildsMatch is always true with 2 Wilds).
            bool nearMiss = IsNearMissPair(reels);
            return new SpinOutcome(
                reels,
                betAmount,
                0,
                1,
                0,
                freeSpinsAwarded,
                WinTier.None,
                nearMiss ? "SO CLOSE! TRY AGAIN!" : "NO MATCH — SPIN AGAIN!",
                false,
                isFreeSpin,
                nearMiss);
        }

        private SymbolDefinition GetDefinition(SymbolType type)
        {
            SymbolDefinition def;
            if (_definitions.TryGetValue(type, out def))
            {
                return def;
            }
            throw new KeyNotFoundException("Missing SymbolDefinition for " + type);
        }

        private static WinTier DetermineWinTier(SymbolType symbol, bool usedWild)
        {
            if (symbol == SymbolType.Seven)
            {
                return WinTier.Jackpot;
            }
            if (symbol == SymbolType.TripleBar || usedWild)
            {
                return WinTier.BigWin;
            }
            return WinTier.Standard;
        }

        /// <summary>
        /// Detects suspenseful near-misses when the first two reels are compatible (same symbol or either is Wild),
        /// used by ReelManager to extend Reel 3's spin duration for tension.
        /// </summary>
        public bool IsNearMissPair(SymbolType[] reels)
        {
            if (reels == null || reels.Length < 2)
            {
                return false;
            }

            bool r0Wild = GetDefinition(reels[0]).IsWild;
            bool r1Wild = GetDefinition(reels[1]).IsWild;
            return reels[0] == reels[1] || r0Wild || r1Wild;
        }
    }
}
