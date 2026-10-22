using System;
using System.Collections.Generic;
using Leaving.Core;
using UnityEngine;

namespace Leaving.Minigames
{
    /// <summary>A minigame a chapter can start by name, with the config it runs with.</summary>
    [Serializable]
    public class MinigameEntry
    {
        public string id;
        public MinigameBase minigame;
        public MinigameConfig config;
    }

    /// <summary>
    /// One per chapter scene. Hands a minigame its config, starts it, and sets the chapter's
    /// minigame-complete flag on a win. The chapter's default minigame runs when no name is given;
    /// named entries let one chapter hold more than one.
    /// </summary>
    public class MinigameController : MonoBehaviour
    {
        [SerializeField] MinigameBase minigame;
        [SerializeField] MinigameConfig config;
        [SerializeField] ChapterState chapter;
        [Tooltip("Further minigames this chapter starts by name, as in <<start_minigame map_tracing>>.")]
        [SerializeField] List<MinigameEntry> named = new List<MinigameEntry>();

        MinigameBase current;
        MinigameConfig currentConfig;

        /// <summary>The minigame begun last, or the default before any has run.</summary>
        public MinigameBase Minigame => current != null ? current : minigame;
        public MinigameConfig Config => current != null ? currentConfig : config;
        public bool IsRunning => Minigame != null && Minigame.State == MinigameState.Active;
        public bool LastWon { get; private set; }

        void OnEnable()
        {
            foreach (MinigameBase each in All())
                each.OnFinished += HandleFinished;
        }

        void OnDisable()
        {
            foreach (MinigameBase each in All())
                each.OnFinished -= HandleFinished;
        }

        /// <summary>Starts the named minigame, or the default when the name is null or empty.</summary>
        public void Begin(string id = null)
        {
            if (IsRunning)
                return;

            MinigameBase chosen = minigame;
            MinigameConfig chosenConfig = config;
            if (!string.IsNullOrEmpty(id))
            {
                MinigameEntry entry = named.Find(e => e.id == id);
                if (entry == null || entry.minigame == null)
                {
                    Debug.LogError($"No minigame named '{id}'.", this);
                    return;
                }
                chosen = entry.minigame;
                chosenConfig = entry.config;
            }

            current = chosen;
            currentConfig = chosenConfig;
            chosen.ApplyConfig(chosenConfig);
            chosen.Begin();
        }

        IEnumerable<MinigameBase> All()
        {
            if (minigame != null)
                yield return minigame;
            foreach (MinigameEntry entry in named)
                if (entry.minigame != null && entry.minigame != minigame)
                    yield return entry.minigame;
        }

        void HandleFinished(bool won)
        {
            LastWon = won;
            if (won && chapter != null)
                chapter.MarkMinigameComplete();
        }
    }
}
