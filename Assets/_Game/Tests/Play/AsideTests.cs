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
title: Test_Must
tags: aside must
---
Someone: Mind the step.
===
title: Test_Plain
---
Someone: Not an aside, still a node.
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

        static YarnProject Compile()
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
        public IEnumerator Say_Chatter_WhilePlaying_IsDropped()
        {
            channel.Say("Test_Chatter");
            Assert.IsTrue(channel.IsPlaying);
            channel.Say("Test_Must");
            channel.Say("Test_Chatter");
            channel.Clear();
            yield return null;
            // Clearing removed the queued line too: only the first was ever kept.
            Assert.AreEqual(0, channel.QueuedCount);
        }

        [UnityTest]
        public IEnumerator Say_Chatter_WhilePlaying_DoesNotQueue()
        {
            channel.Say("Test_Chatter");
            channel.Say("Test_Chatter");
            Assert.AreEqual(0, channel.QueuedCount);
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
    }
}
