using System.Collections;
using Leaving.Player;
using Leaving.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Leaving.Core
{
    /// <summary>
    /// One per chapter scene. Fades the chapter in from black when it opens, and on Sleep
    /// fades out, shows an optional card, and loads the next chapter.
    /// </summary>
    public class ChapterTransition : MonoBehaviour
    {
        public const float SleepFade = 1.2f;
        public const float CardMinimum = 0.5f;

        [Tooltip("Scene loaded after sleeping. Must be in build settings.")]
        [SerializeField] string nextScene;
        [Tooltip("Shown on black before the next scene loads. Empty for no card.")]
        [SerializeField] string cardText;
        [SerializeField] float cardHold = 2.5f;
        [SerializeField] PlayerMovement player;
        [SerializeField] Interactor interactor;
        [SerializeField] ScreenFader fader;
        [SerializeField] InputActionAsset actions;

        InputAction interact;

        public string NextScene => nextScene;
        public string CardText => cardText;
        public bool IsSleeping { get; private set; }

        void Awake() => interact = actions.FindAction("Player/Interact", true);

        void Start() => StartCoroutine(fader.FadeIn(SleepFade));

        public void Sleep()
        {
            if (IsSleeping)
                return;

            StartCoroutine(SleepRoutine());
        }

        IEnumerator SleepRoutine()
        {
            IsSleeping = true;
            player.MovementEnabled = false;
            interactor.enabled = false;
            yield return fader.FadeOut(SleepFade);

            if (!string.IsNullOrEmpty(cardText))
            {
                fader.ShowCard(cardText);
                // The press that closed the conversation must not skip the card.
                for (float shown = 0f; shown < cardHold; shown += Time.unscaledDeltaTime)
                {
                    if (shown >= CardMinimum && interact.WasPressedThisFrame())
                        break;
                    yield return null;
                }
                fader.HideCard();
            }

            SceneManager.LoadSceneAsync(nextScene);
        }
    }
}
