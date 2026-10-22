using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames.MapTracing
{
    /// <summary>
    /// Scores a drawn trace against a route: how much of it stays near the guide, and how far along the
    /// waypoints it has got, in order.
    /// </summary>
    public sealed class TraceScore
    {
        readonly IReadOnlyList<Vector2> route;
        readonly float tolerance;
        int inside;

        public int SampleCount { get; private set; }
        /// <summary>Index of the waypoint still to reach; equals the waypoint count once finished.</summary>
        public int NextWaypoint { get; private set; }
        public bool Finished => NextWaypoint >= route.Count;
        public float Accuracy => SampleCount == 0 ? 0f : (float)inside / SampleCount;

        public TraceScore(IReadOnlyList<Vector2> route, float tolerance)
        {
            this.route = route;
            this.tolerance = tolerance;
        }

        public void AddSample(Vector2 point)
        {
            SampleCount++;
            if (DistanceToRoute(route, point) <= tolerance)
                inside++;
            if (!Finished && Vector2.Distance(point, route[NextWaypoint]) <= tolerance)
                NextWaypoint++;
        }

        /// <summary>Distance from a point to the nearest part of the guide.</summary>
        public static float DistanceToRoute(IReadOnlyList<Vector2> route, Vector2 point)
        {
            if (route.Count == 1)
                return Vector2.Distance(point, route[0]);

            float best = float.MaxValue;
            for (int i = 1; i < route.Count; i++)
            {
                Vector2 a = route[i - 1], b = route[i];
                Vector2 along = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, along) / along.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(point, a + along * t));
            }
            return best;
        }
    }
}
