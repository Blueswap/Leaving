using Leaving.Dialogue;
using UnityEngine;

namespace Leaving.Player
{
    /// <summary>
    /// A character you can talk to. While its conversation runs it turns to face the narrator and plays its Talk
    /// state; when the conversation ends it settles back to Idle and its own way of facing.
    /// </summary>
    public class Speaker : MonoBehaviour
    {
        static readonly int Idle = Animator.StringToHash("Idle");
        static readonly int Talk = Animator.StringToHash("Talk");

        [SerializeField] Interactable interactable;
        [SerializeField] DialogueBridge dialogue;
        [SerializeField] Animator animator;
        [Tooltip("The rig root; its X scale sets which way the character faces.")]
        [SerializeField] Transform rig;

        PlayerMovement player;
        Vector3 restScale;
        bool talking, sawDialogue;
        float startedAt;
        int playing = -1;

        public bool IsTalking => talking;

        void Awake() => restScale = rig.localScale;

        void OnEnable() => interactable.Interacted += Begin;
        void OnDisable() => interactable.Interacted -= Begin;

        void Begin()
        {
            talking = true;
            sawDialogue = false;
            startedAt = Time.time;
            if (player == null)
                player = FindAnyObjectByType<PlayerMovement>();
            if (dialogue == null)
                dialogue = FindAnyObjectByType<DialogueBridge>();
        }

        void Update()
        {
            if (talking)
            {
                bool busy = dialogue != null && dialogue.IsBusy;
                if (busy)
                    sawDialogue = true;
                else if (sawDialogue || Time.time - startedAt > 1f)
                    talking = false;
            }

            Vector3 scale = restScale;
            if (talking && player != null)
            {
                // Face the narrator, keeping size.
                float side = Mathf.Sign(player.transform.position.x - transform.position.x);
                scale.x = Mathf.Abs(restScale.x) * (side == 0f ? 1f : side);
            }
            rig.localScale = Vector3.Lerp(rig.localScale, scale, 1f - Mathf.Exp(-Time.deltaTime * 14f));

            int wanted = talking ? Talk : Idle;
            if (animator != null && wanted != playing && animator.HasState(0, wanted))
            {
                animator.CrossFade(wanted, 0.2f);
                playing = wanted;
            }
        }
    }
}
