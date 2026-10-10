using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Leaving.Cameras
{
    /// <summary>
    /// Switches to a closer shot while the player talks to one speaker.
    /// Steps back for a minigame started from that conversation, so the player can see to play.
    /// </summary>
    public class DialogueCamera : MonoBehaviour
    {
        const int ActivePriority = 10;
        const int IdlePriority = -1;

        [SerializeField] CinemachineCamera shot;
        [SerializeField] Interactable speaker;
        [SerializeField] DialogueBridge dialogue;
        [Tooltip("Optional.")]
        [SerializeField] MinigameController minigames;

        bool talking;
        bool sawDialogue;
        float startedAt;

        void OnEnable() => speaker.Interacted += Begin;
        void OnDisable() => speaker.Interacted -= Begin;

        void Begin()
        {
            talking = true;
            sawDialogue = false;
            startedAt = Time.time;
        }

        void Update()
        {
            if (!talking)
                return;

            bool busy = dialogue.IsBusy;
            if (busy)
                sawDialogue = true;
            // The conversation is over, or it never started.
            else if (sawDialogue || Time.time - startedAt > 1f)
                talking = false;

            bool playing = minigames != null && minigames.IsRunning;
            shot.Priority = talking && busy && !playing ? ActivePriority : IdlePriority;
        }
    }
}
