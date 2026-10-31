using System.Collections;
using Leaving.Minigames;
using Leaving.Minigames.TeaSteeping;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Leaving.Tests
{
    /// <summary>Tea-steeping in its built test scene, with its HUD.</summary>
    public class TeaSteepingTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Tests/TeaSteeping_Test.unity";

        MinigameController controller;
        TeaSteepingMinigame minigame;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            controller = Object.FindAnyObjectByType<MinigameController>();
            minigame = Object.FindAnyObjectByType<TeaSteepingMinigame>();
            // The test runner starts the default version on Play; stop it so each test picks its own.
            Object.FindAnyObjectByType<MinigameTestRunner>().StopAllCoroutines();
            yield return null;
        }

        IEnumerator BrewCup(float steepSeconds)
        {
            yield return WaitUntil(() => !minigame.Pausing, 3f, "The next cup was not set out.");
            minigame.PourFor(10f);
            minigame.SteepFor(steepSeconds);
            minigame.LiftLeaves();
        }

        [UnityTest]
        public IEnumerator Chapter4_TwoGoodCups_Win_AndShowTheHud()
        {
            // Begun by the test runner on Play; it is the Chapter 4 version.
            Assert.IsTrue(controller.IsRunning);
            Assert.AreEqual(2, minigame.Settings.cupsRequired);
            Assert.IsTrue(GameObject.Find("TeaSteepingHud").activeSelf);

            yield return BrewCup(4f);
            Assert.AreEqual(1, minigame.Streak);
            Assert.AreEqual(MinigameState.Active, minigame.State);
            yield return BrewCup(4f);
            Assert.AreEqual(MinigameState.Won, minigame.State);
            Assert.IsTrue(controller.LastWon);
        }

        [UnityTest]
        public IEnumerator Chapter4_AMiss_RestartsFromTheFirstCup()
        {
            yield return BrewCup(4f);
            yield return BrewCup(1f);
            Assert.AreEqual(0, minigame.CupIndex);
            Assert.AreEqual(1, minigame.Misses);
            Assert.AreEqual(MinigameState.Active, minigame.State);
        }

        [UnityTest]
        public IEnumerator Chapter4_ThreeMisses_Lose()
        {
            yield return BrewCup(1f);
            yield return BrewCup(6f);
            yield return BrewCup(1f);
            Assert.AreEqual(MinigameState.Lost, minigame.State);
            Assert.IsFalse(controller.LastWon);
        }

        [UnityTest]
        public IEnumerator Chapter5_OneGoodCupWins()
        {
            yield return FinishRunning();
            controller.Begin("tea_alone");
            Assert.AreEqual(1, minigame.Settings.cupsRequired);
            yield return BrewCup(4f);
            Assert.AreEqual(MinigameState.Won, minigame.State);
        }

        [UnityTest]
        public IEnumerator ACupLeftAlone_IsJudgedTooStrong()
        {
            minigame.PourFor(10f);
            yield return null;
            minigame.SteepFor(9f);
            Assert.AreEqual(CupResult.TooStrong, minigame.Cup.Result);
            Assert.AreEqual(1, minigame.Misses);
            TMP_Text result = GameObject.Find("TeaSteepingHud/Result").GetComponent<TMP_Text>();
            Assert.AreEqual("Too strong", result.text);
        }

        [UnityTest]
        public IEnumerator HoldingNothing_PoursNothing()
        {
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, minigame.Cup.Fill);
            Assert.AreEqual(CupPhase.Pouring, minigame.Cup.Phase);
        }

        IEnumerator FinishRunning()
        {
            for (int i = 0; i < 3 && controller.IsRunning; i++)
                yield return BrewCup(1f);
            Assert.IsFalse(controller.IsRunning);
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
