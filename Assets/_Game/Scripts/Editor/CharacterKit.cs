using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Cut-out characters: each one is a set of painted parts (legs, body, arms, head, ears, scarf, tail) on a
    /// hierarchy of joints, animated by rotating and lifting the joints. Because every frame uses the same parts,
    /// the character never changes shape between frames.
    ///
    /// The narrator is a hare in a navy coat and mustard scarf; Someone is a young deer, no antlers, in a rust
    /// sweater with a band of leaves. Art direction: flat colour, each
    /// character one whole shape, small dark accents, a faint line round the outside only. See docs/ArtDirection.md.
    ///
    /// Parts and clips are generated once and kept, like every other generated asset. To repaint, use
    /// Leaving > Build > Repaint Characters, which deletes them and rebuilds every chapter.
    /// </summary>
    internal static partial class CharacterKit
    {
        const float PixelsPerUnit = 400f;
        const string SpriteFolder = "Characters/Rig";
        const string AnimationFolder = Root + "/Art/Animations";

        // ---------------------------------------------------------------- palettes

        internal struct Palette
        {
            public Color Fur, FurShade, Cream, Inner, Cloth, ClothShade, Accent, AccentShade, Dark, Nose;
        }

        static readonly Palette Hare = new Palette
        {
            Fur = new Color(0.80f, 0.64f, 0.47f), FurShade = new Color(0.64f, 0.48f, 0.34f),
            Cream = new Color(0.96f, 0.90f, 0.79f), Inner = new Color(0.93f, 0.68f, 0.64f),
            Cloth = new Color(0.25f, 0.34f, 0.50f), ClothShade = new Color(0.18f, 0.25f, 0.39f),
            Accent = new Color(0.92f, 0.70f, 0.24f), AccentShade = new Color(0.76f, 0.54f, 0.16f),
            Dark = new Color(0.13f, 0.10f, 0.10f), Nose = new Color(0.82f, 0.47f, 0.47f)
        };

        static readonly Palette Deer = new Palette
        {
            Fur = new Color(0.68f, 0.44f, 0.27f), FurShade = new Color(0.53f, 0.32f, 0.19f),
            Cream = new Color(0.95f, 0.87f, 0.73f), Inner = new Color(0.86f, 0.62f, 0.52f),
            Cloth = new Color(0.72f, 0.31f, 0.21f), ClothShade = new Color(0.57f, 0.23f, 0.16f),
            Accent = new Color(0.95f, 0.86f, 0.66f), AccentShade = new Color(0.86f, 0.74f, 0.52f),
            Dark = new Color(0.14f, 0.10f, 0.09f), Nose = new Color(0.12f, 0.09f, 0.09f)
        };

        // ---------------------------------------------------------------- shapes (all in part units)

        static bool Ellipse(Vector2 p, float cx, float cy, float rx, float ry)
        {
            float dx = (p.x - cx) / rx, dy = (p.y - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        static bool Capsule(Vector2 p, float ax, float ay, float bx, float by, float r)
        {
            var a = new Vector2(ax, ay);
            Vector2 ab = new Vector2(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).sqrMagnitude <= r * r;
        }

        /// <summary>A capsule whose radius goes from ra at a to rb at b.</summary>
        static bool Taper(Vector2 p, float ax, float ay, float bx, float by, float ra, float rb)
        {
            var a = new Vector2(ax, ay);
            Vector2 ab = new Vector2(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            float r = Mathf.Lerp(ra, rb, t);
            return (p - (a + ab * t)).sqrMagnitude <= r * r;
        }

        static bool RoundBox(Vector2 p, float cx, float cy, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(p.x - cx) - hw + r, qy = Mathf.Abs(p.y - cy) - hh + r;
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r <= 0f;
        }

        /// <summary>
        /// Flat fill. Parts used to carry their own darker crescent, but shading each part on its own drew a seam
        /// wherever two parts met, so the character read as blocks glued together. A character is now flat colour
        /// throughout: parts of the same colour merge into one shape, and depth comes from the back limbs' tint and
        /// the faint line round the outside. The shade and depth arguments are kept so the shapes read the same.
        /// </summary>
        static Color Tone(Vector2 p, Func<Vector2, bool> shape, Color fill, Color shade, Color under, float depth = 0.028f)
        {
            return shape(p) ? fill : under;
        }

        static Color Over(Color under, bool inside, Color colour) => inside ? colour : under;

        // ---------------------------------------------------------------- parts

        /// <summary>A painted part: its size in units, its pivot (the joint) and how to paint it.</summary>
        sealed class Part
        {
            public string Name;
            public float Width, Height;
            public Vector2 Pivot;
            public Func<Vector2, Color> Paint;
            public Vector2 PivotUnits => new Vector2(Pivot.x * Width, Pivot.y * Height);
        }

        /// <summary>
        /// Takes the machine-perfect edge off a painted part: every edge wanders a little (the shapes are sampled
        /// through a slow, small warp). The colour stays clean and flat, with no grain: a grain painted per part
        /// restarted at every joint and showed where the parts met. No line of its own either: a part laid over
        /// another shows no edge but its colour. The faint line round the whole character comes from the silhouettes
        /// behind it (<see cref="EnsureSilhouette"/>).
        /// </summary>
        static Color HandFinish(Part part, float u, float v)
        {
            const float wander = 0.004f;
            int cellsX = Mathf.Max(2, Mathf.RoundToInt(part.Width * 22f)), cellsY = Mathf.Max(2, Mathf.RoundToInt(part.Height * 22f));
            float x = u * part.Width + (Noise(u, v, cellsX, cellsY, 51) - 0.5f) * wander * 2f;
            float y = v * part.Height + (Noise(u, v, cellsX, cellsY, 52) - 0.5f) * wander * 2f;
            return part.Paint(new Vector2(x, y));
        }

        // The faint line round a character: how far it reaches past the edge, in pixels, and how much darker than
        // the colour at that edge it is.
        const float SilhouetteWidth = 2.2f, SilhouetteShade = 0.74f;
        const int SilhouetteMargin = 4;

        /// <summary>
        /// Every part's shape grown by a couple of pixels and filled with a darker shade of its own edge colour.
        /// A rig draws all its silhouettes behind all its parts, so the parts cover each other's silhouettes and the
        /// line shows only round the outside of the whole character, never where an arm crosses the body.
        /// The sprite is the part's size plus a margin, with the pivot moved to match, so it lines up with the part.
        /// </summary>
        static Sprite EnsureSilhouette(string character, Part part)
        {
            string path = $"{Root}/Art/Sprites/{SpriteFolder}/{character}_{part.Name}_Silhouette.png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                int partW = Mathf.CeilToInt(part.Width * PixelsPerUnit), partH = Mathf.CeilToInt(part.Height * PixelsPerUnit);
                const int m = SilhouetteMargin;
                int width = partW + m * 2, height = partH + m * 2;

                // The finished part, one sample per pixel, on the grown grid.
                var shape = new Color[width * height];
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        float u = (x - m + 0.5f) / partW, v = (y - m + 0.5f) / partH;
                        shape[y * width + x] = u < 0f || u > 1f || v < 0f || v > 1f ? Color.clear : HandFinish(part, u, v);
                    }

                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                int reach = Mathf.CeilToInt(SilhouetteWidth + 1f);
                for (int y = 0; y < height; y++)
                    for (int x = 0; x < width; x++)
                    {
                        // The nearest painted pixel decides the colour; the distance to it gives a soft outer edge.
                        float nearest = float.MaxValue;
                        Color colour = Color.clear;
                        for (int dy = -reach; dy <= reach; dy++)
                            for (int dx = -reach; dx <= reach; dx++)
                            {
                                int sx = x + dx, sy = y + dy;
                                if (sx < 0 || sy < 0 || sx >= width || sy >= height)
                                    continue;
                                Color c = shape[sy * width + sx];
                                float d = Mathf.Sqrt(dx * dx + dy * dy);
                                if (c.a >= 0.5f && d < nearest)
                                {
                                    nearest = d;
                                    colour = c;
                                }
                            }
                        float alpha = Mathf.Clamp01(SilhouetteWidth + 0.5f - nearest);
                        texture.SetPixel(x, y, alpha <= 0f ? Color.clear
                            : new Color(colour.r * SilhouetteShade, colour.g * SilhouetteShade, colour.b * SilhouetteShade, alpha));
                    }
                File.WriteAllBytes(path, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path);
                var pivot = new Vector2((part.Pivot.x * partW + m) / width, (part.Pivot.y * partH + m) / height);
                ImportPart(path, pivot);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static void ImportPart(string path, Vector2 pivot)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        static Sprite EnsurePart(string character, Part part)
        {
            string path = $"{Root}/Art/Sprites/{SpriteFolder}/{character}_{part.Name}.png";
            if (!File.Exists(path))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                int width = Mathf.CeilToInt(part.Width * PixelsPerUnit), height = Mathf.CeilToInt(part.Height * PixelsPerUnit);
                WritePng(path, width, height, (u, v) => HandFinish(part, u, v));
                ImportPart(path, part.Pivot);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ---------------------------------------------------------------- the hare

        static List<Part> HareParts(Palette c)
        {
            var parts = new List<Part>();
            Color clear = Color.clear;

            Color Leg(Vector2 p)
            {
                // Long hind leg: thigh into shin, and the big hare foot pointing forward.
                Color col = Tone(p, q => Taper(q, 0.15f, 0.56f, 0.14f, 0.12f, 0.085f, 0.055f), c.Fur, c.FurShade, clear);
                col = Tone(p, q => Ellipse(q, 0.21f, 0.055f, 0.15f, 0.055f), c.Fur, c.FurShade, col, 0.02f);
                col = Over(col, Ellipse(p, 0.32f, 0.05f, 0.04f, 0.03f), c.Cream);
                return col;
            }
            parts.Add(new Part { Name = "Leg", Width = 0.38f, Height = 0.64f, Pivot = new Vector2(0.15f / 0.38f, 0.56f / 0.64f), Paint = Leg });

            Color Torso(Vector2 p)
            {
                // A short duffel coat, one pear shape: narrow shoulders flaring to a wide hem, with toggles and a hem line.
                bool Coat(Vector2 q) => Taper(q, 0.28f, 0.45f, 0.28f, 0.17f, 0.13f, 0.21f) || Ellipse(q, 0.28f, 0.12f, 0.24f, 0.11f);
                Color col = Tone(p, Coat, c.Cloth, c.ClothShade, clear, 0.04f);
                if (Coat(p))
                {
                    col = Over(col, Mathf.Abs(p.y - 0.06f) < 0.012f, c.ClothShade);
                    col = Over(col, RoundBox(p, 0.38f, 0.36f, 0.028f, 0.012f, 0.01f) || RoundBox(p, 0.38f, 0.24f, 0.028f, 0.012f, 0.01f), c.Accent);
                }
                return col;
            }
            parts.Add(new Part { Name = "Torso", Width = 0.56f, Height = 0.62f, Pivot = new Vector2(0.5f, 0.08f), Paint = Torso });

            Color Arm(Vector2 p)
            {
                Color col = Tone(p, q => Taper(q, 0.11f, 0.40f, 0.12f, 0.13f, 0.07f, 0.06f), c.Cloth, c.ClothShade, clear, 0.03f);
                col = Over(col, Mathf.Abs(p.y - 0.135f) < 0.012f && Capsule(p, 0.11f, 0.4f, 0.12f, 0.13f, 0.06f), c.ClothShade);
                col = Tone(p, q => Ellipse(q, 0.125f, 0.075f, 0.055f, 0.06f), c.Fur, c.FurShade, col, 0.018f);
                return col;
            }
            parts.Add(new Part { Name = "Arm", Width = 0.24f, Height = 0.46f, Pivot = new Vector2(0.11f / 0.24f, 0.40f / 0.46f), Paint = Arm });

            Color Head(Vector2 p)
            {
                // Round skull, a soft muzzle forward, a cheek ruff behind.
                bool Skull(Vector2 q) => Ellipse(q, 0.24f, 0.22f, 0.19f, 0.17f) || Ellipse(q, 0.37f, 0.16f, 0.12f, 0.1f);
                Color col = Tone(p, Skull, c.Fur, c.FurShade, clear, 0.035f);
                col = Over(col, Ellipse(p, 0.40f, 0.14f, 0.09f, 0.065f), c.Cream);
                col = Over(col, Ellipse(p, 0.16f, 0.12f, 0.08f, 0.06f) && Skull(p), c.Cream);
                col = Over(col, Ellipse(p, 0.49f, 0.175f, 0.024f, 0.02f), c.Nose);
                // Eye: dark, with a glint. The lid covers it on a blink.
                col = Over(col, Ellipse(p, 0.33f, 0.255f, 0.034f, 0.04f), c.Dark);
                col = Over(col, Ellipse(p, 0.342f, 0.27f, 0.011f, 0.012f), Color.white);
                // A small mouth line under the nose.
                col = Over(col, Capsule(p, 0.47f, 0.13f, 0.44f, 0.115f, 0.006f), c.FurShade);
                return col;
            }
            parts.Add(new Part { Name = "Head", Width = 0.56f, Height = 0.44f, Pivot = new Vector2(0.22f / 0.56f, 0.06f / 0.44f), Paint = Head });

            Color Ear(Vector2 p)
            {
                Color col = Tone(p, q => Ellipse(q, 0.08f, 0.30f, 0.068f, 0.29f), c.Fur, c.FurShade, clear, 0.025f);
                col = Over(col, Ellipse(p, 0.088f, 0.32f, 0.032f, 0.22f), c.Inner);
                // Dark tips, like a real hare's.
                col = Over(col, Ellipse(p, 0.08f, 0.30f, 0.068f, 0.29f) && p.y > 0.53f, c.Dark);
                return col;
            }
            parts.Add(new Part { Name = "Ear", Width = 0.16f, Height = 0.60f, Pivot = new Vector2(0.5f, 0.03f), Paint = Ear });

            parts.Add(new Part
            {
                Name = "Lid", Width = 0.1f, Height = 0.1f, Pivot = new Vector2(0.5f, 0.5f),
                Paint = p => Over(Over(Color.clear, Ellipse(p, 0.05f, 0.05f, 0.042f, 0.046f), c.FurShade),
                    Capsule(p, 0.015f, 0.035f, 0.085f, 0.035f, 0.007f), c.Dark)
            });

            Color Scarf(Vector2 p)
            {
                bool Wrap(Vector2 q) => RoundBox(q, 0.17f, 0.10f, 0.16f, 0.06f, 0.05f);
                Color col = Tone(p, Wrap, c.Accent, c.AccentShade, clear, 0.02f);
                // Knitted ribs.
                if (Wrap(p) && Mathf.Repeat(p.x * 28f, 1f) < 0.22f)
                    col = c.AccentShade;
                return col;
            }
            parts.Add(new Part { Name = "Scarf", Width = 0.34f, Height = 0.2f, Pivot = new Vector2(0.5f, 0.5f), Paint = Scarf });

            Color ScarfTail(Vector2 p)
            {
                bool Tail(Vector2 q) => RoundBox(q, 0.06f, 0.17f, 0.045f, 0.16f, 0.03f);
                Color col = Tone(p, Tail, c.Accent, c.AccentShade, clear, 0.015f);
                if (Tail(p) && (Mathf.Abs(p.y - 0.09f) < 0.015f || Mathf.Abs(p.y - 0.16f) < 0.015f))
                    col = c.Cloth;
                if (Tail(p) && p.y < 0.03f && Mathf.Repeat(p.x * 40f, 1f) < 0.5f)
                    col = c.AccentShade;
                return col;
            }
            parts.Add(new Part { Name = "ScarfTail", Width = 0.12f, Height = 0.34f, Pivot = new Vector2(0.5f, 0.95f), Paint = ScarfTail });

            parts.Add(new Part
            {
                Name = "Tail", Width = 0.18f, Height = 0.18f, Pivot = new Vector2(0.5f, 0.5f),
                Paint = p => Tone(p, q => Ellipse(q, 0.09f, 0.09f, 0.075f, 0.07f), c.Cream, new Color(0.84f, 0.78f, 0.68f), Color.clear, 0.02f)
            });
            return parts;
        }

        // ---------------------------------------------------------------- the deer

        static List<Part> DeerParts(Palette c)
        {
            var parts = new List<Part>();
            Color clear = Color.clear;

            Color Leg(Vector2 p)
            {
                Color col = Tone(p, q => Taper(q, 0.09f, 0.74f, 0.09f, 0.08f, 0.06f, 0.035f), c.Fur, c.FurShade, clear, 0.02f);
                col = Over(col, RoundBox(p, 0.1f, 0.04f, 0.045f, 0.04f, 0.015f), c.Dark);
                return col;
            }
            parts.Add(new Part { Name = "Leg", Width = 0.2f, Height = 0.8f, Pivot = new Vector2(0.45f, 0.74f / 0.8f), Paint = Leg });

            Color Torso(Vector2 p)
            {
                // A loose sweater, ribbed at the hem, with a band of small leaves across the chest.
                bool Knit(Vector2 q) => Taper(q, 0.25f, 0.46f, 0.25f, 0.16f, 0.13f, 0.19f) || Ellipse(q, 0.25f, 0.12f, 0.2f, 0.1f);
                Color col = Tone(p, Knit, c.Cloth, c.ClothShade, clear, 0.04f);
                if (!Knit(p))
                    return col;
                if (p.y < 0.07f && Mathf.Repeat(p.x * 30f, 1f) < 0.3f)
                    col = c.ClothShade;
                if (Mathf.Abs(p.y - 0.36f) < 0.055f)
                {
                    float cell = Mathf.Repeat(p.x, 0.08f) - 0.04f, dy = p.y - 0.36f;
                    bool leaf = Mathf.Abs(cell) / 0.028f + Mathf.Abs(dy) / 0.04f <= 1f;
                    col = leaf ? c.Accent : col;
                }
                if (Mathf.Abs(p.y - 0.29f) < 0.008f || Mathf.Abs(p.y - 0.43f) < 0.008f)
                    col = c.AccentShade;
                return col;
            }
            parts.Add(new Part { Name = "Torso", Width = 0.5f, Height = 0.62f, Pivot = new Vector2(0.5f, 0.06f), Paint = Torso });

            Color Arm(Vector2 p)
            {
                Color col = Tone(p, q => Taper(q, 0.1f, 0.44f, 0.11f, 0.1f, 0.065f, 0.055f), c.Cloth, c.ClothShade, clear, 0.03f);
                col = Over(col, Mathf.Abs(p.y - 0.11f) < 0.014f && Capsule(p, 0.1f, 0.44f, 0.11f, 0.1f, 0.06f), c.ClothShade);
                col = Over(col, Ellipse(p, 0.11f, 0.055f, 0.042f, 0.045f), c.Dark);
                return col;
            }
            parts.Add(new Part { Name = "Arm", Width = 0.22f, Height = 0.5f, Pivot = new Vector2(0.1f / 0.22f, 0.44f / 0.5f), Paint = Arm });

            Color Head(Vector2 p)
            {
                // A long neck rising from the collar, a narrow head and a long muzzle.
                bool Neck(Vector2 q) => Taper(q, 0.17f, 0.04f, 0.23f, 0.26f, 0.1f, 0.08f);
                bool Skull(Vector2 q) => Ellipse(q, 0.27f, 0.35f, 0.16f, 0.13f) || Taper(q, 0.31f, 0.35f, 0.52f, 0.28f, 0.1f, 0.06f);
                Color col = Tone(p, Neck, c.Fur, c.FurShade, clear, 0.03f);
                col = Over(col, Taper(p, 0.21f, 0.05f, 0.29f, 0.24f, 0.045f, 0.035f) && Neck(p), c.Cream);
                col = Tone(p, Skull, c.Fur, c.FurShade, col, 0.03f);
                col = Over(col, Taper(p, 0.39f, 0.29f, 0.52f, 0.26f, 0.05f, 0.04f) && Skull(p) && p.y < 0.30f, c.Cream);
                col = Over(col, Ellipse(p, 0.555f, 0.285f, 0.032f, 0.03f), c.Nose);
                col = Over(col, Ellipse(p, 0.32f, 0.38f, 0.044f, 0.052f), c.Dark);
                col = Over(col, Ellipse(p, 0.335f, 0.40f, 0.014f, 0.015f), Color.white);
                // Light dapples on the forehead: a fawn's spots, nearly gone.
                col = Over(col, Ellipse(p, 0.21f, 0.41f, 0.016f, 0.014f) || Ellipse(p, 0.18f, 0.35f, 0.013f, 0.012f), c.Cream);
                return col;
            }
            parts.Add(new Part { Name = "Head", Width = 0.62f, Height = 0.58f, Pivot = new Vector2(0.17f / 0.62f, 0.04f / 0.58f), Paint = Head });

            Color Ear(Vector2 p)
            {
                // Broad, leaf-shaped, held out to the side.
                Color col = Tone(p, q => Ellipse(q, 0.08f, 0.17f, 0.075f, 0.16f), c.Fur, c.FurShade, clear, 0.02f);
                col = Over(col, Ellipse(p, 0.085f, 0.18f, 0.04f, 0.11f), c.Inner);
                return col;
            }
            parts.Add(new Part { Name = "Ear", Width = 0.16f, Height = 0.34f, Pivot = new Vector2(0.5f, 0.04f), Paint = Ear });

            parts.Add(new Part
            {
                Name = "Lid", Width = 0.12f, Height = 0.12f, Pivot = new Vector2(0.5f, 0.5f),
                Paint = p => Over(Over(Color.clear, Ellipse(p, 0.06f, 0.06f, 0.05f, 0.056f), c.FurShade),
                    Capsule(p, 0.02f, 0.045f, 0.1f, 0.045f, 0.008f), c.Dark)
            });

            parts.Add(new Part
            {
                Name = "Tail", Width = 0.14f, Height = 0.2f, Pivot = new Vector2(0.5f, 0.2f),
                Paint = p => Over(Tone(p, q => Ellipse(q, 0.07f, 0.1f, 0.05f, 0.085f), c.Fur, c.FurShade, Color.clear, 0.015f),
                    Ellipse(p, 0.065f, 0.075f, 0.03f, 0.055f), c.Cream)
            });
            return parts;
        }

        // ---------------------------------------------------------------- Wren

        static readonly Palette Wren = new Palette
        {
            Fur = new Color(0.58f, 0.42f, 0.29f), FurShade = new Color(0.45f, 0.31f, 0.21f),
            Cream = new Color(0.93f, 0.86f, 0.72f), Inner = new Color(0.80f, 0.66f, 0.46f),
            Cloth = new Color(0.52f, 0.60f, 0.47f), ClothShade = new Color(0.41f, 0.48f, 0.37f),
            Accent = new Color(0.88f, 0.84f, 0.74f), AccentShade = new Color(0.74f, 0.70f, 0.60f),
            Dark = new Color(0.16f, 0.12f, 0.10f), Nose = new Color(0.36f, 0.27f, 0.18f)
        };

        static List<Part> WrenParts(Palette c)
        {
            var parts = new List<Part>();
            Color clear = Color.clear;

            parts.Add(new Part
            {
                Name = "Leg", Width = 0.14f, Height = 0.26f, Pivot = new Vector2(0.5f, 0.92f),
                Paint = p => Over(Over(clear, Capsule(p, 0.07f, 0.24f, 0.07f, 0.04f, 0.016f), c.Nose),
                    Capsule(p, 0.06f, 0.025f, 0.12f, 0.02f, 0.014f), c.Nose)
            });

            Color Body(Vector2 p)
            {
                // A round bird in a cardigan: speckled brown feathers, the cardigan open over a pale front.
                bool Egg(Vector2 q) => Ellipse(q, 0.25f, 0.3f, 0.23f, 0.28f);
                Color col = Tone(p, Egg, c.Fur, c.FurShade, clear, 0.035f);
                if (!Egg(p))
                    return col;
                if (Noise(p.x * 2f, p.y * 2f, 9, 9, 3) > 0.8f)
                    col = c.FurShade;
                bool cardigan = p.y < 0.48f && p.y > 0.04f;
                if (cardigan)
                    col = Tone(p, q => Egg(q) && q.y < 0.48f && q.y > 0.04f, c.Cloth, c.ClothShade, col, 0.03f);
                if (cardigan && p.x > 0.36f)
                    col = c.Cream;
                if (cardigan && Mathf.Abs(p.x - 0.355f) < 0.012f)
                    col = c.ClothShade;
                if (cardigan && (Ellipse(p, 0.34f, 0.37f, 0.014f, 0.014f) || Ellipse(p, 0.34f, 0.26f, 0.014f, 0.014f) || Ellipse(p, 0.34f, 0.15f, 0.014f, 0.014f)))
                    col = c.Accent;
                // Knitted ribbing at the hem.
                if (cardigan && p.y < 0.08f && Mathf.Repeat(p.x * 40f, 1f) < 0.3f)
                    col = c.ClothShade;
                return col;
            }
            parts.Add(new Part { Name = "Body", Width = 0.5f, Height = 0.6f, Pivot = new Vector2(0.5f, 0.06f), Paint = Body });

            Color Head(Vector2 p)
            {
                bool Skull(Vector2 q) => Ellipse(q, 0.17f, 0.16f, 0.15f, 0.14f);
                Color col = Tone(p, Skull, c.Fur, c.FurShade, clear, 0.03f);
                // The pale stripe over the eye every wren has.
                bool stripe = Ellipse(p, 0.21f, 0.2f, 0.11f, 0.05f) && !Ellipse(p, 0.21f, 0.18f, 0.1f, 0.04f);
                col = Over(col, stripe && Skull(p), c.Cream);
                col = Over(col, Ellipse(p, 0.22f, 0.11f, 0.09f, 0.045f) && Skull(p), c.Cream);
                // A thin, slightly down-curved beak.
                col = Over(col, Taper(p, 0.30f, 0.15f, 0.42f, 0.13f, 0.026f, 0.006f), c.Nose);
                col = Over(col, Ellipse(p, 0.23f, 0.165f, 0.022f, 0.026f), c.Dark);
                col = Over(col, Ellipse(p, 0.236f, 0.175f, 0.007f, 0.008f), Color.white);
                // Round spectacles.
                float ring = (p - new Vector2(0.23f, 0.165f)).magnitude;
                col = Over(col, ring > 0.048f && ring < 0.058f, c.Dark);
                return col;
            }
            parts.Add(new Part { Name = "Head", Width = 0.44f, Height = 0.32f, Pivot = new Vector2(0.15f / 0.44f, 0.04f / 0.32f), Paint = Head });

            Color Tail(Vector2 p)
            {
                bool Feather(Vector2 q) => Taper(q, 0.05f, 0.03f, 0.06f, 0.32f, 0.04f, 0.03f);
                Color col = Tone(p, Feather, c.Fur, c.FurShade, clear, 0.02f);
                // Barred, like a real wren's tail.
                if (Feather(p) && Mathf.Repeat(p.y * 18f, 1f) < 0.25f)
                    col = c.FurShade;
                return col;
            }
            parts.Add(new Part { Name = "Tail", Width = 0.11f, Height = 0.36f, Pivot = new Vector2(0.45f, 0.08f), Paint = Tail });

            Color Wing(Vector2 p)
            {
                Color col = Tone(p, q => Taper(q, 0.07f, 0.26f, 0.08f, 0.08f, 0.05f, 0.045f), c.Cloth, c.ClothShade, clear, 0.02f);
                col = Tone(p, q => Ellipse(q, 0.085f, 0.05f, 0.04f, 0.045f), c.Fur, c.FurShade, col, 0.012f);
                return col;
            }
            parts.Add(new Part { Name = "Wing", Width = 0.16f, Height = 0.3f, Pivot = new Vector2(0.07f / 0.16f, 0.26f / 0.3f), Paint = Wing });

            parts.Add(new Part
            {
                Name = "Lid", Width = 0.06f, Height = 0.06f, Pivot = new Vector2(0.5f, 0.5f),
                Paint = p => Over(Over(Color.clear, Ellipse(p, 0.03f, 0.03f, 0.025f, 0.028f), c.FurShade),
                    Capsule(p, 0.01f, 0.022f, 0.05f, 0.022f, 0.005f), c.Dark)
            });
            return parts;
        }

        /// <summary>Wren Hollis: a small round wren in a sage cardigan and spectacles. Feet at the parent's origin, facing right.</summary>
        internal static Rig BuildWren(Transform parent, int sortingBase = 10)
        {
            Rig rig = NewRig(parent, sortingBase);
            rig.Root.GetComponent<Leaving.World.CharacterLight>().Height = 1.0f;
            Dictionary<string, Part> p = Index(WrenParts(Wren));
            const string who = "Wren";
            int o = sortingBase;

            Attach(rig, who, p, null, "LegBack", "Leg", new Vector2(-0.05f, 0.25f), 0f, o + 1, true);
            Attach(rig, who, p, null, "LegFront", "Leg", new Vector2(0.06f, 0.25f), 0f, o + 2);
            var body = Attach(rig, who, p, null, "Body", "Body", new Vector2(0f, 0.2f), 0f, o + 5);
            Attach(rig, who, p, body, "Tail", "Tail", new Vector2(0.06f, 0.22f), 38f, o + 3);
            Attach(rig, who, p, body, "WingBack", "Wing", new Vector2(0.2f, 0.47f), 0f, o + 4, true);
            var head = Attach(rig, who, p, body, "Head", "Head", new Vector2(0.27f, 0.53f), 0f, o + 8);
            var lid = Attach(rig, who, p, head, "Lid", "Lid", new Vector2(0.23f, 0.165f), 0f, o + 9);
            lid.Transform.GetComponent<SpriteRenderer>().enabled = false;
            Attach(rig, who, p, body, "WingFront", "Wing", new Vector2(0.3f, 0.45f), 0f, o + 12);
            return rig;
        }

        /// <summary>Turns a joint to an angle away from its rest angle. For posing still pictures.</summary>
        internal static void Pose(Rig rig, string path, float degrees)
        {
            Transform joint = rig.Root.Find(path);
            joint.localRotation = Quaternion.Euler(0f, 0f, rig.RestAngle[path] + degrees);
        }

        /// <summary>Makes a rig a child: smaller overall, with a bigger head for its size.</summary>
        internal static void MakeChild(Rig rig, float scale = 0.62f)
        {
            rig.Root.localScale = new Vector3(Mathf.Sign(rig.Root.localScale.x) * scale, scale, 1f);
            Transform head = rig.Root.Find("Torso/Head");
            if (head != null)
                head.localScale = Vector3.one * 1.25f;
        }

        // ---------------------------------------------------------------- assembly

        /// <summary>What a built rig exposes: its root, its animator and each joint's rest position, by path.</summary>
        internal sealed class Rig
        {
            public Transform Root;
            public Animator Animator;
            public readonly Dictionary<string, Vector3> Rest = new Dictionary<string, Vector3>();
            public readonly Dictionary<string, float> RestAngle = new Dictionary<string, float>();
        }

        sealed class Joint
        {
            public string Path;
            public Transform Transform;
            public Part Part;
        }

        // Below every part's order in a rig, so all silhouettes draw first.
        const int SilhouetteOrder = -100;

        /// <summary>
        /// An empty rig under the parent. A sorting group makes the whole character draw as one: another character
        /// overlapping it is wholly in front or wholly behind (by sortingBase, then by depth), never with its arm
        /// between this one's body and head. The parts' orders only sort them within the group.
        /// </summary>
        static Rig NewRig(Transform parent, int sortingBase)
        {
            var rig = new Rig { Root = new GameObject("Rig").transform };
            rig.Root.SetParent(parent, false);
            var group = rig.Root.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
            group.sortingOrder = sortingBase;
            // The scene's light falls over the whole character as one (see the Leaving/Character shader).
            rig.Root.gameObject.AddComponent<Leaving.World.CharacterLight>();
            return rig;
        }

        /// <summary>Every part's material: the sprite lit by the scene's mood and its lamps (Leaving/Character).</summary>
        static Material CharacterMaterial()
        {
            string path = $"{Root}/Art/Materials/Character.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Leaving/Character"));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        /// <summary>Places a part with its pivot at a point given in the parent part's own units.</summary>
        static Joint Attach(Rig rig, string character, Dictionary<string, Part> parts, Joint parent, string name, string part,
            Vector2 atParentUnits, float angle, int order, bool tinted = false)
        {
            Part spec = parts[part];
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent.Transform : rig.Root, false);
            Vector2 local = parent != null ? atParentUnits - parent.Part.PivotUnits : atParentUnits;
            go.transform.localPosition = new Vector3(local.x, local.y, 0f);
            go.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = EnsurePart(character, spec);
            renderer.sharedMaterial = CharacterMaterial();
            renderer.sortingOrder = order;
            // The back limbs sit a shade darker, which reads as depth without any outline.
            if (tinted)
                renderer.color = new Color(0.82f, 0.80f, 0.84f);

            // The part's silhouette, behind every part of the rig (the eyelid lies inside the head and needs none).
            if (part != "Lid")
            {
                var outline = new GameObject("Silhouette");
                outline.transform.SetParent(go.transform, false);
                var silhouette = outline.AddComponent<SpriteRenderer>();
                silhouette.sprite = EnsureSilhouette(character, spec);
                silhouette.sharedMaterial = renderer.sharedMaterial;
                silhouette.sortingOrder = SilhouetteOrder;
                silhouette.color = renderer.color;
            }

            string path = parent != null ? parent.Path + "/" + name : name;
            rig.Rest[path] = go.transform.localPosition;
            rig.RestAngle[path] = angle;
            return new Joint { Path = path, Transform = go.transform, Part = spec };
        }

        static Dictionary<string, Part> Index(List<Part> parts)
        {
            var index = new Dictionary<string, Part>();
            foreach (Part part in parts)
                index[part.Name] = part;
            return index;
        }

        /// <summary>The narrator: a hare. Feet at the parent's origin, facing right.</summary>
        internal static Rig BuildHare(Transform parent, int sortingBase = 10)
        {
            Rig rig = NewRig(parent, sortingBase);
            Dictionary<string, Part> p = Index(HareParts(Hare));
            const string who = "Hare";
            int o = sortingBase;

            Attach(rig, who, p, null, "LegBack", "Leg", new Vector2(-0.05f, 0.56f), 0f, o + 1, true);
            var hips = Attach(rig, who, p, null, "Torso", "Torso", new Vector2(0f, 0.52f), 0f, o + 5);
            Attach(rig, who, p, hips, "ArmBack", "Arm", new Vector2(0.24f, 0.47f), 0f, o + 2, true);
            Attach(rig, who, p, hips, "Tail", "Tail", new Vector2(0.07f, 0.14f), 0f, o + 3);
            Attach(rig, who, p, null, "LegFront", "Leg", new Vector2(0.06f, 0.56f), 0f, o + 4);
            var head = Attach(rig, who, p, hips, "Head", "Head", new Vector2(0.30f, 0.56f), 0f, o + 8);
            Attach(rig, who, p, head, "EarBack", "Ear", new Vector2(0.17f, 0.34f), 16f, o + 6, true);
            Attach(rig, who, p, head, "EarFront", "Ear", new Vector2(0.24f, 0.36f), 8f, o + 10);
            var lid = Attach(rig, who, p, head, "Lid", "Lid", new Vector2(0.33f, 0.257f), 0f, o + 9);
            lid.Transform.GetComponent<SpriteRenderer>().enabled = false;
            var scarf = Attach(rig, who, p, hips, "Scarf", "Scarf", new Vector2(0.30f, 0.55f), -4f, o + 11);
            Attach(rig, who, p, scarf, "ScarfTail", "ScarfTail", new Vector2(0.09f, 0.07f), 8f, o + 12);
            Attach(rig, who, p, hips, "ArmFront", "Arm", new Vector2(0.30f, 0.46f), 0f, o + 13);

            rig.Animator = rig.Root.gameObject.AddComponent<Animator>();
            rig.Animator.runtimeAnimatorController = EnsureHareController(rig);
            EnsureActingStates((AnimatorController)rig.Animator.runtimeAnimatorController, "Hare", rig);
            return rig;
        }

        /// <summary>Someone: a young deer. Feet at the parent's origin, facing right.</summary>
        internal static Rig BuildDeer(Transform parent, int sortingBase = 10)
        {
            Rig rig = NewRig(parent, sortingBase);
            Dictionary<string, Part> p = Index(DeerParts(Deer));
            const string who = "Deer";
            int o = sortingBase;

            Attach(rig, who, p, null, "LegBack", "Leg", new Vector2(-0.06f, 0.76f), 0f, o + 1, true);
            var hips = Attach(rig, who, p, null, "Torso", "Torso", new Vector2(0f, 0.72f), 0f, o + 5);
            Attach(rig, who, p, hips, "ArmBack", "Arm", new Vector2(0.14f, 0.50f), 0f, o + 2, true);
            Attach(rig, who, p, hips, "Tail", "Tail", new Vector2(0.06f, 0.16f), 30f, o + 3);
            Attach(rig, who, p, null, "LegFront", "Leg", new Vector2(0.06f, 0.76f), 0f, o + 4);
            var head = Attach(rig, who, p, hips, "Head", "Head", new Vector2(0.28f, 0.55f), 0f, o + 8);
            Attach(rig, who, p, head, "EarBack", "Ear", new Vector2(0.18f, 0.42f), 62f, o + 6, true);
            Attach(rig, who, p, head, "EarFront", "Ear", new Vector2(0.22f, 0.43f), 48f, o + 10);
            var lid = Attach(rig, who, p, head, "Lid", "Lid", new Vector2(0.32f, 0.382f), 0f, o + 9);
            lid.Transform.GetComponent<SpriteRenderer>().enabled = false;
            Attach(rig, who, p, hips, "ArmFront", "Arm", new Vector2(0.34f, 0.49f), 6f, o + 13);

            rig.Animator = rig.Root.gameObject.AddComponent<Animator>();
            rig.Animator.runtimeAnimatorController = EnsureDeerController(rig);
            EnsureActingStates((AnimatorController)rig.Animator.runtimeAnimatorController, "Deer", rig);
            return rig;
        }

        // ---------------------------------------------------------------- animation

        /// <summary>Builds a looping clip of joint rotations, lifts and the blink, from rest poses.</summary>
        internal sealed class ClipBuilder
        {
            readonly Rig rig;
            readonly bool loop;
            public readonly AnimationClip Clip;
            public readonly float Length;

            public ClipBuilder(Rig rig, float length, bool loop)
            {
                this.rig = rig;
                this.loop = loop;
                Length = length;
                Clip = new AnimationClip { frameRate = 30f };
                AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(Clip);
                settings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(Clip, settings);
            }

            /// <summary>Rotation offsets from rest, in degrees, at times given as fractions of the clip.</summary>
            public ClipBuilder Turn(string path, params float[] fractionThenDegrees)
            {
                float rest = rig.RestAngle[path];
                AnimationCurve curve = Shape(path, fractionThenDegrees, rest, 4f);
                AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.z"), curve);
                AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.x"), AnimationCurve.Constant(0f, Length, 0f));
                AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "localEulerAnglesRaw.y"), AnimationCurve.Constant(0f, Length, 0f));
                return this;
            }

            /// <summary>Vertical offsets from rest, in units.</summary>
            public ClipBuilder Lift(string path, params float[] fractionThenUnits)
            {
                Vector3 rest = rig.Rest[path];
                AnimationCurve curve = Shape(path, fractionThenUnits, rest.y, 0.008f);
                AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition.y"), curve);
                AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition.x"), AnimationCurve.Constant(0f, Length, rest.x));
                AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition.z"), AnimationCurve.Constant(0f, Length, rest.z));
                return this;
            }

            /// <summary>Closes the eyes for a moment at each given fraction.</summary>
            public ClipBuilder Blink(string path, params float[] fractions)
            {
                var curve = new AnimationCurve(new Keyframe(0f, 0f));
                foreach (float at in fractions)
                {
                    curve.AddKey(at * Length, 1f);
                    curve.AddKey(at * Length + 0.12f, 0f);
                }
                curve.AddKey(Length, 0f);
                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Constant);
                }
                AnimationUtility.SetEditorCurve(Clip, EditorCurveBinding.FloatCurve(path, typeof(SpriteRenderer), "m_Enabled"), curve);
                return this;
            }

            /// <summary>Holds every listed joint at rest, so a state that does not move it still resets it.</summary>
            public ClipBuilder Still(params string[] paths)
            {
                foreach (string path in paths)
                {
                    Turn(path, 0f, 0f, 1f, 0f);
                    Lift(path, 0f, 0f, 1f, 0f);
                }
                return this;
            }

            // How far behind its parent each joint moves, per level down the rig: the head a beat after the body,
            // the ears and the scarf's tail a beat after the head. Legs carry the body and move on the beat.
            const float LagPerLevel = 0.045f;

            /// <summary>
            /// Turns the keys of a motion into a curve with weight, the way an animator would draw it:
            /// <list type="bullet">
            /// <item>a gesture that returns to rest winds up a little the other way before its first big move
            /// (anticipation), and swings a little past rest before it settles (overshoot);</item>
            /// <item>a joint moves a beat behind its parent (follow-through), so a nod starts in the body and arrives at
            /// the ears; a loop wraps round, a gesture still ends where it should;</item>
            /// <item>every key eases: flat at the turning points, so a limb slows into each pose and out of it, smooth
            /// in between (clamped auto tangents), instead of the even, linear-feeling motion of smoothed keys.</item>
            /// </list>
            /// threshold is the smallest move worth anticipating (degrees or units).
            /// </summary>
            AnimationCurve Shape(string path, float[] fractionThenValue, float rest, float threshold)
            {
                var keys = new System.Collections.Generic.List<Vector2>();
                for (int i = 0; i < fractionThenValue.Length; i += 2)
                    keys.Add(new Vector2(fractionThenValue[i] * Length, rest + fractionThenValue[i + 1]));

                bool returns = !loop && keys.Count >= 3 && Mathf.Approximately(keys[0].y, keys[keys.Count - 1].y);
                if (returns)
                {
                    // Anticipation: before the first big move, a small one the other way.
                    Vector2 first = keys[0], next = keys[1];
                    float move = next.y - first.y;
                    // Small enough to read as a wind-up, never as a separate move.
                    float most = threshold * 2.5f;
                    if (Mathf.Abs(move) > threshold && next.x > Length * 0.12f)
                        keys.Insert(1, new Vector2(next.x * 0.45f, first.y - Mathf.Clamp(move * 0.14f, -most, most)));
                    // Overshoot: on the way back, past rest and settle.
                    Vector2 end = keys[keys.Count - 1], last = keys[keys.Count - 2];
                    float back = last.y - end.y;
                    if (Mathf.Abs(back) > threshold && end.x - last.x > Length * 0.1f)
                        keys.Insert(keys.Count - 1, new Vector2(last.x + (end.x - last.x) * 0.72f, end.y - Mathf.Clamp(back * 0.16f, -most, most)));
                }

                var shaped = new AnimationCurve();
                foreach (Vector2 key in keys)
                    shaped.AddKey(key.x, key.y);
                Ease(shaped);

                int depth = path.StartsWith("Leg") ? 0 : path.Split('/').Length - 1;
                float lag = LagPerLevel * depth;
                if (lag <= 0f || keys.Count < 2 || Mathf.Approximately(keys[0].y, keys[keys.Count - 1].y) && keys.TrueForAll(k => Mathf.Approximately(k.y, keys[0].y)))
                    return shaped;

                // Follow-through: the same motion, a beat later.
                var lagged = new AnimationCurve();
                if (loop)
                {
                    // The last key of a loop is the first again; shifting both would put two keys in one place.
                    for (int i = 0; i < keys.Count - 1; i++)
                    {
                        Vector2 key = keys[i];
                        float t = Mathf.Repeat(key.x + lag, Length);
                        if (t > 0.001f && t < Length - 0.001f)
                            lagged.AddKey(t, key.y);
                    }
                    float wrapped = shaped.Evaluate(Mathf.Repeat(-lag, Length));
                    lagged.AddKey(0f, wrapped);
                    lagged.AddKey(Length, wrapped);
                }
                else
                {
                    lagged.AddKey(0f, keys[0].y);
                    foreach (Vector2 key in keys)
                        if (key.x + lag < Length - 0.001f && key.x > 0f)
                            lagged.AddKey(key.x + lag, key.y);
                    lagged.AddKey(Length, keys[keys.Count - 1].y);
                }
                Ease(lagged);
                return lagged;
            }

            static void Ease(AnimationCurve curve)
            {
                for (int i = 0; i < curve.length; i++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                    AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                }
            }
        }

        static AnimationClip SaveClip(string character, string name, AnimationClip clip)
        {
            string folder = $"{AnimationFolder}/{character}";
            Directory.CreateDirectory(folder);
            string path = $"{folder}/{name}.anim";
            var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (existing != null)
                return existing;
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        static readonly string[] HareJoints =
        {
            "LegBack", "LegFront", "Torso", "Torso/ArmBack", "Torso/ArmFront", "Torso/Tail", "Torso/Head",
            "Torso/Head/EarBack", "Torso/Head/EarFront", "Torso/Scarf", "Torso/Scarf/ScarfTail"
        };

        static RuntimeAnimatorController EnsureHareController(Rig rig)
        {
            string path = $"{AnimationFolder}/Hare/Hare.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null)
                return existing;

            const string head = "Torso/Head";
            // Idle: a slow breath through the body, the head settling, the ears drifting out of step, a blink.
            AnimationClip idle = SaveClip("Hare", "Hare_Idle", new ClipBuilder(rig, 3.2f, true).Still(HareJoints)
                .Lift("Torso", 0f, 0f, 0.5f, 0.012f, 1f, 0f)
                .Turn(head, 0f, 0f, 0.5f, -2f, 1f, 0f)
                .Turn(head + "/EarBack", 0f, 0f, 0.35f, 4f, 0.7f, -1f, 1f, 0f)
                .Turn(head + "/EarFront", 0f, 0f, 0.45f, 3f, 0.8f, -2f, 1f, 0f)
                .Turn("Torso/ArmFront", 0f, 0f, 0.5f, 2f, 1f, 0f)
                .Turn("Torso/ArmBack", 0f, 0f, 0.5f, -2f, 1f, 0f)
                .Turn("Torso/Scarf/ScarfTail", 0f, 0f, 0.5f, 4f, 1f, 0f)
                .Blink(head + "/Lid", 0.62f).Clip);

            // Walk: an easy stride. Legs and arms swing in opposition, the body rises at each passing step,
            // and the ears and scarf trail a little behind the bob.
            AnimationClip walk = SaveClip("Hare", "Hare_Walk", new ClipBuilder(rig, 0.64f, true).Still(HareJoints)
                .Turn("LegFront", 0f, 26f, 0.5f, -26f, 1f, 26f)
                .Turn("LegBack", 0f, -26f, 0.5f, 26f, 1f, -26f)
                .Lift("LegFront", 0f, 0f, 0.25f, 0.02f, 0.5f, 0f, 0.75f, 0f, 1f, 0f)
                .Lift("LegBack", 0f, 0f, 0.25f, 0f, 0.5f, 0f, 0.75f, 0.02f, 1f, 0f)
                .Turn("Torso/ArmFront", 0f, -22f, 0.5f, 20f, 1f, -22f)
                .Turn("Torso/ArmBack", 0f, 20f, 0.5f, -22f, 1f, 20f)
                .Lift("Torso", 0f, -0.015f, 0.25f, 0.025f, 0.5f, -0.015f, 0.75f, 0.025f, 1f, -0.015f)
                .Turn("Torso", 0f, -3f, 0.25f, -2f, 0.5f, -3f, 0.75f, -2f, 1f, -3f)
                .Turn(head, 0f, 2f, 0.25f, 0f, 0.5f, 2f, 0.75f, 0f, 1f, 2f)
                .Turn(head + "/EarBack", 0f, 6f, 0.35f, 12f, 0.5f, 6f, 0.85f, 12f, 1f, 6f)
                .Turn(head + "/EarFront", 0f, 4f, 0.35f, 10f, 0.5f, 4f, 0.85f, 10f, 1f, 4f)
                .Turn("Torso/Scarf/ScarfTail", 0f, 10f, 0.4f, 22f, 0.5f, 12f, 0.9f, 22f, 1f, 10f).Clip);

            // Jump: legs tucked, arms up, ears swept back.
            AnimationClip jump = SaveClip("Hare", "Hare_Jump", new ClipBuilder(rig, 0.3f, false).Still(HareJoints)
                .Turn("LegFront", 0f, 30f, 1f, 40f).Turn("LegBack", 0f, -10f, 1f, -24f)
                .Lift("LegFront", 0f, 0.04f, 1f, 0.08f).Lift("LegBack", 0f, 0.04f, 1f, 0.06f)
                .Turn("Torso/ArmFront", 0f, 60f, 1f, 110f).Turn("Torso/ArmBack", 0f, 40f, 1f, 80f)
                .Turn(head + "/EarBack", 0f, 25f, 1f, 35f).Turn(head + "/EarFront", 0f, 22f, 1f, 30f)
                .Turn("Torso/Scarf/ScarfTail", 0f, -10f, 1f, -25f).Clip);

            // Fall: legs reaching down, arms out for balance, ears up.
            AnimationClip fall = SaveClip("Hare", "Hare_Fall", new ClipBuilder(rig, 0.3f, false).Still(HareJoints)
                .Turn("LegFront", 0f, 10f, 1f, 6f).Turn("LegBack", 0f, -8f, 1f, -4f)
                .Turn("Torso/ArmFront", 0f, 50f, 1f, 70f).Turn("Torso/ArmBack", 0f, -40f, 1f, -60f)
                .Turn(head + "/EarBack", 0f, -6f, 1f, -10f).Turn(head + "/EarFront", 0f, -8f, 1f, -12f)
                .Turn("Torso/Scarf/ScarfTail", 0f, 30f, 1f, 40f).Clip);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            AnimatorStateMachine states = controller.layers[0].stateMachine;
            states.defaultState = AddState(states, "Idle", idle);
            AddState(states, "Walk", walk);
            AddState(states, "Jump", jump);
            AddState(states, "Fall", fall);
            return controller;
        }

        /// <summary>The deer's controller, with Idle and, for conversations, Talk.</summary>
        static RuntimeAnimatorController EnsureDeerController(Rig rig)
        {
            var controller = (AnimatorController)EnsureDeerIdleController(rig);
            EnsureTalkState(controller, "Deer", () => TalkClip(rig, 1.6f, 4f, 26f).Clip);
            return controller;
        }

        /// <summary>
        /// A conversation loop: the head nods, the front arm gestures, an ear flicks, a blink. Same joints on every rig
        /// built from Torso/Head and Torso/ArmFront.
        /// </summary>
        internal static ClipBuilder TalkClip(Rig rig, float length, float nod, float gesture)
        {
            const string head = "Torso/Head";
            var builder = new ClipBuilder(rig, length, true)
                .Still("LegBack", "LegFront", "Torso/ArmBack")
                .Lift("Torso", 0f, 0f, 0.5f, 0.01f, 1f, 0f)
                .Turn("Torso", 0f, 0f, 0.5f, -1.5f, 1f, 0f)
                .Turn(head, 0f, 0f, 0.2f, -nod, 0.45f, nod * 0.5f, 0.7f, -nod * 0.8f, 1f, 0f)
                .Turn("Torso/ArmFront", 0f, 0f, 0.3f, gesture, 0.6f, gesture * 0.75f, 1f, 0f)
                .Turn(head + "/EarFront", 0f, 0f, 0.25f, -10f, 0.5f, 0f, 1f, 0f)
                .Blink(head + "/Lid", 0.55f);
            if (rig.RestAngle.ContainsKey("Torso/Tail"))
                builder.Turn("Torso/Tail", 0f, 0f, 0.3f, 10f, 0.6f, -6f, 1f, 0f);
            return builder;
        }

        /// <summary>Adds a Talk state to a controller that has none yet, so older controllers gain it on rebuild.</summary>
        internal static void EnsureTalkState(AnimatorController controller, string character, System.Func<AnimationClip> makeClip)
        {
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (ChildAnimatorState child in machine.states)
                if (child.state.name == "Talk")
                    return;
            AddState(machine, "Talk", SaveClip(character, character + "_Talk", makeClip()));
            EditorUtility.SetDirty(controller);
        }

        static RuntimeAnimatorController EnsureDeerIdleController(Rig rig)
        {
            string path = $"{AnimationFolder}/Deer/Deer.controller";
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (existing != null)
                return existing;

            const string head = "Torso/Head";
            // Idle: very still, the way deer are. A long breath, one ear flicking toward a sound, the tail
            // twitching, a slow blink, and the head lifting to look up the hill now and then.
            AnimationClip idle = SaveClip("Deer", "Deer_Idle", new ClipBuilder(rig, 5f, true)
                .Still("LegBack", "LegFront", "Torso/ArmBack", "Torso/ArmFront")
                .Lift("Torso", 0f, 0f, 0.25f, 0.01f, 0.5f, 0f, 0.75f, 0.01f, 1f, 0f)
                .Turn("Torso", 0f, 0f, 1f, 0f)
                .Turn(head, 0f, 0f, 0.3f, 0f, 0.4f, 5f, 0.6f, 5f, 0.7f, 0f, 1f, 0f)
                .Lift(head, 0f, 0f, 1f, 0f)
                .Turn(head + "/EarFront", 0f, 0f, 0.15f, 0f, 0.17f, -18f, 0.22f, 0f, 0.8f, 0f, 0.82f, 12f, 0.86f, 0f, 1f, 0f)
                .Turn(head + "/EarBack", 0f, 0f, 0.5f, 6f, 1f, 0f)
                .Turn("Torso/Tail", 0f, 0f, 0.55f, 0f, 0.57f, 22f, 0.6f, 0f, 0.62f, 18f, 0.66f, 0f, 1f, 0f)
                .Blink(head + "/Lid", 0.25f, 0.9f).Clip);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.layers[0].stateMachine.defaultState = AddState(controller.layers[0].stateMachine, "Idle", idle);
            return controller;
        }

        /// <summary>
        /// Sprites are unlit, so each chapter tints its characters to its light: warm at sunset, blue at dusk.
        /// Back limbs keep their extra shade on top of the tint.
        /// </summary>
        internal static void TintCharacters(Color light)
        {
            foreach (SpriteRenderer renderer in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            {
                if (renderer.sprite == null || !AssetDatabase.GetAssetPath(renderer.sprite).Contains("/" + SpriteFolder + "/"))
                    continue;
                renderer.color = renderer.color * light;
            }
        }

        // ---------------------------------------------------------------- repaint

        [MenuItem("Leaving/Build/Repaint Characters (rebuilds every chapter)")]
        static void Repaint()
        {
            if (!EditorUtility.DisplayDialog("Repaint characters",
                    "Delete the generated hare and deer parts and animations, paint them again and rebuild every chapter?", "Repaint", "Cancel"))
                return;
            DeleteGenerated();
            BuildAllChapters();
        }

        internal static void DeleteGenerated()
        {
            AssetDatabase.DeleteAsset($"{Root}/Art/Sprites/{SpriteFolder}");
            AssetDatabase.DeleteAsset($"{AnimationFolder}/Hare");
            AssetDatabase.DeleteAsset($"{AnimationFolder}/Deer");
        }

        internal static void BuildAllChapters()
        {
            Chapter1SceneBuilder.BuildChapter1();
            Chapter2SceneBuilder.BuildChapter2();
            Chapter3SceneBuilder.BuildChapter3();
            Chapter4SceneBuilder.BuildChapter4();
            Chapter5SceneBuilder.BuildChapter5();
        }
    }
}
