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
            runner = Object.FindAnyObjectByType<DialogueRunner>();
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
            openWater.obstacles = new List<Obstacle>();
            SetField(controller, "config", openWater);
            Time.timeScale = 8f;
        }

        [UnityTearDown]
        public IEnumerator Stop()
        {
            Time.timeScale = 1f;
            if (runner != null && runner.IsDialogueRunning)
            {
                runner.Stop().Forget();
                yield return new WaitForSecondsRealtime(0.5f);
            }
            Object.DestroyImmediate(openWater);
        }

        IEnumerator StartAndAim()
        {
            bridge.StartNode("Ch2_StoneSkipping");
            yield return AdvanceUntil(() => controller.IsRunning, 10f, "The minigame did not start from the dialogue.");
            yield return WaitUntil(() => minigame.Aiming, 15f, "Aiming did not start.");
        }

        IEnumerator ThrowAndWait(float power)
        {
            minigame.Throw(power, 15f);
            yield return WaitUntil(() => minigame.Aiming || !controller.IsRunning, 15f, "The throw never finished.");
            // Let <<start_minigame>> return to Yarn before anything stops the conversation.
            if (!controller.IsRunning)
                yield return new WaitForSecondsRealtime(0.3f);
        }

        [UnityTest]
        public IEnumerator Win_SetsTheChapterFlag()
        {
            yield return StartAndAim();
            yield return ThrowAndWait(0.6f);
            Assert.IsFalse(controller.IsRunning);
            Assert.IsTrue(controller.LastWon);
            Assert.IsTrue(chapter.MinigameComplete);
        }

        [UnityTest]
        public IEnumerator River_ShowsOnlyDuringTheMinigame_AndThePlayerComesBack()
        {
            GameObject stage = minigame.transform.Find("Stage").gameObject;
            Assert.IsFalse(stage.activeInHierarchy, "No river before the minigame.");
            float startX = player.transform.position.x, startY = player.transform.position.y;

            yield return StartAndAim();
            Assert.IsTrue(stage.activeInHierarchy, "The river shows while throwing.");
            Assert.Less(player.transform.position.y, startY - 100f, "The player stands on the river's bank.");

            yield return ThrowAndWait(0.6f);
            Assert.IsFalse(stage.activeInHierarchy, "The river is hidden again.");
            Assert.AreEqual(startX, player.transform.position.x, 0.05f, "The player is back where they stood.");
            Assert.AreEqual(startY, player.transform.position.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator Loss_LeavesTheChapterFlagUnset()
        {
            yield return StartAndAim();
            for (int i = 0; i < 5; i++)
                yield return ThrowAndWait(0.1f);
            Assert.IsFalse(controller.LastWon);
            Assert.IsFalse(chapter.MinigameComplete);
        }

        [UnityTest]
        public IEnumerator PlayerCannotMove_DuringTheMinigame()
        {
            yield return StartAndAim();
            Assert.IsFalse(player.MovementEnabled, "Locked while aiming.");
            yield return ThrowAndWait(0.6f);
            // The win branch ends in a choice that line-clicking cannot pick, so the conversation is stopped here.
            runner.Stop().Forget();
            yield return WaitUntil(() => !runner.IsDialogueRunning, 5f, "The conversation did not stop.");
            yield return null;
            Assert.IsTrue(player.MovementEnabled, "Free again after the conversation.");
        }

        IEnumerator AdvanceUntil(System.Func<bool> condition, float seconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                if (runner.IsDialogueRunning && !controller.IsRunning)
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
