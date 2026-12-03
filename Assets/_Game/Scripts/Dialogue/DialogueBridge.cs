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
        const string MapAccuracyVariable = "$map_accuracy";
        const string StepResultVariable = "$step_result";
        const string StepScoreVariable = "$step_score";
        const string MinigameOverVariable = "$minigame_over";

        [SerializeField] DialogueRunner runner;
        [SerializeField] PlayerMovement player;
        [SerializeField] MinigameController minigames;
        [SerializeField] ChapterState chapter;
        [SerializeField] ChapterTransition transition;
        [Tooltip("Optional: the aside channel, cleared when a stepped minigame ends.")]
        [SerializeField] AsideChannel asides;

        /// <summary>The conversation's runner (not the aside runner).</summary>
        public DialogueRunner Runner => runner;

        public bool IsBusy => runner.IsDialogueRunning;

        void Awake()
        {
            runner.AddCommandHandler("start_minigame", (Func<string, YarnTask>)RunMinigame);
            runner.AddCommandHandler("minigame_step", (Func<string, int, string, YarnTask>)RunStep);
            runner.AddCommandHandler("end_minigame", (Func<YarnTask>)EndMinigame);
            runner.AddCommandHandler("wait_asides", (Func<YarnTask>)WaitAsides);
            runner.AddCommandHandler("dialogue_complete", (Action)MarkDialogueComplete);
            runner.AddCommandHandler("skip_minigame", (Action)SkipMinigame);
            runner.AddCommandHandler("sleep", (Action)Sleep);
            // Chapters 4 and 5 end on the train rather than in bed; leaving works the same way as sleeping.
            runner.AddCommandHandler("depart", (Action)Sleep);
            // <<act>>, <<pose>>, <<face>>, <<turn_away>>, <<hug>>: the characters act the lines.
            ActingCommands.Register(runner);
            runner.onDialogueStart.AddListener(HandleDialogueStart);
            runner.onDialogueComplete.AddListener(HandleDialogueComplete);
        }

        // Choices from earlier chapters, saved when they ended, are true again here.
        void Start()
        {
            int here = ChapterNumber(chapter.ChapterId);
            foreach (string flag in SaveSystem.Load().trueFlags)
                if (ShouldRestore(flag, here))
                    runner.VariableStorage.SetValue(flag, true);
        }

        /// <summary>
        /// Only choices from earlier chapters come back. A chapter replayed from the chapter list starts fresh, so
        /// its own progress (such as $ch3_done) is not restored over it.
        /// </summary>
        public static bool ShouldRestore(string flag, int chapterNumber) =>
            IsChapterChoice(flag) && flag[3] - '0' < chapterNumber;

        /// <summary>Chapter1 is 1 ... Chapter5 is 5; the prologue comes before them all and the epilogue after.</summary>
        public static int ChapterNumber(string chapterId)
        {
            if (chapterId == "Epilogue")
                return 6;
            return chapterId.StartsWith("Chapter") && int.TryParse(chapterId.Substring(7), out int number) ? number : 0;
        }

        /// <summary>
        /// A choice a chapter remembers, named for its chapter: $ch1_wants_to_carve, $ch4_asked_him. Shared state
        /// such as $chapter_finished is not one, and must never carry into the next chapter.
        /// </summary>
        public static bool IsChapterChoice(string variable) =>
            variable.Length > 4 && variable.StartsWith("$ch") && char.IsDigit(variable[3]) && variable[4] == '_';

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

        // Sleeping, or leaving on the train, ends the chapter: the save records it before the next scene loads.
        void Sleep()
        {
            if (transition.IsSleeping)
                return;
            var flags = new System.Collections.Generic.List<string>();
            (var _, var _, var bools) = runner.VariableStorage.GetAllVariables();
            foreach (var pair in bools)
                if (pair.Value && IsChapterChoice(pair.Key))
                    flags.Add(pair.Key);
            SaveSystem.RecordChapter(chapter.ChapterId, flags, transition.NextScene);
            transition.Sleep();
        }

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
            // The epilogue's closing lines depend on how closely the map was traced.
            if (minigames.Minigame is Minigames.MapTracing.MapTracingMinigame map)
                runner.VariableStorage.SetValue(MapAccuracyVariable, map.Accuracy);
            player.MovementEnabled = false;
        }

        // <<minigame_step stones 2 good>>: runs one step of a stepped minigame (starting it if needed), waits for it
        // to finish, and reports how it went in $step_result, $step_score and $minigame_over.
        async YarnTask RunStep(string id, int index, string choice = null)
        {
            minigames.BeginStepped(id);
            MinigameBase minigame = minigames.Find(id);
            if (minigame == null)
                return;

            while (!minigame.Ready && minigame.State == MinigameState.Active)
            {
                await YarnTask.Yield();
                if (this == null || runner == null)
                {
                    await Abandon();
                    return;
                }
            }

            player.MovementEnabled = minigame.PlayerCanMove;
            bool started = minigame.PlayStep(index, choice);
            if (!started)
                Debug.LogError($"minigame_step {id} {index}: the step was rejected (not a stepped minigame, already over, or a step is running).", this);
            while (minigame.StepRunning)
            {
                await YarnTask.Yield();
                // The scene was unloaded mid-step; there is no conversation left to return to.
                if (this == null || runner == null)
                {
                    await Abandon();
                    return;
                }
            }

            VariableStorageBehaviour storage = runner.VariableStorage;
            // A rejected step is a failure, never the previous step's result.
            storage.SetValue(StepResultVariable, started ? StepResults.StepResultName(minigame.LastStepResult) : "fail");
            storage.SetValue(StepScoreVariable, started ? (float)minigame.LastStepScore : 0f);
            storage.SetValue(MinigameOverVariable, minigame.State != MinigameState.Active);
            storage.SetValue(MinigameWonVariable, minigame.State == MinigameState.Won);
            foreach ((string name, object value) in minigame.StepVariables())
            {
                switch (value)
                {
                    case bool flag: storage.SetValue(name, flag); break;
                    case string text: storage.SetValue(name, text); break;
                    case int whole: storage.SetValue(name, (float)whole); break;
                    case float number: storage.SetValue(name, number); break;
                    case double number: storage.SetValue(name, (float)number); break;
                }
            }
        }

        // <<wait_asides>>: holds the conversation until every aside has finished speaking, so what is said next never
        // lands before news the asides are still telling.
        async YarnTask WaitAsides()
        {
            while (asides != null && !asides.IsIdle)
            {
                await YarnTask.Yield();
                if (this == null || runner == null)
                {
                    await Abandon();
                    return;
                }
            }
        }

        // <<end_minigame>>: puts the scene back after a stepped minigame, then hands the player's movement back to
        // the conversation.
        async YarnTask EndMinigame()
        {
            if (asides != null)
                asides.Clear();
            bool done = false;
            StartCoroutine(RunTeardown(minigames.Minigame, () => done = true));
            while (!done)
            {
                await YarnTask.Yield();
                if (this == null)
                {
                    await Abandon();
                    return;
                }
            }

            player.MovementEnabled = false;
        }

        // Yarn continues a conversation when a command's task completes, and throws if the runner is already gone.
        // A command that outlives its scene therefore never completes.
        static YarnTask Abandon() => new YarnTaskCompletionSource().Task;

        static System.Collections.IEnumerator RunTeardown(MinigameBase minigame, Action finished)
        {
            if (minigame != null)
                yield return minigame.Teardown();
            finished();
        }
    }
}
