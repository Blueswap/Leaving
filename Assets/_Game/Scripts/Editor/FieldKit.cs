using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Leaving.EditorTools.SceneKit;

namespace Leaving.EditorTools
{
    /// <summary>What a patch of the valley floor is: hedge lines between fields, then the crop or earth in a field.</summary>
    internal enum FieldKind { Hedge, RipeWheat, Stubble, Ploughed, GreenWheat, Pasture }

    /// <summary>
    /// The one field layout of the hill valley. The patchwork texture paints from it and props (sheaves, wheat
    /// bands, bales) ask it what stands under a world position, so a sheaf always lands on stubble and never on a
    /// ploughed field. Everything is a pure function of the texture UV, which tiles, so it needs no stored data.
    /// </summary>
    internal static class FieldKit
    {
        /// <summary>World metres to texture UV; matches the material's _WorldScale.</summary>
        internal const float WorldScale = 1f / 150f;

        const int FieldRows = 5;
        /// <summary>Row stripes per texture repeat; about 1/220 of the texture per row.</summary>
        const float RowCycles = 220f;

        struct Field
        {
            public int Row, Column, Columns;
            public float ColumnU, RowV;
            public bool Hedge;
        }

        static Field Locate(float u, float v)
        {
            u = Mathf.Repeat(u, 1f);
            v = Mathf.Repeat(v, 1f);
            var field = new Field { Row = Mathf.FloorToInt(v * FieldRows) };
            field.RowV = v * FieldRows - field.Row;
            int columns = 3 + (int)(Hash(field.Row, 0, FieldRows, 1, 640) * 3f);
            float shifted = Mathf.Repeat(u + Hash(field.Row, 0, FieldRows, 1, 641), 1f);
            field.Columns = columns;
            field.Column = Mathf.FloorToInt(shifted * columns);
            field.ColumnU = shifted * columns - field.Column;
            field.Hedge = field.RowV < 0.035f || field.ColumnU < 0.02f;
            return field;
        }

        static FieldKind KindOf(Field field)
        {
            if (field.Hedge)
                return FieldKind.Hedge;
            float pick = Hash(field.Column, field.Row, 8, FieldRows, 643);
            if (pick < 0.30f) return FieldKind.RipeWheat;
            if (pick < 0.60f) return FieldKind.Stubble;
            if (pick < 0.75f) return FieldKind.Ploughed;
            if (pick < 0.87f) return FieldKind.GreenWheat;
            return FieldKind.Pasture;
        }

        /// <summary>The kind of ground at texture UV (u, v); tiling-aware.</summary>
        internal static FieldKind KindAt(float u, float v) => KindOf(Locate(u, v));

        /// <summary>
        /// Row direction of the field at (u, v), radians. The stripes use a whole-number wave vector so they join
        /// across texture repeats, and this returns that vector's exact angle.
        /// </summary>
        internal static float RowAngle(float u, float v) => RowAngle(Locate(u, v));

        static float RowAngle(Field field)
        {
            Vector2 wave = RowWave(field);
            return Mathf.Atan2(wave.y, wave.x);
        }

        static Vector2 RowWave(Field field)
        {
            float angle = (Hash(field.Column, field.Row, 8, FieldRows, 650) - 0.5f) * 2.4f;
            // Multiples of eight, so a swath band every eighth row also joins across texture repeats.
            return new Vector2(Mathf.Round(RowCycles * Mathf.Cos(angle) / 8f) * 8f, Mathf.Round(RowCycles * Mathf.Sin(angle) / 8f) * 8f);
        }

        /// <summary>Texture UV of a world position on the valley floor.</summary>
        internal static Vector2 WorldToUv(float x, float z) =>
            new Vector2(Mathf.Repeat(x * WorldScale, 1f), Mathf.Repeat(z * WorldScale, 1f));

