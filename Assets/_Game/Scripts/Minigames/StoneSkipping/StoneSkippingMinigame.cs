using System;
using System.Collections;
using System.Collections.Generic;
using Leaving.Player;
using Leaving.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Leaving.Minigames.StoneSkipping
{
    /// <summary>The scene objects for one throw's obstacles: their group, and the pieces of driftwood that move.</summary>
    [Serializable]
    public class LayoutVisuals
    {
        public GameObject root;
        [Tooltip("Visuals for this setup's driftwood obstacles, in list order.")]
        public Transform[] driftwood = Array.Empty<Transform>();
    }

    /// <summary>
    /// Three throws along the river, each its own step from Yarn with its own obstacles. Up and down set the angle,
    /// holding interact builds power, releasing throws. Win at the target total or with one long enough throw.
    /// </summary>
    public class StoneSkippingMinigame : MinigameBase<StoneSkippingConfig>
    {
        const int ThrowCameraPriority = 20;
        const int IdleCameraPriority = -1;
        const float DemoPower = 0.75f;
        const float DemoReleaseTime = 1f;
        const float AimLineLength = 1.2f;
        /// <summary>The step choice that says Someone need not demonstrate first.</summary>
        public const string KnownChoice = "known";

        [SerializeField] InputActionAsset actions;
        [SerializeField] PlayerMovement player;
        [Tooltip("Where the player stands to throw. Its X is where every path is measured from.")]
        [SerializeField] Transform throwSpot;
        [Tooltip("Where Someone's demonstration stone leaves from.")]
        [SerializeField] Transform demoSpot;
        [SerializeField] StoneFlight flight;
        [Tooltip("Optional.")]
        [SerializeField] ScreenFader fader;
        [Tooltip("Optional.")]
        [SerializeField] CinemachineCamera throwCamera;
        [Tooltip("One per throw setup, in order. Only the current throw's group shows.")]
        [SerializeField] LayoutVisuals[] layouts = Array.Empty<LayoutVisuals>();
        [Tooltip("Optional. Two points: from the hand along the current angle.")]
        [SerializeField] LineRenderer aimLine;
        [Tooltip("Optional. The side-on river the minigame plays on, hidden outside it. The player is taken there " +
                 "behind the fade and brought back when the minigame ends.")]
        [SerializeField] GameObject stage;
        [Tooltip("Seconds the last throw's result stays on the stage before the fade back.")]
        [SerializeField] float resultHold = 1.2f;

        enum Phase { Idle, Setup, Waiting, Aiming, Flying }

        InputAction move;
        InputAction interact;
        ThrowAim aim;
        Phase phase = Phase.Idle;
        bool armed;
        bool onStage;
        Vector3 returnPosition;
        int[] scores = new int[StoneSkippingConfig.ThrowCount];
        int shownSetup = -1;

        public override bool PlayerCanMove => false;
        public override bool Stepped => true;

        /// <summary>The throw being played, 1 to 3; 0 before the first.</summary>
        public int ThrowNumber { get; private set; }
        public int TotalSkips { get; private set; }
        public int TargetTotal => Config != null ? Config.targetTotal : 0;
        public bool Aiming => phase == Phase.Aiming;
        public bool Charging => aim != null && aim.Charging;
        public float Power => aim != null ? aim.Power : 0f;
        public float Angle => aim != null ? aim.Angle : 0f;
        /// <summary>Seconds since the minigame began. Moves the driftwood.</summary>
        public float Clock { get; private set; }
        public bool DemoDone { get; private set; }

        /// <summary>Raised when a stone's flight finishes, before the win or loss check.</summary>
        public event Action<ThrowResult> OnThrown;

        void Awake()
        {
            if (stage != null)
                stage.SetActive(false);
            ShowSetup(-1);
            move = actions.FindAction("Player/Move", true);
            interact = actions.FindAction("Player/Interact", true);
        }

        void OnEnable() => interact.Enable();

        protected override void OnBegin()
        {
            // A retry after a loss arrives here without Teardown having run, so nothing is assumed about the last game.
            StopAllCoroutines();
            aim = new ThrowAim(Config);
            scores = new int[StoneSkippingConfig.ThrowCount];
            TotalSkips = 0;
            ThrowNumber = 0;
            Clock = 0f;
            armed = false;
            ShowAimLine(false);
            ShowSetup(-1);
            phase = Phase.Setup;
            StartCoroutine(Setup());
        }

        protected override void OnEnd(bool won)
        {
            // The stage and camera stay for the talk after the last throw; Teardown puts them away.
            phase = Phase.Idle;
            ShowAimLine(false);
        }

        IEnumerator Setup()
        {
            if (!onStage)
                yield return EnterStage();
            else if (throwCamera != null)
                throwCamera.Priority = ThrowCameraPriority;
            phase = Phase.Waiting;
            Ready = true;
        }

        IEnumerator EnterStage()
        {
            if (fader != null)
                yield return fader.FadeOut();
            returnPosition = player.transform.position;
            onStage = true;
            if (stage != null)
                stage.SetActive(true);
            player.Teleport(throwSpot.position);
            player.Face(1);
            if (throwCamera != null)
                throwCamera.Priority = ThrowCameraPriority;
            if (fader != null)
                yield return fader.FadeIn();
        }

        protected override void OnStep(int index, string choice)
        {
            if (index < 1 || index > StoneSkippingConfig.ThrowCount || index > Config.throws.Count)
            {
                Debug.LogError($"Stone-skipping has no step {index}; the throws are 1 to {StoneSkippingConfig.ThrowCount}.", this);
                CompleteStep(StepResult.Fail, 0);
                return;
            }
            StartCoroutine(RunStep(index, choice));
        }

        IEnumerator RunStep(int index, string choice)
        {
            ThrowNumber = index;
            ShowSetup(index - 1);
            IReadOnlyList<Obstacle> obstacles = Config.throws[index - 1].obstacles;

            // Someone shows the first throw, unless the player said they already know how.
            if (index == 1 && Config.companionDemo && !DemoDone && choice != KnownChoice)
            {
                float release = Clock + DemoReleaseTime;
                while (Clock < release)
                    yield return null;
                ThrowResult demo = StonePath.Resolve(DemoPower, Config.idealAngle, Config, obstacles, Clock, demoSpot.position.x - throwSpot.position.x);
                yield return flight.Fly(demo, throwSpot.position.x);
                DemoDone = true;
            }
            StartAiming();
        }

        void StartAiming()
        {
            aim.Reset();
            // A press already held (from the line that started the step) must be let go first.
            armed = false;
            phase = Phase.Aiming;
            Talk("aiming");
        }

        void Update()
        {
            if (State != MinigameState.Active)
                return;

            Clock += Time.deltaTime;
            MoveDriftwood();

            if (phase != Phase.Aiming)
                return;

            bool held = interact.IsPressed();
            if (!armed)
            {
                armed = !held;
            }
            else
            {
                aim.Tick(Time.deltaTime, move.ReadValue<Vector2>().y, held);
                if (aim.Charging && !held)
                    Throw(aim.Power, aim.Angle);
            }
            ShowAimLine(phase == Phase.Aiming);
        }

        /// <summary>Throws this step's stone with this power and angle. Ignored unless aiming.</summary>
        public void Throw(float power, float angle)
        {
            if (phase != Phase.Aiming || State != MinigameState.Active)
                return;

            phase = Phase.Flying;
            ShowAimLine(false);
            ThrowResult result = StonePath.Resolve(power, angle, Config, Config.throws[ThrowNumber - 1].obstacles, Clock);
            Talk("flying");
            StartCoroutine(FlyThrow(result));
        }

        IEnumerator FlyThrow(ThrowResult result)
        {
            yield return flight.Fly(result, throwSpot.position.x);
            scores[ThrowNumber - 1] = result.Score;
            TotalSkips = 0;
            foreach (int score in scores)
                TotalSkips += score;
            phase = Phase.Waiting;
            OnThrown?.Invoke(result);
            Talk(result.End == ThrowEnd.Sank ? "landed" : "stopped");

            StepResult stepResult = result.Score >= Config.singleThrowWin ? StepResult.Great
                : result.Score > 0 ? StepResult.Ok : StepResult.Fail;
            CompleteStep(stepResult, result.Score);
            if (ThrowNumber >= StoneSkippingConfig.ThrowCount)
                Finish(Config.Judge(scores));
        }

        /// <summary>Behind the fade: hides the stage and puts the player back where they stood before.</summary>
        public override IEnumerator Teardown()
        {
            if (!onStage)
                yield break;
            onStage = false;
            Ready = false;
            phase = Phase.Idle;
            StopAllCoroutines();
            scores = new int[StoneSkippingConfig.ThrowCount];
            TotalSkips = 0;
            ThrowNumber = 0;
            ShowAimLine(false);
            if (fader != null)
                yield return fader.FadeOut();
            if (throwCamera != null)
                throwCamera.Priority = IdleCameraPriority;
            ShowSetup(-1);
            if (stage != null)
                stage.SetActive(false);
            player.Teleport(returnPosition);
            if (fader != null)
                yield return fader.FadeIn();
        }

        /// <summary>Shows only this setup's obstacles; -1 shows none.</summary>
        void ShowSetup(int setup)
        {
            shownSetup = setup;
            for (int i = 0; i < layouts.Length; i++)
                if (layouts[i] != null && layouts[i].root != null)
                    layouts[i].root.SetActive(i == setup);
        }

        void MoveDriftwood()
        {
            if (shownSetup < 0 || shownSetup >= layouts.Length || shownSetup >= Config.throws.Count || layouts[shownSetup] == null)
                return;

            Transform[] visuals = layouts[shownSetup].driftwood;
            int index = 0;
            foreach (Obstacle obstacle in Config.throws[shownSetup].obstacles)
            {
                if (obstacle.kind != ObstacleKind.Driftwood)
                    continue;
                if (index < visuals.Length && visuals[index] != null)
                {
                    Vector3 position = visuals[index].position;
                    position.x = throwSpot.position.x + StonePath.DriftwoodX(obstacle, Clock, Config);
                    visuals[index].position = position;
                }
                index++;
            }
        }

        void ShowAimLine(bool visible)
        {
            if (aimLine == null)
                return;
            aimLine.enabled = visible;
            if (!visible)
                return;
            Vector3 hand = flight.LaunchPoint(throwSpot.position.x, Config.launchHeight);
            float radians = Angle * Mathf.Deg2Rad;
            aimLine.SetPosition(0, hand);
            aimLine.SetPosition(1, hand + new Vector3(Mathf.Cos(radians), Mathf.Sin(radians), 0f) * AimLineLength);
        }
    }
}
