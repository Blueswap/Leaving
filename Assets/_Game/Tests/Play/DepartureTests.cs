using System.Collections;
using System.Linq;
using Leaving.Core;
using Leaving.Dialogue;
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
    /// Chapters 4 and 5 end on the train: before the chapter is finished the train refuses; afterwards the train
    /// pulls out and the next chapter loads.
    /// </summary>
    public class DepartureTests
    {
        static readonly object[] Chapters =
        {
            new object[] { "Assets/_Game/Scenes/Chapter4.unity", "Ch4_Train", "Chapter5" },
            new object[] { "Assets/_Game/Scenes/Chapter5.unity", "Ch5_Train", "Chapter1" }
        };

        DialogueBridge bridge;
        DialogueRunner runner;
        ChapterState chapter;
        ChapterTransition transition;

        [UnityTest]
        public IEnumerator Train_BeforeFinished_StaysPut([ValueSource(nameof(Chapters))] object[] chapterCase)
        {
            yield return LoadIntoStation((string)chapterCase[0]);
            string sceneName = SceneManager.GetActiveScene().name;

            bridge.StartNode((string)chapterCase[1]);
            yield return AdvanceUntil(() => !runner.IsDialogueRunning, 10f, "The train conversation did not end.");
            yield return new WaitForSecondsRealtime(0.5f);

            Assert.IsFalse(transition.IsSleeping);
            Assert.AreEqual(sceneName, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator Train_OnceFinished_LeavesAndLoadsTheNextChapter([ValueSource(nameof(Chapters))] object[] chapterCase)
        {
            yield return LoadIntoStation((string)chapterCase[0]);
            string nextScene = (string)chapterCase[2];
            StationTrain train = Object.FindAnyObjectByType<StationTrain>();
            Assert.IsNotNull(train, "The station has no train.");

            chapter.MarkDialogueComplete();
            chapter.MarkMinigameComplete();
            yield return null;

            // Speed up the train's moves; the test checks the order of events, not their pace.
            Time.timeScale = 4f;
            bool trainMoved = false;
            bridge.StartNode((string)chapterCase[1]);
            float deadline = Time.realtimeSinceStartup + 40f;
            while (SceneManager.GetActiveScene().name != nextScene && Time.realtimeSinceStartup < deadline)
            {
                if (train != null && train.IsMoving)
                    trainMoved = true;
                if (runner != null && runner.IsDialogueRunning)
                    runner.RequestNextLine();
                yield return null;
            }
            Time.timeScale = 1f;

            Assert.IsTrue(trainMoved, "The train never moved.");
            Assert.AreEqual(nextScene, SceneManager.GetActiveScene().name, $"{nextScene} did not load after the train left.");
        }

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        IEnumerator LoadIntoStation(string scenePath)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var manager = Object.FindAnyObjectByType<AreaManager>();
            bridge = Object.FindAnyObjectByType<DialogueBridge>();
            runner = Object.FindAnyObjectByType<DialogueRunner>();
            chapter = Object.FindAnyObjectByType<ChapterState>();
            transition = Object.FindAnyObjectByType<ChapterTransition>();

            Area station = manager.Areas.First(area => area.name == "Station");
            manager.Travel(station, station.MinX + 4f);
            float deadline = Time.realtimeSinceStartup + 3f;
            while ((manager.IsTravelling || manager.Current != station) && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.AreEqual(station, manager.Current, "Did not reach the station.");
        }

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
    }
}
