using UnityEngine;

namespace Leaving.UI
{
    /// <summary>
    /// Brings a screen in piece by piece: each group fades up and rises into place after its own delay.
    /// Unscaled time, so it also plays on the pause menu.
    /// </summary>
    public class MenuIntro : MonoBehaviour
    {
        [SerializeField] CanvasGroup[] groups;
        [SerializeField] float firstDelay = 0.6f;
        [SerializeField] float stagger = 0.12f;
        [SerializeField] float duration = 0.6f;
        [SerializeField] float rise = 26f;

        Vector2[] rests;
        float started;

        void OnEnable()
        {
            started = Time.unscaledTime;
            if (rests == null)
            {
                rests = new Vector2[groups.Length];
                for (int i = 0; i < groups.Length; i++)
                    rests[i] = ((RectTransform)groups[i].transform).anchoredPosition;
            }
            Step();
        }

        void Update() => Step();

        void Step()
        {
            float elapsed = Time.unscaledTime - started;
            for (int i = 0; i < groups.Length; i++)
            {
                float t = Mathf.Clamp01((elapsed - firstDelay - i * stagger) / duration);
                float eased = 1f - (1f - t) * (1f - t);
                groups[i].alpha = eased;
                ((RectTransform)groups[i].transform).anchoredPosition = rests[i] - new Vector2(0f, rise * (1f - eased));
            }
        }
    }
}
