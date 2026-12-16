using System;
using System.Collections.Generic;

namespace SlotGame.Core
{
    /// <summary>
    /// Samples reel outcomes independently according to configured symbol weights.
    /// Uses cumulative distribution sampling on top of an injected IRandomProvider.
    /// </summary>
    public sealed class WeightedRngEngine
    {
        private readonly IRandomProvider _random;
        private readonly List<SymbolDefinition> _symbols;
        private readonly int _totalWeight;

        public WeightedRngEngine(IRandomProvider random, IEnumerable<SymbolDefinition> symbols)
        {
            if (random == null)
            {
                throw new ArgumentNullException("random");
            }
            if (symbols == null)
            {
                throw new ArgumentNullException("symbols");
            }

            _random = random;
            _symbols = new List<SymbolDefinition>(symbols);
            if (_symbols.Count == 0)
            {
                throw new ArgumentException("At least one symbol definition is required.", "symbols");
            }

            int sum = 0;
            for (int i = 0; i < _symbols.Count; i++)
            {
                if (_symbols[i].Weight <= 0)
                {
                    throw new ArgumentException("All symbol weights must be positive.", "symbols");
                }
                sum += _symbols[i].Weight;
            }
            _totalWeight = sum;
        }

        public int TotalWeight
        {
            get { return _totalWeight; }
        }

        /// <summary>
        /// Independently rolls one symbol for each of the requested reels.
        /// Each reel roll is statistically independent so past outcomes never bias future spins.
        /// </summary>
        public SymbolType[] RollReels(int reelCount)
        {
            if (reelCount <= 0)
            {
                throw new ArgumentOutOfRangeException("reelCount", "Reel count must be positive.");
            }

            SymbolType[] result = new SymbolType[reelCount];
            for (int i = 0; i < reelCount; i++)
            {
                result[i] = RollSingleSymbol();
            }
            return result;
        }

        /// <summary>
        /// Picks a single symbol via cumulative weight lookup in [0, TotalWeight).
        /// </summary>
        public SymbolType RollSingleSymbol()
        {
            int roll = _random.NextInt(0, _totalWeight);
            int cumulative = 0;

            for (int i = 0; i < _symbols.Count; i++)
            {
                cumulative += _symbols[i].Weight;
                if (roll < cumulative)
                {
                    return _symbols[i].Type;
                }
            }

            // Fallback should be unreachable because roll < _totalWeight.
            return _symbols[_symbols.Count - 1].Type;
        }
    }
}
