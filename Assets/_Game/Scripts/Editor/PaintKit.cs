using System.IO;
using UnityEditor;
using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The painted layer over the low-poly world (see docs/ArtDirection.md): foliage drawn as flat canopy shapes
    /// tinted per chapter, plank-textured walls with a dark roofline, and light drawn as soft cones.
    /// Sprites are unlit, so everything painted is multiplied by the chapter's light, which BuildLighting sets.
    /// </summary>
    internal static class PaintKit
    {
        /// <summary>The colour of the chapter's light on unlit painted things. Set by SceneKit.BuildLighting.</summary>
        internal static Color SceneLight = Color.white;

        internal static void SetSceneLight(Color ambient, Color sun, float intensity)
        {
            Color mix = ambient + sun * intensity * 0.35f;
            SceneLight = new Color(Mathf.Clamp01(mix.r), Mathf.Clamp01(mix.g), Mathf.Clamp01(mix.b), 1f);
        }

        // ---------------------------------------------------------------- foliage

        const int CanopyVariants = 3;

        /// <summary>
        /// A canopy shape one unit square, pivot at its bottom centre: overlapping round clumps with a scalloped
        /// edge, lighter at the top, with a few lighter dabs of leaves. White, so a tint gives it its colour.
        /// </summary>
        static Sprite Canopy(int variant)
        {
            variant = Mathf.Abs(variant) % CanopyVariants;
            return EnsureSprite($"Background/Canopy{variant}", 256, 256, 256f, (u, v) => PaintCanopy(u, v, variant));
        }

        static Color PaintCanopy(float u, float v, int variant)
        {
            // Clumps: a big central one and several around it, varied per variant.
            var clumps = new Vector3[8];
            var random = new System.Random(101 + variant * 17);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            clumps[0] = new Vector3(0.5f, 0.48f, 0.3f);
            for (int i = 1; i < clumps.Length; i++)
            {
                float angle = i / 7f * Mathf.PI * 2f + variant;
                clumps[i] = new Vector3(0.5f + Mathf.Cos(angle) * Next(0.16f, 0.24f), 0.5f + Mathf.Sin(angle) * Next(0.13f, 0.2f), Next(0.13f, 0.2f));
            }
            bool Inside(float x, float y)
            {
                foreach (Vector3 c in clumps)
                    if (InCircle(x, y, c.x, c.y, c.z))
                        return true;
                return false;
            }
            if (!Inside(u, v))
                return Color.clear;
            // Scalloped edge: small bites taken out of the rim only, never holes in the middle.
            const float rim = 0.035f;
            bool onRim = !(Inside(u + rim, v) && Inside(u - rim, v) && Inside(u, v + rim) && Inside(u, v - rim));
            if (onRim && Noise(u, v, 22, 22, 7 + variant) < 0.3f)
                return Color.clear;
            bool dab = false;
            for (int i = 1; i < clumps.Length; i++)
                // A lighter dab inside the upper clumps, where the light catches the leaves.
                if (clumps[i].y > 0.5f)
                    dab |= InCircle(u, v, clumps[i].x + 0.03f, clumps[i].y + 0.04f, clumps[i].z * 0.45f);
            float shade = Mathf.Lerp(0.72f, 1f, Ramp(0.2f, 0.85f, v));
            if (dab)
                shade = Mathf.Min(1f, shade + 0.12f);
            // A darker underside, where the canopy shades itself.
            if (v < 0.3f && !InCircle(u, v, 0.5f, 0.52f, 0.28f))
                shade *= 0.82f;
            return new Color(shade, shade, shade, 1f);
        }

        /// <summary>A painted canopy, its centre at the given position, tinted by colour and the chapter's light.</summary>
        internal static SpriteRenderer AddCanopy(Transform parent, string name, Vector3 centre, float width, float height, Color colour, int variant)
        {
            SpriteRenderer canopy = AddSprite(parent, name, Canopy(variant));
            canopy.transform.localPosition = centre - Vector3.up * height * 0.5f;
            canopy.transform.localScale = new Vector3(width, height, 1f);
            canopy.color = colour * SceneLight;
            canopy.gameObject.isStatic = true;
            return canopy;
        }

        internal static Color BaseColour(Material material) =>
            material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;

        // ---------------------------------------------------------------- walls

        /// <summary>A pale plank texture: faint horizontal boards with a little grain, tinted by the wall colour.</summary>
        internal static Texture2D Planks() => EnsureTexture("Planks", 256, 256, (u, v) =>
        {
            float board = Mathf.Repeat(v * 9f, 1f);
            float shade = board < 0.08f ? 0.8f : 0.94f + Noise(u, v * 9f, 8, 9, 5) * 0.06f;
            if (board > 0.08f && board < 0.2f)
                shade += 0.03f;
            return new Color(shade, shade, shade, 1f);
        });

        /// <summary>Gives a wall material the plank texture, keeping its colour. A texture set by hand is kept.</summary>
        internal static void Plank(Material wall)
        {
            if (wall.GetTexture("_BaseMap") != null)
                return;
            wall.SetTexture("_BaseMap", Planks());
            EditorUtility.SetDirty(wall);
        }

        // ---------------------------------------------------------------- light

        static Sprite Cone() => EnsureSprite("Background/LightCone", 128, 256, 256f, (u, v) =>
        {
            // Narrow at the lamp (top), widening to the ground, brightest near the lamp, soft at the sides.
            float half = Mathf.Lerp(0.5f, 0.12f, v);
            float across = Mathf.Abs(u - 0.5f) / half;
            if (across > 1f)
                return Color.clear;
            float alpha = Mathf.Lerp(0.05f, 0.5f, v * v) * (1f - Ramp(0.55f, 1f, across));
            return new Color(1f, 1f, 1f, alpha);
        });

        /// <summary>A soft cone of light hanging from a lamp at the given position, down to the ground.</summary>
        internal static GameObject AddLightCone(Transform parent, Vector3 lampPosition, float height, float spread, Color colour)
        {
            SpriteRenderer cone = AddSprite(parent, "LightCone", Cone());
            cone.transform.localPosition = lampPosition - Vector3.up * height;
            // The sprite is half a unit wide and one tall.
            cone.transform.localScale = new Vector3(spread * 2f, height, 1f);
            cone.color = colour;
            cone.sortingOrder = -5;
            return cone.gameObject;
        }
    }
}
