using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// A roadworks warning lamp: its lens and its small light blink together. Each lamp starts at its own point in
    /// the cycle, so a row of them never blinks in step.
    /// </summary>
    public class BlinkingLamp : MonoBehaviour
    {
        [SerializeField] Renderer lens;
        [SerializeField] Light glow;
        [SerializeField] float period = 1.1f;
        [SerializeField, Range(0f, 1f)] float phase;

        void Update()
        {
            bool on = Mathf.Repeat(Time.time / period + phase, 1f) < 0.5f;
            if (lens != null)
                lens.enabled = on;
            if (glow != null)
                glow.enabled = on;
        }
    }
}
