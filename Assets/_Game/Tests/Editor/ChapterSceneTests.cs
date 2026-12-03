using System.Collections.Generic;
using System.Linq;
using Leaving.Core;
using Leaving.Dialogue;
using Leaving.Player;
using Leaving.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;

namespace Leaving.Tests
{
    /// <summary>Structure of the generated chapter scenes.</summary>
    [TestFixture("Assets/_Game/Scenes/Chapter1.unity", "Ch1", "Chapter2", "")]
    [TestFixture("Assets/_Game/Scenes/Chapter2.unity", "Ch2", "Chapter3", "")]
    [TestFixture("Assets/_Game/Scenes/Chapter3.unity", "Ch3", "Chapter4", "")]
    [TestFixture("Assets/_Game/Scenes/Chapter4.unity", "Ch4", "Chapter5", "The next autumn")]
    [TestFixture("Assets/_Game/Scenes/Chapter5.unity", "Ch5", "Epilogue", "Years later")]
    public class ChapterSceneTests
    {
        static readonly Dictionary<string, string[]> Keepsakes = new Dictionary<string, string[]>
        {
            ["Ch1"] = new[] { "Photo", "Drawing", "Ticket" },
            ["Ch2"] = new[] { "Photo", "Drawing", "Ticket", "Leaf" },
            ["Ch3"] = new[] { "Photo", "Drawing", "Ticket", "Leaf", "Stone" },
            ["Ch4"] = new[] { "Photo", "Drawing", "Ticket", "Leaf", "Stone", "Map" },
            ["Ch5"] = new[] { "Photo", "Drawing", "Ticket", "Leaf", "Stone", "Map" }
        };

        readonly string scenePath, prefix, nextScene, cardText;
        Scene scene;

        public ChapterSceneTests(string scenePath, string prefix, string nextScene, string cardText)
        {
            this.scenePath = scenePath;
            this.prefix = prefix;
            this.nextScene = nextScene;
            this.cardText = cardText;
        }

        [SetUp]
        public void Open() => scene = SceneTestUtility.Open(scenePath);

        [TearDown]
        public void Close() => SceneTestUtility.CloseOpened();

        AreaManager Manager()
        {
            List<AreaManager> managers = SceneTestUtility.Find<AreaManager>(scene);
            Assert.AreEqual(1, managers.Count, "A chapter scene has exactly one AreaManager.");
            return managers[0];
        }

        Area Bedroom()
        {
            Area bedroom = Manager().Areas.FirstOrDefault(area => area.name == "Bedroom");
            Assert.IsNotNull(bedroom, "The chapter has no Bedroom area.");
            return bedroom;
        }

        [Test]
        public void Scene_HasAreasAndAStart()
        {
            AreaManager manager = Manager();
            Assert.GreaterOrEqual(manager.Areas.Count, 2);
            Assert.AreEqual(manager.Areas.Count, SceneTestUtility.Find<Area>(scene).Count, "Every area is listed in the manager.");
            Assert.IsNotNull(manager.StartArea);
            Assert.AreNotEqual("Bedroom", manager.StartArea.name, "Chapters start outside.");
            CollectionAssert.Contains(manager.Areas, manager.StartArea);
            foreach (Area area in manager.Areas)
                Assert.Less(area.MinX, area.MaxX, $"{area.name} has no width.");
        }

        [Test]
        public void Bedroom_HasBedWindowAndThisChaptersKeepsakes()
        {
            Area bedroom = Bedroom();
            var nodes = bedroom.GetComponentsInChildren<Interactable>(true)
                .Where(interactable => interactable.GetComponent<AreaExit>() == null)
                .Select(interactable => interactable.YarnNode)
                .ToList();

            var expected = new List<string> { prefix + "_Bed", prefix + "_Window" };
            expected.AddRange(Keepsakes[prefix].Select(keepsake => prefix + "_" + keepsake));
            CollectionAssert.AreEquivalent(expected, nodes);
        }

