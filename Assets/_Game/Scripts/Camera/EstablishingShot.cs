using Leaving.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Leaving.Cameras
{
    /// <summary>
    /// Holds a wide shot when the chapter opens, then hands over to the follow camera.
    /// Ends early if the player starts walking.
    /// </summary>
    public class EstablishingShot : MonoBehaviour
    {
        const int ActivePriority = 20;
        const int IdlePriority = -1;

        [SerializeField] CinemachineCamera shot;
        [SerializeField] PlayerMovement player;
        [SerializeField] float holdSeconds = 3f;

        float elapsed;

        void OnEnable() => shot.Priority = ActivePriority;

        void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed < holdSeconds && Mathf.Abs(player.Velocity) < 0.05f)
                return;

            shot.Priority = IdlePriority;
            enabled = false;
        }
    }
}
