using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// A slow, small rocking about this object's own pivot, so a room never stands quite still: curtains stirring in
    /// a draught, a pendant lamp turning on its flex, a pot plant's leaves. Two sine waves of different lengths, so
    /// the movement never settles into an obvious beat.
    /// </summary>
    public class Sway : MonoBehaviour
    {
        [Tooltip("Largest swing either way, in degrees, about the local Z axis (side to side as the camera sees it).")]
        [SerializeField] float degrees = 1.2f;
        [Tooltip("Seconds for one slow swing.")]
        [SerializeField] float period = 5f;
        [Range(0f, 1f)]
        [SerializeField] float phase;

        Quaternion rest;

        void Awake() => rest = transform.localRotation;

        void Update()
        {
            float t = Time.time / Mathf.Max(period, 0.1f) + phase;
            float angle = degrees * (0.75f * Mathf.Sin(t * Mathf.PI * 2f) + 0.25f * Mathf.Sin(t * Mathf.PI * 2f * 2.7f + 1.3f));
            transform.localRotation = rest * Quaternion.Euler(0f, 0f, angle);
        }
    }
}
