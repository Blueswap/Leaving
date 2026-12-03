using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// The scene's light on its characters (Leaving/Character shader): the colour at their heads and at their feet,
    /// and how much nearby lamps warm them. One per scene, beside the scene's post-processing volume; built by MoodKit.
    /// Shader globals, set while the scene is loaded, and cleared when it goes so a scene without one draws its
    /// characters plain.
    /// </summary>
    [ExecuteAlways]
    public class CharacterMood : MonoBehaviour
    {
        static readonly int Foot = Shader.PropertyToID("_CharFoot");
        static readonly int Head = Shader.PropertyToID("_CharHead");
        static readonly int Mood = Shader.PropertyToID("_CharMood");
        static readonly int Lamp = Shader.PropertyToID("_CharLamp");

        [SerializeField] Color head = Color.white;
        [SerializeField] Color foot = new Color(0.75f, 0.75f, 0.85f);
        [SerializeField, Range(0f, 1f)] float strength = 1f;
        [SerializeField, Range(0f, 1f)] float lamps = 0.2f;

        void OnEnable() => Apply();
        void OnValidate() => Apply();

        void OnDisable()
        {
            Shader.SetGlobalFloat(Mood, 0f);
            Shader.SetGlobalFloat(Lamp, 0f);
        }

        void Apply()
        {
            if (!isActiveAndEnabled)
                return;
            Shader.SetGlobalColor(Head, head);
            Shader.SetGlobalColor(Foot, foot);
            Shader.SetGlobalFloat(Mood, strength);
            Shader.SetGlobalFloat(Lamp, lamps);
        }

        /// <summary>For the scene builders.</summary>
        public void Set(Color headColour, Color footColour, float lampWarmth)
        {
            head = headColour;
            foot = footColour;
            lamps = lampWarmth;
            strength = 1f;
            Apply();
        }
    }
}
