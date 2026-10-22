using System.Collections.Generic;
using UnityEngine;

namespace Leaving.Minigames.MapTracing
{
    /// <summary>
    /// The pencil on the map: where it is, whether it is drawing, and the points it lays down. While drawing it
    /// samples its path every <c>spacing</c>, and always at the end of each move, so a long jump is scored all
    /// the way along.
    /// </summary>
    public sealed class TracePen
    {
        readonly float speed;
        readonly float spacing;
        readonly List<Vector2> samples = new List<Vector2>();
        bool drawing;
        bool needsStart;

        public Vector2 Position { get; private set; }

        public bool Drawing
        {
            get => drawing;
            set
            {
                // A fresh press marks the spot it starts on.
                if (value && !drawing)
                    needsStart = true;
                drawing = value;
            }
        }

        public TracePen(Vector2 start, float speed, float spacing)
        {
            this.speed = speed;
            this.spacing = spacing;
            Reset(start);
        }

        public void Reset(Vector2 start)
        {
            Position = Clamp(start);
            drawing = false;
            needsStart = false;
        }

        /// <summary>Moves with key or stick input (length up to 1). Returns the new samples.</summary>
        public IReadOnlyList<Vector2> Move(Vector2 input, float deltaTime) =>
            MoveTo(Position + Vector2.ClampMagnitude(input, 1f) * speed * deltaTime);

        /// <summary>Moves straight to a point, kept on the sheet. Returns the new samples.</summary>
        public IReadOnlyList<Vector2> MoveTo(Vector2 point)
        {
            samples.Clear();
            Vector2 from = Position;
            Vector2 to = Clamp(point);
            Position = to;
            if (!drawing)
                return samples;

            if (needsStart)
            {
                samples.Add(from);
                needsStart = false;
            }

            float length = Vector2.Distance(from, to);
            if (length <= 0f)
                return samples;

            Vector2 direction = (to - from) / length;
            for (float along = spacing; along < length - 1e-4f; along += spacing)
                samples.Add(from + direction * along);
            samples.Add(to);
            return samples;
        }

        static Vector2 Clamp(Vector2 point) => new Vector2(
            Mathf.Clamp(point.x, 0f, MapTracingConfig.SheetWidth),
            Mathf.Clamp(point.y, 0f, MapTracingConfig.SheetHeight));
    }
}
