using Leaving.Core;
using UnityEngine;

namespace Leaving.Minigames
{
    /// <summary>
    /// One per chapter scene. Hands the chapter's config to its minigame, starts it,
    /// and sets the chapter's minigame-complete flag on a win.
    /// </summary>
    public class MinigameController : MonoBehaviour
    {
        [SerializeField] MinigameBase minigame;
        [SerializeField] MinigameConfig config;
        [SerializeField] ChapterState chapter;

        public MinigameBase Minigame => minigame;
        public MinigameConfig Config => config;
        public bool IsRunning => minigame != null && minigame.State == MinigameState.Active;
        public bool LastWon { get; private set; }

        void OnEnable()
        {
            if (minigame != null)
                minigame.OnFinished += HandleFinished;
        }

        void OnDisable()
        {
            if (minigame != null)
                minigame.OnFinished -= HandleFinished;
        }

        public void Begin()
        {
            if (IsRunning)
                return;

            minigame.ApplyConfig(config);
            minigame.Begin();
        }

        void HandleFinished(bool won)
        {
            LastWon = won;
            if (won && chapter != null)
                chapter.MarkMinigameComplete();
        }
    }
}
