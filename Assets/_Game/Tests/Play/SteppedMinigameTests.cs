using System.Collections;
using System.Text.RegularExpressions;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Yarn.Unity;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>A stepped minigame: ready after one frame, won on its third step.</summary>
    public class FakeSteppedMinigame : MinigameBase<FakeConfig>
    {
        public bool TornDown { get; private set; }
        public int Steps { get; private set; }
        /// <summary>When set, a step stays open until ReleaseStep.</summary>
        public bool HoldSteps;
        public void ReleaseStep() => CompleteStep(StepResult.Great, 3);
        public override bool Stepped => true;
        public void LoseNow() => Finish(false);

        protected override void OnBegin()
        {
            Steps = 0;
            TornDown = false;
            StartCoroutine(Setup());
        }

        IEnumerator Setup()
        {
            yield return null;
            Ready = true;
        }

        protected override void OnStep(int index, string choice)
        {
            Steps++;
            if (HoldSteps)
                return;
            CompleteStep(choice == "good" ? StepResult.Great : StepResult.Fail, choice == "good" ? 3 : 0);
            if (Steps >= 3)
                Finish(true);
        }

        public override IEnumerator Teardown()
        {
            yield return null;
            TornDown = true;
        }
    }

    public class SteppedMinigameTests
    {
        GameObject root;
        MinigameController controller;
        FakeSteppedMinigame game;
        FakeMinigame plain;
        FakeConfig config;

        [UnitySetUp]
        public IEnumerator Build()
        {
            root = new GameObject("SteppedTest");
            root.SetActive(false);
            var chapter = root.AddComponent<ChapterState>();
            game = new GameObject("Game").AddComponent<FakeSteppedMinigame>();
            game.transform.SetParent(root.transform);
            config = ScriptableObject.CreateInstance<FakeConfig>();
            controller = root.AddComponent<MinigameController>();
            SetField(controller, "minigame", game);
            SetField(controller, "config", config);
            SetField(controller, "chapter", chapter);
            var serialized = new UnityEditor.SerializedObject(controller);
            UnityEditor.SerializedProperty named = serialized.FindProperty("named");
            plain = new GameObject("Plain").AddComponent<FakeMinigame>();
            plain.transform.SetParent(root.transform);
            named.arraySize = 2;
            UnityEditor.SerializedProperty entry = named.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("id").stringValue = "game";
            entry.FindPropertyRelative("minigame").objectReferenceValue = game;
            entry.FindPropertyRelative("config").objectReferenceValue = config;
            entry = named.GetArrayElementAtIndex(1);
            entry.FindPropertyRelative("id").stringValue = "plain";
            entry.FindPropertyRelative("minigame").objectReferenceValue = plain;
            entry.FindPropertyRelative("config").objectReferenceValue = config;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(true);
            yield return null;
        }

        [TearDown]
        public void Destroy()
        {
            Object.Destroy(root);
            Object.Destroy(config);
        }

        [UnityTest]
        public IEnumerator StepRunsOnlyWhenReady_AndReportsResult()
        {
            controller.BeginStepped(null);
            game.PlayStep(0, "good");
            Assert.AreEqual(0, game.Steps, "A step before Ready does nothing.");
            Assert.IsFalse(game.StepRunning);

            yield return null;
            Assert.IsTrue(game.Ready);
            game.PlayStep(0, "good");
            Assert.AreEqual(StepResult.Great, game.LastStepResult);
            Assert.AreEqual(3, game.LastStepScore);
            Assert.IsFalse(game.StepRunning);
        }

        [UnityTest]
        public IEnumerator ThirdStep_FinishesWon_ButTeardownWaitsForEndMinigame()
        {
            controller.BeginStepped(null);
            yield return null;
            for (int i = 0; i < 3; i++)
                game.PlayStep(i, "good");

            Assert.AreEqual(MinigameState.Won, game.State);
            Assert.IsFalse(game.TornDown);
            yield return game.Teardown();
            Assert.IsTrue(game.TornDown);
        }

        [UnityTest]
        public IEnumerator BeginStepped_AfterLoss_StartsFresh()
        {
            controller.BeginStepped(null);
            yield return null;
            game.PlayStep(0, "good");
            game.LoseNow();
            Assert.AreEqual(MinigameState.Lost, game.State);

            controller.BeginStepped(null);
            Assert.AreEqual(MinigameState.Active, game.State);
            Assert.AreEqual(0, game.Steps);
            Assert.IsFalse(game.Ready, "Setup runs again.");
        }

        [UnityTest]
        public IEnumerator BeginStepped_WhileActive_DoesNotRestart()
        {
            controller.BeginStepped(null);
            yield return null;
            game.PlayStep(0, "good");
            controller.BeginStepped(null);
            Assert.AreEqual(1, game.Steps);
            Assert.IsTrue(game.Ready);
        }

        [Test]
        public void Find_NullOrEmptyGivesDefault_UnknownGivesNull()
        {
            Assert.AreSame(game, controller.Find(null));
            Assert.AreSame(game, controller.Find(""));
            Assert.IsNull(controller.Find("nope"));
        }

        [Test]
        public void StepResultName_UsesYarnWords()
        {
            Assert.AreEqual("great", StepResults.StepResultName(StepResult.Great));
            Assert.AreEqual("ok", StepResults.StepResultName(StepResult.Ok));
            Assert.AreEqual("fail", StepResults.StepResultName(StepResult.Fail));
        }

        // A bridge and runner built in memory, running a tiny compiled node.
        DialogueRunner BuildRunner(string yarnSource, out DialogueBridge bridge)
        {
            var job = Yarn.Compiler.CompilationJob.CreateFromString("test.yarn", yarnSource);
            Yarn.Compiler.CompilationResult result = Yarn.Compiler.Compiler.Compile(job);
            Assert.IsFalse(System.Linq.Enumerable.Any(result.Diagnostics, d => d.Severity == Yarn.Compiler.Diagnostic.DiagnosticSeverity.Error), "Test yarn did not compile.");

            var project = ScriptableObject.CreateInstance<YarnProject>();
            using (var stream = new System.IO.MemoryStream())
            {
                using (var output = new Google.Protobuf.CodedOutputStream(stream))
                {
                    result.Program.WriteTo(output);
                    output.Flush();
                }
                project.compiledYarnProgram = stream.ToArray();
            }
            project.baseLocalization = ScriptableObject.CreateInstance<Localization>();

            var host = new GameObject("BridgeHost");
            host.SetActive(false);
            var runner = host.AddComponent<DialogueRunner>();
            SetField(runner, "yarnProject", project);
            var playerObject = new GameObject("Player");
            playerObject.SetActive(false);
            playerObject.transform.SetParent(root.transform);
            var player = playerObject.AddComponent<PlayerMovement>();
            SetField(player, "actions", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/_Game/Input/LeavingInput.inputactions"));
            playerObject.SetActive(true);
            bridge = host.AddComponent<DialogueBridge>();
            SetField(bridge, "runner", runner);
            SetField(bridge, "player", player);
            SetField(bridge, "minigames", controller);
            SetField(bridge, "chapter", root.GetComponent<ChapterState>());
            host.SetActive(true);
            return runner;
        }

        const string StepNode = @"title: T
---
<<declare $step_result = """">>
<<declare $step_score = 0>>
<<declare $minigame_over = false>>
<<declare $minigame_won = false>>
<<minigame_step game 0 good>>
===";

        [UnityTest]
        public IEnumerator Bridge_MinigameStep_SetsYarnVariables()
        {
            DialogueRunner runner = BuildRunner(StepNode, out DialogueBridge bridge);
            runner.StartDialogue("T").Forget();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (runner.IsDialogueRunning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(runner.IsDialogueRunning, "The node did not finish.");

            Assert.IsTrue(runner.VariableStorage.TryGetValue("$step_result", out string result));
            Assert.AreEqual("great", result);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$step_score", out float score));
            Assert.AreEqual(3f, score);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$minigame_over", out bool over));
            Assert.IsFalse(over);
            Object.Destroy(bridge.gameObject);
        }

        [UnityTest]
        public IEnumerator Bridge_MinigameStep_SceneUnloaded_ReturnsQuietly()
        {
            game.HoldSteps = true;
            DialogueRunner runner = BuildRunner(StepNode, out DialogueBridge bridge);
            runner.StartDialogue("T").Forget();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!game.StepRunning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(game.StepRunning, "The step command never reached the minigame.");
            Assert.IsTrue(runner.IsDialogueRunning, "The conversation must still be waiting on the step.");

            Object.Destroy(bridge.gameObject);
            Object.Destroy(root);
            for (int i = 0; i < 5; i++)
                yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        const string RejectedNode = @"title: T
---
<<declare $step_result = """">>
<<declare $step_score = 0>>
<<declare $minigame_over = false>>
<<declare $minigame_won = false>>
<<minigame_step game 0 good>>
<<minigame_step plain 0>>
===";

        [UnityTest]
        public IEnumerator Bridge_RejectedStep_ReportsFail_NotThePreviousResult()
        {
            DialogueRunner runner = BuildRunner(RejectedNode, out DialogueBridge bridge);
            LogAssert.Expect(LogType.Error, new Regex("rejected"));
            runner.StartDialogue("T").Forget();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (runner.IsDialogueRunning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(runner.IsDialogueRunning, "The node did not finish.");

            Assert.IsTrue(runner.VariableStorage.TryGetValue("$step_result", out string result));
            Assert.AreEqual("fail", result);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$step_score", out float score));
            Assert.AreEqual(0f, score);
            Object.Destroy(bridge.gameObject);
        }

        [UnityTest]
        public IEnumerator Begin_ClearsThePreviousStepResult()
        {
            controller.BeginStepped(null);
            yield return null;
            game.PlayStep(0, "good");
            Assert.AreEqual(3, game.LastStepScore);
            game.LoseNow();
            controller.BeginStepped(null);
            Assert.AreEqual(0, game.LastStepScore);
            Assert.AreEqual(StepResult.Fail, game.LastStepResult);
        }
    }
}
