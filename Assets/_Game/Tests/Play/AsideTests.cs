using System.Collections;
using System.Threading;
using Leaving.Dialogue;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Yarn.Unity;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>A presenter that notes the options it was given and then waits, like a menu waiting for a choice.</summary>
    public class RecordingOptionsPresenter : DialoguePresenterBase
    {
        public int OptionSets;
        public bool Choose;
        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token) => YarnTask.CompletedTask;
        public override async YarnTask<DialogueOption> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken token)
        {
            OptionSets++;
            await YarnTask.WaitUntil(() => Choose, token.NextContentToken);
            return Choose ? dialogueOptions[0] : null;
        }
        public override YarnTask OnDialogueStartedAsync() => YarnTask.CompletedTask;
        public override YarnTask OnDialogueCompleteAsync() => YarnTask.CompletedTask;
    }

    public class AsideTests
    {
        const string Source = @"title: Test_Chatter
tags: aside
---
Someone: On your left!
===
title: Test_Dropped
tags: aside
---
Someone: This chatter must never be heard.
===
title: Test_Must
tags: aside must
---
Someone: Mind the step.
===
title: Test_End
---
<<end_minigame>>
===
title: Fake_hi
tags: aside
---
Someone: Hi from the default game.
===
title: Fake_long
tags: aside
---
Someone: This is a very long aside that would take a good while to read aloud, far longer than any test waits for it.
===
title: Fake_must
tags: aside must
---
Someone: Mind the step.
===
title: Alt_hi
tags: aside
---
Someone: Hi from the named game.
===
title: Test_Plain
---
Someone: Not an aside, still a node.
===
title: Test_Wait
---
Someone: Before.
<<wait_asides>>
Someone: After.
===
title: Test_Main
---
Someone: Choose.
-> One
-> Two
===";

        GameObject host;
        DialogueRunner mainRunner;
        DialogueRunner asideRunner;
        AsideChannel channel;
        RecordingOptionsPresenter options;
        InMemoryVariableStorage storage;

        internal static YarnProject Compile()
        {
            var job = Yarn.Compiler.CompilationJob.CreateFromString("aside.yarn", Source);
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
            foreach (var pair in result.StringTable)
                project.baseLocalization.AddLocalizedString(pair.Key, pair.Value.text);
            return project;
        }

        [SetUp]
        public void Build()
        {
            YarnProject project = Compile();
            host = new GameObject("AsideHost");
            host.SetActive(false);
            storage = host.AddComponent<InMemoryVariableStorage>();

            var mainObject = new GameObject("Main");
            mainObject.transform.SetParent(host.transform);
            mainObject.SetActive(false);
            mainRunner = mainObject.AddComponent<DialogueRunner>();
            options = mainObject.AddComponent<RecordingOptionsPresenter>();
            SetField(mainRunner, "yarnProject", project);
            SetField(mainRunner, "variableStorage", storage);
            SetField(mainRunner, "dialoguePresenters", new Object[] { options });
            mainObject.SetActive(true);

            var asideObject = new GameObject("Aside");
            asideObject.transform.SetParent(host.transform);
            asideObject.SetActive(false);
            asideRunner = asideObject.AddComponent<DialogueRunner>();
            var presenter = asideObject.AddComponent<AsidePresenter>();
            SetField(asideRunner, "yarnProject", project);
            SetField(asideRunner, "variableStorage", storage);
            SetField(asideRunner, "dialoguePresenters", new Object[] { presenter });
            channel = asideObject.AddComponent<AsideChannel>();
            SetField(channel, "runner", asideRunner);
            asideObject.SetActive(true);
            host.SetActive(true);
        }

        [TearDown]
        public void Destroy() => Object.Destroy(host);

        [Test]
        public void SecondsFor_IsAtLeastOnePointSix_AndGrowsWithLength()
        {
            Assert.AreEqual(1.6f, AsidePresenter.SecondsFor("Hi"));
            Assert.AreEqual(0.06f * 100, AsidePresenter.SecondsFor(new string('x', 100)), 0.001f);
        }

        [UnityTest]
        public IEnumerator Say_MissingNode_IsSilent()
        {
            channel.Say("Test_Nope");
            yield return null;
            Assert.IsFalse(channel.IsPlaying);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator Say_Chatter_WhilePlaying_IsDropped_AndMustPlaysOnce_WithOptionsOpen()
        {
            var started = new System.Collections.Generic.List<string>();
            asideRunner.onNodeStart.AddListener(started.Add);

            // The main conversation's options are open the whole time.
            mainRunner.StartDialogue("Test_Main").Forget();
            float deadline = Time.realtimeSinceStartup + 10f;
            while (options.OptionSets == 0 && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(1, options.OptionSets, "The options never opened.");

            channel.Say("Test_Chatter");
            channel.Say("Test_Dropped");
            channel.Say("Test_Must");
            channel.Say("Test_Dropped");
            Assert.AreEqual(1, channel.QueuedCount, "Only the must queues.");

            while ((channel.IsPlaying || channel.QueuedCount > 0) && Time.realtimeSinceStartup < deadline)
            {
                Assert.AreEqual(1, options.OptionSets, "Options must stay open while asides play.");
                Assert.IsTrue(mainRunner.IsDialogueRunning, "The main conversation must not be disturbed.");
                yield return null;
            }
            Assert.IsFalse(channel.IsPlaying, "The asides never finished.");
            CollectionAssert.AreEqual(new[] { "Test_Chatter", "Test_Must" }, started,
                "Chatter said while playing is dropped; the must plays exactly once.");
            options.Choose = true;
            for (int i = 0; i < 5; i++)
                yield return null;
        }

        [UnityTest]
        public IEnumerator Say_Must_WhilePlaying_Queues_AndPlaysNext()
        {
            channel.Say("Test_Chatter");
            channel.Say("Test_Must");
            Assert.AreEqual(1, channel.QueuedCount);

            float deadline = Time.realtimeSinceStartup + 8f;
            while (channel.QueuedCount > 0 && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(0, channel.QueuedCount, "The queued aside never started.");
            Assert.IsTrue(channel.IsPlaying, "The queued aside should now be playing.");

            while (channel.IsPlaying && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(channel.IsPlaying);
        }

        [UnityTest]
        public IEnumerator Line_AutoAdvances_AfterSecondsFor()
        {
            float start = Time.realtimeSinceStartup;
            channel.Say("Test_Chatter");
            Assert.IsTrue(channel.IsPlaying);
            float deadline = start + 8f;
            while (channel.IsPlaying && Time.realtimeSinceStartup < deadline)
                yield return null;
            float took = Time.realtimeSinceStartup - start;
            Assert.IsFalse(channel.IsPlaying, "The aside never ended on its own.");
            Assert.GreaterOrEqual(took, AsidePresenter.SecondsFor("On your left!") - 0.1f);
            Assert.Less(took, 4f);
        }

        [UnityTest]
        public IEnumerator Clear_InTheFrameBeforeAQueuedAsideStarts_CancelsIt()
        {
            var started = new System.Collections.Generic.List<string>();
            asideRunner.onNodeStart.AddListener(started.Add);
            // Added after the channel's own listener, so it runs in the frame the queued aside is waiting to start.
            asideRunner.onDialogueComplete.AddListener(channel.Clear);

            channel.Say("Test_Chatter");
            channel.Say("Test_Must");
            float deadline = Time.realtimeSinceStartup + 8f;
            while (channel.IsPlaying && Time.realtimeSinceStartup < deadline)
                yield return null;
            for (int i = 0; i < 5; i++)
                yield return null;

            Assert.IsFalse(channel.IsPlaying);
            Assert.AreEqual(0, channel.QueuedCount);
            CollectionAssert.AreEqual(new[] { "Test_Chatter" }, started, "A cleared aside must not speak.");

            // The channel is usable again afterwards.
            asideRunner.onDialogueComplete.RemoveListener(channel.Clear);
            channel.Say("Test_Chatter");
            Assert.IsTrue(channel.IsPlaying);
        }

        [UnityTest]
        public IEnumerator Clear_StopsThePlayingAside()
        {
            channel.Say("Test_Chatter");
            yield return null;
            channel.Clear();
            float deadline = Time.realtimeSinceStartup + 3f;
            while (channel.IsPlaying && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(channel.IsPlaying);
        }

        [UnityTest]
        public IEnumerator Aside_DoesNotBlockMainRunner()
        {
            channel.Say("Test_Chatter");
            mainRunner.StartDialogue("Test_Main").Forget();
            float deadline = Time.realtimeSinceStartup + 1.2f;
            while (options.OptionSets == 0 && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(channel.IsPlaying, "The aside should still be playing.");
            Assert.AreEqual(1, options.OptionSets, "The main runner's options never appeared while the aside played.");

            // Finish the conversation before the host is destroyed, so no option task outlives it.
            options.Choose = true;
            for (int i = 0; i < 5; i++)
                yield return null;
        }

        // <<wait_asides>> through a real bridge on the test's runners.
        Leaving.Dialogue.DialogueBridge BuildBridge(out UnityEngine.GameObject extra)
        {
            extra = new GameObject("BridgeParts");
            extra.transform.SetParent(host.transform);
            extra.SetActive(false);
            var chapter = extra.AddComponent<Leaving.Core.ChapterState>();
            var controller = extra.AddComponent<Leaving.Minigames.MinigameController>();
            var playerObject = new GameObject("Player");
            playerObject.SetActive(false);
            playerObject.transform.SetParent(extra.transform);
            var player = playerObject.AddComponent<Leaving.Player.PlayerMovement>();
            SetField(player, "actions", UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/_Game/Input/LeavingInput.inputactions"));
            playerObject.SetActive(true);
            var bridge = extra.AddComponent<Leaving.Dialogue.DialogueBridge>();
            SetField(bridge, "runner", mainRunner);
            SetField(bridge, "player", player);
            SetField(bridge, "minigames", controller);
            SetField(bridge, "chapter", chapter);
            SetField(bridge, "asides", channel);
            extra.SetActive(true);
            return bridge;
        }

        [UnityTest]
        public IEnumerator WaitAsides_WhenIdle_ReturnsAtOnce()
        {
            BuildBridge(out _);
            mainRunner.StartDialogue("Test_Wait").Forget();
            float deadline = Time.realtimeSinceStartup + 1f;
            while (mainRunner.IsDialogueRunning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(mainRunner.IsDialogueRunning, "Nothing was playing, so there was nothing to wait for.");
        }

        [UnityTest]
        public IEnumerator WaitAsides_WaitsWhileAMustAsidePlays_AndWhileOneIsQueued()
        {
            BuildBridge(out _);
            channel.Say("Test_Chatter");
            channel.Say("Test_Must");               // queued behind the chatter
            yield return null;
            mainRunner.StartDialogue("Test_Wait").Forget();
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.IsTrue(mainRunner.IsDialogueRunning, "Still waiting for the asides.");
            Assert.IsFalse(channel.IsIdle);

            float deadline = Time.realtimeSinceStartup + 10f;
            while (mainRunner.IsDialogueRunning && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsFalse(mainRunner.IsDialogueRunning);
            Assert.IsTrue(channel.IsIdle, "It returned only once the asides, queued ones too, were done.");
        }
    }
}
