using Leaving.Minigames.MapTracing;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The children's map, and the screen it is traced on.
    ///
    /// References: studies of children's sketch maps of their own neighbourhood find they are drawn from memory as a
    /// route rather than a bird's-eye survey, with streets straightened, important landmarks drawn far too big, and only
    /// the places that mattered to the child; paper-map games (Carto, Firewatch) treat the map as a physical object,
    /// with paper grain, visible hand-drawn line weight and low saturation, and frame the interface as the paper itself.
    ///
    /// So the map is drawn on the back of an old school-play poster, folded in four and kept for years: the narrator's
    /// roads and houses in pencil, wobbly and gone over twice; Someone's tree in red and orange crayon, enormous, with
    /// two stick figures under it; labels in a child's capitals. It lies on a wooden desk, taped down, under a lamp.
    /// </summary>
    internal static class MapArt
    {
        const float W = MapTracingConfig.SheetWidth, H = MapTracingConfig.SheetHeight;

        static readonly Color PaperTone = new Color(0.95f, 0.91f, 0.81f);
        static readonly Color Graphite = new Color(0.30f, 0.29f, 0.31f);
        static readonly Color CrayonRed = new Color(0.80f, 0.24f, 0.16f);
        static readonly Color CrayonOrange = new Color(0.93f, 0.52f, 0.16f);
        static readonly Color CrayonBrown = new Color(0.46f, 0.28f, 0.16f);
        static readonly Color CrayonGreen = new Color(0.42f, 0.62f, 0.30f);
        static readonly Color CrayonYellow = new Color(0.96f, 0.80f, 0.26f);

        // The road the narrator drew, through the places on the route.
        static readonly Vector2[] Road =
        {
            new Vector2(-20f, 668f), new Vector2(150f, 640f), new Vector2(400f, 592f), new Vector2(680f, 500f), new Vector2(880f, 372f)
        };

        // ---------------------------------------------------------------- line helpers (map units)

        static float N(float x, float y, int cells, int seed) => Noise(Mathf.Repeat(x / W, 1f), Mathf.Repeat(y / H, 1f), cells, cells, seed);

        static float Segment(float x, float y, Vector2 a, Vector2 b, out float along)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(new Vector2(x, y) - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            along = t * ab.magnitude;
            return (new Vector2(x, y) - (a + ab * t)).magnitude;
        }

        /// <summary>A child's pencil line: it wobbles, presses harder and softer, and overshoots its ends a little.</summary>
        static float Pencil(float x, float y, Vector2 a, Vector2 b, float width, int seed)
        {
            Vector2 dir = (b - a).normalized;
            a -= dir * 5f;
            b += dir * 5f;
            float d = Segment(x, y, a, b, out float along);
            // Signed distance across the line, so the wobble moves the whole line sideways rather than splitting it.
            Vector2 ab = b - a;
            float side = Mathf.Sign(ab.x * (y - a.y) - ab.y * (x - a.x));
            float across = d * side;
            float wobble = Mathf.Sin(along * 0.03f + seed) * 1.3f + (N(along, seed * 37f, 40, seed) - 0.5f) * 1.6f;
            float pressure = 0.82f + 0.18f * N(along * 2f, seed * 11f, 30, seed + 1);
            float off = Mathf.Abs(across - wobble) - width * pressure;
            // Soft edge, and the paper's tooth showing through the graphite.
            float cover = Mathf.Clamp01(1f - off / 1.1f) * (0.65f + 0.35f * N(x, y, 300, 3));
            return cover * pressure * 0.85f;
        }

        static float PencilBox(float x, float y, float left, float bottom, float right, float top, float width, int seed) =>
            Mathf.Max(Mathf.Max(Pencil(x, y, new Vector2(left, bottom), new Vector2(right, bottom + 3f), width, seed),
                                Pencil(x, y, new Vector2(right, bottom), new Vector2(right - 2f, top), width, seed + 1)),
                      Mathf.Max(Pencil(x, y, new Vector2(right, top), new Vector2(left, top - 2f), width, seed + 2),
                                Pencil(x, y, new Vector2(left, top), new Vector2(left + 3f, bottom), width, seed + 3)));

        /// <summary>Crayon: waxy diagonal streaks with paper showing between them.</summary>
        static float Crayon(float x, float y, int seed)
        {
            float streak = N(x * 0.35f + y * 0.9f, y * 0.12f - x * 0.05f, 220, seed);
            return Mathf.Clamp01((streak - 0.28f) * 2.4f);
        }

        static Color Lay(Color under, Color ink, float amount) => Color.Lerp(under, new Color(ink.r, ink.g, ink.b, under.a), Mathf.Clamp01(amount));

        // ---------------------------------------------------------------- the map

        internal static Sprite ChildrensMap() => EnsureSprite("UI/Map_Childrens", 1200, 800, 100f, (u, v) => PaintMap(u * W, v * H));

        static Color PaintMap(float x, float y)
        {
            // Worn, slightly torn edges and soft corners.
            float edge = 10f + (N(x, y, 90, 21) - 0.5f) * 10f;
            float cx = Mathf.Min(x, W - x), cy = Mathf.Min(y, H - y);
            if (cx < edge || cy < edge || (cx < 40f && cy < 40f && (40f - cx) * (40f - cy) > 900f))
                return Color.clear;

            // Paper: cream, a little grain, yellowed toward the edges, a shade different in each folded quarter.
            Color c = Shade(PaperTone, 1f + (N(x, y, 160, 2) - 0.5f) * 0.05f);
            float age = Mathf.Clamp01(1f - Mathf.Min(cx, cy) / 120f);
            c = Color.Lerp(c, new Color(0.86f, 0.76f, 0.56f), age * 0.35f);
            if ((x < W * 0.5f) != (y < H * 0.5f))
                c = Shade(c, 0.97f);
            // The poster printed on the other side, showing through faintly: big blocks of type and a halftone.
            if (x > 760f && x < 1150f && y > 560f && y < 760f && Mathf.Repeat(x * 0.12f, 1f) < 0.55f && Mathf.Repeat(y * 0.05f, 1f) < 0.5f)
                c = Shade(c, 0.985f);
            if (x < 330f && y < 230f && Mathf.Repeat(x * 0.2f + y * 0.2f, 1f) < 0.3f && Mathf.Repeat(x * 0.2f - y * 0.2f, 1f) < 0.3f)
                c = Shade(c, 0.97f);
            // Fold creases: a dark line with a light ridge beside it.
            float foldX = Mathf.Abs(x - W * 0.5f), foldY = Mathf.Abs(y - H * 0.5f);
            if (foldX < 1.4f || foldY < 1.4f)
                c = Shade(c, 0.86f);
            else if (foldX < 4f || foldY < 4f)
                c = Shade(c, 1.04f);
            // A mug ring from some later October.
            float ring = (new Vector2(x, y) - new Vector2(985f, 640f)).magnitude;
            if (Mathf.Abs(ring - 62f) < 3f + N(x, y, 60, 5) * 3f)
                c = Lay(c, new Color(0.62f, 0.46f, 0.30f), 0.35f);
            else if (ring < 62f)
                c = Lay(c, new Color(0.80f, 0.68f, 0.50f), 0.12f);

            // The park: a wonky fence around scribbled green grass.
            if (x > 870f && x < 1170f && y > 70f && y < 440f)
            {
                float scribble = Mathf.Abs(Mathf.Sin(x * 0.55f + y * 0.08f + N(x, y, 50, 6) * 4f));
                if (scribble > 0.92f && N(x, y, 120, 7) > 0.35f)
                    c = Lay(c, CrayonGreen, 0.55f);
            }
            float g = PencilBox(x, y, 880f, 80f, 1160f, 430f, 1.6f, 40);

            // The roads, both edges, gone over twice in places.
            float road = 0f;
            for (int i = 0; i < Road.Length - 1; i++)
            {
                Vector2 a = Road[i], b = Road[i + 1], n = new Vector2(-(b - a).y, (b - a).x).normalized * 32f;
                road = Mathf.Max(road, Pencil(x, y, a + n, b + n, 1.8f, 10 + i));
                road = Mathf.Max(road, Pencil(x, y, a - n, b - n, 1.8f, 20 + i));
                if (i % 2 == 0)
                    road = Mathf.Max(road, 0.6f * Pencil(x, y, a + n + new Vector2(0f, 3f), b + n + new Vector2(2f, 3f), 1.2f, 30 + i));
            }
            // The footpath from the park gate to the tree: dashes.
            float path = Segment(x, y, new Vector2(880f, 372f), new Vector2(1040f, 230f), out float pathAlong);
            if (path < 2.4f && Mathf.Repeat(pathAlong, 22f) < 12f)
                road = Mathf.Max(road, 0.8f);

            // Houses along the street: boxes with roofs, some windows hatched in.
            float houses = 0f;
            for (int i = 0; i < 5; i++)
            {
                float left = 225f + i * 105f, bottom = 690f - i * 21f + (i % 2) * 6f, right = left + 62f, top = bottom + 48f;
                if (i == 3)
                    continue;
                houses = Mathf.Max(houses, PencilBox(x, y, left, bottom, right, top, 1.5f, 50 + i * 4));
                houses = Mathf.Max(houses, Pencil(x, y, new Vector2(left - 6f, top), new Vector2((left + right) * 0.5f, top + 30f), 1.5f, 70 + i));
                houses = Mathf.Max(houses, Pencil(x, y, new Vector2(right + 6f, top), new Vector2((left + right) * 0.5f, top + 30f), 1.5f, 80 + i));
                if (x > left + 10f && x < left + 26f && y > bottom + 18f && y < bottom + 34f && Mathf.Repeat(x - y, 6f) < 2f)
                    houses = Mathf.Max(houses, 0.7f);
            }
            // Mrs Pell's shop, bigger, with the awning drawn as stripes.
            houses = Mathf.Max(houses, PencilBox(x, y, 30f, 690f, 120f, 760f, 1.6f, 90));
            if (x > 30f && x < 120f && y > 744f && y < 760f && Mathf.Repeat(x * 0.09f, 1f) < 0.5f)
                c = Lay(c, CrayonRed, 0.6f * Crayon(x, y, 9));
            // Mrs Hollis's house, with the gate: two posts and the bars.
            houses = Mathf.Max(houses, PencilBox(x, y, 600f, 586f, 680f, 646f, 1.6f, 100));
            houses = Mathf.Max(houses, Pencil(x, y, new Vector2(594f, 646f), new Vector2(640f, 682f), 1.6f, 104));
            houses = Mathf.Max(houses, Pencil(x, y, new Vector2(686f, 646f), new Vector2(640f, 682f), 1.6f, 105));
            for (int bar = 0; bar < 4; bar++)
                houses = Mathf.Max(houses, Pencil(x, y, new Vector2(658f + bar * 9f, 528f), new Vector2(658f + bar * 9f, 568f), 1.3f, 110 + bar));
            houses = Mathf.Max(houses, Pencil(x, y, new Vector2(652f, 560f), new Vector2(690f, 560f), 1.3f, 115));
            // The mailbox on its post, and the bus stop: a pole with a round sign.
            houses = Mathf.Max(houses, PencilBox(x, y, 386f, 638f, 414f, 662f, 1.4f, 120));
            houses = Mathf.Max(houses, Pencil(x, y, new Vector2(400f, 616f), new Vector2(400f, 638f), 1.4f, 121));
            houses = Mathf.Max(houses, Pencil(x, y, new Vector2(150f, 668f), new Vector2(152f, 740f), 1.6f, 122));
            float sign = (new Vector2(x, y) - new Vector2(152f, 756f)).magnitude;
            houses = Mathf.Max(houses, Mathf.Clamp01(1f - Mathf.Abs(sign - 17f + Mathf.Sin(x * 0.3f) * 0.8f) / 2f) * 0.9f);

            // Down a side street, the school (the poster this is drawn on came home from there), with its flag.
            Vector2 sideA = new Vector2(330f, 610f), sideB = new Vector2(330f, 300f);
            road = Mathf.Max(road, Pencil(x, y, sideA + new Vector2(-26f, 0f), sideB + new Vector2(-26f, 0f), 1.5f, 140));
            road = Mathf.Max(road, Pencil(x, y, sideA + new Vector2(26f, -8f), sideB + new Vector2(26f, 0f), 1.5f, 141));
            houses = Mathf.Max(houses, PencilBox(x, y, 230f, 170f, 430f, 290f, 1.6f, 142));
            for (int w = 0; w < 4; w++)
                houses = Mathf.Max(houses, PencilBox(x, y, 248f + w * 46f, 236f, 276f + w * 46f, 266f, 1.1f, 150 + w * 4));
            houses = Mathf.Max(houses, PencilBox(x, y, 312f, 170f, 348f, 220f, 1.3f, 170));
            houses = Mathf.Max(houses, Pencil(x, y, new Vector2(420f, 290f), new Vector2(420f, 360f), 1.4f, 171));
            if (x > 420f && x < 466f && y > 334f && y < 360f)
                c = Lay(c, CrayonRed, 0.7f * Crayon(x, y, 19));

            // The duck pond, in blue crayon, with three ducks that are mostly circles.
            Vector2 pond = new Vector2((x - 620f) / 150f, (y - 190f) / 82f);
            float pondR = pond.magnitude + (N(x, y, 40, 22) - 0.5f) * 0.08f;
            if (pondR < 1f)
                c = Lay(c, new Color(0.40f, 0.62f, 0.80f), 0.75f * Crayon(x, y, 23));
            if (Mathf.Abs(pondR - 1f) < 0.03f)
                houses = Mathf.Max(houses, 0.7f);
            foreach (Vector2 duck in new[] { new Vector2(580f, 200f), new Vector2(640f, 170f), new Vector2(680f, 215f) })
            {
                float body = (new Vector2(x, y) - duck).magnitude;
                float head = (new Vector2(x, y) - duck - new Vector2(10f, 10f)).magnitude;
                if (body < 10f || head < 5.5f)
                    c = Lay(c, CrayonYellow, 0.9f);
            }

            // Footprints from the bus stop down the side street: somebody went to school this way every day.
            for (int step = 0; step < 9; step++)
            {
                Vector2 foot = new Vector2(340f + (step % 2) * 14f, 560f - step * 32f);
                if ((new Vector2((x - foot.x) / 4.5f, (y - foot.y) / 7f)).magnitude < 1f)
                    houses = Mathf.Max(houses, 0.45f);
            }

            c = Lay(c, Graphite, Mathf.Max(Mathf.Max(road, houses), g) * 0.85f);

            // Someone's tree: far too big, scumbled in crayon, red over orange, with a brown trunk.
            float trunk = Segment(x, y, new Vector2(1040f, 200f), new Vector2(1044f, 262f), out _);
            if (trunk < 10f + N(x, y, 80, 12) * 4f)
                c = Lay(c, CrayonBrown, 0.85f * Crayon(x, y, 13));
            float crown = -1f;
            Vector2[] lobes = { new Vector2(1040f, 330f), new Vector2(985f, 306f), new Vector2(1095f, 310f), new Vector2(1012f, 372f), new Vector2(1072f, 368f) };
            foreach (Vector2 lobe in lobes)
                crown = Mathf.Max(crown, 1f - (new Vector2(x, y) - lobe).magnitude / (62f + N(x, y, 60, 14) * 12f));
            if (crown > 0f)
            {
                c = Lay(c, CrayonOrange, 0.9f * Crayon(x, y, 15));
                if (crown > 0.25f)
                    c = Lay(c, CrayonRed, 0.75f * Crayon(x + 31f, y - 17f, 16));
            }
            if (crown > -0.06f && crown < 0.03f)
                c = Lay(c, CrayonRed, 0.8f);

            // Two stick figures under the tree: one with long ears, one with leaf-shaped ones and no antlers.
            float figures = 0f;
            foreach ((float fx, float earLength) in new[] { (1005f, 22f), (1078f, 12f) })
            {
                figures = Mathf.Max(figures, Mathf.Clamp01(1f - Mathf.Abs((new Vector2(x, y) - new Vector2(fx, 214f)).magnitude - 9f) / 1.8f));
                figures = Mathf.Max(figures, Pencil(x, y, new Vector2(fx, 205f), new Vector2(fx, 178f), 1.3f, 130));
                figures = Mathf.Max(figures, Pencil(x, y, new Vector2(fx, 178f), new Vector2(fx - 8f, 160f), 1.3f, 131));
                figures = Mathf.Max(figures, Pencil(x, y, new Vector2(fx, 178f), new Vector2(fx + 8f, 160f), 1.3f, 132));
                figures = Mathf.Max(figures, Pencil(x, y, new Vector2(fx - 11f, 196f), new Vector2(fx + 11f, 196f), 1.3f, 133));
                figures = Mathf.Max(figures, Pencil(x, y, new Vector2(fx - 4f, 222f), new Vector2(fx - 6f, 222f + earLength), 1.3f, 134));
                figures = Mathf.Max(figures, Pencil(x, y, new Vector2(fx + 4f, 222f), new Vector2(fx + 7f, 222f + earLength), 1.3f, 135));
            }
            // Holding hands.
            figures = Mathf.Max(figures, Pencil(x, y, new Vector2(1016f, 196f), new Vector2(1067f, 196f), 1.2f, 136));
            c = Lay(c, Graphite, figures * 0.9f);

            // A sun in the corner, the way every child draws one, and a leaf where a signature would go.
            float sun = (new Vector2(x, y) - new Vector2(70f, 90f)).magnitude;
            if (sun < 32f)
                c = Lay(c, CrayonYellow, 0.85f * Crayon(x, y, 17));
            float angle = Mathf.Atan2(y - 90f, x - 70f);
            if (sun > 40f && sun < 62f && Mathf.Abs(Mathf.Repeat(angle * 12f / (2f * Mathf.PI), 1f) - 0.5f) < 0.09f)
                c = Lay(c, CrayonYellow, 0.8f);
            Vector2 leaf = new Vector2(x - 1150f, y - 40f);
            if (Mathf.Abs(leaf.x) / 18f + Mathf.Abs(leaf.y) / 10f < 1f)
                c = Lay(c, CrayonRed, 0.8f * Crayon(x, y, 18));
            return c;
        }

        // ---------------------------------------------------------------- the desk and the things on it

        internal static Sprite Desk() => EnsureSprite("UI/Desk", 512, 288, 100f, (u, v) =>
        {
            float rows = v * 5f;
            int row = Mathf.FloorToInt(rows);
            float grain = Mathf.Sin((rows * 8f + Noise(u, v, 8, 8, 31 + row) * 3f + u * 2f) * 6.28f) * 0.04f;
            float plank = 0.92f + (Hash(row, 0, 5, 1, 33) - 0.5f) * 0.12f;
            float seam = Mathf.Repeat(rows, 1f) < 0.02f ? 0.6f : 1f;
            // A pool of lamp light toward the top right.
            float lamp = Mathf.Clamp01(1.2f - (new Vector2(u - 0.68f, (v - 0.72f) * 0.56f)).magnitude * 1.6f);
            float shade = (plank + grain) * seam * (0.55f + 0.5f * lamp);
            return new Color(0.50f * shade, 0.34f * shade, 0.22f * shade, 1f);
        });

        static Sprite Pencil() => EnsureSprite("UI/Pencil", 64, 320, 100f, (u, v) =>
        {
            float x = u * 64f, y = v * 320f;
            // Graphite point at the bottom (the pivot), sharpened wood, the yellow body, a metal band and the eraser.
            float half = 18f;
            if (y < 14f)
                return Mathf.Abs(x - 32f) < y * 0.4f ? new Color(0.22f, 0.21f, 0.23f) : Color.clear;
            if (y < 60f)
                return Mathf.Abs(x - 32f) < half * (y / 60f) ? new Color(0.90f, 0.74f, 0.54f) : Color.clear;
            if (Mathf.Abs(x - 32f) > half)
                return Color.clear;
            if (y < 270f)
            {
                float facet = Mathf.Abs(x - 32f) < 6f ? 1.06f : x < 32f ? 0.92f : 1f;
                return Shade(new Color(0.96f, 0.78f, 0.22f), facet);
            }
            if (y < 290f)
                return Shade(new Color(0.74f, 0.74f, 0.70f), Mathf.Repeat(y, 5f) < 2f ? 0.85f : 1f);
            return y < 316f ? new Color(0.92f, 0.56f, 0.56f) : Color.clear;
        });

        static Sprite GraphiteStroke() => EnsureSprite("UI/GraphiteStroke", 64, 8, 100f, (u, v) =>
            new Color(1f, 1f, 1f, Mathf.Clamp01((1f - Mathf.Abs(v - 0.5f) * 2.2f) * (0.65f + 0.35f * Noise(u, v, 32, 4, 5)))));

        static Sprite Tape() => EnsureSprite("UI/Tape", 128, 48, 100f, (u, v) =>
        {
            bool torn = u < 0.04f + Noise(0.1f, v, 1, 12, 6) * 0.05f || u > 0.96f - Noise(0.9f, v, 1, 12, 7) * 0.05f;
            return torn ? Color.clear : new Color(0.96f, 0.93f, 0.80f, 0.55f + Noise(u, v, 16, 6, 8) * 0.1f);
        });

        static Sprite StickyNote() => EnsureSprite("UI/StickyNote", 256, 256, 100f, (u, v) =>
        {
            float x = u * 256f, y = v * 256f;
            if (!InBox(x, y, 8f, 248f, 8f, 248f, 3f))
                return InBox(x - 5f, y + 7f, 8f, 248f, 8f, 248f, 4f) ? new Color(0f, 0f, 0f, 0.25f) : Color.clear;
            // A slightly darker gummed strip along the top.
            float shade = y > 210f ? 0.95f : 1f;
            return Shade(new Color(0.98f, 0.90f, 0.52f), shade * (1f + (Noise(u, v, 40, 40, 9) - 0.5f) * 0.04f));
        });

        // ---------------------------------------------------------------- the screen

        static TMP_Text Label(Transform sheet, string text, float x, float y, float size, Color colour, float angle)
        {
            TMP_Text label = MenuArt.Text(sheet, "Label", text, MenuArt.Hand(), size, colour, TextAlignmentOptions.Center,
                Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(360f, size * 1.4f), angle);
            label.alpha = 0.88f;
            return label;
        }

        /// <summary>
        /// The map-tracing screen: the desk under a lamp, the map taped to it at a slight angle, a real pencil that
        /// draws a graphite line, the dotted guide (when the chapter shows one), and a sticky note with how close the
        /// line is and how long is left. The epilogue's version hides the note and passes no verdict.
        /// </summary>
        internal static MapTracingMinigame Build(ChapterRig rig, InputActionAsset input, MapTracingConfig config)
        {
            var minigameObject = new GameObject("MapTracing");
            var minigame = minigameObject.AddComponent<MapTracingMinigame>();
            Set(minigame, "actions", input);

            Transform canvas = rig.Canvas.transform;
            var root = new GameObject("MapTracingHud", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            Stretch((RectTransform)root.transform);
            Sprite white = EnsureSprite("UI/White", 8, 8, 8f, (u, v) => Color.white);
            Vector2 centre = new Vector2(0.5f, 0.5f);

            Image desk = AddImage(root.transform, "Desk", Desk(), Color.white, Vector2.zero, Vector2.zero);
            Stretch(desk.rectTransform);
            desk.preserveAspect = false;

            // The sheet: pivot at its bottom left so map units are its local units; laid a little crooked.
            var sheetObject = new GameObject("Sheet", typeof(RectTransform));
            sheetObject.transform.SetParent(root.transform, false);
            var sheet = (RectTransform)sheetObject.transform;
            sheet.anchorMin = sheet.anchorMax = centre;
            sheet.pivot = Vector2.zero;
            sheet.sizeDelta = new Vector2(W, H);
            sheet.anchoredPosition = new Vector2(-W * 0.5f - 40f, -H * 0.5f - 30f);
            sheet.localRotation = Quaternion.Euler(0f, 0f, -1.6f);
            AddImage(sheet, "Shadow", ChildrensMap(), new Color(0f, 0f, 0f, 0.35f), new Vector2(12f, -16f), new Vector2(W, H)).raycastTarget = false;
            var paper = AddImage(sheet, "Paper", ChildrensMap(), Color.white, Vector2.zero, new Vector2(W, H));
            paper.raycastTarget = false;
            paper.color = Color.Lerp(Color.white, new Color(0.88f, 0.84f, 0.76f, 0.75f), config.mapFadeAmount);

            // The children's labels, in their own hands: the narrator's careful capitals, Someone's big red ones.
            Color pencil = new Color(0.30f, 0.29f, 0.31f);
            Label(sheet, "BUS", 188f, 712f, 30f, pencil, 2f);
            Label(sheet, "MRS PELLS", 78f, 664f, 30f, pencil, -1f);
            Label(sheet, "MRS HOLLIS", 640f, 716f, 30f, pencil, 3f);
            Label(sheet, "post", 452f, 652f, 26f, pencil, -4f);
            Label(sheet, "park", 1110f, 105f, 30f, pencil, 1f);
            Label(sheet, "OUR TREE", 1030f, 450f, 50f, new Color(0.80f, 0.24f, 0.16f), -5f);
            Label(sheet, "start here", 170f, 590f, 26f, pencil, -6f);
            Label(sheet, "this way ...", 560f, 450f, 26f, pencil, -14f);
            Label(sheet, "SCHOOL", 330f, 140f, 32f, pencil, -2f);
            Label(sheet, "ducks", 760f, 120f, 28f, new Color(0.30f, 0.46f, 0.66f), 6f);

            // Tape at two corners, holding it to the desk.
            Image tapeLeft = AddImage(sheet, "Tape", Tape(), Color.white, new Vector2(-30f, H - 30f), new Vector2(150f, 56f));
            tapeLeft.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 38f);
            Image tapeRight = AddImage(sheet, "Tape", Tape(), Color.white, new Vector2(W - 110f, H - 20f), new Vector2(150f, 56f));
            tapeRight.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -34f);

            if (config.guideVisible)
            {
                // The way, gone over faintly with dots, the way a grown-up would show a child.
                var guide = new GameObject("Guide", typeof(RectTransform));
                guide.transform.SetParent(sheet, false);
                Stretch((RectTransform)guide.transform);
                Sprite dot = EnsureSprite("UI/Disc", 128, 128, 128f, (u, v) => InCircle(u * 128f, v * 128f, 64f, 64f, 63f) ? Color.white : Color.clear);
                for (int i = 1; i < config.route.Count; i++)
                {
                    Vector2 a = config.route[i - 1], b = config.route[i];
                    float length = Vector2.Distance(a, b);
                    for (float along = 0f; along < length; along += 20f)
                    {
                        Image d = AddImage(guide.transform, "Dot", dot, new Color(0.35f, 0.33f, 0.36f, 0.55f), Vector2.Lerp(a, b, along / length) - new Vector2(3.5f, 3.5f), new Vector2(7f, 7f));
                        d.raycastTarget = false;
                    }
                }
            }

            var lines = new GameObject("Lines", typeof(RectTransform));
            lines.transform.SetParent(sheet, false);
            Stretch((RectTransform)lines.transform);

            // The pencil: its point is the pen, so its pivot is at the point.
            Image pen = AddImage(sheet, "Pencil", Pencil(), Color.white, config.route[0], new Vector2(40f, 200f));
            pen.rectTransform.pivot = new Vector2(0.5f, 0f);
            pen.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -28f);
            pen.raycastTarget = false;

            // The sticky note: how close the line is, as a pencil-shaded bar with a red mark at the target, and the time.
            var note = new GameObject("Note", typeof(RectTransform));
            note.transform.SetParent(root.transform, false);
            var noteRect = (RectTransform)note.transform;
            noteRect.anchorMin = noteRect.anchorMax = new Vector2(1f, 1f);
            noteRect.pivot = new Vector2(1f, 1f);
            noteRect.anchoredPosition = new Vector2(-70f, -50f);
            noteRect.sizeDelta = new Vector2(300f, 300f);
            noteRect.localRotation = Quaternion.Euler(0f, 0f, 3f);
            AddImage(note.transform, "Paper", StickyNote(), Color.white, Vector2.zero, new Vector2(300f, 300f));
            MenuArt.Text(note.transform, "HowClose", "how close", MenuArt.Hand(), 40f, MenuArt.InkColour, TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, new Vector2(30f, 210f), new Vector2(250f, 50f));
            AddImage(note.transform, "BarOutline", white, new Color(0.3f, 0.29f, 0.31f, 0.7f), new Vector2(30f, 166f), new Vector2(240f, 34f));
            AddImage(note.transform, "BarPaper", StickyNote(), Color.white, new Vector2(33f, 169f), new Vector2(234f, 28f));
            Image fill = AddImage(note.transform, "MeterFill", GraphiteStroke(), new Color(0.30f, 0.29f, 0.31f, 0.85f), new Vector2(33f, 169f), new Vector2(234f, 28f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0f;
            AddImage(note.transform, "Tick", white, MenuArt.RedInk, new Vector2(33f + 234f * config.accuracyToWin - 2f, 158f), new Vector2(4f, 50f));
            MenuArt.Text(note.transform, "TimeLabel", "time", MenuArt.Hand(), 34f, MenuArt.InkColour, TextAlignmentOptions.Left,
                Vector2.zero, Vector2.zero, new Vector2(30f, 70f), new Vector2(120f, 50f));
            TMP_Text timer = MenuArt.Text(note.transform, "Timer", "45", MenuArt.Serif(), 64f, MenuArt.RedInk, TextAlignmentOptions.Right,
                Vector2.zero, Vector2.zero, new Vector2(150f, 50f), new Vector2(120f, 80f));
            if (!config.hasLossState)
                note.SetActive(false);

            TMP_Text hint = MenuArt.Text(root.transform, "Hint", "hold E to draw — follow the way to the tree", MenuArt.Hand(), 38f,
                new Color(0.99f, 0.95f, 0.87f), TextAlignmentOptions.Center, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1200f, 60f));
            TMP_Text result = MenuArt.Text(root.transform, "Result", string.Empty, MenuArt.Hand(), 96f, MenuArt.RedInk, TextAlignmentOptions.Center,
                centre, centre, new Vector2(0f, 40f), new Vector2(1000f, 140f), -4f);

            var hud = canvas.gameObject.AddComponent<MapTracingHud>();
            Set(hud, "minigame", minigame);
            Set(hud, "root", root);
            Set(hud, "sheet", sheet);
            Set(hud, "lines", (RectTransform)lines.transform);
            Set(hud, "pencil", pen.rectTransform);
            Set(hud, "meterFill", fill);
            Set(hud, "timer", timer);
            Set(hud, "hint", hint);
            Set(hud, "result", result);
            Set(hud, "lineSprite", GraphiteStroke());
            Set(hud, "lineColor", new Color(0.26f, 0.25f, 0.28f, 0.92f));
            if (!config.hasLossState)
                Set(hud, "showVerdict", false);

            Set(minigame, "sheet", sheet);
            return minigame;
        }
    }
}
