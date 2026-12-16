using System.Collections;
using SlotGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.UI
{
    /// <summary>
    /// Handles visual win celebrations: payline glow flash, floating payout popup text,
    /// and optional coin/sparkle ParticleSystem bursts.
    /// </summary>
    public class WinEffectController : MonoBehaviour
    {
        [SerializeField] private Image paylineHighlight;
        [SerializeField] private Text floatingWinText;
        [SerializeField] private ParticleSystem celebrationParticles;

        private Coroutine _celebrationRoutine;

        private void Awake()
        {
            HideImmediate();
        }

        public void Configure(Image highlight, Text floatingText, ParticleSystem particles = null)
        {
            paylineHighlight = highlight;
            floatingWinText = floatingText;
            celebrationParticles = particles;
            HideImmediate();
        }

        private void HideImmediate()
        {
            if (paylineHighlight != null) paylineHighlight.enabled = false;
            if (floatingWinText != null) floatingWinText.gameObject.SetActive(false);
        }

        public void PlayWinCelebration(SpinOutcome outcome)
        {
            if (outcome == null || !outcome.IsWin) return;

            if (_celebrationRoutine != null)
            {
                StopCoroutine(_celebrationRoutine);
            }
            _celebrationRoutine = StartCoroutine(CelebrationRoutine(outcome));
        }

        private IEnumerator CelebrationRoutine(SpinOutcome outcome)
        {
            bool isBig = outcome.Tier == WinTier.BigWin || outcome.Tier == WinTier.Jackpot;

            if (celebrationParticles != null && isBig)
            {
                celebrationParticles.Play();
            }

            if (floatingWinText != null)
            {
                if (floatingWinText.font == null) floatingWinText.font = FontUtility.GetDefaultFont();
                floatingWinText.text = outcome.TotalPayout > 0
                    ? string.Format("+{0}G!", outcome.TotalPayout)
                    : string.Format("+{0} FREE SPINS!", outcome.FreeSpinsAwarded);
                floatingWinText.color = outcome.Tier == WinTier.Jackpot
                    ? new Color(1f, 0.85f, 0.15f, 1f)
                    : new Color(0.4f, 1f, 0.55f, 1f);
                floatingWinText.gameObject.SetActive(true);
            }

            if (paylineHighlight != null)
            {
                paylineHighlight.enabled = true;
            }

            RectTransform floatRt = floatingWinText != null ? floatingWinText.rectTransform : null;
            Vector2 startPos = new Vector2(0f, 10f);
            float duration = isBig ? 1.45f : 0.95f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                if (paylineHighlight != null)
                {
                    float alpha = 0.25f + 0.55f * Mathf.Abs(Mathf.Sin(elapsed * 10f));
                    paylineHighlight.color = isBig
                        ? new Color(1f, 0.82f, 0.15f, alpha)
                        : new Color(0.45f, 1f, 0.65f, alpha);
                }

                if (floatRt != null)
                {
                    floatRt.anchoredPosition = startPos + new Vector2(0f, Mathf.Lerp(0f, 55f, t));
                    float scale = t < 0.2f ? Mathf.Lerp(0.5f, 1.2f, t / 0.2f) : Mathf.Lerp(1.2f, 1f, (t - 0.2f) / 0.8f);
                    floatRt.localScale = new Vector3(scale, scale, 1f);
                    Color c = floatingWinText.color;
                    c.a = t > 0.7f ? Mathf.Lerp(1f, 0f, (t - 0.7f) / 0.3f) : 1f;
                    floatingWinText.color = c;
                }

                yield return null;
            }

            HideImmediate();
            _celebrationRoutine = null;
        }
    }
}
