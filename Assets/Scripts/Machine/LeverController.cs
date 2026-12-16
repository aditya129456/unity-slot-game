using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SlotGame.Machine
{
    /// <summary>
    /// Animates the physical slot machine lever handle between UP (slot-machine2) and DOWN (slot-machine3)
    /// and triggers a spin when clicked by the player.
    /// </summary>
    public class LeverController : MonoBehaviour, IPointerClickHandler
    {
        [Header("Lever Sprites")]
        [SerializeField] private Image leverImage;
        [SerializeField] private Sprite leverUpSprite;
        [SerializeField] private Sprite leverDownSprite;
        [SerializeField] private Animator leverAnimator;

        private Coroutine _pullRoutine;
        public event Action OnLeverPulled;

        public void Configure(Image targetImage, Sprite upSprite, Sprite downSprite, Animator animator = null)
        {
            leverImage = targetImage;
            leverUpSprite = upSprite;
            leverDownSprite = downSprite;
            leverAnimator = animator;

            if (leverImage != null && leverUpSprite != null)
            {
                leverImage.sprite = leverUpSprite;
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            OnLeverPulled?.Invoke();
        }

        public void PlayPullAnimation()
        {
            if (leverAnimator != null && leverAnimator.runtimeAnimatorController != null)
            {
                leverAnimator.SetTrigger("Pull");
            }

            if (_pullRoutine != null)
            {
                StopCoroutine(_pullRoutine);
            }
            _pullRoutine = StartCoroutine(PullRoutine());
        }

        private IEnumerator PullRoutine()
        {
            if (leverImage == null) yield break;

            RectTransform rt = leverImage.rectTransform;
            // Quick downward pull squash & swap to pulled-down sprite.
            float elapsed = 0f;
            const float downTime = 0.12f;
            while (elapsed < downTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / downTime);
                rt.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.92f, t), 1f);
                yield return null;
            }

            if (leverDownSprite != null)
            {
                leverImage.sprite = leverDownSprite;
            }
            rt.localScale = Vector3.one;

            yield return new WaitForSeconds(0.22f);

            if (leverUpSprite != null)
            {
                leverImage.sprite = leverUpSprite;
            }

            // Subtle spring bounce on return.
            elapsed = 0f;
            const float returnTime = 0.16f;
            while (elapsed < returnTime)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / returnTime);
                float bounce = 1f + Mathf.Sin(t * Mathf.PI) * 0.05f;
                rt.localScale = new Vector3(1f, bounce, 1f);
                yield return null;
            }

            rt.localScale = Vector3.one;
            _pullRoutine = null;
        }
    }
}
