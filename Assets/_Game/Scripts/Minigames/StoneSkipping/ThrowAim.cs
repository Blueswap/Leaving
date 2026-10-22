using UnityEngine;

namespace Leaving.Minigames.StoneSkipping
{
    /// <summary>The angle and power the player is setting for the next stone.</summary>
    public sealed class ThrowAim
    {
        readonly StoneSkippingConfig config;

        public float Angle { get; private set; }
        public float Power { get; private set; }
        /// <summary>True once interact has been held for this stone.</summary>
        public bool Charging { get; private set; }

        public ThrowAim(StoneSkippingConfig config)
        {
            this.config = config;
            Reset();
        }

        public void Reset()
        {
            Angle = config.startAngle;
            Power = 0f;
            Charging = false;
        }

        /// <param name="tilt">Up/down input, -1 to 1.</param>
        /// <param name="held">Whether interact is held this frame.</param>
        public void Tick(float deltaTime, float tilt, bool held)
        {
            Angle = Mathf.Clamp(Angle + Mathf.Clamp(tilt, -1f, 1f) * config.angleSpeed * deltaTime, config.minAngle, config.maxAngle);
            if (!held)
                return;
            Charging = true;
            Power = Mathf.Min(1f, Power + config.powerFillRate * deltaTime);
        }
    }
}