        [Test]
        public void Bedroom_HasOneWayInAndOneWayOut()
        {
            Area bedroom = Bedroom();
            AreaExit[] outward = bedroom.GetComponentsInChildren<AreaExit>(true);
            Assert.AreEqual(1, outward.Length, "The bedroom has one door.");
            Assert.AreEqual(1, SceneTestUtility.Find<AreaExit>(scene).Count(exit => exit.Target == bedroom), "One exit leads home.");
            Assert.AreEqual("Go up to your room", SceneTestUtility.Find<AreaExit>(scene).First(exit => exit.Target == bedroom).GetComponent<Interactable>().Prompt);
        }

        [Test]
        public void Chapter_StartsOnTheHomeStreet_WithTheNeighbours()
        {
            AreaManager manager = Manager();
            Assert.AreEqual("Street", manager.StartArea.name, "Every chapter starts stepping out of Mrs Pell's shop.");
            var nodes = manager.StartArea.GetComponentsInChildren<Interactable>(true).Select(interactable => interactable.YarnNode).ToList();
            foreach (string neighbour in new[] { "_Pell", "_Brock", "_Pip", "_ShopWindow" })
                CollectionAssert.Contains(nodes, prefix + neighbour, $"The street has no {prefix + neighbour}.");
        }

        [Test]
        public void Bedroom_InteractablesDoNotOverlap()
        {
            var spots = Bedroom().GetComponentsInChildren<Interactable>(true)
                .OrderBy(interactable => interactable.transform.position.x)
                .ToList();
            for (int i = 0; i + 1 < spots.Count; i++)
            {
                float gap = spots[i + 1].transform.position.x - spots[i].transform.position.x;
                Assert.GreaterOrEqual(gap + 0.001f, spots[i].Radius + spots[i + 1].Radius,
                    $"{spots[i].name} and {spots[i + 1].name} compete for the same spot.");
            }
        }

        [Test]
        public void Transition_LeadsToTheNextChapter()
        {
            List<ChapterTransition> transitions = SceneTestUtility.Find<ChapterTransition>(scene);
            Assert.AreEqual(1, transitions.Count, "A chapter scene has exactly one ChapterTransition.");
            Assert.AreEqual(nextScene, transitions[0].NextScene);
            Assert.AreEqual(cardText, transitions[0].CardText ?? string.Empty);
            Assert.IsTrue(EditorBuildSettings.scenes.Any(s => s.enabled && System.IO.Path.GetFileNameWithoutExtension(s.path) == nextScene),
                $"{nextScene} is not an enabled scene in build settings.");
        }

        [Test]
        public void Exits_ArriveInsideTheirTarget()
        {
            List<AreaExit> exits = SceneTestUtility.Find<AreaExit>(scene);
            Assert.IsNotEmpty(exits);
            foreach (AreaExit exit in exits)
            {
                Assert.IsNotNull(exit.Target, $"{exit.name} has no target.");
                Assert.AreNotSame(exit.GetComponentInParent<Area>(true), exit.Target, $"{exit.name} leads to its own area.");
                Assert.GreaterOrEqual(exit.ArrivalX, exit.Target.MinX, $"{exit.name} arrives left of {exit.Target.name}.");
                Assert.LessOrEqual(exit.ArrivalX, exit.Target.MaxX, $"{exit.name} arrives right of {exit.Target.name}.");
            }
        }

        /// <summary>
        /// Arriving inside another exit's reach shows its prompt at once, and one more press sends the player
        /// somewhere they did not choose.
        /// </summary>
        [Test]
        public void Exits_ArriveOutOfReachOfOtherExits()
        {
            List<AreaExit> exits = SceneTestUtility.Find<AreaExit>(scene);
            foreach (AreaExit exit in exits)
            {
                foreach (AreaExit other in exit.Target.GetComponentsInChildren<AreaExit>(true))
                {
                    float distance = Mathf.Abs(other.transform.position.x - exit.ArrivalX);
                    Assert.Greater(distance, other.GetComponent<Interactable>().Radius,
                        $"{exit.name} lands inside the reach of {other.name} in {exit.Target.name}.");
                }
            }
        }

