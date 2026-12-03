using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Leaving.Minigames.MoonBattle
{
    /// <summary>
    /// One small crayon panel for the pretend battle: the moon in its phase, a row of hearts for each side, the die, and
    /// a doodle of the move that was just played. Every picture is optional, so the view also runs bare in tests; what it
    /// shows is always readable from its properties.
    /// </summary>
    public class MoonBattleView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] CanvasGroup group;
        [SerializeField] Image moon;
        [Tooltip("New, crescent, half, full.")]
        [SerializeField] Sprite[] moonPhases = new Sprite[0];
        [SerializeField] Image[] myHeartImages = new Image[0];
        [SerializeField] Image[] theirHeartImages = new Image[0];
        [SerializeField] Sprite heartFull;
        [SerializeField] Sprite heartEmpty;
        [SerializeField] Image dieImage;
        [Tooltip("Faces 1 to 6.")]
        [SerializeField] Sprite[] dieFaces = new Sprite[0];
        [SerializeField] Image doodle;
        [SerializeField] Sprite[] doodles = new Sprite[0];
        [Tooltip("The move id each doodle belongs to, in the same order.")]
        [SerializeField] string[] doodleIds = new string[0];
        [SerializeField] float fadeSeconds = 0.4f;
        [SerializeField] float rollSeconds = 0.5f;
        [SerializeField] float doodleSeconds = 0.9f;

        Coroutine doodleRoutine;

        public MoonPhase Phase { get; private set; }
        public int MyHearts { get; private set; }
        public int TheirHearts { get; private set; }
        /// <summary>The face the die last landed on; 0 before any roll.</summary>
        public int Die { get; private set; }
        public bool Visible { get; private set; }
        public string DoodleShown { get; private set; } = string.Empty;

        void Awake() => Hide();

        void Hide()
        {
            Visible = false;
            if (group != null)
                group.alpha = 0f;
            if (panel != null)
                panel.SetActive(false);
            if (doodle != null)
                doodle.enabled = false;
        }

        /// <summary>Puts a fresh battle on the panel.</summary>
        public void Reset(int hearts, MoonPhase phase)
        {
            Die = 0;
            DoodleShown = string.Empty;
            if (dieImage != null)
                dieImage.enabled = false;
            if (doodle != null)
                doodle.enabled = false;
            SetHearts(hearts, hearts);
            SetPhase(phase);
        }

        public void SetPhase(MoonPhase phase)
        {
            Phase = phase;
            if (moon != null && (int)phase < moonPhases.Length)
                moon.sprite = moonPhases[(int)phase];
        }

        public void SetHearts(int mine, int theirs)
        {
            MyHearts = mine;
            TheirHearts = theirs;
            Fill(myHeartImages, mine);
            Fill(theirHeartImages, theirs);
        }

        void Fill(Image[] row, int hearts)
        {
            for (int i = 0; i < row.Length; i++)
                if (row[i] != null)
                    row[i].sprite = i < hearts ? heartFull : heartEmpty;
        }

        public IEnumerator FadeIn()
        {
            Visible = true;
            if (panel != null)
                panel.SetActive(true);
            yield return Fade(1f);
        }

        public IEnumerator FadeOut()
        {
            yield return Fade(0f);
            Hide();
        }

        IEnumerator Fade(float target)
        {
            if (group == null)
                yield break;
            float start = group.alpha;
            for (float time = 0f; time < fadeSeconds; time += Time.deltaTime)
            {
                group.alpha = Mathf.Lerp(start, target, time / fadeSeconds);
                yield return null;
            }
            group.alpha = target;
        }

        /// <summary>The die tumbles through faces and lands on this one.</summary>
        public IEnumerator RollDie(int face)
        {
            if (dieImage != null && dieFaces.Length > 0)
            {
                dieImage.enabled = true;
                int tumbles = 0;
                for (float time = 0f; time < rollSeconds; time += Time.deltaTime)
                {
                    if (++tumbles % 3 == 0)
                        dieImage.sprite = dieFaces[Random.Range(0, dieFaces.Length)];
                    yield return null;
                }
                dieImage.sprite = dieFaces[Mathf.Clamp(face - 1, 0, dieFaces.Length - 1)];
            }
            else
                yield return null;
            Die = face;
        }

        /// <summary>A doodle of the move flashes up, then fades away. Moves with no doodle show nothing.</summary>
        public void FlashMove(string moveId)
        {
            DoodleShown = moveId ?? string.Empty;
            if (doodle == null)
                return;
            int index = System.Array.IndexOf(doodleIds, moveId);
            if (index < 0 || index >= doodles.Length)
                return;
            if (doodleRoutine != null)
                StopCoroutine(doodleRoutine);
            doodle.sprite = doodles[index];
            doodleRoutine = StartCoroutine(ShowDoodle());
        }

        IEnumerator ShowDoodle()
        {
            doodle.enabled = true;
            yield return new WaitForSeconds(doodleSeconds);
            doodle.enabled = false;
            doodleRoutine = null;
        }
    }
}
