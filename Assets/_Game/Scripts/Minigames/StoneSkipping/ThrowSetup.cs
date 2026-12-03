using System;
using System.Collections.Generic;

namespace Leaving.Minigames.StoneSkipping
{
    /// <summary>What is in the river for one throw.</summary>
    [Serializable]
    public class ThrowSetup
    {
        public List<Obstacle> obstacles = new List<Obstacle>();

        public ThrowSetup() { }

        public ThrowSetup(params Obstacle[] obstacles) => this.obstacles = new List<Obstacle>(obstacles);
    }
}