        [Test]
        public void EveryArea_IsReachableFromTheStart()
        {
            AreaManager manager = Manager();
            HashSet<Area> reached = ReachableFrom(manager.StartArea);
            foreach (Area area in manager.Areas)
                Assert.IsTrue(reached.Contains(area), $"{area.name} cannot be reached from {manager.StartArea.name}.");
        }

        [Test]
        public void EveryArea_LeadsBackToTheStart()
        {
            AreaManager manager = Manager();
            foreach (Area area in manager.Areas)
                Assert.IsTrue(ReachableFrom(area).Contains(manager.StartArea), $"There is no way back from {area.name}.");
        }

        [Test]
        public void Interactables_StandInsideTheirArea()
        {
            foreach (Interactable interactable in SceneTestUtility.Find<Interactable>(scene))
            {
                Area area = interactable.GetComponentInParent<Area>(true);
                Assert.IsNotNull(area, $"{interactable.name} is not inside an area.");
                float x = interactable.transform.position.x;
                // The player can stand anywhere in the area; the interactable must be within reach of some such spot.
                Assert.GreaterOrEqual(x + interactable.Radius, area.MinX, $"{interactable.name} is out of reach, left of {area.name}.");
                Assert.LessOrEqual(x - interactable.Radius, area.MaxX, $"{interactable.name} is out of reach, right of {area.name}.");
            }
        }

