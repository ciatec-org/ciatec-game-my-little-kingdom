using UnityEngine;
using UnityEngine.Tilemaps;

namespace MeuPequenoReino.Gallery
{
    public sealed class VillageRoadTile : TileBase
    {
        [SerializeField] private VillageRoadPalette palette;
        [SerializeField] private bool dirt;
        [SerializeField] private int initialFace = -1;
        [SerializeField] private int completedFace = -1;
        [SerializeField] private bool manual;

        public bool Dirt => dirt;
        public bool Manual => manual;
        public int Face(bool completed) => completed ? completedFace : initialFace;

        // The four approved Wide tiles have opposite exits.
        public static int Exits(int face) => face < 16 ? face : 5 << ((face - 16) % 2);
        public int AllowedExits(bool completed) => Face(completed) < 0 ? 15 : Exits(Face(completed));

        public override void GetTileData(Vector3Int position, ITilemap tilemap, ref TileData data)
        {
            var map = tilemap.GetComponent<Tilemap>();
            var layer = map != null ? map.GetComponent<VillageRoadLayer>() : null;
            int face = Face(false);
            if (layer != null && layer.Layout != null)
            {
                if (!layer.Layout.TryGetRoadFace(layer, position, this, out face))
                    return;
            }

            var variant = palette != null ? palette.Variants(dirt)[Mathf.Max(0, face)] : null;
            if (variant != null)
            {
                variant.GetTileData(position, tilemap, ref data);
                if (layer != null && !manual && face < 16)
                {
                    int corners = layer.Layout.WideCorners(layer, position, this, face);
                    var wide = palette.WideSprite(dirt, face, corners);
                    if (wide != null) data.sprite = wide;
                }
            }
        }
    }
}
