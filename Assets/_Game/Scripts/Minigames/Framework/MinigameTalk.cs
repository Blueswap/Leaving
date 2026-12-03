using System;
using System.Collections.Generic;
using Leaving.Dialogue;
using UnityEngine;

namespace Leaving.Minigames
{
    /// <summary>
    /// Turns a minigame's talk events into asides: the event "catch" from a minigame whose config has the talk
    /// prefix "Ch1_Leaves" speaks the node Ch1_Leaves_catch. Asides end when a minigame finishes.
    /// </summary>
    public class MinigameTalk : MonoBehaviour
    {
        [SerializeField] MinigameController controller;
        [SerializeField] AsideChannel channel;

        readonly Dictionary<MinigameBase, Action<string>> talkHandlers = new Dictionary<MinigameBase, Action<string>>();

        void OnEnable()
        {
            foreach (MinigameBase each in controller.AllMinigames())
            {
                MinigameBase game = each;
                Action<string> handler = eventName => HandleTalk(game, eventName);
                talkHandlers[game] = handler;
                game.OnTalk += handler;
                game.OnFinished += HandleFinished;
            }
        }

        void OnDisable()
        {
            foreach (KeyValuePair<MinigameBase, Action<string>> pair in talkHandlers)
            {
                pair.Key.OnTalk -= pair.Value;
                pair.Key.OnFinished -= HandleFinished;
            }
            talkHandlers.Clear();
        }

        void HandleTalk(MinigameBase game, string eventName)
        {
            // The minigame that spoke is not always the one begun last, so use its own config.
            MinigameConfig config = controller.ConfigFor(game);
            if (config == null || string.IsNullOrEmpty(config.talkPrefix))
                return;
            channel.Say($"{config.talkPrefix}_{eventName}");
        }

        void HandleFinished(bool won) => channel.Clear();
    }
}
