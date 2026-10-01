using UnityEngine;

namespace Leaving.Player
{
    /// <summary>
    /// Picks the Animator state that matches what the player is doing.
    /// The controller only needs states named Idle, Walk, Jump and Fall; no transitions or parameters.
    /// </summary>
    public class PlayerAnimation : MonoBehaviour
    {
        [SerializeField] PlayerMovement movement;
        [SerializeField] Animator animator;
        [SerializeField] float walkThreshold = 0.1f;

        static readonly int Idle = Animator.StringToHash("Idle");
        static readonly int Walk = Animator.StringToHash("Walk");
        static readonly int Jump = Animator.StringToHash("Jump");
        static readonly int Fall = Animator.StringToHash("Fall");

        int current;

        void Update()
        {
            int next;
            if (!movement.IsGrounded)
                next = movement.VerticalVelocity > 0f ? Jump : Fall;
            else
                next = Mathf.Abs(movement.Velocity) > walkThreshold ? Walk : Idle;

            if (next == current)
                return;

            current = next;
            animator.Play(next);
        }
    }
}
