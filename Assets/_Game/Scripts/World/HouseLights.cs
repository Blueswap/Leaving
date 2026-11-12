using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// Windows and lamps of a house that can be switched on. Window renderers swap between a dark and a lit
    /// material; lights are enabled with them.
    /// </summary>
    public class HouseLights : MonoBehaviour
    {
        [SerializeField] Renderer[] windows;
        [SerializeField] Light[] lamps;
        [Tooltip("Painted light, such as a cone under a lamp, shown only while lit.")]
        [SerializeField] GameObject[] glows;
        [SerializeField] Material dark;
        [SerializeField] Material lit;
        [SerializeField] bool startLit;

        public bool IsLit { get; private set; }

        void Awake() => Set(startLit);

        public void Set(bool on)
        {
            IsLit = on;
            foreach (Renderer window in windows)
                if (window != null)
                    window.sharedMaterial = on ? lit : dark;
            foreach (Light lamp in lamps)
                if (lamp != null)
                    lamp.enabled = on;
            if (glows != null)
                foreach (GameObject glow in glows)
                    if (glow != null)
                        glow.SetActive(on);
        }
    }
}
