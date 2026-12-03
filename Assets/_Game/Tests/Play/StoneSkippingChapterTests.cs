using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.StoneSkipping;
using Leaving.Player;
using Leaving.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>Stone-skipping inside the built Chapter 2, started from Someone's dialogue.</summary>
    public class StoneSkippingChapterTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter2.unity";

        DialogueBridge bridge;
        DialogueRunner runner;
        MinigameController controller;
        StoneSkippingMinigame minigame;
        ChapterState chapter;
        PlayerMovement player;
        StoneSkippingConfig openWater;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            bridge = Object.FindAnyObjectByType<DialogueBridge>();
            runner = PlayTestUtility.MainRunner();
            controller = Object.FindAnyObjectByType<MinigameController>();
            chapter = Object.FindAnyObjectByType<ChapterState>();
            player = Object.FindAnyObjectByType<PlayerMovement>();

            var manager = Object.FindAnyObjectByType<AreaManager>();
            Area bank = manager.Areas.First(area => area.name == "RiverBank");
            manager.Travel(bank, bank.MinX + 3f);
            yield return WaitUntil(() => !manager.IsTravelling, 3f, "Did not reach the bank.");
            minigame = Object.FindAnyObjectByType<StoneSkippingMinigame>();

            // Open water, so scripted throws score exactly; the built layout is covered by the EditMode rules tests.
            openWater = StoneSkippingConfig.CreateChapter2();
            openWater.throws = new List<ThrowSetup> { new ThrowSetup(), new ThrowSetup(), new ThrowSetup() };
            SetField(controller, "config", openWater);
            var serialized = new SerializedObject(controller);
            SerializedProperty named = serialized.FindProperty("named");
            for (int i = 0; i < named.arraySize; i++)
                if (named.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "stones")
                    named.GetArrayElementAtIndex(i).FindPropertyRelative("config").objectReferenceValue = openWater;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Time.timeScale = 8f;
        }

        [UnityTearDown]
        public IEnumerator Stop()
        {
            Time.timeScale = 1f;
            // Stopping a conversation that waits on a choice makes Yarn complain, so answer it first.
            OptionItem pending = FindAnyOption();
            if (pending != null)
            {
                yield return new WaitForSecondsRealtime(0.6f);
                if (pending != null)
                    pending.InvokeOptionSelected();
                yield return new WaitForSecondsRealtime(0.2f);
            }
            if (runner != null && runner.IsDialogueRunning)
            {
                runner.Stop().Forget();
                yield return new WaitForSecondsRealtime(0.5f);
            }
            Object.DestroyImmediate(openWater);
        }

        // The conversation: lines before each throw, the throw itself as a Yarn step, a reaction after it.
        IEnumerator StartAndAim()
        {
            bridge.StartNode("Ch2_StoneSkipping");
            yield return AdvanceUntil(() => minigame.Aiming, 20f, "The first throw never started aiming.");
            Assert.IsTrue(controller.IsRunning);
        }

        // Throws, then reads on through the reaction and the next exchange until the next throw is aiming, or the
        // minigame is over.
        IEnumerator ThrowAndWait(float power)
        {
            minigame.Throw(power, 15f);
            yield return WaitUntil(() => !minigame.StepRunning, 15f, "The throw never finished.");
            yield return AdvanceUntil(() => minigame.Aiming || !controller.IsRunning, 20f, "The conversation never reached the next throw.");
        }

        IEnumerator PlayAll(float first, float second, float third)
        {
            yield return StartAndAim();
            yield return ThrowAndWait(first);
            if (controller.IsRunning)
                yield return ThrowAndWait(second);
            if (controller.IsRunning)
                yield return ThrowAndWait(third);
            // Past the last reaction, end_minigame puts the river away.
            yield return AdvanceUntil(() => !minigame.Ready, 20f, "end_minigame never ran.");
            yield return AdvanceUntil(() => !stageObject.activeInHierarchy, 20f, "The river was not put away.");
            // Both outcomes end in a choice; reaching it means end_minigame has returned to Yarn.
            yield return AdvanceUntil(() => FindAnyOption() != null, 20f, "The outcome never reached its choice.");
        }

        GameObject stageObject => minigame.transform.Find("Stage").gameObject;

        [UnityTest]
        public IEnumerator Win_SetsTheChapterFlag()
        {
            yield return PlayAll(0.6f, 0f, 0f);
            Assert.IsFalse(controller.IsRunning);
            Assert.IsTrue(controller.LastWon);
            Assert.IsTrue(chapter.MinigameComplete);
        }

        [UnityTest]
        public IEnumerator Throws_CountUp_ThroughTheYarnVariable()
        {
            yield return StartAndAim();
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$throw", out float throwNumber));
            Assert.AreEqual(1f, throwNumber);
            yield return ThrowAndWait(0.3f);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$throw", out throwNumber));
            Assert.AreEqual(2f, throwNumber);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$step_result", out string result));
            Assert.AreEqual("ok", result);
        }

        [UnityTest]
        public IEnumerator River_ShowsOnlyDuringTheMinigame_AndThePlayerComesBack()
        {
            Assert.IsFalse(stageObject.activeInHierarchy, "No river before the minigame.");
            float startX = player.transform.position.x, startY = player.transform.position.y;

            yield return StartAndAim();
            Assert.IsTrue(stageObject.activeInHierarchy, "The river shows while throwing.");
            Assert.Less(player.transform.position.y, startY - 100f, "The player stands on the river's bank.");

            yield return ThrowAndWait(0.6f);
            yield return ThrowAndWait(0f);
            Assert.IsTrue(stageObject.activeInHierarchy, "The river stays for the talk after each throw.");
            yield return ThrowAndWait(0f);
            yield return AdvanceUntil(() => !stageObject.activeInHierarchy, 20f, "The river was not put away.");
            yield return AdvanceUntil(() => FindAnyOption() != null, 20f, "The outcome never reached its choice.");
            Assert.AreEqual(startX, player.transform.position.x, 0.05f, "The player is back where they stood.");
            Assert.AreEqual(startY, player.transform.position.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator Loss_LeavesTheChapterFlagUnset()
        {
            yield return PlayAll(0.1f, 0.1f, 0.1f);
            Assert.IsFalse(controller.LastWon);
            Assert.IsFalse(chapter.MinigameComplete);
        }

        [UnityTest]
        public IEnumerator Loss_ThenAgain_StartsAFreshThreeThrows()
        {
            yield return PlayAll(0.1f, 0.1f, 0.1f);
            Assume.That(controller.LastWon, Is.False);
            // "Again." is the first option of the loss branch; options need a click, so pick it as the player would.
            yield return new WaitForSecondsRealtime(0.5f);
            OptionItemFor("Again").InvokeOptionSelected();
            yield return AdvanceUntil(() => minigame.Aiming, 20f, "The retry never started aiming.");
            Assert.AreEqual(0, minigame.TotalSkips);
            Assert.AreEqual(1, minigame.ThrowNumber);
            Assert.AreEqual(MinigameState.Active, minigame.State);
        }

        [UnityTest]
        public IEnumerator PlayerCannotMove_DuringTheMinigame()
        {
            yield return StartAndAim();
            Assert.IsFalse(player.MovementEnabled, "Locked while aiming.");
            yield return ThrowAndWait(0.6f);
            Assert.IsFalse(player.MovementEnabled, "Locked in the talk between throws.");
            // The win branch ends in a choice that line-clicking cannot pick, so the conversation is stopped here.
            runner.Stop().Forget();
            yield return WaitUntil(() => !runner.IsDialogueRunning, 5f, "The conversation did not stop.");
            yield return null;
            Assert.IsTrue(player.MovementEnabled, "Free again after the conversation.");
        }

        bool InCommand() =>
            minigame.StepRunning
            || (minigame.State == MinigameState.Active && !minigame.Ready)
            || (minigame.State != MinigameState.Active && !minigame.Ready && stageObject.activeInHierarchy);

        static OptionItem FindAnyOption() =>
            Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None).FirstOrDefault(o => o.isActiveAndEnabled && o.interactable);

        static OptionItem OptionItemFor(string text) =>
            Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
                .First(o => o.isActiveAndEnabled && o.interactable && o.Option.Line.TextWithoutCharacterName.Text.StartsWith(text));

        IEnumerator AdvanceUntil(System.Func<bool> condition, float seconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                // Lines are read on, except while a command (a step, the river's setup or its putting away) holds the
                // conversation; a pending choice waits for a pick.
                if (runner.IsDialogueRunning && !InCommand() && FindAnyOption() == null)
                    runner.RequestNextLine();
                yield return null;
            }
            Assert.IsTrue(condition(), failure);
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float seconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(condition(), failure);
        }
    }
}
