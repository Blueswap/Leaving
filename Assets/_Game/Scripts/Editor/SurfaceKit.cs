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
            ["FloorWood"] = ("Floorboards", 0.45f), ["Worktop"] = ("WoodGrain", 1.4f),
            ["Wainscot"] = ("Panels", 0.9f), ["DeskWood"] = ("WoodGrain", 1.2f),
            // Walls
            ["HouseWall"] = ("Planks", 0.45f), ["HouseWallBlue"] = ("Planks", 0.45f), ["HouseWallSage"] = ("Planks", 0.45f),
            ["HouseWallGrey"] = ("Planks", 0.45f), ["KitchenWall"] = ("WallpaperCheck", 0.7f), ["BedroomWall"] = ("Wallpaper", 0.6f),
            ["ShopPlaster"] = ("Plaster", 0.25f), ["ShopBrick"] = ("Brick", 0.55f), ["StationBrick"] = ("Brick", 0.55f),
            // Glass that is not lit from inside: dark panes and the bus shelter.
            ["WindowDark"] = ("GlassDark", 0.6f), ["ShelterGlass"] = ("GlassDark", 0.5f),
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
            ["Carriage"] = ("Metal", 0.6f), ["Stone"] = ("Stone", 0.8f), ["BridgeStone"] = ("Ashlar", 0.5f),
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
            float grime = Grimes.TryGetValue(name, out float amount) ? amount : 0f;
            if (material.HasProperty("_Grime") && material.GetFloat("_Grime") != grime)
            {
                material.SetFloat("_Grime", grime);
                material.SetFloat("_GrimeHeight", 1.1f);
                changed = true;
            }
            if (changed)
                EditorUtility.SetDirty(material);
        }

        /// <summary>
        /// Outside walls that darken toward the ground in uneven streaks, where rain splashes up and dirt collects
        /// (Leaving/World's grime), by material name, with how dark it gets at the foot.
        /// </summary>
        static readonly Dictionary<string, float> Grimes = new Dictionary<string, float>
        {
            ["HouseWall"] = 0.32f, ["HouseWallBlue"] = 0.32f, ["HouseWallSage"] = 0.32f, ["HouseWallGrey"] = 0.32f,
            ["ShopBrick"] = 0.28f, ["StationBrick"] = 0.28f, ["ShopPlaster"] = 0.3f, ["ShopFront"] = 0.25f,
            ["FencePaint"] = 0.25f
        };

        /// <summary>
        /// A lit window pane, one per face: warm room light brightest in the middle and a little toward the top,
        /// shadowed toward the frame, with two diagonal sheens across the glass. Tints the window's glow colour.
        /// </summary>
        internal static Texture2D WindowPane() => EnsureTexture("Surface_WindowPane", 256, 256, (u, v) =>
        {
            float dx = Mathf.Abs(u - 0.5f) * 2f, dy = Mathf.Abs(v - 0.55f) * 2f;
            float room = 0.9f - 0.16f * Mathf.Pow(Mathf.Max(dx, dy), 3f) - 0.05f * (1f - v);
            float frame = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
            room *= Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(frame / 0.07f));
            float d = Mathf.Repeat(u + v * 0.65f, 1.3f);
            float sheen = (d > 0.38f && d < 0.5f ? 0.12f : 0f) + (d > 0.56f && d < 0.6f ? 0.08f : 0f);
            float shade = Mathf.Clamp01(room + sheen);
            return new Color(shade, shade, shade, 1f);
        });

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
            ["Stone"] = StoneTexture, ["Shutter"] = Shutter, ["Spines"] = Spines, ["GlassDark"] = GlassDark, ["Ashlar"] = Ashlar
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

        /// <summary>
        /// Clapboard siding: each board overlaps the one below, so a dark shadow line runs under it and its lower lip
        /// catches the light, shading back toward the top where the next board covers it. Boards differ a little in
        /// tone, have butt joints at random places, grain and the odd knot, and the paint is weathered in patches.
        /// </summary>
        static float PlanksGrey(float u, float v)
        {
            const int boards = 8;
            float rows = v * boards;
            int row = Mathf.FloorToInt(rows);
            float y = rows - row;
            if (y < 0.07f)
                return 0.5f + y * 3f;
            float shade = y < 0.15f ? 1f : Mathf.Lerp(0.92f, 0.8f, (y - 0.15f) / 0.85f);
            shade += (Hash(row, 0, boards, 1, 40) - 0.5f) * 0.1f;
            // Butt joints where two lengths of board meet.
            float joint = Mathf.Repeat(u + Hash(row, 1, boards, 2, 41), 1f);
            if (joint < 0.008f)
                return 0.6f;
            // Grain along the board, a knot now and then.
            shade += (Noise(u, v, 6, boards * 8, 42) - 0.5f) * 0.07f;
            float kx = Mathf.Repeat(u * 2f + Hash(row, 3, boards, 4, 43), 1f) - 0.5f, ky = y - 0.55f;
            if (Hash(row, 5, boards, 6, 44) > 0.6f && kx * kx * 40f + ky * ky * 18f < 0.25f)
                shade -= 0.12f;
            // Weathered paint.
            shade += (N(u, v, 5, 45) - 0.5f) * 0.08f;
            return shade;
        }

        /// <summary>
        /// Ashlar: squared stone blocks in courses of two heights, the joints staggered, each block a little different
        /// in tone with a weathered face and a darker lower edge.
        /// </summary>
        static float Ashlar(float u, float v)
        {
            float rows = v * 4f;
            int row = Mathf.FloorToInt(rows);
            float y = rows - row;
            float x = u * (row % 2 == 0 ? 2f : 3f) + (row % 2) * 0.33f;
            float bx = Mathf.Repeat(x, 1f);
            if (y < 0.06f || bx < 0.03f)
                return 0.55f;
            int block = Mathf.FloorToInt(x);
            float tone = 0.8f + (Hash(block, row, 3, 4, 51) - 0.5f) * 0.2f;
            tone -= y < 0.2f ? (0.2f - y) * 0.5f : 0f;
            return tone + (N(u, v, 40, 52) - 0.5f) * 0.12f + (N(u, v, 6, 53) - 0.5f) * 0.08f;
        }

        /// <summary>Dark glass: reflections of the sky in diagonal streaks over the dark room behind.</summary>
        static float GlassDark(float u, float v)
        {
            float d = Mathf.Repeat(u + v * 0.7f, 1f);
            float shade = 0.72f + (N(u, v, 6, 46) - 0.5f) * 0.1f;
            if (d > 0.1f && d < 0.2f)
                shade += 0.22f;
            else if (d > 0.26f && d < 0.29f)
                shade += 0.15f;
            return shade;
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
            float my = Mathf.Repeat(rows, 1f), mx = Mathf.Repeat(x, 1f);
            // Recessed mortar, pale, with a shadow along the top of each joint.
            if (my < 0.12f || mx < 0.05f)
                return my > 0.09f && my < 0.12f ? 0.7f : 0.98f;
            int brick = Mathf.FloorToInt(x);
            float tone = 0.66f + (Hash(brick, row, 4, 8, 9) - 0.5f) * 0.3f;
            // Now and then a darker, burnt brick.
            if (Hash(brick, row, 4, 8, 47) > 0.88f)
                tone -= 0.14f;
            // Edges a little worn and rounded, a fine speckle over the face.
            float edge = Mathf.Min(Mathf.Min(my - 0.12f, 1f - my), Mathf.Min(mx - 0.05f, 1f - mx) * 0.5f);
            tone *= Mathf.Lerp(0.88f, 1f, Mathf.Clamp01(edge / 0.06f));
            return tone + (N(u, v, 64, 10) - 0.5f) * 0.12f;
        }

        /// <summary>Rendered plaster: broad patches of damp and repair, and a fine trowelled texture.</summary>
        static float Plaster(float u, float v) => 0.86f + (N(u, v, 4, 11) - 0.5f) * 0.16f + (N(u, v, 40, 12) - 0.5f) * 0.08f;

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
                return 0.58f;
            return 0.84f + (Hash(Mathf.FloorToInt(x), Mathf.FloorToInt(rows), 2, 2, 16) - 0.5f) * 0.16f + (N(u, v, 60, 17) - 0.5f) * 0.12f
                   + (N(u, v, 8, 48) - 0.5f) * 0.08f;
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
            if (y < edge)
                return 0.52f;
            // Each tile a little different, lit along its lower edge, with lichen speckle.
            int tile = Mathf.FloorToInt(u * 6f + Mathf.Floor(rows) * 0.5f);
            float tone = 0.86f + (Hash(tile, Mathf.FloorToInt(rows), 6, 6, 49) - 0.5f) * 0.16f;
            tone += (y < edge + 0.1f ? 0.08f : 0f) - (y - edge) * 0.1f;
            return tone + (N(u, v, 30, 26) - 0.5f) * 0.1f - (N(u, v, 90, 50) > 0.8f ? 0.08f : 0f);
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