        /// <summary>The patchwork pixel at (u, v), seen from far above in late-autumn light.</summary>
        internal static Color Paint(float u, float v)
        {
            u = Mathf.Repeat(u, 1f);
            v = Mathf.Repeat(v, 1f);
            Field field = Locate(u, v);
            FieldKind kind = KindOf(field);
            if (kind == FieldKind.Hedge)
                return new Color(0.34f, 0.32f, 0.16f) * (0.85f + 0.3f * Noise(u, v, 128, 128, 642));

            Vector2 wave = RowWave(field);
            float along = u * wave.x + v * wave.y;
            float row = Mathf.Sin(along * Mathf.PI * 2f);
            // A soft sawtooth: the cut stripes of a mown field are crisper than the round furrows of ploughing.
            float saw = Mathf.Repeat(along, 1f);

            float tone = Hash(field.Column, field.Row, 8, FieldRows, 651);
            // Wider bands (tractor passes) every eighth row, which stay readable once single rows blur with distance.
            float band = Mathf.Sin(along * 0.125f * Mathf.PI * 2f);
            float wash = 0.9f + 0.2f * Noise(u, v, 24, 24, 652) + 0.08f * (tone - 0.5f);
            float fine = Noise(u, v, 256, 256, 653);
            Color colour;
            switch (kind)
            {
                case FieldKind.RipeWheat:
                    // Combed rows: the low sun catches the heads of one side of each row.
                    colour = Color.Lerp(new Color(0.80f, 0.60f, 0.20f), new Color(0.93f, 0.76f, 0.34f), tone);
                    colour *= 1f + 0.30f * row + 0.05f * (fine - 0.5f);
                    break;
                case FieldKind.Stubble:
                    colour = Color.Lerp(new Color(0.78f, 0.68f, 0.42f), new Color(0.84f, 0.74f, 0.48f), tone);
                    colour *= saw < 0.18f ? 0.70f : 1f + 0.10f * row;
                    // A darker swath line every so often, where the cut straw was laid.
                    if (Mathf.Repeat(along * 0.125f, 1f) < 0.06f)
                        colour *= 0.84f;
                    colour *= 1f + 0.06f * (fine - 0.5f);
                    break;
                case FieldKind.Ploughed:
                    colour = Color.Lerp(new Color(0.46f, 0.31f, 0.20f), new Color(0.54f, 0.37f, 0.23f), tone);
                    colour *= 1f + 0.38f * row + 0.1f * (fine - 0.5f);
                    break;
                case FieldKind.GreenWheat:
                    colour = Color.Lerp(new Color(0.40f, 0.48f, 0.22f), new Color(0.48f, 0.54f, 0.27f), tone);
                    colour *= 1f + 0.24f * row + 0.05f * (fine - 0.5f);
                    break;
                default:
                    colour = Color.Lerp(new Color(0.48f, 0.47f, 0.25f), new Color(0.56f, 0.52f, 0.28f), Noise(u, v, 40, 40, 654));
                    colour *= 1f + 0.18f * (fine - 0.5f);
                    break;
            }
            if (kind != FieldKind.Pasture)
                colour *= 1f + 0.12f * band;
            colour *= wash;
            colour.a = 1f;
            return colour;
        }

        // ---------------------------------------------------------------- props standing in the fields

        /// <summary>Depth of one field row in world metres (five rows per texture repeat).</summary>
        const float RowDepth = 1f / (FieldRows * WorldScale);
        /// <summary>The hedge line across the near edge of every field row, in metres (RowV below 0.035).</summary>
        const float HedgeDepth = 0.035f * RowDepth;
        /// <summary>
        /// Props are given depths on a grid this fine. Sprites are sorted by depth, and two overlapping sprites at
        /// the same depth draw in an arbitrary order that flickers; one free slot per prop keeps every depth distinct
        /// while moving no prop more than a few millimetres.
        /// </summary>
        const float DepthSlot = 0.004f;

        static readonly Color Wheat = new Color(0.93f, 0.74f, 0.32f);
        static readonly Color Straw = new Color(0.94f, 0.82f, 0.54f);
        static readonly Color BaleStraw = new Color(0.86f, 0.73f, 0.45f);
        static readonly Color OldStraw = new Color(0.78f, 0.64f, 0.40f);
        static readonly Color Weathered = new Color(0.56f, 0.46f, 0.37f);

