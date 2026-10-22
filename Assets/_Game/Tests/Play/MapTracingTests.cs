using System.Collections;
using System.Collections.Generic;
using Leaving.Minigames;
using Leaving.Minigames.MapTracing;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using static Leaving.Tests.PlayTestUtility;

namespace Leaving.Tests
{
    /// <summary>The map-tracing minigame built in memory, without its HUD.</summary>
    public class MapTracingTests
    {
        const string InputPath = "Assets/_Game/Input/LeavingInput.inputactions";

        GameObject root;
        MapTracingMinigame minigame;
        MapTracingConfig config;

        [UnitySetUp]
        public IEnumerator Build()
        {
            root = new GameObject("MapTest");
            root.SetActive(false);
            minigame = root.AddComponent<MapTracingMinigame>();
            SetField(minigame, "actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath));
            config = MapTracingConfig.CreateChapter3();
            root.SetActive(true);
            yield return null;
        }

        [TearDown]
        public void Destroy()
        {
            Object.Destroy(root);
            Object.DestroyImmediate(config);
        }

        void Begin()
        {
            minigame.ApplyConfig(config);
            minigame.Begin();
        }

        [Test]
        public void DrawingTheRoute_Wins()
        {
            Begin();
            foreach (Vector2 waypoint in config.route)
                minigame.DrawTo(waypoint);
            Assert.AreEqual(MinigameState.Won, minigame.State);
            Assert.AreEqual(TraceResult.Won, minigame.Result);
            Assert.GreaterOrEqual(minigame.Accuracy, 0.99f);
        }

        [Test]
        public void AWavyTrace_LosesOnAccuracy()
        {
            Begin();
            foreach (Vector2 point in WavyPoints(config.route))
                minigame.DrawTo(point);
            Assert.AreEqual(MinigameState.Lost, minigame.State);
            Assert.AreEqual(TraceResult.LowAccuracy, minigame.Result);
        }

        [UnityTest]
        public IEnumerator DoingNothing_LosesWhenTimeRunsOut()
        {
            config.timeLimit = 0.5f;
            Begin();
            yield return new WaitForSeconds(1.5f);
            Assert.AreEqual(MinigameState.Lost, minigame.State);
            Assert.AreEqual(TraceResult.TimeUp, minigame.Result);
        }

        [UnityTest]
        public IEnumerator HeldPress_FromBeforeTheStart_DoesNotDraw()
        {
            Begin();
            yield return new WaitForSeconds(0.3f);
            Assert.IsFalse(minigame.Drawing);
            Assert.AreEqual(0, minigame.SampleCount);
            Assert.AreEqual(MinigameState.Active, minigame.State);
        }

        [Test]
        public void SegmentsAreRaised_ForEachDrawnStretch()
        {
            Begin();
            int segments = 0;
            minigame.OnSegment += (from, to) => segments++;
            minigame.DrawTo(new Vector2(210f, 640f));
            Assert.AreEqual(10, segments);
        }

        [UnityTest]
        public IEnumerator SecondBegin_StartsAFreshTrace()
        {
            config.timeLimit = 0.5f;
            Begin();
            minigame.DrawTo(config.route[1]);
            minigame.DrawTo(new Vector2(1100f, 750f));
            yield return new WaitForSeconds(1.5f);
            Assume.That(minigame.State, Is.EqualTo(MinigameState.Lost));

            Begin();
            Assert.AreEqual(0, minigame.SampleCount);
            Assert.AreEqual(config.route[0], minigame.PenPosition);
            Assert.AreEqual(config.timeLimit, minigame.TimeRemaining, 1e-4f);
            Assert.AreEqual(TraceResult.None, minigame.Result);
        }

        [Test]
        public void PlayerCannotMove() => Assert.IsFalse(minigame.PlayerCanMove);

        /// <summary>Zig-zags 90 either side of the route, ending on each waypoint (as in MapTracingRulesTests).</summary>
        static List<Vector2> WavyPoints(IReadOnlyList<Vector2> route)
        {
            var points = new List<Vector2>();
            for (int i = 1; i < route.Count; i++)
            {
                Vector2 a = route[i - 1], b = route[i];
                Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized;
                for (int k = 1; k < 8; k++)
                    points.Add(Vector2.Lerp(a, b, k / 8f) + normal * (k % 2 == 0 ? -90f : 90f));
                points.Add(b);
            }
            return points;
        }
    }
}
