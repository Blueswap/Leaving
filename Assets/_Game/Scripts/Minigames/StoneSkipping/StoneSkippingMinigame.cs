using System;
using System.Collections;
using Leaving.Player;
using Leaving.UI;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Leaving.Minigames.StoneSkipping
{
    /// <summary>
    /// Five stones along the river. Up and down set the angle, holding interact builds power, releasing throws.
    /// Win at the target total or with one long enough throw; lose when the stones run out.
    /// </summary>
    public class StoneSkippingMinigame : MinigameBase<StoneSkippingConfig>
    {
        const int ThrowCameraPriority = 20;
        const int IdleCameraPriority = -1;
        const float DemoPower = 0.75f;
        const float DemoReleaseTime = 1f;
        const float AimLineLength = 1.2f;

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
        [Tooltip("Visuals for the config's driftwood obstacles, in list order.")]
        [SerializeField] Transform[] driftwood = Array.Empty<Transform>();
        [Tooltip("Optional. Two points: from the hand along the current angle.")]
        [SerializeField] LineRenderer aimLine;
        [Tooltip("Optional. The side-on river the minigame plays on, hidden outside it. The player is taken there " +
                 "behind the fade and brought back when the minigame ends.")]
        [SerializeField] GameObject stage;
        [Tooltip("Seconds the last throw's result stays on the stage before the fade back.")]
        [SerializeField] float resultHold = 1.2f;

        enum Phase { Idle, Setup, Aiming, Flying }

        InputAction move;
        InputAction interact;
        ThrowAim aim;
        Phase phase = Phase.Idle;
        bool armed;
        Vector3 returnPosition;

        public override bool PlayerCanMove => false;

        public int StonesLeft { get; private set; }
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
            move = actions.FindAction("Player/Move", true);
            interact = actions.FindAction("Player/Interact", true);
        }

        void OnEnable() => interact.Enable();

        protected override void OnBegin()
        {
            aim = new ThrowAim(Config);
            StonesLeft = Config.stoneCount;
            TotalSkips = 0;
            Clock = 0f;
            phase = Phase.Setup;
            StartCoroutine(Setup());
        }

        protected override void OnEnd(bool won)
        {
            phase = Phase.Idle;
            ShowAimLine(false);
            if (throwCamera != null)
                throwCamera.Priority = IdleCameraPriority;
        }

        IEnumerator Setup()
        {
            if (fader != null)
                yield return fader.FadeOut();
            returnPosition = player.transform.position;
            if (stage != null)
                stage.SetActive(true);
            player.Teleport(throwSpot.position);
            player.Face(1);
            if (throwCamera != null)
                throwCamera.Priority = ThrowCameraPriority;
            if (fader != null)
                yield return fader.FadeIn();

            if (Config.companionDemo && !DemoDone)
            {
                while (Clock < DemoReleaseTime)
                    yield return null;
                ThrowResult demo = StonePath.Resolve(DemoPower, Config.idealAngle, Config, Clock, demoSpot.position.x - throwSpot.position.x);
                yield return flight.Fly(demo, throwSpot.position.x);
                DemoDone = true;
            }
            StartAiming();
        }

        void StartAiming()
        {
            aim.Reset();
            // A press already held (from the line that started the minigame) must be let go first.
            armed = false;
            phase = Phase.Aiming;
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

        /// <summary>Throws the next stone with this power and angle. Ignored unless aiming.</summary>
        public void Throw(float power, float angle)
        {
            if (phase != Phase.Aiming || State != MinigameState.Active)
                return;

            phase = Phase.Flying;
            StonesLeft--;
            ShowAimLine(false);
            ThrowResult result = StonePath.Resolve(power, angle, Config, Clock);
            StartCoroutine(FlyThrow(result));
        }

        IEnumerator FlyThrow(ThrowResult result)
        {
            yield return flight.Fly(result, throwSpot.position.x);
            TotalSkips += result.Score;
            OnThrown?.Invoke(result);

            bool won = TotalSkips >= Config.targetTotal || result.Score >= Config.singleThrowWin;
            if (!won && StonesLeft > 0)
            {
                StartAiming();
                yield break;
            }

            if (stage != null)
            {
                yield return new WaitForSeconds(resultHold);
                yield return LeaveStage();
            }
            Finish(won);
        }

        /// <summary>Behind the fade: hides the stage and puts the player back where they stood before.</summary>
        IEnumerator LeaveStage()
        {
            if (fader != null)
                yield return fader.FadeOut();
            if (throwCamera != null)
                throwCamera.Priority = IdleCameraPriority;
            stage.SetActive(false);
            player.Teleport(returnPosition);
            if (fader != null)
                yield return fader.FadeIn();
        }

        void MoveDriftwood()
        {
            int index = 0;
            foreach (Obstacle obstacle in Config.obstacles)
            {
                if (obstacle.kind != ObstacleKind.Driftwood)
                    continue;
                if (index < driftwood.Length && driftwood[index] != null)
                {
                    Vector3 position = driftwood[index].position;
                    position.x = throwSpot.position.x + StonePath.DriftwoodX(obstacle, Clock, Config);
                    driftwood[index].position = position;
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
