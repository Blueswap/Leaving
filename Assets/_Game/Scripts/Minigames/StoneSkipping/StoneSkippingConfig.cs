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
        [Min(1)] public int stoneCount = 5;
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
        public List<Obstacle> obstacles = new List<Obstacle>();

        /// <summary>A new config with Chapter 2's numbers and obstacle layout.</summary>
        public static StoneSkippingConfig CreateChapter2()
        {
            var config = CreateInstance<StoneSkippingConfig>();
            config.obstacles = new List<Obstacle>
            {
                Obstacle.Rock(4f, 0.6f),
                Obstacle.Branch(7.4f, 0.18f, 0.09f),
                Obstacle.Driftwood(12f, 1.4f)
            };
            return config;
        }

        /// <summary>
        /// A new config with Chapter 4's numbers: the river high and fast, three stones, a narrower good angle, more
        /// in the water, and no demonstration. The targets come down with the stones so the round stays winnable.
        /// </summary>
        public static StoneSkippingConfig CreateChapter4()
        {
            var config = CreateInstance<StoneSkippingConfig>();
            config.stoneCount = 3;
            config.targetTotal = 8;
            config.singleThrowWin = 4;
            config.companionDemo = false;
            config.angleTolerance = 16f;
            config.waterSpeed = 1.6f;
            config.obstacles = new List<Obstacle>
            {
                Obstacle.Rock(3.4f, 0.5f),
                Obstacle.Branch(6.2f, 0.2f, 0.1f),
                Obstacle.Driftwood(9f, 1.2f),
                Obstacle.Rock(11.5f, 0.7f),
                Obstacle.Driftwood(15f, 1f)
            };
            return config;
        }
    }
}
