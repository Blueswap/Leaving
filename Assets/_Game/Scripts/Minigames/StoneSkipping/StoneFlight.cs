using System;
using System.Collections;
using UnityEngine;

namespace Leaving.Minigames.StoneSkipping
{
    /// <summary>
    /// Moves a stone along a resolved throw over the water, with a splash at each touch.
    /// Path X is added to a world origin; heights are above the water.
    /// </summary>
    public class StoneFlight : MonoBehaviour
    {
        const float DropLength = 0.6f;
        const float DropDuration = 0.25f;

        [SerializeField] Transform stone;
        [SerializeField] ParticleSystem splash;
        [SerializeField] float waterY;
        [Tooltip("World Z of the line the stone flies along, over the water.")]
        [SerializeField] float flightZ = 4.5f;
        [SerializeField] int splashParticles = 14;

        public bool Flying { get; private set; }

        /// <summary>Raised at each touch of the water, with the world position.</summary>
        public event Action<Vector3> Touched;

        void Awake() => stone.gameObject.SetActive(false);

        /// <summary>Where a stone leaves the hand: over the flight line, at a height above the water.</summary>
        public Vector3 LaunchPoint(float worldX, float height) => new Vector3(worldX, waterY + height, flightZ);

        public IEnumerator Fly(ThrowResult result, float worldOriginX)
        {
            Flying = true;
            stone.gameObject.SetActive(true);

            if (result.Arcs.Count == 0)
            {
                // No skips: the stone drops in just past the hand.
                var drop = new StoneArc(result.StopX, result.StopX + DropLength, 1f, 0.1f, DropDuration);
                yield return FlyArc(drop, worldOriginX, 1f);
                Splash(Position(drop, worldOriginX, 1f));
            }

            for (int i = 0; i < result.Arcs.Count; i++)
            {
                bool last = i == result.Arcs.Count - 1;
                float fraction = last ? result.LastArcFraction : 1f;
                yield return FlyArc(result.Arcs[i], worldOriginX, fraction);
                // The final touch on a rock or driftwood is a stop, not a skip; a branch stop is mid-air.
                bool skipped = !last || result.End == ThrowEnd.Sank;
                if (fraction >= 1f && skipped)
                {
                    Vector3 point = Position(result.Arcs[i], worldOriginX, 1f);
                    Splash(point);
                    Touched?.Invoke(point);
                }
            }

            stone.gameObject.SetActive(false);
            Flying = false;
        }

        IEnumerator FlyArc(StoneArc arc, float worldOriginX, float fraction)
        {
            float duration = arc.Duration * fraction;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                stone.position = Position(arc, worldOriginX, time / arc.Duration);
                yield return null;
            }
            stone.position = Position(arc, worldOriginX, fraction);
        }

        Vector3 Position(StoneArc arc, float worldOriginX, float s) =>
            new Vector3(worldOriginX + Mathf.Lerp(arc.StartX, arc.EndX, s), waterY + arc.HeightAt(s), flightZ);

        void Splash(Vector3 point)
        {
            if (splash == null)
                return;
            splash.transform.position = point;
            splash.Emit(splashParticles);
        }
    }
}
