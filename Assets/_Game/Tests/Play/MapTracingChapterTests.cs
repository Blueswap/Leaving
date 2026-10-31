using System.Collections;
using System.Linq;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Minigames.LeafCatching;
using Leaving.Minigames.MapTracing;
using Leaving.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>Map-tracing inside the built Chapter 3, started from the opening conversation.</summary>
    public class MapTracingChapterTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter3.unity";

        DialogueBridge bridge;
        DialogueRunner runner;
        MinigameController controller;
        ChapterState chapter;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            bridge = Object.FindAnyObjectByType<DialogueBridge>();
            runner = Object.FindAnyObjectByType<DialogueRunner>();
            controller = Object.FindAnyObjectByType<MinigameController>();
            chapter = Object.FindAnyObjectByType<ChapterState>();

            var manager = Object.FindAnyObjectByType<AreaManager>();
            Area park = manager.Areas.First(area => area.name == "Park");
            manager.Travel(park, park.MinX + 9f);
            yield return WaitUntil(() => !manager.IsTravelling, 3f, "Did not reach the park.");
        }

        [UnityTearDown]
        public IEnumerator Stop()
        {
            // Yarn cannot be stopped while <<start_minigame>> is waiting: the command's return would then continue a
            // stopped conversation. Finish whatever minigame is still running first.
            if (controller != null && controller.IsRunning)
            {
                if (Map != null)
                {
                    foreach (Vector2 waypoint in Map.Route.ToList())
                        Map.DrawTo(waypoint);
                }
                else
                {
                    Time.timeScale = 20f;
                    yield return WaitUntil(() => !controller.IsRunning, 15f, "The minigame did not end in teardown.");
                }
                yield return new WaitForSecondsRealtime(0.3f);
            }

            Time.timeScale = 1f;
            if (runner != null && runner.IsDialogueRunning)
            {
                runner.Stop().Forget();
                yield return new WaitForSecondsRealtime(0.5f);
            }
        }

        MapTracingMinigame Map => controller.Minigame as MapTracingMinigame;

        IEnumerator StartAndWaitForMap()
        {
            bridge.StartNode("Ch3_MapTracing");
            yield return AdvanceUntil(() => Map != null && controller.IsRunning, 10f, "Map-tracing did not start from the dialogue.");
        }

        IEnumerator WinTheMap()
        {
            MapTracingMinigame map = Map;
            foreach (Vector2 waypoint in map.Route.ToList())
                map.DrawTo(waypoint);
            yield return WaitUntil(() => !controller.IsRunning, 5f, "Map-tracing did not end.");
            // Let <<start_minigame>> return to Yarn before anything stops the conversation.
            yield return new WaitForSecondsRealtime(0.3f);
        }

        [UnityTest]
        public IEnumerator MapTracing_StartsFromTheOpening()
        {
            yield return StartAndWaitForMap();
            Assert.IsInstanceOf<MapTracingMinigame>(controller.Minigame);
        }

        [UnityTest]
        public IEnumerator GoodTrace_Wins_AndSetsTheChapterFlag()
        {
            yield return StartAndWaitForMap();
            yield return WinTheMap();
            Assert.IsTrue(controller.LastWon);
            Assert.IsTrue(chapter.MinigameComplete);
        }

        [UnityTest]
        public IEnumerator AfterTheMap_LeafCatchingStillStarts()
        {
            yield return StartAndWaitForMap();
            yield return WinTheMap();

            // The win leads to the leaf-catching question, which is a choice; start the leaf node directly instead.
            runner.Stop().Forget();
            yield return WaitUntil(() => !runner.IsDialogueRunning, 5f, "The conversation did not stop.");
            yield return null;
            bridge.StartNode("Ch3_LeafCatching");
            yield return WaitUntil(() => controller.Minigame is LeafCatchingMinigame && controller.IsRunning, 10f,
                "Leaf-catching did not start after the map.");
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
