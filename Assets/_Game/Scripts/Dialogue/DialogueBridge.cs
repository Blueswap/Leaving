using System;
using Leaving.Core;
using Leaving.Minigames;
using Leaving.Player;
using UnityEngine;
using Yarn.Unity;

namespace Leaving.Dialogue
{
    /// <summary>
    /// Connects Yarn Spinner to the rest of the chapter: movement lock and the Yarn commands
    /// that start the minigame and flag the dialogue as complete.
    /// </summary>
    public class DialogueBridge : MonoBehaviour
    {
        const string MinigameWonVariable = "$minigame_won";

        [SerializeField] DialogueRunner runner;
        [SerializeField] PlayerMovement player;
        [SerializeField] MinigameController minigames;
        [SerializeField] ChapterState chapter;

        public bool IsBusy => runner.IsDialogueRunning;

        void Awake()
        {
            runner.AddCommandHandler("start_minigame", (Func<YarnTask>)RunMinigame);
            runner.AddCommandHandler("dialogue_complete", (Action)MarkDialogueComplete);
            runner.AddCommandHandler("skip_minigame", (Action)SkipMinigame);
            runner.onDialogueStart.AddListener(HandleDialogueStart);
            runner.onDialogueComplete.AddListener(HandleDialogueComplete);
        }

        public void StartNode(string node)
        {
            if (IsBusy)
                return;

            runner.StartDialogue(node).Forget();
        }

        void HandleDialogueStart() => player.MovementEnabled = false;
        void HandleDialogueComplete() => player.MovementEnabled = true;

        void MarkDialogueComplete() => chapter.MarkDialogueComplete();

        // Stands in for a minigame that is not built yet: counts as a win.
        void SkipMinigame()
        {
            runner.VariableStorage.SetValue(MinigameWonVariable, true);
            chapter.MarkMinigameComplete();
        }

        async YarnTask RunMinigame()
        {
            player.MovementEnabled = true;

            minigames.Begin();
            while (minigames.IsRunning)
                await YarnTask.Yield();

            runner.VariableStorage.SetValue(MinigameWonVariable, minigames.LastWon);
            player.MovementEnabled = false;
        }
    }
}
