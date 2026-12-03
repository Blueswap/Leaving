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

        /// <summary>
        /// A tulip tea glass, drawn as glass rather than an outline: almost clear in the middle, thicker and darker
        /// toward its sides (glass seen edge-on), each side a dark outer line and a bright inner one, the window
        /// reflected in two long bars down the left, a soft sheen on the right, the red cloth faintly in its lower edges,
        /// a thick foot with the inner floor curving across it, and the far side of the rim seen through the near.
        /// </summary>
        internal static Sprite Glass() => Paint($"{Folder}/Glass", 200, 240, 100f, (u, v) =>
        {
            float x = u * 200f, y = v * 240f, dx = x - 100f;
            // The foot: solid glass, bright along its top, darker underneath, with the inside floor curving above it.
            if (y < 16f)
            {
                float footHalf = 80f - (16f - y) * 0.35f;
                if (Mathf.Abs(dx) > footHalf)
                    return Color.clear;
                float fe = Mathf.Abs(dx) / footHalf;
                if (y > 13f)
                    return new Color(1f, 1f, 1f, 0.8f);
                if (y < 2.5f)
                    return new Color(0.42f, 0.46f, 0.52f, 0.7f);
                return new Color(0.80f + 0.1f * (1f - fe), 0.86f, 0.92f, 0.42f + 0.3f * fe * fe);
            }
            float half = GlassHalf(y);
            float rimY = 228f, rimHalf = GlassHalf(rimY), ex = dx / rimHalf, ey = (y - rimY) / 9f;
            float ring = ex * ex + ey * ey;
            if (y > rimY - 9f)
            {
                // The rim: a bright lip at the front, the far lip thinner and fainter behind it.
                if (ring > 1.15f)
                    return y > rimY || Mathf.Abs(dx) > half ? Color.clear : BodyGlass(dx, half, y);
                if (ring > 0.78f)
                    return y < rimY ? new Color(1f, 1f, 1f, 0.9f) : new Color(0.92f, 0.95f, 1f, 0.55f);
                if (y > rimY)
                    return new Color(0.90f, 0.94f, 1f, 0.06f);
            }
            if (Mathf.Abs(dx) > half)
                return Color.clear;
            // The inside floor of the glass, curving across just above the foot.
            float floorY = 22f + 5f * (1f - (dx / half) * (dx / half));
            if (Mathf.Abs(y - floorY) < 1.6f)
                return new Color(1f, 1f, 1f, 0.55f);
            return BodyGlass(dx, half, y);
        });

        /// <summary>The wall of the glass at a point: clear in the middle, thick at the sides, the reflections on it.</summary>
        static Color BodyGlass(float dx, float half, float y)
        {
            float e = Mathf.Clamp01(Mathf.Abs(dx) / half), edge = half - Mathf.Abs(dx);
            if (edge < 2.2f)
                return new Color(0.36f, 0.40f, 0.46f, 0.75f);
            if (edge < 5.5f)
                return new Color(1f, 1f, 1f, 0.78f);
            float fresnel = Mathf.Pow(e, 3.5f);
            Color c = Color.Lerp(new Color(0.94f, 0.97f, 1f, 0.05f), new Color(0.70f, 0.78f, 0.86f, 0.5f), fresnel);
            // The window, reflected in two bars down the left side, fading at their ends.
            float s = dx / half, fade = Smooth(30f, 60f, y) * (1f - Smooth(190f, 214f, y));
            if (s > -0.66f && s < -0.5f)
                c = Color.Lerp(c, new Color(1f, 1f, 1f, 0.75f), fade);
            else if (s > -0.45f && s < -0.40f)
                c = Color.Lerp(c, new Color(1f, 1f, 1f, 0.55f), fade);
            // A soft sheen down the right.
            if (s > 0.42f && s < 0.68f)
                c = Color.Lerp(c, new Color(1f, 1f, 1f, 0.24f), fade * (1f - Mathf.Abs(s - 0.55f) / 0.13f));
            // The red cloth, faintly, in the lower edges.
            if (y < 60f)
                c = Color.Lerp(c, new Color(0.86f, 0.42f, 0.36f, c.a + 0.08f), (1f - y / 60f) * fresnel * 0.8f);
            return c;
        }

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

        /// <summary>
        /// A white saucer seen from a little above: its top as an ellipse with a gold line, the well the glass stands in
        /// and its shadow, a sheen along the far rim, and under the near edge the saucer's own thickness in shadow.
        /// </summary>
        internal static Sprite Saucer() => Paint($"{Folder}/Saucer", 280, 60, 100f, (u, v) =>
        {
            float x = (u - 0.5f) / 0.5f, y = (v - 0.6f) / 0.38f;
            float r = x * x + y * y;
            Color porcelain = new Color(0.97f, 0.95f, 0.91f);
            if (r > 1f)
            {
                // The near edge's underside, a band of shadowed porcelain below the top.
                float under = x * x + ((v - 0.5f) / 0.4f) * ((v - 0.5f) / 0.4f);
                return under <= 1f && y < 0f ? Shade(porcelain, 0.62f + 0.12f * (1f - Mathf.Abs(x))) : Color.clear;
            }
            if (r > 0.86f)
            {
                Color rim = Shade(porcelain, 0.84f + 0.12f * y);
                // A sheen along the far rim, left of centre.
                if (y > 0.3f && x > -0.7f && x < -0.1f)
                    rim = Color.Lerp(rim, Color.white, 0.6f);
                return rim;
            }
            if (r > 0.74f && r < 0.79f)
                return new Color(0.82f, 0.66f, 0.34f);
            // The well the glass sits in, shadowed by it on the right.
            if (r < 0.36f)
                return Shade(porcelain, 0.82f + 0.06f * (y - x));
            return Shade(porcelain, 0.93f + 0.06f * y);
        });

        /// <summary>A soft shadow cast on the cloth: darkest under the object, feathering out.</summary>
        internal static Sprite Shadow() => Paint($"{Folder}/Shadow", 160, 48, 100f, (u, v) =>
        {
            float x = (u - 0.5f) / 0.5f, y = (v - 0.5f) / 0.5f;
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Clamp01(1f - r);
            return new Color(0.16f, 0.05f, 0.04f, a * a * 0.75f);
        });

        /// <summary>The tight dark ring of shadow right where something meets the cloth.</summary>
        internal static Sprite ContactShadow() => Paint($"{Folder}/ContactShadow", 160, 32, 100f, (u, v) =>
        {
            float x = (u - 0.5f) / 0.5f, y = (v - 0.5f) / 0.5f;
            float r = x * x + y * y;
            return new Color(0.10f, 0.03f, 0.02f, Mathf.Clamp01(1f - r) * 0.85f);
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

        // The lamp over the table: up and to the left, a little toward the viewer.
        static readonly Vector3 Lamp = new Vector3(-0.55f, 0.62f, 0.56f).normalized;

        /// <summary>
        /// A glazed surface with a given normal (z toward the viewer): soft wrapped light from the lamp, red light
        /// bounced up from the cloth onto its underside, a cool rim from the window behind, and a glossy highlight.
        /// </summary>
        static Color Lit(Color albedo, Vector3 normal, float gloss = 48f, float shine = 0.75f)
        {
            Vector3 n = normal.normalized;
            float wrapped = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Vector3.Dot(n, Lamp) * 0.55f + 0.5f));
            Color c = albedo * (0.32f + 0.9f * wrapped);
            c += new Color(0.62f, 0.18f, 0.14f) * Mathf.Clamp01(-n.y) * 0.22f;
            c += new Color(0.30f, 0.34f, 0.42f) * Mathf.Pow(1f - Mathf.Clamp01(n.z), 3f) * 0.3f;
            Vector3 half = (Lamp + Vector3.forward).normalized;
            c += new Color(1f, 0.95f, 0.86f) * Mathf.Pow(Mathf.Clamp01(Vector3.Dot(n, half)), gloss) * shine;
            c.a = 1f;
            return c;
        }

        /// <summary>The normal of a rounded tube at a point, from its axis direction and the point's distance across it.</summary>
        static Vector3 TubeNormal(Vector2 across, float signedFraction)
        {
            float f = Mathf.Clamp(signedFraction, -0.99f, 0.99f);
            return new Vector3(across.x * f, across.y * f, Mathf.Sqrt(1f - f * f));
        }

        /// <summary>
        /// A round brown teapot, glazed and lit by the lamp: the body shaded as a ball, the window caught in the glaze,
        /// the cloth's red bounced up under it, a cream band, the lid's seam, a knob, the spout and handle as tubes.
        /// </summary>
        internal static Sprite Teapot() => Paint($"{Folder}/Teapot", 320, 260, 100f, (u, v) =>
        {
            float x = u * 320f, y = v * 260f;
            Color glaze = new Color(0.50f, 0.27f, 0.16f);

            // Lid and knob, above the body.
            float kx = (x - 150f) / 13f, ky = (y - 206f) / 10f;
            if (kx * kx + ky * ky < 1f)
                return Lit(glaze, new Vector3(kx, ky, Mathf.Sqrt(Mathf.Max(0f, 1f - kx * kx - ky * ky))));
            float lx = (x - 150f) / 56f, ly = (y - 188f) / 14f;
            if (lx * lx + ly * ly < 1f)
            {
                Color lid = Lit(glaze, new Vector3(lx * 0.7f, 0.7f + ly * 0.3f, 0.6f));
                return lx * lx + ly * ly > 0.8f ? Shade(lid, 0.8f) : lid;
            }

            // Body: a ball, a little squat.
            float bx = (x - 150f) / 105f, by = (y - 104f) / 86f;
            float body = bx * bx + by * by;
            if (body < 1f)
            {
                var n = new Vector3(bx, by, Mathf.Sqrt(1f - body));
                Color c = Lit(glaze, n);
                // The cream band round its middle, following the curve.
                if (Mathf.Abs(y - 96f - bx * bx * 6f) < 4f)
                    c = Lit(new Color(0.92f, 0.84f, 0.66f), n, 30f, 0.4f);
                // The lid's seam, where the opening's rim meets the body.
                float sx = (x - 150f) / 60f, sy = (y - 176f) / 9f;
                float seam = sx * sx + sy * sy;
                if (seam > 0.82f && seam < 1f && y > 170f)
                    c = Shade(c, 0.55f);
                // The window caught in the glaze: four small panes, upper left.
                float wx = x - 104f, wy = y - 146f;
                if (wx > -16f && wx < 16f && wy > -11f && wy < 11f && Mathf.Abs(wx) > 1.5f && Mathf.Abs(wy) > 1.5f)
                    c = Color.Lerp(c, new Color(0.92f, 0.94f, 1f), 0.75f * (1f - Mathf.Abs(wx) / 22f));
                // Darker where it sits on the cloth.
                if (by < -0.75f)
                    c = Shade(c, Mathf.Lerp(0.7f, 1f, (by + 1f) / 0.25f));
                return c;
            }

            // Spout: a tapered tube up and out to the right, its opening dark.
            Vector2 a = new Vector2(238f, 96f), b = new Vector2(306f, 168f);
            Vector2 p = new Vector2(x, y), ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            Vector2 closest = a + ab * t, offset = p - closest;
            float radius = Mathf.Lerp(20f, 7f, t);
            if (offset.magnitude < radius)
            {
                Vector2 across = new Vector2(-ab.y, ab.x).normalized;
                float side = Vector2.Dot(offset, across) / radius;
                if (t > 0.96f)
                    return Shade(glaze, 0.3f);
                return Lit(glaze, TubeNormal(across, side));
            }

            // Handle: a loop on the left, a tube bent round.
            Vector2 centre = new Vector2(46f, 112f);
            Vector2 d = new Vector2(x - centre.x, (y - centre.y) * 0.9f);
            float hr = d.magnitude;
            if (x < 70f && hr > 30f && hr < 46f)
            {
                Vector2 radial = d.normalized;
                return Lit(glaze, TubeNormal(radial, (hr - 38f) / 8f));
            }
            return Color.clear;
        });

        /// <summary>
        /// Wren's tea tin: a green cylinder with a cream label and a red maple leaf, a long bright streak down its metal,
        /// the lid's rim and top, darker at its foot.
        /// </summary>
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
            var n = new Vector3(dx, 0f, Mathf.Sqrt(1f - dx * dx));
            Color tin = new Color(0.22f, 0.36f, 0.30f);
            if (y > topY - 2f)
            {
                // The lid seen from above, with a bright edge where its rim catches the lamp.
                float r = dx * dx + ey * ey;
                Color top = Lit(new Color(0.30f, 0.42f, 0.36f), new Vector3(dx * 0.3f, 0.9f, 0.3f), 30f, 0.5f);
                return r > 0.75f && ey > 0f ? Color.Lerp(top, Color.white, 0.4f) : top;
            }
            Color c;
            if (y > topY - 22f)
                c = Shade(Lit(tin, n, 60f, 0.9f), 0.85f);                                  // the lid's rim
            else if (y > 66f && y < 136f)
            {
                Color label = Lit(new Color(0.94f, 0.88f, 0.74f), n, 20f, 0.25f);
                // A small maple leaf in the middle of the label.
                float mx = (x - 75f) / 16f, my = (y - 101f) / 16f;
                float angle = Mathf.Atan2(my, mx), r = Mathf.Sqrt(mx * mx + my * my);
                float lobe = 0.62f + 0.38f * Mathf.Abs(Mathf.Cos(angle * 2.5f + 0.3f));
                if (r < lobe)
                    label = Lit(new Color(0.78f, 0.24f, 0.14f), n, 20f, 0.25f);
                else if (Mathf.Abs(y - 70f) < 1.5f || Mathf.Abs(y - 132f) < 1.5f)
                    label = Lit(new Color(0.70f, 0.56f, 0.26f), n, 40f, 0.6f);
                c = label;
            }
            else
                c = Lit(tin, n, 70f, 1f);
            // The groove under the lid, and a darker foot.
            if (Mathf.Abs(y - (topY - 23f)) < 1.5f)
                c = Shade(c, 0.6f);
            if (y < 22f)
                c = Shade(c, Mathf.Lerp(0.7f, 1f, y / 22f));
            return c;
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

        // ---------------------------------------------------------------- the hands

        static readonly Color HareFur = new Color(0.80f, 0.62f, 0.40f);
        static readonly Color DuffelNavy = new Color(0.16f, 0.22f, 0.36f);
        static readonly Color DeerFur = new Color(0.66f, 0.36f, 0.21f);
        static readonly Color RustSweater = new Color(0.70f, 0.30f, 0.18f);
        static readonly Color HoofDark = new Color(0.22f, 0.15f, 0.13f);

        /// <summary>Distance to a capsule from a to b, tapering from radius ra to rb; negative inside.</summary>
        static float CapsuleDistance(float x, float y, Vector2 a, Vector2 b, float ra, float rb)
        {
            Vector2 p = new Vector2(x, y) - a, ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p, ab) / ab.sqrMagnitude);
            return (p - ab * t).magnitude - Mathf.Lerp(ra, rb, t);
        }

        static float EllipseDistance(float x, float y, Vector2 centre, float rx, float ry)
        {
            // An approximation that is exact on the axes: good enough for a one-pixel edge.
            float k = Mathf.Sqrt(((x - centre.x) / rx) * ((x - centre.x) / rx) + ((y - centre.y) / ry) * ((y - centre.y) / ry));
            return (k - 1f) * Mathf.Min(rx, ry);
        }

        /// <summary>
        /// Flat-colour parts as one silhouette: the colour of the nearest part inside, a single darker line round the
        /// outside of the whole shape, and nothing drawn between parts.
        /// </summary>
        static Color Silhouette(float distance, Color fill)
        {
            if (distance > 0.7f)
                return Color.clear;
            float coverage = Mathf.Clamp01(0.7f - distance);
            Color colour = distance > -2.4f ? Color.Lerp(Ink, Shade(fill, 0.55f), 0.5f) : fill;
            colour.a = coverage;
            return colour;
        }

        /// <summary>The narrator's paw on a kettle's handle, the kettle's spout at the lower left (the pivot).</summary>
        internal static Sprite PawKettle() => Paint($"{Folder}/PawKettle", 360, 260, 100f, (u, v) =>
        {
            float x = u * 360f, y = v * 260f;
            Color enamel = new Color(0.22f, 0.40f, 0.36f), handle = new Color(0.14f, 0.12f, 0.12f);
            var parts = new (float d, Color c)[]
            {
                (EllipseDistance(x, y, new Vector2(170f, 100f), 105f, 78f), enamel),
                (EllipseDistance(x, y, new Vector2(170f, 172f), 62f, 14f), Shade(enamel, 1.12f)),
                (EllipseDistance(x, y, new Vector2(170f, 190f), 14f, 14f), handle),
                (CapsuleDistance(x, y, new Vector2(84f, 104f), new Vector2(30f, 40f), 18f, 11f), enamel),
                // The handle's loop; the paw closes over it.
                (Mathf.Max(Mathf.Abs(EllipseDistance(x, y, new Vector2(274f, 118f), 52f, 66f)) - 7f, 232f - x), handle),
                (CapsuleDistance(x, y, new Vector2(352f, 262f), new Vector2(306f, 158f), 34f, 30f), DuffelNavy),
                (EllipseDistance(x, y, new Vector2(292f, 128f), 36f, 30f), HareFur),
                (EllipseDistance(x, y, new Vector2(262f, 110f), 14f, 13f), HareFur),
                (EllipseDistance(x, y, new Vector2(280f, 100f), 14f, 13f), HareFur),
                (EllipseDistance(x, y, new Vector2(298f, 98f), 14f, 13f), HareFur),
            };
            return Combine(parts);
        });

        /// <summary>The narrator's paw holding a tea strainer on a stick, hanging from the top (the pivot).</summary>
        internal static Sprite Paw() => Paint($"{Folder}/Paw", 140, 300, 100f, (u, v) =>
        {
            float x = u * 140f, y = v * 300f;
            Color steel = new Color(0.66f, 0.68f, 0.70f);
            var parts = new (float d, Color c)[]
            {
                (CapsuleDistance(x, y, new Vector2(70f, 330f), new Vector2(70f, 232f), 30f, 28f), DuffelNavy),
                (EllipseDistance(x, y, new Vector2(70f, 208f), 32f, 28f), HareFur),
                (EllipseDistance(x, y, new Vector2(48f, 184f), 11f, 12f), HareFur),
                (EllipseDistance(x, y, new Vector2(70f, 178f), 11f, 12f), HareFur),
                (EllipseDistance(x, y, new Vector2(92f, 184f), 11f, 12f), HareFur),
                (CapsuleDistance(x, y, new Vector2(70f, 196f), new Vector2(70f, 100f), 5f, 5f), steel),
                (EllipseDistance(x, y, new Vector2(70f, 62f), 44f, 46f), steel),
            };
            Color colour = Combine(parts);
            // The mesh of the strainer: dark holes in rows.
            if (colour.a > 0.99f && EllipseDistance(x, y, new Vector2(70f, 62f), 44f, 46f) < -6f)
            {
                float gx = Mathf.Repeat(x, 11f) - 5.5f, gy = Mathf.Repeat(y, 11f) - 5.5f;
                if (gx * gx + gy * gy < 5.5f)
                    colour = Shade(steel, 0.45f);
            }
            return colour;
        });

        /// <summary>Someone's hoof reaching in from the right, in a rust sleeve, the hoof at the left (the pivot).</summary>
        internal static Sprite Hoof() => Paint($"{Folder}/Hoof", 260, 120, 100f, (u, v) =>
        {
            float x = u * 260f, y = v * 120f;
            var parts = new (float d, Color c)[]
            {
                (CapsuleDistance(x, y, new Vector2(300f, 66f), new Vector2(176f, 60f), 40f, 36f), RustSweater),
                (CapsuleDistance(x, y, new Vector2(190f, 60f), new Vector2(100f, 50f), 26f, 21f), DeerFur),
                (EllipseDistance(x, y, new Vector2(68f, 46f), 38f, 27f), HoofDark),
            };
            return Combine(parts);
        });

        /// <summary>Nearest part's flat colour inside the union of all of them, one outline round the whole.</summary>
        static Color Combine((float d, Color c)[] parts)
        {
            float best = float.MaxValue;
            Color colour = Color.clear;
            foreach ((float d, Color c) in parts)
            {
                if (d < best)
                {
                    best = d;
                    colour = c;
                }
            }
            return Silhouette(best, colour);
        }
    }
}
