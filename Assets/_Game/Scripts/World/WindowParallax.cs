using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// The view through a window, in layers: as the camera moves, each layer slides the same way by its own amount,
    /// as a real view through an opening does (the sky, farthest, follows the eye most; things just outside the
    /// glass hardly move against the frame), so the flat painted view behaves like a deep one.
    /// The layers are wider and taller than the glass and clipped to it by a sprite mask, so no edge ever shows.
    /// </summary>
    public class WindowParallax : MonoBehaviour
    {
        [Tooltip("Layers from far to near.")]
        [SerializeField] Transform[] layers;
        [Tooltip("How far each layer moves with the camera, per unit the camera moves (0 = fixed to the glass).")]
        [SerializeField] float[] depths;
        [Tooltip("The most a layer may move from its rest position, so its edges stay behind the frame.")]
        [SerializeField] Vector2 maxShift = new Vector2(0.6f, 0.2f);

        Vector3[] rest;
        Camera view;

        void Awake()
        {
            rest = new Vector3[layers.Length];
            for (int i = 0; i < layers.Length; i++)
                rest[i] = layers[i].localPosition;
        }

        void LateUpdate()
        {
            if (view == null)
                view = Camera.main;
            if (view == null)
                return;
            // Where the camera is relative to the window, in the window's own space.
            Vector3 offset = transform.InverseTransformPoint(view.transform.position);
            for (int i = 0; i < layers.Length; i++)
            {
                var shift = new Vector2(Mathf.Clamp(offset.x * depths[i], -maxShift.x, maxShift.x),
                    Mathf.Clamp(offset.y * depths[i] * 0.6f, -maxShift.y, maxShift.y));
                layers[i].localPosition = rest[i] + (Vector3)shift;
            }
        }
    }
}
