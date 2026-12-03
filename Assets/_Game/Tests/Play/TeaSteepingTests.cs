using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Leaving.Minigames;
using Leaving.Minigames.TeaSteeping;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Leaving.Tests
{
    /// <summary>Tea-steeping in its built test scene, with its HUD and hands: three cups, played a step at a time.</summary>
    public class TeaSteepingTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Tests/TeaSteeping_Test.unity";

        MinigameController controller;
        TeaSteepingMinigame minigame;
        List<string> talked;
        Gamepad pad;
        InputSettings.EditorInputBehaviorInPlayMode oldBehavior;
        InputSettings.BackgroundBehavior oldBackground;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            controller = Object.FindAnyObjectByType<MinigameController>();
            minigame = Object.FindAnyObjectByType<TeaSteepingMinigame>();
            // The test runner begins the default version on Play and would begin it again; stop it so each test picks its own.
            Object.FindAnyObjectByType<MinigameTestRunner>().StopAllCoroutines();
            yield return null;
            Assert.IsTrue(minigame.Ready, "The Chapter 4 version starts ready.");
            talked = new List<string>();
            minigame.OnTalk += talked.Add;
        }

        [TearDown]
        public void Restore()
        {
            if (pad != null)
            {
                InputSystem.RemoveDevice(pad);
                InputSystem.settings.editorInputBehaviorInPlayMode = oldBehavior;
                InputSystem.settings.backgroundBehavior = oldBackground;
            }
        }

        void AddPad()
        {
            oldBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            pad = InputSystem.AddDevice<Gamepad>();
        }

        /// <summary>Plays a level start to finish with this steep time, in one go.</summary>
        void BrewLevel(int level, float steepSeconds)
        {
            Assert.IsTrue(minigame.PlayStep(level, null), $"Level {level} did not start.");
            foreach (TeaCup _ in minigame.Cups.ToList())
            {
                minigame.PourFor(2f);
                minigame.ReleasePour();
            }
            minigame.SteepFor(steepSeconds);
            for (int i = 0; i < minigame.Cups.Count && minigame.StepRunning; i++)
            {
                minigame.Select(i);
                minigame.LiftLeaves();
            }
        }

        [UnityTest]
        public IEnumerator Level1_OneCup_GreatWhenJustRight()
        {
            Assert.IsTrue(GameObject.Find("TeaSteepingHud").activeSelf);
            Assert.IsTrue(minigame.PlayStep(1, null));
            Assert.AreEqual(1, minigame.Cups.Count);
            minigame.PourFor(2f);
            minigame.ReleasePour();
            Assert.AreEqual(CupPhase.Steeping, minigame.Cups[0].Phase);
            minigame.SteepFor(4f);
            minigame.LiftLeaves();
            Assert.AreEqual(CupResult.JustRight, minigame.Cups[0].Result);
            Assert.IsFalse(minigame.StepRunning);
            Assert.AreEqual(StepResult.Great, minigame.LastStepResult);
            Assert.AreEqual(1, minigame.LastStepScore);
            Assert.AreEqual(MinigameState.Active, minigame.State, "More levels to come.");
            yield break;
        }

        [UnityTest]
        public IEnumerator Level1_Weak_FailsTheStep_AndTheLevelCanBeRetried()
        {
            BrewLevel(1, 1f);
            Assert.AreEqual(StepResult.Fail, minigame.LastStepResult);
            Assert.AreEqual(0, minigame.LastStepScore);
            Assert.AreEqual(MinigameState.Active, minigame.State, "A failed cup is never a lost game.");
            BrewLevel(1, 4f);
            Assert.AreEqual(StepResult.Great, minigame.LastStepResult);
            yield break;
        }

        [UnityTest]
        public IEnumerator Level3_TwoCups_SelectSwitchesCup_BothMustBeRight()
        {
            Assert.IsTrue(minigame.PlayStep(3, null));
            Assert.AreEqual(2, minigame.Cups.Count);
            Assert.AreEqual(0, minigame.Selected);

            minigame.PourFor(1f);                       // cup A half full
            minigame.Select(1);
            Assert.AreEqual(1, minigame.Selected);
            minigame.PourFor(2f);                       // cup B full
            Assert.AreEqual(0.5f, minigame.Cups[0].Fill, 1e-4f, "Pouring B left A alone.");
            minigame.ReleasePour();
            Assert.AreEqual(CupPhase.Steeping, minigame.Cups[1].Phase);
            Assert.AreEqual(0, minigame.Selected, "A cup still pouring is chosen automatically.");
            Assert.AreEqual(CupPhase.Pouring, minigame.Cups[0].Phase);

            minigame.PourFor(1f);
            minigame.ReleasePour();
            minigame.SteepFor(4f);
            Assert.AreEqual(4f, minigame.Cups[0].SteepTime, 1e-4f);
            Assert.AreEqual(4f, minigame.Cups[1].SteepTime, 1e-4f, "Both cups steep in real time.");

            minigame.Select(0);
            minigame.LiftLeaves();
            Assert.IsTrue(minigame.StepRunning, "One cup done is not the step done.");
            Assert.AreEqual(1, minigame.Selected, "A judged cup hands the choice to the other.");
            minigame.LiftLeaves();
            Assert.AreEqual(StepResult.Great, minigame.LastStepResult);
            Assert.IsFalse(minigame.StepRunning);
            yield break;
        }

        [UnityTest]
        public IEnumerator Level3_OneWrongCup_FailsTheStep()
        {
            Assert.IsTrue(minigame.PlayStep(3, null));
            for (int i = 0; i < 2; i++)
            {
                minigame.Select(i);
                minigame.PourFor(2f);
                minigame.ReleasePour();
            }
            minigame.SteepFor(3.2f);                    // inside A's 3-5, outside B's 3.4-4.8
            minigame.Select(0);
            minigame.LiftLeaves();
            minigame.Select(1);
            minigame.LiftLeaves();
            Assert.AreEqual(CupResult.TooWeak, minigame.Cups[1].Result);
            Assert.AreEqual(StepResult.Fail, minigame.LastStepResult);
            Assert.IsFalse(minigame.StepRunning);
            yield break;
        }

        [UnityTest]
        public IEnumerator LastLevelWon_FinishesWon_AndTheTableStaysUntilTeardown()
        {
            BrewLevel(1, 4f);
            BrewLevel(2, 4f);
            BrewLevel(3, 4f);
            Assert.AreEqual(MinigameState.Won, minigame.State);
            Assert.IsTrue(controller.LastWon);
            Assert.IsTrue(GameObject.Find("TeaSteepingHud").activeSelf, "The table stays for the talk after the last cup.");
            yield return minigame.Teardown();
            Assert.IsFalse(GameObject.Find("TeaSteepingHud") != null && GameObject.Find("TeaSteepingHud").activeSelf);
        }

        [UnityTest]
        public IEnumerator HeldInteract_FromTheStartingLine_DoesNotPour()
        {
            AddPad();
            // The press that ended the last line is still down when the step starts.
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.West));
            yield return null;
            Assert.IsTrue(minigame.PlayStep(1, null));
            for (int i = 0; i < 20; i++)
                yield return null;
            Assert.AreEqual(0f, minigame.Cups[0].Fill, "A held press must be let go first.");

            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.West));
            for (int i = 0; i < 10; i++)
                yield return null;
            Assert.Greater(minigame.Cups[0].Fill, 0f, "Pressed again, it pours.");
            InputSystem.QueueStateEvent(pad, new GamepadState());
        }

        [UnityTest]
        public IEnumerator Ch4_OverPour_SteadiedOnce_SecondSpills()
        {
            Assert.IsTrue(minigame.PlayStep(3, null));
            minigame.PourFor(3f);
            Assert.IsTrue(minigame.Cups[0].Steadied);
            Assert.AreEqual(CupPhase.Steeping, minigame.Cups[0].Phase);
            CollectionAssert.Contains(talked, "steadied");
            Assert.IsTrue(minigame.StepRunning);

            minigame.Select(1);
            minigame.PourFor(3f);
            Assert.AreEqual(CupResult.Spilled, minigame.Cups[1].Result, "The hoof only steadies once.");
            CollectionAssert.Contains(talked, "L3_spilled");
            Assert.AreEqual(StepResult.Fail, minigame.LastStepResult);
            Assert.IsFalse(minigame.StepRunning);
            Assert.IsTrue(minigame.StepVariables().Any(v => v.name == "$tea_verdict" && (string)v.value == "spilled"));
            yield break;
        }

        [UnityTest]
        public IEnumerator Ch5_NoHoof_Visible()
        {
            BrewLevel(1, 4f);
            BrewLevel(2, 4f);
            BrewLevel(3, 4f);
            Assert.AreEqual(MinigameState.Won, minigame.State);
            yield return minigame.Teardown();

            var hands = Object.FindAnyObjectByType<TeaHands>();
            controller.BeginStepped("tea_alone");
            Assert.IsTrue(minigame.Ready);
            Assert.IsTrue(minigame.PlayStep(1, null));
            yield return null;
            Assert.IsFalse(hands.HoofVisible, "Nobody to hold a hand out.");
            Assert.IsTrue(hands.PawsVisible);
            minigame.PourFor(3f);
            Assert.AreEqual(CupResult.Spilled, minigame.Cups[0].Result, "Nobody to steady it.");
            Assert.IsFalse(talked.Contains("steadied"));
            CollectionAssert.Contains(talked, "L1_spilled");
            yield return null;
            Assert.IsFalse(hands.HoofVisible);
        }

        [UnityTest]
        public IEnumerator Ch4_Hoof_SlidesInAtLevelStart()
        {
            var hands = Object.FindAnyObjectByType<TeaHands>();
            Assert.IsTrue(minigame.PlayStep(1, null));
            yield return null;
            Assert.IsTrue(hands.HoofVisible);
            Assert.IsTrue(hands.PawsVisible);
        }

        [UnityTest]
        public IEnumerator Talk_LevelPrefixedEvents_Raised()
        {
            Assert.IsTrue(minigame.PlayStep(2, null));
            minigame.PourFor(0.5f);
            minigame.PourFor(1.5f);
            minigame.ReleasePour();
            minigame.SteepFor(4f);
            minigame.LiftLeaves();
            CollectionAssert.AreEqual(new[] { "L2_pouring", "L2_steeping", "L2_good" }, talked);

            talked.Clear();
            BrewLevel(1, 1f);
            CollectionAssert.AreEqual(new[] { "L1_pouring", "L1_steeping", "L1_weak" }, talked);

            talked.Clear();
            BrewLevel(1, 7f);
            CollectionAssert.AreEqual(new[] { "L1_pouring", "L1_steeping", "L1_strong" }, talked);
            yield break;
        }

        [UnityTest]
        public IEnumerator Idle_RaisedOncePerThreeSecondStretch()
        {
            Assert.IsTrue(minigame.PlayStep(1, null));
            minigame.TickIdle(2.9f);
            Assert.IsFalse(talked.Contains("idle"));
            minigame.TickIdle(0.2f);
            Assert.AreEqual(1, talked.Count(e => e == "idle"));
            minigame.TickIdle(0.5f);
            minigame.TickIdle(0.5f);
            Assert.AreEqual(1, talked.Count(e => e == "idle"), "Not every frame.");

            minigame.PourFor(0.1f);                     // input restarts the count
            minigame.TickIdle(2.9f);
            Assert.AreEqual(1, talked.Count(e => e == "idle"));
            minigame.TickIdle(0.2f);
            Assert.AreEqual(2, talked.Count(e => e == "idle"));
            yield break;
        }

        [UnityTest]
        public IEnumerator ACupLeftAlone_IsJudgedTooStrong_AndTheHudSaysSo()
        {
            Assert.IsTrue(minigame.PlayStep(1, null));
            minigame.PourFor(2f);
            minigame.ReleasePour();
            minigame.SteepFor(9f);
            Assert.AreEqual(CupResult.TooStrong, minigame.Cups[0].Result);
            Assert.AreEqual(StepResult.Fail, minigame.LastStepResult);
            yield return null;
            TMP_Text result = GameObject.Find("TeaSteepingHud/Result").GetComponent<TMP_Text>();
            Assert.AreEqual("Too strong", result.text);
        }

        [UnityTest]
        public IEnumerator HoldingNothing_PoursNothing()
        {
            Assert.IsTrue(minigame.PlayStep(1, null));
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(0f, minigame.Cups[0].Fill);
            Assert.AreEqual(CupPhase.Pouring, minigame.Cups[0].Phase);
        }
    }
}
