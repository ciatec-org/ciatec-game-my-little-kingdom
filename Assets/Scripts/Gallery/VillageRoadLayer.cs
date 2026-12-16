using UnityEngine;
using UnityEngine.Tilemaps;

namespace MeuPequenoReino.Gallery
{
    [RequireComponent(typeof(Tilemap))]
    [DisallowMultipleComponent]
    public sealed class VillageRoadLayer : MonoBehaviour
    {
        [SerializeField] private VillageAuthoringLayout layout;
        [SerializeField] private VillageEditScope scope;
        [SerializeField] private bool rural;
        [SerializeField] private Tilemap tilemap;

        public VillageAuthoringLayout Layout => layout;
        public VillageEditScope Scope => scope;
        public bool Rural => rural;
        public Tilemap Map => tilemap;
        public Vector3 Point(Vector2Int cell) =>
            tilemap.CellToWorld(VillageAuthoringLayout.TileCell(cell));
    }
}
