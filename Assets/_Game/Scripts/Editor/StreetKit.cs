using System.Collections.Generic;
using Leaving.World;
using TMPro;
using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>
    /// The narrator's street, the same in every chapter: the bus stop at one end, Wren's old house with the gate, the
    /// mailbox, the neighbours, and Mrs Pell's corner shop with the narrator's room upstairs. Every chapter starts here,
    /// stepping out of the shop, and comes back here to sleep, so the walk becomes familiar; what changes is the light,
    /// the season's small details and what the neighbours have to say.
    /// Positions are relative to the area. The chapter adds the exits, using these positions.
    /// </summary>
    internal static class StreetKit
    {
        internal const float BusStopX = -15f, GateX = -10f, MailboxX = -7.5f, BrockX = -5f, PipX = -1f;
        internal const float ShopWindowX = 6f, PellX = 8.5f, DoorX = 11f, FarEndX = 15f;
        /// <summary>Where the player arrives stepping out of the shop, and coming back from the bus stop.</summary>
        internal const float FromRoomX = 9.6f, FromAwayX = -13.4f;
        internal const float MinX = -16f, MaxX = 16f;

        static Material Metal() => EnsureMaterial("DarkMetal", new Color(0.20f, 0.21f, 0.24f));
        static Material Glow() => EnsureUnlitMaterial("WindowGlow", new Color(1f, 0.84f, 0.45f));
        static Material Dark() => EnsureMaterial("WindowDark", new Color(0.12f, 0.13f, 0.18f));

        /// <summary>
        /// Builds the street into an area. Node names: {prefix}_Pell, _Brock, _Pip, _ShopWindow; the gate and the
        /// mailbox use the names given, since Chapter 3 already has its own.
        /// </summary>
        internal static void Build(Transform area, int chapter, string prefix, string groundMesh, string gateNode, string mailboxNode)
        {
            Material pavement = EnsureMaterial("Pavement", new Color(0.50f, 0.49f, 0.47f));
            AddGround(area, groundMesh, -36f, 36f, 3.2f, _ => 0f, pavement, EnsureMaterial("Kerb", new Color(0.34f, 0.33f, 0.33f)));
            var scenery = new GameObject("Scenery").transform;
            scenery.SetParent(area, false);
            AddPrimitive(scenery, "Gardens", PrimitiveType.Cube, new Vector3(0f, -0.05f, 60f), new Vector3(400f, 0.1f, 113.6f),
                EnsureMaterial("DuskGrass", new Color(0.34f, 0.40f, 0.28f)));

            Material fence = EnsureMaterial("FencePaint", new Color(0.74f, 0.72f, 0.68f));
            Material roof = EnsureMaterial("HouseRoof", new Color(0.50f, 0.20f, 0.14f));
            Material[] walls =
            {
                EnsureMaterial("HouseWall", new Color(0.88f, 0.80f, 0.66f)),
                EnsureMaterial("HouseWallBlue", new Color(0.58f, 0.66f, 0.72f)),
                EnsureMaterial("HouseWallSage", new Color(0.62f, 0.68f, 0.56f))
            };
            // Far enough apart that neighbouring roofs never overlap (and flicker where they meet).
            float[] houses = { -23f, -16.5f, GateX, -3.5f, 16f, 22.5f };
            for (int i = 0; i < houses.Length; i++)
            {
                bool wrens = Mathf.Approximately(houses[i], GateX);
                AddHouse(scenery, wrens ? "WrensOldHouse" : "House", new Vector3(houses[i], 0f, 9.5f), new Vector3(5.6f, 4.2f, 5f),
                    wrens ? EnsureMaterial("HouseWallGrey", new Color(0.46f, 0.46f, 0.48f)) : walls[i % walls.Length], roof, wrens ? Dark() : Glow());
                AddPrimitive(scenery, "Fence", PrimitiveType.Cube, new Vector3(houses[i] - 1.9f, 0.45f, 3.4f), new Vector3(2.6f, 0.9f, 0.08f), fence);
                AddPrimitive(scenery, "Fence", PrimitiveType.Cube, new Vector3(houses[i] + 1.9f, 0.45f, 3.4f), new Vector3(2.6f, 0.9f, 0.08f), fence);
            }
            // The next street over, seen across the back gardens: whole houses with roofs and lit windows, not blank walls.
            float[] behind = { -26f, -17f, -8f, 1f, 10f, 19f, 28f };
            for (int i = 0; i < behind.Length; i++)
                AddHouse(scenery, "HouseBehind", new Vector3(behind[i], 0f, 26f + (i % 2) * 3f), new Vector3(7f, 4.6f + (i % 3) * 0.5f, 6f),
                    walls[(i + 1) % walls.Length], roof, i % 3 == 1 ? Dark() : Glow());

            // Between the buildings, the way through to the back is closed: a timber side gate where houses stand close,
            // a garden wall with a door, a tree and a shed roof over it beside the shop. No gap shows empty ground.
            var fronts = new List<(float From, float To)>();
            foreach (float x in houses)
                fronts.Add((x - 2.8f, x + 2.8f));
            fronts.Add((ShopFromX, ShopToX));
            fronts.Sort((a, b) => a.From.CompareTo(b.From));
            for (int i = 0; i + 1 < fronts.Count; i++)
            {
                float from = fronts[i].To, to = fronts[i + 1].From;
                if (to - from > 0.1f)
                    CloseGap(scenery, from, to, chapter * 10 + i, fence);
            }
            AddDistantHills(scenery, EnsureMaterial("DuskHillFar", new Color(0.32f, 0.31f, 0.46f)), EnsureMaterial("DuskHill", new Color(0.24f, 0.25f, 0.38f)));
            ScatterTrees(scenery, 91 + chapter, 22, new Rect(-40f, 16f, 80f, 30f), _ => 0f, AutumnFoliage());

            BuildShop(scenery);
            BuildBusStop(scenery);
            AddStreetLamp(scenery, new Vector3(-6.4f, 0f, 2.6f));
            AddStreetLamp(scenery, new Vector3(13f, 0f, 2.6f));

            // Wren's gate, and the mailbox with her name on it.
            GameObject gate = AddSpot(area, "Gate", GateX, 0f, "Look at the gate", gateNode, 0.8f, 1.9f);
            AddPrimitive(gate.transform, "PostLeft", PrimitiveType.Cube, new Vector3(-0.6f, 0.6f, 3.4f), new Vector3(0.16f, 1.2f, 0.16f), fence);
            AddPrimitive(gate.transform, "PostRight", PrimitiveType.Cube, new Vector3(0.6f, 0.6f, 3.4f), new Vector3(0.16f, 1.2f, 0.16f), fence);
            PropKit.BarGate(gate.transform, new Vector3(0f, 0f, 3.4f), 1.04f, 1.0f, Metal());
            if (chapter == 5)
            {
                // A wreath on the gate.
                Material holly = EnsureMaterial("Wreath", new Color(0.22f, 0.36f, 0.24f));
                for (int i = 0; i < 10; i++)
                {
                    float a = i / 10f * Mathf.PI * 2f;
                    AddPrimitive(gate.transform, "Wreath", PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.22f, 0.62f + Mathf.Sin(a) * 0.22f, 3.36f), Vector3.one * 0.13f, holly);
                }
                AddPrimitive(gate.transform, "Ribbon", PrimitiveType.Cube, new Vector3(0f, 0.4f, 3.35f), new Vector3(0.1f, 0.14f, 0.02f), EnsureMaterial("MailboxRed", new Color(0.66f, 0.20f, 0.16f)));
            }
            GameObject mailbox = AddSpot(area, "Mailbox", MailboxX, 0f, "Look", mailboxNode, 0.6f, 1.9f);
            PropKit.Mailbox(mailbox.transform, new Vector3(0f, 0f, 1.8f), EnsureMaterial("MailboxRed", new Color(0.66f, 0.20f, 0.16f)));

            AddSpot(area, "ShopWindow", ShopWindowX, 0f, "Look in the window", prefix + "_ShopWindow", 0.8f, 2.4f);

            // The season's small details.
            if (chapter == 1 || chapter == 3 || chapter == 5)
                AddFallenLeaves(scenery, chapter);
            if (chapter == 2)
                AddPrimitive(scenery, "Puddle", PrimitiveType.Cylinder, new Vector3(PipX + 1.6f, 0.01f, 0.9f), new Vector3(1.6f, 0.005f, 0.7f),
                    EnsureWaterMaterial("Puddle", new Color(0.50f, 0.54f, 0.66f), new Color(0.74f, 0.70f, 0.80f),
                        new Color(0.40f, 0.40f, 0.48f), Color.black, 1f, 6f, 14f, 0f));

            // The neighbours. Pip grows a little each autumn.
            AddNeighbour(area, CharacterKit.Brock, new Vector3(BrockX, 0f, 0.7f), false, prefix + "_Brock", 1f);
            AddNeighbour(area, CharacterKit.Pip, new Vector3(PipX, 0f, 0.5f), true, prefix + "_Pip", 0.52f + chapter * 0.05f);
            AddNeighbour(area, CharacterKit.Pell, new Vector3(PellX, 0f, 0.9f), true, prefix + "_Pell", 0.95f);
        }

        // The shop's frontage along the street (BuildShop: centred on 8.5, eight wide).
        const float ShopFromX = 4.5f, ShopToX = 12.5f;

        /// <summary>
        /// Closes the gap between two buildings so the eye stops at the street. A narrow gap gets a tall timber side
        /// gate with a bush leaning over it; a wide one gets a brick garden wall with coping and a wooden door, a tree
        /// behind it and the roof of a shed showing over the top.
        /// </summary>
        static void CloseGap(Transform scenery, float from, float to, int seed, Material fence)
        {
            float width = to - from, centre = (from + to) * 0.5f;
            const float z = 7.3f;
            Color[] greens = { new Color(0.34f, 0.44f, 0.26f), new Color(0.62f, 0.46f, 0.22f), new Color(0.44f, 0.50f, 0.28f) };
            if (width < 2f)
            {
                AddPrimitive(scenery, "SideGate", PrimitiveType.Cube, new Vector3(centre, 0.95f, z), new Vector3(width + 0.1f, 1.9f, 0.06f), fence);
                for (float x = from + 0.12f; x < to; x += 0.16f)
                    AddPrimitive(scenery, "Board", PrimitiveType.Cube, new Vector3(x, 0.95f, z - 0.04f), new Vector3(0.02f, 1.9f, 0.01f),
                        EnsureMaterial("FenceSeam", new Color(0.52f, 0.50f, 0.46f)));
                AddPrimitive(scenery, "GateRail", PrimitiveType.Cube, new Vector3(centre, 1.75f, z - 0.05f), new Vector3(width, 0.08f, 0.04f), fence);
                PaintKit.AddCanopy(scenery, "OverTheGate", new Vector3(centre, 2.3f, z + 0.8f), width + 1.6f, 1.4f, greens[seed % greens.Length], seed % 6);
                return;
            }
            Material brick = EnsureMaterial("ShopBrick", new Color(0.56f, 0.36f, 0.30f));
            Material coping = EnsureMaterial("Stone", new Color(0.55f, 0.54f, 0.52f));
            AddPrimitive(scenery, "GardenWall", PrimitiveType.Cube, new Vector3(centre, 1.05f, z), new Vector3(width + 0.1f, 2.1f, 0.3f), brick);
            AddPrimitive(scenery, "Coping", PrimitiveType.Cube, new Vector3(centre, 2.14f, z), new Vector3(width + 0.2f, 0.08f, 0.38f), coping);
            // A wooden door in the wall, off centre, with a latch.
            float door = from + width * 0.35f;
            AddPrimitive(scenery, "GardenDoor", PrimitiveType.Cube, new Vector3(door, 0.9f, z - 0.17f), new Vector3(0.95f, 1.8f, 0.05f),
                EnsureMaterial("HouseDark", new Color(0.30f, 0.21f, 0.17f)));
            AddPrimitive(scenery, "DoorLintel", PrimitiveType.Cube, new Vector3(door, 1.86f, z - 0.17f), new Vector3(1.15f, 0.12f, 0.08f), coping);
            AddPrimitive(scenery, "Latch", PrimitiveType.Cube, new Vector3(door + 0.32f, 1f, z - 0.21f), new Vector3(0.08f, 0.03f, 0.03f), Metal());
            // Over the wall: a shed roof, a tree, ivy along the coping.
            AddMesh(scenery, "ShedRoof", EnsureRoofMesh(), new Vector3(from + width * 0.72f, 2.0f, z + 1.6f), new Vector3(2.2f, 0.9f, 2f),
                EnsureMaterial("HouseRoof", new Color(0.50f, 0.20f, 0.14f)));
            PaintKit.AddTrunk(scenery, "YardTree", new Vector3(from + width * 0.25f, 0f, z + 2.4f), 0.3f, 4.2f, new Color(0.30f, 0.22f, 0.17f));
            PaintKit.AddCanopy(scenery, "YardTree", new Vector3(from + width * 0.25f, 4.6f, z + 2.3f), 3.4f, 2.8f, greens[1], seed % 6);
            for (int i = 0; i < 3; i++)
                PaintKit.AddBush(scenery, "Ivy", new Vector3(from + width * (0.15f + i * 0.33f), 1.9f, z - 0.05f), 1.2f, 0.6f, greens[(seed + i) % greens.Length], (seed + i) % 6);
        }

        /// <summary>
        /// Leaves heaped against the fences and drifted along the kerb: low piles, and loose maple leaves lying on the
        /// pavement at all angles.
        /// </summary>
        static void AddFallenLeaves(Transform scenery, int chapter)
        {
            Color[] colours = { new Color(0.86f, 0.36f, 0.16f), new Color(0.93f, 0.62f, 0.20f), new Color(0.78f, 0.28f, 0.14f), new Color(0.90f, 0.76f, 0.30f) };
            var random = new System.Random(300 + chapter);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            // Heaps against the fence line, where the wind leaves them.
            for (int i = 0; i < 7; i++)
            {
                float x = -13f + i * 4.3f + Next(-0.6f, 0.6f);
                PaintKit.AddLeafPile(scenery, "LeafHeap", new Vector3(x, 0f, 3.0f), Next(1.2f, 1.9f), i, Color.white);
            }
            // Loose leaves on the pavement, lying almost flat.
            Sprite leaf = MenuArt.MenuLeaf();
            for (int i = 0; i < 46; i++)
            {
                SpriteRenderer one = AddSprite(scenery, "Leaf", leaf);
                one.transform.localPosition = new Vector3(Next(-15f, 15f), 0.01f, Next(-1.2f, 2.6f));
                one.transform.localRotation = Quaternion.Euler(80f, Next(0f, 360f), 0f);
                one.transform.localScale = Vector3.one * Next(0.18f, 0.3f);
                Color colour = colours[random.Next(colours.Length)];
                one.color = colour * PaintKit.SceneLight;
            }
        }

        /// <summary>The street as an area of its own, with the chapter's nodes, its ambience and nothing linked yet.</summary>
        internal static Area AddStreet(Transform areas, float originX, int chapter, string prefix)
        {
            Area street = SceneKit.AddArea(areas, "Street", "Your street", originX, MinX, MaxX);
            Build(street.transform, chapter, prefix, "HomeStreet_Ground", prefix + "_StreetGate", prefix + "_StreetMailbox");
            AudioKit.AddAmbience(street.transform, AudioKit.Street(), 0.4f);
            return street;
        }

        /// <summary>The player's position stepping out of the shop at the start of a chapter.</summary>
        internal static Vector3 StartPosition(Area street) => new Vector3(street.transform.position.x + FromRoomX, 0f, 0f);

        /// <summary>
        /// Links the street to the room upstairs and to the chapter's first place: the bus stop sets off for it, and
        /// that place's "Go home" exit comes back to the bus stop end.
        /// </summary>
        internal static void Connect(AreaManager manager, Area street, Area bedroom, Area away, float awayArrivalX,
            float awayHomeX, float awayHomeY, string setOff)
        {
            AddExit(manager, street, BusStopX, 0f, setOff, away, awayArrivalX);
            AddExit(manager, away, awayHomeX, awayHomeY, "Go home", street, FromAwayX);
            AddExit(manager, street, DoorX, 0f, "Go up to your room", bedroom, BedroomArrivalX);
            AddExit(manager, bedroom, BedroomDoorX, 0f, "Go downstairs", street, FromRoomX);
        }

        internal static void AddNeighbour(Transform area, CharacterKit.Neighbour who, Vector3 position, bool facingLeft, string node, float scale)
        {
            var holder = new GameObject(who.Name);
            holder.transform.SetParent(area, false);
            holder.transform.localPosition = position;
            CharacterKit.Rig rig = CharacterKit.BuildNeighbour(holder.transform, who);
            rig.Root.localScale = new Vector3(facingLeft ? -scale : scale, scale, 1f);
            AddSpeaker(holder, AddInteractable(holder, "Talk", node, 1f, 1.9f * scale + 0.3f), rig, who.Name);
        }

        /// <summary>Mrs Pell's: a brick corner shop with a lit window full of tea tins, a striped awning, a sign, and the narrator's room above.</summary>
        static void BuildShop(Transform scenery)
        {
            var shop = new GameObject("PellsShop").transform;
            shop.SetParent(scenery, false);
            shop.localPosition = new Vector3(8.5f, 0f, 7f);
            Material brick = EnsureMaterial("ShopBrick", new Color(0.56f, 0.36f, 0.30f));
            Material front = EnsureMaterial("ShopFront", new Color(0.24f, 0.36f, 0.32f));
            AddPrimitive(shop, "Walls", PrimitiveType.Cube, new Vector3(0f, 3.6f, 1.5f), new Vector3(8f, 7.2f, 6f), brick);
            AddMesh(shop, "Roof", EnsureRoofMesh(), new Vector3(0f, 7.2f, 1.5f), new Vector3(8.8f, 3.2f, 6.6f), EnsureMaterial("HouseRoof", new Color(0.50f, 0.20f, 0.14f)));
            AddPrimitive(shop, "Shopfront", PrimitiveType.Cube, new Vector3(0f, 1.6f, -1.55f), new Vector3(7.4f, 3.2f, 0.12f), front);
            AddPrimitive(shop, "ShopWindow", PrimitiveType.Cube, new Vector3(-1.6f, 1.6f, -1.63f), new Vector3(3.6f, 2f, 0.04f), Glow());
            AddPrimitive(shop, "Door", PrimitiveType.Cube, new Vector3(2.5f, 1.2f, -1.63f), new Vector3(1.2f, 2.4f, 0.04f),
                EnsureMaterial("HouseDark", new Color(0.30f, 0.21f, 0.17f)));
            AddPrimitive(shop, "DoorGlass", PrimitiveType.Cube, new Vector3(2.5f, 1.7f, -1.66f), new Vector3(0.7f, 0.8f, 0.02f), Glow());
            // Tea tins in a pyramid in the window.
            Color[] tins = { new Color(0.24f, 0.36f, 0.30f), new Color(0.66f, 0.22f, 0.18f), new Color(0.86f, 0.70f, 0.30f) };
            int index = 0;
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 4 - row; i++, index++)
                    AddPrimitive(shop, "Tin", PrimitiveType.Cylinder, new Vector3(-2.7f + row * 0.22f + i * 0.45f, 0.82f + row * 0.36f, -1.7f), new Vector3(0.3f, 0.17f, 0.3f),
                        EnsureMaterial("TeaTin" + index % 3, tins[index % 3]));
            // The striped awning.
            for (int i = 0; i < 12; i++)
                AddPrimitive(shop, "Awning", PrimitiveType.Cube, new Vector3(-3.4f + i * 0.62f, 3.45f, -2.2f), new Vector3(0.62f, 0.06f, 1.3f),
                    EnsureMaterial(i % 2 == 0 ? "AwningRed" : "AwningCream", i % 2 == 0 ? new Color(0.70f, 0.24f, 0.20f) : new Color(0.94f, 0.88f, 0.76f)))
                    .transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            AddPrimitive(shop, "SignBoard", PrimitiveType.Cube, new Vector3(0f, 4.2f, -1.6f), new Vector3(6.4f, 0.8f, 0.1f), front);
            var sign = new GameObject("Sign");
            sign.transform.SetParent(shop, false);
            sign.transform.localPosition = new Vector3(0f, 4.2f, -1.67f);
            var text = sign.AddComponent<TextMeshPro>();
            text.font = MenuArt.Serif();
            text.text = "PELL'S  ·  TEA & SUNDRIES";
            text.fontSize = 4.2f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.95f, 0.86f, 0.60f);
            text.rectTransform.sizeDelta = new Vector2(6.2f, 0.8f);
            // The narrator's room, upstairs, with its lamp on.
            AddPrimitive(shop, "RoomWindow", PrimitiveType.Cube, new Vector3(1.6f, 5.6f, -1.53f), new Vector3(1.4f, 1.3f, 0.04f), Glow());
            AddPrimitive(shop, "RoomWindowBar", PrimitiveType.Cube, new Vector3(1.6f, 5.6f, -1.56f), new Vector3(0.05f, 1.3f, 0.02f), front);
            AddPrimitive(shop, "OtherWindow", PrimitiveType.Cube, new Vector3(-1.8f, 5.6f, -1.53f), new Vector3(1.4f, 1.3f, 0.04f), Dark());
            // Apples in a crate by the door, and the warm spill of the shop's light onto the pavement.
            AddPrimitive(shop, "Crate", PrimitiveType.Cube, new Vector3(3.6f, 0.25f, -2.4f), new Vector3(0.8f, 0.5f, 0.5f), EnsureMaterial("BenchWood", new Color(0.45f, 0.30f, 0.20f)));
            for (int i = 0; i < 5; i++)
                AddPrimitive(shop, "Apple", PrimitiveType.Sphere, new Vector3(3.35f + i * 0.13f, 0.55f, -2.4f), Vector3.one * 0.14f, EnsureMaterial("AwningRed", new Color(0.70f, 0.24f, 0.20f)));
            InteriorKit.AddBulbLight(shop, new Vector3(-1.6f, 1.6f, -2.6f), 7f, 2.6f, false);
        }

        static void BuildBusStop(Transform scenery)
        {
            var stop = new GameObject("BusStop").transform;
            stop.SetParent(scenery, false);
            stop.localPosition = new Vector3(BusStopX - 0.6f, 0f, 2.4f);
            PropKit.BusStopSign(stop, Vector3.zero);
            PropKit.BusShelter(stop, new Vector3(-2f, 0f, 0.15f), 2.8f, 1f, 2.3f);
        }

        /// <summary>A street lamp whose glow, painted light and real light all match.</summary>
        internal static void AddStreetLamp(Transform parent, Vector3 foot)
        {
            var lamp = new GameObject("Lamp").transform;
            lamp.SetParent(parent, false);
            lamp.localPosition = foot;
            AddPrimitive(lamp, "Pole", PrimitiveType.Cylinder, new Vector3(0f, 1.9f, 0f), new Vector3(0.1f, 1.9f, 0.1f), Metal());
            AddPrimitive(lamp, "Arm", PrimitiveType.Cube, new Vector3(0f, 3.8f, -0.4f), new Vector3(0.08f, 0.08f, 0.9f), Metal());
            AddPrimitive(lamp, "Hood", PrimitiveType.Cylinder, new Vector3(0f, 3.78f, -0.8f), new Vector3(0.42f, 0.06f, 0.42f), Metal());
            AddPrimitive(lamp, "Light", PrimitiveType.Sphere, new Vector3(0f, 3.66f, -0.8f), new Vector3(0.3f, 0.2f, 0.3f), EnsureUnlitMaterial("LampBulb", new Color(1f, 0.92f, 0.72f)));
            PaintKit.AddLightCone(lamp, new Vector3(0f, 3.6f, -0.85f), 3.6f, 2.6f, InteriorKit.LampColour);
            InteriorKit.AddBulbLight(lamp, new Vector3(0f, 3.5f, -0.9f), 8f, 4f, false);
        }
    }
}
