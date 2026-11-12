using System;
using Leaving.Core;
using Leaving.Minigames;
using Leaving.Player;
using UnityEngine;
using Yarn.Unity;

namespace Leaving.Dialogue
{
    /// <summary>
    /// Connects Yarn Spinner to the rest of the chapter: movement lock, the chapter-finished flag, and the Yarn
    /// commands that start the minigame, flag the dialogue as complete and end the chapter with sleep.
    /// </summary>
    public class DialogueBridge : MonoBehaviour
    {
        const string MinigameWonVariable = "$minigame_won";
        const string ChapterFinishedVariable = "$chapter_finished";

        [SerializeField] DialogueRunner runner;
        [SerializeField] PlayerMovement player;
        [SerializeField] MinigameController minigames;
        [SerializeField] ChapterState chapter;
        [SerializeField] ChapterTransition transition;

        public bool IsBusy => runner.IsDialogueRunning;

        void Awake()
        {
            runner.AddCommandHandler("start_minigame", (Func<string, YarnTask>)RunMinigame);
            runner.AddCommandHandler("dialogue_complete", (Action)MarkDialogueComplete);
            runner.AddCommandHandler("skip_minigame", (Action)SkipMinigame);
            runner.AddCommandHandler("sleep", (Action)Sleep);
            // Chapters 4 and 5 end on the train rather than in bed; leaving works the same way as sleeping.
            runner.AddCommandHandler("depart", (Action)Sleep);
            runner.onDialogueStart.AddListener(HandleDialogueStart);
            runner.onDialogueComplete.AddListener(HandleDialogueComplete);
        }

        void OnEnable() => chapter.OnFinished += HandleChapterFinished;
        void OnDisable() => chapter.OnFinished -= HandleChapterFinished;

        public void StartNode(string node)
        {
            if (IsBusy)
                return;

            runner.StartDialogue(node).Forget();
        }

        void HandleDialogueStart() => player.MovementEnabled = false;
        // The bed's conversation ends while the sleep fade runs; the player stays still until the next chapter.
        void HandleDialogueComplete() => player.MovementEnabled = transition == null || !transition.IsSleeping;

        void HandleChapterFinished(ChapterState finished) =>
            runner.VariableStorage.SetValue(ChapterFinishedVariable, true);

        void Sleep() => transition.Sleep();

        void MarkDialogueComplete() => chapter.MarkDialogueComplete();

        // Stands in for a minigame that is not built yet: counts as a win.
        void SkipMinigame()
        {
            runner.VariableStorage.SetValue(MinigameWonVariable, true);
            chapter.MarkMinigameComplete();
        }

        // <<start_minigame>> runs the chapter's default minigame; <<start_minigame map_tracing>> runs a named one.
        async YarnTask RunMinigame(string id = null)
        {
            minigames.Begin(id);
            if (!minigames.IsRunning)
            {
                // An unknown name: the controller has logged it. Carry on as a loss.
                runner.VariableStorage.SetValue(MinigameWonVariable, false);
                return;
            }

            player.MovementEnabled = minigames.Minigame.PlayerCanMove;
            while (minigames.IsRunning)
                await YarnTask.Yield();

            // The scene was unloaded while the minigame ran; there is no conversation left to return to.
            if (this == null || runner == null)
                return;
            runner.VariableStorage.SetValue(MinigameWonVariable, minigames.LastWon);
            player.MovementEnabled = false;
        }
    }
}
