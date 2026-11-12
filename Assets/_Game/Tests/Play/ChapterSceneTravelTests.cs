using System.Collections;
using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Player;
using Leaving.World;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>
    /// The built chapter scenes, running: every exit is used, and the cameras are watched through a conversation.
    /// </summary>
    public class ChapterSceneTravelTests
    {
        const string Chapter3 = "Assets/_Game/Scenes/Chapter3.unity";

        static readonly string[] Scenes =
        {
            "Assets/_Game/Scenes/Chapter1.unity",
            "Assets/_Game/Scenes/Chapter2.unity",
            Chapter3,
            "Assets/_Game/Scenes/Chapter4.unity",
            "Assets/_Game/Scenes/Chapter5.unity"
        };

        AreaManager manager;
        PlayerMovement player;

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        /// <summary>
        /// Some tests end mid-conversation. Yarn's line presenters fade with async tasks that outlive their scene,
        /// so the conversation is stopped and left to settle before the next test unloads the scene.
        /// </summary>
        [UnityTearDown]
        public IEnumerator StopDialogue()
        {
            var runner = Object.FindAnyObjectByType<DialogueRunner>();
            if (runner == null || !runner.IsDialogueRunning)
                yield break;
            runner.Stop().Forget();
            yield return new WaitForSecondsRealtime(0.5f);
        }

        [UnityTest]
        public IEnumerator EveryExit_LandsThePlayerOnTheTargetGround([ValueSource(nameof(Scenes))] string scenePath)
        {
            yield return Load(scenePath);

            AreaExit[] exits = Object.FindObjectsByType<AreaExit>(FindObjectsInactive.Include);
            Assert.IsNotEmpty(exits);
            foreach (AreaExit exit in exits)
            {
                Area origin = exit.GetComponentInParent<Area>(true);
                if (manager.Current != origin)
                {
                    manager.Travel(origin, exit.transform.position.x);
                    yield return WaitForTravel();
                }

                // Through the interactable, the way the player does it.
                exit.GetComponent<Interactable>().Interact();
                Assert.IsTrue(manager.IsTravelling, $"{exit.name} in {origin.name} did not start a trip.");
                yield return WaitForTravel();

                string trip = $"{origin.name} to {exit.Target.name}";
                Assert.AreSame(exit.Target, manager.Current, trip);
                Vector3 position = player.transform.position;
                Assert.AreEqual(exit.ArrivalX, position.x, 0.01f, trip);
                Assert.IsTrue(player.IsGrounded, trip);

                Assert.IsTrue(Physics.Raycast(position + Vector3.up * 10f, Vector3.down, out RaycastHit hit, 50f, ~0, QueryTriggerInteraction.Ignore),
                    $"{trip}: there is no ground under the player.");
                Assert.AreEqual(hit.point.y, position.y, 0.05f, $"{trip}: the player is not standing on the ground.");
                Assert.AreSame(exit.Target, hit.collider.GetComponentInParent<Area>(), $"{trip}: the ground belongs to another area.");
            }
        }

        [UnityTest]
        public IEnumerator TalkingToSomeone_RaisesTheDialogueCamera()
        {
            yield return LoadPark();
            var bridge = Object.FindAnyObjectByType<DialogueBridge>();
            Interactable someone = GameObject.Find("Companion").GetComponent<Interactable>();
            CinemachineCamera shot = GameObject.Find("CM Dialogue").GetComponent<CinemachineCamera>();
            Assert.Less(shot.Priority.Value, 0, "The dialogue camera is idle before the conversation.");

            someone.Interact();
            bridge.StartNode(someone.YarnNode);
            yield return null;
            yield return null;

            Assert.IsTrue(bridge.IsBusy);
            Assert.Greater(shot.Priority.Value, 0);
        }

        [UnityTest]
        public IEnumerator AfterAMinigame_TheDialogueCameraStaysBack()
        {
            yield return LoadPark();
            var bridge = Object.FindAnyObjectByType<DialogueBridge>();
            var minigames = Object.FindAnyObjectByType<MinigameController>();
            Interactable someone = GameObject.Find("Companion").GetComponent<Interactable>();
            CinemachineCamera shot = GameObject.Find("CM Dialogue").GetComponent<CinemachineCamera>();

            someone.Interact();
            bridge.StartNode("Ch3_LeafCatching");
            yield return WaitUntil(() => minigames.IsRunning, 5f, "Leaf-catching did not start.");
            yield return null;
            Assert.Less(shot.Priority.Value, 0, "The dialogue camera steps back while the minigame runs.");

            // Let the timer run out: nobody is catching leaves.
            Time.timeScale = 20f;
            yield return WaitUntil(() => !minigames.IsRunning, 30f, "Leaf-catching did not end.");
            Time.timeScale = 1f;
            yield return null;
            yield return null;

            // The player may have walked anywhere in the park, so the fixed close shot would miss them.
            Assert.IsTrue(bridge.IsBusy, "The conversation goes on after the minigame.");
            Assert.Less(shot.Priority.Value, 0, "The dialogue camera came back after the minigame.");
        }

        IEnumerator Load(string scenePath)
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            manager = Object.FindAnyObjectByType<AreaManager>();
            player = Object.FindAnyObjectByType<PlayerMovement>();
            Assert.IsNotNull(manager, $"{scenePath} has no AreaManager.");
        }

        IEnumerator LoadPark()
        {
            yield return Load(Chapter3);
            // The park is inactive until it is visited, so Someone is found through the areas.
            Area park = null;
            foreach (Area area in manager.Areas)
                if (area.transform.Find("Companion") != null)
                    park = area;
            Assert.IsNotNull(park, "No area has Someone in it.");
            manager.Travel(park, park.MinX + 9f);
            yield return WaitForTravel();
        }

        IEnumerator WaitForTravel() => WaitUntil(() => !manager.IsTravelling, 3f, "Travel did not finish.");

        static IEnumerator WaitUntil(System.Func<bool> condition, float seconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(condition(), failure);
            yield return null;
        }
    }
}
