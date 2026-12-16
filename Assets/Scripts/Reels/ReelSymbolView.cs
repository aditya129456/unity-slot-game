using System.Collections;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.Reels
{
    /// <summary>
    /// Visual representation of a single symbol slot inside a vertical reel strip.
    /// Supports speed-based motion stretch and winning highlight pulse animation.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ReelSymbolView : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private Image glowBackdrop;

        private RectTransform _rectTransform;
        private Coroutine _pulseCoroutine;

        public SymbolType CurrentSymbol { get; private set; }
        public RectTransform RectTransform
        {
            get
            {
                if (_rectTransform == null)
                {
                    _rectTransform = GetComponent<RectTransform>();
                }
                return _rectTransform;
            }
        }

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            if (iconImage == null)
            {
                iconImage = GetComponent<Image>();
            }
            if (glowBackdrop != null)
            {
                glowBackdrop.enabled = false;
            }
        }

        public void SetSymbol(SymbolType symbol, Sprite sprite)
        {
            CurrentSymbol = symbol;
            if (iconImage != null)
            {
                iconImage.sprite = sprite;
                iconImage.enabled = sprite != null;
            }
        }

        public void SetMotionStretch(float normalizedSpeed)
        {
            if (_pulseCoroutine != null) return;
            float clamped = Mathf.Clamp01(normalizedSpeed);
            float scaleY = 1f + clamped * 0.14f;
            float scaleX = 1f - clamped * 0.05f;
            RectTransform.localScale = new Vector3(scaleX, scaleY, 1f);
        }

        public void ResetVisualState()
        {
            if (_pulseCoroutine != null)
            {
                StopCoroutine(_pulseCoroutine);
                _pulseCoroutine = null;
            }
            RectTransform.localScale = Vector3.one;
            if (glowBackdrop != null)
            {
                glowBackdrop.enabled = false;
            }
        }

        public void PlayWinPulse(Color accentColor, float duration = 1.4f)
        {
            ResetVisualState();
            _pulseCoroutine = StartCoroutine(PulseRoutine(accentColor, duration));
        }

        private IEnumerator PulseRoutine(Color accentColor, float duration)
        {
            if (glowBackdrop != null)
            {
                glowBackdrop.enabled = true;
                glowBackdrop.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.45f);
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float wave = 0.5f + 0.5f * Mathf.Sin(elapsed * 14f);
                float scale = 1f + 0.14f * wave;
                RectTransform.localScale = new Vector3(scale, scale, 1f);
                if (glowBackdrop != null)
                {
                    glowBackdrop.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.2f + 0.45f * wave);
                }
                yield return null;
            }

            RectTransform.localScale = Vector3.one;
            if (glowBackdrop != null)
            {
                glowBackdrop.enabled = false;
            }
            _pulseCoroutine = null;
        }
    }
}
