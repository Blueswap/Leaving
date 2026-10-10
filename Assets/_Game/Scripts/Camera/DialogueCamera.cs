using Leaving.Dialogue;
using Leaving.Minigames;
using Leaving.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Leaving.Cameras
{
    /// <summary>
    /// Switches to a closer shot while the player talks to one speaker.
    /// Steps back when that conversation starts a minigame and stays back until the conversation ends:
    /// the player can walk during a minigame, so the fixed shot may no longer have them in frame.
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
        bool sawMinigame;
        float startedAt;

        void OnEnable() => speaker.Interacted += Begin;
        void OnDisable() => speaker.Interacted -= Begin;

        void Begin()
        {
            talking = true;
            sawDialogue = false;
            sawMinigame = false;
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

            if (minigames != null && minigames.IsRunning)
                sawMinigame = true;

            shot.Priority = talking && busy && !sawMinigame ? ActivePriority : IdlePriority;
        }
    }
}
