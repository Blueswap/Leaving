using System.Collections;
using TMPro;
using UnityEngine;

namespace Leaving.UI
{
    /// <summary>
    /// Fades the screen to black and back. Sits on a full-screen black image, with an optional
    /// line of text (a card) shown on the black. When two fades overlap, the newer one wins.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] float duration = 0.35f;
        [Tooltip("Start fully black, for a scene that fades in when it opens.")]
        [SerializeField] bool startBlack;
        [SerializeField] TMP_Text card;

        CanvasGroup group;
        int latestFade;

        public float Alpha => group.alpha;
        public bool CardVisible => card != null && card.gameObject.activeSelf;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = startBlack ? 1f : 0f;
            group.blocksRaycasts = false;
            HideCard();
        }

        public IEnumerator FadeOut() => Fade(1f, duration);
        public IEnumerator FadeIn() => Fade(0f, duration);
        public IEnumerator FadeOut(float seconds) => Fade(1f, seconds);
        public IEnumerator FadeIn(float seconds) => Fade(0f, seconds);

        public void ShowCard(string text)
        {
            if (card == null)
                return;
            card.text = text;
            card.gameObject.SetActive(true);
        }

        public void HideCard()
        {
            if (card != null)
                card.gameObject.SetActive(false);
        }

        IEnumerator Fade(float target, float seconds)
        {
            int fade = ++latestFade;
            // The scene can unload mid-fade (a chapter opening over black, a test ending); stop quietly.
            if (group == null)
                yield break;
            float start = group.alpha;
            for (float time = 0f; time < seconds; time += Time.unscaledDeltaTime)
            {
                // A newer fade has taken over; leave the alpha to it.
                if (fade != latestFade || group == null)
                    yield break;
                group.alpha = Mathf.Lerp(start, target, time / seconds);
                yield return null;
            }
            if (fade == latestFade && group != null)
                group.alpha = target;
        }
    }
}
