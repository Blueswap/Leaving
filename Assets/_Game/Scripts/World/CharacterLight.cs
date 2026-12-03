using UnityEngine;

namespace Leaving.World
{
    /// <summary>
    /// On a character's rig: tells every part (Leaving/Character shader) where the character's feet are and how tall
    /// it is, so the scene's light falls over the whole character as one, not part by part. Updated every frame, since
    /// characters walk, jump and are carried between areas.
    /// </summary>
    [ExecuteAlways]
    public class CharacterLight : MonoBehaviour
    {
        static readonly int RigBase = Shader.PropertyToID("_RigBase");
        static readonly int RigHeight = Shader.PropertyToID("_RigHeight");

        [Tooltip("Height of the character from feet to the top of its head, in units at a scale of one.")]
        [SerializeField] float height = 1.6f;

        SpriteRenderer[] parts;
        MaterialPropertyBlock block;

        void OnEnable()
        {
            parts = GetComponentsInChildren<SpriteRenderer>(true);
            block = new MaterialPropertyBlock();
            Apply();
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            if (parts == null)
                return;
            float feet = transform.position.y, tall = height * Mathf.Abs(transform.lossyScale.y);
            foreach (SpriteRenderer part in parts)
            {
                if (part == null)
                    continue;
                part.GetPropertyBlock(block);
                block.SetFloat(RigBase, feet);
                block.SetFloat(RigHeight, tall);
                part.SetPropertyBlock(block);
            }
        }

        /// <summary>For the scene builders.</summary>
        public float Height { get => height; set => height = value; }
    }
}
