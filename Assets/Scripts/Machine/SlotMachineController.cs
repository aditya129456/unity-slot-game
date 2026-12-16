using System;
using System.Collections;
using SlotGame.Audio;
using SlotGame.Core;
using SlotGame.Reels;
using SlotGame.UI;
using UnityEngine;

namespace SlotGame.Machine
{
    /// <summary>
    /// Top-level orchestrator and state machine for the slot game.
    /// Wires Core RNG/Paytable/Wallet, ReelManager, LeverController, Audio, and UI views.
    /// </summary>
    public class SlotMachineController : MonoBehaviour
    {
        public enum MachineState
        {
            Idle,
            Spinning,
            Celebrating,
            ModalOpen
        }

        private const string CreditsPrefKey = "SlotGame_Credits";
        private const string BetIndexPrefKey = "SlotGame_BetIndex";
        private const string FreeSpinsPrefKey = "SlotGame_FreeSpins";
        private const string TotalSpinsPrefKey = "SlotGame_TotalSpins";
        private const string TotalWinsPrefKey = "SlotGame_TotalWins";
        private const string BiggestWinPrefKey = "SlotGame_BiggestWin";

        [Header("Configuration")]
        [SerializeField] private PaytableConfigAsset paytableConfig;

        [Header("Scene Controllers")]
        [SerializeField] private ReelManager reelManager;
        [SerializeField] private LeverController leverController;
        [SerializeField] private SlotHudView hudView;
        [SerializeField] private PaytableModalView paytableModal;
        [SerializeField] private ConfirmModalView confirmModal;
        [SerializeField] private WinEffectController winEffectController;

        private CryptoRandomProvider _randomProvider;
        private WeightedRngEngine _rngEngine;
        private PaytableEvaluator _evaluator;
        private BonusGambleController _gambleController;
        private PlayerWallet _wallet;

        private MachineState _state = MachineState.Idle;
        private SpinOutcome _pendingOutcome;
        private bool _autoSpinEnabled;
        private bool _turboEnabled;
        private int _lastGambleableWin;
        private Coroutine _autoSpinRoutine;

        public MachineState State => _state;
        public PlayerWallet Wallet => _wallet;

        private void Awake()
        {
            InitializeCoreServices();
        }

        private void Start()
        {
            BindEvents();
            RefreshAllUI();
        }

        private void OnDestroy()
        {
            SaveProgress();
            UnbindEvents();
            if (_randomProvider != null)
            {
                _randomProvider.Dispose();
                _randomProvider = null;
            }
        }

