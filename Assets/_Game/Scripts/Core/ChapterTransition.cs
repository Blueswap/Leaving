using System.Collections;
using Leaving.Dialogue;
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

        /// <summary>True while the opening monologue plays over black, before the chapter fades in.</summary>
        public bool IsBridging { get; private set; }

        /// <summary>The Yarn node that bridges into a chapter: Ch2_Between ... Ch5_Between, Epi_Between (not _Bridge: Chapter 2 has a real bridge).</summary>
        public static string BridgeNode(string chapterId)
        {
            if (chapterId == "Epilogue")
                return "Epi_Between";
            return chapterId.StartsWith("Chapter") ? $"Ch{chapterId.Substring(7)}_Between" : string.Empty;
        }

        void Start() => StartCoroutine(OpenRoutine());

        // The scene opens black. A few lines of monologue bridge from the last chapter, then the chapter fades in.
        IEnumerator OpenRoutine()
        {
            var bridge = FindFirstObjectByType<DialogueBridge>();
            var chapter = FindFirstObjectByType<ChapterState>();
            string node = chapter != null ? BridgeNode(chapter.ChapterId) : string.Empty;
            if (bridge != null && node.Length > 0 && bridge.HasNode(node))
            {
                IsBridging = true;
                yield return null;
                // The dialogue box is drawn above the black cover, so the words show on it.
                Canvas box = bridge.GetComponentInChildren<Canvas>(true);
                int order = box != null ? box.sortingOrder : 0;
                if (box != null)
                    box.sortingOrder = 100;
                bridge.StartNode(node);
                for (float wait = 0f; !bridge.IsBusy && wait < 1f; wait += Time.unscaledDeltaTime)
                    yield return null;
                while (bridge.IsBusy)
                    yield return null;
                if (box != null)
                    box.sortingOrder = order;
                IsBridging = false;
            }
            yield return fader.FadeIn(SleepFade);
        }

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
