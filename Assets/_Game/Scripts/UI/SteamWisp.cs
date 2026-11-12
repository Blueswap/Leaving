using UnityEngine;
using UnityEngine.UI;

namespace Leaving.UI
{
    /// <summary>
    /// A wisp of steam rising from where it starts: it drifts up and sways, swells, fades in and out, then begins
    /// again. Runs in unscaled time. Several wisps with different offsets make a steady curl of steam.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class SteamWisp : MonoBehaviour
    {
        [SerializeField] float rise = 120f;
        [SerializeField] float sway = 14f;
        [SerializeField] float period = 3.2f;
        [SerializeField, Range(0f, 1f)] float offset;
        [SerializeField, Range(0f, 1f)] float maxAlpha = 0.55f;

        RectTransform rect;
        Image image;
        Vector2 start;

        void Awake()
        {
            rect = (RectTransform)transform;
            image = GetComponent<Image>();
            start = rect.anchoredPosition;
        }

        void Update()
        {
            float t = Mathf.Repeat(Time.unscaledTime / period + offset, 1f);
            rect.anchoredPosition = start + new Vector2(Mathf.Sin((t + offset) * Mathf.PI * 2f) * sway, t * rise);
            rect.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.35f, t);
            Color colour = image.color;
            colour.a = Mathf.Sin(t * Mathf.PI) * maxAlpha;
            image.color = colour;
        }
    }
}
