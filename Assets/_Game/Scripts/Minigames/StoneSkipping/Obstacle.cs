using System;
using UnityEngine;

namespace Leaving.Minigames.StoneSkipping
{
    public enum ObstacleKind
    {
        Rock,
        Driftwood,
        Branch
    }

    /// <summary>
    /// Something in the river that can stop a skipping stone. X values are measured from the player's throw spot.
    /// </summary>
    [Serializable]
    public class Obstacle
    {
        public ObstacleKind kind;
        [Tooltip("Centre along the river. Driftwood uses Start X instead.")]
        public float x;
        public float width = 0.6f;
        [Tooltip("Driftwood only: centre when the minigame's clock is zero.")]
        public float startX;
        [Tooltip("Branch only: height of its top above the water.")]
        public float top;

        public static Obstacle Rock(float x, float width) =>
            new Obstacle { kind = ObstacleKind.Rock, x = x, width = width };

        public static Obstacle Driftwood(float startX, float width) =>
            new Obstacle { kind = ObstacleKind.Driftwood, startX = startX, width = width };

        public static Obstacle Branch(float x, float width, float top) =>
            new Obstacle { kind = ObstacleKind.Branch, x = x, width = width, top = top };
    }
}
