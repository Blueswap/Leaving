using System.Collections;
using System.Collections.Generic;
using Leaving.Minigames.LeafCatching;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>Leaf-catching raises talk events (left, right, caught, halfway) for the aside layer to speak.</summary>
    public class LeafCatchingTalkTests
    {
        const string InputPath = "Assets/_Game/Input/LeavingInput.inputactions";

        GameObject root;
        LeafCatchingMinigame minigame;
        LeafCatchingConfig config;
        Gamepad pad;
        InputActionAsset input;
        InputSettings.EditorInputBehaviorInPlayMode oldBehavior;
        InputSettings.BackgroundBehavior oldBackground;
        List<string> talked;

        /// <summary>Builds the minigame; the catch zone sits at zoneX (the canopy is at x = 0), with the given width.</summary>
        IEnumerator Build(float zoneX, float zoneWidth, float timeLimit, bool callouts)
        {
            root = new GameObject("LeafTalkTest");
            root.SetActive(false);
            // A private copy, so other tests' leftovers on the shared asset (masks, devices, enabled state) cannot interfere.
            input = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath));

            var canopy = new GameObject("Canopy").transform;
            canopy.SetParent(root.transform);
            canopy.position = new Vector3(0f, 6f, 0f);
            var ground = new GameObject("Ground").transform;
            ground.SetParent(root.transform);
            ground.position = new Vector3(0f, -50f, 0f);

            var leaf = new GameObject("Leaf");
            leaf.transform.SetParent(root.transform);
            var motion = leaf.AddComponent<LeafMotion>();
            leaf.SetActive(false); // the template is never launched

            var spawner = root.AddComponent<LeafSpawner>();
            SetField(spawner, "leafPrefab", motion);
            SetField(spawner, "canopyCenter", canopy);
            SetField(spawner, "groundLine", ground);

            var zoneObject = new GameObject("Zone");
            zoneObject.transform.SetParent(root.transform);
            zoneObject.transform.position = new Vector3(zoneX, 0f, 0f);
            var zone = zoneObject.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.size = new Vector3(zoneWidth, 200f, 2f);

            minigame = root.AddComponent<LeafCatchingMinigame>();
            SetField(minigame, "spawner", spawner);
            SetField(minigame, "catchZone", zone);
            SetField(minigame, "actions", input);
            SetField(minigame, "calloutChance", 1f);

            config = ScriptableObject.CreateInstance<LeafCatchingConfig>();
            config.spawnInterval = 0.05f;
            config.fallSpeed = 0.1f;
            config.swayAmplitude = 0f;
            config.targetCount = 100;
            config.timeLimit = timeLimit;
            config.companionCalloutsEnabled = callouts;

            // Queued presses must reach the game whether or not the editor window has focus: route all input to the
            // game view and keep devices enabled when the application loses focus (the default disables a gamepad then).
            oldBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
            oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            pad = InputSystem.AddDevice<Gamepad>();
            talked = new List<string>();
            minigame.OnTalk += talked.Add;
            root.SetActive(true);
            yield return null;
            minigame.ApplyConfig(config);
            minigame.Begin();
        }

        [TearDown]
        public void Destroy()
        {
            if (pad != null)
            {
                InputSystem.RemoveDevice(pad);
                InputSystem.settings.editorInputBehaviorInPlayMode = oldBehavior;
                InputSystem.settings.backgroundBehavior = oldBackground;
            }
            Object.Destroy(root);
            Object.Destroy(input);
            Object.DestroyImmediate(config);
        }

        static IEnumerator WaitUntil(System.Func<bool> condition, float seconds, string failure)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.IsTrue(condition(), failure);
        }

        IEnumerator CatchOne()
        {
            int before = minigame.Caught;
            float deadline = Time.realtimeSinceStartup + 5f;
            while (minigame.Caught == before && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.West));
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
            }
            var spawner = minigame.GetComponent<LeafSpawner>();
            Assert.Greater(minigame.Caught, before,
                $"A leaf was never caught. state={minigame.State} leaves={spawner.Active.Count} added={pad.added} " +
                $"pressed={pad.buttonWest.isPressed} devices={InputSystem.devices.Count} behaviour={InputSystem.settings.editorInputBehaviorInPlayMode}");
        }

        [UnityTest]
        public IEnumerator LeafLeftOfThePlayer_TalksLeft()
        {
            yield return Build(zoneX: 50f, zoneWidth: 10f, timeLimit: 60f, callouts: true);
            yield return WaitUntil(() => talked.Count > 0, 5f, "No talk event for a spawned leaf.");
            Assert.AreEqual("left", talked[0]);
            CollectionAssert.DoesNotContain(talked, "right");
        }

        [UnityTest]
        public IEnumerator LeafRightOfThePlayer_TalksRight()
        {
            yield return Build(zoneX: -50f, zoneWidth: 10f, timeLimit: 60f, callouts: true);
            yield return WaitUntil(() => talked.Count > 0, 5f, "No talk event for a spawned leaf.");
            Assert.AreEqual("right", talked[0]);
            CollectionAssert.DoesNotContain(talked, "left");
        }

        [UnityTest]
        public IEnumerator CalloutsOff_NoLeftOrRight()
        {
            yield return Build(zoneX: 50f, zoneWidth: 10f, timeLimit: 60f, callouts: false);
            yield return new WaitForSeconds(0.6f);
            Assert.Greater(minigame.GetComponent<LeafSpawner>().Active.Count, 0, "No leaves spawned.");
            CollectionAssert.DoesNotContain(talked, "left");
            CollectionAssert.DoesNotContain(talked, "right");
        }

        [UnityTest]
        public IEnumerator EveryThirdCatch_TalksCaught()
        {
            yield return Build(zoneX: 0f, zoneWidth: 100f, timeLimit: 60f, callouts: false);
            for (int i = 0; i < 2; i++)
                yield return CatchOne();
            CollectionAssert.DoesNotContain(talked, "caught");

            yield return CatchOne();
            Assert.AreEqual(1, talked.FindAll(t => t == "caught").Count, "The third catch should talk once.");

            for (int i = 0; i < 3; i++)
                yield return CatchOne();
            Assert.AreEqual(2, talked.FindAll(t => t == "caught").Count, "The sixth catch should talk again, and no other catch.");
        }

        [UnityTest]
        public IEnumerator HalfwayThroughTheTime_TalksOnce()
        {
            yield return Build(zoneX: 0f, zoneWidth: 100f, timeLimit: 2f, callouts: false);
            yield return new WaitForSeconds(0.5f);
            CollectionAssert.DoesNotContain(talked, "halfway");

            yield return WaitUntil(() => talked.Contains("halfway"), 3f, "Halfway never talked.");
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(1, talked.FindAll(t => t == "halfway").Count);
        }
    }
}