        /// <summary>
        /// Stands painted props in the fields inside <paramref name="xz"/>, read from the same layout the texture is
        /// painted from: standing wheat along the near edges of ripe-wheat fields, stooks of sheaves in rows across
        /// stubble with a few round bales and the odd haystack, and post and rail fences along some hedge lines.
        /// Nearer props are sharper and come closer together; farther ones are drawn a little larger than true (so they
        /// still read from the hill), sparser, and paler toward <paramref name="haze"/>, as the forest is.
        /// Each prop's name carries the kind of ground it stands on (<c>Sheaf_Stubble</c>), so tests reading the built
        /// scene can check the match. <paramref name="blocked"/> keeps props out of places such as the river.
        /// With <paramref name="farBank"/> the props are for a strip of far bank in another chapter: <paramref name="xz"/>,
        /// <paramref name="height"/> and <paramref name="blocked"/> are in world coordinates (the bank's ground texture is
        /// world-space, so the field under a prop is read from where it stands in the world, not from where its parent
        /// happens to sit), and only sheaves and bales are stood, with no fences, standing wheat or haystacks.
        /// </summary>
        internal static void Scatter(Transform parent, int seed, Rect xz, Func<float, float, float> height, Func<float, float, bool> blocked, Color haze, bool farBank = false)
        {
            var fields = new GameObject("Fields").transform;
            fields.SetParent(parent, false);
            if (farBank)
            {
                fields.position = Vector3.zero;
                fields.rotation = Quaternion.identity;
            }
            var random = new System.Random(seed);
            float Next(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

            // Depths already taken by painted sprites nearby (hedges, trees), in the props' own space.
            var taken = new HashSet<int>();
            foreach (SpriteRenderer existing in parent.root.GetComponentsInChildren<SpriteRenderer>(true))
                taken.Add(Mathf.RoundToInt(fields.InverseTransformPoint(existing.transform.position).z / DepthSlot));

            // Farther props are drawn a little larger than life: at the far end of the valley they would otherwise be
            // a couple of pixels and read as noise in the texture.
            float Scale(float z) => 1f + 0.9f * Mathf.InverseLerp(70f, 330f, z);
            Color Tint(Color colour, float z) => Color.Lerp(colour, haze, Mathf.InverseLerp(186f, 440f, z) * 0.45f);

            // The foot of a sprite on rolling ground: down to the lowest ground under its width so no daylight shows
            // under the downhill side, but never sunk far below its centre.
            Vector3 Foot(float x, float z, float halfWidth)
            {
                float centre = height(x, z);
                float lowest = Mathf.Min(centre, Mathf.Min(height(x - halfWidth, z), height(x + halfWidth, z)));
                int slot = Mathf.RoundToInt(z / DepthSlot);
                while (!taken.Add(slot))
                    slot++;
                return new Vector3(x, Mathf.Max(lowest, centre - 0.2f), slot * DepthSlot);
            }

            bool Free(float x, float z, float halfWidth) =>
                z >= xz.yMin && z <= xz.yMax && x - halfWidth >= xz.xMin && x + halfWidth <= xz.xMax &&
                !blocked(x - halfWidth, z) && !blocked(x, z) && !blocked(x + halfWidth, z);

            FieldKind KindUnder(float x, float z)
            {
                Vector2 uv = WorldToUv(x, z);
                return KindAt(uv.x, uv.y);
            }

            // Named by the ground actually under the placed prop, read back from where it ended up, so a test that
            // checks the suffix checks the placement and not merely what the scatter meant to do.
            void Name(SpriteRenderer sprite, string prop)
            {
                Vector3 at = sprite.transform.localPosition;
                sprite.name = $"{prop}_{KindUnder(at.x, at.z)}";
            }

            int stubbleFields = 0;
            for (int row = Mathf.FloorToInt(xz.yMin / RowDepth); row * RowDepth < xz.yMax; row++)
            {
                float z0 = row * RowDepth, z1 = z0 + RowDepth, middle = z0 + RowDepth * 0.5f;
                float x = xz.xMin;
                while (x < xz.xMax)
                {
                    Field here = Locate(x * WorldScale, middle * WorldScale);
                    float width = 1f / (here.Columns * WorldScale);
                    float x0 = x - here.ColumnU * width, x1 = x0 + width;
                    x = x1 + 0.01f;
                    Field field = Locate((x0 + x1) * 0.5f * WorldScale, middle * WorldScale);
                    FieldKind kind = KindOf(field);
                    // The field proper, inside the hedges on its near and left edges.
                    float left = x0 + 0.02f * width, near = z0 + HedgeDepth;
                    float scale = Scale(middle);

                    // Fences along one hedge line in five, on the near edge of the field, in the nearer valley.
                    if (!farBank && z0 < 200f && random.Next(5) == 0)
                    {
                        float length = 8f * scale;
                        for (float fx = left + length * 0.5f; fx + length * 0.5f < x1; fx += length)
                        {
                            float fz = z0 + HedgeDepth * 0.5f;
                            if (!Free(fx, fz, length * 0.5f))
                                continue;
                            Name(PaintKit.AddFenceRun(fields, Foot(fx, fz, length * 0.5f), length, Tint(Weathered, fz)), "Fence");
                        }
                    }

                    if (!farBank && kind == FieldKind.RipeWheat && z0 < 160f)
                    {
                        // The front of the standing crop, facing the hill, in overlapping strips.
                        float bandWidth = 6f * scale, bandHeight = 1.1f * scale;
                        float bz = near + 0.4f;
                        for (float bx = left + bandWidth * 0.5f; bx + bandWidth * 0.5f < x1; bx += bandWidth * 0.9f)
                        {
                            if (!Free(bx, bz, bandWidth * 0.5f) || KindUnder(bx, bz) != FieldKind.RipeWheat)
                                continue;
                            Name(PaintKit.AddWheatBand(fields, Foot(bx, bz, bandWidth * 0.5f), bandWidth, bandHeight, Tint(Wheat, bz)), "WheatBand");
                        }
                    }

                    if (kind != FieldKind.Stubble)
                        continue;
                    stubbleFields++;
                    bool InField(float px, float pz, float margin) =>
                        px > left + margin && px < x1 - margin && pz > near + margin && pz < z1 - margin && KindUnder(px, pz) == FieldKind.Stubble;

                    // Stooks in rows across the stubble. RowAngle is the direction across the stripes, so the rows of
                    // stooks run at right angles to it, along the cut lines.
                    if (z0 < 260f)
                    {
                        float angle = RowAngle(field);
                        var across = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        var along = new Vector2(-across.y, across.x);
                        var centre = new Vector2((left + x1) * 0.5f, (near + z1) * 0.5f);
                        float reach = 0.5f * Mathf.Sqrt(width * width + RowDepth * RowDepth);
                        float rowGap = 8f * scale, spacing = 5f * scale;
                        for (float a = -reach; a <= reach; a += rowGap)
                        for (float b = -reach; b <= reach; b += spacing)
                        {
                            Vector2 p = centre + across * a + along * b + new Vector2(Next(-0.8f, 0.8f), Next(-0.8f, 0.8f));
                            float size = 1.6f * scale * Next(0.9f, 1.1f);
                            if (!InField(p.x, p.y, 2f) || !Free(p.x, p.y, size * 0.5f))
                                continue;
                            Name(PaintKit.AddSheaf(fields, Foot(p.x, p.y, size * 0.35f), size, Tint(Straw, p.y)), "Sheaf");
                        }
                    }

                    // A few round bales left where the baler dropped them.
                    int bales = 3 + random.Next(4);
                    for (int i = 0, tries = 0; i < bales && tries < 20; tries++)
                    {
                        float bx = Next(left, x1), bz = Next(near, z1), size = 1.5f * scale;
                        if (!InField(bx, bz, 3f) || !Free(bx, bz, size * 0.5f))
                            continue;
                        Name(PaintKit.AddRoundBale(fields, Foot(bx, bz, size * 0.45f), size, Tint(BaleStraw, bz)), "Bale");
                        i++;
                    }

                    // And one haystack for every four stubble fields. A haystack is big enough to read far off, so it is
                    // enlarged with distance only a little; fully enlarged it towered over the trees.
                    if (!farBank && stubbleFields % 4 == 1)
                    {
                        for (int tries = 0; tries < 20; tries++)
                        {
                            float hx = Next(left, x1), hz = Next(near, z1), size = 4.2f * Mathf.Lerp(1f, scale, 0.4f);
                            if (!InField(hx, hz, 5f) || !Free(hx, hz, size * 0.5f))
                                continue;
                            Name(PaintKit.AddHaystack(fields, Foot(hx, hz, size * 0.45f), size, Tint(OldStraw, hz)), "Haystack");
                            break;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Stands sheaves and bales on the top of a far-bank cube in another chapter, over a strip of it that the
        /// camera sees. The strip is in world coordinates, and the bank is flat at <paramref name="topY"/>. Call after
        /// the bank's trees and any house are built: props keep clear of tree trunks and of houses, and take depths
        /// no other painted sprite on the bank has.
        /// </summary>
        internal static void ScatterFarBank(Transform scenery, int seed, Rect worldXz, float topY, Color haze)
        {
            var trunks = new List<Vector2>();
            foreach (SpriteRenderer sprite in scenery.GetComponentsInChildren<SpriteRenderer>(true))
                if (sprite.name.EndsWith("Trunk"))
                    trunks.Add(new Vector2(sprite.transform.position.x, sprite.transform.position.z));
            var houses = new List<Rect>();
            foreach (Transform child in scenery)
                if (child.name == "House")
                {
                    Bounds bounds = child.GetComponentInChildren<Renderer>().bounds;
                    foreach (Renderer part in child.GetComponentsInChildren<Renderer>())
                        bounds.Encapsulate(part.bounds);
                    houses.Add(Rect.MinMaxRect(bounds.min.x - 3f, bounds.min.z - 3f, bounds.max.x + 3f, bounds.max.z + 3f));
                }

            bool Blocked(float x, float z)
            {
                foreach (Vector2 trunk in trunks)
                    if (Mathf.Abs(x - trunk.x) < 3f && Mathf.Abs(z - trunk.y) < 3f)
                        return true;
                foreach (Rect house in houses)
                    if (house.Contains(new Vector2(x, z)))
                        return true;
                return false;
            }

            Scatter(scenery, seed, worldXz, (x, z) => topY, Blocked, haze, true);
        }

        /// <summary>
        /// Version of the field layout and painting. It is part of the patchwork texture asset name. Props read
        /// Locate, KindOf and RowWave live, but the PNG is written only once, so bump this whenever Paint, Locate,
        /// KindOf or RowWave change; otherwise the texture and the props silently drift apart.
        /// </summary>
        const int PaintVersion = 2;

        /// <summary>
        /// The far-field ground material: the patchwork texture applied in world space (u = x * scale). Shared by
        /// every chapter that shows distant farmland so the fields match from one chapter to the next.
        /// </summary>
        internal static Material PatchworkMaterial()
        {
            Texture2D fields = EnsureTexture("ValleyPatchwork" + PaintVersion, 1024, 1024, Paint);
            // The fields are seen at a grazing angle; anisotropic filtering keeps their rows from blurring away.
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(fields));
            if (importer != null && importer.anisoLevel < 8)
            {
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            Material material = EnsureMaterial("ValleyPatchwork", Color.white, fields);
            // The material keeps a hand-assigned texture slot, so point it at the current painting explicitly.
            if (material.GetTexture("_BaseMap") != fields)
            {
                material.SetTexture("_BaseMap", fields);
                EditorUtility.SetDirty(material);
            }
            if (!Mathf.Approximately(material.GetFloat("_WorldScale"), WorldScale))
            {
                material.SetFloat("_WorldScale", WorldScale);
                EditorUtility.SetDirty(material);
            }
            return material;
        }
    }
}
