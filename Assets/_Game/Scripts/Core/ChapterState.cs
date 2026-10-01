using System;
using UnityEngine;

namespace Leaving.Core
{
    /// <summary>
    /// Tracks one chapter's progress. A chapter is finished once both its
    /// dialogue-complete and minigame-complete flags are set.
    /// </summary>
    public class ChapterState : MonoBehaviour
    {
        [SerializeField] string chapterId = "Chapter1";

        public string ChapterId => chapterId;
        public ChapterProgress Progress { get; private set; } = ChapterProgress.NotStarted;
        public bool DialogueComplete { get; private set; }
        public bool MinigameComplete { get; private set; }
        public bool IsFinished => DialogueComplete && MinigameComplete;

        public event Action<ChapterState> OnFinished;

        void Start()
        {
            if (Progress == ChapterProgress.NotStarted)
                Progress = ChapterProgress.InProgress;
        }

        public void MarkDialogueComplete()
        {
            DialogueComplete = true;
            CheckFinished();
        }

        public void MarkMinigameComplete()
        {
            MinigameComplete = true;
            CheckFinished();
        }

        void CheckFinished()
        {
            if (!IsFinished || Progress == ChapterProgress.Completed)
                return;

            Progress = ChapterProgress.Completed;
            Debug.Log($"{chapterId} completed.", this);
            OnFinished?.Invoke(this);
        }
    }
}
