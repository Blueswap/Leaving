using System;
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

        public abstract void ApplyConfig(MinigameConfig config);

        public void Begin()
        {
            if (State == MinigameState.Active)
                return;

            State = MinigameState.Active;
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
