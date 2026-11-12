using System.Collections;
using System.Linq;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Player;
using Leaving.UI;
using Leaving.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>
    /// The bed in each built chapter: it refuses before the chapter is finished, and afterwards it ends the chapter.
    /// </summary>
    public class ChapterFlowTests
    {
        static readonly object[] Chapters =
        {
            new object[] { "Assets/_Game/Scenes/Chapter1.unity", "Ch1", "Chapter2", false },
            new object[] { "Assets/_Game/Scenes/Chapter2.unity", "Ch2", "Chapter3", false },
            new object[] { "Assets/_Game/Scenes/Chapter3.unity", "Ch3", "Chapter4", false },
            new object[] { "Assets/_Game/Scenes/Chapter4.unity", "Ch4", "Chapter5", true },
            new object[] { "Assets/_Game/Scenes/Chapter5.unity", "Ch5", "Epilogue", true }
        };

        AreaManager manager;
        DialogueBridge bridge;
        DialogueRunner runner;
        ChapterState chapter;
        ChapterTransition transition;
        PlayerMovement player;

        [UnityTest]
        public IEnumerator Bed_BeforeFinished_DoesNotSleep([ValueSource(nameof(Chapters))] object[] chapterCase)
        {
            yield return LoadIntoBedroom((string)chapterCase[0]);
            string sceneName = SceneManager.GetActiveScene().name;

            bridge.StartNode((string)chapterCase[1] + "_Bed");
            yield return AdvanceUntil(() => !runner.IsDialogueRunning, 10f, "The bed conversation did not end.");
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.IsFalse(transition.IsSleeping);
            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name);
            Assert.IsTrue(player.MovementEnabled, "The player can walk again after the bed says no.");
        }

        [UnityTest]
        public IEnumerator Bed_OnceFinished_LoadsTheNextChapter([ValueSource(nameof(Chapters))] object[] chapterCase)
        {
            yield return LoadIntoBedroom((string)chapterCase[0]);
            string nextScene = (string)chapterCase[2];
            bool hasCard = (bool)chapterCase[3];

            chapter.MarkDialogueComplete();
            chapter.MarkMinigameComplete();
            yield return null;
            Assert.IsTrue(runner.VariableStorage.TryGetValue("$chapter_finished", out bool finished) && finished,
                "Finishing the chapter sets $chapter_finished.");

            bridge.StartNode((string)chapterCase[1] + "_Bed");
            yield return AdvanceUntil(() => transition.IsSleeping, 10f, "The bed did not start sleep.");
            yield return AdvanceUntil(() => !runner.IsDialogueRunning, 5f, "The bed conversation did not end.");
            Assert.IsFalse(player.MovementEnabled, "The end of the conversation must not free the player during the sleep fade.");

            ScreenFader fader = Object.FindAnyObjectByType<ScreenFader>();
            bool sawCard = false;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (SceneManager.GetActiveScene().name != nextScene && Time.realtimeSinceStartup < deadline)
            {
                if (fader != null && fader.CardVisible)
                    sawCard = true;
                yield return null;
            }
            Assert.AreEqual(nextScene, SceneManager.GetActiveScene().name, $"{nextScene} did not load.");
            Assert.AreEqual(hasCard, sawCard, hasCard ? "The card did not show." : "A card showed where none belongs.");

            yield return null;
            ScreenFader arrived = Object.FindAnyObjectByType<ScreenFader>();
            Assert.Greater(arrived.Alpha, 0.5f, $"{nextScene} opens from black.");
        }

        IEnumerator LoadIntoBedroom(string scenePath)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            manager = Object.FindAnyObjectByType<AreaManager>();
            bridge = Object.FindAnyObjectByType<DialogueBridge>();
            runner = Object.FindAnyObjectByType<DialogueRunner>();
            chapter = Object.FindAnyObjectByType<ChapterState>();
            transition = Object.FindAnyObjectByType<ChapterTransition>();
            player = Object.FindAnyObjectByType<PlayerMovement>();
            Assert.IsNotNull(transition, $"{scenePath} has no ChapterTransition.");

            Area bedroom = manager.Areas.First(area => area.name == "Bedroom");
            manager.Travel(bedroom, bedroom.MinX + 1f);
            yield return WaitUntil(() => !manager.IsTravelling && manager.Current == bedroom, 3f, "Did not reach the bedroom.");
        }

        /// <summary>Clicks through lines, the way a player pressing interact would, until the condition holds.</summary>
        IEnumerator AdvanceUntil(System.Func<bool> condition, float seconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                if (runner.IsDialogueRunning)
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
