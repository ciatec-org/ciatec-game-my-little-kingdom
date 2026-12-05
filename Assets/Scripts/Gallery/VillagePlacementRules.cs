using UnityEngine;

namespace MeuPequenoReino.Gallery
{
    public static class VillagePlacementRules
    {
        public static Vector2Int CellAt(Vector2 ground) =>
            new(Mathf.RoundToInt(ground.x - 2 * ground.y), Mathf.RoundToInt(ground.x + 2 * ground.y));

        // A doorway occupies the first cell outside the parcel. Keep the next cell clear as well.
        public static bool Entrance(RectInt footprint, Vector2Int door, out Vector2Int approach)
        {
            var edge = new Vector2Int(Mathf.Clamp(door.x, footprint.xMin, footprint.xMax - 1),
                Mathf.Clamp(door.y, footprint.yMin, footprint.yMax - 1));
            var outward = door - edge;
            approach = door + outward;
            return Mathf.Abs(outward.x) + Mathf.Abs(outward.y) == 1;
        }
    }
}
