using System;
using UnityEngine;

namespace MeuPequenoReino
{
    /// <summary>
    /// Presentation-only mapping from BuildingDefinition to authored pixel-art icons and black silhouettes.
    /// Keeps visual assets separate from core gameplay and progression rules.
    /// </summary>
    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Catálogo Visual da Vila")]
    public sealed class VillageBuildingArtCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public BuildingDefinition building;
            public Sprite icon;
            public Sprite silhouette;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public bool TryGet(BuildingDefinition building, out Sprite icon, out Sprite silhouette)
        {
            if (building != null && entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    if (entries[i] != null && entries[i].building == building)
                    {
                        icon = entries[i].icon;
                        silhouette = entries[i].silhouette;
                        return true;
                    }
                }
            }

            icon = null;
            silhouette = null;
            return false;
        }
    }
}
