using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Manages the main casino HUD: animated credit counter, bet selector,
    /// win readout, status ticker, Free Spins badge, Auto/Turbo/Mute toggles, and Spin/Double-Up actions.
    /// </summary>
    public class SlotHudView : MonoBehaviour
    {
        [Header("Readouts")]
        [SerializeField] private Text creditsText;
        [SerializeField] private Text betText;
        [SerializeField] private Text winText;
        [SerializeField] private Text statusText;
        [SerializeField] private Text freeSpinsBadgeText;
        [SerializeField] private GameObject freeSpinsBanner;

        [Header("Action Buttons")]
        [SerializeField] private Button spinButton;
        [SerializeField] private Text spinButtonLabel;
        [SerializeField] private Button prevBetButton;
        [SerializeField] private Button nextBetButton;
        [SerializeField] private Button paytableButton;
        [SerializeField] private Button autoSpinButton;
        [SerializeField] private Text autoSpinLabel;
        [SerializeField] private Button turboButton;
        [SerializeField] private Text turboLabel;
        [SerializeField] private Button muteButton;
        [SerializeField] private Text muteLabel;
        [SerializeField] private Button doubleUpButton;
        [SerializeField] private Button refillButton;

        private int _displayedCredits;
        private int _targetCredits;
        private Coroutine _creditRollRoutine;

        public event Action OnSpinClicked;
        public event Action OnPrevBetClicked;
        public event Action OnNextBetClicked;
        public event Action OnPaytableClicked;
        public event Action OnAutoSpinToggled;
        public event Action OnTurboToggled;
        public event Action OnMuteClicked;
        public event Action OnDoubleUpClicked;
        public event Action OnRefillClicked;

        private void Awake()
        {
            EnsureDefaultFonts();
            WireButtons();
        }

        public void Configure(
            Text credits,
            Text bet,
            Text win,
            Text status,
            Text freeSpinsBadge,
            GameObject freeBanner,
            Button spin,
            Text spinLabel,
            Button prevBet,
            Button nextBet,
            Button paytable,
            Button autoBtn,
            Text autoLbl,
            Button turboBtn,
            Text turboLbl,
            Button muteBtn,
            Text muteLbl,
            Button doubleUpBtn,
            Button refillBtn)
        {
            creditsText = credits;
            betText = bet;
            winText = win;
            statusText = status;
            freeSpinsBadgeText = freeSpinsBadge;
            freeSpinsBanner = freeBanner;
            spinButton = spin;
            spinButtonLabel = spinLabel;
            prevBetButton = prevBet;
            nextBetButton = nextBet;
            paytableButton = paytable;
            autoSpinButton = autoBtn;
            autoSpinLabel = autoLbl;
            turboButton = turboBtn;
            turboLabel = turboLbl;
            muteButton = muteBtn;
            muteLabel = muteLbl;
            doubleUpButton = doubleUpBtn;
            refillButton = refillBtn;

            EnsureDefaultFonts();
            WireButtons();
        }

        private void EnsureDefaultFonts()
        {
            Font fallback = FontUtility.GetDefaultFont();
            Text[] all = { creditsText, betText, winText, statusText, freeSpinsBadgeText, spinButtonLabel, autoSpinLabel, turboLabel, muteLabel };
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].font == null)
                {
                    all[i].font = fallback;
                }
            }
        }

        private void WireButtons()
        {
            Bind(spinButton, () => OnSpinClicked?.Invoke());
            Bind(prevBetButton, () => OnPrevBetClicked?.Invoke());
            Bind(nextBetButton, () => OnNextBetClicked?.Invoke());
            Bind(paytableButton, () => OnPaytableClicked?.Invoke());
            Bind(autoSpinButton, () => OnAutoSpinToggled?.Invoke());
            Bind(turboButton, () => OnTurboToggled?.Invoke());
            Bind(muteButton, () => OnMuteClicked?.Invoke());
            Bind(doubleUpButton, () => OnDoubleUpClicked?.Invoke());
            Bind(refillButton, () => OnRefillClicked?.Invoke());
        }

        private static void Bind(Button btn, Action handler)
        {
            if (btn == null) return;
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => handler());
        }

        public void SetCredits(int credits, bool instant = false)
        {
            _targetCredits = credits;
            if (instant || !gameObject.activeInHierarchy)
            {
                _displayedCredits = credits;
                RenderCredits();
                return;
            }

            if (_creditRollRoutine != null) StopCoroutine(_creditRollRoutine);
            _creditRollRoutine = StartCoroutine(RollCreditsRoutine());
        }

        private IEnumerator RollCreditsRoutine()
        {
            int start = _displayedCredits;
            float elapsed = 0f;
            const float duration = 0.45f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                _displayedCredits = Mathf.RoundToInt(Mathf.Lerp(start, _targetCredits, t));
                RenderCredits();
                yield return null;
            }
            _displayedCredits = _targetCredits;
            RenderCredits();
            _creditRollRoutine = null;
        }

        private void RenderCredits()
        {
            if (creditsText != null)
            {
                creditsText.text = string.Format("{0:N0}G", _displayedCredits);
            }
        }

        public void SetBet(int bet)
        {
            if (betText != null)
            {
                betText.text = string.Format("{0}G", bet);
            }
        }

        public void SetWinAmount(int winAmount)
        {
            if (winText != null)
            {
                winText.text = winAmount > 0 ? string.Format("+{0:N0}G", winAmount) : "0G";
                winText.color = winAmount > 0
                    ? new Color(1f, 0.88f, 0.25f)
                    : new Color(0.85f, 0.85f, 0.92f);
            }
        }

        public void SetStatusMessage(string message)
        {
            if (statusText != null)
            {
                statusText.text = message;
            }
        }

        public void SetFreeSpins(int count)
        {
            bool active = count > 0;
            if (freeSpinsBanner != null)
            {
                freeSpinsBanner.SetActive(active);
            }
            if (freeSpinsBadgeText != null)
            {
                freeSpinsBadgeText.text = active
                    ? string.Format("FREE SPINS: {0} (2x WINS!)", count)
                    : string.Empty;
            }
            if (spinButtonLabel != null)
            {
                spinButtonLabel.text = active ? string.Format("FREE ({0})", count) : "SPIN";
            }
        }

        public void SetInteractable(bool idle)
        {
            if (spinButton != null) spinButton.interactable = idle;
            if (prevBetButton != null) prevBetButton.interactable = idle;
            if (nextBetButton != null) nextBetButton.interactable = idle;
            if (paytableButton != null) paytableButton.interactable = idle;
            if (doubleUpButton != null && !idle) doubleUpButton.interactable = false;
            if (refillButton != null) refillButton.interactable = idle;
        }

        public void SetDoubleUpAvailable(bool available)
        {
            if (doubleUpButton != null)
            {
                doubleUpButton.gameObject.SetActive(available);
                doubleUpButton.interactable = available;
            }
        }

        public void SetOutOfCreditsHint(bool outOfCredits)
        {
            if (refillButton != null)
            {
                refillButton.gameObject.SetActive(outOfCredits);
            }
        }

        public void SetAutoSpinVisual(bool active)
        {
            if (autoSpinLabel != null)
            {
                autoSpinLabel.text = active ? "AUTO: ON" : "AUTO: OFF";
                autoSpinLabel.color = active ? new Color(0.35f, 1f, 0.55f) : Color.white;
            }
        }

        public void SetTurboVisual(bool active)
        {
            if (turboLabel != null)
            {
                turboLabel.text = active ? "TURBO: ON" : "TURBO: OFF";
                turboLabel.color = active ? new Color(1f, 0.85f, 0.25f) : Color.white;
            }
        }

        public void SetMuteVisual(bool muted)
        {
            if (muteLabel != null)
            {
                muteLabel.text = muted ? "SFX: OFF" : "SFX: ON";
                muteLabel.color = muted ? new Color(1f, 0.45f, 0.45f) : Color.white;
            }
        }
    }
}
