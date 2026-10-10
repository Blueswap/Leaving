using Leaving.Dialogue;
using Leaving.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Leaving.Player
{
    /// <summary>
    /// Finds the nearest Interactable, shows its prompt, and triggers it on the interact action.
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] DialogueBridge dialogue;
        [SerializeField] InteractPrompt prompt;

        InputAction interact;
        float busyUntil;

        void Awake()
        {
            interact = actions.FindAction("Player/Interact", true);
        }

        void OnEnable()
        {
            interact.Enable();
        }

        void OnDisable()
        {
            if (prompt != null)
                prompt.Hide();
        }

        void Update()
        {
            if (dialogue != null && dialogue.IsBusy)
            {
                // Keep the press that closes a conversation from reopening it.
                busyUntil = Time.time + 0.25f;
                prompt.Hide();
                return;
            }

            Interactable target = FindNearest();
            if (target == null || Time.time < busyUntil)
            {
                prompt.Hide();
                return;
            }

            prompt.Show(target.Prompt, target.PromptPosition);

            if (!interact.WasPressedThisFrame())
                return;

            target.Interact();
            if (dialogue != null && !string.IsNullOrEmpty(target.YarnNode))
                dialogue.StartNode(target.YarnNode);
        }

        Interactable FindNearest()
        {
            // Distance along X only: the player walks on one plane and props sit behind it.
            Interactable nearest = null;
            float best = float.MaxValue;
            foreach (Interactable candidate in Interactable.All)
            {
                float distance = Mathf.Abs(candidate.transform.position.x - transform.position.x);
                if (distance > candidate.Radius || distance >= best)
                    continue;

                best = distance;
                nearest = candidate;
            }
            return nearest;
        }
    }
}
