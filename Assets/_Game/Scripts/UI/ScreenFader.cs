using System.Collections;
using UnityEngine;

namespace Leaving.UI
{
    /// <summary>
    /// Fades the screen to black and back. Sits on a full-screen black image.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class ScreenFader : MonoBehaviour
    {
        [SerializeField] float duration = 0.35f;

        CanvasGroup group;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }

        public IEnumerator FadeOut() => Fade(1f);
        public IEnumerator FadeIn() => Fade(0f);

        IEnumerator Fade(float target)
        {
            float start = group.alpha;
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, time / duration);
                yield return null;
            }
            group.alpha = target;
        }
    }
}
