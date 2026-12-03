using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames
{
    /// <summary>
    /// Owns the Idle / Active / Won / Lost state machine shared by every minigame.
    /// </summary>
    public abstract class MinigameBase : MonoBehaviour
    {
        public MinigameState State { get; private set; } = MinigameState.Idle;

        public event Action OnBegan;
        public event Action<bool> OnFinished;

        /// <summary>Whether the player walks and jumps while this minigame runs.</summary>
        public virtual bool PlayerCanMove => true;

        /// <summary>True for a minigame Yarn runs one step at a time (minigame_step) rather than start to finish.</summary>
        public virtual bool Stepped => false;
        public bool StepRunning { get; private set; }
        public StepResult LastStepResult { get; private set; }
        public int LastStepScore { get; private set; }

        /// <summary>Setup (fade, stage, camera) is done and a step may run. Non-stepped games are ready from Begin.</summary>
        public bool Ready { get; protected set; }

        /// <summary>Raised when the minigame wants the talk layer to say something, by event name.</summary>
        public event Action<string> OnTalk;

        public abstract void ApplyConfig(MinigameConfig config);

        public void Begin()
        {
            if (State == MinigameState.Active)
                return;

            State = MinigameState.Active;
            StepRunning = false;
            LastStepResult = StepResult.Fail;
            LastStepScore = 0;
            Ready = !Stepped;
            OnBegin();
            OnBegan?.Invoke();
        }

        protected void Finish(bool won)
        {
            if (State != MinigameState.Active)
                return;

            State = won ? MinigameState.Won : MinigameState.Lost;
            OnEnd(won);
            OnFinished?.Invoke(won);
        }

        /// <summary>Runs one step and returns whether it started. Ignored until the game is ready, while another step runs, or once it has ended.</summary>
        public bool PlayStep(int index, string choice)
        {
            if (!Stepped || !Ready || State != MinigameState.Active || StepRunning)
                return false;

            StepRunning = true;
            LastStepResult = StepResult.Fail;
            LastStepScore = 0;
            OnStep(index, choice);
            return true;
        }

        protected void CompleteStep(StepResult result, int score)
        {
            LastStepResult = result;
            LastStepScore = score;
            StepRunning = false;
        }

        /// <summary>Extra Yarn variables to set after a step, as (name, value) pairs.</summary>
        public virtual IEnumerable<(string name, object value)> StepVariables() => Array.Empty<(string, object)>();

        /// <summary>Puts the scene back after a stepped game; run by end_minigame.</summary>
        public virtual IEnumerator Teardown() { yield break; }

        protected void Talk(string eventName) => OnTalk?.Invoke(eventName);

        protected virtual void OnStep(int index, string choice) { }

        protected abstract void OnBegin();
        protected virtual void OnEnd(bool won) { }
    }

    public abstract class MinigameBase<TConfig> : MinigameBase where TConfig : MinigameConfig
    {
        protected TConfig Config { get; private set; }

        public sealed override void ApplyConfig(MinigameConfig config)
        {
            Config = config as TConfig;
            if (Config == null)
                Debug.LogError($"{name} needs a {typeof(TConfig).Name}.", this);
        }
    }
}
