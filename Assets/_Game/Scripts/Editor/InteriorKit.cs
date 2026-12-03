using Leaving.World;
using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// Furniture and fittings for the two rooms the game keeps coming back to: the narrator's room above Mrs Pell's
    /// shop, and Wren's kitchen. Every lamp here is built as one piece: the shade, a glowing bulb, a real light at the
    /// bulb in the same warm colour, and a soft painted cone where its light falls.
    /// </summary>
    internal static class InteriorKit
    {
        internal static readonly Color LampColour = new Color(1f, 0.82f, 0.56f);

        static Material Wood() => EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
        static Material DeskWood() => EnsureMaterial("DeskWood", new Color(0.52f, 0.36f, 0.24f));
        static Material Metal() => EnsureMaterial("DarkMetal", new Color(0.20f, 0.21f, 0.24f));
        static Material Bulb() => EnsureUnlitMaterial("LampBulb", new Color(1f, 0.92f, 0.72f));

        /// <summary>A real point light, warm, at a bulb.</summary>
        internal static Light AddBulbLight(Transform parent, Vector3 position, float range, float intensity, bool shadows)
        {
            var lightObject = new GameObject("BulbLight");
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.localPosition = position;
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = LampColour;
            light.range = range;
            light.intensity = intensity;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return light;
        }

        /// <summary>A desk lamp standing at a point on a surface: base, stem, angled shade, bulb, light and cone.</summary>
        internal static void AddDeskLamp(Transform parent, Vector3 foot)
        {
            var lamp = new GameObject("DeskLamp").transform;
            lamp.SetParent(parent, false);
            lamp.localPosition = foot;
            Material shade = EnsureMaterial("LampShade", new Color(0.86f, 0.62f, 0.30f));
            AddPrimitive(lamp, "Base", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.28f, 0.02f, 0.28f), Metal());
            AddPrimitive(lamp, "Stem", PrimitiveType.Cylinder, new Vector3(0f, 0.26f, 0f), new Vector3(0.035f, 0.24f, 0.035f), Metal());
            AddPrimitive(lamp, "Shade", PrimitiveType.Cylinder, new Vector3(0.06f, 0.52f, 0f), new Vector3(0.36f, 0.12f, 0.36f), shade)
                .transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            // The shade's lower rim glows where the bulb lights it from inside.
            AddPrimitive(lamp, "ShadeGlow", PrimitiveType.Cylinder, new Vector3(0.07f, 0.46f, 0f), new Vector3(0.34f, 0.02f, 0.34f),
                EnsureUnlitMaterial("LampShadeGlow", new Color(1.3f, 0.88f, 0.48f))).transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
            AddPrimitive(lamp, "Bulb", PrimitiveType.Sphere, new Vector3(0.07f, 0.44f, 0f), new Vector3(0.13f, 0.1f, 0.13f), Bulb());
            AddBulbLight(lamp, new Vector3(0.07f, 0.4f, -0.15f), 7f, 3.2f, false);
            PaintKit.AddLightCone(lamp, new Vector3(0.07f, 0.44f, -0.25f), 0.44f, 0.9f, new Color(LampColour.r, LampColour.g, LampColour.b, 0.8f));
        }

        /// <summary>A hanging lamp: flex, shade, bulb, light and a cone down to the floor. Returns the glowing parts.</summary>
        internal static (Renderer Bulb, Light Light, GameObject Cone) AddPendant(Transform parent, Vector3 bulb, float drop, bool lit)
        {
            // Hung from a mount at the ceiling, so it can turn very slightly on its flex.
            var mount = new GameObject("PendantMount").transform;
            mount.SetParent(parent, false);
            mount.localPosition = bulb + new Vector3(0f, 1.9f, 0f);
            FurnitureKit.AddSway(mount.gameObject, 0.9f, 4.6f, 0.2f);
            var pendant = new GameObject("Pendant").transform;
            pendant.SetParent(mount, false);
            pendant.localPosition = new Vector3(0f, -1.9f, 0f);
            Material shade = EnsureMaterial("LampShade", new Color(0.86f, 0.62f, 0.30f));
            AddPrimitive(pendant, "Flex", PrimitiveType.Cylinder, new Vector3(0f, 1f, 0f), new Vector3(0.02f, 0.9f, 0.02f), Metal());
            AddPrimitive(pendant, "Shade", PrimitiveType.Sphere, new Vector3(0f, 0.12f, 0f), new Vector3(0.7f, 0.32f, 0.7f), shade);
            GameObject bulbObject = AddPrimitive(pendant, "Bulb", PrimitiveType.Sphere, new Vector3(0f, -0.02f, 0f), new Vector3(0.16f, 0.14f, 0.16f),
                lit ? Bulb() : ValleyKit.DarkWindow());
            Light light = AddBulbLight(pendant, new Vector3(0f, -0.1f, -0.4f), 12f, 5f, false);
            light.enabled = lit;
            GameObject cone = PaintKit.AddLightCone(pendant, new Vector3(0f, -0.05f, -0.5f), drop, 3.4f, new Color(LampColour.r, LampColour.g, LampColour.b, 0.9f));
            cone.SetActive(lit);
            return (bulbObject.GetComponent<Renderer>(), light, cone);
        }

        /// <summary>Curtains either side of a window, on a rod. Centre and width are the window's.</summary>
        internal static void AddCurtains(Transform parent, float centreX, float centreY, float width, float height, float wallZ, Color colour)
        {
            Material curtain = EnsureMaterial("Curtain_" + ColorUtility.ToHtmlStringRGB(colour), colour);
            SurfaceKit.Apply(curtain, "Curtain");
            if (curtain.GetTexture("_BaseMap") == null)
            {
                curtain.SetTexture("_BaseMap", SurfaceKit.Texture("Weave"));
                curtain.SetFloat("_WorldScale", 2f);
            }
            AddPrimitive(parent, "CurtainRod", PrimitiveType.Cylinder, new Vector3(centreX, centreY + height * 0.5f + 0.18f, wallZ - 0.16f),
                new Vector3(0.04f, width * 0.5f + 0.5f, 0.04f), Metal()).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            float rodY = centreY + height * 0.5f + 0.18f;
            foreach (int side in new[] { -1, 1 })
            {
                float x = centreX + side * (width * 0.5f + 0.05f);
                // Each side hangs from the rod and stirs a little in the draught from the window.
                var hang = new GameObject("CurtainHang").transform;
                hang.SetParent(parent, false);
                hang.localPosition = new Vector3(x, rodY, wallZ - 0.14f);
                FurnitureKit.AddSway(hang.gameObject, 0.7f, 6.5f, side > 0 ? 0.37f : 0f);
                // Gathered: three soft folds side by side.
                for (int fold = 0; fold < 3; fold++)
                    AddPrimitive(hang, "Curtain", PrimitiveType.Cylinder, new Vector3((fold - 1) * 0.12f, centreY - 0.1f - rodY, -(fold % 2) * 0.03f),
                        new Vector3(0.16f, (height + 0.4f) * 0.5f, 0.1f), curtain);
            }
        }

        /// <summary>
        /// The view through a window, painted in four layers clipped to the glass and moved by WindowParallax as the
        /// camera moves, so it looks deep: the night sky with stars and the moon; a far ridge; the hill with its maple
        /// (and the valley house below it, lit or dark); and, just outside, a neighbour's roof, a bare branch and the
        /// top of a fence in silhouette.
        /// </summary>
        internal static void AddWindowView(Transform parent, string name, Vector3 centre, Vector2 size, Color sky, bool valleyLit, bool snow, bool showHouse = true)
        {
            const float slackX = 0.65f, slackY = 0.25f;
            float width = size.x + slackX * 2f, height = size.y + slackY * 2f;
            const int pixelsWide = 448;
            int pixelsHigh = Mathf.RoundToInt(pixelsWide * height / width);
            float ppu = pixelsWide / width;

            var root = new GameObject("WindowView");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = centre;

            // The glass: only what falls inside it shows.
            var mask = new GameObject("Glass").AddComponent<SpriteMask>();
            mask.transform.SetParent(root.transform, false);
            mask.sprite = EnsureSprite("Background/WindowMask", 8, 8, 8f, (u, v) => Color.white);
            mask.transform.localPosition = new Vector3(0f, -size.y * 0.5f, 0f);
            mask.transform.localScale = new Vector3(size.x, size.y, 1f);

            Color night = snow ? Color.Lerp(sky, new Color(0.7f, 0.72f, 0.82f), 0.3f) : sky;
            Color ridge = snow ? new Color(0.62f, 0.64f, 0.74f) : Color.Lerp(night * 0.6f, new Color(0.12f, 0.11f, 0.16f), 0.5f);
            Color land = snow ? new Color(0.80f, 0.82f, 0.90f) : new Color(0.13f, 0.11f, 0.15f);
            Color near = snow ? new Color(0.20f, 0.20f, 0.26f) : new Color(0.05f, 0.05f, 0.08f);
            string key = $"{name}_{(snow ? "s" : "")}{(showHouse ? "h" : "")}{(valleyLit ? "l" : "")}";

            Sprite Layer(string layer, System.Func<float, float, Color> paint) =>
                EnsureSprite($"Background/Window_{key}_{layer}", pixelsWide, pixelsHigh, ppu, paint);

            // u, v over the whole layer; the glass covers the middle part.
            Sprite skyLayer = Layer("Sky", (u, v) =>
            {
                Color top = night * 0.5f, bottom = Color.Lerp(night, new Color(1f, 0.8f, 0.6f), 0.3f);
                Color colour = Color.Lerp(bottom, top, v);
                if (Hash(Mathf.FloorToInt(u * 260f), Mathf.FloorToInt(v * 180f), 260, 180, 5) > 0.992f && v > 0.35f)
                    colour = Color.Lerp(colour, Color.white, 0.8f);
                float mx = (u - 0.74f) * width, my = (v - 0.76f) * height;
                float moon = Mathf.Sqrt(mx * mx + my * my);
                if (moon < 0.13f)
                    colour = new Color(0.98f, 0.95f, 0.84f);
                else
                    colour = Color.Lerp(colour, new Color(0.9f, 0.88f, 0.8f), Mathf.Exp(-moon * 9f) * 0.35f);
                return colour;
            });
            Sprite farLayer = Layer("Far", (u, v) =>
            {
                float top = 0.36f + 0.05f * Mathf.Sin(u * 7f + 1f) + 0.03f * Mathf.Sin(u * 17f);
                return v < top ? ridge : Color.clear;
            });
            Sprite hillLayer = Layer("Hill", (u, v) =>
            {
                float top = 0.2f + 0.17f * Mathf.Exp(-Mathf.Pow((u - 0.58f) * 3f, 2f));
                // The maple: a trunk and a crown of a few clumps on the hilltop.
                float mx = (u - 0.58f) * width, my = (v - top) * height;
                if (Mathf.Abs(mx) < 0.018f && my > -0.02f && my < 0.16f)
                    return snow ? new Color(0.16f, 0.13f, 0.14f) : new Color(0.18f, 0.12f, 0.12f);
                foreach (Vector3 clump in new[] { new Vector3(0f, 0.22f, 0.09f), new Vector3(-0.09f, 0.18f, 0.065f), new Vector3(0.09f, 0.19f, 0.07f), new Vector3(0.02f, 0.29f, 0.06f) })
                {
                    float dx = mx - clump.x, dy = my - clump.y;
                    if (dx * dx + dy * dy < clump.z * clump.z)
                        return snow ? new Color(0.2f, 0.16f, 0.17f) : new Color(0.44f, 0.16f, 0.12f) * (dy > 0f ? 1.15f : 1f);
                }
                if (v < top)
                {
                    // The valley house, lower left, with its two windows.
                    if (showHouse && u > 0.3f && u < 0.4f && v > 0.08f && v < 0.15f)
                    {
                        bool window = valleyLit && v > 0.1f && v < 0.125f && (Mathf.Abs(u - 0.325f) < 0.008f || Mathf.Abs(u - 0.375f) < 0.008f);
                        return window ? new Color(1f, 0.84f, 0.45f) : new Color(0.07f, 0.06f, 0.08f);
                    }
                    return land;
                }
                return Color.clear;
            });
            Sprite nearLayer = Layer("Near", (u, v) =>
            {
                // A neighbour's roof rising into the lower left, the top of a fence along the bottom, and a bare
                // branch reaching in from the top right with a few last leaves.
                if (v < 0.24f - (u - 0.05f) * 0.55f && u < 0.42f)
                    return near;
                if (v < 0.07f)
                    return near;
                if (v < 0.12f && Mathf.Repeat(u * 26f, 1f) < 0.32f)
                    return near;
                float branch = 0.86f - (1f - u) * 0.5f + Mathf.Sin(u * 20f) * 0.01f;
                if (u > 0.55f && Mathf.Abs(v - branch) < 0.01f + (u - 0.55f) * 0.02f)
                    return near;
                float twig = 0.92f - (u - 0.75f) * 0.9f;
                if (u > 0.7f && u < 0.8f && Mathf.Abs(v - twig) < 0.006f)
                    return near;
                return Color.clear;
            });

            var layers = new[] { skyLayer, farLayer, hillLayer, nearLayer };
            string[] names = { "Sky", "Far", "Hill", "Near" };
            var transforms = new Transform[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                SpriteRenderer renderer = AddSprite(root.transform, names[i], layers[i]);
                renderer.transform.localPosition = new Vector3(0f, -size.y * 0.5f - slackY, 0f);
                renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                renderer.sortingOrder = -24 + i;
                transforms[i] = renderer.transform;
            }

            var parallax = root.AddComponent<WindowParallax>();
            SetArray(parallax, "layers", transforms);
            Set(parallax, "depths", new[] { 0.11f, 0.08f, 0.055f, 0.015f });
            Set(parallax, "maxShift", new Vector2(slackX - 0.05f, slackY - 0.03f));
        }

        // ---------------------------------------------------------------- the room above the shop

        /// <summary>
        /// Everything in the narrator's room that is not something to look at: wainscot, beam, curtains, view, radiator,
        /// desk and lamp, quilt, rug, books, wardrobe and the coat hook. The spots and keepsakes are built by SceneKit.
        /// </summary>
        internal static void FurnishBedroom(Transform room, float wallZ, Color night, string prefix)
        {
            Material wainscot = EnsureMaterial("Wainscot", new Color(0.70f, 0.58f, 0.44f));
            AddPrimitive(room, "Wainscot", PrimitiveType.Cube, new Vector3(0f, 0.55f, wallZ - 0.02f), new Vector3(40f, 1.1f, 0.06f), wainscot);
            AddPrimitive(room, "DadoRail", PrimitiveType.Cube, new Vector3(0f, 1.12f, wallZ - 0.06f), new Vector3(40f, 0.06f, 0.08f), Wood());
            AddPrimitive(room, "Skirting", PrimitiveType.Cube, new Vector3(0f, 0.08f, wallZ - 0.07f), new Vector3(40f, 0.16f, 0.06f), Wood());
            // A room under the roof: a beam along the top and the slope of the ceiling coming down.
            AddPrimitive(room, "Beam", PrimitiveType.Cube, new Vector3(0f, 4.3f, wallZ - 0.4f), new Vector3(40f, 0.3f, 0.3f), Wood());
            AddPrimitive(room, "CeilingSlope", PrimitiveType.Cube, new Vector3(0f, 4.9f, wallZ - 1.2f), new Vector3(40f, 0.1f, 2.4f),
                EnsureMaterial("BedroomWall", new Color(0.80f, 0.72f, 0.60f))).transform.localRotation = Quaternion.Euler(-28f, 0f, 0f);

            // Window: painted view behind the frame, curtains, a radiator under the sill, a plant.
            AddWindowView(room, prefix, new Vector3(-2f, 2.4f, wallZ - 0.08f), new Vector2(2f, 1.6f), night, prefix != "Ch4", false);
            AddCurtains(room, -2f, 2.4f, 2.3f, 1.9f, wallZ, new Color(0.62f, 0.30f, 0.24f));
            AddPrimitive(room, "Radiator", PrimitiveType.Cube, new Vector3(-2f, 0.75f, wallZ - 0.12f), new Vector3(1.5f, 0.6f, 0.12f),
                EnsureMaterial("Radiator", new Color(0.86f, 0.84f, 0.78f)));
            AddPrimitive(room, "PlantPot", PrimitiveType.Cylinder, new Vector3(-2.85f, 1.6f, wallZ - 0.22f), new Vector3(0.18f, 0.1f, 0.18f),
                EnsureMaterial("Terracotta", new Color(0.70f, 0.38f, 0.26f)));
            FurnitureKit.AddSway(PaintKit.AddCanopy(room, "Plant", new Vector3(-2.85f, 1.84f, wallZ - 0.24f), 0.34f, 0.32f, new Color(0.42f, 0.56f, 0.32f), 1).gameObject, 2f, 4.2f, 0.3f);

            // The bed: a painted iron frame, a check quilt, two pillows, a folded blanket at the foot.
            Material iron = EnsureMaterial("BedIron", new Color(0.30f, 0.34f, 0.32f));
            Material quilt = EnsureMaterial("Quilt", new Color(0.62f, 0.36f, 0.30f));
            foreach (float x in new[] { -6.15f, -3.65f })
            {
                AddPrimitive(room, "BedPost", PrimitiveType.Cylinder, new Vector3(x, x < -5f ? 0.65f : 0.45f, 1.0f), new Vector3(0.06f, x < -5f ? 0.65f : 0.45f, 0.06f), iron);
                AddPrimitive(room, "BedRail", PrimitiveType.Cube, new Vector3(x, x < -5f ? 1.2f : 0.8f, 1.6f), new Vector3(0.05f, 0.05f, 1.25f), iron);
            }
            for (int i = 0; i < 4; i++)
                AddPrimitive(room, "BedBar", PrimitiveType.Cube, new Vector3(-6.15f, 0.85f, 1.15f + i * 0.3f), new Vector3(0.03f, 0.7f, 0.03f), iron);
            // Made up: mattress, sheet turned down, a pillow, the quilt hanging over the near side, a blanket at the foot.
            FurnitureKit.MadeBed(room, -6.15f, -3.65f, 1.6f, quilt, EnsureMaterial("Blanket", new Color(0.55f, 0.30f, 0.24f)));
            FurnitureKit.Slippers(room, new Vector3(-4.3f, 0f, 0.7f), new Color(0.36f, 0.42f, 0.52f));

            // A rug on the boards.
            AddPrimitive(room, "RugBorder", PrimitiveType.Cube, new Vector3(-1.5f, 0.012f, 0.6f), new Vector3(3.6f, 0.02f, 1.6f),
                EnsureMaterial("RugBorder", new Color(0.36f, 0.22f, 0.20f)));
            AddPrimitive(room, "Rug", PrimitiveType.Cube, new Vector3(-1.5f, 0.018f, 0.6f), new Vector3(3.3f, 0.02f, 1.35f),
                EnsureMaterial("Rug", new Color(0.70f, 0.48f, 0.30f)));

            // The desk, with drawers, a chair tucked in and the lamp.
            FurnitureKit.Desk(room, new Vector3(1.6f, 0f, 1.7f), new Vector3(1.9f, 0.79f, 0.8f), DeskWood());
            // The chair pulled out a little, its back to the room, a jumper hung over it.
            FurnitureKit.Chair(room, new Vector3(1.3f, 0f, 1.25f), Wood(), null, 0.5f, -1f);
            FurnitureKit.DrapedJumper(room, new Vector3(1.3f, 1.31f, 1.03f), new Color(0.42f, 0.52f, 0.44f));
            AddDeskLamp(room, new Vector3(2.35f, 0.79f, 1.85f));
            FurnitureKit.Mug(room, new Vector3(1.3f, 0.79f, 1.85f), new Color(0.86f, 0.82f, 0.72f));
            // Dust turning in the lamplight.
            FurnitureKit.DustMotes(room, new Vector3(2.2f, 1.3f, 1.5f), new Vector3(1.1f, 1f, 0.6f), LampColour);
            AddPrimitive(room, "BookStack", PrimitiveType.Cube, new Vector3(0.95f, 0.86f, 1.9f), new Vector3(0.3f, 0.14f, 0.22f),
                EnsureMaterial("BookSpines", new Color(0.70f, 0.56f, 0.50f)));

            // Books along the shelf, a wardrobe past the door, the coat hook with the scarf.
            AddPrimitive(room, "BookShelf", PrimitiveType.Cube, new Vector3(3.05f, 1.63f, wallZ - 0.2f), new Vector3(1f, 0.04f, 0.3f), Wood());
            FurnitureKit.Books(room, new Vector3(2.62f, 1.65f, wallZ - 0.22f), 11, 3);
            FurnitureKit.Wardrobe(room, new Vector3(6.6f, 0f, 2.6f), new Vector3(1.3f, 2.2f, 0.8f), EnsureMaterial("Wardrobe", new Color(0.55f, 0.40f, 0.28f)));
            AddPrimitive(room, "CoatHook", PrimitiveType.Cube, new Vector3(4.4f, 1.9f, wallZ - 0.06f), new Vector3(0.5f, 0.06f, 0.06f), Wood());
            AddPrimitive(room, "HangingScarf", PrimitiveType.Cube, new Vector3(4.3f, 1.5f, wallZ - 0.1f), new Vector3(0.16f, 0.8f, 0.04f),
                EnsureMaterial("ScarfMustard", new Color(0.92f, 0.70f, 0.24f)));
            AddPrimitive(room, "DoorFrame", PrimitiveType.Cube, new Vector3(BedroomDoorX, 1.15f, wallZ - 0.08f), new Vector3(1.3f, 2.4f, 0.04f), Wood());
        }

        /// <summary>
        /// The two end walls of a room, running from the back wall toward the camera, with the wainscot and skirting
        /// carried round onto them, so the room is closed at both ends rather than stopping in mid-air.
        /// </summary>
        internal static void AddEndWalls(Transform room, float leftX, float rightX, float wallZ, Material wall)
        {
            // As far forward as the floor's front edge (see SceneKit.AddGround).
            const float nearZ = -1.5f;
            float depth = wallZ - nearZ, middle = (wallZ + nearZ) * 0.5f;
            Material wainscot = EnsureMaterial("Wainscot", new Color(0.70f, 0.58f, 0.44f));
            Material section = EnsureMaterial("FloorSection", new Color(0.30f, 0.21f, 0.16f));
            foreach ((float x, float inward) in new[] { (leftX, 1f), (rightX, -1f) })
            {
                AddPrimitive(room, "EndWall", PrimitiveType.Cube, new Vector3(x - inward * 0.15f, 4f, middle), new Vector3(0.3f, 8f, depth + 0.2f), wall);
                AddPrimitive(room, "EndWainscot", PrimitiveType.Cube, new Vector3(x + inward * 0.03f, 0.55f, middle), new Vector3(0.06f, 1.1f, depth), wainscot);
                AddPrimitive(room, "EndDadoRail", PrimitiveType.Cube, new Vector3(x + inward * 0.05f, 1.12f, middle), new Vector3(0.08f, 0.06f, depth), Wood());
                AddPrimitive(room, "EndSkirting", PrimitiveType.Cube, new Vector3(x + inward * 0.06f, 0.08f, middle), new Vector3(0.06f, 0.16f, depth), Wood());
                // Past the end wall the house is cut away like a doll's house: the same dark section as under the floor.
                AddPrimitive(room, "Section", PrimitiveType.Cube, new Vector3(x - inward * 15.3f, -1f, nearZ - 0.1f), new Vector3(30f, 26f, 0.1f), section);
            }
        }

        // ---------------------------------------------------------------- Wren's kitchen

        /// <summary>The kitchen's fittings: wainscot, splashback, wall cupboards, hob, curtains, rug, calendar and plant.</summary>
        internal static void FurnishKitchen(Transform room, float wallZ)
        {
            Material tongue = EnsureMaterial("Wainscot", new Color(0.70f, 0.58f, 0.44f));
            AddPrimitive(room, "Wainscot", PrimitiveType.Cube, new Vector3(0f, 0.6f, wallZ - 0.02f), new Vector3(40f, 1.2f, 0.05f), tongue);
            AddPrimitive(room, "DadoRail", PrimitiveType.Cube, new Vector3(0f, 1.22f, wallZ - 0.05f), new Vector3(40f, 0.06f, 0.07f), Wood());
            AddPrimitive(room, "Splashback", PrimitiveType.Cube, new Vector3(3.7f, 1.4f, wallZ - 0.03f), new Vector3(3.5f, 0.9f, 0.04f),
                EnsureMaterial("Splashback", new Color(0.86f, 0.90f, 0.86f)));
            Material cupboard = EnsureMaterial("KitchenCupboard", new Color(0.52f, 0.62f, 0.56f));
            for (int i = 0; i < 3; i++)
            {
                float x = 3.75f + i * 0.6f;
                AddPrimitive(room, "WallCupboard", PrimitiveType.Cube, new Vector3(x, 2.6f, wallZ - 0.2f), new Vector3(0.56f, 0.8f, 0.36f), cupboard);
                FurnitureKit.PanelFront(room, new Vector2(x, 2.6f), new Vector2(0.56f, 0.8f), wallZ - 0.38f, cupboard, i % 2 == 0 ? 1 : -1);
            }
            // Panelled doors on the cupboards under the worktop, and a dark plinth along the floor.
            for (int i = 0; i < 5; i++)
                FurnitureKit.PanelFront(room, new Vector2(2.34f + i * 0.68f, 0.5f), new Vector2(0.66f, 0.7f), 2.35f, cupboard, i % 2 == 0 ? 1 : -1);
            AddPrimitive(room, "Plinth", PrimitiveType.Cube, new Vector3(3.7f, 0.06f, 2.37f), new Vector3(3.4f, 0.12f, 0.04f), Metal());
            FurnitureKit.WallShade(room, new Vector3(3.7f, 0f, wallZ - 0.02f), 3.8f, 1.1f);
            foreach (float x in new[] { 4.95f, 5.3f })
                AddPrimitive(room, "Hob", PrimitiveType.Cylinder, new Vector3(x, 0.965f, 2.85f), new Vector3(0.26f, 0.01f, 0.26f), Metal());
            AddPrimitive(room, "TeaTowel", PrimitiveType.Cube, new Vector3(2.7f, 0.62f, 2.31f), new Vector3(0.3f, 0.45f, 0.02f),
                EnsureMaterial("Tablecloth", new Color(0.78f, 0.36f, 0.30f)));

            AddCurtains(room, -6f, 2.4f, 2.5f, 2f, wallZ, new Color(0.86f, 0.80f, 0.56f));
            AddPrimitive(room, "PlantPot", PrimitiveType.Cylinder, new Vector3(-6.8f, 1.6f, wallZ - 0.22f), new Vector3(0.2f, 0.1f, 0.2f),
                EnsureMaterial("Terracotta", new Color(0.70f, 0.38f, 0.26f)));
            FurnitureKit.AddSway(PaintKit.AddCanopy(room, "Plant", new Vector3(-6.8f, 1.86f, wallZ - 0.24f), 0.38f, 0.34f, new Color(0.40f, 0.54f, 0.30f), 2).gameObject, 2f, 4.6f, 0.6f);

            AddPrimitive(room, "RugBorder", PrimitiveType.Cube, new Vector3(0f, 0.012f, 1.5f), new Vector3(3.4f, 0.02f, 1.9f),
                EnsureMaterial("RugBorder", new Color(0.36f, 0.22f, 0.20f)));
            AddPrimitive(room, "Rug", PrimitiveType.Cube, new Vector3(0f, 0.018f, 1.5f), new Vector3(3.1f, 0.02f, 1.65f),
                EnsureMaterial("Rug", new Color(0.70f, 0.48f, 0.30f)));

            // A calendar, still on October.
            AddPrimitive(room, "Calendar", PrimitiveType.Cube, new Vector3(-1.9f, 2.5f, wallZ - 0.03f), new Vector3(0.5f, 0.7f, 0.02f),
                EnsureMaterial("Paper", new Color(0.93f, 0.90f, 0.82f)));
            AddPrimitive(room, "CalendarPicture", PrimitiveType.Cube, new Vector3(-1.9f, 2.68f, wallZ - 0.045f), new Vector3(0.42f, 0.26f, 0.01f),
                EnsureUnlitMaterial("KitchenViewMaple", new Color(0.62f, 0.22f, 0.14f)));
            AddPrimitive(room, "DoorFrame", PrimitiveType.Cube, new Vector3(7.2f, 1.15f, wallZ - 0.08f), new Vector3(1.3f, 2.4f, 0.04f), Wood());
        }
    }
}