        /// <summary>Every area that can be walked to from one area by following exits, itself included.</summary>
        static HashSet<Area> ReachableFrom(Area start)
        {
            var reached = new HashSet<Area> { start };
            var queue = new Queue<Area>();
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                foreach (AreaExit exit in queue.Dequeue().GetComponentsInChildren<AreaExit>(true))
                    if (exit.Target != null && reached.Add(exit.Target))
                        queue.Enqueue(exit.Target);
            }
            return reached;
        }
    }

    /// <summary>Chapter 2's stone-skipping, as built.</summary>
    public class StoneSkippingSceneTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter2.unity";
        Scene scene;

        [SetUp]
        public void Open() => scene = SceneTestUtility.Open(ScenePath);

        [TearDown]
        public void Close() => SceneTestUtility.CloseOpened();

        [Test]
        public void Controller_RunsStoneSkipping_WithTheChapter2Config()
        {
            var controller = SceneTestUtility.Find<Leaving.Minigames.MinigameController>(scene).Single();
            Assert.IsInstanceOf<Leaving.Minigames.StoneSkipping.StoneSkippingMinigame>(controller.Minigame);
            Assert.IsInstanceOf<Leaving.Minigames.StoneSkipping.StoneSkippingConfig>(controller.Config);
            Assert.AreEqual("StoneSkipping_Ch2", controller.Config.name);
        }

        [Test]
        public void Minigame_SitsOnTheRiverBank_WithAThrowCamera()
        {
            var minigame = SceneTestUtility.Find<Leaving.Minigames.StoneSkipping.StoneSkippingMinigame>(scene).Single();
            Area area = minigame.GetComponentInParent<Area>(true);
            Assert.IsNotNull(area);
            Assert.AreEqual("RiverBank", area.name);

            var serialized = new SerializedObject(minigame);
            var shot = serialized.FindProperty("throwCamera").objectReferenceValue as Unity.Cinemachine.CinemachineCamera;
            Assert.IsNotNull(shot, "No throw camera.");
            Assert.AreEqual("CM Throw", shot.name);
            Assert.Less(shot.Priority.Value, 0, "The throw camera waits below the follow camera.");
            Assert.IsNotNull(serialized.FindProperty("fader").objectReferenceValue, "No fader.");

            Transform throwSpot = (Transform)serialized.FindProperty("throwSpot").objectReferenceValue;
            Assert.GreaterOrEqual(throwSpot.position.x, area.MinX);
            Assert.LessOrEqual(throwSpot.position.x, area.MaxX);
        }

        [Test]
        public void River_IsAHiddenStage_HoldingTheThrowSpot_AndTheObstaclesAtItsWater()
        {
            var minigame = SceneTestUtility.Find<Leaving.Minigames.StoneSkipping.StoneSkippingMinigame>(scene).Single();
            var serialized = new SerializedObject(minigame);
            var stage = serialized.FindProperty("stage").objectReferenceValue as GameObject;
            Assert.IsNotNull(stage, "No stage.");
            Assert.IsFalse(stage.activeSelf, "The river shows only during the minigame.");

            Transform throwSpot = (Transform)serialized.FindProperty("throwSpot").objectReferenceValue;
            Transform demoSpot = (Transform)serialized.FindProperty("demoSpot").objectReferenceValue;
            Assert.IsTrue(throwSpot.IsChildOf(stage.transform));
            Assert.IsTrue(demoSpot.IsChildOf(stage.transform));
            Assert.IsNotNull(stage.transform.Find("Someone"), "Someone stands on the stage for the throw.");

            float waterY = new SerializedObject(serialized.FindProperty("flight").objectReferenceValue).FindProperty("waterY").floatValue;
            foreach (Transform setup in minigame.transform.Find("Obstacles"))
                foreach (Transform obstacle in setup)
                    Assert.AreEqual(waterY, obstacle.position.y, 2.5f, $"{setup.name}'s {obstacle.name} is not at the stage's water.");
        }

        [Test]
        public void EverySetup_HasItsOwnObstacleGroup_WithAVisualPerObstacle_AndTheDriftwoodWired()
        {
            var minigame = SceneTestUtility.Find<Leaving.Minigames.StoneSkipping.StoneSkippingMinigame>(scene).Single();
            var config = (Leaving.Minigames.StoneSkipping.StoneSkippingConfig)new SerializedObject(
                SceneTestUtility.Find<Leaving.Minigames.MinigameController>(scene).Single()).FindProperty("config").objectReferenceValue;
            Transform obstacles = minigame.transform.Find("Obstacles");
            Assert.IsNotNull(obstacles);
            Assert.AreEqual(3, config.throws.Count);
            Assert.AreEqual(3, obstacles.childCount, "One group per throw setup.");

            SerializedProperty layouts = new SerializedObject(minigame).FindProperty("layouts");
            Assert.AreEqual(3, layouts.arraySize);
            for (int i = 0; i < 3; i++)
            {
                SerializedProperty layout = layouts.GetArrayElementAtIndex(i);
                var group = (GameObject)layout.FindPropertyRelative("root").objectReferenceValue;
                Assert.IsNotNull(group, $"Setup {i + 1} has no group.");
                Assert.AreSame(obstacles.GetChild(i).gameObject, group);
                Assert.IsFalse(group.activeSelf, "Groups show only during their throw.");
                Assert.AreEqual(config.throws[i].obstacles.Count, group.transform.childCount, $"Setup {i + 1}'s visuals.");

                SerializedProperty driftwood = layout.FindPropertyRelative("driftwood");
                int expected = config.throws[i].obstacles.Count(o => o.kind == Leaving.Minigames.StoneSkipping.ObstacleKind.Driftwood);
                Assert.AreEqual(expected, driftwood.arraySize, $"Setup {i + 1}'s driftwood.");
                for (int j = 0; j < driftwood.arraySize; j++)
                    Assert.IsNotNull(driftwood.GetArrayElementAtIndex(j).objectReferenceValue);
            }
        }

        [Test]
        public void StonesEntry_NamesTheSameMinigameAndConfig_AsTheDefault()
        {
            var controller = SceneTestUtility.Find<Leaving.Minigames.MinigameController>(scene).Single();
            Assert.AreSame(controller.Minigame, controller.Find("stones"));
            var serialized = new SerializedObject(controller);
            SerializedProperty named = serialized.FindProperty("named");
            Assert.AreEqual(1, named.arraySize);
            SerializedProperty entry = named.GetArrayElementAtIndex(0);
            Assert.AreEqual("stones", entry.FindPropertyRelative("id").stringValue);
            Assert.AreSame(controller.Config, entry.FindPropertyRelative("config").objectReferenceValue);
            Assert.AreEqual("Ch2_Stones", controller.Config.talkPrefix);
        }

        [Test]
        public void ThrowCamera_FramesThePlayer_Someone_AndTheRiver()
        {
            var minigame = SceneTestUtility.Find<Leaving.Minigames.StoneSkipping.StoneSkippingMinigame>(scene).Single();
            var serialized = new SerializedObject(minigame);
            var shot = (Unity.Cinemachine.CinemachineCamera)serialized.FindProperty("throwCamera").objectReferenceValue;
            Vector3 throwSpot = ((Transform)serialized.FindProperty("throwSpot").objectReferenceValue).position;
            Vector3 demoSpot = ((Transform)serialized.FindProperty("demoSpot").objectReferenceValue).position;
            var flight = new SerializedObject(serialized.FindProperty("flight").objectReferenceValue);
            float waterY = flight.FindProperty("waterY").floatValue;
            float flightZ = flight.FindProperty("flightZ").floatValue;

            var probe = new GameObject("CameraProbe").AddComponent<Camera>();
            try
            {
                probe.transform.SetPositionAndRotation(shot.transform.position, shot.transform.rotation);
                probe.fieldOfView = shot.Lens.FieldOfView;
                probe.aspect = 16f / 9f;
                var points = new Dictionary<string, Vector3>
                {
                    ["the player's feet"] = throwSpot,
                    ["the player's head"] = throwSpot + Vector3.up * 1.75f,
                    ["Someone"] = demoSpot + Vector3.up * 1.75f,
                    ["the stone's launch"] = new Vector3(throwSpot.x, waterY + 1f, flightZ),
                    ["the far end of the river"] = new Vector3(throwSpot.x + 16f, waterY, flightZ)
                };
                foreach (KeyValuePair<string, Vector3> point in points)
                {
                    Vector3 view = probe.WorldToViewportPoint(point.Value);
                    Assert.Greater(view.z, 0f, $"{point.Key} is behind the throw camera.");
                    Assert.That(view.x, Is.InRange(0f, 1f), $"{point.Key} is off screen sideways.");
                    Assert.That(view.y, Is.InRange(0f, 1f), $"{point.Key} is off screen vertically.");
                }
            }
            finally
            {
                Object.DestroyImmediate(probe.gameObject);
            }
        }

        [Test]
        public void Brain_CutsToTheThrowCamera()
        {
            var brain = SceneTestUtility.Find<Unity.Cinemachine.CinemachineBrain>(scene).Single();
            Assert.IsNotNull(brain.CustomBlends, "The brain has no custom blends.");
            bool cut = brain.CustomBlends.CustomBlends.Any(blend =>
                blend.To == "CM Throw" && blend.Blend.Style == Unity.Cinemachine.CinemachineBlendDefinition.Styles.Cut);
            Assert.IsTrue(cut, "Nothing cuts to CM Throw; the default blend would swoop after the fade.");
        }

        [Test]
        public void Hud_IsOnTheCanvas_UnderTheFader()
        {
            var hud = SceneTestUtility.Find<Leaving.Minigames.StoneSkipping.StoneSkippingHud>(scene).Single();
            Transform canvas = hud.transform;
            Transform fader = canvas.Find("ScreenFader");
            Transform root = canvas.Find("StoneSkippingHud");
            Assert.IsNotNull(fader);
            Assert.IsNotNull(root);
            Assert.Greater(fader.GetSiblingIndex(), root.GetSiblingIndex(), "The fader draws over the HUD.");
        }
    }

    /// <summary>Chapter 3's moon battle and its Halloween props, as built.</summary>
    public class MapTracingSceneTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter3.unity";
        Scene scene;

        [SetUp]
        public void Open() => scene = SceneTestUtility.Open(ScenePath);

        [TearDown]
        public void Close() => SceneTestUtility.CloseOpened();

        [Test]
        public void Controller_DefaultsToLeafCatching_AndNamesTheBattle()
        {
            var controller = SceneTestUtility.Find<Leaving.Minigames.MinigameController>(scene).Single();
            Assert.IsInstanceOf<Leaving.Minigames.LeafCatching.LeafCatchingMinigame>(controller.Minigame);
            SerializedProperty named = new SerializedObject(controller).FindProperty("named");
            Assert.AreEqual(1, named.arraySize);
            SerializedProperty entry = named.GetArrayElementAtIndex(0);
            Assert.AreEqual("battle", entry.FindPropertyRelative("id").stringValue);
            Assert.IsInstanceOf<Leaving.Minigames.MoonBattle.MoonBattleMinigame>(entry.FindPropertyRelative("minigame").objectReferenceValue);
            Object config = entry.FindPropertyRelative("config").objectReferenceValue;
            Assert.IsInstanceOf<Leaving.Minigames.MoonBattle.MoonBattleConfig>(config);
            Assert.AreEqual("MoonBattle_Ch3", config.name);
            Assert.AreEqual(0, SceneTestUtility.Find<Leaving.Minigames.MapTracing.MapTracingMinigame>(scene).Count, "No map-tracing in this chapter.");
        }

        [Test]
        public void BattleOverlay_IsOnTheCanvas_UnderTheFader_WithAllItsPictures()
        {
            var view = SceneTestUtility.Find<Leaving.Minigames.MoonBattle.MoonBattleView>(scene).Single();
            Transform canvas = view.transform.parent;
            Transform fader = canvas.Find("ScreenFader");
            Assert.IsNotNull(fader);
            Assert.Greater(fader.GetSiblingIndex(), view.transform.GetSiblingIndex(), "The fader draws over the overlay.");
            var serialized = new SerializedObject(view);
            foreach (string array in new[] { "moonPhases", "dieFaces", "myHeartImages", "theirHeartImages", "doodles" })
            {
                SerializedProperty property = serialized.FindProperty(array);
                Assert.Greater(property.arraySize, 0, $"{array} is empty.");
                for (int i = 0; i < property.arraySize; i++)
                    Assert.IsNotNull(property.GetArrayElementAtIndex(i).objectReferenceValue, $"{array}[{i}] is missing.");
            }
        }

        [Test]
        public void Halloween_HasLitPumpkinsAndPaperBats_InTheStreetAndThePark()
        {
            foreach (string area in new[] { "Street", "Park" })
            {
                Transform root = scene.GetRootGameObjects().First(o => o.name == "Areas").transform.Find(area);
                Assert.IsNotNull(root, area);
                Assert.IsNotNull(root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Pumpkin"), $"{area} has a pumpkin.");
                Assert.IsNotNull(root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "PaperBats"), $"{area} has paper bats.");
            }
        }

        [Test]
        public void Input_HasPointAndDraw()
        {
            string json = System.IO.File.ReadAllText("Assets/_Game/Input/LeavingInput.inputactions");
            StringAssert.Contains("\"name\": \"Point\"", json);
            StringAssert.Contains("\"name\": \"Draw\"", json);
        }

        [Test]
        public void DialogueBridgeAndSetPieces_UseTheMainRunner_NotTheAsideRunner()
        {
            List<DialogueBridge> bridges = SceneTestUtility.Find<DialogueBridge>(scene);
            Assert.AreEqual(1, bridges.Count);
            List<AsideChannel> asides = SceneTestUtility.Find<AsideChannel>(scene);
            Assert.AreEqual(1, asides.Count, "Each chapter has one aside channel.");
            DialogueRunner asideRunner = (DialogueRunner)new SerializedObject(asides[0]).FindProperty("runner").objectReferenceValue;
            Assert.IsNotNull(asideRunner);
            Assert.IsNull(asideRunner.GetComponentInChildren<DialogueBridge>(), "The aside runner is not the conversation.");

            DialogueRunner bridgeRunner = bridges[0].Runner;
            Assert.IsNotNull(bridgeRunner);
            Assert.AreNotSame(asideRunner, bridgeRunner, "DialogueBridge must drive the main runner.");

            foreach (SetPieceCommands commands in SceneTestUtility.Find<SetPieceCommands>(scene))
            {
                var runner = (DialogueRunner)new SerializedObject(commands).FindProperty("runner").objectReferenceValue;
                Assert.AreSame(bridgeRunner, runner, "SetPieceCommands must register on the main runner.");
            }
            // The two runners share variables, so visited() and flags agree between them.
            Assert.AreSame(bridgeRunner.VariableStorage, asideRunner.VariableStorage);
        }

        [Test]
        public void AsideStrip_DoesNotOverlapTheConversationBoxes()
        {
            List<AsidePresenter> presenters = SceneTestUtility.Find<AsidePresenter>(scene);
            Assert.AreEqual(1, presenters.Count);
            var strip = (RectTransform)((GameObject)new SerializedObject(presenters[0]).FindProperty("panel").objectReferenceValue).transform;
            Transform canvas = strip.parent;
            var options = (RectTransform)canvas.Find("Options Presenter");
            var line = (RectTransform)canvas.Find("Line Presenter");

            // Reference resolution is 1920x1080. The strip hangs from the top; the boxes grow up from the bottom.
            const float screenHeight = 1080f;
            Assert.AreEqual(1f, strip.anchorMin.y, "The strip hangs from the top of the screen.");
            Assert.AreEqual(1f, strip.pivot.y, "The strip is pivoted on its top edge.");
            // It spans [top - height, top].
            float stripBottom = screenHeight + strip.anchoredPosition.y - strip.sizeDelta.y;
            foreach (RectTransform box in new[] { options, line })
            {
                Assert.AreEqual(0f, box.anchorMax.y, $"{box.name} is anchored to the bottom.");
                Assert.AreEqual(0f, box.pivot.y, $"{box.name} grows upward from its bottom edge.");
                // Allow a box 800 high (many choices) above its bottom edge; the strip must still be clear of it.
                float highestPossible = box.anchoredPosition.y + 800f;
                Assert.Greater(stripBottom, highestPossible, $"The aside strip would overlap the {box.name}.");
            }
        }
    }

    /// <summary>Chapter 4's return to the river, as built: the same three layouts, harder, behind stones_fast.</summary>
    public class StoneSkippingCh4SceneTests
    {
        const string ScenePath = "Assets/_Game/Scenes/Chapter4.unity";
        Scene scene;

        [SetUp]
        public void Open() => scene = SceneTestUtility.Open(ScenePath);

        [TearDown]
        public void Close() => SceneTestUtility.CloseOpened();

        [Test]
        public void StonesFast_RunsTheThreeThrows_WithTheCh4Config()
        {
            var controller = SceneTestUtility.Find<Leaving.Minigames.MinigameController>(scene).Single();
            var game = controller.Find("stones_fast") as Leaving.Minigames.StoneSkipping.StoneSkippingMinigame;
            Assert.IsNotNull(game);
            var serialized = new SerializedObject(controller);
            SerializedProperty named = serialized.FindProperty("named");
            SerializedProperty entry = null;
            for (int i = 0; i < named.arraySize; i++)
                if (named.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == "stones_fast")
                    entry = named.GetArrayElementAtIndex(i);
            var config = (Leaving.Minigames.StoneSkipping.StoneSkippingConfig)entry.FindPropertyRelative("config").objectReferenceValue;
            Assert.AreEqual("StoneSkipping_Ch4", config.name);
            Assert.AreEqual("Ch4_Stones", config.talkPrefix);
            Assert.AreEqual(3, config.throws.Count);
            Assert.AreEqual(3, new SerializedObject(game).FindProperty("layouts").arraySize);
            Assert.IsFalse(config.companionDemo);
        }
    }
}
