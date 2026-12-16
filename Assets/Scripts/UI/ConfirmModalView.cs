using System;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Reusable Yes/No confirmation modal built with popup.png and sliced Yes_No_Btn sprites.
    /// Used for Double-or-Nothing bonus gambles and Out-of-Credits Lucky Refill prompts.
    /// </summary>
    public class ConfirmModalView : MonoBehaviour
    {
        [SerializeField] private GameObject modalRoot;
        [SerializeField] private Text titleText;
        [SerializeField] private Text bodyText;
        [SerializeField] private Button yesButton;
        [SerializeField] private Button noButton;

        private Action _onYes;
        private Action _onNo;

        private void Awake()
        {
            WireButtons();
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        public void Configure(GameObject root, Text title, Text body, Button yesBtn, Button noBtn)
        {
            modalRoot = root;
            titleText = title;
            bodyText = body;
            yesButton = yesBtn;
            noButton = noBtn;
            WireButtons();
            if (modalRoot != null)
            {
                modalRoot.SetActive(false);
            }
        }

        private void WireButtons()
        {
            if (yesButton != null)
            {
                yesButton.onClick.RemoveAllListeners();
                yesButton.onClick.AddListener(() =>
                {
                    if (modalRoot != null) modalRoot.SetActive(false);
                    Action cb = _onYes;
                    _onYes = null;
                    _onNo = null;
                    cb?.Invoke();
                });
            }

            if (noButton != null)
            {
                noButton.onClick.RemoveAllListeners();
                noButton.onClick.AddListener(() =>
                {
                    if (modalRoot != null) modalRoot.SetActive(false);
                    Action cb = _onNo;
                    _onYes = null;
                    _onNo = null;
                    cb?.Invoke();
                });
            }
        }

        public void Show(string title, string body, Action onYes, Action onNo)
        {
            _onYes = onYes;
            _onNo = onNo;

            if (titleText != null)
            {
                if (titleText.font == null) titleText.font = FontUtility.GetDefaultFont();
                titleText.text = title;
            }
            if (bodyText != null)
            {
                if (bodyText.font == null) bodyText.font = FontUtility.GetDefaultFont();
                bodyText.text = body;
            }
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
            }
        }
    }
}
