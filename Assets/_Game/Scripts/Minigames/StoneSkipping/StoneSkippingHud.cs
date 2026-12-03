using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Leaving.Minigames.StoneSkipping
{
    /// <summary>Which throw this is and the skips so far, the aim panel while aiming, and each throw's result.</summary>
    public class StoneSkippingHud : MonoBehaviour
    {
        [SerializeField] StoneSkippingMinigame minigame;
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text counter;
        [SerializeField] TMP_Text result;
        [SerializeField] GameObject aimPanel;
        [SerializeField] Image powerFill;
        [Tooltip("Rotated by the throw angle, about its pivot at the gauge's corner.")]
        [SerializeField] RectTransform needle;
        [SerializeField] float throwResultDuration = 1.5f;
        [SerializeField] float endResultDuration = 2.5f;

        float resultTimer;
        Coroutine hideRoutine;

        void Awake() => root.SetActive(false);

        void OnEnable()
        {
            minigame.OnBegan += HandleBegan;
            minigame.OnThrown += HandleThrown;
            minigame.OnFinished += HandleFinished;
        }

        void OnDisable()
        {
            minigame.OnBegan -= HandleBegan;
            minigame.OnThrown -= HandleThrown;
            minigame.OnFinished -= HandleFinished;
        }

        void Update()
        {
            if (minigame.State != MinigameState.Active)
                return;

            counter.text = CounterText();
            aimPanel.SetActive(minigame.Aiming);
            powerFill.fillAmount = minigame.Power;
            needle.localRotation = Quaternion.Euler(0f, 0f, minigame.Angle);

            if (resultTimer > 0f)
            {
                resultTimer -= Time.deltaTime;
                if (resultTimer <= 0f)
                    result.text = string.Empty;
            }
        }

        string CounterText() =>
            $"Throw {Mathf.Max(1, minigame.ThrowNumber)} of {StoneSkippingConfig.ThrowCount}   Skips {minigame.TotalSkips} / {minigame.TargetTotal}";

        void HandleBegan()
        {
            if (hideRoutine != null)
                StopCoroutine(hideRoutine);
            result.text = string.Empty;
            resultTimer = 0f;
            aimPanel.SetActive(false);
            root.SetActive(true);
        }

        void HandleThrown(ThrowResult thrown)
        {
            result.text = thrown.End switch
            {
                ThrowEnd.Rock or ThrowEnd.Driftwood => "Clack",
                ThrowEnd.Branch => "Knock",
                _ => thrown.Score == 1 ? "1 skip" : $"{thrown.Score} skips"
            };
            resultTimer = throwResultDuration;
        }

        void HandleFinished(bool won)
        {
            counter.text = CounterText();
            aimPanel.SetActive(false);
            result.text = won ? "Nice." : "Not this time";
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
