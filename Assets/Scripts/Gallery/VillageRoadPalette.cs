using UnityEngine;
using UnityEngine.Tilemaps;

namespace MeuPequenoReino.Gallery
{
    public sealed class VillageRoadPalette : ScriptableObject
    {
        [SerializeField] private Tile[] stone;
        [SerializeField] private Tile[] dirt;
        [SerializeField] private Sprite[] stoneWide;
        [SerializeField] private Sprite[] dirtWide;

        public bool HasWideSprites => stoneWide != null && stoneWide.Length == 256;
        public Sprite WideSprite(bool useDirt, int face, int corners)
        {
            var sprites = useDirt ? dirtWide : stoneWide;
            return corners != 0 && face is >= 0 and < 16 && sprites is { Length: 256 } ?
                sprites[face * 16 + corners] : null;
        }
        [SerializeField] private VillageRoadTile automaticStone;
        [SerializeField] private VillageRoadTile automaticDirt;

        public Tile[] Variants(bool useDirt) => useDirt ? dirt : stone;
        public VillageRoadTile Automatic(bool useDirt) => useDirt ? automaticDirt : automaticStone;
    }
}
