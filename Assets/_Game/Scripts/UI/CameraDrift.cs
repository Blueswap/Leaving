using UnityEngine;

namespace Leaving.UI
{
    /// <summary>A very slow sway for a still camera, like someone standing and looking: a breath, not a pan.</summary>
    public class CameraDrift : MonoBehaviour
    {
        [SerializeField] Vector3 reach = new Vector3(0.25f, 0.08f, 0f);
        [SerializeField] float turn = 0.35f;
        [SerializeField] float period = 14f;

        Vector3 restPosition;
        Quaternion restRotation;

        void Start()
        {
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
        }

        void Update()
        {
            float t = Time.unscaledTime * Mathf.PI * 2f / period;
            transform.localPosition = restPosition + new Vector3(Mathf.Sin(t) * reach.x, Mathf.Sin(t * 0.7f + 1f) * reach.y, 0f);
            transform.localRotation = restRotation * Quaternion.Euler(0f, Mathf.Sin(t * 0.5f) * turn, 0f);
        }
    }
}
