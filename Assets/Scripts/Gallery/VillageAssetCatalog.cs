using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeuPequenoReino.Gallery
{
    public sealed class VillageAssetCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public GameObject prefab;
            public VillagePlacement.Category category;
            public Vector2Int footprint = Vector2Int.one;
            public bool hasEntrance;
            public Vector2Int entrance;
            public bool supportsLot;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        public IReadOnlyList<Entry> Entries => entries;
    }
}
