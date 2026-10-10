using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// One place within a chapter. Sits on the root of everything that belongs to the place;
    /// the AreaManager keeps only the current area's root active.
    /// </summary>
    public class Area : MonoBehaviour
    {
        [SerializeField] string displayName;
        [Tooltip("Walkable range, in world X.")]
        [SerializeField] float minX = -14f;
        [SerializeField] float maxX = 14f;

        public string DisplayName => displayName;
        public float MinX => minX;
        public float MaxX => maxX;

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Vector3 position = transform.position;
            Gizmos.DrawLine(new Vector3(minX, position.y, 0f), new Vector3(minX, position.y + 4f, 0f));
            Gizmos.DrawLine(new Vector3(maxX, position.y, 0f), new Vector3(maxX, position.y + 4f, 0f));
        }
    }
}
