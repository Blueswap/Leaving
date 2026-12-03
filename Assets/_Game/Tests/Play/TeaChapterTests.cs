using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.TeaSteeping;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>The tea scene in the built Chapter 4 and Chapter 5, read through by Yarn with the cups played by the test.</summary>
    public class TeaChapterTests
    {
        DialogueBridge bridge;
        DialogueRunner runner;
        TeaSteepingMinigame minigame;
        MinigameController controller;
        ChapterState chapter;
        TMP_Text asideText;
        readonly List<string> asideLines = new List<string>();

        IEnumerator Load(string scene)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Game/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            bridge = Object.FindAnyObjectByType<DialogueBridge>();
            runner = PlayTestUtility.MainRunner();
            minigame = Object.FindAnyObjectByType<TeaSteepingMinigame>();
            controller = Object.FindAnyObjectByType<MinigameController>();
            chapter = Object.FindAnyObjectByType<ChapterState>();
            AsidePresenter presenter = Object.FindAnyObjectByType<AsidePresenter>(FindObjectsInactive.Include);
            asideText = (TMP_Text)typeof(AsidePresenter).GetField("text", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(presenter);
        }

        [UnityTearDown]
        public IEnumerator Stop()
        {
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
        }

        static OptionItem FindAnyOption() =>
            Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None).FirstOrDefault(o => o.isActiveAndEnabled && o.interactable);

        static OptionItem FindOption(string text) =>
            Object.FindObjectsByType<OptionItem>(FindObjectsSortMode.None)
                .FirstOrDefault(o => o.isActiveAndEnabled && o.interactable && o.Option.Line.TextWithoutCharacterName.Text.StartsWith(text));

        /// <summary>Records each new line the aside strip shows.</summary>
        void WatchAsides()
        {
            string shown = asideText != null && asideText.gameObject.activeInHierarchy ? asideText.text : "";
            if (shown.Length > 0 && (asideLines.Count == 0 || asideLines[asideLines.Count - 1] != shown))
                asideLines.Add(shown);
        }

        // Plays a step by hand: pours to full, lets go, lets the tea steep, lifts the leaves.
        void BrewCurrent(float steep)
        {
            foreach (TeaCup _ in minigame.Cups.ToList())
            {
                minigame.PourFor(2f);
                minigame.ReleasePour();
            }
            minigame.SteepFor(steep);
            for (int i = 0; i < minigame.Cups.Count && minigame.StepRunning; i++)
            {
                minigame.Select(i);
                minigame.LiftLeaves();
            }
        }

        // Pours every cup to full and lets go, waits a moment (a real player would be steeping for seconds, and the talk
        // needs a moment to start), then steeps and lifts.
        IEnumerator BrewSlowly(float steep)
        {
            foreach (TeaCup _ in minigame.Cups.ToList())
            {
                minigame.PourFor(2f);
                minigame.ReleasePour();
            }
            yield return new WaitForSecondsRealtime(0.6f);
            minigame.SteepFor(steep);
            for (int i = 0; i < minigame.Cups.Count && minigame.StepRunning; i++)
            {
                minigame.Select(i);
                minigame.LiftLeaves();
            }
        }

        int choiceSets;
        int cup2Attempts;
        int lastLevel;
        readonly List<string> events = new List<string>();

        // Reads Ch4_Tea through, playing each cup as `brew` says (level, attempt); notes the order of the news and the choice.
        IEnumerator PlayCh4(System.Func<int, int, IEnumerator> brew)
        {
            yield return Load("Chapter4");
            choiceSets = cup2Attempts = lastLevel = 0;
            events.Clear();
            bool choiceShowing = false, stepHandled = false;
            var attempts = new Dictionary<int, int>();
            bridge.StartNode("Ch4_Tea");

            float deadline = Time.realtimeSinceStartup + 150f;
            while (Time.realtimeSinceStartup < deadline && (runner.IsDialogueRunning || controller.IsRunning))
            {
                int before = asideLines.Count;
                WatchAsides();
                for (int i = before; i < asideLines.Count; i++)
                {
                    if (asideLines[i].Contains("I've got a job."))
                        events.Add("reveal_start");
                    if (asideLines[i].Contains("It starts in January"))
                        events.Add("reveal_end");
                }
                OptionItem told = FindOption("I don't know when I'll be back");
                if (told != null && !choiceShowing)
                {
                    choiceSets++;
                    events.Add("choice");
                }
                choiceShowing = told != null;

                if (minigame.StepRunning && !stepHandled)
                {
                    stepHandled = true;
                    int level = minigame.Level;
                    attempts[level] = attempts.TryGetValue(level, out int n) ? n + 1 : 1;
                    if (level == 2)
                        cup2Attempts++;
                    lastLevel = level;
                    yield return new WaitForSecondsRealtime(0.4f);
                    yield return brew(level, attempts[level]);
                    continue;
                }
                if (!minigame.StepRunning)
                    stepHandled = false;

                OptionItem option = FindAnyOption();
                if (option != null)
                {
                    yield return new WaitForSecondsRealtime(0.6f);
                    OptionItem pick = FindOption("Again") ?? FindOption("I don't know when I'll be back") ?? FindAnyOption();
                    if (pick != null)
                        pick.InvokeOptionSelected();
                    yield return null;
                    continue;
                }
                if (runner.IsDialogueRunning && !minigame.StepRunning)
                    runner.RequestNextLine();
                yield return null;
            }
            Assert.IsFalse(runner.IsDialogueRunning, "The conversation never finished.");
            Assert.AreEqual(3, lastLevel);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$ch4_told", out bool told2) && told2);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$ch4_tea_done", out bool done) && done);
            Assert.IsTrue(chapter.MinigameComplete);
        }

        [UnityTest]
        public IEnumerator Ch4_Cup2Retry_ChoiceOnce_RevealOnce()
        {
            // Cup 2 is spoiled (too pale) the first time, after the news has begun.
            yield return PlayCh4((level, attempt) => BrewSlowly(level == 2 && attempt == 1 ? 1f : 4f));
            Assert.AreEqual(2, cup2Attempts, "Cup 2 was retried once.");
            Assert.AreEqual(1, choiceSets, "The choice is asked once, not again on the retry.");
            Assert.AreEqual(1, events.Count(e => e == "reveal_start"), "The reveal is not replayed on the retry.");
            Assert.Less(events.IndexOf("reveal_end"), events.IndexOf("choice"), "The news is told before the answer.");
        }

        [UnityTest]
        public IEnumerator Ch4_Cup2SpillsFirst_NoChoiceUntilTheNewsIsTold()
        {
            // Cup 1 over-poured and steadied, so the hoof's one save is gone; cup 2 then spills while pouring, before
            // anything was said.
            yield return PlayCh4((level, attempt) =>
            {
                if (level == 1)
                    return OverPourThenLift();
                if (level == 2 && attempt == 1)
                    return Spill();
                return BrewSlowly(4f);
            });
            Assert.AreEqual(2, cup2Attempts);
            Assert.AreEqual(1, choiceSets, "The choice is asked exactly once.");
            Assert.AreEqual(1, events.Count(e => e == "reveal_start"), "The news is told exactly once.");
            Assert.AreEqual(1, events.Count(e => e == "reveal_end"));
            Assert.AreEqual(new[] { "reveal_start", "reveal_end", "choice" }, events.ToArray(),
                "The news, all of it, and only then the answer.");
        }

        IEnumerator OverPourThenLift()
        {
            minigame.PourFor(3f);
            Assert.IsTrue(minigame.Cups[0].Steadied);
            minigame.SteepFor(4f);
            minigame.LiftLeaves();
            yield break;
        }

        IEnumerator Spill()
        {
            minigame.PourFor(3f);
            Assert.AreEqual(CupResult.Spilled, minigame.Cups[0].Result);
            yield break;
        }

        [UnityTest]
        public IEnumerator Ch5_OneCup_Alone_AndASpillRetries()
        {
            yield return Load("Chapter5");
            bridge.StartNode("Ch5_Tea");
            int attempts = 0;
            bool handled = false;
            float deadline = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < deadline && (runner.IsDialogueRunning || controller.IsRunning))
            {
                if (minigame.StepRunning && !handled)
                {
                    handled = true;
                    attempts++;
                    yield return null;
                    if (attempts == 1)
                        minigame.PourFor(3f);       // nobody to steady it
                    else
                        BrewCurrent(4f);
                    continue;
                }
                if (!minigame.StepRunning)
                    handled = false;
                if (FindAnyOption() == null && runner.IsDialogueRunning && !minigame.StepRunning)
                    runner.RequestNextLine();
                yield return null;
            }
            Assert.AreEqual(2, attempts);
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$ch5_tea_done", out bool done) && done);
            Assert.IsTrue(chapter.MinigameComplete);
        }
    }
}
