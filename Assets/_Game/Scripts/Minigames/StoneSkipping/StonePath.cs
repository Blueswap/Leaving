using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames.StoneSkipping
{
    public enum ThrowEnd
    {
        Sank,
        Rock,
        Driftwood,
        Branch
    }

    /// <summary>One hop of the stone, from one touch of the water (or the hand) to the next.</summary>
    public readonly struct StoneArc
    {
        public readonly float StartX;
        public readonly float EndX;
        public readonly float StartHeight;
        public readonly float Peak;
        public readonly float Duration;

        public StoneArc(float startX, float endX, float startHeight, float peak, float duration)
        {
            StartX = startX;
            EndX = endX;
            StartHeight = startHeight;
            Peak = peak;
            Duration = duration;
        }

        /// <summary>Height above the water at fraction s (0 to 1) of the arc.</summary>
        public float HeightAt(float s) => Mathf.Lerp(StartHeight, 0f, s) + 4f * Peak * s * (1f - s);
    }

    public sealed class ThrowResult
    {
        public IReadOnlyList<StoneArc> Arcs { get; }
        public int Score { get; }
        public ThrowEnd End { get; }
        /// <summary>Where the stone stopped, along the river.</summary>
        public float StopX { get; }
        /// <summary>How much of the last arc is flown: 1, or less when a branch knocks the stone down mid-arc.</summary>
        public float LastArcFraction { get; }

        public ThrowResult(IReadOnlyList<StoneArc> arcs, int score, ThrowEnd end, float stopX, float lastArcFraction)
        {
            Arcs = arcs;
            Score = score;
            End = end;
            StopX = stopX;
            LastArcFraction = lastArcFraction;
        }
    }

    /// <summary>
    /// Works out where a throw goes and what stops it. X is measured from the player's throw spot; time is the
    /// minigame's clock, which also moves the driftwood.
    /// </summary>
    public static class StonePath
    {
        /// <summary>Where a throw goes through this throw's obstacles. Clock is the minigame's clock at release.</summary>
        public static ThrowResult Resolve(float power, float angle, StoneSkippingConfig config, IReadOnlyList<Obstacle> obstacles,
            float clock, float startOffset = 0f)
        {
            float quality = SkipThrow.Quality(angle, config.idealAngle, config.angleTolerance);
            int skips = SkipThrow.Skips(power, quality, config.maxSkips);

            var arcs = new List<StoneArc>();
            float firstArc = Mathf.Lerp(config.minFirstArc, config.maxFirstArc, power);
            float firstPeak = firstArc * Mathf.Tan(angle * Mathf.Deg2Rad) / 4f;
            float x = startOffset;
            float time = clock;

            for (int i = 0; i < skips; i++)
            {
                float scale = Mathf.Pow(config.decay, i);
                float length = firstArc * scale;
                var arc = new StoneArc(x, x + length, i == 0 ? config.launchHeight : 0f, firstPeak * scale, length / config.stoneSpeed);
                arcs.Add(arc);

                // A branch can knock the stone down mid-air. The nearest one along the arc wins.
                float blockedAt = float.MaxValue;
                foreach (Obstacle obstacle in obstacles)
                {
                    if (obstacle.kind != ObstacleKind.Branch || obstacle.x < arc.StartX || obstacle.x > arc.EndX)
                        continue;
                    float s = (obstacle.x - arc.StartX) / length;
                    if (arc.HeightAt(s) < obstacle.top && s < blockedAt)
                        blockedAt = s;
                }
                if (blockedAt < float.MaxValue)
                    return new ThrowResult(arcs, i, ThrowEnd.Branch, Mathf.Lerp(arc.StartX, arc.EndX, blockedAt), blockedAt);

                time += arc.Duration;
                foreach (Obstacle obstacle in obstacles)
                {
                    float centre = obstacle.kind == ObstacleKind.Driftwood ? DriftwoodX(obstacle, time, config) : obstacle.x;
                    if (Mathf.Abs(arc.EndX - centre) <= obstacle.width * 0.5f)
                        return new ThrowResult(arcs, i, EndFor(obstacle.kind), arc.EndX, 1f);
                }
                x = arc.EndX;
            }
            return new ThrowResult(arcs, skips, ThrowEnd.Sank, x, 1f);
        }

        /// <summary>Where a piece of driftwood is at a time on the minigame's clock.</summary>
        public static float DriftwoodX(Obstacle driftwood, float time, StoneSkippingConfig config)
        {
            float range = config.driftMaxX - config.driftMinX;
            float offset = (driftwood.startX + config.waterSpeed * time - config.driftMinX) % range;
            if (offset < 0f)
                offset += range;
            return config.driftMinX + offset;
        }

        static ThrowEnd EndFor(ObstacleKind kind) => kind switch
        {
            ObstacleKind.Rock => ThrowEnd.Rock,
            ObstacleKind.Driftwood => ThrowEnd.Driftwood,
            _ => ThrowEnd.Branch
        };
    }
}
