using System.Collections.Generic;
using Leaving.Minigames.MapTracing;
using NUnit.Framework;
using UnityEngine;

namespace Leaving.Tests
{
    /// <summary>The map-tracing rules, without a scene.</summary>
    public class MapTracingRulesTests
    {
        MapTracingConfig config;

        [SetUp]
        public void Make() => config = MapTracingConfig.CreateChapter3();

        [TearDown]
        public void Destroy() => Object.DestroyImmediate(config);

        IReadOnlyList<Vector2> Route => config.route;

        TracePen Pen(Vector2 start) => new TracePen(start, config.penSpeed, config.sampleSpacing);

        // ---------------------------------------------------------------- distance

        [Test]
        public void Distance_IsZeroOnTheLine_AndPerpendicularOffIt()
        {
            Vector2 a = Route[0], b = Route[1];
            Vector2 middle = (a + b) * 0.5f;
            Assert.AreEqual(0f, TraceScore.DistanceToRoute(Route, middle), 1e-3f);
            Assert.AreEqual(30f, TraceScore.DistanceToRoute(Route, new Vector2(150f, 670f)), 1e-3f);
            Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized;
            Assert.AreEqual(20f, TraceScore.DistanceToRoute(Route, middle - normal * 20f), 1e-2f);
        }

        [Test]
        public void Distance_BeyondASegmentEnd_IsToThatEnd()
        {
            Assert.AreEqual(50f, TraceScore.DistanceToRoute(Route, new Vector2(1070f, 170f)), 1e-3f);
        }

        // ---------------------------------------------------------------- score

        [Test]
        public void Accuracy_CountsSamplesWithinTolerance_AndIsZeroWithNone()
        {
            var score = new TraceScore(Route, config.tolerance);
            Assert.AreEqual(0f, score.Accuracy);
            Assert.AreEqual(0, score.SampleCount);
            score.AddSample(new Vector2(150f, 640f));
            score.AddSample(new Vector2(150f, 669f));
            score.AddSample(new Vector2(150f, 671f));
            Assert.AreEqual(3, score.SampleCount);
            Assert.AreEqual(2f / 3f, score.Accuracy, 1e-4f);
        }

        [Test]
        public void Progress_AdvancesInOrder()
        {
            var score = new TraceScore(Route, config.tolerance);
            score.AddSample(Route[0]);
            score.AddSample(Route[1]);
            Assert.AreEqual(2, score.NextWaypoint);
            Assert.IsFalse(score.Finished);
        }

        [Test]
        public void Progress_CannotSkipAWaypoint()
        {
            var score = new TraceScore(Route, config.tolerance);
            score.AddSample(Route[0]);
            score.AddSample(new Vector2(1040f, 210f));
            Assert.AreEqual(1, score.NextWaypoint);
            Assert.IsFalse(score.Finished);
        }

        [Test]
        public void Finished_OnlyAtTheLastWaypoint()
        {
            var score = new TraceScore(Route, config.tolerance);
            foreach (Vector2 waypoint in Route)
                score.AddSample(waypoint);
            Assert.IsTrue(score.Finished);
            Assert.AreEqual(5, score.NextWaypoint);
        }

        // ---------------------------------------------------------------- pen

        [Test]
        public void Pen_MovesAtSpeed_ScaledByInput()
        {
            TracePen pen = Pen(new Vector2(600f, 400f));
            pen.Move(new Vector2(1f, 0f), 0.5f);
            Assert.AreEqual(760f, pen.Position.x, 1e-3f);
            Assert.AreEqual(400f, pen.Position.y, 1e-3f);
            pen.Move(new Vector2(0.5f, 0f), 1f);
            Assert.AreEqual(920f, pen.Position.x, 1e-3f);
        }

        [Test]
        public void Pen_StaysOnTheSheet()
        {
            TracePen pen = Pen(new Vector2(600f, 400f));
            pen.Move(new Vector2(-1f, 0f), 10f);
            Assert.AreEqual(0f, pen.Position.x, 1e-3f);
            pen.MoveTo(new Vector2(5000f, -300f));
            Assert.AreEqual(new Vector2(MapTracingConfig.SheetWidth, 0f), pen.Position);
        }

        [Test]
        public void LongMove_IsSampledEverySpacing_IncludingTheEnd()
        {
            TracePen pen = Pen(new Vector2(600f, 400f));
            pen.Drawing = true;
            pen.Move(Vector2.zero, 0f); // takes the starting sample
            IReadOnlyList<Vector2> samples = pen.MoveTo(new Vector2(660f, 400f));
            Assert.AreEqual(10, samples.Count);
            Assert.AreEqual(660f, samples[samples.Count - 1].x, 1e-3f);
            for (int i = 1; i < samples.Count; i++)
                Assert.AreEqual(6f, samples[i].x - samples[i - 1].x, 1e-3f);
        }

        [Test]
        public void LiftedMoves_YieldNoSamples()
        {
            TracePen pen = Pen(new Vector2(600f, 400f));
            pen.Drawing = false;
            Assert.AreEqual(0, pen.Move(new Vector2(1f, 0f), 1f).Count);
            Assert.AreEqual(0, pen.MoveTo(new Vector2(100f, 100f)).Count);
        }

        // ---------------------------------------------------------------- Chapter 3

        [Test]
        public void Chapter3_FollowingTheRoute_Wins()
        {
            var score = new TraceScore(Route, config.tolerance);
            TracePen pen = Pen(Route[0]);
            pen.Drawing = true;
            foreach (Vector2 sample in pen.Move(Vector2.zero, 0f))
                score.AddSample(sample);
            for (int i = 1; i < Route.Count; i++)
                foreach (Vector2 sample in pen.MoveTo(Route[i]))
                    score.AddSample(sample);
            Assert.IsTrue(score.Finished);
            Assert.GreaterOrEqual(score.Accuracy, 0.99f);
        }

        [Test]
        public void Chapter3_AWavyTrace_FinishesBelowSeventyPercent()
        {
            var score = new TraceScore(Route, config.tolerance);
            TracePen pen = Pen(Route[0]);
            pen.Drawing = true;
            foreach (Vector2 sample in pen.Move(Vector2.zero, 0f))
                score.AddSample(sample);
            foreach (Vector2 point in WavyPoints(Route))
                foreach (Vector2 sample in pen.MoveTo(point))
                    score.AddSample(sample);
            Assert.IsTrue(score.Finished);
            Assert.Less(score.Accuracy, 0.7f);
        }

        /// <summary>
        /// Points zig-zagging 90 either side of the route, eight per segment, ending exactly on each waypoint so the
        /// route is still finished in order.
        /// </summary>
        public static List<Vector2> WavyPoints(IReadOnlyList<Vector2> route)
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
