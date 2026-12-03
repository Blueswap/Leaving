using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Leaving.Minigames.TeaSteeping
{
    /// <summary>
    /// Three cups of tea, one step of Yarn each. Hold interact to pour and let go when the cup is full (pour past full
    /// and it spills); watch the tea darken; press interact to lift the leaves. The last level brews two cups in
    /// turn, left and right choosing which one interact acts on. A failed cup is just retried: the game never ends lost.
    /// </summary>
    public class TeaSteepingMinigame : MinigameBase<TeaSteepingConfig>
    {
        /// <summary>Seconds without input before the "idle" talk event.</summary>
        public const float IdleDelay = 3f;
        const float StickThreshold = 0.5f;

        [SerializeField] InputActionAsset actions;

        InputAction interact;
        InputAction move;
        readonly List<TeaCup> cups = new List<TeaCup>();
        readonly List<bool> reported = new List<bool>();
        bool armed;
        bool holding;
        bool stickHeld;
        bool saveUsed;
        bool spoken;
        bool steeping;
        float idle;
        string verdict = "";

        public override bool PlayerCanMove => false;
        public override bool Stepped => true;

        public TeaSteepingConfig Settings => Config;
        /// <summary>The cups of the level being played.</summary>
        public IReadOnlyList<TeaCup> Cups => cups;
        /// <summary>The cup interact acts on.</summary>
        public int Selected { get; private set; }
        /// <summary>The level being played, 1 to the last; 0 before the first step.</summary>
        public int Level { get; private set; }
        /// <summary>The cup interact acts on now, or null between levels.</summary>
        public TeaCup Cup => Selected >= 0 && Selected < cups.Count ? cups[Selected] : null;

        /// <summary>Raised when a level's cups are set out, with the level number and how many cups it brews.</summary>
        public event Action<int, int> OnLevelStarted;
        /// <summary>Raised when a cup is judged, with its index and the verdict.</summary>
        public event Action<int, CupResult> OnCupJudged;
        /// <summary>Raised when the leaves are lifted from a cup, with its index.</summary>
        public event Action<int> OnLeavesLifted;
        /// <summary>Raised when the table is put away.</summary>
        public event Action OnTornDown;

        void Awake()
        {
            interact = actions.FindAction("Player/Interact", true);
            move = actions.FindAction("Player/Move", true);
        }

        void OnEnable()
        {
            interact.Enable();
            move.Enable();
        }

        protected override void OnBegin()
        {
            StopAllCoroutines();
            cups.Clear();
            reported.Clear();
            Selected = 0;
            Level = 0;
            saveUsed = false;
            armed = holding = stickHeld = false;
            Ready = true;
        }

        public override IEnumerator Teardown()
        {
            Ready = false;
            cups.Clear();
            reported.Clear();
            OnTornDown?.Invoke();
            yield break;
        }

        protected override void OnStep(int index, string choice)
        {
            if (index < 1 || index > Config.levels.Count)
            {
                Debug.LogError($"Tea-steeping has no level {index}; the levels are 1 to {Config.levels.Count}.", this);
                CompleteStep(StepResult.Fail, 0);
                return;
            }

            Level = index;
            TeaLevel level = Config.levels[index - 1];
            cups.Clear();
            reported.Clear();
            int count = level.twoCups ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                cups.Add(new TeaCup(Config, level, second: i == 1));
                reported.Add(false);
            }
            Selected = 0;
            spoken = steeping = false;
            verdict = "";
            idle = 0f;
            // A press still held from the line that started the step must be let go first.
            armed = false;
            holding = false;
            OnLevelStarted?.Invoke(index, count);
        }

        public override IEnumerable<(string name, object value)> StepVariables()
        {
            yield return ("$tea_verdict", verdict);
        }

        void Update()
        {
            if (State != MinigameState.Active || !StepRunning)
                return;

            float dt = Time.deltaTime;
            SteepFor(dt);
            if (!StepRunning)
                return;
            TickIdle(dt);

            ReadStick();
            bool held = interact.IsPressed();
            if (held || interact.WasPressedThisFrame())
                idle = 0f;
            if (!armed)
            {
                armed = !held;
                return;
            }

            TeaCup cup = Cup;
            if (cup != null && cup.Phase == CupPhase.Pouring)
            {
                if (held)
                {
                    holding = true;
                    int before = Selected;
                    PourFor(dt);
                    // A cup that filled, steadied or spilled under a held press does not hand it to the next cup.
                    if (!StepRunning || Selected != before || Cups[before].Phase != CupPhase.Pouring)
                    {
                        holding = false;
                        armed = false;
                    }
                }
                else if (holding)
                {
                    holding = false;
                    ReleasePour();
                }
            }
            else if (cup != null && cup.Phase == CupPhase.Steeping && interact.WasPressedThisFrame())
                LiftLeaves();
        }

        // Left and right move the choice of cup, once per push of the stick.
        void ReadStick()
        {
            float x = move.ReadValue<Vector2>().x;
            if (Mathf.Abs(x) < StickThreshold)
            {
                stickHeld = false;
                return;
            }
            if (stickHeld)
                return;

            stickHeld = true;
            idle = 0f;
            int target = Mathf.Clamp(Selected + (x > 0f ? 1 : -1), 0, Mathf.Max(0, cups.Count - 1));
            if (target == Selected)
                return;
            if (holding)
            {
                holding = false;
                ReleasePour();
                armed = false;
            }
            Select(target);
        }

        /// <summary>Counts time without input; raises "idle" every IdleDelay seconds of it.</summary>
        public void TickIdle(float seconds)
        {
            if (State != MinigameState.Active || !StepRunning)
                return;

            idle += seconds;
            if (idle >= IdleDelay)
            {
                idle = 0f;
                Talk("idle");
            }
        }

        /// <summary>Chooses which cup interact acts on. Ignored for a cup that is not there or is already judged.</summary>
        public void Select(int index)
        {
            if (!StepRunning || index < 0 || index >= cups.Count || cups[index].Phase == CupPhase.Judged)
                return;

            idle = 0f;
            Selected = index;
        }

        /// <summary>Pours into the chosen cup. Ignored unless a step is running and that cup is pouring.</summary>
        public void PourFor(float seconds)
        {
            if (State != MinigameState.Active || !StepRunning || Cup == null)
                return;

            TeaCup cup = Cup;
            if (cup.Phase != CupPhase.Pouring)
                return;

            idle = 0f;
            if (!spoken && seconds > 0f)
            {
                spoken = true;
                TalkLevel("pouring");
            }

            // The hoof is ready to steady the one over-pour of the sitting.
            if (Config.hoofSavesSpill && !saveUsed)
                cup.ArmSteady();
            cup.Pour(seconds);
            cup.DisarmSteady();
            if (cup.Steadied && !saveUsed)
            {
                saveUsed = true;
                Talk("steadied");
                NoteSteeping();
                AutoSelect();
            }
            Review();
        }

        /// <summary>Lets go of the kettle over the chosen cup. A full cup starts steeping.</summary>
        public void ReleasePour()
        {
            if (State != MinigameState.Active || !StepRunning || Cup == null)
                return;

            TeaCup cup = Cup;
            if (cup.Phase != CupPhase.Pouring)
                return;

            idle = 0f;
            cup.Release();
            if (cup.Phase == CupPhase.Steeping)
            {
                NoteSteeping();
                AutoSelect();
            }
        }

        /// <summary>Lets every cup that is steeping steep, in real time. Ignored unless a step is running.</summary>
        public void SteepFor(float seconds)
        {
            if (State != MinigameState.Active || !StepRunning)
                return;

            foreach (TeaCup cup in cups)
                cup.Steep(seconds);
            Review();
        }

        /// <summary>Lifts the leaves from the chosen cup. Ignored unless it is steeping.</summary>
        public void LiftLeaves()
        {
            if (State != MinigameState.Active || !StepRunning || Cup == null || Cup.Phase != CupPhase.Steeping)
                return;

            idle = 0f;
            int index = Selected;
            Cup.Lift();
            OnLeavesLifted?.Invoke(index);
            Review();
            AutoSelect();
        }

        void NoteSteeping()
        {
            if (steeping)
                return;
            steeping = true;
            TalkLevel("steeping");
        }

        // A cup still pouring gets the choice; a judged cup hands it to one that is left.
        void AutoSelect()
        {
            if (cups.Count < 2)
                return;
            if (cups[Selected].Phase == CupPhase.Steeping || cups[Selected].Phase == CupPhase.Pouring)
            {
                int pouring = cups.FindIndex(c => c.Phase == CupPhase.Pouring);
                if (pouring >= 0 && cups[Selected].Phase != CupPhase.Pouring)
                    Selected = pouring;
                return;
            }
            int next = cups.FindIndex(c => c.Phase == CupPhase.Pouring);
            if (next < 0)
                next = cups.FindIndex(c => c.Phase != CupPhase.Judged);
            if (next >= 0)
                Selected = next;
        }

        // Reports each newly judged cup, and settles the step: a bad cup fails it at once, every cup right wins it.
        void Review()
        {
            for (int i = 0; i < cups.Count && StepRunning; i++)
            {
                if (reported[i] || cups[i].Phase != CupPhase.Judged)
                    continue;

                reported[i] = true;
                CupResult result = cups[i].Result;
                OnCupJudged?.Invoke(i, result);
                string name = result switch
                {
                    CupResult.JustRight => "good",
                    CupResult.TooWeak => "weak",
                    CupResult.Spilled => "spilled",
                    _ => "strong"
                };
                TalkLevel(name);
                if (result != CupResult.JustRight)
                {
                    verdict = name;
                    CompleteStep(StepResult.Fail, 0);
                    return;
                }
            }

            if (StepRunning && reported.TrueForAll(done => done))
            {
                verdict = "good";
                CompleteStep(StepResult.Great, 1);
                if (Level >= Config.levels.Count)
                    Finish(true);
            }
            else if (StepRunning && cups[Selected].Phase == CupPhase.Judged)
                AutoSelect();
        }

        void TalkLevel(string eventName) => Talk($"L{Level}_{eventName}");
    }
}
