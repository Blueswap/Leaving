using TMPro;
using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The things that furnish the streets, the park and the station, built from their parts. They used to be single
    /// blocks: a bus shelter was one pane of glass with a plank floating in front of it, a bench a seat and a back, a
    /// mailbox a red box on a stick. Each piece here has what makes it read as itself at a glance: the shelter's frame,
    /// panes, roof edge, slatted bench, timetable and advert, the bin beside it; the bus-stop flag with its bus and its
    /// number; cast-iron bench ends; a mailbox with a domed lid, a door and a flag; a gate of bars; a plain wall turned
    /// into a building with windows, a cornice and a door.
    /// <para>Positions are local to the parent; the camera looks along +Z, so a front face is at the centre's Z minus half
    /// its depth.</para>
    /// </summary>
    internal static class PropKit
    {
        static Material Metal() => EnsureMaterial("DarkMetal", new Color(0.20f, 0.21f, 0.24f));
        static Material Wood() => EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
        static Material Glass() => EnsureMaterial("ShelterGlass", new Color(0.58f, 0.66f, 0.72f));
        static Material Paper() => EnsureUnlitMaterial("Paper", new Color(0.93f, 0.90f, 0.82f));
        static Material Ink() => EnsureMaterial("SignInk", new Color(0.16f, 0.16f, 0.18f));
        static Material Green() => EnsureMaterial("BusStopGreen", new Color(0.22f, 0.46f, 0.34f));
        static Material White() => EnsureMaterial("ReflectWhite", new Color(0.93f, 0.92f, 0.88f));
        static Material Yellow() => EnsureMaterial("RouteYellow", new Color(0.94f, 0.76f, 0.22f));

        static GameObject Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Vector3 euler = default)
        {
            GameObject part = AddPrimitive(parent, name, type, position, scale, material);
            if (euler != default)
                part.transform.localRotation = Quaternion.Euler(euler);
            // Props are only looked at; a collider could be taken for ground by the player's ground check.
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }

        static Transform Group(Transform parent, string name, Vector3 position)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.localPosition = position;
            return group;
        }

        /// <summary>Flat lettering facing the camera, fitted inside a width and height.</summary>
        internal static void Words(Transform parent, string text, Vector3 position, float width, float height, Color colour, bool bold = true)
        {
            var words = new GameObject("Words").AddComponent<TextMeshPro>();
            words.transform.SetParent(parent, false);
            words.transform.localPosition = position;
            words.text = text;
            // Signs in the game's own face, not the default sans.
            words.font = MenuArt.Serif();
            words.color = colour;
            words.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            words.alignment = TextAlignmentOptions.Center;
            words.enableAutoSizing = true;
            words.fontSizeMin = 0.3f;
            words.fontSizeMax = 6f;
            words.rectTransform.sizeDelta = new Vector2(width, height);
        }

        // ---------------------------------------------------------------- the bus stop

        /// <summary>
        /// A bus shelter, its foot centre at foot: four square posts, a roof with a fascia and a drip edge, the back in
        /// framed panes of glass with a rail across, a glass side panel at one end, a slatted bench on two brackets, a
        /// timetable case and an advert behind glass, and a litter bin beside it.
        /// </summary>
        internal static void BusShelter(Transform parent, Vector3 foot, float width, float depth = 1.1f, float height = 2.3f, bool stone = false)
        {
            var root = Group(parent, "BusShelter", foot);
            float half = width * 0.5f, back = depth * 0.5f, front = -depth * 0.5f;
            Material frame = Metal();
            foreach (float x in new[] { -half, half })
                foreach (float z in new[] { front, back })
                    Part(root, "Post", PrimitiveType.Cube, new Vector3(x, height * 0.5f, z), new Vector3(0.07f, height, 0.07f), frame);
            // The roof: a slab, a deeper fascia along the front, and a drip edge.
            Part(root, "Roof", PrimitiveType.Cube, new Vector3(0f, height + 0.04f, 0f), new Vector3(width + 0.3f, 0.06f, depth + 0.3f), frame, new Vector3(-3f, 0f, 0f));
            Part(root, "Fascia", PrimitiveType.Cube, new Vector3(0f, height + 0.02f, front - 0.15f), new Vector3(width + 0.32f, 0.2f, 0.04f), Green());
            Part(root, "Drip", PrimitiveType.Cube, new Vector3(0f, height - 0.09f, front - 0.15f), new Vector3(width + 0.32f, 0.03f, 0.05f), frame);
            Words(root, "BUS STOP", new Vector3(0f, height + 0.02f, front - 0.18f), Mathf.Min(1.4f, width * 0.5f), 0.16f, new Color(0.95f, 0.93f, 0.86f));

            // The back, in panes, with a rail across at bench height and a kick plate at the foot.
            int panes = Mathf.Max(2, Mathf.RoundToInt(width / 1.1f));
            float paneW = width / panes;
            for (int i = 0; i < panes; i++)
            {
                float x = -half + paneW * (i + 0.5f);
                Part(root, "Pane", PrimitiveType.Cube, new Vector3(x, 0.15f + (height - 0.2f) * 0.5f, back), new Vector3(paneW - 0.06f, height - 0.3f, 0.02f), Glass());
                if (i > 0)
                    Part(root, "Mullion", PrimitiveType.Cube, new Vector3(-half + paneW * i, height * 0.5f, back), new Vector3(0.05f, height, 0.05f), frame);
            }
            Part(root, "Rail", PrimitiveType.Cube, new Vector3(0f, 0.95f, back - 0.01f), new Vector3(width, 0.05f, 0.05f), frame);
            Part(root, "KickPlate", PrimitiveType.Cube, new Vector3(0f, 0.08f, back), new Vector3(width, 0.16f, 0.04f), frame);
            // A glass side panel at the left end, framed.
            Part(root, "SidePane", PrimitiveType.Cube, new Vector3(-half, 0.15f + (height - 0.2f) * 0.5f, 0f), new Vector3(0.02f, height - 0.3f, depth - 0.06f), Glass());

            // The bench: three slats on two brackets.
            float benchW = width * 0.6f, benchX = -half + benchW * 0.5f + 0.2f;
            foreach (float bx in new[] { benchX - benchW * 0.42f, benchX + benchW * 0.42f })
            {
                Part(root, "BenchBracket", PrimitiveType.Cube, new Vector3(bx, 0.45f, back - 0.18f), new Vector3(0.05f, 0.06f, 0.36f), frame);
                Part(root, "BenchLeg", PrimitiveType.Cube, new Vector3(bx, 0.22f, back - 0.3f), new Vector3(0.05f, 0.44f, 0.05f), frame);
            }
            for (int i = 0; i < 3; i++)
                Part(root, "BenchSlat", PrimitiveType.Cube, new Vector3(benchX, 0.49f, back - 0.07f - i * 0.11f), new Vector3(benchW, 0.04f, 0.08f), Wood());

            // The timetable case and an advert, behind the glass at the right end.
            float caseX = half - paneW * 0.5f;
            Part(root, "TimetableFrame", PrimitiveType.Cube, new Vector3(caseX - paneW * 0.18f, 1.45f, back - 0.03f), new Vector3(0.5f, 0.66f, 0.02f), frame);
            Part(root, "Timetable", PrimitiveType.Cube, new Vector3(caseX - paneW * 0.18f, 1.45f, back - 0.045f), new Vector3(0.42f, 0.58f, 0.01f), Paper());
            for (int line = 0; line < 7; line++)
                Part(root, "TimetableLine", PrimitiveType.Cube, new Vector3(caseX - paneW * 0.18f - 0.04f + (line % 2) * 0.05f, 1.66f - line * 0.07f, back - 0.052f),
                    new Vector3(0.26f - (line % 3) * 0.04f, 0.012f, 0.004f), Ink());
            Part(root, "AdvertFrame", PrimitiveType.Cube, new Vector3(caseX + paneW * 0.2f, 1.15f, back - 0.03f), new Vector3(0.5f, 1.2f, 0.02f), frame);
            Part(root, "Advert", PrimitiveType.Cube, new Vector3(caseX + paneW * 0.2f, 1.15f, back - 0.045f), new Vector3(0.42f, 1.1f, 0.01f),
                EnsureUnlitMaterial("AdvertSea", new Color(0.46f, 0.66f, 0.78f)));
            Part(root, "AdvertSand", PrimitiveType.Cube, new Vector3(caseX + paneW * 0.2f, 0.78f, back - 0.05f), new Vector3(0.42f, 0.36f, 0.006f),
                EnsureUnlitMaterial("AdvertSand", new Color(0.92f, 0.82f, 0.58f)));
            Part(root, "AdvertSun", PrimitiveType.Sphere, new Vector3(caseX + paneW * 0.28f, 1.5f, back - 0.052f), new Vector3(0.14f, 0.14f, 0.005f),
                EnsureUnlitMaterial("AdvertSun", new Color(1f, 0.82f, 0.36f)));
            Words(root, "COME TO\nTHE SEA", new Vector3(caseX + paneW * 0.2f, 1.58f, back - 0.056f), 0.38f, 0.16f, new Color(0.98f, 0.96f, 0.9f));

            LitterBin(parent, foot + new Vector3(half + 0.45f, 0f, front + 0.15f));
            FurnitureKit.ContactShadow(parent, foot, width * 1.05f, depth * 1.3f);
        }

        /// <summary>A bus-stop pole: a capped pole, the flag with a bus on it, BUS STOP, a route number, a timetable case.</summary>
        internal static void BusStopSign(Transform parent, Vector3 foot, string route = "12")
        {
            var root = Group(parent, "BusStopSign", foot);
            Part(root, "Pole", PrimitiveType.Cylinder, new Vector3(0f, 1.4f, 0f), new Vector3(0.07f, 1.4f, 0.07f), Metal());
            Part(root, "Cap", PrimitiveType.Sphere, new Vector3(0f, 2.82f, 0f), Vector3.one * 0.09f, Metal());
            // The flag: a white-bordered green plate, a bus, the words and the route.
            Part(root, "FlagBorder", PrimitiveType.Cube, new Vector3(0f, 2.45f, -0.05f), new Vector3(0.62f, 0.62f, 0.03f), White());
            Part(root, "Flag", PrimitiveType.Cube, new Vector3(0f, 2.45f, -0.07f), new Vector3(0.56f, 0.56f, 0.02f), Green());
            float y = 2.58f, z = -0.085f;
            Part(root, "Bus", PrimitiveType.Cube, new Vector3(0f, y, z), new Vector3(0.36f, 0.16f, 0.005f), White());
            Part(root, "BusWindows", PrimitiveType.Cube, new Vector3(-0.02f, y + 0.03f, z - 0.004f), new Vector3(0.26f, 0.05f, 0.004f), Green());
            foreach (float wx in new[] { -0.11f, 0.11f })
                Part(root, "Wheel", PrimitiveType.Cylinder, new Vector3(wx, y - 0.08f, z - 0.004f), new Vector3(0.07f, 0.004f, 0.07f), Ink(), new Vector3(90f, 0f, 0f));
            Words(root, "BUS STOP", new Vector3(0f, 2.36f, -0.09f), 0.5f, 0.1f, new Color(0.96f, 0.95f, 0.9f));
            Part(root, "RouteTile", PrimitiveType.Cube, new Vector3(0f, 2.22f, -0.07f), new Vector3(0.24f, 0.13f, 0.02f), Yellow());
            Words(root, route, new Vector3(0f, 2.22f, -0.085f), 0.2f, 0.11f, new Color(0.12f, 0.12f, 0.14f));
            // The timetable case at eye height.
            Part(root, "CaseFrame", PrimitiveType.Cube, new Vector3(0f, 1.55f, -0.07f), new Vector3(0.36f, 0.5f, 0.04f), Metal());
            Part(root, "CasePaper", PrimitiveType.Cube, new Vector3(0f, 1.55f, -0.095f), new Vector3(0.3f, 0.42f, 0.01f), Paper());
            for (int line = 0; line < 5; line++)
                Part(root, "CaseLine", PrimitiveType.Cube, new Vector3(0f, 1.7f - line * 0.07f, -0.102f), new Vector3(0.22f - (line % 2) * 0.06f, 0.012f, 0.004f), Ink());
        }

        /// <summary>A litter bin on a short post: drum, rim, a darker band and the opening.</summary>
        internal static void LitterBin(Transform parent, Vector3 foot)
        {
            var root = Group(parent, "LitterBin", foot);
            Material bin = EnsureMaterial("BinGreen", new Color(0.20f, 0.30f, 0.24f));
            Part(root, "Post", PrimitiveType.Cylinder, new Vector3(0f, 0.25f, 0f), new Vector3(0.06f, 0.25f, 0.06f), Metal());
            Part(root, "Drum", PrimitiveType.Cylinder, new Vector3(0f, 0.72f, 0f), new Vector3(0.42f, 0.28f, 0.42f), bin);
            Part(root, "Band", PrimitiveType.Cylinder, new Vector3(0f, 0.86f, 0f), new Vector3(0.44f, 0.04f, 0.44f), Metal());
            Part(root, "Rim", PrimitiveType.Cylinder, new Vector3(0f, 1.0f, 0f), new Vector3(0.45f, 0.02f, 0.45f), Metal());
            Part(root, "Opening", PrimitiveType.Cube, new Vector3(0f, 0.9f, -0.21f), new Vector3(0.2f, 0.08f, 0.01f), Ink());
            FurnitureKit.ContactShadow(parent, foot, 0.6f, 0.5f);
        }

        // ---------------------------------------------------------------- benches, mailboxes, gates

        /// <summary>
        /// A park bench: two cast-iron ends (a front leg, a back leg running up to the backrest, an armrest), three seat
        /// slats and two back slats.
        /// </summary>
        internal static void ParkBench(Transform parent, Vector3 foot, float length = 2.2f, Material wood = null)
        {
            wood = wood != null ? wood : Wood();
            var root = Group(parent, "ParkBench", foot);
            Material iron = EnsureMaterial("BenchIron", new Color(0.16f, 0.18f, 0.17f));
            float half = length * 0.5f - 0.08f;
            foreach (float x in new[] { -half, half })
            {
                Part(root, "FrontLeg", PrimitiveType.Cube, new Vector3(x, 0.24f, -0.24f), new Vector3(0.06f, 0.48f, 0.06f), iron);
                Part(root, "BackLeg", PrimitiveType.Cube, new Vector3(x, 0.45f, 0.2f), new Vector3(0.06f, 0.95f, 0.06f), iron, new Vector3(-10f, 0f, 0f));
                Part(root, "SeatRail", PrimitiveType.Cube, new Vector3(x, 0.46f, 0f), new Vector3(0.06f, 0.05f, 0.56f), iron);
                Part(root, "Armrest", PrimitiveType.Cube, new Vector3(x, 0.7f, -0.04f), new Vector3(0.07f, 0.05f, 0.5f), iron);
                Part(root, "ArmPost", PrimitiveType.Cube, new Vector3(x, 0.58f, -0.24f), new Vector3(0.05f, 0.22f, 0.05f), iron);
            }
            for (int i = 0; i < 3; i++)
                Part(root, "SeatSlat", PrimitiveType.Cube, new Vector3(0f, 0.5f, -0.18f + i * 0.17f), new Vector3(length, 0.04f, 0.13f), wood);
            for (int i = 0; i < 2; i++)
                Part(root, "BackSlat", PrimitiveType.Cube, new Vector3(0f, 0.72f + i * 0.2f, 0.26f + i * 0.035f), new Vector3(length, 0.12f, 0.04f), wood, new Vector3(-10f, 0f, 0f));
            FurnitureKit.ContactShadow(parent, foot, length * 1.1f, 0.8f);
        }

        /// <summary>
        /// A mailbox on a post: a box with a domed lid, the door's outline and its handle, a flag, a name plate, and a
        /// brace on the post.
        /// </summary>
        internal static void Mailbox(Transform parent, Vector3 foot, Material paint, string name = null)
        {
            var root = Group(parent, "MailboxBody", foot);
            Part(root, "Post", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f), new Vector3(0.1f, 1f, 0.1f), EnsureMaterial("FencePaint", new Color(0.74f, 0.72f, 0.68f)));
            Part(root, "Brace", PrimitiveType.Cube, new Vector3(0f, 0.84f, 0.12f), new Vector3(0.06f, 0.3f, 0.06f), EnsureMaterial("FencePaint", new Color(0.74f, 0.72f, 0.68f)), new Vector3(-40f, 0f, 0f));
            Part(root, "Box", PrimitiveType.Cube, new Vector3(0f, 1.12f, 0f), new Vector3(0.44f, 0.3f, 0.7f), paint);
            Part(root, "Dome", PrimitiveType.Cylinder, new Vector3(0f, 1.27f, 0f), new Vector3(0.44f, 0.35f, 0.44f), paint, new Vector3(90f, 0f, 0f));
            // The door at the front (toward the camera), its edge and handle.
            Part(root, "DoorEdge", PrimitiveType.Cube, new Vector3(0f, 1.17f, -0.355f), new Vector3(0.4f, 0.38f, 0.01f), FurnitureKitShadow(paint));
            Part(root, "Door", PrimitiveType.Cube, new Vector3(0f, 1.17f, -0.36f), new Vector3(0.36f, 0.34f, 0.01f), paint);
            Part(root, "Handle", PrimitiveType.Cube, new Vector3(0f, 1.3f, -0.375f), new Vector3(0.1f, 0.025f, 0.02f), Metal());
            // The flag, up, on the side.
            Part(root, "FlagArm", PrimitiveType.Cube, new Vector3(0.24f, 1.32f, 0.12f), new Vector3(0.02f, 0.3f, 0.03f), EnsureMaterial("SignRed", new Color(0.78f, 0.16f, 0.12f)));
            Part(root, "Flag", PrimitiveType.Cube, new Vector3(0.24f, 1.44f, 0.2f), new Vector3(0.02f, 0.08f, 0.14f), EnsureMaterial("SignRed", new Color(0.78f, 0.16f, 0.12f)));
            if (name != null)
            {
                Part(root, "NamePlate", PrimitiveType.Cube, new Vector3(0f, 0.8f, -0.06f), new Vector3(0.36f, 0.12f, 0.02f), White());
                Words(root, name, new Vector3(0f, 0.8f, -0.075f), 0.32f, 0.09f, new Color(0.18f, 0.16f, 0.16f));
            }
            FurnitureKit.ContactShadow(parent, foot, 0.5f, 0.5f);
        }

        static Material FurnitureKitShadow(Material paint)
        {
            Color colour = PaintKit.BaseColour(paint) * 0.7f;
            colour.a = 1f;
            return EnsureMaterial(paint.name + "_Shadow", colour);
        }

        /// <summary>A garden gate of bars between two posts: top and bottom rails, round-topped bars, a latch.</summary>
        internal static void BarGate(Transform parent, Vector3 centre, float width, float height, Material material)
        {
            var root = Group(parent, "GateBars", centre);
            Part(root, "TopRail", PrimitiveType.Cube, new Vector3(0f, height - 0.08f, 0f), new Vector3(width, 0.05f, 0.04f), material);
            Part(root, "BottomRail", PrimitiveType.Cube, new Vector3(0f, 0.12f, 0f), new Vector3(width, 0.05f, 0.04f), material);
            int bars = Mathf.Max(4, Mathf.RoundToInt(width / 0.12f));
            for (int i = 0; i < bars; i++)
            {
                float x = -width * 0.5f + (i + 0.5f) * width / bars;
                Part(root, "Bar", PrimitiveType.Cube, new Vector3(x, height * 0.5f, 0f), new Vector3(0.025f, height - 0.04f, 0.025f), material);
                Part(root, "Finial", PrimitiveType.Sphere, new Vector3(x, height, 0f), Vector3.one * 0.045f, material);
            }
            Part(root, "Latch", PrimitiveType.Cube, new Vector3(width * 0.45f, height * 0.6f, -0.03f), new Vector3(0.1f, 0.04f, 0.03f), Metal());
        }

        // ---------------------------------------------------------------- buildings seen across a road

        /// <summary>
        /// Turns a plain block into a building facing the camera: rows of windows with frames and sills (some lit),
        /// a cornice along the top, a string course between floors and a door at the foot. centre.y is the height the
        /// facade starts at (0 for the whole building; above a shopfront for the floors over it).
        /// </summary>
        internal static void Facade(Transform parent, Vector3 centre, Vector3 size, int floors, int bays, int seed, bool door = true)
        {
            var random = new System.Random(seed);
            Material frame = EnsureMaterial("WindowFrame", new Color(0.86f, 0.84f, 0.78f));
            Material stone = EnsureMaterial("Stone", new Color(0.55f, 0.54f, 0.52f));
            Material glow = EnsureUnlitMaterial("WindowGlow", new Color(1f, 0.84f, 0.45f));
            Material dark = EnsureMaterial("WindowDark", new Color(0.12f, 0.13f, 0.18f));
            float front = centre.z - size.z * 0.5f - 0.02f;
            float floorH = size.y / floors, bayW = size.x / bays;
            for (int f = 0; f < floors; f++)
            {
                if (f > 0)
                    Part(parent, "StringCourse", PrimitiveType.Cube, new Vector3(centre.x, centre.y + f * floorH, front - 0.04f), new Vector3(size.x, 0.12f, 0.08f), stone);
                for (int b = 0; b < bays; b++)
                {
                    float x = centre.x - size.x * 0.5f + bayW * (b + 0.5f), y = centre.y + f * floorH + floorH * 0.55f;
                    if (f == 0 && door && b == bays / 2)
                    {
                        Part(parent, "Door", PrimitiveType.Cube, new Vector3(x, centre.y + floorH * 0.38f, front - 0.02f), new Vector3(bayW * 0.42f, floorH * 0.76f, 0.06f),
                            EnsureMaterial("HouseDark", new Color(0.30f, 0.21f, 0.17f)));
                        continue;
                    }
                    float w = bayW * 0.46f, h = floorH * 0.5f;
                    Part(parent, "WindowFrame", PrimitiveType.Cube, new Vector3(x, y, front - 0.01f), new Vector3(w + 0.14f, h + 0.14f, 0.04f), frame);
                    Part(parent, "Window", PrimitiveType.Cube, new Vector3(x, y, front - 0.03f), new Vector3(w, h, 0.02f), random.NextDouble() < 0.4 ? glow : dark);
                    Part(parent, "Glazing", PrimitiveType.Cube, new Vector3(x, y, front - 0.045f), new Vector3(0.03f, h, 0.01f), frame);
                    Part(parent, "Sill", PrimitiveType.Cube, new Vector3(x, y - h * 0.5f - 0.08f, front - 0.05f), new Vector3(w + 0.24f, 0.06f, 0.12f), stone);
                }
            }
            Part(parent, "Cornice", PrimitiveType.Cube, new Vector3(centre.x, centre.y + size.y + 0.1f, front - 0.08f), new Vector3(size.x + 0.3f, 0.22f, 0.2f), stone);
        }

        // ---------------------------------------------------------------- the river and the station

        /// <summary>
        /// A clump of reeds at the water's edge: tapering stems leaning a little every way, brown bulrush heads on the
        /// tallest, and painted grass at the foot.
        /// </summary>
        internal static void ReedClump(Transform parent, Vector3 foot, int stems, int seed)
        {
            var random = new System.Random(seed);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            Material stem = EnsureMaterial("Reed", new Color(0.62f, 0.56f, 0.28f));
            Material stemDark = EnsureMaterial("ReedDark", new Color(0.44f, 0.46f, 0.22f));
            Material head = EnsureMaterial("Bulrush", new Color(0.36f, 0.22f, 0.14f));
            for (int i = 0; i < stems; i++)
            {
                float x = foot.x + Next(-0.5f, 0.5f), z = foot.z + Next(-0.3f, 0.3f), tall = Next(0.6f, 1.25f), lean = Next(-9f, 9f);
                Part(parent, "Reed", PrimitiveType.Cube, new Vector3(x, foot.y + tall * 0.5f, z), new Vector3(0.025f, tall, 0.025f), i % 3 == 0 ? stemDark : stem, new Vector3(0f, 0f, lean));
                if (tall > 1f)
                {
                    float tipX = x - Mathf.Sin(lean * Mathf.Deg2Rad) * tall * 0.4f;
                    Part(parent, "Bulrush", PrimitiveType.Capsule, new Vector3(tipX, foot.y + tall * 0.86f, z - 0.01f), new Vector3(0.06f, 0.09f, 0.06f), head, new Vector3(0f, 0f, lean));
                }
            }
            for (int i = 0; i < 3; i++)
                PaintKit.AddGrassTuft(parent, new Vector3(foot.x + (i - 1) * 0.35f, foot.y - 0.02f, foot.z - 0.25f), Next(0.35f, 0.5f), new Color(0.50f, 0.54f, 0.26f), i % 2 == 0);
        }

        /// <summary>A wooden planter of autumn flowers on the platform.</summary>
        internal static void Planter(Transform parent, Vector3 foot, int seed)
        {
            Material wood = EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
            Part(parent, "Planter", PrimitiveType.Cube, foot + new Vector3(0f, 0.25f, 0f), new Vector3(1.1f, 0.5f, 0.45f), wood);
            Part(parent, "PlanterRim", PrimitiveType.Cube, foot + new Vector3(0f, 0.51f, 0f), new Vector3(1.16f, 0.04f, 0.5f), EnsureMaterial("WardrobeTrim", new Color(0.36f, 0.24f, 0.16f)));
            Color[] blooms = { new Color(0.86f, 0.40f, 0.20f), new Color(0.92f, 0.70f, 0.24f), new Color(0.62f, 0.26f, 0.32f) };
            for (int i = 0; i < 3; i++)
                PaintKit.AddBush(parent, "Flowers", foot + new Vector3(-0.35f + i * 0.35f, 0.5f, -0.05f), 0.5f, 0.45f, blooms[(i + seed) % blooms.Length], (i + seed) % 6);
            FurnitureKit.ContactShadow(parent, foot, 1.3f, 0.6f);
        }

        /// <summary>The station's name on a long board between two posts.</summary>
        internal static void StationNameBoard(Transform parent, Vector3 foot, string name)
        {
            var root = Group(parent, "NameBoard", foot);
            foreach (float x in new[] { -1.1f, 1.1f })
                Part(root, "Post", PrimitiveType.Cube, new Vector3(x, 1.1f, 0f), new Vector3(0.08f, 2.2f, 0.08f), Metal());
            Part(root, "Board", PrimitiveType.Cube, new Vector3(0f, 2.1f, -0.05f), new Vector3(2.6f, 0.5f, 0.05f), Green());
            Part(root, "BoardFace", PrimitiveType.Cube, new Vector3(0f, 2.1f, -0.08f), new Vector3(2.44f, 0.36f, 0.01f), White());
            Words(root, name, new Vector3(0f, 2.1f, -0.09f), 2.3f, 0.3f, new Color(0.18f, 0.24f, 0.22f));
        }

        /// <summary>A luggage trolley: a flat bed on two wheels, a handle, and a trunk and a case on it.</summary>
        internal static void LuggageTrolley(Transform parent, Vector3 foot)
        {
            var root = Group(parent, "Trolley", foot);
            Material wood = EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f));
            Part(root, "Bed", PrimitiveType.Cube, new Vector3(0f, 0.32f, 0f), new Vector3(1.3f, 0.06f, 0.6f), wood);
            foreach (float x in new[] { -0.4f, 0.4f })
                Part(root, "Wheel", PrimitiveType.Cylinder, new Vector3(x, 0.17f, -0.32f), new Vector3(0.32f, 0.03f, 0.32f), Metal(), new Vector3(90f, 0f, 0f));
            Part(root, "Handle", PrimitiveType.Cube, new Vector3(-0.68f, 0.7f, 0f), new Vector3(0.04f, 0.8f, 0.55f), Metal(), new Vector3(0f, 0f, 12f));
            Part(root, "Trunk", PrimitiveType.Cube, new Vector3(0.12f, 0.55f, 0f), new Vector3(0.8f, 0.4f, 0.5f), EnsureMaterial("TrunkBrown", new Color(0.40f, 0.26f, 0.18f)));
            Part(root, "TrunkBand", PrimitiveType.Cube, new Vector3(0.12f, 0.55f, -0.26f), new Vector3(0.05f, 0.42f, 0.01f), Brass());
            Part(root, "Case", PrimitiveType.Cube, new Vector3(0.18f, 0.88f, 0f), new Vector3(0.6f, 0.28f, 0.4f), EnsureMaterial("CaseGreen", new Color(0.30f, 0.40f, 0.34f)));
            FurnitureKit.ContactShadow(parent, foot, 1.5f, 0.8f);
        }

        static Material Brass() => EnsureMaterial("Brass", new Color(0.78f, 0.62f, 0.30f));


        /// <summary>A jetty of separate boards with gaps between, on posts, a rail of rope along one side.</summary>
        internal static void Jetty(Transform parent, Vector3 start, float width, float length, Material wood)
        {
            int boards = Mathf.RoundToInt(length / 0.24f);
            var random = new System.Random(7);
            for (int i = 0; i < boards; i++)
            {
                float z = start.z + (i + 0.5f) * length / boards;
                float shade = 0.85f + (float)random.NextDouble() * 0.3f;
                Material board = i % 4 == 0 ? EnsureMaterial("JettyBoardNew", PaintKit.BaseColour(wood) * 1.15f) : wood;
                Part(parent, "Board", PrimitiveType.Cube, new Vector3(start.x + ((float)random.NextDouble() - 0.5f) * 0.03f, start.y, z),
                    new Vector3(width * (0.97f + shade * 0.03f), 0.06f, length / boards - 0.03f), board);
            }
            foreach (float x in new[] { -width * 0.5f, width * 0.5f })
                Part(parent, "Stringer", PrimitiveType.Cube, new Vector3(start.x + x, start.y - 0.08f, start.z + length * 0.5f), new Vector3(0.08f, 0.1f, length), wood);
        }

        /// <summary>A departures board: two posts, a hood over the panel, a bezel, amber lines and a clock above.</summary>
        internal static void DeparturesBoard(Transform parent, Vector3 foot)
        {
            var root = Group(parent, "DeparturesBoard", foot);
            foreach (float x in new[] { -0.8f, 0.8f })
                Part(root, "Post", PrimitiveType.Cube, new Vector3(x, 1.2f, 0f), new Vector3(0.08f, 2.4f, 0.08f), Metal());
            Part(root, "Hood", PrimitiveType.Cube, new Vector3(0f, 2.95f, -0.08f), new Vector3(1.95f, 0.06f, 0.3f), Metal());
            Part(root, "Bezel", PrimitiveType.Cube, new Vector3(0f, 2.5f, 0f), new Vector3(1.85f, 0.8f, 0.12f), Metal());
            Part(root, "Screen", PrimitiveType.Cube, new Vector3(0f, 2.5f, -0.065f), new Vector3(1.66f, 0.62f, 0.01f), EnsureUnlitMaterial("BoardScreen", new Color(0.06f, 0.06f, 0.07f)));
            Material amber = EnsureUnlitMaterial("BoardText", new Color(1f, 0.70f, 0.30f));
            Words(root, "DEPARTURES", new Vector3(0f, 2.72f, -0.075f), 1.4f, 0.12f, new Color(1f, 0.74f, 0.34f));
            for (int line = 0; line < 3; line++)
                Part(root, "Line", PrimitiveType.Cube, new Vector3(-0.2f + line * 0.1f, 2.55f - line * 0.14f, -0.075f), new Vector3(1.2f - line * 0.3f, 0.05f, 0.005f), amber);
            Part(root, "ClockBack", PrimitiveType.Cylinder, new Vector3(0f, 3.25f, 0f), new Vector3(0.42f, 0.04f, 0.42f), Metal(), new Vector3(90f, 0f, 0f));
            Part(root, "ClockFace", PrimitiveType.Cylinder, new Vector3(0f, 3.25f, -0.045f), new Vector3(0.36f, 0.01f, 0.36f), White(), new Vector3(90f, 0f, 0f));
            Part(root, "HourHand", PrimitiveType.Cube, new Vector3(0.03f, 3.27f, -0.06f), new Vector3(0.02f, 0.1f, 0.005f), Ink(), new Vector3(0f, 0f, -60f));
            Part(root, "MinuteHand", PrimitiveType.Cube, new Vector3(0f, 3.3f, -0.065f), new Vector3(0.015f, 0.15f, 0.005f), Ink());
        }

        // ---------------------------------------------------------------- Halloween

        /// <summary>
        /// A pumpkin with a lit face, its foot centre at foot: a squat orange body, a stem, and eyes and a mouth cut out of
        /// the front that glow (the PumpkinGlow material is pushed into HDR with the windows and lamps, so it blooms).
        /// </summary>
        internal static void Pumpkin(Transform parent, Vector3 foot, float scale = 1f)
        {
            var root = Group(parent, "Pumpkin", foot);
            Material skin = EnsureMaterial("PumpkinSkin", new Color(0.86f, 0.40f, 0.10f));
            Material glow = EnsureUnlitMaterial("PumpkinGlow", new Color(1f, 0.70f, 0.24f));
            Material stem = EnsureMaterial("PumpkinStem", new Color(0.30f, 0.34f, 0.16f));
            float s = scale;
            Part(root, "Body", PrimitiveType.Sphere, new Vector3(0f, 0.2f * s, 0f), new Vector3(0.52f, 0.4f, 0.48f) * s, skin);
            foreach (float x in new[] { -0.15f, 0.15f })
                Part(root, "Rib", PrimitiveType.Sphere, new Vector3(x * s, 0.2f * s, 0f), new Vector3(0.3f, 0.38f, 0.46f) * s, skin);
            Part(root, "Stem", PrimitiveType.Cube, new Vector3(0.02f * s, 0.43f * s, 0f), new Vector3(0.07f, 0.1f, 0.07f) * s, stem, new Vector3(0f, 0f, 12f));
            float z = -0.225f * s;
            foreach (float x in new[] { -0.1f, 0.1f })
                Part(root, "Eye", PrimitiveType.Cube, new Vector3(x * s, 0.24f * s, z), new Vector3(0.07f, 0.07f, 0.02f) * s, glow, new Vector3(0f, 0f, 45f));
            Part(root, "Mouth", PrimitiveType.Cube, new Vector3(0f, 0.11f * s, z), new Vector3(0.2f, 0.035f, 0.02f) * s, glow);
            foreach (float x in new[] { -0.1f, 0.1f })
                Part(root, "MouthCorner", PrimitiveType.Cube, new Vector3(x * s, 0.135f * s, z), new Vector3(0.05f, 0.035f, 0.02f) * s, glow, new Vector3(0f, 0f, x > 0f ? -35f : 35f));
            FurnitureKit.ContactShadow(parent, foot, 0.7f * s, 0.5f * s);
        }

        /// <summary>
        /// A string hung between two points with a few paper bats on it: a slack line, and a flat black bat hanging from
        /// it every so often, wings out. Quiet on purpose; three or four bats, never a swarm.
        /// </summary>
        internal static void PaperBats(Transform parent, Vector3 from, Vector3 to, int bats, float sag = 0.45f)
        {
            var root = Group(parent, "PaperBats", Vector3.zero);
            Material twine = EnsureUnlitMaterial("Twine", new Color(0.62f, 0.54f, 0.42f));
            Material paper = EnsureMaterial("PaperBat", new Color(0.10f, 0.09f, 0.13f));
            const int segments = 10;
            Vector3 previous = from;
            for (int i = 1; i <= segments; i++)
            {
                float t = i / (float)segments;
                Vector3 point = Vector3.Lerp(from, to, t) + Vector3.down * sag * 4f * t * (1f - t);
                Vector3 span = point - previous;
                Part(root, "String", PrimitiveType.Cube, (previous + point) * 0.5f, new Vector3(span.magnitude + 0.01f, 0.012f, 0.012f), twine,
                    new Vector3(0f, 0f, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg));
                previous = point;
            }
            for (int i = 0; i < bats; i++)
            {
                float t = (i + 1f) / (bats + 1f);
                Vector3 hang = Vector3.Lerp(from, to, t) + Vector3.down * sag * 4f * t * (1f - t);
                Part(root, "Thread", PrimitiveType.Cube, hang + Vector3.down * 0.1f, new Vector3(0.01f, 0.2f, 0.01f), twine);
                var bat = Group(root, "Bat", hang + new Vector3(0f, -0.3f, 0f));
                float size = 0.85f + 0.3f * ((i * 37) % 5) / 4f;
                Part(bat, "Body", PrimitiveType.Cube, Vector3.zero, new Vector3(0.07f, 0.12f, 0.015f) * size, paper);
                Part(bat, "Ear", PrimitiveType.Cube, new Vector3(0f, 0.075f, 0f) * size, new Vector3(0.05f, 0.04f, 0.015f) * size, paper);
                foreach (float side in new[] { -1f, 1f })
                {
                    Part(bat, "Wing", PrimitiveType.Cube, new Vector3(side * 0.12f, 0.025f, 0f) * size, new Vector3(0.18f, 0.05f, 0.012f) * size, paper, new Vector3(0f, 0f, side * 14f));
                    Part(bat, "WingTip", PrimitiveType.Cube, new Vector3(side * 0.24f, -0.02f, 0f) * size, new Vector3(0.1f, 0.04f, 0.012f) * size, paper, new Vector3(0f, 0f, -side * 28f));
                }
            }
        }
    }
}
