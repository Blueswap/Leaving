using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Leaving.Minigames.TeaSteeping
{
    /// <summary>
    /// The cups on a table over a dimmed screen: each cup's tea rising and darkening, the leaves in the cups being
    /// brewed, a swatch of the colour to aim for, a hint, which cup is chosen, and each cup's verdict. The table
    /// stays up between levels for the talk, and goes when the minigame is torn down.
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
        [Tooltip("The tea spilled round each cup, shown when it is over-poured.")]
        [SerializeField] Image[] spills;
        [SerializeField] Image swatch;
        [SerializeField] TMP_Text counter;
        [SerializeField] TMP_Text hint;
        [SerializeField] TMP_Text result;
        [SerializeField] Color paleTea = new Color(0.93f, 0.86f, 0.62f);
        [SerializeField] Color darkTea = new Color(0.36f, 0.16f, 0.06f);
        [SerializeField] float cupResultDuration = 1.6f;

        float resultTimer;

        void Awake() => root.SetActive(false);

        void OnEnable()
        {
            minigame.OnBegan += HandleBegan;
            minigame.OnLevelStarted += HandleLevelStarted;
            minigame.OnCupJudged += HandleCupJudged;
            minigame.OnTornDown += HandleTornDown;
        }

        void OnDisable()
        {
            minigame.OnBegan -= HandleBegan;
            minigame.OnLevelStarted -= HandleLevelStarted;
            minigame.OnCupJudged -= HandleCupJudged;
            minigame.OnTornDown -= HandleTornDown;
        }

        void Update()
        {
            if (!root.activeSelf)
                return;

            if (resultTimer > 0f)
            {
                resultTimer -= Time.deltaTime;
                if (resultTimer <= 0f)
                    result.text = string.Empty;
            }
            if (minigame.State != MinigameState.Active || !minigame.StepRunning)
            {
                hint.text = string.Empty;
                return;
            }

            TeaSteepingConfig settings = minigame.Settings;
            for (int i = 0; i < minigame.Cups.Count; i++)
            {
                TeaCup cup = minigame.Cups[i];
                teas[i].fillAmount = Mathf.Min(1f, cup.Fill);
                teas[i].color = TeaCup.Tint(cup.Darkness, settings.colorCueStrength, paleTea, darkTea);
                // The chosen cup stands a little taller when there is a choice.
                cups[i].transform.localScale = Vector3.one * (minigame.Cups.Count > 1 && i == minigame.Selected ? 1.06f : 1f);
            }

            TeaCup selected = minigame.Cup;
            if (selected == null)
                return;
            swatch.color = TeaCup.Tint(Mathf.Clamp01(selected.WindowMid / settings.darkestAt), settings.colorCueStrength, paleTea, darkTea);
            hint.text = selected.Phase switch
            {
                CupPhase.Pouring when selected.Fill > 1f => "Let go!",
                CupPhase.Pouring => "Hold E to pour, let go when it's full",
                CupPhase.Steeping => minigame.Cups.Count > 1 ? "E lifts the leaves, A / D change cup" : "Press E to lift the leaves",
                _ => string.Empty
            };
        }

        void HandleBegan()
        {
            TeaSteepingConfig settings = minigame.Settings;
            for (int i = 0; i < cups.Length; i++)
                cups[i].SetActive(i < settings.cupsShown);
            ClearCups();
            result.text = string.Empty;
            resultTimer = 0f;
            counter.text = string.Empty;
            root.SetActive(true);
        }

        void HandleLevelStarted(int level, int count)
        {
            ClearCups();
            for (int i = 0; i < count; i++)
                leaves[i].SetActive(true);
            counter.text = $"Cup {level} of {minigame.Settings.levels.Count}";
            result.text = string.Empty;
            resultTimer = 0f;
        }

        void ClearCups()
        {
            for (int i = 0; i < cups.Length; i++)
            {
                teas[i].fillAmount = 0f;
                leaves[i].SetActive(false);
                spills[i].enabled = false;
                cups[i].transform.localScale = Vector3.one;
            }
        }

        void HandleCupJudged(int index, CupResult verdict)
        {
            leaves[index].SetActive(false);
            if (verdict == CupResult.Spilled)
            {
                spills[index].enabled = true;
                spills[index].color = TeaCup.Tint(0.3f, minigame.Settings.colorCueStrength, paleTea, darkTea) * new Color(1f, 1f, 1f, 0.8f);
            }
            result.text = verdict switch
            {
                CupResult.JustRight => "Just right",
                CupResult.TooWeak => "Too weak",
                CupResult.Spilled => "Spilled",
                _ => "Too strong"
            };
            resultTimer = cupResultDuration;
        }

        void HandleTornDown() => root.SetActive(false);
    }
}
