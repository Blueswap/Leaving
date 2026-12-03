using System.Linq;
using Leaving.World;
using TMPro;
using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// What stands at the ends of each area. The walk used to stop at an invisible limit with the world carrying on
    /// past it. Now the camera stops there too (AreaCameraBounds) and the world gives an everyday reason the way is
    /// shut, the kind a player accepts without a second thought:
    /// <list type="bullet">
    /// <item>roads and lanes are up for roadworks: striped barriers with blinking amber lamps, traffic cones, a
    /// ROAD CLOSED sign, a dug-up heap of soil with a shovel left in it;</item>
    /// <item>footpaths (the hill, the river, the park) are closed for repair: a striped barrier, FOOTPATH CLOSED,
    /// cones and a heap of gravel;</item>
    /// <item>a platform ends at a railing with NO PUBLIC ACCESS BEYOND THIS POINT;</item>
    /// <item>an end with a way on (an exit within reach of the limit) has a signpost pointing that way, outdoors
    /// (the street's bus stop and rooms' doors already say it), a little before the limit so the player walks past
    /// it toward the way on.</item>
    /// </list>
    /// Rooms are skipped: they end in walls. Blockers stand just past the limit, so the player stops against them.
    /// </summary>
    internal static class EdgeKit
    {
        enum Kind { None, Road, Footpath, Platform }

        static Kind KindOf(Area area)
        {
            switch (area.name)
            {
                case "Bedroom":
                case "Kitchen":
                    return Kind.None;
                case "Street":
                case "Lane":
                case "BusStop":
                case "Path":
                    return Kind.Road;
                case "Station":
                    return Kind.Platform;
                default:
                    return Kind.Footpath;
            }
        }

        // An exit this close to a limit is that end's way on.
        const float ExitReach = 2.5f;

        static Material Wood() => EnsureMaterial("FencePaint", new Color(0.56f, 0.44f, 0.32f));
        static Material Board() => EnsureMaterial("SignBoard", new Color(0.88f, 0.82f, 0.68f));
        static Material Metal() => EnsureMaterial("DarkMetal", new Color(0.20f, 0.21f, 0.24f));
        static Material Red() => EnsureMaterial("SignRed", new Color(0.78f, 0.16f, 0.12f));
        static Material White() => EnsureMaterial("ReflectWhite", new Color(0.93f, 0.92f, 0.88f));
        static Material Orange() => EnsureMaterial("ConeOrange", new Color(0.96f, 0.42f, 0.10f));
        static Material Rubber() => EnsureMaterial("ConeBase", new Color(0.12f, 0.12f, 0.13f));
        static Material Soil() => EnsureMaterial("Spoil", new Color(0.40f, 0.29f, 0.20f));
        static Material Gravel() => EnsureMaterial("Gravel", new Color(0.62f, 0.60f, 0.56f));
        static Material Lens() => EnsureUnlitMaterial("WarningLamp", new Color(1.6f, 0.75f, 0.12f));

        /// <summary>Marks both ends of every area in the open chapter scene. Call after the exits are added.</summary>
        internal static void MarkEdges()
        {
            var manager = Object.FindAnyObjectByType<AreaManager>(FindObjectsInactive.Include);
            if (manager == null)
                return;
            Physics.SyncTransforms();
            AreaExit[] exits = Object.FindObjectsByType<AreaExit>(FindObjectsInactive.Include);
            int count = 0;

            foreach (Area area in manager.Areas)
            {
                Kind kind = KindOf(area);
                if (kind == Kind.None)
                    continue;
                foreach (int side in new[] { -1, 1 })
                {
                    float limit = side < 0 ? area.MinX : area.MaxX;
                    bool wayOn = exits.Any(e => e.GetComponentInParent<Area>(true) == area && Mathf.Abs(e.transform.position.x - limit) < ExitReach);
                    var root = new GameObject(side < 0 ? "EdgeLeft" : "EdgeRight").transform;
                    root.SetParent(area.transform, false);
                    root.position = Vector3.zero;

                    if (wayOn)
                    {
                        if (area.name != "Street")
                            Signpost(root, limit - side * 1.6f, side);
                        continue;
                    }
                    switch (kind)
                    {
                        case Kind.Road:
                            Roadworks(root, limit, side, count++);
                            break;
                        case Kind.Footpath:
                            FootpathWorks(root, limit, side, count++);
                            break;
                        case Kind.Platform:
                            PlatformEnd(root, limit, side);
                            break;
                    }
                }
            }
        }

        // ---------------------------------------------------------------- the scenes at the ends

        /// <summary>The road is up: two barriers, cones, a ROAD CLOSED sign and the heap from the dig.</summary>
        static void Roadworks(Transform root, float limit, int side, int seed)
        {
            float At(float offset) => limit + side * offset;
            Barrier(root, At(1.0f), -0.3f, side, seed * 0.37f);
            Barrier(root, At(2.6f), 0.9f, side, seed * 0.37f + 0.5f);
            ClosedSign(root, At(1.9f), 0.25f, "ROAD\nCLOSED");
            Cone(root, At(0.55f), -1.4f);
            Cone(root, At(1.7f), -1.6f);
            Cone(root, At(2.8f), -1.3f);
            Heap(root, At(2.4f), 2.0f, Soil(), 1.9f, 0.6f, true);
        }

        /// <summary>The footpath is closed for repair: a barrier, FOOTPATH CLOSED, cones and a heap of gravel.</summary>
        static void FootpathWorks(Transform root, float limit, int side, int seed)
        {
            float At(float offset) => limit + side * offset;
            Barrier(root, At(1.0f), -0.2f, side, seed * 0.37f);
            ClosedSign(root, At(2.0f), 0.5f, "FOOTPATH\nCLOSED");
            Cone(root, At(0.55f), -1.3f);
            Cone(root, At(2.2f), -1.2f);
            Heap(root, At(2.7f), 1.6f, Gravel(), 1.4f, 0.45f, true);
        }

        /// <summary>The end of the platform: a railing across it and a sign.</summary>
        static void PlatformEnd(Transform root, float limit, int side)
        {
            float x = limit + side * 0.6f, y = Ground(limit - side * 0.5f);
            for (int i = 0; i < 4; i++)
                Solid(root, "RailPost", PrimitiveType.Cylinder, new Vector3(x, y + 0.55f, -1.5f + i * 1.0f), new Vector3(0.07f, 0.55f, 0.07f), Metal());
            Solid(root, "RailTop", PrimitiveType.Cube, new Vector3(x, y + 1.1f, 0f), new Vector3(0.07f, 0.07f, 3.2f), Metal());
            Solid(root, "RailMid", PrimitiveType.Cube, new Vector3(x, y + 0.6f, 0f), new Vector3(0.05f, 0.05f, 3.2f), Metal());
            // The sign stands behind the railing, back from the camera, so the screen edge does not cut it.
            float sx = limit + side * 1.2f, sz = 0.7f;
            Solid(root, "SignLeg", PrimitiveType.Cube, new Vector3(sx - 0.42f, y + 1.0f, sz), new Vector3(0.06f, 2.0f, 0.06f), Metal());
            Solid(root, "SignLeg", PrimitiveType.Cube, new Vector3(sx + 0.42f, y + 1.0f, sz), new Vector3(0.06f, 2.0f, 0.06f), Metal());
            Solid(root, "SignFace", PrimitiveType.Cube, new Vector3(sx, y + 1.85f, sz - 0.04f), new Vector3(1.1f, 0.5f, 0.04f), White());
            Solid(root, "SignBand", PrimitiveType.Cube, new Vector3(sx, y + 2.06f, sz - 0.065f), new Vector3(1.1f, 0.08f, 0.02f), Red());
            Words(root, "NO PUBLIC ACCESS\nBEYOND THIS POINT", new Vector3(sx, y + 1.81f, sz - 0.07f), 1.0f, 0.34f, new Color(0.15f, 0.15f, 0.17f));
        }

        /// <summary>A wooden signpost with an arrow board pointing the way on.</summary>
        static void Signpost(Transform root, float x, int side)
        {
            float y = Ground(x);
            Solid(root, "SignPost", PrimitiveType.Cube, new Vector3(x, y + 0.75f, 0.9f), new Vector3(0.1f, 1.5f, 0.1f), Wood());
            Solid(root, "Arrow", PrimitiveType.Cube, new Vector3(x + side * 0.18f, y + 1.3f, 0.84f), new Vector3(0.62f, 0.2f, 0.04f), Board());
            Solid(root, "ArrowTip", PrimitiveType.Cube, new Vector3(x + side * 0.49f, y + 1.3f, 0.84f), new Vector3(0.15f, 0.15f, 0.04f), Board(), new Vector3(0f, 0f, 45f));
        }

        // ---------------------------------------------------------------- pieces

        /// <summary>
        /// A roadworks barrier facing the camera: a red-and-white striped board on splayed legs, a lower plain rail,
        /// and an amber lamp that blinks on the end nearest the player, clear of the sign behind.
        /// </summary>
        static void Barrier(Transform root, float x, float z, int side, float phase)
        {
            float y = Ground(x);
            var barrier = new GameObject("Barrier").transform;
            barrier.SetParent(root, false);
            barrier.position = new Vector3(x, y, z);
            const float width = 1.5f, stripes = 6;
            for (int i = 0; i < stripes; i++)
            {
                float sx = -width * 0.5f + (i + 0.5f) * width / stripes;
                Solid(barrier, "Stripe", PrimitiveType.Cube, barrier.position + new Vector3(sx, 0.92f, 0f),
                    new Vector3(width / stripes, 0.22f, 0.04f), i % 2 == 0 ? Red() : White());
            }
            Solid(barrier, "Rail", PrimitiveType.Cube, barrier.position + new Vector3(0f, 0.5f, 0f), new Vector3(width, 0.1f, 0.04f), White());
            foreach (float lx in new[] { -0.62f, 0.62f })
                foreach (float lean in new[] { -14f, 14f })
                    Solid(barrier, "Leg", PrimitiveType.Cube, barrier.position + new Vector3(lx, 0.5f, lean * 0.012f),
                        new Vector3(0.06f, 1.05f, 0.06f), Metal(), new Vector3(lean, 0f, 0f));

            // The lamp: a dark housing on a stem, an amber lens and a little light, blinking.
            Vector3 lamp = barrier.position + new Vector3(-side * (width * 0.5f - 0.1f), 1.18f, -0.02f);
            Solid(barrier, "LampStem", PrimitiveType.Cube, lamp + new Vector3(0f, -0.09f, 0f), new Vector3(0.04f, 0.12f, 0.04f), Rubber());
            Solid(barrier, "LampHousing", PrimitiveType.Cylinder, lamp, new Vector3(0.2f, 0.03f, 0.2f), Rubber(), new Vector3(90f, 0f, 0f));
            GameObject lens = Solid(barrier, "LampLens", PrimitiveType.Sphere, lamp + new Vector3(0f, 0f, -0.04f), new Vector3(0.16f, 0.16f, 0.08f), Lens());
            var glow = new GameObject("LampLight").AddComponent<Light>();
            glow.transform.SetParent(barrier, false);
            glow.transform.position = lamp + new Vector3(0f, 0f, -0.3f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.6f, 0.15f);
            // Small and soft: it lights the barrier, not the player beside it.
            glow.range = 1.4f;
            glow.intensity = 0.6f;
            glow.shadows = LightShadows.None;
            var blink = barrier.gameObject.AddComponent<BlinkingLamp>();
            Set(blink, "lens", lens.GetComponent<Renderer>());
            Set(blink, "glow", glow);
            Set(blink, "phase", Mathf.Repeat(phase, 1f));
        }

        /// <summary>A red closed sign on a stand: white letters, a white border.</summary>
        static void ClosedSign(Transform root, float x, float z, string text)
        {
            float y = Ground(x);
            Solid(root, "SignLeg", PrimitiveType.Cube, new Vector3(x - 0.38f, y + 0.85f, z), new Vector3(0.06f, 1.7f, 0.06f), Metal());
            Solid(root, "SignLeg", PrimitiveType.Cube, new Vector3(x + 0.38f, y + 0.85f, z), new Vector3(0.06f, 1.7f, 0.06f), Metal());
            Solid(root, "SignBorder", PrimitiveType.Cube, new Vector3(x, y + 1.75f, z - 0.04f), new Vector3(1.04f, 0.62f, 0.03f), White());
            Solid(root, "SignFace", PrimitiveType.Cube, new Vector3(x, y + 1.75f, z - 0.06f), new Vector3(0.94f, 0.52f, 0.02f), Red());
            Words(root, text, new Vector3(x, y + 1.75f, z - 0.075f), 0.86f, 0.44f, new Color(0.97f, 0.96f, 0.92f));
        }

        /// <summary>A traffic cone: a square black base and an orange cone with a white reflective band.</summary>
        static void Cone(Transform root, float x, float z)
        {
            float y = Ground(x);
            var cone = new GameObject("Cone").transform;
            cone.SetParent(root, false);
            Solid(cone, "Base", PrimitiveType.Cube, new Vector3(x, y + 0.02f, z), new Vector3(0.38f, 0.04f, 0.38f), Rubber());
            // Stacked rings narrowing to the top; the third is the white band.
            const int rings = 6;
            for (int i = 0; i < rings; i++)
            {
                float t0 = i / (float)rings, t1 = (i + 1) / (float)rings;
                float radius = Mathf.Lerp(0.15f, 0.035f, (t0 + t1) * 0.5f);
                float height = 0.56f / rings;
                Solid(cone, "Ring", PrimitiveType.Cylinder, new Vector3(x, y + 0.04f + height * (i + 0.5f), z),
                    new Vector3(radius * 2f, height * 0.5f, radius * 2f), i == 3 ? White() : Orange());
            }
        }

        /// <summary>A heap (soil from a dig, or gravel), with a shovel stuck in it.</summary>
        static void Heap(Transform root, float x, float z, Material material, float width, float height, bool shovel)
        {
            float y = Ground(x);
            Solid(root, "Heap", PrimitiveType.Sphere, new Vector3(x, y, z), new Vector3(width, height * 2f, width * 0.7f), material);
            Solid(root, "HeapSide", PrimitiveType.Sphere, new Vector3(x + width * 0.35f, y, z + 0.2f), new Vector3(width * 0.6f, height * 1.3f, width * 0.5f), material);
            if (!shovel)
                return;
            Vector3 foot = new Vector3(x - width * 0.15f, y + height * 0.7f, z - 0.3f);
            Solid(root, "ShovelBlade", PrimitiveType.Cube, foot, new Vector3(0.22f, 0.28f, 0.03f), Metal(), new Vector3(0f, 0f, 18f));
            Solid(root, "ShovelHandle", PrimitiveType.Cylinder, foot + new Vector3(-0.18f, 0.55f, 0f), new Vector3(0.04f, 0.45f, 0.04f), Wood(), new Vector3(0f, 0f, 18f));
            Solid(root, "ShovelGrip", PrimitiveType.Cube, foot + new Vector3(-0.32f, 1.0f, 0f), new Vector3(0.16f, 0.04f, 0.04f), Wood(), new Vector3(0f, 0f, 18f));
        }

        /// <summary>Flat lettering facing the camera, fitted inside a width and height.</summary>
        static void Words(Transform root, string text, Vector3 position, float width, float height, Color colour)
        {
            var words = new GameObject("Words").AddComponent<TextMeshPro>();
            words.transform.SetParent(root, false);
            words.transform.position = position;
            words.text = text;
            // Signs in the game's own face, not the default sans.
            words.font = MenuArt.Serif();
            words.color = colour;
            words.fontStyle = FontStyles.Bold;
            words.alignment = TextAlignmentOptions.Center;
            words.enableAutoSizing = true;
            words.fontSizeMin = 0.5f;
            words.fontSizeMax = 4f;
            words.rectTransform.sizeDelta = new Vector2(width, height);
        }

        /// <summary>The ground's height at x on the walk line, from whatever collider is there.</summary>
        static float Ground(float x)
        {
            return Physics.Raycast(new Vector3(x, 60f, 0f), Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore)
                ? hit.point.y
                : 0f;
        }

        static GameObject Solid(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, Vector3 euler = default)
        {
            GameObject part = AddPrimitive(parent, name, type, Vector3.zero, scale, material);
            part.transform.position = position;
            part.transform.rotation = Quaternion.Euler(euler);
            // Only looks: the walk limit does the stopping, and a collider here could be taken for ground.
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }
    }
}
