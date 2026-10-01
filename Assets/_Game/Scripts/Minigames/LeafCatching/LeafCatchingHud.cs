using System.Collections;
using TMPro;
using UnityEngine;

namespace Leaving.Minigames.LeafCatching
{
    public class LeafCatchingHud : MonoBehaviour
    {
        [SerializeField] LeafCatchingMinigame minigame;
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text counter;
        [SerializeField] TMP_Text timer;
        [SerializeField] TMP_Text callout;
        [SerializeField] TMP_Text result;
        [SerializeField] float calloutDuration = 1.2f;
        [SerializeField] float resultDuration = 2.5f;

        float calloutTimer;
        Coroutine resultRoutine;

        void Awake()
        {
            root.SetActive(false);
        }

        void OnEnable()
        {
            minigame.OnBegan += HandleBegan;
            minigame.OnFinished += HandleFinished;
            minigame.OnCallout += HandleCallout;
        }

        void OnDisable()
        {
            minigame.OnBegan -= HandleBegan;
            minigame.OnFinished -= HandleFinished;
            minigame.OnCallout -= HandleCallout;
        }

        void Update()
        {
            if (minigame.State != MinigameState.Active)
                return;

            counter.text = $"Leaves {minigame.Caught} / {minigame.Target}";
            timer.text = Mathf.CeilToInt(minigame.TimeRemaining).ToString();

            if (calloutTimer > 0f)
            {
                calloutTimer -= Time.deltaTime;
                if (calloutTimer <= 0f)
                    callout.text = string.Empty;
            }
        }

        void HandleBegan()
        {
            if (resultRoutine != null)
                StopCoroutine(resultRoutine);

            callout.text = string.Empty;
            result.text = string.Empty;
            root.SetActive(true);
        }

        void HandleFinished(bool won)
        {
            counter.text = $"Leaves {minigame.Caught} / {minigame.Target}";
            callout.text = string.Empty;
            result.text = won ? "Caught them all" : "Time's up";
            resultRoutine = StartCoroutine(HideAfterDelay());
        }

        void HandleCallout(string text)
        {
            callout.text = text;
            calloutTimer = calloutDuration;
        }

        IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(resultDuration);
            root.SetActive(false);
            resultRoutine = null;
        }
    }
}
