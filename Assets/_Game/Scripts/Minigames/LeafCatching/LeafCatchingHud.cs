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
        [SerializeField] TMP_Text result;
        [SerializeField] float resultDuration = 2.5f;

        Coroutine resultRoutine;

        void Awake()
        {
            root.SetActive(false);
        }

        void OnEnable()
        {
            minigame.OnBegan += HandleBegan;
            minigame.OnFinished += HandleFinished;
        }

        void OnDisable()
        {
            minigame.OnBegan -= HandleBegan;
            minigame.OnFinished -= HandleFinished;
        }

        void Update()
        {
            if (minigame.State != MinigameState.Active)
                return;

            counter.text = $"Leaves {minigame.Caught} / {minigame.Target}";
            timer.text = Mathf.CeilToInt(minigame.TimeRemaining).ToString();
        }

        void HandleBegan()
        {
            if (resultRoutine != null)
                StopCoroutine(resultRoutine);

            result.text = string.Empty;
            root.SetActive(true);
        }

        void HandleFinished(bool won)
        {
            counter.text = $"Leaves {minigame.Caught} / {minigame.Target}";
            result.text = won ? "Caught them all" : "Time's up";
            resultRoutine = StartCoroutine(HideAfterDelay());
        }

        IEnumerator HideAfterDelay()
        {
            yield return new WaitForSeconds(resultDuration);
            root.SetActive(false);
            resultRoutine = null;
        }
    }
}
