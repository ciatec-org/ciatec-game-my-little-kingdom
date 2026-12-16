using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

internal static class VillagePlacementAudit
{
    private const int PixelsPerUnit = 32;

    private readonly struct Image
    {
        public readonly Color32[] Pixels;
        public readonly int Width;

        public Image(Sprite sprite)
        {
            var texture = new Texture2D(2, 2);
            try
            {
                texture.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite.texture)));
                Pixels = texture.GetPixels32();
                Width = texture.width;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }

    // Sample approved source alpha in world space. A footprint must never be used as an occlusion proxy.
    public static void Check(IReadOnlyList<GameObject> buildings, Transform scenery, Func<Vector2Int,bool> water, string stage)
    {
        var sources = new Dictionary<Sprite,Image>();
        var items = scenery.GetComponentsInChildren<SortingGroup>().Select(g => g.gameObject)
            .Where(g => g.transform.parent.GetComponentInParent<SortingGroup>() == null)
            .Select(g => (Root: g, Order: g.GetComponent<SortingGroup>().sortingOrder,
                Renderers: g.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && r.sprite != null).ToArray()))
            .Where(g => g.Renderers.Length > 0).ToArray();
        var rasterCache = new Dictionary<SpriteRenderer,HashSet<Vector2Int>>();

        HashSet<Vector2Int> Raster(SpriteRenderer renderer)
        {
            if (rasterCache.TryGetValue(renderer, out var result)) return result;
            var sprite = renderer.sprite;
            if (!sources.TryGetValue(sprite, out var image)) sources.Add(sprite, image = new Image(sprite));
            var rect = sprite.textureRect;
            var bounds = renderer.bounds;
            var toLocal = renderer.transform.worldToLocalMatrix;
            var flip = new Vector2(renderer.flipX ? -1 : 1, renderer.flipY ? -1 : 1);
            result = new HashSet<Vector2Int>();
            for (int y = Mathf.FloorToInt(bounds.min.y * PixelsPerUnit); y < bounds.max.y * PixelsPerUnit; y++)
            for (int x = Mathf.FloorToInt(bounds.min.x * PixelsPerUnit); x < bounds.max.x * PixelsPerUnit; x++)
            {
                Vector2 local = toLocal.MultiplyPoint3x4(At(x,y));
                var source = Vector2.Scale(local, flip) * sprite.pixelsPerUnit + sprite.pivot;
                int px = Mathf.FloorToInt(source.x), py = Mathf.FloorToInt(source.y);
                if (px >= 0 && py >= 0 && px < rect.width && py < rect.height &&
                    image.Pixels[((int)rect.y + py) * image.Width + (int)rect.x + px].a >= 96)
                    result.Add(new Vector2Int(x,y));
            }
            rasterCache.Add(renderer,result);
            return result;
        }

        foreach (var building in buildings)
        {
            var item = items.Single(x=>x.Root == building);
            var visible = new HashSet<Vector2Int>();
            var bounds = item.Renderers[0].bounds;
            foreach (var sprite in item.Renderers)
            {
                visible.UnionWith(Raster(sprite));
                bounds.Encapsulate(sprite.bounds);
            }
            int total = visible.Count;
            if (total == 0) throw new InvalidOperationException("Estrutura sem silhueta: "+building.name);
            if (building.name == "Fazenda")
            {
                int wet = visible.Count(p => water(VillagePlacementRules.CellAt(At(p.x,p.y))));
                Debug.Log($"G4 FAZENDA: {wet}/{total} pixels projetados sobre água, incluindo cercas e plantações.");
                if (wet != 0) throw new InvalidOperationException("A fazenda projeta pixels sobre água.");
            }

            var occluders = new List<string>();
            foreach(var other in items.Where(o=>o.Root!=building && o.Order>=item.Order).OrderByDescending(o=>o.Order))
            {
                int before = visible.Count;
                foreach (var sprite in other.Renderers)
                {
                    var b = sprite.bounds;
                    if (b.min.x <= bounds.max.x && b.max.x >= bounds.min.x &&
                        b.min.y <= bounds.max.y && b.max.y >= bounds.min.y)
                        visible.ExceptWith(Raster(sprite));
                }
                if (before > visible.Count) occluders.Add($"{other.Root.name} ({before-visible.Count})");
            }
            Debug.Log($"G4 SILHUETA [{stage}]: {building.name} {100f*visible.Count/total:F1}% visível ({visible.Count}/{total}); " +
                $"ocultadores: {string.Join(", ", occluders)}");
            if (visible.Count < total * .90f)
                throw new InvalidOperationException("Mais de 10% da silhueta encoberta em "+building.name);
        }
    }

    private static Vector3 At(int x,int y) => new((x+.5f)/PixelsPerUnit, (y+.5f)/PixelsPerUnit, 0);
}
