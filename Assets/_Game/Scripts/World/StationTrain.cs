using System.Collections;
using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// The train at the station platform. It waits out of sight to the right, pulls in to stop at the platform,
    /// and pulls out to the left. Both moves ease in and out, and the body rocks a little while it moves.
    /// </summary>
    public class StationTrain : MonoBehaviour
    {
        [Tooltip("The moving part. Its local X is the train's position along the track.")]
        [SerializeField] Transform body;
        [SerializeField] float waitingX = 60f;
        [SerializeField] float stoppedX = 0f;
        [SerializeField] float goneX = -70f;
        [SerializeField] float arriveSeconds = 5f;
        [SerializeField] float leaveSeconds = 6f;
        [Tooltip("Optional. Plays while the train moves.")]
        [SerializeField] AudioSource rumble;

        public bool IsMoving { get; private set; }
        public bool IsAtPlatform => !IsMoving && Mathf.Approximately(body.localPosition.x, stoppedX);

        void OnEnable() => SetX(IsAtPlatform ? stoppedX : waitingX);

        public IEnumerator Arrive() => Move(waitingX, stoppedX, arriveSeconds, false);
        public IEnumerator Leave() => Move(stoppedX, goneX, leaveSeconds, true);

        IEnumerator Move(float from, float to, float seconds, bool accelerate)
        {
            IsMoving = true;
            if (rumble != null)
                rumble.Play();
            Vector3 start = body.localPosition;
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                float t = time / seconds;
                // Arriving slows to a stop; leaving starts slowly and gathers speed.
                float eased = accelerate ? t * t : 1f - (1f - t) * (1f - t);
                SetX(Mathf.Lerp(from, to, eased));
                float sway = Mathf.Sin(time * 9f) * 0.015f * (accelerate ? t : 1f - t);
                body.localPosition = new Vector3(body.localPosition.x, start.y + sway, start.z);
                yield return null;
            }
            body.localPosition = new Vector3(to, start.y, start.z);
            if (rumble != null)
                rumble.Stop();
            IsMoving = false;
            // A train that has left goes back to wait for the next arrival.
            if (accelerate)
                SetX(waitingX);
        }

        void SetX(float x)
        {
            if (body == null)
                return;
            Vector3 position = body.localPosition;
            position.x = x;
            body.localPosition = position;
        }
    }
}
