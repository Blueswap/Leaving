using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Leaving.Minigames.TeaSteeping
{
    /// <summary>
    /// Brew cups of tea in turn: hold interact to pour until the cup is full, watch the tea darken, press interact
    /// to lift the leaves. Enough good cups in a row wins; a miss starts again from the first cup.
    /// </summary>
    public class TeaSteepingMinigame : MinigameBase<TeaSteepingConfig>
    {
        [SerializeField] InputActionAsset actions;
        [Tooltip("Seconds a judged cup stays on show before the next one starts.")]
        [SerializeField] float judgedPause = 1.2f;

        InputAction interact;
        TeaRound round;
        bool armed;
        float pause;

        public override bool PlayerCanMove => false;

        public TeaSteepingConfig Settings => Config;
        public TeaCup Cup { get; private set; }
        public int CupIndex => round != null ? round.CupIndex : 0;
        public int Streak => round != null ? round.Streak : 0;
        public int Misses => round != null ? round.Misses : 0;
        /// <summary>True between a cup being judged and the next cup starting.</summary>
        public bool Pausing => pause > 0f;

        /// <summary>Raised when a cup is set out to brew, with its index on the table. Index 0 starts a fresh run.</summary>
        public event Action<int> OnCupStarted;
        /// <summary>Raised when a cup is judged, with its index and the verdict.</summary>
        public event Action<int, CupResult> OnCupJudged;

        void Awake() => interact = actions.FindAction("Player/Interact", true);

        void OnEnable() => interact.Enable();

        protected override void OnBegin()
        {
            round = new TeaRound(Config.cupsRequired, Config.missesAllowed);
            pause = 0f;
            StartCup();
        }

        void Update()
        {
            if (State != MinigameState.Active)
                return;

            if (pause > 0f)
            {
                pause -= Time.deltaTime;
                if (pause <= 0f)
                    StartCup();
                return;
            }

            bool held = interact.IsPressed();
            if (!armed)
            {
                // A press still held from before must be let go first.
                armed = !held;
                if (Cup.Phase == CupPhase.Steeping)
                    Cup.Steep(Time.deltaTime);
                AfterStep();
                return;
            }

            if (Cup.Phase == CupPhase.Pouring)
            {
                if (held)
                    PourFor(Time.deltaTime);
            }
            else if (interact.WasPressedThisFrame())
                LiftLeaves();
            else
                SteepFor(Time.deltaTime);
        }

        /// <summary>Pours into the current cup. Ignored unless the minigame is running and the cup is pouring.</summary>
        public void PourFor(float seconds)
        {
            if (State != MinigameState.Active || pause > 0f)
                return;

            Cup.Pour(seconds);
            // The press that filled the cup must not also lift the leaves.
            if (Cup.Phase == CupPhase.Steeping)
                armed = false;
        }

        /// <summary>Lets the current cup steep. Ignored unless the minigame is running and the cup is steeping.</summary>
        public void SteepFor(float seconds)
        {
            if (State != MinigameState.Active || pause > 0f)
                return;

            Cup.Steep(seconds);
            AfterStep();
        }

        /// <summary>Lifts the leaves from the current cup. Ignored unless it is steeping.</summary>
        public void LiftLeaves()
        {
            if (State != MinigameState.Active || pause > 0f)
                return;

            Cup.Lift();
            AfterStep();
        }

        void StartCup()
        {
            Cup = new TeaCup(Config);
            armed = false;
            OnCupStarted?.Invoke(round.CupIndex);
        }

        void AfterStep()
        {
            if (Cup.Phase != CupPhase.Judged)
                return;

            int index = round.CupIndex;
            round.Record(Cup.Result == CupResult.JustRight);
            OnCupJudged?.Invoke(index, Cup.Result);
            if (round.Over)
                Finish(round.Won);
            else if (judgedPause > 0f)
                pause = judgedPause;
            else
                StartCup();
        }
    }
}
