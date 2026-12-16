using System;
using System.Collections.Generic;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Displays symbol payouts, Wild substitution & Free Spin rules, and current session stats
    /// inside the provided popup panel art with the close button.
    /// </summary>
    public class PaytableModalView : MonoBehaviour
    {
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Button closeButton;
        [SerializeField] private Text statsText;
        [SerializeField] private List<Image> rowIcons = new List<Image>();
        [SerializeField] private List<Text> rowTexts = new List<Text>();

        private Action _onClosed;

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void Configure(GameObject root, Button closeBtn, Text stats, List<Image> icons, List<Text> labels)
        {
            modalRoot = root;
            closeButton = closeBtn;
            statsText = stats;
            rowIcons = icons;
            rowTexts = labels;

            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
            }
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void Show(PaytableConfigAsset config, PlayerWallet wallet, Action onClosed)
        {
            _onClosed = onClosed;
            if (modalRoot == null) return;

            if (config != null)
            {
                var symbols = config.Symbols;
                for (int i = 0; i < rowIcons.Count && i < symbols.Count; i++)
                {
                    var s = symbols[i];
                    if (rowIcons[i] != null)
                    {
                        rowIcons[i].sprite = s.sprite;
                    }
                    if (i < rowTexts.Count && rowTexts[i] != null)
                    {
                        if (rowTexts[i].font == null) rowTexts[i].font = FontUtility.GetDefaultFont();
                        string extra = s.isWild
                            ? "Substitutes any symbol! 2x=+2 Free Spins, 3x=+5 Free Spins"
                            : (s.type == SymbolType.Cherry ? "2x Cherry anywhere = 1x Bet back" : "3-of-a-kind center payline");
                        rowTexts[i].text = string.Format("{0}  —  3x Pays {1}x Bet\n<size=17><color=#C8C8E8>{2}</color></size>",
                            s.displayName.ToUpperInvariant(), s.threeOfAKindMultiplier, extra);
                    }
                }
            }

            if (statsText != null && wallet != null)
            {
                if (statsText.font == null) statsText.font = FontUtility.GetDefaultFont();
                statsText.text = string.Format(
                    "SESSION STATS:   Spins: {0}   |   Wins: {1}   |   Biggest Win: {2}G   |   CryptoRNG (Unbiased)",
                    wallet.TotalSpins, wallet.TotalWins, wallet.BiggestWin);
            }

            modalRoot.SetActive(true);
        }

        public void Close()
        {
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
            Action cb = _onClosed;
            _onClosed = null;
            cb?.Invoke();
        }
    }
}
