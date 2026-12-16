using System;

namespace SlotGame.Core
{
    /// <summary>
    /// Manages player credits, bet selection, Free Spins bank, and lifetime session statistics.
    /// Notifies listeners via events when any balance state changes.
    /// </summary>
    public sealed class PlayerWallet
    {
        public static readonly int[] DefaultBetTiers = new[] { 10, 25, 50, 100 };
        public const int DefaultStartingCredits = 1000;
        public const int BailoutCredits = 500;

        private readonly int[] _betTiers;
        private int _betIndex;

        public int Credits { get; private set; }
        public int FreeSpinsRemaining { get; private set; }
        public int TotalSpins { get; private set; }
        public int TotalWins { get; private set; }
        public int BiggestWin { get; private set; }
        public int LastWinAmount { get; private set; }

        public int CurrentBet
        {
            get { return _betTiers[_betIndex]; }
        }

        public bool HasFreeSpins
        {
            get { return FreeSpinsRemaining > 0; }
        }

        public event Action<int> OnCreditsChanged;
        public event Action<int> OnBetChanged;
        public event Action<int> OnFreeSpinsChanged;

        public PlayerWallet(int startingCredits = DefaultStartingCredits, int[] betTiers = null)
        {
            if (startingCredits < 0)
            {
                throw new ArgumentOutOfRangeException("startingCredits", "Starting credits cannot be negative.");
            }

            _betTiers = (betTiers != null && betTiers.Length > 0) ? betTiers : DefaultBetTiers;
            _betIndex = 0;
            Credits = startingCredits;
        }

        public bool CanSpin()
        {
            return HasFreeSpins || Credits >= CurrentBet;
        }

        public bool IsOutOfCreditsForMinimumBet()
        {
            return !HasFreeSpins && Credits < _betTiers[0];
        }

        /// <summary>
        /// Deducts either 1 Free Spin or CurrentBet credits before starting a spin.
        /// Returns true if the spin was funded as a Free Spin.
        /// </summary>
        public bool TryConsumeSpinCost(out bool usedFreeSpin)
        {
            if (FreeSpinsRemaining > 0)
            {
                FreeSpinsRemaining--;
                TotalSpins++;
                usedFreeSpin = true;
                RaiseFreeSpinsChanged();
                return true;
            }

            if (Credits < CurrentBet)
            {
                usedFreeSpin = false;
                return false;
            }

            Credits -= CurrentBet;
            TotalSpins++;
            usedFreeSpin = false;
            RaiseCreditsChanged();
            return true;
        }

        /// <summary>
        /// Credits winnings and newly awarded Free Spins from an evaluated SpinOutcome.
        /// </summary>
        public void ApplyOutcome(SpinOutcome outcome)
        {
            if (outcome == null)
            {
                throw new ArgumentNullException("outcome");
            }

            LastWinAmount = outcome.TotalPayout;

            if (outcome.TotalPayout > 0)
            {
                Credits += outcome.TotalPayout;
                TotalWins++;
                if (outcome.TotalPayout > BiggestWin)
                {
                    BiggestWin = outcome.TotalPayout;
                }
                RaiseCreditsChanged();
            }

            if (outcome.FreeSpinsAwarded > 0)
            {
                FreeSpinsRemaining += outcome.FreeSpinsAwarded;
                RaiseFreeSpinsChanged();
            }
        }

        /// <summary>
        /// Applies the result of a Double-or-Nothing bonus gamble on the most recent win.
        /// </summary>
        public int SettleDoubleOrNothing(int stakedWinAmount, bool playerWon)
        {
            if (stakedWinAmount <= 0 || stakedWinAmount > Credits)
            {
                return 0;
            }

            if (playerWon)
            {
                // Player already received stakedWinAmount; winning doubles it by adding another stakedWinAmount.
                Credits += stakedWinAmount;
                LastWinAmount = stakedWinAmount * 2;
                if (LastWinAmount > BiggestWin)
                {
                    BiggestWin = LastWinAmount;
                }
                RaiseCreditsChanged();
                return LastWinAmount;
            }

            // Losing forfeits the stakedWinAmount that had been added.
            Credits -= stakedWinAmount;
            LastWinAmount = 0;
            RaiseCreditsChanged();
            return 0;
        }

        public void CycleBet(int delta)
        {
            if (_betTiers.Length <= 1)
            {
                return;
            }

            _betIndex = (_betIndex + delta) % _betTiers.Length;
            if (_betIndex < 0)
            {
                _betIndex += _betTiers.Length;
            }
            RaiseBetChanged();
        }

        public void GrantBailoutCredits(int amount = BailoutCredits)
        {
            if (amount <= 0)
            {
                return;
            }

            Credits += amount;
            RaiseCreditsChanged();
        }

        public void RestoreSnapshot(int credits, int betIndex, int freeSpins, int totalSpins, int totalWins, int biggestWin)
        {
            Credits = Math.Max(0, credits);
            _betIndex = Math.Max(0, Math.Min(betIndex, _betTiers.Length - 1));
            FreeSpinsRemaining = Math.Max(0, freeSpins);
            TotalSpins = Math.Max(0, totalSpins);
            TotalWins = Math.Max(0, totalWins);
            BiggestWin = Math.Max(0, biggestWin);
            RaiseCreditsChanged();
            RaiseBetChanged();
            RaiseFreeSpinsChanged();
        }

        public int BetIndex
        {
            get { return _betIndex; }
        }

        private void RaiseCreditsChanged()
        {
            Action<int> handler = OnCreditsChanged;
            if (handler != null) handler(Credits);
        }

        private void RaiseBetChanged()
        {
            Action<int> handler = OnBetChanged;
            if (handler != null) handler(CurrentBet);
        }

        private void RaiseFreeSpinsChanged()
        {
            Action<int> handler = OnFreeSpinsChanged;
            if (handler != null) handler(FreeSpinsRemaining);
        }
    }
}
