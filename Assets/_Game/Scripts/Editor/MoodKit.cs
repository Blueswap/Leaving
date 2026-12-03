using Leaving.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The emotional light of each scene. Without it the world was lit evenly and graded by nothing: houses, people
    /// and sky all at one level, windows and lamps flat yellow. Each scene gets a mood:
    /// <list type="bullet">
    /// <item>a post-processing volume: white balance, split toning (cool shadows, warm light), contrast, a soft
    /// vignette, and bloom that only lights pass (threshold 1, with window and lamp materials pushed into HDR);</item>
    /// <item>the light on its characters (<see cref="CharacterMood"/>): a fall from the head colour to a darker,
    /// cooler foot colour, and warmth from the lamps they pass.</item>
    /// </list>
    /// The moods follow the story: golden afternoons for the first visits, dusk in Chapter 3, a blue night with
    /// warm windows for the goodbye, faded and grey for the empty hill, cold winter around a warm kitchen.
    /// </summary>
    internal static class MoodKit
    {
        internal sealed class Mood
        {
            public string Name;
            public float Temperature, Tint, Contrast, Saturation, Exposure;
            public Color SplitShadows, SplitHighlights;
            public float Balance;
            public float Bloom;
            public Color BloomTint;
            public float Vignette;
            public Color VignetteColour;
            public Color Head, Foot;
            public float Lamps;
        }

        /// <summary>Chapters 1 and 2 and the title: a warm late afternoon, long golden light, shadows a little blue.</summary>
        internal static readonly Mood Golden = new Mood
        {
            Name = "Golden", Temperature = 12f, Tint = 4f, Contrast = 14f, Saturation = 8f, Exposure = 0f,
            SplitShadows = new Color(0.35f, 0.40f, 0.62f), SplitHighlights = new Color(1f, 0.74f, 0.48f), Balance = -15f,
            Bloom = 0.8f, BloomTint = new Color(1f, 0.80f, 0.60f),
            Vignette = 0.32f, VignetteColour = new Color(0.18f, 0.06f, 0.05f),
            Head = new Color(1.04f, 1.0f, 0.94f), Foot = new Color(0.72f, 0.66f, 0.78f), Lamps = 0.12f
        };

        /// <summary>Chapter 3: dusk in the old neighbourhood. Blue settling into the shadows, the lamps coming on.</summary>
        internal static readonly Mood Dusk = new Mood
        {
            Name = "Dusk", Temperature = -4f, Tint = 6f, Contrast = 18f, Saturation = 4f, Exposure = 0f,
            SplitShadows = new Color(0.30f, 0.32f, 0.62f), SplitHighlights = new Color(1f, 0.72f, 0.45f), Balance = -25f,
            Bloom = 1.2f, BloomTint = new Color(1f, 0.78f, 0.50f),
            Vignette = 0.38f, VignetteColour = new Color(0.06f, 0.04f, 0.12f),
            Head = new Color(1f, 0.97f, 0.98f), Foot = new Color(0.60f, 0.60f, 0.78f), Lamps = 0.3f
        };

        /// <summary>Chapter 4: the goodbye. A deep blue night, and every warm window and lamp glowing against it.</summary>
        internal static readonly Mood Night = new Mood
        {
            Name = "Night", Temperature = -8f, Tint = 4f, Contrast = 14f, Saturation = 0f, Exposure = 0f,
            SplitShadows = new Color(0.25f, 0.30f, 0.60f), SplitHighlights = new Color(1f, 0.75f, 0.45f), Balance = -30f,
            Bloom = 1.5f, BloomTint = new Color(1f, 0.76f, 0.45f),
            Vignette = 0.36f, VignetteColour = new Color(0.03f, 0.03f, 0.10f),
            Head = new Color(0.95f, 0.95f, 1.02f), Foot = new Color(0.52f, 0.55f, 0.75f), Lamps = 0.4f
        };

        /// <summary>Chapter 5: the same hill, and nobody under the maple. The colour drained, the warmth faded.</summary>
        internal static readonly Mood Grief = new Mood
        {
            Name = "Grief", Temperature = 2f, Tint = 0f, Contrast = 8f, Saturation = -28f, Exposure = -0.05f,
            SplitShadows = new Color(0.40f, 0.42f, 0.55f), SplitHighlights = new Color(0.95f, 0.85f, 0.72f), Balance = -10f,
            Bloom = 0.6f, BloomTint = new Color(1f, 0.90f, 0.80f),
            Vignette = 0.40f, VignetteColour = new Color(0.08f, 0.07f, 0.08f),
            Head = new Color(1f, 0.98f, 0.95f), Foot = new Color(0.68f, 0.68f, 0.74f), Lamps = 0.2f
        };

        /// <summary>Prologue and epilogue: winter, years later. Cold blue outside, the kitchen's light warm.</summary>
        internal static readonly Mood Winter = new Mood
        {
            Name = "Winter", Temperature = -10f, Tint = 0f, Contrast = 12f, Saturation = -14f, Exposure = 0f,
            SplitShadows = new Color(0.30f, 0.38f, 0.60f), SplitHighlights = new Color(1f, 0.85f, 0.68f), Balance = -20f,
            Bloom = 1.0f, BloomTint = new Color(1f, 0.82f, 0.60f),
            Vignette = 0.38f, VignetteColour = new Color(0.04f, 0.05f, 0.10f),
            Head = new Color(0.98f, 0.98f, 1.02f), Foot = new Color(0.62f, 0.66f, 0.80f), Lamps = 0.3f
        };

        // Lights the bloom should catch: their materials, their colour, and how far into HDR they go.
        static readonly (string name, Color colour, float intensity)[] Glows =
        {
            ("WindowGlow", new Color(1f, 0.60f, 0.27f), 1.3f),
            ("LampBulb", new Color(1f, 0.78f, 0.50f), 1.6f),
            ("LampGlow", new Color(1f, 0.76f, 0.46f), 1.6f),
            ("PumpkinGlow", new Color(1f, 0.66f, 0.22f), 1.7f),
        };

        /// <summary>Gives the open scene its mood. Call once, after the scene is built, before it is saved.</summary>
        internal static void Apply(Mood mood)
        {
            var moodObject = new GameObject("Mood");
            var volume = moodObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = EnsureProfile(mood);
            moodObject.AddComponent<CharacterMood>().Set(mood.Head, mood.Foot, mood.Lamps);

            foreach (Camera camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
                camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            foreach ((string name, Color colour, float intensity) in Glows)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>($"{SceneKit.Root}/Art/Materials/{name}.mat");
                if (material == null)
                    continue;
                material.SetColor("_BaseColor", new Color(colour.r * intensity, colour.g * intensity, colour.b * intensity, 1f));
                // Lit windows and the shop's glass: room light shadowed toward the frame, sheens across the pane.
                if (name == "WindowGlow")
                    material.SetTexture("_BaseMap", SurfaceKit.WindowPane());
                EditorUtility.SetDirty(material);
            }
        }

        static VolumeProfile EnsureProfile(Mood mood)
        {
            const string folder = SceneKit.Root + "/Data/Moods";
            System.IO.Directory.CreateDirectory(folder);
            string path = $"{folder}/{mood.Name}.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            // No tonemapping: the world is painted in display colours, and a tonemapper bleached the warm windows white.
            Get<Tonemapping>(profile).mode.Override(TonemappingMode.None);

            var balance = Get<WhiteBalance>(profile);
            balance.temperature.Override(mood.Temperature);
            balance.tint.Override(mood.Tint);

            var adjust = Get<ColorAdjustments>(profile);
            adjust.contrast.Override(mood.Contrast);
            adjust.saturation.Override(mood.Saturation);
            adjust.postExposure.Override(mood.Exposure);

            var split = Get<SplitToning>(profile);
            split.shadows.Override(mood.SplitShadows);
            split.highlights.Override(mood.SplitHighlights);
            split.balance.Override(mood.Balance);

            var bloom = Get<Bloom>(profile);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(mood.Bloom);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(mood.BloomTint);

            var vignette = Get<Vignette>(profile);
            vignette.intensity.Override(mood.Vignette);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(mood.VignetteColour);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static T Get<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>();
                component.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(component);
            return component;
        }
    }
}
