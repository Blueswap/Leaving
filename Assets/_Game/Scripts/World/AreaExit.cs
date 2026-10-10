using Leaving.Player;
using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// Sits beside an Interactable at the edge of an area. Interacting travels to another area.
    /// </summary>
    [RequireComponent(typeof(Interactable))]
    public class AreaExit : MonoBehaviour
    {
        [SerializeField] AreaManager manager;
        [SerializeField] Area target;
        [Tooltip("Where the player appears in the target area, in world X.")]
        [SerializeField] float arrivalX;

        Interactable interactable;

        public Area Target => target;
        public float ArrivalX => arrivalX;

        void Awake() => interactable = GetComponent<Interactable>();
        void OnEnable() => interactable.Interacted += Go;
        void OnDisable() => interactable.Interacted -= Go;

        void Go() => manager.Travel(target, arrivalX);
    }
}
