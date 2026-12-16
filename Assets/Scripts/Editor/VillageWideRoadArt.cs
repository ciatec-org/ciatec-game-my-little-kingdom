using System.Collections.Generic;
using System.IO;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEngine;

internal static class VillageWideRoadArt
{
    private const int Width = 32;
    private const int Height = 16;

    // Fill only the internal quarter of a tile where four road cells meet.
    // Pixels come from the middle of the matching approved material. The original
    // pngs and the silhouette of the ordinary tile remain untouched.
    public static void Create(VillageRoadPalette palette)
    {
        var serialized = new SerializedObject(palette);
        foreach (bool dirt in new[] { false, true })
        {
            string label = dirt ? "Terra" : "Pedra";
            var field = serialized.FindProperty(dirt ? "dirtWide" : "stoneWide");
            field.arraySize = 256;
            var faces = new Color32[16][];
            for (int i = 0; i < 16; i++)
            {
                var source = palette.Variants(dirt)[i].sprite;
                var input = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (!input.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(source))) ||
                        input.width != Width || input.height != Height)
                        throw new System.InvalidOperationException($"Tile de via com dimensões inesperadas: {source.name}.");
                    faces[i] = input.GetPixels32();
                }
                finally { Object.DestroyImmediate(input); }
            }

            var regions = new List<(int face, int corners)>();
            for (int face = 0; face < 16; face++)
            for (int corners = 1; corners < 16; corners++)
            {
                bool compatible = true;
                for (int i = 0; i < 4; i++)
                {
                    int pair = (1 << i) | (1 << ((i + 1) % 4));
                    if ((corners & (1 << i)) != 0 && (face & pair) != pair)
                        compatible = false;
                }
                if (compatible) regions.Add((face, corners));
            }

            var atlas = new Texture2D(8 * Width, ((regions.Count + 7) / 8) * Height, TextureFormat.RGBA32, false)
                { name = label + " · junções largas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int n = 0; n < regions.Count; n++)
            {
                var (face, corners) = regions[n];
                var part = (Color32[])faces[face].Clone();
                for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float u = (x + .5f - Width / 2f) / Width - (y + .5f - Height / 2f) / Height;
                    float v = (x + .5f - Width / 2f) / Width + (y + .5f - Height / 2f) / Height;
                    int corner = u >= 0 ? (v >= 0 ? 0 : 3) : (v >= 0 ? 1 : 2);
                    if (Mathf.Abs(u) > .5f || Mathf.Abs(v) > .5f || (corners & (1 << corner)) == 0)
                        continue;
                    var pixel = faces[15][13 + x % 6 + (6 + y % 4) * Width];
                    if (pixel.a == 255) part[x + y * Width] = pixel;
                }
                atlas.SetPixels32((n % 8) * Width, (n / 8) * Height, Width, Height, part);
            }

            atlas.Apply(false);
            AssetDatabase.AddObjectToAsset(atlas, palette);
            for (int n = 0; n < regions.Count; n++)
            {
                var (face, corners) = regions[n];
                var sprite = Sprite.Create(atlas, new Rect((n % 8) * Width, (n / 8) * Height, Width, Height),
                    Vector2.one * .5f, 32f, 0, SpriteMeshType.FullRect);
                sprite.name = $"{label} · {face:00} / {corners:x}";
                AssetDatabase.AddObjectToAsset(sprite, palette);
                field.GetArrayElementAtIndex(face * 16 + corners).objectReferenceValue = sprite;
            }
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
