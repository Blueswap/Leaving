using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Leaving.Minigames.MapTracing
{
    public enum TraceResult
    {
        None,
        Won,
        LowAccuracy,
        TimeUp
    }

    /// <summary>
    /// Trace the dotted route on a map with a pencil: move to steer, hold interact (or the left mouse button) to
    /// draw. Reaching the last waypoint with enough of the line near the guide wins; too little, or running out
    /// of time, loses.
    /// </summary>
    public class MapTracingMinigame : MinigameBase<MapTracingConfig>
    {
        [SerializeField] InputActionAsset actions;
        [Tooltip("The map sheet on the HUD, pivot at its bottom left. Turns the mouse pointer into map space.")]
        [SerializeField] RectTransform sheet;

        InputAction move;
        InputAction interact;
        InputAction draw;
        InputAction point;
        TraceScore score;
        TracePen pen;
        bool armed;
        bool hasLast;
        Vector2 last;

        public override bool PlayerCanMove => false;

        public float Accuracy => score != null ? score.Accuracy : 0f;
        public int SampleCount => score != null ? score.SampleCount : 0;
        public float TimeRemaining { get; private set; }
        public Vector2 PenPosition => pen != null ? pen.Position : Vector2.zero;
        public bool Drawing => pen != null && pen.Drawing;
        public TraceResult Result { get; private set; }
        public IReadOnlyList<Vector2> Route => Config != null ? Config.route : Array.Empty<Vector2>();

        /// <summary>Raised for each stretch of pencil line, between two consecutive drawn points.</summary>
        public event Action<Vector2, Vector2> OnSegment;

        void Awake()
        {
            move = actions.FindAction("Player/Move", true);
            interact = actions.FindAction("Player/Interact", true);
            draw = actions.FindAction("Player/Draw");
            point = actions.FindAction("Player/Point");
        }

        void OnEnable()
        {
            move.Enable();
            interact.Enable();
            draw?.Enable();
            point?.Enable();
        }

        protected override void OnBegin()
        {
            score = new TraceScore(Config.route, Config.tolerance);
            pen = new TracePen(Config.route[0], Config.penSpeed, Config.sampleSpacing);
            TimeRemaining = Config.timeLimit;
            Result = TraceResult.None;
            // A press still held from the line that started the minigame must be let go first.
            armed = false;
            hasLast = false;
        }

        void Update()
        {
            if (State != MinigameState.Active)
                return;

            bool interactHeld = interact.IsPressed();
            bool mouseHeld = draw != null && draw.IsPressed();
            if (!armed)
                armed = !interactHeld && !mouseHeld;
            bool drawing = armed && (interactHeld || mouseHeld);
            if (!drawing)
                hasLast = false;
            pen.Drawing = drawing;

            if (mouseHeld && sheet != null && point != null &&
                RectTransformUtility.ScreenPointToLocalPointInRectangle(sheet, point.ReadValue<Vector2>(), null, out Vector2 local))
                Feed(pen.MoveTo(local));
            else
                Feed(pen.Move(move.ReadValue<Vector2>(), Time.deltaTime));

            if (State != MinigameState.Active || !Config.hasLossState)
                return;
            TimeRemaining = Mathf.Max(0f, TimeRemaining - Time.deltaTime);
            if (TimeRemaining <= 0f)
            {
                Result = TraceResult.TimeUp;
                Finish(false);
            }
        }

        /// <summary>Draws a straight line from the pencil to a point on the map. Ignored unless the minigame is running.</summary>
        public void DrawTo(Vector2 mapPoint)
        {
            if (State != MinigameState.Active)
                return;

            bool wasDrawing = pen.Drawing;
            pen.Drawing = true;
            Feed(pen.MoveTo(mapPoint));
            pen.Drawing = wasDrawing;
            if (!wasDrawing)
                hasLast = false;
        }

        void Feed(IReadOnlyList<Vector2> samples)
        {
            foreach (Vector2 sample in samples)
            {
                score.AddSample(sample);
                if (hasLast)
                    OnSegment?.Invoke(last, sample);
                last = sample;
                hasLast = true;
            }

            if (!score.Finished || State != MinigameState.Active)
                return;
            bool won = !Config.hasLossState || score.Accuracy >= Config.accuracyToWin;
            Result = won ? TraceResult.Won : TraceResult.LowAccuracy;
            Finish(won);
        }
    }
}
