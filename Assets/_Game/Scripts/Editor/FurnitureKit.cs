using Leaving.World;
using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Furniture with shape and a life lived around it. The rooms were furnished with single blocks (a wardrobe was a
    /// box, a chair two slabs), so they read as flat. Each piece here is built from its real parts: panelled doors with
    /// knobs, drawers with pulls, chairs with legs and slatted backs, a table with an apron and turned legs, a bed made
    /// up with a pillow and a quilt hanging over the side. Small things say someone lives here (books leaning, a mug, a
    /// jumper on a chair, pans on a rail), soft contact shadows sit everything on the floor and against the wall, and a
    /// few things move: dust in the lamplight, curtains and a pendant stirring (Sway).
    /// <para>Positions are local to the room; the camera looks along +Z, so a piece's front face is at its centre Z
    /// minus half its depth.</para>
    /// </summary>
    internal static class FurnitureKit
    {
        static Material Metal() => EnsureMaterial("DarkMetal", new Color(0.20f, 0.21f, 0.24f));
        static Material Brass() => EnsureMaterial("Brass", new Color(0.78f, 0.62f, 0.30f));

        static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Vector3 euler = default)
        {
            GameObject part = AddPrimitive(parent, name, type, position, scale, material);
            if (euler != default)
                part.transform.localRotation = Quaternion.Euler(euler);
            return part;
        }

        /// <summary>A material a little darker than another, for panel shadows and trim.</summary>
        static Material Darker(Material material, string name, float amount = 0.78f)
        {
            Color colour = PaintKit.BaseColour(material) * amount;
            colour.a = 1f;
            return EnsureMaterial(name, colour);
        }

        /// <summary>
        /// A material that used to paint its panels on (the "Panels" texture) now has real panelled fronts, so it is
        /// plain paint: the panels show by their bevels.
        /// </summary>
        static void PlainGrain(Material wood)
        {
            Texture current = wood.GetTexture("_BaseMap");
            if (current == null || (current.name != "Surface_Panels" && current.name != "Surface_WoodGrain"))
                return;
            wood.SetTexture("_BaseMap", null);
            UnityEditor.EditorUtility.SetDirty(wood);
        }

        // ---------------------------------------------------------------- pieces

        /// <summary>
        /// A panelled door or drawer front on a front face at frontZ: the board, a shadow line round an inset panel,
        /// and a knob (or a pull, for a drawer). knobSide: -1 left, 1 right, 0 centre.
        /// </summary>
        internal static void PanelFront(Transform parent, Vector2 centre, Vector2 size, float frontZ, Material wood, int knobSide, bool drawer = false)
        {
            PlainGrain(wood);
            Material shadow = Darker(wood, wood.name + "_Shadow");
            Part(parent, "Front", PrimitiveType.Cube, new Vector3(centre.x, centre.y, frontZ - 0.01f), new Vector3(size.x - 0.02f, size.y - 0.02f, 0.02f), wood);
            float inset = Mathf.Min(size.x, size.y) * 0.14f;
            float w = size.x - inset * 2f, h = size.y - inset * 2f;
            // The panel's shadowed bevel: four thin strips round the inset.
            Part(parent, "Bevel", PrimitiveType.Cube, new Vector3(centre.x, centre.y + h * 0.5f, frontZ - 0.025f), new Vector3(w, 0.018f, 0.01f), shadow);
            Part(parent, "Bevel", PrimitiveType.Cube, new Vector3(centre.x, centre.y - h * 0.5f, frontZ - 0.025f), new Vector3(w, 0.018f, 0.01f), shadow);
            Part(parent, "Bevel", PrimitiveType.Cube, new Vector3(centre.x - w * 0.5f, centre.y, frontZ - 0.025f), new Vector3(0.018f, h, 0.01f), shadow);
            Part(parent, "Bevel", PrimitiveType.Cube, new Vector3(centre.x + w * 0.5f, centre.y, frontZ - 0.025f), new Vector3(0.018f, h, 0.01f), shadow);
            if (drawer)
            {
                Part(parent, "Pull", PrimitiveType.Cube, new Vector3(centre.x, centre.y, frontZ - 0.045f), new Vector3(Mathf.Min(0.2f, size.x * 0.4f), 0.035f, 0.025f), Brass());
                return;
            }
            float kx = centre.x + knobSide * (size.x * 0.5f - inset * 0.55f);
            Part(parent, "Knob", PrimitiveType.Sphere, new Vector3(kx, centre.y, frontZ - 0.04f), Vector3.one * 0.055f, Brass());
        }

        /// <summary>A wardrobe: carcass, a cornice along the top, a plinth, two panelled doors and little feet.</summary>
        internal static void Wardrobe(Transform parent, Vector3 foot, Vector3 size, Material wood)
        {
            var root = Group(parent, "Wardrobe", foot);
            Material trim = Darker(wood, "WardrobeTrim", 0.72f);
            float front = -size.z * 0.5f;
            Part(root, "Carcass", PrimitiveType.Cube, new Vector3(0f, size.y * 0.5f + 0.08f, 0f), new Vector3(size.x, size.y, size.z), wood);
            Part(root, "Cornice", PrimitiveType.Cube, new Vector3(0f, size.y + 0.12f, -0.03f), new Vector3(size.x + 0.12f, 0.1f, size.z + 0.08f), trim);
            Part(root, "Plinth", PrimitiveType.Cube, new Vector3(0f, 0.12f, -0.02f), new Vector3(size.x + 0.04f, 0.12f, size.z + 0.03f), trim);
            foreach (float x in new[] { -0.42f, 0.42f })
                Part(root, "Foot", PrimitiveType.Cube, new Vector3(x * size.x, 0.03f, front + 0.08f), new Vector3(0.08f, 0.06f, 0.08f), trim);
            float doorW = (size.x - 0.06f) * 0.5f, doorH = size.y - 0.3f;
            PanelFront(root, new Vector2(-doorW * 0.5f, size.y * 0.5f + 0.12f), new Vector2(doorW, doorH), front, wood, 1);
            PanelFront(root, new Vector2(doorW * 0.5f, size.y * 0.5f + 0.12f), new Vector2(doorW, doorH), front, wood, -1);
            ContactShadow(parent, foot, size.x * 1.15f, size.z * 1.3f);
            WallShade(parent, new Vector3(foot.x, 0f, foot.z + size.z * 0.5f + 0.02f), size.x * 1.25f, size.y * 0.9f);
        }

        /// <summary>A desk: overhanging top, a pedestal of three drawers with pulls, a slim leg at the other end and a back rail.</summary>
        internal static void Desk(Transform parent, Vector3 centre, Vector3 size, Material wood)
        {
            var root = Group(parent, "Desk", centre);
            float h = size.y, front = -size.z * 0.5f;
            Part(root, "Top", PrimitiveType.Cube, new Vector3(0f, h - 0.03f, 0f), new Vector3(size.x, 0.06f, size.z), wood);
            Part(root, "TopEdge", PrimitiveType.Cube, new Vector3(0f, h - 0.065f, front + 0.01f), new Vector3(size.x, 0.02f, 0.02f), Darker(wood, "DeskEdge"));
            float pedestalW = size.x * 0.32f, pedestalX = size.x * 0.5f - pedestalW * 0.5f - 0.03f;
            Part(root, "Pedestal", PrimitiveType.Cube, new Vector3(pedestalX, (h - 0.06f) * 0.5f, 0.02f), new Vector3(pedestalW, h - 0.06f, size.z - 0.06f), wood);
            float drawerH = (h - 0.12f) / 3f;
            for (int i = 0; i < 3; i++)
                PanelFront(root, new Vector2(pedestalX, 0.05f + drawerH * (i + 0.5f)), new Vector2(pedestalW - 0.04f, drawerH - 0.02f), front + 0.05f, wood, 0, true);
            Part(root, "Leg", PrimitiveType.Cube, new Vector3(-size.x * 0.5f + 0.06f, (h - 0.06f) * 0.5f, front + 0.08f), new Vector3(0.06f, h - 0.06f, 0.06f), wood);
            Part(root, "Leg", PrimitiveType.Cube, new Vector3(-size.x * 0.5f + 0.06f, (h - 0.06f) * 0.5f, -front - 0.08f), new Vector3(0.06f, h - 0.06f, 0.06f), wood);
            Part(root, "Apron", PrimitiveType.Cube, new Vector3(-pedestalW * 0.5f, h - 0.12f, front + 0.06f), new Vector3(size.x - pedestalW - 0.1f, 0.08f, 0.03f), wood);
            ContactShadow(parent, centre, size.x * 1.1f, size.z * 1.2f);
        }

        /// <summary>A kitchen or bedroom chair: four legs, a seat (and cushion), and a back of three slats under a top rail.</summary>
        internal static void Chair(Transform parent, Vector3 foot, Material wood, Material cushion, float width = 0.55f, float backSide = 1f)
        {
            var root = Group(parent, "Chair", foot);
            float seat = 0.48f, half = width * 0.5f - 0.03f;
            foreach (float x in new[] { -half, half })
                foreach (float z in new[] { -half, half })
                    Part(root, "Leg", PrimitiveType.Cube, new Vector3(x, seat * 0.5f, z), new Vector3(0.045f, seat, 0.045f), wood);
            Part(root, "Stretcher", PrimitiveType.Cube, new Vector3(0f, 0.16f, -half), new Vector3(width - 0.06f, 0.03f, 0.03f), wood);
            Part(root, "Seat", PrimitiveType.Cube, new Vector3(0f, seat, 0f), new Vector3(width, 0.05f, width), wood);
            if (cushion != null)
                Part(root, "Cushion", PrimitiveType.Cube, new Vector3(0f, seat + 0.05f, 0f), new Vector3(width - 0.08f, 0.06f, width - 0.08f), cushion);
            // The back: two uprights carrying three slats and a curved top rail.
            float backZ = backSide * half;
            foreach (float x in new[] { -half, half })
                Part(root, "Upright", PrimitiveType.Cube, new Vector3(x, seat + 0.42f, backZ), new Vector3(0.045f, 0.84f, 0.045f), wood);
            for (int i = -1; i <= 1; i++)
                Part(root, "Slat", PrimitiveType.Cube, new Vector3(i * width * 0.22f, seat + 0.4f, backZ), new Vector3(0.05f, 0.5f, 0.025f), wood);
            Part(root, "TopRail", PrimitiveType.Cube, new Vector3(0f, seat + 0.78f, backZ), new Vector3(width, 0.09f, 0.04f), wood);
            ContactShadow(parent, foot, width * 1.2f, width * 1.2f);
        }

        /// <summary>A kitchen table: top with a lip, an apron rail under it, and four turned legs (stacked rings).</summary>
        internal static void Table(Transform parent, Vector3 centre, Vector3 size, Material wood)
        {
            var root = Group(parent, "Table", centre);
            float h = size.y;
            Part(root, "Top", PrimitiveType.Cube, new Vector3(0f, h - 0.04f, 0f), new Vector3(size.x, 0.08f, size.z), wood);
            Part(root, "Apron", PrimitiveType.Cube, new Vector3(0f, h - 0.14f, 0f), new Vector3(size.x - 0.16f, 0.12f, size.z - 0.16f), Darker(wood, "TableApron", 0.85f));
            float lx = size.x * 0.5f - 0.12f, lz = size.z * 0.5f - 0.12f;
            foreach (float x in new[] { -lx, lx })
                foreach (float z in new[] { -lz, lz })
                {
                    Part(root, "Leg", PrimitiveType.Cylinder, new Vector3(x, (h - 0.2f) * 0.5f, z), new Vector3(0.07f, (h - 0.2f) * 0.5f, 0.07f), wood);
                    Part(root, "Turn", PrimitiveType.Sphere, new Vector3(x, h * 0.55f, z), new Vector3(0.11f, 0.08f, 0.11f), wood);
                    Part(root, "Turn", PrimitiveType.Sphere, new Vector3(x, h * 0.2f, z), new Vector3(0.1f, 0.06f, 0.1f), wood);
                    Part(root, "Foot", PrimitiveType.Cylinder, new Vector3(x, 0.03f, z), new Vector3(0.09f, 0.03f, 0.09f), wood);
                }
            ContactShadow(parent, centre, size.x * 1.1f, size.z * 1.2f);
        }

        /// <summary>
        /// A fridge with a freezer door over the main door, chrome handles, a little grille and feet, in plain enamel
        /// (the old one wore a blotchy metal texture).
        /// </summary>
        internal static void Fridge(Transform parent, Vector3 foot, Vector3 size, Material enamel)
        {
            enamel.SetTexture("_BaseMap", null);
            UnityEditor.EditorUtility.SetDirty(enamel);
            var root = Group(parent, "FridgeBody", foot);
            float front = -size.z * 0.5f;
            Material seam = Darker(enamel, "FridgeSeam", 0.6f);
            Material chrome = EnsureMaterial("Chrome", new Color(0.80f, 0.82f, 0.84f));
            Part(root, "Body", PrimitiveType.Cube, new Vector3(0f, size.y * 0.5f + 0.06f, 0f), new Vector3(size.x, size.y, size.z), enamel);
            Part(root, "Top", PrimitiveType.Cube, new Vector3(0f, size.y + 0.07f, 0f), new Vector3(size.x - 0.04f, 0.04f, size.z - 0.04f), enamel);
            float split = size.y * 0.72f + 0.06f;
            Part(root, "DoorSeam", PrimitiveType.Cube, new Vector3(0f, split, front - 0.005f), new Vector3(size.x - 0.04f, 0.02f, 0.01f), seam);
            Part(root, "Handle", PrimitiveType.Cube, new Vector3(size.x * 0.36f, split - 0.35f, front - 0.04f), new Vector3(0.04f, 0.45f, 0.04f), chrome);
            Part(root, "Handle", PrimitiveType.Cube, new Vector3(size.x * 0.36f, split + 0.18f, front - 0.04f), new Vector3(0.04f, 0.22f, 0.04f), chrome);
            Part(root, "Grille", PrimitiveType.Cube, new Vector3(0f, 0.14f, front - 0.005f), new Vector3(size.x * 0.8f, 0.1f, 0.01f), seam);
            foreach (float x in new[] { -0.4f, 0.4f })
                Part(root, "Foot", PrimitiveType.Cylinder, new Vector3(x * size.x, 0.03f, front + 0.08f), new Vector3(0.06f, 0.03f, 0.06f), Metal());
            ContactShadow(parent, foot, size.x * 1.15f, size.z * 1.25f);
            WallShade(parent, new Vector3(foot.x, 0f, foot.z + size.z * 0.5f + 0.02f), size.x * 1.3f, size.y * 0.95f);
        }

        /// <summary>
        /// A made bed on its iron frame: mattress, sheet turned down, a soft pillow, a check quilt hanging over the near
        /// side and a folded blanket at the foot. Head at headX, foot at footX.
        /// </summary>
        internal static void MadeBed(Transform parent, float headX, float footX, float z, Material quilt, Material blanket)
        {
            float mid = (headX + footX) * 0.5f, length = Mathf.Abs(footX - headX) - 0.1f, dir = Mathf.Sign(footX - headX);
            Material sheet = EnsureMaterial("Linen", new Color(0.92f, 0.90f, 0.84f));
            Part(parent, "Mattress", PrimitiveType.Cube, new Vector3(mid, 0.56f, z), new Vector3(length, 0.18f, 1.2f), sheet);
            Part(parent, "Quilt", PrimitiveType.Cube, new Vector3(mid + dir * 0.2f, 0.68f, z - 0.02f), new Vector3(length - 0.4f, 0.08f, 1.3f), quilt);
            // Over the near side the quilt hangs down most of the way to the floor, and folds back at the pillow end.
            Part(parent, "QuiltDrop", PrimitiveType.Cube, new Vector3(mid + dir * 0.2f, 0.47f, z - 0.66f), new Vector3(length - 0.4f, 0.42f, 0.04f), quilt);
            Part(parent, "SheetTurn", PrimitiveType.Cube, new Vector3(headX + dir * 0.75f, 0.72f, z - 0.02f), new Vector3(0.22f, 0.05f, 1.28f), sheet);
            Part(parent, "Pillow", PrimitiveType.Sphere, new Vector3(headX + dir * 0.36f, 0.74f, z + 0.05f), new Vector3(0.5f, 0.2f, 0.95f), sheet);
            Part(parent, "Blanket", PrimitiveType.Cube, new Vector3(footX - dir * 0.35f, 0.76f, z - 0.02f), new Vector3(0.42f, 0.09f, 1.32f), blanket);
            Part(parent, "BlanketFold", PrimitiveType.Cube, new Vector3(footX - dir * 0.35f, 0.62f, z - 0.68f), new Vector3(0.42f, 0.3f, 0.05f), blanket);
            ContactShadow(parent, new Vector3(mid, 0f, z), length * 1.05f, 1.5f);
        }

        // ---------------------------------------------------------------- the clutter of a life

        /// <summary>Books standing on a shelf, different heights and colours, the last few leaning.</summary>
        internal static void Books(Transform parent, Vector3 start, int count, int seed)
        {
            var random = new System.Random(seed);
            Color[] covers = { new Color(0.55f, 0.20f, 0.18f), new Color(0.22f, 0.32f, 0.42f), new Color(0.30f, 0.42f, 0.28f),
                new Color(0.72f, 0.58f, 0.32f), new Color(0.40f, 0.26f, 0.36f), new Color(0.80f, 0.74f, 0.62f) };
            float x = start.x;
            for (int i = 0; i < count; i++)
            {
                float w = 0.04f + (float)random.NextDouble() * 0.04f, h = 0.18f + (float)random.NextDouble() * 0.1f;
                bool leaning = i >= count - 2;
                Material cover = EnsureMaterial("BookCover" + i % covers.Length, covers[(i + seed) % covers.Length]);
                float tilt = leaning ? -14f - 6f * (i - count + 2) : 0f;
                Part(parent, "Book", PrimitiveType.Cube, new Vector3(x + w * 0.5f + (leaning ? h * 0.15f : 0f), start.y + h * 0.5f, start.z), new Vector3(w, h, 0.16f), cover,
                    new Vector3(0f, 0f, tilt));
                x += w + (leaning ? 0.04f : 0.004f);
            }
        }

        /// <summary>A mug with a handle.</summary>
        internal static void Mug(Transform parent, Vector3 foot, Color colour)
        {
            Material glaze = EnsureMaterial("Mug_" + ColorUtility.ToHtmlStringRGB(colour), colour);
            Part(parent, "Mug", PrimitiveType.Cylinder, foot + new Vector3(0f, 0.06f, 0f), new Vector3(0.09f, 0.06f, 0.09f), glaze);
            Part(parent, "MugHandle", PrimitiveType.Cube, foot + new Vector3(0.06f, 0.065f, 0f), new Vector3(0.03f, 0.07f, 0.015f), glaze);
            Part(parent, "Tea", PrimitiveType.Cylinder, foot + new Vector3(0f, 0.115f, 0f), new Vector3(0.075f, 0.004f, 0.075f), EnsureMaterial("TeaBrown", new Color(0.42f, 0.24f, 0.12f)));
        }

        /// <summary>A knitted jumper hung over a chair back: the body draped, a sleeve hanging.</summary>
        internal static void DrapedJumper(Transform parent, Vector3 chairBackTop, Color colour)
        {
            Material wool = EnsureMaterial("Jumper_" + ColorUtility.ToHtmlStringRGB(colour), colour);
            Part(parent, "JumperBack", PrimitiveType.Cube, chairBackTop + new Vector3(0f, -0.2f, 0.03f), new Vector3(0.46f, 0.42f, 0.04f), wool);
            Part(parent, "JumperFront", PrimitiveType.Cube, chairBackTop + new Vector3(0.02f, -0.16f, -0.05f), new Vector3(0.44f, 0.34f, 0.04f), wool, new Vector3(0f, 0f, 3f));
            Part(parent, "JumperFold", PrimitiveType.Cylinder, chairBackTop + new Vector3(0f, 0.01f, -0.01f), new Vector3(0.08f, 0.24f, 0.08f), wool, new Vector3(0f, 0f, 90f));
            Part(parent, "Sleeve", PrimitiveType.Cube, chairBackTop + new Vector3(0.24f, -0.34f, -0.06f), new Vector3(0.09f, 0.48f, 0.05f), wool, new Vector3(0f, 0f, -8f));
        }

        /// <summary>A pair of slippers on the floor, one a little turned.</summary>
        internal static void Slippers(Transform parent, Vector3 foot, Color colour)
        {
            Material felt = EnsureMaterial("Slipper_" + ColorUtility.ToHtmlStringRGB(colour), colour);
            Part(parent, "Slipper", PrimitiveType.Sphere, foot + new Vector3(-0.09f, 0.04f, 0f), new Vector3(0.28f, 0.08f, 0.12f), felt);
            Part(parent, "Slipper", PrimitiveType.Sphere, foot + new Vector3(0.12f, 0.04f, -0.06f), new Vector3(0.28f, 0.08f, 0.12f), felt, new Vector3(0f, 22f, 0f));
        }

        /// <summary>A bowl of fruit: apples and an orange or two.</summary>
        internal static void FruitBowl(Transform parent, Vector3 foot)
        {
            Material bowl = EnsureMaterial("BowlBlue", new Color(0.36f, 0.48f, 0.62f));
            Part(parent, "Bowl", PrimitiveType.Sphere, foot + new Vector3(0f, 0.05f, 0f), new Vector3(0.36f, 0.14f, 0.36f), bowl);
            Color[] fruit = { new Color(0.72f, 0.16f, 0.12f), new Color(0.90f, 0.52f, 0.14f), new Color(0.56f, 0.62f, 0.20f), new Color(0.78f, 0.20f, 0.14f) };
            Vector3[] at = { new Vector3(-0.07f, 0.13f, 0f), new Vector3(0.07f, 0.13f, 0.02f), new Vector3(0f, 0.14f, -0.06f), new Vector3(0.01f, 0.2f, 0.01f) };
            for (int i = 0; i < at.Length; i++)
                Part(parent, "Fruit", PrimitiveType.Sphere, foot + at[i], Vector3.one * 0.11f, EnsureMaterial("Fruit" + i, fruit[i]));
        }

        /// <summary>A rail on the wall with pans and a ladle hanging from it.</summary>
        internal static void PanRail(Transform parent, Vector3 centre, float wallZ)
        {
            Material copper = EnsureMaterial("Copper", new Color(0.72f, 0.42f, 0.26f));
            Part(parent, "Rail", PrimitiveType.Cylinder, new Vector3(centre.x, centre.y, wallZ - 0.08f), new Vector3(0.025f, 0.5f, 0.025f), Metal(), new Vector3(0f, 0f, 90f));
            float[] xs = { -0.3f, 0f, 0.3f };
            float[] sizes = { 0.24f, 0.3f, 0.2f };
            for (int i = 0; i < xs.Length; i++)
            {
                float x = centre.x + xs[i];
                Part(parent, "Hook", PrimitiveType.Cube, new Vector3(x, centre.y - 0.06f, wallZ - 0.09f), new Vector3(0.012f, 0.1f, 0.012f), Metal());
                if (i == 1)
                {
                    Part(parent, "Ladle", PrimitiveType.Cube, new Vector3(x, centre.y - 0.28f, wallZ - 0.1f), new Vector3(0.025f, 0.36f, 0.015f), Metal());
                    Part(parent, "LadleBowl", PrimitiveType.Sphere, new Vector3(x, centre.y - 0.48f, wallZ - 0.1f), new Vector3(0.1f, 0.07f, 0.08f), Metal());
                    continue;
                }
                Part(parent, "PanHandle", PrimitiveType.Cube, new Vector3(x, centre.y - 0.2f, wallZ - 0.1f), new Vector3(0.03f, 0.22f, 0.02f), Metal());
                Part(parent, "Pan", PrimitiveType.Cylinder, new Vector3(x, centre.y - 0.31f - sizes[i] * 0.5f, wallZ - 0.11f), new Vector3(sizes[i], 0.03f, sizes[i]), copper,
                    new Vector3(90f, 0f, 0f));
            }
        }

        /// <summary>Jars of different sizes in a row, glass with something in them, lids on.</summary>
        internal static void Jars(Transform parent, Vector3 start, int count, int seed)
        {
            var random = new System.Random(seed);
            Color[] contents = { new Color(0.86f, 0.80f, 0.62f), new Color(0.56f, 0.32f, 0.18f), new Color(0.82f, 0.56f, 0.22f), new Color(0.40f, 0.48f, 0.28f) };
            float x = start.x;
            for (int i = 0; i < count; i++)
            {
                float r = 0.09f + (float)random.NextDouble() * 0.05f, h = 0.12f + (float)random.NextDouble() * 0.1f;
                Part(parent, "Jar", PrimitiveType.Cylinder, new Vector3(x + r, start.y + h * 0.5f, start.z), new Vector3(r * 2f, h * 0.5f, r * 2f),
                    EnsureMaterial("JarContents" + (i + seed) % contents.Length, contents[(i + seed) % contents.Length]));
                Part(parent, "Lid", PrimitiveType.Cylinder, new Vector3(x + r, start.y + h + 0.015f, start.z), new Vector3(r * 2.1f, 0.015f, r * 2.1f), Brass());
                x += r * 2f + 0.03f;
            }
        }

        /// <summary>A coat hanging from a hook on a door: shoulders, the body, a sleeve.</summary>
        internal static void HangingCoat(Transform parent, Vector3 hook, Color colour)
        {
            Material wool = EnsureMaterial("Coat_" + ColorUtility.ToHtmlStringRGB(colour), colour);
            Part(parent, "CoatHook", PrimitiveType.Cube, hook, new Vector3(0.06f, 0.06f, 0.08f), Brass());
            Part(parent, "CoatShoulders", PrimitiveType.Sphere, hook + new Vector3(0f, -0.12f, -0.04f), new Vector3(0.44f, 0.16f, 0.12f), wool);
            Part(parent, "CoatBody", PrimitiveType.Cube, hook + new Vector3(0f, -0.55f, -0.04f), new Vector3(0.42f, 0.8f, 0.08f), wool);
            Part(parent, "CoatHem", PrimitiveType.Cube, hook + new Vector3(0f, -0.98f, -0.04f), new Vector3(0.48f, 0.12f, 0.08f), wool);
            Part(parent, "CoatSleeve", PrimitiveType.Cube, hook + new Vector3(0.18f, -0.5f, -0.1f), new Vector3(0.1f, 0.62f, 0.07f), Darker(wool, "Coat_" + ColorUtility.ToHtmlStringRGB(colour) + "_Shadow", 0.85f));
        }

        // ---------------------------------------------------------------- light and shadow

        static Sprite SoftEllipse() => EnsureSprite("Background/ContactShadow", 128, 64, 64f, (u, v) =>
        {
            float dx = (u - 0.5f) * 2f, dy = (v - 0.5f) * 2f;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            float alpha = Mathf.Clamp01(1f - d);
            return new Color(0f, 0f, 0f, alpha * alpha * 0.55f);
        });

        static Sprite WallGradient() => EnsureSprite("Background/WallShade", 64, 128, 128f, (u, v) =>
        {
            float edge = Mathf.Clamp01(1f - Mathf.Abs(u - 0.5f) * 2f);
            float up = Mathf.Clamp01(1f - v);
            return new Color(0f, 0f, 0f, Mathf.SmoothStep(0f, 1f, edge) * up * up * 0.4f);
        });

        /// <summary>A soft dark ellipse on the floor under a piece, so it sits on the boards instead of floating.</summary>
        internal static void ContactShadow(Transform parent, Vector3 foot, float width, float depth)
        {
            SpriteRenderer shadow = AddSprite(parent, "ContactShadow", SoftEllipse());
            // The sprite's pivot is its bottom edge, which lies nearest the camera: start half its depth in front.
            shadow.transform.localPosition = new Vector3(foot.x, 0.025f, foot.z - depth * 0.5f);
            shadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // The sprite is two units by one.
            shadow.transform.localScale = new Vector3(width * 0.5f, depth, 1f);
            shadow.sortingOrder = -20;
        }

        /// <summary>A soft shadow on the wall behind a tall piece, darkest at the floor.</summary>
        internal static void WallShade(Transform parent, Vector3 foot, float width, float height)
        {
            SpriteRenderer shade = AddSprite(parent, "WallShade", WallGradient());
            // The sprite's pivot is its bottom edge: it stands on the floor.
            shade.transform.localPosition = new Vector3(foot.x, 0f, foot.z);
            // The sprite is half a unit wide and one tall.
            shade.transform.localScale = new Vector3(width * 2f, height, 1f);
            shade.sortingOrder = -21;
        }

        /// <summary>
        /// Dust drifting in the light under a lamp: a few dozen faint motes, slowly wandering, fading in and out.
        /// </summary>
        internal static void DustMotes(Transform parent, Vector3 centre, Vector3 size, Color tint)
        {
            var dust = new GameObject("DustMotes");
            dust.transform.SetParent(parent, false);
            dust.transform.localPosition = centre;
            var system = dust.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.duration = 10f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.03f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.startColor = new Color(tint.r, tint.g, tint.b, 0.6f);
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.gravityModifier = -0.002f;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 5f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.06f;
            noise.frequency = 0.25f;
            noise.scrollSpeed = 0.1f;
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = dust.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = DustMaterial();
            renderer.sortingOrder = 8;
            system.Play();
        }

        static Material DustMaterial()
        {
            const string path = Root + "/Art/Materials/DustMote.mat";
            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;
            material = new Material(Shader.Find("Sprites/Default"));
            Sprite dot = EnsureSprite("Background/DustMote", 32, 32, 32f, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d));
            });
            material.mainTexture = dot.texture;
            UnityEditor.AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Makes something rock slowly about its pivot (Sway).</summary>
        internal static void AddSway(GameObject target, float degrees, float period, float phase)
        {
            var sway = target.AddComponent<Sway>();
            Set(sway, "degrees", degrees);
            Set(sway, "period", period);
            Set(sway, "phase", phase);
        }

        static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }
    }
}
