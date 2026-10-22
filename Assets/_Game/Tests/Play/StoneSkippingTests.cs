using System.Collections;
using System.Collections.Generic;
using Leaving.Minigames;
using Leaving.Minigames.StoneSkipping;
using Leaving.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>The minigame built in memory with open water, so scores are exact.</summary>
    public class StoneSkippingTests
    {
        const string InputPath = "Assets/_Game/Input/LeavingInput.inputactions";

        GameObject root;
        StoneSkippingMinigame minigame;
        StoneSkippingConfig config;
        PlayerMovement player;
        LineRenderer aimLine;

        [UnitySetUp]
        public IEnumerator Build()
        {
            root = new GameObject("StoneTest");
            root.SetActive(false);
            var input = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.SetParent(root.transform);
            ground.transform.position = new Vector3(0f, -0.5f, 0f);
            ground.transform.localScale = new Vector3(40f, 1f, 4f);

            var playerObject = new GameObject("Player");
            playerObject.transform.SetParent(root.transform);
            playerObject.transform.position = new Vector3(-6f, 0f, 0f);
            player = playerObject.AddComponent<PlayerMovement>();
            SetField(player, "actions", input);

            var throwSpot = new GameObject("ThrowSpot").transform;
            throwSpot.SetParent(root.transform);
            throwSpot.position = Vector3.zero;
            var demoSpot = new GameObject("DemoSpot").transform;
            demoSpot.SetParent(root.transform);
            demoSpot.position = new Vector3(1.4f, 0f, 0f);

            var stone = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            stone.SetParent(root.transform);
            var flight = root.AddComponent<StoneFlight>();
            SetField(flight, "stone", stone);
            SetField(flight, "waterY", -0.05f);
            SetField(flight, "flightZ", 4.5f);
            aimLine = new GameObject("AimLine").AddComponent<LineRenderer>();
            aimLine.transform.SetParent(root.transform);
            aimLine.positionCount = 2;

            minigame = root.AddComponent<StoneSkippingMinigame>();
            SetField(minigame, "actions", input);
            SetField(minigame, "player", player);
            SetField(minigame, "throwSpot", throwSpot);
            SetField(minigame, "demoSpot", demoSpot);
            SetField(minigame, "flight", flight);
            SetField(minigame, "aimLine", aimLine);

            config = StoneSkippingConfig.CreateChapter2();
            config.obstacles = new List<Obstacle>();
            root.SetActive(true);
            yield return null;
            Time.timeScale = 8f;
        }

        [TearDown]
        public void Destroy()
        {
            Time.timeScale = 1f;
            Object.Destroy(root);
            Object.DestroyImmediate(config);
        }

        IEnumerator BeginAndWaitToAim()
        {
            minigame.ApplyConfig(config);
            minigame.Begin();
            yield return WaitUntil(() => minigame.Aiming, 10f, "Aiming never started.");
        }

        IEnumerator ThrowAndWait(float power, float angle)
        {
            minigame.Throw(power, angle);
            Assert.IsFalse(minigame.Aiming, "A throw ends aiming until the stone lands.");
            yield return WaitUntil(() => minigame.Aiming || minigame.State != MinigameState.Active, 10f, "The throw never finished.");
        }

        [UnityTest]
        public IEnumerator Begin_PlacesThePlayer_AndPlaysTheDemoFirst()
        {
            yield return BeginAndWaitToAim();
            Assert.AreEqual(0f, player.transform.position.x, 0.01f, "The player stands at the throw spot.");
            Assert.AreEqual(1, player.Facing);
            Assert.IsTrue(minigame.DemoDone);
            Assert.AreEqual(5, minigame.StonesLeft);
            Assert.AreEqual(0, minigame.TotalSkips, "The demo does not score.");
            Assert.IsFalse(minigame.PlayerCanMove);
        }

        [UnityTest]
        public IEnumerator AimLine_StartsWhereTheStoneLeaves()
        {
            yield return BeginAndWaitToAim();
            yield return null;
            Assert.IsTrue(aimLine.enabled, "The aim line shows while aiming.");
            Vector3 start = aimLine.GetPosition(0);
            Assert.AreEqual(0f, start.x, 1e-3f);
            Assert.AreEqual(-0.05f + config.launchHeight, start.y, 1e-3f, "From the hand height above the water.");
            Assert.AreEqual(4.5f, start.z, 1e-3f, "On the line the stone flies along.");
        }

        [UnityTest]
        public IEnumerator OneThrowOfFour_Wins()
        {
            yield return BeginAndWaitToAim();
            yield return ThrowAndWait(0.6f, 15f); // round(4.2) = 4
            Assert.AreEqual(MinigameState.Won, minigame.State);
        }

        [UnityTest]
        public IEnumerator TwelveInTotal_Wins_OnTheThrowThatReachesIt()
        {
            yield return BeginAndWaitToAim();
            for (int i = 0; i < 3; i++)
            {
                yield return ThrowAndWait(0.43f, 15f); // round(3.01) = 3
                Assert.AreEqual(MinigameState.Active, minigame.State);
            }
            yield return ThrowAndWait(0.43f, 15f);
            Assert.AreEqual(12, minigame.TotalSkips);
            Assert.AreEqual(MinigameState.Won, minigame.State);
            Assert.AreEqual(1, minigame.StonesLeft);
        }

        [UnityTest]
        public IEnumerator FiveShortThrows_Lose()
        {
            yield return BeginAndWaitToAim();
            for (int i = 0; i < 5; i++)
                yield return ThrowAndWait(0.1f, 15f); // round(0.7) = 1
            Assert.AreEqual(5, minigame.TotalSkips);
            Assert.AreEqual(MinigameState.Lost, minigame.State);
        }

        [UnityTest]
        public IEnumerator ZeroPowerThrow_UsesAStoneAndContinues()
        {
            yield return BeginAndWaitToAim();
            yield return ThrowAndWait(0f, 15f);
            Assert.AreEqual(4, minigame.StonesLeft);
            Assert.AreEqual(0, minigame.TotalSkips);
            Assert.IsTrue(minigame.Aiming);
        }

        [UnityTest]
        public IEnumerator SecondBegin_ResetsStones_AndSkipsTheDemo()
        {
            yield return BeginAndWaitToAim();
            for (int i = 0; i < 5; i++)
                yield return ThrowAndWait(0.1f, 15f);
            Assume.That(minigame.State, Is.EqualTo(MinigameState.Lost));

            minigame.ApplyConfig(config);
            minigame.Begin();
            yield return null;
            Assert.IsTrue(minigame.Aiming || minigame.State == MinigameState.Active);
            yield return WaitUntil(() => minigame.Aiming, 3f, "Aiming did not start on the retry.");
            Assert.AreEqual(5, minigame.StonesLeft);
            Assert.AreEqual(0, minigame.TotalSkips);
        }

        [UnityTest]
        public IEnumerator HeldPress_FromBeforeAiming_DoesNotThrow()
        {
            // Without a real keyboard the press cannot be held, so this checks the arming rule through its state:
            // aiming starts disarmed, and a throw only comes from a release after a press seen while armed.
            yield return BeginAndWaitToAim();
            Assert.IsFalse(minigame.Charging, "Nothing is charging when aiming starts.");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsTrue(minigame.Aiming, "No throw happens without input.");
            Assert.AreEqual(5, minigame.StonesLeft);
        }

        [UnityTest]
        public IEnumerator ThrowWhileNotAiming_IsIgnored()
        {
            yield return BeginAndWaitToAim();
            minigame.Throw(0.43f, 15f);
            minigame.Throw(0.43f, 15f);
            yield return WaitUntil(() => minigame.Aiming, 10f, "The throw never finished.");
            Assert.AreEqual(4, minigame.StonesLeft, "The second call during the flight used no stone.");
            Assert.AreEqual(3, minigame.TotalSkips);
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
