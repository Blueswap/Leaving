using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// What every built surface is made of. Each environment material uses the Leaving/World shader, which projects
    /// its texture from world space, so texture density is the same on every block whatever its size. The textures
    /// here are pale, tileable detail (grain, mortar, seams, weave) that the material's colour tints.
    /// </summary>
    internal static class SurfaceKit
    {
        internal const string ShaderName = "Leaving/World";

        /// <summary>Texture and repeats per world unit for each material, by material name.</summary>
        static readonly Dictionary<string, (string Texture, float Scale)> Surfaces = new Dictionary<string, (string, float)>
        {
            // Wood
            ["BenchWood"] = ("WoodGrain", 1.2f), ["BoatWood"] = ("Planks", 0.8f), ["Driftwood"] = ("WoodGrain", 1.2f),
            ["Sleeper"] = ("WoodGrain", 1.4f), ["FencePaint"] = ("Planks", 0.9f), ["HouseDark"] = ("WoodGrain", 1.2f),
            ["FloorWood"] = ("Floorboards", 0.45f), ["Worktop"] = ("WoodGrain", 1.4f), ["KitchenCupboard"] = ("Panels", 0.9f),
            ["Wardrobe"] = ("Panels", 0.9f), ["Wainscot"] = ("Panels", 0.9f), ["DeskWood"] = ("WoodGrain", 1.2f),
            // Walls
            ["HouseWall"] = ("Planks", 0.45f), ["HouseWallBlue"] = ("Planks", 0.45f), ["HouseWallSage"] = ("Planks", 0.45f),
            ["HouseWallGrey"] = ("Planks", 0.45f), ["KitchenWall"] = ("WallpaperCheck", 0.7f), ["BedroomWall"] = ("Wallpaper", 0.6f),
            ["ShopPlaster"] = ("Plaster", 0.25f), ["ShopBrick"] = ("Brick", 0.55f), ["StationBrick"] = ("Brick", 0.55f),
            ["ShopFront"] = ("Panels", 0.7f), ["Splashback"] = ("Tiles", 1.6f),
            // Ground
            ["KitchenTiles"] = ("Tiles", 0.7f), ["Pavement"] = ("Paving", 0.35f), ["Kerb"] = ("Concrete", 0.6f),
            ["Platform"] = ("Paving", 0.28f), ["Asphalt"] = ("Asphalt", 0.3f), ["Ballast"] = ("Gravel", 0.9f),
            ["Gravel"] = ("Gravel", 0.9f), ["RiverGravel"] = ("Gravel", 1.1f), ["DuskGrass"] = ("Turf", 0.35f), ["ValleyField"] = ("Turf", 0.12f),
["Rug"] = ("Weave", 2f), ["RugBorder"] = ("Weave", 2f),
            // Roofs, fabric, metal, stone
            ["HouseRoof"] = ("RoofTiles", 0.7f), ["Blanket"] = ("Check", 1.2f), ["Linen"] = ("Weave", 2.4f),
            ["Cushion"] = ("Weave", 2.4f), ["Tablecloth"] = ("Check", 1.6f), ["Curtain"] = ("Weave", 2f),
            ["Quilt"] = ("Check", 1.2f), ["Cardboard"] = ("Weave", 1f), ["DarkMetal"] = ("Metal", 1f), ["Rail"] = ("Metal", 1f),
            ["Carriage"] = ("Metal", 0.6f), ["Fridge"] = ("Metal", 0.6f), ["Stone"] = ("Stone", 0.8f),
            ["RiverRock"] = ("Stone", 0.8f), ["Pebble"] = ("Stone", 1.4f), ["PebblePale"] = ("Stone", 1.4f), ["Moss"] = ("Turf", 1.2f), ["RiverBed"] = ("Stone", 0.5f), ["Shutter"] = ("Shutter", 0.9f),
            ["MailboxRed"] = ("Metal", 1f), ["MailboxGreen"] = ("Metal", 1f), ["Radiator"] = ("Shutter", 2.5f),
            ["BookSpines"] = ("Spines", 1.6f)
        };

        /// <summary>
        /// Puts a Lit material on the world shader, keeping its colour and any texture it already has, and adds its
        /// surface texture when it has none. Called by SceneKit.EnsureMaterial, so every rebuild converts old materials.
        /// </summary>
        internal static void Apply(Material material, string name)
        {
            var shader = Shader.Find(ShaderName);
            if (shader == null || material == null)
                return;
            bool changed = false;
            if (material.shader != shader)
            {
                if (material.shader.name != "Universal Render Pipeline/Lit")
                    return;
                Color colour = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : Color.white;
                Texture texture = material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : null;
                material.shader = shader;
                material.SetColor("_BaseColor", colour);
                material.SetTexture("_BaseMap", texture);
                material.SetTextureScale("_BaseMap", Vector2.one);
                // The painted ground and bark textures each cover several units.
                material.SetFloat("_WorldScale", texture != null ? 0.25f : 0.5f);
                changed = true;
            }
            if (material.GetTexture("_BaseMap") == null && Surfaces.TryGetValue(name, out (string Texture, float Scale) surface))
            {
                material.SetTexture("_BaseMap", Texture(surface.Texture));
                material.SetFloat("_WorldScale", surface.Scale);
                changed = true;
            }
            if (Sections.TryGetValue(name, out (float Fade, float Lip, Color LipColour, Color FadeColour) section)
                && (material.GetFloat("_FadeDepth") != section.Fade || material.GetFloat("_LipWidth") != section.Lip
                    || material.GetColor("_LipColor") != section.LipColour || material.GetColor("_FadeColor") != section.FadeColour))
            {
                material.SetFloat("_FadeDepth", section.Fade);
                material.SetFloat("_LipWidth", section.Lip);
                material.SetColor("_LipColor", section.LipColour);
                material.SetColor("_FadeColor", section.FadeColour);
                changed = true;
            }
            if (changed)
                EditorUtility.SetDirty(material);
        }

        /// <summary>
        /// The faces cut through the ground (the near edge of every area's strip): how fast they sink into shadow, and
        /// the turf lip hanging over the top, by material name.
        /// </summary>
        static readonly Dictionary<string, (float, float, Color, Color)> Sections = new Dictionary<string, (float, float, Color, Color)>
        {
            ["Earth"] = (1.5f, 0.09f, new Color(0.42f, 0.46f, 0.21f), new Color(0.10f, 0.07f, 0.06f)),
            ["Kerb"] = (1.2f, 0f, Color.black, new Color(0.08f, 0.08f, 0.10f)),
            ["FloorSection"] = (1.5f, 0f, Color.black, new Color(0.07f, 0.05f, 0.05f)),
            ["PlatformFace"] = (1.5f, 0f, Color.black, new Color(0.07f, 0.07f, 0.09f)),
            ["RiverSection"] = (1.8f, 0f, Color.black, new Color(0.06f, 0.09f, 0.10f))
        };

        // ---------------------------------------------------------------- textures

        static readonly Dictionary<string, Func<float, float, float>> Painters = new Dictionary<string, Func<float, float, float>>
        {
            ["WoodGrain"] = WoodGrain, ["Floorboards"] = Floorboards, ["Planks"] = PlanksGrey, ["Panels"] = Panels,
            ["Brick"] = Brick, ["Plaster"] = Plaster, ["Wallpaper"] = Wallpaper, ["WallpaperCheck"] = WallpaperCheck,
            ["Tiles"] = Tiles, ["Paving"] = Paving, ["Concrete"] = Concrete, ["Asphalt"] = Asphalt, ["Gravel"] = Gravel,
            ["Turf"] = Turf, ["RoofTiles"] = RoofTiles, ["Check"] = Check, ["Weave"] = Weave, ["Metal"] = Metal,
            ["Stone"] = StoneTexture, ["Shutter"] = Shutter, ["Spines"] = Spines
        };

        internal static Texture2D Texture(string name)
        {
            Func<float, float, float> paint = Painters[name];
            return EnsureTexture("Surface_" + name, 256, 256, (u, v) =>
            {
                float shade = Mathf.Clamp01(paint(u, v));
                return new Color(shade, shade, shade, 1f);
            });
        }

        static float N(float u, float v, int cells, int seed) => Noise(u, v, cells, cells, seed);
        static float Line(float value, float width) => Mathf.Repeat(value, 1f) < width ? 1f : 0f;

        static float WoodGrain(float u, float v)
        {
            float wave = Mathf.Sin((v * 9f + N(u, v, 6, 3) * 1.6f) * Mathf.PI * 2f);
            return 0.86f + wave * 0.05f + (N(u, v, 32, 4) - 0.5f) * 0.08f;
        }

        static float Floorboards(float u, float v)
        {
            float rows = v * 6f;
            int row = Mathf.FloorToInt(rows);
            float along = Mathf.Repeat(u + row * 0.37f, 1f);
            if (Line(rows, 0.05f) > 0f || along < 0.012f)
                return 0.6f;
            float board = 0.84f + (Hash(row, 0, 6, 1, 5) - 0.5f) * 0.12f;
            return board + Mathf.Sin((rows * 3f + N(u, v, 8, 6)) * 6.28f) * 0.03f + (N(u, v, 40, 7) - 0.5f) * 0.05f;
        }

        static float PlanksGrey(float u, float v)
        {
            float board = Mathf.Repeat(v * 8f, 1f);
            float shade = board < 0.07f ? 0.72f : 0.93f + N(u, v * 8f, 10, 5) * 0.06f;
            return board > 0.07f && board < 0.18f ? shade + 0.03f : shade;
        }

        static float Panels(float u, float v)
        {
            float x = Mathf.Repeat(u * 2f, 1f), y = Mathf.Repeat(v * 2f, 1f);
            bool frame = x < 0.08f || x > 0.92f || y < 0.08f || y > 0.92f;
            bool bevel = !frame && (x < 0.12f || y > 0.88f);
            return (frame ? 0.9f : bevel ? 0.78f : 0.86f) + (N(u, v, 24, 8) - 0.5f) * 0.05f;
        }

        static float Brick(float u, float v)
        {
            float rows = v * 8f;
            int row = Mathf.FloorToInt(rows);
            float x = u * 4f + (row % 2) * 0.5f;
            if (Line(rows, 0.12f) > 0f || Line(x, 0.05f) > 0f)
                return 0.97f;
            return 0.74f + (Hash(Mathf.FloorToInt(x), row, 4, 8, 9) - 0.5f) * 0.18f + (N(u, v, 48, 10) - 0.5f) * 0.08f;
        }

        static float Plaster(float u, float v) => 0.88f + (N(u, v, 6, 11) - 0.5f) * 0.1f + (N(u, v, 40, 12) - 0.5f) * 0.05f;

        static float Wallpaper(float u, float v)
        {
            float stripe = Mathf.Repeat(u * 6f, 1f);
            float shade = stripe < 0.5f ? 0.95f : 0.88f;
            // Small sprigs in the darker stripes.
            float sx = Mathf.Repeat(u * 6f, 1f) - 0.75f, sy = Mathf.Repeat(v * 6f + (Mathf.Floor(u * 6f) % 2) * 0.5f, 1f) - 0.5f;
            if (stripe >= 0.5f && sx * sx + sy * sy < 0.012f)
                shade = 0.8f;
            return shade + (N(u, v, 30, 13) - 0.5f) * 0.03f;
        }

        static float WallpaperCheck(float u, float v)
        {
            bool a = Line(u * 8f, 0.12f) > 0f, b = Line(v * 8f, 0.12f) > 0f;
            return (a && b ? 0.82f : a || b ? 0.89f : 0.96f) + (N(u, v, 30, 14) - 0.5f) * 0.03f;
        }

        static float Tiles(float u, float v)
        {
            if (Line(u * 4f, 0.04f) > 0f || Line(v * 4f, 0.04f) > 0f)
                return 0.7f;
            int tx = Mathf.FloorToInt(u * 4f), ty = Mathf.FloorToInt(v * 4f);
            return ((tx + ty) % 2 == 0 ? 0.95f : 0.86f) + (N(u, v, 16, 15) - 0.5f) * 0.04f;
        }

        static float Paving(float u, float v)
        {
            float rows = v * 2f;
            float x = u * 2f + Mathf.Floor(rows) * 0.5f;
            if (Line(rows, 0.03f) > 0f || Line(x, 0.03f) > 0f)
                return 0.7f;
            return 0.86f + (Hash(Mathf.FloorToInt(x), Mathf.FloorToInt(rows), 2, 2, 16) - 0.5f) * 0.08f + (N(u, v, 60, 17) - 0.5f) * 0.1f;
        }

        static float Concrete(float u, float v) => 0.85f + (N(u, v, 20, 18) - 0.5f) * 0.08f + (N(u, v, 80, 19) - 0.5f) * 0.1f;
        static float Asphalt(float u, float v) => 0.82f + (N(u, v, 90, 20) - 0.5f) * 0.25f + (N(u, v, 8, 21) - 0.5f) * 0.06f;
        static float Gravel(float u, float v) => 0.72f + N(u, v, 36, 22) * 0.28f - (N(u, v, 72, 23) > 0.75f ? 0.15f : 0f);
        static float Turf(float u, float v) => 0.82f + (N(u, v, 10, 24) - 0.5f) * 0.12f + (N(u, v, 64, 25) - 0.5f) * 0.16f;

        static float RoofTiles(float u, float v)
        {
            float rows = v * 6f;
            float y = Mathf.Repeat(rows, 1f);
            float x = Mathf.Repeat(u * 6f + Mathf.Floor(rows) * 0.5f, 1f) - 0.5f;
            // Rounded lower edges, a shadow under each row.
            float edge = 0.18f + x * x * 0.6f;
            return y < edge ? 0.62f : 0.9f + (N(u, v, 30, 26) - 0.5f) * 0.08f;
        }

        static float Check(float u, float v)
        {
            bool a = Mathf.Repeat(u * 6f, 1f) < 0.5f, b = Mathf.Repeat(v * 6f, 1f) < 0.5f;
            return (a && b ? 0.72f : a || b ? 0.86f : 1f) + (N(u, v, 96, 27) - 0.5f) * 0.04f;
        }

        static float Weave(float u, float v) =>
            0.9f + Mathf.Sin(u * 160f) * Mathf.Sin(v * 160f) * 0.04f + (N(u, v, 24, 28) - 0.5f) * 0.05f;

        static float Metal(float u, float v) => 0.9f + (N(u * 0.2f, v, 64, 29) - 0.5f) * 0.06f;
        static float StoneTexture(float u, float v) => 0.8f + (N(u, v, 8, 30) - 0.5f) * 0.18f + (N(u, v, 48, 31) - 0.5f) * 0.1f;
        static float Shutter(float u, float v) => Mathf.Repeat(v * 16f, 1f) < 0.18f ? 0.7f : 0.92f;

        static float Spines(float u, float v)
        {
            int book = Mathf.FloorToInt(u * 10f);
            float shade = 0.65f + Hash(book, 0, 10, 1, 32) * 0.35f;
            float x = Mathf.Repeat(u * 10f, 1f);
            if (x < 0.06f)
                return 0.4f;
            if (Mathf.Abs(Mathf.Repeat(v, 1f) - 0.75f) < 0.03f)
                return shade + 0.15f;
            return shade;
        }
    }
}
