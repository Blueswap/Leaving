using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Leaving.Minigames.TeaSteeping
{
    /// <summary>
    /// The cups on a table over a dimmed screen: each cup's tea rising and darkening, the leaves in the cup being
    /// brewed, a swatch of the colour to aim for, a hint, the good cups so far and each cup's verdict.
    /// </summary>
    public class TeaSteepingHud : MonoBehaviour
    {
        [SerializeField] TeaSteepingMinigame minigame;
        [SerializeField] GameObject root;
        [Tooltip("One per cup slot on the table, left to right.")]
        [SerializeField] GameObject[] cups;
        [Tooltip("The tea in each cup: a vertically filled image.")]
        [SerializeField] Image[] teas;
        [Tooltip("The leaves in each cup, shown while that cup is pouring or steeping.")]
        [SerializeField] GameObject[] leaves;
        [SerializeField] Image swatch;
        [SerializeField] TMP_Text counter;
        [SerializeField] TMP_Text hint;
        [SerializeField] TMP_Text result;
        [SerializeField] Color paleTea = new Color(0.93f, 0.86f, 0.62f);
        [SerializeField] Color darkTea = new Color(0.36f, 0.16f, 0.06f);
        [SerializeField] float cupResultDuration = 1.2f;
        [SerializeField] float endResultDuration = 2.5f;

        float resultTimer;
        Coroutine hideRoutine;

        void Awake() => root.SetActive(false);

        void OnEnable()
        {
            minigame.OnBegan += HandleBegan;
            minigame.OnCupStarted += HandleCupStarted;
            minigame.OnCupJudged += HandleCupJudged;
            minigame.OnFinished += HandleFinished;
        }

        void OnDisable()
        {
            minigame.OnBegan -= HandleBegan;
            minigame.OnCupStarted -= HandleCupStarted;
            minigame.OnCupJudged -= HandleCupJudged;
            minigame.OnFinished -= HandleFinished;
        }

        void Update()
        {
            if (minigame.State != MinigameState.Active)
                return;

            TeaSteepingConfig settings = minigame.Settings;
            counter.text = $"Good cups {minigame.Streak} / {2}";
            if (!minigame.Pausing)
            {
                Image tea = teas[minigame.CupIndex];
                tea.fillAmount = minigame.Cup.Fill;
                tea.color = TeaCup.Tint(minigame.Cup.Darkness, settings.colorCueStrength, paleTea, darkTea);
                hint.text = minigame.Cup.Phase == CupPhase.Pouring ? "Hold E to pour" : "Press E to lift the leaves";
            }
            else
                hint.text = string.Empty;

            if (resultTimer > 0f)
            {
                resultTimer -= Time.deltaTime;
                if (resultTimer <= 0f)
                    result.text = string.Empty;
            }
        }

        void HandleBegan()
        {
            if (hideRoutine != null)
                StopCoroutine(hideRoutine);
            TeaSteepingConfig settings = minigame.Settings;
            for (int i = 0; i < cups.Length; i++)
                cups[i].SetActive(i < settings.cupsShown);
            // The colour to aim for: the middle of the window.
            float target = (settings.levels[0].steepWindowMin + settings.levels[0].steepWindowMax) * 0.5f / settings.darkestAt;
            swatch.color = TeaCup.Tint(Mathf.Clamp01(target), settings.colorCueStrength, paleTea, darkTea);
            result.text = string.Empty;
            resultTimer = 0f;
            root.SetActive(true);
        }

        void HandleCupStarted(int index)
        {
            // A fresh run empties every cup on the table.
            if (index == 0)
            {
                for (int i = 0; i < cups.Length; i++)
                {
                    teas[i].fillAmount = 0f;
                    leaves[i].SetActive(false);
                }
            }
            teas[index].fillAmount = 0f;
            leaves[index].SetActive(true);
        }

        void HandleCupJudged(int index, CupResult verdict)
        {
            leaves[index].SetActive(false);
            result.text = verdict switch
            {
                CupResult.JustRight => "Just right",
                CupResult.TooWeak => "Too weak",
                CupResult.Spilled => "Spilled",
                _ => "Too strong"
            };
            resultTimer = cupResultDuration;
        }

        void HandleFinished(bool won)
        {
            counter.text = $"Good cups {minigame.Streak} / {2}";
            hint.text = string.Empty;
            result.text = won ? "That's the one." : "The pot's gone cold";
            resultTimer = 0f;
            hideRoutine = StartCoroutine(HideAfterDelay());
        }

        IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(endResultDuration);
            root.SetActive(false);
            hideRoutine = null;
        }
    }
}
