using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames.StoneSkipping
{
    [CreateAssetMenu(menuName = "Leaving/Minigames/Stone Skipping Config", fileName = "StoneSkipping_Ch")]
    public class StoneSkippingConfig : MinigameConfig
    {
        [Header("Scoring")]
        [Min(1)] public int maxSkips = 7;
        [Min(1)] public int targetTotal = 12;
        [Min(1)] public int singleThrowWin = 4;
        public bool companionDemo = true;

        [Header("Aim, in degrees")]
        public float startAngle = 15f;
        public float minAngle = 5f;
        public float maxAngle = 45f;
        [Tooltip("Degrees per second while up or down is held.")]
        public float angleSpeed = 30f;
        public float idealAngle = 15f;
        [Tooltip("Degrees either side of the ideal angle at which a throw stops skipping.")]
        [Min(0.1f)] public float angleTolerance = 25f;
        [Tooltip("Power gained per second while interact is held. Power stops at 1.")]
        [Min(0.01f)] public float powerFillRate = 0.8f;

        [Header("Path, in world units")]
        public float minFirstArc = 1.5f;
        public float maxFirstArc = 3.5f;
        [Range(0.1f, 0.99f)] public float decay = 0.8f;
        [Tooltip("Height of the hand above the water when the stone leaves it.")]
        public float launchHeight = 1f;
        [Min(0.1f)] public float stoneSpeed = 7f;

        [Header("River")]
        [Tooltip("Driftwood speed along the river, units per second.")]
        public float waterSpeed = 0.6f;
        [Tooltip("Driftwood wraps between these, measured from the throw spot.")]
        public float driftMinX = 0f;
        public float driftMaxX = 16f;
        [Tooltip("Always three: the obstacles in the river for each throw, in order.")]
        public List<ThrowSetup> throws = new List<ThrowSetup>();

        public const int ThrowCount = 3;

        /// <summary>Whether these scores, one per throw, win: the total reaches the target, or one throw is long enough.</summary>
        public bool Judge(int[] scores)
        {
            int total = 0;
            foreach (int score in scores)
            {
                if (score >= singleThrowWin)
                    return true;
                total += score;
            }
            return total >= targetTotal;
        }

        /// <summary>A new config with Chapter 2's numbers and three obstacle layouts.</summary>
        public static StoneSkippingConfig CreateChapter2()
        {
            var config = CreateInstance<StoneSkippingConfig>();
            config.talkPrefix = "Ch2_Stones";
            config.ApplyChapter2();
            return config;
        }

        /// <summary>
        /// A new config with Chapter 4's numbers: the river high and fast, a narrower good angle, one more obstacle in
        /// every layout, and no demonstration.
        /// </summary>
        public static StoneSkippingConfig CreateChapter4()
        {
            var config = CreateInstance<StoneSkippingConfig>();
            config.talkPrefix = "Ch4_Stones";
            config.ApplyChapter4();
            return config;
        }

        /// <summary>Sets Chapter 2's scoring and layouts, leaving the shared aim and path numbers alone.</summary>
        public void ApplyChapter2()
        {
            maxSkips = 7;
            targetTotal = 7;
            singleThrowWin = 4;
            companionDemo = true;
            angleTolerance = 25f;
            waterSpeed = 0.6f;
            throws = new List<ThrowSetup>
            {
                new ThrowSetup(Obstacle.Rock(4f, 0.6f)),
                new ThrowSetup(Obstacle.Driftwood(6f, 1.4f), Obstacle.Driftwood(12f, 1.2f)),
                new ThrowSetup(Obstacle.Branch(5.5f, 0.18f, 0.09f), Obstacle.Rock(9f, 0.6f), Obstacle.Rock(12.5f, 0.5f))
            };
        }

        /// <summary>Sets Chapter 4's scoring and layouts: Chapter 2's, each with one more obstacle, harder water.</summary>
        public void ApplyChapter4()
        {
            maxSkips = 7;
            targetTotal = 6;
            singleThrowWin = 4;
            companionDemo = false;
            angleTolerance = 16f;
            waterSpeed = 1.6f;
            throws = new List<ThrowSetup>
            {
                new ThrowSetup(Obstacle.Rock(4f, 0.6f), Obstacle.Rock(8f, 0.5f)),
                new ThrowSetup(Obstacle.Driftwood(6f, 1.4f), Obstacle.Driftwood(12f, 1.2f), Obstacle.Rock(3.4f, 0.5f)),
                new ThrowSetup(Obstacle.Branch(5.5f, 0.18f, 0.09f), Obstacle.Rock(9f, 0.6f), Obstacle.Rock(12.5f, 0.5f),
                    Obstacle.Driftwood(15f, 1f))
            };
        }
    }
}
