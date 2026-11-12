using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Renders the hare and the deer side by side, at rest and at a few animation poses, into
    /// Library/CharacterPreview. Opens an empty scene to do it; the open scene is offered for saving first.
    /// </summary>
    public static class CharacterPreview
    {
        [MenuItem("Leaving/Character Preview")]
        public static void RenderFromMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                Render("Library/CharacterPreview");
        }

        /// <summary>Stages any missing memory pictures into Art/Sprites/Memories. Returns how many exist.</summary>
        [MenuItem("Leaving/Build/Memory Pictures (stage missing)")]
        public static int StageMemories() => MemoryKit.EnsureAll().Count(sprite => sprite != null);

        public static void Render(string folder)
        {
            Directory.CreateDirectory(folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var hareHolder = new GameObject("Hare");
            hareHolder.transform.position = new Vector3(-0.7f, 0f, 0f);
            var deerHolder = new GameObject("Deer");
            deerHolder.transform.position = new Vector3(0.7f, 0f, 0f);
            CharacterKit.Rig hare = CharacterKit.BuildHare(hareHolder.transform);
            CharacterKit.Rig deer = CharacterKit.BuildDeer(deerHolder.transform);
            deer.Root.localScale = new Vector3(-1f, 1f, 1f);

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 1.15f;
            camera.transform.position = new Vector3(0f, 1.05f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.86f, 0.78f, 0.66f);

            Shot(camera, folder, "idle");
            AnimationClip[] clips = hare.Animator.runtimeAnimatorController.animationClips;
            AnimationClip walk = clips.First(c => c.name.EndsWith("Walk"));
            AnimationClip jump = clips.First(c => c.name.EndsWith("Jump"));
            AnimationClip fall = clips.First(c => c.name.EndsWith("Fall"));
            AnimationClip deerIdle = deer.Animator.runtimeAnimatorController.animationClips[0];
            for (int i = 0; i < 4; i++)
            {
                walk.SampleAnimation(hare.Animator.gameObject, walk.length * i / 4f);
                deerIdle.SampleAnimation(deer.Animator.gameObject, deerIdle.length * (0.2f + i * 0.2f));
                Shot(camera, folder, "walk" + i);
            }
            jump.SampleAnimation(hare.Animator.gameObject, jump.length);
            Shot(camera, folder, "jump");
            fall.SampleAnimation(hare.Animator.gameObject, fall.length);
            Shot(camera, folder, "fall");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        static void Shot(Camera camera, string folder, string name)
        {
            var target = new RenderTexture(640, 520, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var texture = new Texture2D(640, 520, TextureFormat.RGB24, false);
            texture.ReadPixels(new Rect(0, 0, 640, 520), 0, 0);
            texture.Apply();
            camera.targetTexture = null;
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            target.Release();
        }
    }
}
