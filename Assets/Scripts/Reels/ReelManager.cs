using System;
using SlotGame.Audio;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame.Reels
{
    /// <summary>
    /// Coordinates the 3 SlotReels, manages staggered stop timing,
    /// triggers Near-Miss anticipation extension on Reel 3, and notifies when all reels settle.
    /// </summary>
    public class ReelManager : MonoBehaviour
    {
        [Header("Reels")]
        [SerializeField] private SlotReel[] reels = new SlotReel[3];

        [Header("Timings (Normal / Turbo)")]
        [SerializeField] private float[] baseStopTimes = { 1.05f, 1.55f, 2.10f };
        [SerializeField] private float[] turboStopTimes = { 0.45f, 0.65f, 0.85f };
        [SerializeField] private float nearMissSuspenseExtraSeconds = 0.85f;

        private PaytableConfigAsset _paytable;
        private PaytableEvaluator _evaluator;
        private SymbolType[] _pendingTargets;
        private int _stoppedCount;
        private bool _isSpinning;
        private bool _turboMode;
        private Action _onAllReelsStopped;

        public bool IsSpinning => _isSpinning;

        public void Initialize(PaytableConfigAsset paytable, PaytableEvaluator evaluator, SlotReel[] sceneReels = null)
        {
            _paytable = paytable;
            _evaluator = evaluator;

            if (sceneReels != null && sceneReels.Length == 3)
            {
                reels = sceneReels;
            }

            for (int i = 0; i < reels.Length; i++)
            {
                if (reels[i] != null)
                {
                    reels[i].Initialize(i, _paytable);
                }
            }
        }

        public void SetTurboMode(bool turbo)
        {
            _turboMode = turbo;
        }

        public void SpinToTargets(SymbolType[] targets, Action onAllReelsStopped)
        {
            if (_isSpinning || targets == null || targets.Length != 3)
            {
                return;
            }

            _pendingTargets = targets;
            _onAllReelsStopped = onAllReelsStopped;
            _stoppedCount = 0;
            _isSpinning = true;

            float[] timings = _turboMode ? turboStopTimes : baseStopTimes;
            AudioManager.Instance?.StartSpinLoop();

            for (int i = 0; i < reels.Length; i++)
            {
                reels[i].StartSpin(targets[i], timings[i], HandleReelStopped);
            }
        }

        public void HighlightWinningReels(SpinOutcome outcome)
        {
            if (outcome == null || !outcome.IsWin) return;

            for (int i = 0; i < reels.Length; i++)
            {
                bool shouldHighlight = outcome.Tier != WinTier.Consolation || outcome.Reels[i] == SymbolType.Cherry;
                if (shouldHighlight && reels[i] != null)
                {
                    Color accent = _paytable != null
                        ? _paytable.GetAccentColor(outcome.Reels[i])
                        : Color.yellow;
                    reels[i].HighlightCenterSymbol(accent);
                }
            }
        }

        private void HandleReelStopped(int reelIndex)
        {
            _stoppedCount++;
            AudioManager.Instance?.PlayReelStop(reelIndex);

            // When Reel 2 stops and first two reels are compatible, build tension on Reel 3.
            if (!_turboMode && reelIndex == 1 && _evaluator != null && _evaluator.IsNearMissPair(_pendingTargets))
            {
                reels[2].ExtendSpin(nearMissSuspenseExtraSeconds);
                AudioManager.Instance?.SetSpinLoopSuspense(true);
            }

            if (_stoppedCount >= reels.Length)
            {
                _isSpinning = false;
                AudioManager.Instance?.StopSpinLoop();
                _onAllReelsStopped?.Invoke();
            }
        }
    }
}
