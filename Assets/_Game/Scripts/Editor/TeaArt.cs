using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The pictures for tea-steeping, painted the way the menus are: Wren's kitchen table seen close up at night
    /// (a gingham cloth under the lamp, wainscot, wallpaper, the window onto the dark hill with its curtains, a shelf
    /// of jars), tulip tea glasses and the tea that fills them, a brown teapot, the green tea tin, a saucer and its
    /// shadow, tea leaves, a wisp of steam, and the little cup that shows the colour to aim for.
    /// Each is painted once into Art/Sprites/Tea; delete a PNG to paint it again.
    /// </summary>
    internal static class TeaArt
    {
        const string Folder = "Tea";

        static readonly Color Cream = new Color(0.96f, 0.92f, 0.84f);
        static readonly Color GinghamRed = new Color(0.72f, 0.24f, 0.20f);
        static readonly Color Ink = new Color(0.22f, 0.16f, 0.13f);

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        /// <summary>EnsureSprite, making the Tea folder first.</summary>
        static Sprite Paint(string name, int width, int height, float pixelsPerUnit, System.Func<float, float, Color> paint)
        {
            System.IO.Directory.CreateDirectory($"{Root}/Art/Sprites/{Folder}");
            return EnsureSprite(name, width, height, pixelsPerUnit, paint);
        }

        // ---------------------------------------------------------------- the table

        internal static Sprite Backdrop() => Paint($"{Folder}/Backdrop", 960, 540, 100f, PaintBackdrop);

        const float TableTop = 0.42f;

        static Color PaintBackdrop(float u, float v)
        {
            Color colour = v < TableTop ? Cloth(u, v) : Wall(u, v);

            // The lamp hangs over the middle of the table: a warm pool, falling off into the corners.
            float dx = (u - 0.5f) * 1.78f, dy = v - 0.36f;
            float pool = Mathf.Exp(-(dx * dx + dy * dy) / 0.16f);
            colour = Color.Lerp(colour, colour * new Color(1.18f, 1.08f, 0.92f), pool);
            float corner = Smooth(0.45f, 1.05f, Mathf.Sqrt(dx * dx + (v - 0.45f) * (v - 0.45f) * 1.4f));
            colour = Color.Lerp(colour, colour * new Color(0.42f, 0.36f, 0.40f), corner);
            colour.a = 1f;
            return colour;
        }

        /// <summary>A red gingham cloth on the table, in perspective: checks smaller toward the wall.</summary>
        static Color Cloth(float u, float v)
        {
            float depth = v / TableTop;                          // 0 at the front edge, 1 at the wall
            float scale = Mathf.Lerp(1f, 0.5f, depth);
            float column = (u - 0.5f) / scale * 14f;
            float row = Mathf.Log(1f + depth * 3f) / Mathf.Log(4f) * 9f;
            // Folds in the cloth bend the lines a little.
            column += Mathf.Sin(row * 0.9f + u * 3f) * 0.08f;
            bool across = Mathf.Repeat(column, 1f) < 0.5f, down = Mathf.Repeat(row, 1f) < 0.5f;
            Color cloth = across && down ? Shade(GinghamRed, 0.82f) : across || down ? Color.Lerp(Cream, GinghamRed, 0.5f) : Cream;
            // Far checks blur together into pink, as a real cloth does.
            cloth = Color.Lerp(cloth, Color.Lerp(Cream, GinghamRed, 0.45f), Smooth(0.5f, 1f, depth) * 0.6f);
            // Thread and weave.
            cloth = Shade(cloth, 0.93f + 0.1f * Noise(u, v, 240, 140, 41));
            // Soft fold shadows, and the front edge turning down over the table's edge.
            cloth = Shade(cloth, 1f - 0.08f * Mathf.Pow(Mathf.Abs(Mathf.Sin(u * 9f + v * 2f)), 8f));
            if (v < 0.05f)
                cloth = Shade(cloth, Mathf.Lerp(0.6f, 1f, v / 0.05f));
            // The table meets the wall in shadow.
            if (v > TableTop - 0.025f)
                cloth = Shade(cloth, Mathf.Lerp(1f, 0.7f, Smooth(TableTop - 0.025f, TableTop, v)));
            return cloth;
        }

        static Color Wall(float u, float v)
        {
            const float railTop = 0.57f;
            Color colour;
            if (v < railTop)
            {
                // Wainscot: framed panels.
                Color wood = new Color(0.62f, 0.49f, 0.36f);
                float px = Mathf.Repeat(u * 7.5f, 1f), py = Mathf.InverseLerp(TableTop + 0.01f, railTop - 0.015f, v);
                bool frame = px < 0.07f || px > 0.93f || py < 0.12f || py > 0.88f;
                colour = frame ? Shade(wood, 1.06f) : Shade(wood, 0.9f);
                if (!frame && (px < 0.1f || py > 0.84f))
                    colour = Shade(wood, 0.78f);
                colour = Shade(colour, 0.94f + 0.08f * Noise(u, v, 8, 80, 42));
                if (v > railTop - 0.015f)
                    colour = new Color(0.45f, 0.32f, 0.22f);
            }
            else
            {
                // Wallpaper: soft stripes and little sprigs.
                Color paper = new Color(0.84f, 0.76f, 0.60f);
                float stripe = Mathf.Repeat(u * 24f, 1f);
                colour = stripe < 0.18f ? Shade(paper, 0.93f) : paper;
                float sx = Mathf.Repeat(u * 24f + 0.5f, 1f) - 0.5f, sy = Mathf.Repeat(v * 22f + (Mathf.Floor(u * 24f) % 2) * 0.5f, 1f) - 0.5f;
                if (sx * sx + sy * sy * 0.6f < 0.012f)
                    colour = new Color(0.62f, 0.56f, 0.40f);
                colour = Shade(colour, 0.95f + 0.07f * Noise(u, v, 60, 40, 43));
            }

            colour = Window(u, v, colour);
            colour = Shelf(u, v, colour);
            return colour;
        }

        /// <summary>The window onto the hill at night, with its frame, bars and curtains.</summary>
        static Color Window(float u, float v, Color colour)
        {
            const float left = 0.075f, right = 0.285f, bottom = 0.63f, top = 0.95f, frame = 0.011f;
            Color wood = new Color(0.56f, 0.42f, 0.30f);
            if (u > left - frame && u < right + frame && v > bottom - frame * 1.8f && v < top + frame * 1.8f)
            {
                bool glass = u > left && u < right && v > bottom && v < top;
                float mid = (left + right) * 0.5f;
                bool bar = Mathf.Abs(u - mid) < 0.004f || Mathf.Abs(v - (bottom + top) * 0.5f) < 0.007f;
                if (!glass || bar)
                    colour = Shade(wood, 0.9f + 0.15f * Noise(u, v, 30, 30, 44));
                else
                {
                    float h = Mathf.InverseLerp(bottom, top, v);
                    colour = Color.Lerp(new Color(0.14f, 0.16f, 0.32f), new Color(0.07f, 0.08f, 0.20f), h);
                    // The hill, and the maple on it, dark against the sky; a few stars.
                    float hill = 0.32f + Mathf.Sin(u * 14f + 1f) * 0.06f - Mathf.Pow((u - 0.2f) * 6f, 2f) * 0.05f;
                    if (h < hill)
                        colour = new Color(0.06f, 0.07f, 0.13f);
                    if (h > hill && Hash(Mathf.FloorToInt(u * 400f), Mathf.FloorToInt(v * 300f), 400, 300, 45) > 0.995f)
                        colour = new Color(0.9f, 0.88f, 0.76f);
                    // The lamp's reflection in the glass.
                    float rx = (u - 0.19f) * 30f, ry = (h - 0.25f) * 14f;
                    colour = Color.Lerp(colour, new Color(1f, 0.86f, 0.6f), Mathf.Exp(-(rx * rx + ry * ry)) * 0.5f);
                }
                if (v < bottom - frame * 0.8f)
                    colour = Shade(wood, 1.08f);   // the sill
            }

            // Curtains either side, falling in folds.
            Color curtain = new Color(0.86f, 0.72f, 0.42f);
            foreach (float centre in new[] { left - 0.012f, right + 0.012f })
            {
                float half = 0.032f - Mathf.Max(0f, v - 0.9f) * 0.1f;
                if (Mathf.Abs(u - centre) < half && v > bottom - 0.05f && v < 0.985f)
                {
                    float fold = Mathf.Sin((u - centre) / half * Mathf.PI * 2.5f);
                    colour = Shade(curtain, 0.86f + fold * 0.12f);
                }
            }
            if (v > 0.975f && v < 0.988f && u > left - 0.06f && u < right + 0.06f)
                colour = new Color(0.30f, 0.22f, 0.16f);   // the rail
            return colour;
        }

        /// <summary>A shelf on the right with a row of jars and a small plant.</summary>
        static Color Shelf(float u, float v, Color colour)
        {
            const float shelfY = 0.79f;
            if (u > 0.70f && u < 0.95f && v > shelfY - 0.016f && v < shelfY)
                return new Color(0.46f, 0.32f, 0.22f);
            if (u > 0.70f && u < 0.95f && v > shelfY - 0.04f && v < shelfY - 0.016f)
                colour = Shade(colour, 0.8f);   // its shadow on the wall
            Color[] jars = { new Color(0.86f, 0.84f, 0.78f), new Color(0.30f, 0.44f, 0.36f), new Color(0.80f, 0.40f, 0.30f), new Color(0.86f, 0.84f, 0.78f) };
            for (int i = 0; i < jars.Length; i++)
            {
                float cx = 0.73f + i * 0.055f, w = 0.018f + (i % 2) * 0.004f, h = 0.07f + (i % 3) * 0.015f;
                if (Mathf.Abs(u - cx) < w && v > shelfY && v < shelfY + h)
                {
                    float round = Mathf.Cos((u - cx) / w * Mathf.PI * 0.5f);
                    Color jar = Shade(jars[i], 0.7f + 0.35f * round);
                    if (v > shelfY + h - 0.012f)
                        jar = Shade(jar, 0.75f);   // the lid
                    return jar;
                }
            }
            return colour;
        }

        // ---------------------------------------------------------------- glasses and tea

        /// <summary>The half-width of a tulip tea glass at height y (0 to 240 in a 200 x 240 picture).</summary>
        static float GlassHalf(float y)
        {
            float v = Mathf.InverseLerp(14f, 226f, y);
            return v > 0.42f ? 66f + 28f * Mathf.Pow((v - 0.42f) / 0.58f, 2f) : 66f + 14f * Mathf.Pow((0.42f - v) / 0.42f, 2f);
        }

        /// <summary>A tulip tea glass: clear, bright at its edges and rim, a curved highlight, a thick foot.</summary>
        internal static Sprite Glass() => Paint($"{Folder}/Glass", 200, 240, 100f, (u, v) =>
        {
            float x = u * 200f, y = v * 240f, dx = x - 100f;
            // The foot: thick glass.
            if (y < 14f)
                return Mathf.Abs(dx) < 80f - (14f - y) * 0.3f ? new Color(0.92f, 0.96f, 1f, y < 3f ? 0.7f : 0.38f) : Color.clear;
            // The rim: the opening seen from a little above.
            float half = GlassHalf(y);
            float rimY = 228f, ex = dx / GlassHalf(rimY), ey = (y - rimY) / 9f;
            float ring = ex * ex + ey * ey;
            if (y > rimY - 9f && ring < 1.15f && ring > 0.75f)
                return new Color(1f, 1f, 1f, 0.85f);
            if (y > rimY && ring >= 1.15f)
                return Color.clear;
            if (Mathf.Abs(dx) > half)
                return Color.clear;
            float edge = half - Mathf.Abs(dx);
            if (edge < 4f)
                return new Color(0.95f, 0.98f, 1f, 0.8f);
            // A long highlight following the left side, and a fainter one on the right.
            float left = dx + half;
            if (left > 12f && left < 22f && y > 30f && y < 214f)
                return new Color(1f, 1f, 1f, 0.42f);
            if (half - dx > 9f && half - dx < 13f && y > 60f && y < 200f)
                return new Color(1f, 1f, 1f, 0.22f);
            return new Color(0.9f, 0.95f, 1f, 0.08f + 0.06f * (1f - edge / half));
        });

        /// <summary>The inside of the glass, for the tea to fill: shaded darker at the sides so it looks round.</summary>
        internal static Sprite TeaFill() => Paint($"{Folder}/TeaFill", 200, 240, 100f, (u, v) =>
        {
            float x = u * 200f, y = v * 240f, dx = x - 100f;
            if (y < 15f || y > 222f)
                return Color.clear;
            float half = GlassHalf(y) - 5f;
            if (Mathf.Abs(dx) > half)
                return Color.clear;
            float round = Mathf.Cos(dx / half * Mathf.PI * 0.5f);
            float shade = 0.72f + 0.28f * Mathf.Sqrt(round);
            // Lighter toward the top, where the lamp shines through.
            shade *= 0.92f + 0.12f * Mathf.InverseLerp(15f, 222f, y);
            return new Color(shade, shade, shade, 1f);
        });

        /// <summary>A white saucer with a gold line around it.</summary>
        internal static Sprite Saucer() => Paint($"{Folder}/Saucer", 280, 60, 100f, (u, v) =>
        {
            float x = (u - 0.5f) / 0.5f, y = (v - 0.55f) / 0.45f;
            float r = x * x + y * y;
            if (r > 1f)
                return Color.clear;
            Color porcelain = new Color(0.97f, 0.95f, 0.91f);
            if (r > 0.86f)
                return Shade(porcelain, 0.82f + 0.1f * y);
            if (r > 0.74f && r < 0.79f)
                return new Color(0.82f, 0.66f, 0.34f);
            // The well the glass sits in.
            if (r < 0.36f)
                return Shade(porcelain, 0.9f);
            return Shade(porcelain, 0.96f + 0.04f * y);
        });

        /// <summary>A soft shadow cast on the cloth.</summary>
        internal static Sprite Shadow() => Paint($"{Folder}/Shadow", 160, 48, 100f, (u, v) =>
        {
            float x = (u - 0.5f) / 0.5f, y = (v - 0.5f) / 0.5f;
            float r = x * x + y * y;
            return new Color(0.12f, 0.06f, 0.04f, Mathf.Clamp01(1f - r) * 0.5f);
        });

        /// <summary>A rolled tea leaf, dark green with a lighter vein.</summary>
        internal static Sprite Leaf() => Paint($"{Folder}/Leaf", 64, 32, 100f, (u, v) =>
        {
            float x = (u - 0.5f) / 0.5f, y = (v - 0.5f) / 0.5f;
            float width = 1f - x * x;
            if (Mathf.Abs(y) > width)
                return Color.clear;
            Color leaf = Color.Lerp(new Color(0.20f, 0.26f, 0.12f), new Color(0.34f, 0.40f, 0.18f), (y + 1f) * 0.5f);
            if (Mathf.Abs(y - x * 0.1f) < 0.08f)
                leaf = Shade(leaf, 1.35f);
            return leaf;
        });

        /// <summary>A soft, curling wisp of steam.</summary>
        internal static Sprite Steam() => Paint($"{Folder}/Steam", 64, 160, 100f, (u, v) =>
        {
            float x = u * 64f, y = v * 160f;
            float curve = 32f + 11f * Mathf.Sin(v * Mathf.PI * 2f + 0.6f);
            float width = 5f + 6f * v;
            float d = (x - curve) / width;
            float alpha = Mathf.Exp(-d * d) * Mathf.Sin(v * Mathf.PI);
            return new Color(1f, 0.98f, 0.94f, alpha * 0.8f);
        });

        // ---------------------------------------------------------------- the pot and the tin

        /// <summary>A round brown teapot, glazed, lit from the upper left: body, lid and knob, spout and handle.</summary>
        internal static Sprite Teapot() => Paint($"{Folder}/Teapot", 320, 260, 100f, (u, v) =>
        {
            float x = u * 320f, y = v * 260f;
            Color glaze = new Color(0.46f, 0.25f, 0.15f);

            // Body.
            float bx = (x - 150f) / 105f, by = (y - 104f) / 86f;
            float body = bx * bx + by * by;
            if (body < 1f)
            {
                float light = Mathf.Clamp01(0.7f - bx * 0.35f + by * 0.35f);
                Color c = Shade(glaze, 0.6f + 0.6f * light);
                // The glaze's highlight.
                float hx = (x - 110f) / 26f, hy = (y - 150f) / 14f;
                if (hx * hx + hy * hy < 1f)
                    c = Color.Lerp(c, new Color(1f, 0.92f, 0.8f), 0.7f * (1f - hx * hx - hy * hy));
                // A cream band round its middle.
                if (Mathf.Abs(y - 96f - bx * bx * 6f) < 4f)
                    c = Shade(new Color(0.92f, 0.84f, 0.66f), 0.75f + 0.3f * light);
                if (body > 0.94f)
                    c = Shade(c, 0.8f);
                return c;
            }
            // Lid and knob.
            float lx = (x - 150f) / 56f, ly = (y - 188f) / 14f;
            if (lx * lx + ly * ly < 1f)
                return Shade(glaze, 0.85f + 0.3f * Mathf.Clamp01(ly + 0.5f));
            float kx = (x - 150f) / 13f, ky = (y - 206f) / 10f;
            if (kx * kx + ky * ky < 1f)
                return Shade(glaze, 1.15f - ky * 0.2f);
            // Spout: a tapered tube up and out to the right.
            Vector2 a = new Vector2(238f, 96f), b = new Vector2(306f, 168f);
            Vector2 p = new Vector2(x, y), ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            float spout = Vector2.Distance(p, a + ab * t);
            float radius = Mathf.Lerp(20f, 7f, t);
            if (spout < radius)
                return Shade(glaze, 0.85f + 0.3f * (1f - spout / radius) - t * 0.1f);
            // Handle: a loop on the left.
            float hr = Mathf.Sqrt((x - 46f) * (x - 46f) + (y - 112f) * (y - 112f) * 0.8f);
            if (x < 66f && hr > 30f && hr < 46f)
                return Shade(glaze, 0.8f + 0.2f * (46f - hr) / 16f);
            return Color.clear;
        });

        /// <summary>Wren's tea tin: a green cylinder with a cream label and a red maple leaf on it.</summary>
        internal static Sprite Tin() => Paint($"{Folder}/Tin", 150, 210, 100f, (u, v) =>
        {
            float x = u * 150f, y = v * 210f;
            float dx = (x - 75f) / 60f;
            if (Mathf.Abs(dx) > 1f)
                return Color.clear;
            float topY = 188f, ey = (y - topY) / 10f;
            if (y > topY && dx * dx + ey * ey > 1f)
                return Color.clear;
            if (y < 6f && dx * dx + ((y - 6f) / 6f) * ((y - 6f) / 6f) > 1f)
                return Color.clear;
            float round = Mathf.Cos(dx * Mathf.PI * 0.5f);
            float light = 0.6f + 0.5f * round - dx * 0.12f;
            Color tin = new Color(0.22f, 0.36f, 0.30f);
            if (y > topY - 2f)
                return Shade(new Color(0.30f, 0.42f, 0.36f), 0.8f + 0.4f * (1f - dx * dx));    // the lid seen from above
            if (y > topY - 22f)
                return Shade(Shade(tin, 0.8f), light);                                            // the lid's rim
            if (y > 66f && y < 136f)
            {
                Color label = Shade(new Color(0.94f, 0.88f, 0.74f), light);
                // A small maple leaf in the middle of the label.
                float mx = (x - 75f) / 16f, my = (y - 101f) / 16f;
                float angle = Mathf.Atan2(my, mx), r = Mathf.Sqrt(mx * mx + my * my);
                float lobe = 0.62f + 0.38f * Mathf.Abs(Mathf.Cos(angle * 2.5f + 0.3f));
                if (r < lobe)
                    return Shade(new Color(0.78f, 0.24f, 0.14f), light);
                if (Mathf.Abs(y - 70f) < 1.5f || Mathf.Abs(y - 132f) < 1.5f)
                    return Shade(new Color(0.70f, 0.56f, 0.26f), light);
                return label;
            }
            return Shade(tin, light);
        });

        // ---------------------------------------------------------------- the colour to aim for

        static bool InBowl(float x, float y, float inset)
        {
            if (y < 22f + inset || y > 80f - inset * 0.3f)
                return false;
            float half = Mathf.Lerp(30f, 46f, Mathf.Sqrt(Mathf.InverseLerp(22f, 80f, y))) - inset;
            return Mathf.Abs(x - 56f) < half;
        }

        static bool InHandle(float x, float y)
        {
            float r = Mathf.Sqrt((x - 102f) * (x - 102f) + (y - 54f) * (y - 54f));
            return x > 96f && r > 9f && r < 16f;
        }

        static bool InSaucer(float x, float y)
        {
            float sx = (x - 58f) / 54f, sy = (y - 16f) / 8f;
            return sx * sx + sy * sy < 1f;
        }

        /// <summary>The tea in the little cup: white, tinted with the colour to aim for.</summary>
        internal static Sprite SwatchFill() => Paint($"{Folder}/SwatchFill", 124, 96, 100f, (u, v) =>
            InBowl(u * 124f, v * 96f, 4f) ? Color.white : Color.clear);

        /// <summary>The little cup drawn in ink around it: bowl, handle and saucer.</summary>
        internal static Sprite SwatchLine() => Paint($"{Folder}/SwatchLine", 124, 96, 100f, (u, v) =>
        {
            float x = u * 124f, y = v * 96f;
            bool line = InBowl(x, y, 0f) && !InBowl(x, y, 4f) || InHandle(x, y);
            if (InSaucer(x, y) && !(InBowl(x, y, 0f)))
                return InSaucer(x, y + 3f) && InSaucer(x - 3f, y) && InSaucer(x + 3f, y) && y > 14f ? new Color(0.96f, 0.93f, 0.86f) : Ink;
            return line ? Ink : Color.clear;
        });
    }
}
