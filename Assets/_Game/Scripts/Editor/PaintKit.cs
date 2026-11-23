using System.Collections.Generic;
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

        /// <summary>
        /// A painted thing's tint under the chapter's light, always opaque. Callers darken a colour with
        /// <c>colour * 0.8f</c>, which scales alpha too and left canopies, hedges and grass see-through.
        /// </summary>
        static Color Painted(Color colour)
        {
            colour *= SceneLight;
            colour.a = 1f;
            return colour;
        }

        // ---------------------------------------------------------------- foliage

        const int CanopyVariants = 6;

        /// <summary>
        /// A canopy shape one unit square, pivot at its bottom centre, painted the way illustrators block in foliage:
        /// a crown of leaf clumps, each lit from the upper left in three or four solid values with a ragged, leafy
        /// line between light and shadow; leaf-tipped edges and a few stray leaves; gaps where the sky and a branch
        /// show through; a contact shadow where a front clump overlaps one behind; a little cool light bounced into
        /// the deepest shadow. Near white, so a tint gives it its colour.
        /// </summary>
        static Sprite Canopy(int variant)
        {
            variant = Mathf.Abs(variant) % CanopyVariants;
            CanopyShape shape = CanopyShapes[variant] ??= new CanopyShape(variant);
            return EnsureSprite($"Background/Canopy{variant}", 384, 384, 384f, (u, v) => shape.Paint(u, v));
        }

        static readonly CanopyShape[] CanopyShapes = new CanopyShape[CanopyVariants];

        sealed class CanopyShape
        {
            // Each clump: centre, radii, front-to-back order (higher draws over lower), leaf count round its edge.
            readonly Vector2[] centres;
            readonly Vector2[] radii;
            readonly float[] order;
            readonly float[] phase;
            readonly int[] tips;
            readonly Vector3[] holes;      // x, y, radius
            readonly Vector4[] strays;     // x, y, angle, size
            readonly int variant;

            internal CanopyShape(int variant)
            {
                this.variant = variant;
                var random = new System.Random(211 + variant * 37);
                float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                int count = 9 + variant % 3 * 2;
                centres = new Vector2[count];
                radii = new Vector2[count];
                order = new float[count];
                phase = new float[count];
                tips = new int[count];
                // A crown: a big top clump, clumps around its shoulders, flatter ones hanging lower.
                centres[0] = new Vector2(0.5f + Next(-0.04f, 0.04f), 0.6f);
                radii[0] = new Vector2(Next(0.2f, 0.24f), Next(0.18f, 0.22f));
                order[0] = 0.5f;
                for (int i = 1; i < count; i++)
                {
                    float angle = Mathf.Lerp(-0.25f, 1.25f, (i - 1f) / (count - 2f)) * Mathf.PI + Next(-0.2f, 0.2f);
                    float reach = Next(0.17f, 0.26f);
                    centres[i] = new Vector2(0.5f + Mathf.Cos(angle) * reach * 1.15f, 0.48f + Mathf.Sin(angle) * reach * 0.9f - (Mathf.Sin(angle) < 0f ? 0.04f : 0f));
                    float size = Next(0.11f, 0.17f);
                    radii[i] = new Vector2(size * Next(1f, 1.3f), size * Next(0.8f, 1f));
                    // Lower clumps sit in front, upper ones behind, with some randomness.
                    order[i] = 1f - centres[i].y + Next(-0.15f, 0.15f);
                }
                for (int i = 0; i < count; i++)
                {
                    phase[i] = Next(0f, 6.28f);
                    tips[i] = 11 + random.Next(9);
                }
                holes = new Vector3[2 + variant % 2];
                for (int i = 0; i < holes.Length; i++)
                    holes[i] = new Vector3(Next(0.3f, 0.7f), Next(0.3f, 0.52f), Next(0.025f, 0.045f));
                strays = new Vector4[14];
                for (int i = 0; i < strays.Length; i++)
                {
                    float angle = Next(-0.3f, 1.3f) * Mathf.PI;
                    strays[i] = new Vector4(0.5f + Mathf.Cos(angle) * Next(0.36f, 0.45f), 0.47f + Mathf.Sin(angle) * Next(0.32f, 0.42f), Next(0f, 6.28f), Next(0.016f, 0.026f));
                }
            }

            /// <summary>How far inside clump i the point is: 1 at the centre, 0 at its leafy edge, negative outside.</summary>
            float Inside(int i, float u, float v)
            {
                float dx = (u - centres[i].x) / radii[i].x, dy = (v - centres[i].y) / radii[i].y;
                float angle = Mathf.Atan2(dy, dx);
                // The edge is made of leaf tips: pointed bumps all the way round, a little uneven.
                float bump = Mathf.Pow(Mathf.Abs(Mathf.Sin(angle * tips[i] * 0.5f + phase[i])), 0.55f);
                float edge = 0.9f + 0.12f * bump + 0.05f * Mathf.Sin(angle * 3f + phase[i]);
                return 1f - Mathf.Sqrt(dx * dx + dy * dy) / edge;
            }

            static bool InLeaf(float u, float v, float x, float y, float angle, float size)
            {
                float c = Mathf.Cos(angle), s = Mathf.Sin(angle);
                float lx = ((u - x) * c + (v - y) * s) / size, ly = (-(u - x) * s + (v - y) * c) / size;
                // A pointed leaf: a lens shape.
                return Mathf.Abs(lx) < 1f && Mathf.Abs(ly) < (1f - lx * lx) * 0.45f;
            }

            internal Color Paint(float u, float v)
            {
                // Which clump is in front here.
                int front = -1;
                float frontInside = 0f;
                for (int i = 0; i < centres.Length; i++)
                {
                    float inside = Inside(i, u, v);
                    if (inside > 0f && (front < 0 || order[i] > order[front]))
                    {
                        front = i;
                        frontInside = inside;
                    }
                }

                if (front < 0)
                {
                    // Stray leaves just off the edge.
                    foreach (Vector4 leaf in strays)
                        if (InLeaf(u, v, leaf.x, leaf.y, leaf.z, leaf.w))
                            return Grey(0.82f + 0.1f * Mathf.Sign(leaf.y - 0.5f));
                    return Color.clear;
                }

                // Gaps in the foliage, with a branch crossing them.
                foreach (Vector3 hole in holes)
                {
                    float hx = (u - hole.x) / hole.z, hy = (v - hole.y) / (hole.z * 0.8f);
                    float r = hx * hx + hy * hy + (Noise(u, v, 40, 40, 300 + variant) - 0.5f) * 0.9f;
                    if (r < 1f)
                    {
                        float branch = Mathf.Abs((v - hole.y) - (u - hole.x) * 0.7f);
                        return branch < 0.006f ? new Color(0.28f, 0.22f, 0.2f, 1f) : Color.clear;
                    }
                }

                // Light: a dome for each clump, lit from the upper left and front.
                Vector2 c = centres[front], r2 = radii[front];
                float nx = (u - c.x) / r2.x, ny = (v - c.y) / r2.y;
                float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                float light = -0.45f * nx + 0.62f * ny + 0.64f * nz;
                // A ragged, leafy terminator: noise at leaf scale breaks the line between values.
                light += (Noise(u, v, 34, 34, 400 + variant) - 0.5f) * 0.42f + (Noise(u, v, 90, 90, 401 + variant) - 0.5f) * 0.16f;
                float value = light > 0.62f ? 1f : light > 0.3f ? 0.84f : light > 0f ? 0.68f : 0.55f;

                // The whole crown shades itself toward the bottom.
                value *= Mathf.Lerp(0.82f, 1f, Mathf.Clamp01((v - 0.18f) / 0.5f));

                // A contact shadow where this clump overlaps one behind it.
                for (int i = 0; i < centres.Length; i++)
                    if (order[i] > order[front] && Inside(i, u, v) > -0.06f && Inside(i, u, v) <= 0f)
                    {
                        value *= 0.8f;
                        break;
                    }
                // Just inside the clump's own edge, the leaves turn away: slightly darker on the shadow side.
                if (frontInside < 0.08f && light < 0.3f)
                    value *= 0.9f;

                // A few bright leaves where the light comes through.
                if (light > 0.75f && Noise(u, v, 70, 70, 500 + variant) > 0.8f)
                    value = 1.06f;

                Color colour = Grey(value);
                // Cool light bounced into the deepest shadow.
                if (value < 0.58f)
                    colour = Color.Lerp(colour, new Color(0.52f, 0.58f, 0.72f), 0.35f);
                return colour;
            }

            static Color Grey(float value) => new Color(Mathf.Min(value, 1f), Mathf.Min(value, 1f), Mathf.Min(value * 0.98f, 1f), 1f);
        }

        /// <summary>
        /// A bush or hedge standing on the ground at the given foot. The canopy shapes' leaves start 12 to 19 percent
        /// of the way up, so the shape is sunk by that much; placed by its centre, a bush hovers with daylight under it.
        /// </summary>
        internal static SpriteRenderer AddBush(Transform parent, string name, Vector3 foot, float width, float height, Color colour, int variant) =>
            AddCanopy(parent, name, foot + Vector3.up * height * (0.5f - LeafStart), width, height, colour, variant);

        /// <summary>How far up a canopy shape its leaves begin, as a fraction of its height (the highest of the six).</summary>
        internal const float LeafStart = 0.19f;

        /// <summary>A painted canopy, its centre at the given position, tinted by colour and the chapter's light.</summary>
        internal static SpriteRenderer AddCanopy(Transform parent, string name, Vector3 centre, float width, float height, Color colour, int variant)
        {
            SpriteRenderer canopy = AddSprite(parent, name, Canopy(variant));
            canopy.transform.localPosition = centre - Vector3.up * height * 0.5f;
            canopy.transform.localScale = new Vector3(width, height, 1f);
            canopy.color = Painted(colour);
            canopy.gameObject.isStatic = true;
            return canopy;
        }

        internal static Color BaseColour(Material material) =>
            material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor") : material.color;

        // ---------------------------------------------------------------- trunks and limbs

        /// <summary>
        /// A tree trunk, pivot at its foot: a gesture with a little lean and twist, a root flare where it meets the
        /// ground, lit from the left in three blocky values, bark in rough vertical strokes and a couple of knots, and
        /// three limbs forking at the top to disappear into the canopy. Near white; the tint gives it its colour.
        /// </summary>
        internal static Sprite Trunk() => EnsureSprite("Background/Trunk", 320, 640, 160f, (u, v) =>
        {
            float best = -1f, across = 0f, along = 0f;
            void Limb(float ax, float ay, float bx, float by, float ra, float rb, float bend)
            {
                var a = new Vector2(ax, ay);
                Vector2 ab = new Vector2(bx, by) - a;
                var p = new Vector2(u, v);
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                // A slight curve along the limb.
                Vector2 normal = new Vector2(-ab.y, ab.x).normalized;
                Vector2 axis = a + ab * t + normal * Mathf.Sin(t * Mathf.PI) * bend;
                float radius = Mathf.Lerp(ra, rb, t);
                float signed = Vector2.Dot(p - axis, normal) / radius;
                // True distance to the axis, so a limb ends at its ends instead of running on as a strip.
                float inside = 1f - (p - axis).magnitude / radius;
                if (inside > best && inside > 0f)
                {
                    best = inside;
                    across = -signed * Mathf.Sign(normal.x == 0f ? 1f : normal.x);
                    along = t;
                }
            }
            // Trunk (leaning a touch), root flare, then three limbs.
            float flare = 0.2f * Mathf.Exp(-v * 16f);
            Limb(0.5f, 0f, 0.47f, 0.72f, 0.15f + flare, 0.08f, 0.02f);
            Limb(0.36f, 0f, 0.46f, 0.1f, 0.07f, 0.04f, 0f);
            Limb(0.64f, 0f, 0.54f, 0.08f, 0.06f, 0.04f, 0f);
            // The crown's limbs fork upward, staying close to the trunk (the side limbs are separate sprites).
            Limb(0.47f, 0.66f, 0.3f, 1f, 0.065f, 0.025f, -0.02f);
            Limb(0.48f, 0.68f, 0.68f, 0.99f, 0.06f, 0.022f, 0.02f);
            Limb(0.47f, 0.7f, 0.5f, 1f, 0.05f, 0.018f, 0.015f);
            if (best <= 0f)
                return Color.clear;

            // Lit from the left: three blocky values with a rough edge between them.
            float light = 0.5f - across * 0.5f + (Noise(u, v, 30, 90, 610) - 0.5f) * 0.25f;
            float value = light > 0.62f ? 0.98f : light > 0.32f ? 0.8f : 0.62f;
            // Bark: long rough vertical strokes.
            float bark = Noise(u, v, 48, 10, 611);
            if (bark < 0.3f)
                value *= 0.82f;
            else if (bark > 0.78f && light > 0.4f)
                value *= 1.08f;
            // Knots.
            foreach (Vector3 knot in new[] { new Vector3(0.44f, 0.36f, 0.025f), new Vector3(0.53f, 0.55f, 0.02f) })
            {
                float kx = (u - knot.x) / knot.z, ky = (v - knot.y) / (knot.z * 1.6f);
                float r = kx * kx + ky * ky;
                if (r < 1f)
                    value = r < 0.45f ? 0.45f : value * 1.1f;
            }
            // A darker line along the silhouette, the way a brush leaves it.
            if (best < 0.08f)
                value *= 0.78f;
            // Shade under the canopy.
            value *= Mathf.Lerp(1f, 0.78f, Ramp(0.55f, 0.9f, v));
            value = Mathf.Min(value, 1f);
            return new Color(value, value * 0.98f, value * 0.96f, 1f);
        });

        /// <summary>A painted trunk with its limbs, foot at the given position, tinted by bark colour and the light.</summary>
        internal static SpriteRenderer AddTrunk(Transform parent, string name, Vector3 foot, float width, float height, Color bark)
        {
            SpriteRenderer trunk = AddSprite(parent, name, Trunk());
            trunk.transform.localPosition = foot;
            trunk.transform.localScale = new Vector3(width / 2f, height / 4f, 1f);
            trunk.color = Painted(bark);
            trunk.gameObject.isStatic = true;
            return trunk;
        }

        /// <summary>A side limb leaning up and out to the right, with two twigs; pivot at its base. Flip x for the left.</summary>
        internal static Sprite Limb() => EnsureSprite("Background/Limb", 384, 256, 128f, (u, v) =>
        {
            var p = new Vector2(u, v);
            float best = -1f, across = 0f;
            void Segment(Vector2 a, Vector2 b, float ra, float rb)
            {
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                Vector2 normal = new Vector2(-ab.y, ab.x).normalized;
                float radius = Mathf.Lerp(ra, rb, t);
                float signed = Vector2.Dot(p - (a + ab * t), normal) / radius;
                float inside = 1f - (p - (a + ab * t)).magnitude / radius;
                if (inside > best && inside > 0f)
                {
                    best = inside;
                    across = signed;
                }
            }
            Segment(new Vector2(0.5f, 0.02f), new Vector2(0.8f, 0.6f), 0.07f, 0.035f);
            Segment(new Vector2(0.8f, 0.6f), new Vector2(0.97f, 0.95f), 0.035f, 0.015f);
            Segment(new Vector2(0.66f, 0.3f), new Vector2(0.58f, 0.75f), 0.025f, 0.01f);
            Segment(new Vector2(0.84f, 0.68f), new Vector2(0.98f, 0.62f), 0.02f, 0.008f);
            if (best <= 0f)
                return Color.clear;
            float value = across > 0.2f ? 0.95f : across > -0.4f ? 0.78f : 0.6f;
            if (Noise(u, v, 40, 20, 612) < 0.3f)
                value *= 0.85f;
            if (best < 0.12f)
                value *= 0.8f;
            return new Color(value, value * 0.98f, value * 0.96f, 1f);
        });

        internal static SpriteRenderer AddLimb(Transform parent, string name, Vector3 basePosition, float width, float height, bool left, Color bark)
        {
            SpriteRenderer limb = AddSprite(parent, name, Limb());
            limb.transform.localPosition = basePosition;
            limb.transform.localScale = new Vector3((left ? -1f : 1f) * width / 3f, height / 2f, 1f);
            limb.color = Painted(bark);
            limb.gameObject.isStatic = true;
            return limb;
        }

        // ---------------------------------------------------------------- fallen leaves

        const int LeafPileVariants = 3;

        /// <summary>
        /// A heap of fallen leaves, pivot at its bottom centre, in full colour: built from a few hundred overlapping
        /// maple leaves of different colours and sizes, each with its vein, the ones underneath and lower down in
        /// shadow, a dark shadow under the heap and loose leaves scattered round its foot.
        /// </summary>
        internal static Sprite LeafPile(int variant)
        {
            variant = Mathf.Abs(variant) % LeafPileVariants;
            LeafHeap heap = LeafHeaps[variant] ??= new LeafHeap(variant);
            return EnsureSprite($"Background/LeafPile{variant}", 512, 256, 256f, (u, v) => heap.Paint(u, v));
        }

        static readonly LeafHeap[] LeafHeaps = new LeafHeap[LeafPileVariants];

        sealed class LeafHeap
        {
            static readonly Color[] Colours =
            {
                new Color(0.80f, 0.25f, 0.13f), new Color(0.91f, 0.50f, 0.16f), new Color(0.93f, 0.70f, 0.24f),
                new Color(0.62f, 0.36f, 0.18f), new Color(0.95f, 0.80f, 0.36f), new Color(0.72f, 0.20f, 0.12f)
            };
            const int CellsX = 16, CellsY = 8;
            readonly List<int>[] cells = new List<int>[CellsX * CellsY];
            readonly List<Vector4> leaves = new List<Vector4>();   // x, y (in a 2:1 box, y 0..0.5), angle, size
            readonly List<Color> colours = new List<Color>();
            readonly List<float> depth = new List<float>();

            static float Mound(float x) => 0.36f * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow((x - 0.5f) / 0.42f, 2f)), 0.75f);

            internal LeafHeap(int variant)
            {
                for (int i = 0; i < cells.Length; i++)
                    cells[i] = new List<int>();
                var random = new System.Random(731 + variant * 13);
                float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
                // Inside first (deep, dark), then the surface, then loose leaves round the foot: painted in that order.
                for (int i = 0; i < 420; i++)
                {
                    float x, y, d;
                    if (i < 380)
                    {
                        x = Next(0.1f, 0.9f);
                        float top = Mound(x);
                        if (top < 0.02f) { i--; continue; }
                        float fraction = i < 200 ? Next(0f, 0.85f) : Next(0.75f, 1.02f);
                        y = 0.02f + top * fraction;
                        d = 1f - fraction;
                    }
                    else
                    {
                        x = Next(0.02f, 0.98f);
                        if (Mound(x) > 0.05f) x = x < 0.5f ? Next(0.02f, 0.12f) : Next(0.88f, 0.98f);
                        y = Next(0.01f, 0.05f);
                        d = 0.1f;
                    }
                    Add(new Vector4(x, y, Next(0f, 6.28f), Next(0.022f, 0.042f)), Colours[random.Next(Colours.Length)], d);
                }
            }

            void Add(Vector4 leaf, Color colour, float d)
            {
                int index = leaves.Count;
                leaves.Add(leaf);
                colours.Add(colour);
                depth.Add(d);
                float reach = leaf.w * 1.1f;
                int x0 = Mathf.FloorToInt((leaf.x - reach) * CellsX), x1 = Mathf.FloorToInt((leaf.x + reach) * CellsX);
                int y0 = Mathf.FloorToInt((leaf.y - reach) * 2f * CellsY), y1 = Mathf.FloorToInt((leaf.y + reach) * 2f * CellsY);
                for (int cx = Mathf.Max(0, x0); cx <= Mathf.Min(CellsX - 1, x1); cx++)
                    for (int cy = Mathf.Max(0, y0); cy <= Mathf.Min(CellsY - 1, y1); cy++)
                        cells[cy * CellsX + cx].Add(index);
            }

            /// <summary>A maple leaf: five pointed lobes round a centre, a short stem; returns -1 outside, else distance to its vein.</summary>
            static float InMaple(float x, float y, Vector4 leaf)
            {
                float c = Mathf.Cos(leaf.z), s = Mathf.Sin(leaf.z);
                float lx = ((x - leaf.x) * c + (y - leaf.y) * s) / leaf.w, ly = (-(x - leaf.x) * s + (y - leaf.y) * c) / leaf.w;
                float r = Mathf.Sqrt(lx * lx + ly * ly), angle = Mathf.Atan2(ly, lx);
                float lobe = 0.5f + 0.5f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 2.5f)), 1.6f);
                bool stem = Mathf.Abs(lx) < 0.06f && ly < 0f && ly > -1.15f;
                if (r > lobe && !stem)
                    return -1f;
                return Mathf.Min(Mathf.Abs(lx), Mathf.Abs(ly - lx * 0.8f) * 0.8f);
            }

            internal Color Paint(float u, float v)
            {
                float y = v * 0.5f;
                int cx = Mathf.Clamp(Mathf.FloorToInt(u * CellsX), 0, CellsX - 1), cy = Mathf.Clamp(Mathf.FloorToInt(v * CellsY), 0, CellsY - 1);
                List<int> candidates = cells[cy * CellsX + cx];
                for (int k = candidates.Count - 1; k >= 0; k--)
                {
                    int i = candidates[k];
                    float vein = InMaple(u, y, leaves[i]);
                    if (vein < 0f)
                        continue;
                    Color colour = colours[i];
                    // Deeper leaves are in shadow; the lower part of the heap darker still.
                    float shade = Mathf.Lerp(1.05f, 0.5f, depth[i]) * Mathf.Lerp(0.8f, 1f, Mathf.Clamp01(y / 0.25f));
                    if (vein < 0.05f)
                        shade *= 0.78f;
                    // Each leaf is lit on its upper side.
                    float lx = u - leaves[i].x, ly = y - leaves[i].y;
                    shade *= 1f + Mathf.Clamp(ly / leaves[i].w, -1f, 1f) * 0.08f - Mathf.Clamp(lx / leaves[i].w, -1f, 1f) * 0.04f;
                    return new Color(Mathf.Clamp01(colour.r * shade), Mathf.Clamp01(colour.g * shade), Mathf.Clamp01(colour.b * shade), 1f);
                }
                // The heap's shadow on the ground.
                float sx = (u - 0.5f) / 0.5f, sy = (y - 0.015f) / 0.04f;
                if (sx * sx + sy * sy < 1f)
                    return new Color(0.1f, 0.06f, 0.04f, 0.35f * (1f - sx * sx - sy * sy));
                return Color.clear;
            }
        }

        /// <summary>A heap of fallen leaves standing on the ground at the given foot position.</summary>
        internal static SpriteRenderer AddLeafPile(Transform parent, string name, Vector3 foot, float width, int variant, Color tint)
        {
            SpriteRenderer pile = AddSprite(parent, name, LeafPile(variant));
            pile.transform.localPosition = foot;
            pile.transform.localScale = new Vector3(width / 2f, width / 2f, 1f);
            pile.color = Painted(tint);
            pile.gameObject.isStatic = true;
            return pile;
        }

        // ---------------------------------------------------------------- grass and distance

        /// <summary>A tuft of long grass, pivot at its foot: a fan of curved, tapering blades in a few values.</summary>
        internal static Sprite GrassTuft() => EnsureSprite("Background/GrassTuft", 256, 192, 256f, (u, v) =>
        {
            var random = new System.Random(77);
            for (int i = 0; i < 26; i++)
            {
                float rootX = 0.5f + ((float)random.NextDouble() - 0.5f) * 0.4f;
                float lean = ((float)random.NextDouble() - 0.5f) * 0.9f + (rootX - 0.5f) * 1.2f;
                float height = 0.45f + (float)random.NextDouble() * 0.5f;
                float value = 0.6f + (float)random.NextDouble() * 0.45f;
                if (v > height)
                    continue;
                float t = v / height;
                float x = rootX + lean * t * t * 0.35f;
                float width = 0.022f * (1f - t) + 0.002f;
                if (Mathf.Abs(u - x) < width)
                    return new Color(value, value, value * 0.92f, 1f);
            }
            return Color.clear;
        });

        /// <summary>
        /// A child's bicycle side-on, pivot at the bottom centre, two units wide at scale one: spoked wheels with dark
        /// tyres, a blue diamond frame, a grey fork, a brown saddle and upturned bars. Painted in its own colours.
        /// </summary>
        internal static Sprite Bicycle() => EnsureSprite("Background/Bicycle", 512, 320, 256f, (u, v) =>
        {
            // Work in units: the canvas is 2 wide and 1.25 high.
            var p = new Vector2(u * 2f, v * 1.25f);
            float Segment(Vector2 a, Vector2 b)
            {
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                return Vector2.Distance(p, a + ab * t);
            }

            Color tyre = new Color(0.16f, 0.15f, 0.16f), spoke = new Color(0.72f, 0.72f, 0.74f);
            Color blue = new Color(0.26f, 0.42f, 0.62f), metal = new Color(0.58f, 0.58f, 0.6f), leather = new Color(0.36f, 0.22f, 0.16f);
            Vector2 rear = new Vector2(0.5f, 0.36f), front = new Vector2(1.5f, 0.36f);
            Vector2 crank = new Vector2(0.95f, 0.38f), seat = new Vector2(0.8f, 0.8f), head = new Vector2(1.32f, 0.8f), headLow = new Vector2(1.36f, 0.66f);

            // Nearest things first: saddle, bars, frame, fork, chainring, then the wheels behind them.
            if (Segment(new Vector2(0.68f, 0.88f), new Vector2(0.9f, 0.87f)) < 0.035f)
                return leather;
            if (Segment(new Vector2(1.24f, 0.93f), new Vector2(1.42f, 0.9f)) < 0.022f || Segment(head, new Vector2(1.31f, 0.92f)) < 0.018f
                || Segment(seat, new Vector2(0.79f, 0.87f)) < 0.016f)
                return metal * 0.8f;
            float frame = Mathf.Min(Mathf.Min(Segment(seat, crank), Segment(seat, head)), Mathf.Min(Segment(headLow, crank), Segment(head, headLow)));
            frame = Mathf.Min(frame, Mathf.Min(Segment(rear, crank), Segment(rear, seat)));
            if (frame < 0.026f)
                return frame < 0.012f ? blue * 1.12f : blue;
            if (Segment(headLow, front) < 0.018f)
                return metal;
            float toCrank = Vector2.Distance(p, crank);
            if (toCrank < 0.085f && toCrank > 0.06f || toCrank < 0.025f)
                return metal * 0.7f;

            foreach (Vector2 hub in new[] { rear, front })
            {
                Vector2 d = p - hub;
                float r = d.magnitude;
                if (r > 0.3f && r < 0.345f)
                    return tyre;
                if (r > 0.285f && r <= 0.3f)
                    return metal;
                if (r < 0.03f)
                    return metal * 0.7f;
                if (r < 0.285f)
                {
                    // Twelve spokes.
                    float angle = Mathf.Atan2(d.y, d.x) / (Mathf.PI * 2f) * 12f;
                    if (Mathf.Abs(angle - Mathf.Round(angle)) * (Mathf.PI * 2f / 12f) * r < 0.005f)
                        return spoke;
                }
            }
            return Color.clear;
        });

        /// <summary>The bicycle standing side-on with its wheels on the ground at the given point.</summary>
        internal static SpriteRenderer AddBicycle(Transform parent, string name, Vector3 foot, float scale, bool flip)
        {
            SpriteRenderer bicycle = AddSprite(parent, name, Bicycle());
            bicycle.transform.localPosition = foot;
            bicycle.transform.localScale = new Vector3(flip ? -scale : scale, scale, 1f);
            bicycle.color = Painted(Color.white);
            bicycle.gameObject.isStatic = true;
            return bicycle;
        }

        internal static SpriteRenderer AddGrassTuft(Transform parent, Vector3 foot, float size, Color colour, bool flip)
        {
            SpriteRenderer tuft = AddSprite(parent, "GrassTuft", GrassTuft());
            tuft.transform.localPosition = foot;
            tuft.transform.localScale = new Vector3(flip ? -size : size, size, 1f);
            tuft.color = Painted(colour);
            tuft.gameObject.isStatic = true;
            return tuft;
        }

        // ---------------------------------------------------------------- field props

        /// <summary>A repeatable pseudo-random value in 0..1 from two integers and a seed, for the field props.</summary>
        static float FieldNoise(int a, int b, int seed)
        {
            unchecked
            {
                uint h = (uint)(a * 374761393 + b * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }

        /// <summary>
        /// One layer of standing wheat: stalks in cells across the strip, each leaning a little with a fat ear on top.
        /// Returns the value (grey, 0 to 1) of the stalk or ear at this pixel, or a negative number if there is none.
        /// </summary>
        static float WheatLayer(float x, float v, float cell, int seed, float lowest, float highest, float lit)
        {
            int index = Mathf.FloorToInt(x / cell);
            float best = -1f;
            float bestHeight = -1f;
            for (int k = index - 1; k <= index + 1; k++)
            {
                float height = Mathf.Lerp(lowest, highest, FieldNoise(k, 0, seed));
                float root = (k + 0.5f) * cell + (FieldNoise(k, 1, seed) - 0.5f) * cell * 0.6f;
                float lean = (FieldNoise(k, 2, seed) - 0.5f) * 0.05f * 1024f;
                float centre = root + lean * (v / height) * (v / height);
                float across = Mathf.Abs(x - centre);
                float earBottom = height - 0.2f;
                bool ear = v > earBottom && v < height && across < cell * 0.5f * (1f - Mathf.Abs((v - earBottom - 0.09f) / 0.12f) * 0.55f);
                bool stalk = v <= earBottom && across < cell * 0.17f;
                if ((ear || stalk) && height > bestHeight)
                {
                    bestHeight = height;
                    float value = lit * (ear ? 1f : 0.78f);
                    if (x < centre)
                        value += 0.08f;
                    else if (ear)
                        value -= 0.06f;
                    if (ear && v > height - 0.04f)
                        value *= 0.85f;
                    best = Mathf.Clamp01(value);
                }
            }
            return best;
        }

        /// <summary>
        /// A strip of standing wheat, 1024 by 192 pixels, pivot at the bottom centre: three ranks of stalks (dark behind,
        /// light in front) topped with fat ears, standing on a dense dark mass so no daylight shows at the foot. Near
        /// white and grey, so a golden tint colours it; the ragged ear line against the sky is what reads at a distance.
        /// </summary>
        static Sprite WheatBand() => EnsureSprite("Background/WheatBand", 1024, 192, 1024f, (u, v) =>
        {
            float x = u * 1024f;
            float front = WheatLayer(x, v, 9f, 11, 0.62f, 0.86f, 0.98f);
            if (front >= 0f)
                return new Color(front, front, front * 0.94f, 1f);
            float middle = WheatLayer(x + 4f, v, 11f, 23, 0.7f, 0.97f, 0.8f);
            if (middle >= 0f && v > 0.1f)
                return new Color(middle, middle, middle * 0.94f, 1f);
            float back = WheatLayer(x + 8f, v, 14f, 37, 0.78f, 1f, 0.62f);
            if (back >= 0f && v > 0.06f)
                return new Color(back, back, back * 0.94f, 1f);
            // The crop beneath the ears: stalk stems as dark streaks, reaching the ground.
            float crop = 0.5f - 0.1f * (1f - v) + (FieldNoise(Mathf.FloorToInt(x / 3f), 0, 5) - 0.5f) * 0.12f;
            float topOfCrop = 0.55f + 0.2f * FieldNoise(Mathf.FloorToInt(x / 18f), 3, 9);
            return v < topOfCrop ? new Color(crop, crop, crop * 0.92f, 1f) : Color.clear;
        });

        const int SheafVariants = 3;

        /// <summary>
        /// A stook of cut wheat, 256 square, pivot at the bottom centre. Each sheaf is a tapering bundle of straw bound
        /// with a dark band at the waist, ears splaying out above it, lit from the upper left in three flat values.
        /// Variant 0 is one sheaf, 1 two leaning together, 2 a stook of three. Near white so a straw tint colours it.
        /// </summary>
        static Sprite Sheaf(int variant)
        {
            variant = Mathf.Abs(variant) % SheafVariants;
            // Centre, lean, height, width, drawn back to front.
            Vector4[] sheaves = variant switch
            {
                0 => new[] { new Vector4(0.5f, 0f, 0.92f, 1f) },
                1 => new[] { new Vector4(0.36f, 0.12f, 0.9f, 0.82f), new Vector4(0.64f, -0.12f, 0.9f, 0.82f) },
                _ => new[] { new Vector4(0.28f, 0.08f, 0.72f, 0.7f), new Vector4(0.72f, -0.08f, 0.72f, 0.7f), new Vector4(0.5f, 0f, 0.94f, 0.82f) },
            };
            return EnsureSprite($"Background/Sheaf{variant}", 256, 256, 256f, (u, v) =>
            {
                for (int i = sheaves.Length - 1; i >= 0; i--)
                {
                    Vector4 s = sheaves[i];
                    float height = s.z;
                    if (v > height)
                        continue;
                    float t = v / height;
                    float centre = s.x + s.y * t * t * 0.7f;
                    float waist = 0.5f;
                    float halfWidth = t < waist
                        ? Mathf.Lerp(0.21f, 0.1f, t / waist)
                        : Mathf.Lerp(0.1f, 0.14f, Mathf.Sqrt((t - waist) / (1f - waist))) * (t > 0.94f ? 0.5f : 1f);
                    halfWidth *= s.w;
                    float edge = (FieldNoise(Mathf.FloorToInt(v * 60f), i, 4 + variant) - 0.5f) * 0.02f;
                    float across = (u - centre) / Mathf.Max(0.001f, halfWidth + edge);
                    if (Mathf.Abs(across) > 1f)
                        continue;
                    if (Mathf.Abs(across) > 0.88f)
                        return new Color(0.3f, 0.27f, 0.22f, 1f);
                    if (t > 0.44f && t < 0.54f)
                        return new Color(0.4f, 0.32f, 0.22f, 1f);
                    float streak = FieldNoise(Mathf.FloorToInt((u - centre) * 70f), i, 17) * 0.1f;
                    float value = across < -0.25f ? 1f : across < 0.35f ? 0.8f : 0.62f;
                    if (t > 0.6f && FieldNoise(Mathf.FloorToInt((u - centre) * 50f), 3, 8) > 0.55f)
                        value += 0.08f;
                    value = Mathf.Clamp01(value - streak);
                    return new Color(value, value, value * 0.93f, 1f);
                }
                return Color.clear;
            });
        }

        /// <summary>
        /// A round bale lying on its curved side, seen mostly side-on, 320 by 256 pixels (one unit wide, 0.8 high),
        /// pivot at the bottom centre with the roll resting on the bottom row. Its body is a wide rounded block of
        /// straw with streaks running along it and two bands of twine round it, lit from above in flat values with a
        /// dark underside where it sits on the stubble. The spiral end shows only as a narrow foreshortened ellipse at
        /// the right. An earlier version faced its spiral end at the hill and, from there, read as a dart target
        /// floating over the field. Near white, so a straw tint colours it.
        /// </summary>
        static Sprite RoundBale() => EnsureSprite("Background/RoundBale", 320, 256, 320f, (u, v) =>
        {
            float x = u * 320f, y = v * 256f;
            // The roll: axis across the sprite, radius 127 px so it touches the bottom row; both ends are ellipses
            // 40 px across, the far one hidden behind the body.
            const float radius = 127f, centreY = 127.5f, endHalfWidth = 20f, left = 30f, right = 290f, rim = 4f;
            float dy = y - centreY;
            if (Mathf.Abs(dy) > radius)
                return Color.clear;
            float across = Mathf.Sqrt(1f - (dy / radius) * (dy / radius));
            // Where the silhouette ends at this height: the far end bulges left, the near end right.
            float leftEdge = left - endHalfWidth * across, rightEdge = right + endHalfWidth * across;
            if (x < leftEdge || x > rightEdge)
                return Color.clear;
            bool outline = Mathf.Abs(dy) > radius - rim || x < leftEdge + rim || x > rightEdge - rim;

            // The near end face: a narrow ellipse with a few rings of the wound straw.
            float faceX = (x - right) / endHalfWidth, faceY = dy / radius;
            float face = Mathf.Sqrt(faceX * faceX + faceY * faceY);
            if (face < 1f && !outline)
            {
                if (face > 0.88f)
                    return new Color(0.3f, 0.27f, 0.22f, 1f);
                float ring = face * 4.5f - Mathf.Floor(face * 4.5f);
                float end = dy > radius * 0.2f ? 0.8f : 0.68f;
                if (ring < 0.18f)
                    end *= 0.7f;
                return new Color(end, end, end * 0.93f, 1f);
            }
            if (outline)
                return new Color(0.28f, 0.25f, 0.2f, 1f);

            // The body: lit along the top, mid on the side, shaded below, darkest where it sits on the ground.
            float t = dy / radius;
            float value = t > 0.45f ? 1f : t > -0.3f ? 0.84f : t > -0.82f ? 0.66f : 0.5f;
            // Straw streaks along the roll.
            float streak = FieldNoise(Mathf.FloorToInt(y / 5f), Mathf.FloorToInt(x / 37f), 61);
            if (streak > 0.72f)
                value *= 0.86f;
            // Two bands of twine round the roll; each curves with the cylinder like the end does.
            foreach (float band in new[] { 0.36f, 0.64f })
            {
                float bandX = Mathf.Lerp(left, right, band) + endHalfWidth * 0.5f * across;
                if (Mathf.Abs(x - bandX) < 2.5f)
                    value *= 0.62f;
            }
            return new Color(value, value, value * 0.93f, 1f);
        });

        /// <summary>
        /// A haystack, 256 square, pivot at the bottom centre: a squat bell of piled straw with a rounded top and a
        /// ragged outline, diagonal strokes of straw, a lit left, a mid face and a shaded right, and a dark skirt
        /// where it meets the ground. Near white, so a straw tint colours it.
        /// </summary>
        static Sprite Haystack() => EnsureSprite("Background/Haystack", 256, 256, 256f, (u, v) =>
        {
            const float top = 0.9f;
            if (v > top)
                return Color.clear;
            float t = v / top;
            float halfWidth = 0.47f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(t, 2.2f)));
            halfWidth += (FieldNoise(Mathf.FloorToInt(v * 70f), 1, 31) - 0.5f) * 0.02f * (0.4f + t);
            float across = (u - 0.5f) / Mathf.Max(0.001f, halfWidth);
            if (Mathf.Abs(across) > 1f)
                return Color.clear;
            if (Mathf.Abs(across) > 0.9f || t > 0.97f)
                return new Color(0.3f, 0.26f, 0.2f, 1f);
            // The light edge runs down the bell on a wavering diagonal.
            float terminator = -0.15f + t * 0.35f + (FieldNoise(Mathf.FloorToInt(v * 24f), 2, 33) - 0.5f) * 0.12f;
            float value = across < terminator - 0.35f ? 1f : across < terminator + 0.25f ? 0.82f : 0.62f;
            float stroke = (u * 38f + v * 26f) - Mathf.Floor(u * 38f + v * 26f);
            if (stroke < 0.16f)
                value *= 0.82f;
            if (t < 0.1f)
                value *= 0.7f;
            return new Color(value, value, value * 0.93f, 1f);
        });

        /// <summary>
        /// A run of post and rail fence, 1024 by 128 pixels, pivot at the bottom centre: eight stout posts with
        /// slanted tops and two rails, each lit from above, in near-white weathered wood that a tint colours.
        /// The posts reach the bottom row so the fence stands on the ground.
        /// </summary>
        static Sprite FenceRun() => EnsureSprite("Background/FenceRun", 1024, 128, 1024f, (u, v) =>
        {
            float x = u * 1024f;
            // Rails first: in front of the posts, top edge lit.
            foreach (float rail in new[] { 0.78f, 0.4f })
            {
                float into = (rail + 0.07f - v) / 0.14f;
                if (into >= 0f && into <= 1f)
                    return into < 0.3f ? new Color(0.95f, 0.93f, 0.88f, 1f) : into < 0.85f ? new Color(0.74f, 0.71f, 0.66f, 1f) : new Color(0.32f, 0.29f, 0.25f, 1f);
            }
            float post = (x % 128f) - 64f;
            int index = Mathf.FloorToInt(x / 128f);
            float topOfPost = 0.9f + (FieldNoise(index, 0, 41) - 0.5f) * 0.08f - Mathf.Clamp(post, -9f, 9f) * 0.002f;
            if (Mathf.Abs(post) < 9f && v < topOfPost)
            {
                if (post < -6f || v > topOfPost - 0.03f)
                    return post < -6f ? new Color(1f, 0.98f, 0.93f, 1f) : new Color(0.9f, 0.88f, 0.82f, 1f);
                return post < 3f ? new Color(0.78f, 0.75f, 0.7f, 1f) : new Color(0.5f, 0.47f, 0.42f, 1f);
            }
            return Color.clear;
        });

        /// <summary>A strip of wheat standing with its foot at the given point, <paramref name="width"/> and <paramref name="height"/> in metres.</summary>
        internal static SpriteRenderer AddWheatBand(Transform parent, Vector3 foot, float width, float height, Color tint)
        {
            SpriteRenderer band = AddSprite(parent, "WheatBand", WheatBand());
            band.transform.localPosition = foot;
            band.transform.localScale = new Vector3(width, height / 0.1875f, 1f);
            band.color = Painted(tint);
            band.gameObject.isStatic = true;
            return band;
        }

        /// <summary>A stook of sheaves, <paramref name="size"/> metres across; the variant follows the position.</summary>
        internal static SpriteRenderer AddSheaf(Transform parent, Vector3 foot, float size, Color tint)
        {
            SpriteRenderer sheaf = AddSprite(parent, "Sheaf", Sheaf(Mathf.Abs((int)(foot.x * 7f + foot.z * 3f)) % SheafVariants));
            sheaf.transform.localPosition = foot;
            sheaf.transform.localScale = new Vector3(size, size, 1f);
            sheaf.color = Painted(tint);
            sheaf.gameObject.isStatic = true;
            return sheaf;
        }

        /// <summary>A round bale lying on its side, <paramref name="size"/> metres long; it stands 0.8 of that high.</summary>
        internal static SpriteRenderer AddRoundBale(Transform parent, Vector3 foot, float size, Color tint)
        {
            SpriteRenderer bale = AddSprite(parent, "RoundBale", RoundBale());
            bale.transform.localPosition = foot;
            bale.transform.localScale = new Vector3(size, size, 1f);
            bale.color = Painted(tint);
            bale.gameObject.isStatic = true;
            return bale;
        }

        /// <summary>A haystack, <paramref name="size"/> metres across the sprite square.</summary>
        internal static SpriteRenderer AddHaystack(Transform parent, Vector3 foot, float size, Color tint)
        {
            SpriteRenderer stack = AddSprite(parent, "Haystack", Haystack());
            stack.transform.localPosition = foot;
            stack.transform.localScale = new Vector3(size, size, 1f);
            stack.color = Painted(tint);
            stack.gameObject.isStatic = true;
            return stack;
        }

        /// <summary>A post and rail fence <paramref name="length"/> metres long (posts stand an eighth of that high).</summary>
        internal static SpriteRenderer AddFenceRun(Transform parent, Vector3 foot, float length, Color tint)
        {
            SpriteRenderer fence = AddSprite(parent, "FenceRun", FenceRun());
            fence.transform.localPosition = foot;
            fence.transform.localScale = new Vector3(length, length, 1f);
            fence.color = Painted(tint);
            fence.gameObject.isStatic = true;
            return fence;
        }

        /// <summary>
        /// A long strip of distant woodland in silhouette, pivot at its bottom centre: rounded crowns of different
        /// heights with the odd taller tree and a few lighter tops. For ridges far away, tinted toward the haze.
        /// </summary>
        internal static Sprite Treeline() => EnsureSprite("Background/Treeline2", 2048, 128, 256f, (u, v) =>
        {
            // About 56 crowns along the strip, overlapping domes (sized for the strip once stretched over a ridge:
            // each a few metres across and a little less tall), with the odd taller tree.
            const int crowns = 56;
            float x = u * crowns;
            int i = Mathf.FloorToInt(x);
            float top = 0f;
            for (int k = i - 2; k <= i + 2; k++)
            {
                float h = 0.4f + 0.35f * Hash(k, 0, crowns, 1, 620) + (Hash(k, 0, crowns, 1, 621) > 0.92f ? 0.2f : 0f);
                float cx = k + 0.5f + (Hash(k, 0, crowns, 1, 622) - 0.5f) * 0.6f;
                float r = 0.9f + 0.6f * Hash(k, 0, crowns, 1, 623);
                float d = (x - cx) / r;
                if (Mathf.Abs(d) < 1f)
                    top = Mathf.Max(top, h - 0.3f * (1f - Mathf.Sqrt(1f - d * d)));
            }
            // The woods thin toward both ends of the strip.
            top *= Mathf.Clamp01(Mathf.Min(u, 1f - u) * 8f);
            if (v > top)
                return Color.clear;
            float value = v > top - 0.08f && Noise(u, v, 320, 8, 624) > 0.45f ? 1f : 0.88f;
            return new Color(value, value, value, 1f);
        });

        /// <summary>A soft horizontal band of haze, transparent at top and bottom.</summary>
        internal static Sprite HazeBand() => EnsureSprite("Background/Haze", 16, 128, 16f, (u, v) =>
            new Color(1f, 1f, 1f, Mathf.Sin(v * Mathf.PI) * Mathf.Sin(v * Mathf.PI)));

        /// <summary>A bird far off, wings up in a shallow V.</summary>
        internal static Sprite Bird() => EnsureSprite("Background/Bird", 64, 32, 64f, (u, v) =>
        {
            float x = (u - 0.5f) * 2f, wing = 0.35f + Mathf.Abs(x) * 0.45f - x * x * 0.2f;
            return Mathf.Abs(v - wing) < 0.07f * (1.2f - Mathf.Abs(x)) ? new Color(1f, 1f, 1f, 1f) : Color.clear;
        });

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
