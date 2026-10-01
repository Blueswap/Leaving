using UnityEngine;

namespace Leaving.Minigames.LeafCatching
{
    /// <summary>
    /// Moves one leaf: steady fall, sine-wave sway and constant wind.
    /// </summary>
    public class LeafMotion : MonoBehaviour
    {
        LeafSpawner owner;
        LeafCatchingConfig config;
        float groundY;
        float baseX;
        float phase;
        float time;

        public void Launch(LeafSpawner owner, LeafCatchingConfig config, Vector3 position, float groundY)
        {
            this.owner = owner;
            this.config = config;
            this.groundY = groundY;
            baseX = position.x;
            phase = Random.value * Mathf.PI * 2f;
            time = 0f;
            transform.position = position;
        }

        void Update()
        {
            time += Time.deltaTime;
            baseX += config.windStrength * Time.deltaTime;

            float sway = Mathf.Sin(time * config.swayFrequency + phase);
            Vector3 position = transform.position;
            position.x = baseX + sway * config.swayAmplitude;
            position.y -= config.fallSpeed * Time.deltaTime;
            transform.position = position;
            transform.rotation = Quaternion.Euler(0f, 0f, sway * 35f);

            if (position.y < groundY)
                owner.Release(this);
        }
    }
}
