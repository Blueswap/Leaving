using System.Collections;
using System.Collections.Generic;
using Leaving.Minigames;
using Leaving.Minigames.StoneSkipping;
using Leaving.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>The minigame built in memory with open water, so scores are exact.</summary>
    public class StoneSkippingTests
    {
        const string InputPath = "Assets/_Game/Input/LeavingInput.inputactions";

        GameObject root;
        StoneSkippingMinigame minigame;
        StoneSkippingConfig config;
        PlayerMovement player;
        LineRenderer aimLine;
        GameObject stage;
        GameObject[] layoutRoots;
        List<string> talk;

        [UnitySetUp]
        public IEnumerator Build()
        {
            root = new GameObject("StoneTest");
            root.SetActive(false);
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.SetParent(root.transform);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(40f, 1f, 4f);

            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(root.transform);
            playerObject.transform.position = new Vector3(-6f, 0f, 0f);
            player = playerObject.AddComponent<PlayerMovement>();
            SetField(player, "actions", input);

            var throwSpot = new GameObject("ThrowSpot").transform;
            throwSpot.SetParent(root.transform);
            throwSpot.position = Vector3.zero;
            var demoSpot = new GameObject("DemoSpot").transform;
            demoSpot.SetParent(root.transform);
            demoSpot.position = new Vector3(1.4f, 0f, 0f);

            var stone = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            stone.SetParent(root.transform);
            var flight = root.AddComponent<StoneFlight>();
            SetField(flight, "stone", stone);
            SetField(flight, "waterY", -0.05f);
            SetField(flight, "flightZ", 4.5f);
            aimLine = new GameObject("AimLine").AddComponent<LineRenderer>();
            aimLine.transform.SetParent(root.transform);
            aimLine.positionCount = 2;

            stage = new GameObject("Stage");
            stage.transform.SetParent(root.transform);
            stage.transform.position = new Vector3(0f, -1000f, 0f);

            // One obstacle group per setup, as the scene builder makes them.
            layoutRoots = new GameObject[3];
            for (int i = 0; i < 3; i++)
            {
                layoutRoots[i] = new GameObject($"Layout{i + 1}");
                layoutRoots[i].transform.SetParent(root.transform);
            }

            minigame = root.AddComponent<StoneSkippingMinigame>();
            SetField(minigame, "actions", input);
            SetField(minigame, "player", player);
            SetField(minigame, "throwSpot", throwSpot);
            SetField(minigame, "demoSpot", demoSpot);
            SetField(minigame, "flight", flight);
            SetField(minigame, "aimLine", aimLine);
            SetField(minigame, "stage", stage);
            var serializedGame = new SerializedObject(minigame);
            SerializedProperty layouts = serializedGame.FindProperty("layouts");
            layouts.arraySize = 3;
            for (int i = 0; i < 3; i++)
                layouts.GetArrayElementAtIndex(i).FindPropertyRelative("root").objectReferenceValue = layoutRoots[i];
            serializedGame.ApplyModifiedPropertiesWithoutUndo();

            // Open water in all three setups and no demonstration, so scores are exact; tests turn the rest on.
            config = StoneSkippingConfig.CreateChapter2();
            config.companionDemo = false;
            config.throws = new List<ThrowSetup> { new ThrowSetup(), new ThrowSetup(), new ThrowSetup() };
            talk = new List<string>();
            minigame.OnTalk += eventName => talk.Add(eventName);
            root.SetActive(true);
            yield return null;
            Time.timeScale = 8f;
        }

        [TearDown]
        public void Destroy()
        {
            Time.timeScale = 1f;
            ReleaseKeyboard();
            Object.Destroy(root);
            Object.DestroyImmediate(config);
        }

        IEnumerator BeginAndWaitReady()
        {
            minigame.ApplyConfig(config);
            minigame.Begin();
            yield return WaitUntil(() => minigame.Ready, 10f, "The minigame never became ready.");
        }

        IEnumerator StartStep(int index, string choice = null)
        {
            if (!minigame.Ready)
                yield return BeginAndWaitReady();
            Assert.IsTrue(minigame.PlayStep(index, choice), $"Step {index} was refused.");
            yield return WaitUntil(() => minigame.Aiming, 10f, "Aiming never started.");
        }

        IEnumerator ThrowAndWait(float power, float angle = 15f)
        {
            minigame.Throw(power, angle);
            Assert.IsFalse(minigame.Aiming, "A throw ends aiming until the stone lands.");
            yield return WaitUntil(() => !minigame.StepRunning, 10f, "The throw never finished.");
        }

        IEnumerator PlayStep(int index, float power)
        {
            yield return StartStep(index);
            yield return ThrowAndWait(power);
        }

        [UnityTest]
        public IEnumerator Begin_PlacesThePlayer_AndIsReadyOnlyOnceSetupIsDone()
        {
            minigame.ApplyConfig(config);
            minigame.Begin();
            Assert.IsFalse(minigame.Ready, "Not ready before the stage is set.");
            Assert.IsTrue(minigame.Stepped);
            yield return WaitUntil(() => minigame.Ready, 10f, "Never ready.");
            Assert.AreEqual(0f, player.transform.position.x, 0.01f, "The player stands at the throw spot.");
            Assert.AreEqual(1, player.Facing);
            Assert.IsTrue(stage.activeSelf);
            Assert.IsFalse(minigame.PlayerCanMove);
            Assert.IsFalse(minigame.Aiming, "Aiming waits for a step.");
        }

        [UnityTest]
        public IEnumerator FirstStep_PlaysTheDemoFirst_AndTheDemoDoesNotScore()
        {
            config.companionDemo = true;
            yield return BeginAndWaitReady();
            Assert.IsFalse(minigame.DemoDone, "The demonstration belongs to step 1, not to setup.");
            Assert.IsTrue(minigame.PlayStep(1, null));
            yield return WaitUntil(() => minigame.Aiming, 10f, "Aiming never started.");
            Assert.IsTrue(minigame.DemoDone);
            Assert.AreEqual(0, minigame.TotalSkips);
            yield return ThrowAndWait(0.43f);
            yield return StartStep(2);
            Assert.AreEqual(3, minigame.TotalSkips);
        }

        [UnityTest]
        public IEnumerator FirstStep_WhenTheyKnowHow_SkipsTheDemo()
        {
            config.companionDemo = true;
            yield return StartStep(1, "known");
            Assert.IsFalse(minigame.DemoDone, "No demonstration for someone who said they know how.");
        }

        [UnityTest]
        public IEnumerator AimLine_StartsWhereTheStoneLeaves()
        {
            yield return StartStep(1);
            yield return null;
            Assert.IsTrue(aimLine.enabled, "The aim line shows while aiming.");
            Vector3 start = aimLine.GetPosition(0);
            Assert.AreEqual(0f, start.x, 1e-3f);
            Assert.AreEqual(-0.05f + config.launchHeight, start.y, 1e-3f, "From the hand height above the water.");
            Assert.AreEqual(4.5f, start.z, 1e-3f, "On the line the stone flies along.");
        }

        [UnityTest]
        public IEnumerator EachStep_ShowsItsOwnSetup()
        {
            yield return BeginAndWaitReady();
            Assert.IsFalse(layoutRoots[0].activeSelf || layoutRoots[1].activeSelf || layoutRoots[2].activeSelf, "No setup before a step.");
            for (int step = 1; step <= 3; step++)
            {
                yield return StartStep(step);
                for (int i = 0; i < 3; i++)
                    Assert.AreEqual(i == step - 1, layoutRoots[i].activeSelf, $"During step {step}, setup {i + 1}.");
                yield return ThrowAndWait(0.1f);
            }
        }

        [UnityTest]
        public IEnumerator StepResult_GreatOkFail_BySkips()
        {
            yield return PlayStep(1, 0.6f); // round(4.2) = 4
            Assert.AreEqual(StepResult.Great, minigame.LastStepResult);
            Assert.AreEqual(4, minigame.LastStepScore);
            yield return PlayStep(2, 0.43f); // 3
            Assert.AreEqual(StepResult.Ok, minigame.LastStepResult);
            Assert.AreEqual(3, minigame.LastStepScore);

            minigame.ApplyConfig(config);
            yield return PlayStep(3, 0f);
            Assert.AreEqual(StepResult.Fail, minigame.LastStepResult);
            Assert.AreEqual(0, minigame.LastStepScore);
        }

        [UnityTest]
        public IEnumerator AfterThirdStep_FinishesWithJudge_SumWins()
        {
            yield return PlayStep(1, 0.43f); // 3
            yield return PlayStep(2, 0.29f); // 2
            Assert.AreEqual(MinigameState.Active, minigame.State, "Not over until the third throw.");
            yield return PlayStep(3, 0.29f); // 2
            Assert.AreEqual(7, minigame.TotalSkips);
            Assert.AreEqual(MinigameState.Won, minigame.State);
        }

        [UnityTest]
        public IEnumerator AfterThirdStep_FinishesWithJudge_ShortOfTheTargetLoses()
        {
            yield return PlayStep(1, 0.29f);
            yield return PlayStep(2, 0.29f);
            yield return PlayStep(3, 0.29f);
            Assert.AreEqual(6, minigame.TotalSkips);
            Assert.AreEqual(MinigameState.Lost, minigame.State);
        }

        [UnityTest]
        public IEnumerator AfterThirdStep_OneGreatThrowWins()
        {
            yield return PlayStep(1, 0.6f);
            yield return PlayStep(2, 0f);
            yield return PlayStep(3, 0f);
            Assert.AreEqual(MinigameState.Won, minigame.State);
        }

        [UnityTest]
        public IEnumerator ZeroPowerThrow_CompletesTheStep_AndContinues()
        {
            yield return PlayStep(1, 0f);
            Assert.AreEqual(MinigameState.Active, minigame.State);
            Assert.AreEqual(0, minigame.TotalSkips);
            Assert.IsFalse(minigame.Aiming);
        }

        [UnityTest]
        public IEnumerator SecondBegin_AfterALoss_StartsFresh_EvenWithoutTeardown()
        {
            yield return PlayStep(1, 0.1f);
            yield return PlayStep(2, 0.1f);
            yield return PlayStep(3, 0.1f);
            Assume.That(minigame.State, Is.EqualTo(MinigameState.Lost));
            Vector3 stageSpot = player.transform.position;

            minigame.ApplyConfig(config);
            minigame.Begin();
            Assert.AreEqual(MinigameState.Active, minigame.State);
            yield return WaitUntil(() => minigame.Ready, 5f, "Not ready on the retry.");
            Assert.AreEqual(0, minigame.TotalSkips);
            Assert.AreEqual(stageSpot, player.transform.position, "Still on the stage; nothing was re-teleported from it.");
            yield return PlayStep(1, 0.6f);
            Assert.AreEqual(4, minigame.TotalSkips);

            // Teardown after the retry still brings the player back to where they stood before the first Begin.
            yield return minigame.Teardown();
            Assert.AreEqual(-6f, player.transform.position.x, 0.01f);
        }

        [UnityTest]
        public IEnumerator Teardown_HidesTheStage_AndPutsThePlayerBack()
        {
            yield return PlayStep(1, 0.6f);
            Assert.IsTrue(stage.activeSelf);
            yield return minigame.Teardown();
            Assert.IsFalse(stage.activeSelf);
            Assert.AreEqual(-6f, player.transform.position.x, 0.01f);
            Assert.IsFalse(minigame.Ready);
        }

        [UnityTest]
        public IEnumerator Talk_FlyingAndLanded_Raised()
        {
            yield return StartStep(1);
            Assert.Contains("aiming", talk);
            minigame.Throw(0.43f, 15f);
            Assert.Contains("flying", talk);
            yield return WaitUntil(() => !minigame.StepRunning, 10f, "The throw never finished.");
            Assert.Contains("landed", talk);
            Assert.IsFalse(talk.Contains("stopped"));
        }

        [UnityTest]
        public IEnumerator Talk_Stopped_RaisedWhenAnObstacleStopsTheStone()
        {
            config.throws[0] = new ThrowSetup(Obstacle.Rock(5.22f, 0.4f));
            yield return StartStep(1);
            minigame.Throw(0.7f, 15f);
            yield return WaitUntil(() => !minigame.StepRunning, 10f, "The throw never finished.");
            Assert.Contains("stopped", talk);
            Assert.IsFalse(talk.Contains("landed"));
            Assert.AreEqual(1, minigame.LastStepScore);
        }

        [UnityTest]
        public IEnumerator ThrowWhileNotAiming_IsIgnored()
        {
            yield return StartStep(1);
            minigame.Throw(0.43f, 15f);
            minigame.Throw(0.9f, 15f);
            yield return WaitUntil(() => !minigame.StepRunning, 10f, "The throw never finished.");
            Assert.AreEqual(3, minigame.TotalSkips, "The second call during the flight did nothing.");
            minigame.Throw(0.9f, 15f);
            Assert.AreEqual(3, minigame.TotalSkips, "A throw between steps does nothing.");
        }

        [UnityTest]
        public IEnumerator StepIndexOutOfRange_FailsWithoutHanging()
        {
            yield return BeginAndWaitReady();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("step 4"));
            Assert.IsTrue(minigame.PlayStep(4, null));
            Assert.IsFalse(minigame.StepRunning);
            Assert.AreEqual(StepResult.Fail, minigame.LastStepResult);
        }

        // ---------------------------------------------------------------- a press held from before

        Keyboard keyboard;

        void ReleaseKeyboard()
        {
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            keyboard = null;
        }

        [UnityTest]
        public IEnumerator HeldInteract_FromTheStartingLine_DoesNotThrow()
        {
            // The press that advanced the line before the step is still down when aiming starts.
            keyboard = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return BeginAndWaitReady();
            Assume.That(minigame.PlayStep(1, null));
            yield return WaitUntil(() => minigame.Aiming, 10f, "Aiming never started.");
            yield return new WaitForSecondsRealtime(0.3f);
            Assume.That(Keyboard.current != null && Keyboard.current.eKey.isPressed, "The test keyboard did not take the press.");
            Assert.IsTrue(minigame.Aiming, "Holding from before aiming must not start charging or throw.");
            Assert.IsFalse(minigame.Charging);

            // Letting go arms the throw; a fresh press and release then throws.
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.IsTrue(minigame.Aiming, "Releasing the old press does not throw either.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return WaitUntil(() => minigame.Charging, 3f, "A fresh press did not start charging.");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return WaitUntil(() => !minigame.Aiming, 3f, "Releasing did not throw.");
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
