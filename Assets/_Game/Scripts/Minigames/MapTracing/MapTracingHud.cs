using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Leaving.Minigames.MapTracing
{
    /// <summary>
    /// The map over a dimmed screen: the pencil, the line it draws, the accuracy meter, the timer, a hint
    /// until the first stroke, and the result.
    /// </summary>
    public class MapTracingHud : MonoBehaviour
    {
        const float LineThickness = 4f;

        [SerializeField] MapTracingMinigame minigame;
        [SerializeField] GameObject root;
        [Tooltip("The map sheet, pivot at its bottom left; map units are its local units.")]
        [SerializeField] RectTransform sheet;
        [SerializeField] RectTransform lines;
        [SerializeField] RectTransform pencil;
        [SerializeField] Image meterFill;
        [SerializeField] TMP_Text timer;
        [SerializeField] TMP_Text hint;
        [SerializeField] TMP_Text result;
        [SerializeField] Sprite lineSprite;
        [SerializeField] Color lineColor = new Color(0.25f, 0.24f, 0.24f, 0.9f);
        [SerializeField] float resultDuration = 1.5f;
        [Tooltip("Off for the epilogue, which traces from memory and passes no verdict.")]
        [SerializeField] bool showVerdict = true;

        readonly List<Image> pool = new List<Image>();
        int used;
        Coroutine hideRoutine;

        void Awake() => root.SetActive(false);

        void OnEnable()
        {
            minigame.OnBegan += HandleBegan;
            minigame.OnSegment += HandleSegment;
            minigame.OnFinished += HandleFinished;
        }

        void OnDisable()
        {
            minigame.OnBegan -= HandleBegan;
            minigame.OnSegment -= HandleSegment;
            minigame.OnFinished -= HandleFinished;
        }

        void Update()
        {
            if (minigame.State != MinigameState.Active)
                return;

            pencil.anchoredPosition = minigame.PenPosition;
            meterFill.fillAmount = minigame.Accuracy;
            timer.text = Mathf.CeilToInt(minigame.TimeRemaining).ToString();
            if (minigame.SampleCount > 0)
                hint.text = string.Empty;
        }

        void HandleBegan()
        {
            if (hideRoutine != null)
                StopCoroutine(hideRoutine);
            for (int i = 0; i < used; i++)
                pool[i].gameObject.SetActive(false);
            used = 0;
            result.text = string.Empty;
            hint.text = "Hold E to draw";
            meterFill.fillAmount = 0f;
            root.SetActive(true);
        }

        void HandleSegment(Vector2 from, Vector2 to)
        {
            Vector2 along = to - from;
            float length = along.magnitude;
            if (length <= 0f)
                return;

            Image line = NextLine();
            RectTransform rect = line.rectTransform;
            rect.anchoredPosition = from;
            rect.sizeDelta = new Vector2(length + LineThickness * 0.5f, LineThickness);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
        }

        void HandleFinished(bool won)
        {
            result.text = !showVerdict ? string.Empty : minigame.Result switch
            {
                TraceResult.Won => "Close enough.",
                TraceResult.TimeUp => "Time's up",
                _ => "Not quite"
            };
            hideRoutine = StartCoroutine(HideAfterDelay());
        }

        Image NextLine()
        {
            if (used == pool.Count)
            {
                var lineObject = new GameObject("Line", typeof(RectTransform));
                lineObject.transform.SetParent(lines, false);
                var image = lineObject.AddComponent<Image>();
                image.sprite = lineSprite;
                image.color = lineColor;
                image.raycastTarget = false;
                RectTransform rect = image.rectTransform;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.pivot = new Vector2(0f, 0.5f);
                pool.Add(image);
            }
            Image next = pool[used++];
            next.gameObject.SetActive(true);
            return next;
        }

        IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(resultDuration);
            root.SetActive(false);
            hideRoutine = null;
        }
    }
}
