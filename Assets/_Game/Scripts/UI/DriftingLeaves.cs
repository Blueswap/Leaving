using UnityEngine;
using UnityEngine.UI;

namespace Leaving.UI
{
    /// <summary>
    /// Maple leaves drifting down across a screen, each on its own slow sway and spin, coming back to the top
    /// when they leave the bottom. Runs in unscaled time, so the leaves keep falling behind a pause.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DriftingLeaves : MonoBehaviour
    {
        [SerializeField] Sprite leaf;
        [SerializeField] Color[] colours = { new Color(0.86f, 0.32f, 0.16f), new Color(0.94f, 0.55f, 0.18f), new Color(0.92f, 0.72f, 0.24f) };
        [SerializeField] int count = 16;
        [SerializeField] Vector2 sizeRange = new Vector2(26f, 54f);
        [SerializeField] Vector2 fallSpeedRange = new Vector2(40f, 90f);
        [SerializeField] float wind = 22f;
        [SerializeField] int seed = 9;

        RectTransform area;
        RectTransform[] leaves;
        float[] speeds, phases, sways, spins;

        void Start()
        {
            area = (RectTransform)transform;
            var random = new System.Random(seed);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            leaves = new RectTransform[count];
            speeds = new float[count];
            phases = new float[count];
            sways = new float[count];
            spins = new float[count];
            Rect rect = area.rect;
            for (int i = 0; i < count; i++)
            {
                var leafObject = new GameObject("Leaf", typeof(RectTransform), typeof(Image));
                leafObject.transform.SetParent(transform, false);
                var image = leafObject.GetComponent<Image>();
                image.sprite = leaf;
                image.raycastTarget = false;
                Color colour = colours[random.Next(colours.Length)];
                colour.a = Next(0.55f, 0.95f);
                image.color = colour;
                var rectTransform = (RectTransform)leafObject.transform;
                float size = Next(sizeRange.x, sizeRange.y);
                rectTransform.sizeDelta = new Vector2(size, size);
                rectTransform.anchoredPosition = new Vector2(Next(rect.xMin, rect.xMax), Next(rect.yMin, rect.yMax));
                leaves[i] = rectTransform;
                speeds[i] = Next(fallSpeedRange.x, fallSpeedRange.y);
                phases[i] = Next(0f, Mathf.PI * 2f);
                sways[i] = Next(14f, 36f);
                spins[i] = Next(-60f, 60f);
            }
        }

        void Update()
        {
            if (leaves == null)
                return;
            float dt = Time.unscaledDeltaTime, t = Time.unscaledTime;
            Rect rect = area.rect;
            for (int i = 0; i < leaves.Length; i++)
            {
                RectTransform leafRect = leaves[i];
                Vector2 position = leafRect.anchoredPosition;
                position.y -= speeds[i] * dt;
                position.x += (wind + Mathf.Cos(t * 0.9f + phases[i]) * sways[i] * 2f) * dt;
                if (position.y < rect.yMin - 60f || position.x > rect.xMax + 60f)
                {
                    position.y = rect.yMax + 40f;
                    position.x = Mathf.Lerp(rect.xMin - 200f, rect.xMax, Mathf.Repeat(phases[i] * 97.1f + t, 1f));
                }
                leafRect.anchoredPosition = position;
                leafRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 1.3f + phases[i]) * 35f + t * spins[i]);
            }
        }
    }
}