        private void Update()
        {
            // Keyboard shortcut: Space or Return triggers a spin when idle.
            if (_state == MachineState.Idle && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            {
                RequestSpin();
            }
        }

        public void ConfigureReferences(
            PaytableConfigAsset config,
            ReelManager reels,
            LeverController lever,
            SlotHudView hud,
            PaytableModalView paytable,
            ConfirmModalView confirm,
            WinEffectController winEffects)
        {
            paytableConfig = config;
            reelManager = reels;
            leverController = lever;
            hudView = hud;
            paytableModal = paytable;
            confirmModal = confirm;
            winEffectController = winEffects;
        }

        private void InitializeCoreServices()
        {
            if (paytableConfig == null)
            {
                paytableConfig = ScriptableObject.CreateInstance<PaytableConfigAsset>();
                paytableConfig.PopulateDefaultsIfEmpty();
            }

            var definitions = paytableConfig.ToDefinitions();
            _randomProvider = new CryptoRandomProvider();
            _rngEngine = new WeightedRngEngine(_randomProvider, definitions);
            _evaluator = new PaytableEvaluator(definitions);
            _gambleController = new BonusGambleController(_randomProvider);
            _wallet = new PlayerWallet(paytableConfig.StartingCredits, paytableConfig.BetTiers);

            LoadProgress();

            if (reelManager != null)
            {
                reelManager.Initialize(paytableConfig, _evaluator);
            }
        }

        private void BindEvents()
        {
            if (leverController != null) leverController.OnLeverPulled += RequestSpin;

            if (hudView != null)
            {
                hudView.OnSpinClicked += RequestSpin;
                hudView.OnPrevBetClicked += () => ChangeBet(-1);
                hudView.OnNextBetClicked += () => ChangeBet(1);
                hudView.OnPaytableClicked += OpenPaytable;
                hudView.OnAutoSpinToggled += ToggleAutoSpin;
                hudView.OnTurboToggled += ToggleTurbo;
                hudView.OnMuteClicked += ToggleMute;
                hudView.OnDoubleUpClicked += OpenDoubleUpPrompt;
                hudView.OnRefillClicked += OpenRefillPrompt;
            }

            if (_wallet != null)
            {
                _wallet.OnCreditsChanged += HandleCreditsChanged;
                _wallet.OnBetChanged += HandleBetChanged;
                _wallet.OnFreeSpinsChanged += HandleFreeSpinsChanged;
            }
        }

        private void UnbindEvents()
        {
            if (leverController != null) leverController.OnLeverPulled -= RequestSpin;
            if (_wallet != null)
            {
                _wallet.OnCreditsChanged -= HandleCreditsChanged;
                _wallet.OnBetChanged -= HandleBetChanged;
                _wallet.OnFreeSpinsChanged -= HandleFreeSpinsChanged;
            }
        }

        public void RequestSpin()
        {
            if (_state != MachineState.Idle || reelManager == null || reelManager.IsSpinning)
            {
                return;
            }

            if (!_wallet.CanSpin())
            {
                AudioManager.Instance?.PlayNoCredits();
                SetAutoSpin(false);
                if (_wallet.IsOutOfCreditsForMinimumBet())
                {
                    OpenRefillPrompt();
                }
                else
                {
                    hudView?.SetStatusMessage("LOWER YOUR BET TO CONTINUE!");
                }
                return;
            }

            bool usedFreeSpin;
            if (!_wallet.TryConsumeSpinCost(out usedFreeSpin))
            {
                return;
            }

            _lastGambleableWin = 0;
            hudView?.SetDoubleUpAvailable(false);
            hudView?.SetWinAmount(0);
            hudView?.SetStatusMessage(usedFreeSpin ? "FREE SPIN (2x WINS)!" : "GOOD LUCK!");

            // Roll fair independent symbols via CryptoRandomProvider before animating reels to those targets.
            SymbolType[] rolledSymbols = _rngEngine.RollReels(PaytableEvaluator.ReelCount);
            _pendingOutcome = _evaluator.Evaluate(rolledSymbols, _wallet.CurrentBet, usedFreeSpin);

            _state = MachineState.Spinning;
            UpdateControlsInteractable();

            AudioManager.Instance?.PlayLeverPull();
            leverController?.PlayPullAnimation();
            reelManager.SpinToTargets(rolledSymbols, HandleAllReelsStopped);
        }

        private void HandleAllReelsStopped()
        {
            if (_pendingOutcome == null)
            {
                _state = MachineState.Idle;
                UpdateControlsInteractable();
                return;
            }

            _wallet.ApplyOutcome(_pendingOutcome);
            SaveProgress();

            if (_pendingOutcome.IsWin)
            {
                _state = MachineState.Celebrating;
                bool isBig = _pendingOutcome.Tier == WinTier.BigWin || _pendingOutcome.Tier == WinTier.Jackpot;

                if (_pendingOutcome.FreeSpinsAwarded > 0)
                {
                    AudioManager.Instance?.PlayBonusTrigger();
                }
                AudioManager.Instance?.PlayWin(isBig);

                reelManager?.HighlightWinningReels(_pendingOutcome);
                winEffectController?.PlayWinCelebration(_pendingOutcome);
                hudView?.SetWinAmount(_pendingOutcome.TotalPayout);
                hudView?.SetStatusMessage(_pendingOutcome.Description);

                if (_pendingOutcome.TotalPayout > 0 && !_autoSpinEnabled)
                {
                    _lastGambleableWin = _pendingOutcome.TotalPayout;
                    hudView?.SetDoubleUpAvailable(true);
                }

                StartCoroutine(FinishCelebrationRoutine(isBig ? 1.5f : 0.9f));
            }
            else
            {
                hudView?.SetStatusMessage(_pendingOutcome.Description);
                _state = MachineState.Idle;
                UpdateControlsInteractable();
                ScheduleAutoSpinIfActive();
            }
        }

        private IEnumerator FinishCelebrationRoutine(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (_state == MachineState.Celebrating)
            {
                _state = MachineState.Idle;
                UpdateControlsInteractable();
                ScheduleAutoSpinIfActive();
            }
        }

        private void ScheduleAutoSpinIfActive()
        {
            if (!_autoSpinEnabled) return;

            if (!_wallet.CanSpin())
            {
                SetAutoSpin(false);
                if (_wallet.IsOutOfCreditsForMinimumBet())
                {
                    OpenRefillPrompt();
                }
                return;
            }

            if (_autoSpinRoutine != null) StopCoroutine(_autoSpinRoutine);
            _autoSpinRoutine = StartCoroutine(AutoSpinNextRoutine());
        }

        private IEnumerator AutoSpinNextRoutine()
        {
            yield return new WaitForSeconds(_turboEnabled ? 0.35f : 0.75f);
            if (_autoSpinEnabled && _state == MachineState.Idle)
            {
                RequestSpin();
            }
        }

        private void ChangeBet(int delta)
        {
            if (_state != MachineState.Idle) return;
            AudioManager.Instance?.PlayButtonClick();
            _wallet.CycleBet(delta);
            SaveProgress();
        }

        private void ToggleAutoSpin()
        {
            AudioManager.Instance?.PlayButtonClick();
            SetAutoSpin(!_autoSpinEnabled);
            if (_autoSpinEnabled && _state == MachineState.Idle)
            {
                RequestSpin();
            }
        }

        private void SetAutoSpin(bool enabled)
        {
            _autoSpinEnabled = enabled;
            if (!enabled && _autoSpinRoutine != null)
            {
                StopCoroutine(_autoSpinRoutine);
                _autoSpinRoutine = null;
            }
            hudView?.SetAutoSpinVisual(_autoSpinEnabled);
        }

        private void ToggleTurbo()
        {
            AudioManager.Instance?.PlayButtonClick();
            _turboEnabled = !_turboEnabled;
            reelManager?.SetTurboMode(_turboEnabled);
            hudView?.SetTurboVisual(_turboEnabled);
        }

        private void ToggleMute()
        {
            AudioManager.Instance?.ToggleMute();
            AudioManager.Instance?.PlayButtonClick();
            hudView?.SetMuteVisual(AudioManager.Instance != null && AudioManager.Instance.IsMuted);
        }

        private void OpenPaytable()
        {
            if (_state == MachineState.Spinning) return;
            AudioManager.Instance?.PlayButtonClick();
            SetAutoSpin(false);
            _state = MachineState.ModalOpen;
            UpdateControlsInteractable();

            paytableModal?.Show(paytableConfig, _wallet, () =>
            {
                AudioManager.Instance?.PlayButtonClick();
                _state = MachineState.Idle;
                UpdateControlsInteractable();
            });
        }

        private void OpenDoubleUpPrompt()
        {
            if (_state != MachineState.Idle || _lastGambleableWin <= 0 || confirmModal == null) return;
            AudioManager.Instance?.PlayButtonClick();
            SetAutoSpin(false);
            _state = MachineState.ModalOpen;
            UpdateControlsInteractable();

            int stake = _lastGambleableWin;
            confirmModal.Show(
                "DOUBLE OR NOTHING!",
                string.Format("Risk your {0}G win on a fair 50/50 lucky flip?\nWIN: {1}G  |  LOSE: 0G", stake, stake * 2),
                onYes: () =>
                {
                    int dummyFace;
                    bool won = _gambleController.PlayDoubleOrNothing(out dummyFace);
                    int result = _wallet.SettleDoubleOrNothing(stake, won);
                    _lastGambleableWin = 0;
                    hudView?.SetDoubleUpAvailable(false);
                    hudView?.SetWinAmount(result);
                    SaveProgress();

                    if (won)
                    {
                        AudioManager.Instance?.PlayWin(true);
                        hudView?.SetStatusMessage(string.Format("DOUBLE UP WON! +{0}G!", result));
                    }
                    else
                    {
                        AudioManager.Instance?.PlayNoCredits();
                        hudView?.SetStatusMessage("DOUBLE UP LOST — BETTER LUCK NEXT SPIN!");
                    }

                    _state = MachineState.Idle;
                    UpdateControlsInteractable();
                },
                onNo: () =>
                {
                    AudioManager.Instance?.PlayButtonClick();
                    _state = MachineState.Idle;
                    UpdateControlsInteractable();
                });
        }

        private void OpenRefillPrompt()
        {
            if (_state == MachineState.Spinning || confirmModal == null) return;
            _state = MachineState.ModalOpen;
            UpdateControlsInteractable();

            confirmModal.Show(
                "OUT OF CREDITS",
                string.Format("Claim a free +{0}G Lucky Bonus refill to keep spinning?", PlayerWallet.BailoutCredits),
                onYes: () =>
                {
                    AudioManager.Instance?.PlayBonusTrigger();
                    _wallet.GrantBailoutCredits();
                    SaveProgress();
                    hudView?.SetStatusMessage(string.Format("CREDITS REFILLED! +{0}G!", PlayerWallet.BailoutCredits));
                    _state = MachineState.Idle;
                    UpdateControlsInteractable();
                },
                onNo: () =>
                {
                    AudioManager.Instance?.PlayButtonClick();
                    _state = MachineState.Idle;
                    UpdateControlsInteractable();
                });
        }

        private void HandleCreditsChanged(int credits)
        {
            hudView?.SetCredits(credits);
            hudView?.SetOutOfCreditsHint(_wallet.IsOutOfCreditsForMinimumBet());
        }

        private void HandleBetChanged(int bet)
        {
            hudView?.SetBet(bet);
        }

        private void HandleFreeSpinsChanged(int freeSpins)
        {
            hudView?.SetFreeSpins(freeSpins);
        }

        private void RefreshAllUI()
        {
            if (_wallet == null || hudView == null) return;
            hudView.SetCredits(_wallet.Credits, instant: true);
            hudView.SetBet(_wallet.CurrentBet);
            hudView.SetFreeSpins(_wallet.FreeSpinsRemaining);
            hudView.SetWinAmount(0);
            hudView.SetDoubleUpAvailable(false);
            hudView.SetAutoSpinVisual(_autoSpinEnabled);
            hudView.SetTurboVisual(_turboEnabled);
            hudView.SetMuteVisual(AudioManager.Instance != null && AudioManager.Instance.IsMuted);
            hudView.SetOutOfCreditsHint(_wallet.IsOutOfCreditsForMinimumBet());
            hudView.SetStatusMessage("PULL LEVER OR PRESS SPIN!");
            UpdateControlsInteractable();
        }

        private void UpdateControlsInteractable()
        {
            hudView?.SetInteractable(_state == MachineState.Idle);
        }

        private void SaveProgress()
        {
            if (_wallet == null) return;
            PlayerPrefs.SetInt(CreditsPrefKey, _wallet.Credits);
            PlayerPrefs.SetInt(BetIndexPrefKey, _wallet.BetIndex);
            PlayerPrefs.SetInt(FreeSpinsPrefKey, _wallet.FreeSpinsRemaining);
            PlayerPrefs.SetInt(TotalSpinsPrefKey, _wallet.TotalSpins);
            PlayerPrefs.SetInt(TotalWinsPrefKey, _wallet.TotalWins);
            PlayerPrefs.SetInt(BiggestWinPrefKey, _wallet.BiggestWin);
            PlayerPrefs.Save();
        }

        private void LoadProgress()
        {
            if (!PlayerPrefs.HasKey(CreditsPrefKey)) return;
            int credits = PlayerPrefs.GetInt(CreditsPrefKey, paytableConfig.StartingCredits);
            int betIdx = PlayerPrefs.GetInt(BetIndexPrefKey, 0);
            int freeSpins = PlayerPrefs.GetInt(FreeSpinsPrefKey, 0);
            int spins = PlayerPrefs.GetInt(TotalSpinsPrefKey, 0);
            int wins = PlayerPrefs.GetInt(TotalWinsPrefKey, 0);
            int biggest = PlayerPrefs.GetInt(BiggestWinPrefKey, 0);
            _wallet.RestoreSnapshot(credits, betIdx, freeSpins, spins, wins, biggest);
        }
    }
}
