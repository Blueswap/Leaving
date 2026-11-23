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
            public int Row, Column;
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

        /// <summary>
        /// The far-field ground material: the patchwork texture applied in world space (u = x * scale). Shared by
        /// every chapter that shows distant farmland so the fields match from one chapter to the next.
        /// </summary>
        internal static Material PatchworkMaterial()
        {
            Texture2D fields = EnsureTexture("ValleyPatchwork2", 1024, 1024, Paint);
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
