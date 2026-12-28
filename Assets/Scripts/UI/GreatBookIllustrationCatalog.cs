using System;
using UnityEngine;

namespace MeuPequenoReino
{
    /// <summary>
    /// Presentation-only ScriptableObject mapping kingdom projects to original authorial
    /// medieval manuscript illustrations (colored, unfinished sepia ink, and black silhouette)
    /// plus book UI chrome sprites. Completely decoupled from gameplay and progression rules.
    /// </summary>
    [CreateAssetMenu(menuName = "Meu Pequeno Reino/Catálogo do Grande Livro de Projetos")]
    public sealed class GreatBookIllustrationCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class IllustrationSet
        {
            public string displayName = "Primeira Casa";
            public Sprite colorIllustration;
            public Sprite inkIllustration;
            public Sprite silhouetteIllustration;
        }

        [Serializable]
        public sealed class BuildingIllustrationEntry
        {
            public BuildingDefinition building;
            public Sprite colorIllustration;
            public Sprite inkIllustration;
            public Sprite silhouetteIllustration;
        }

        [Header("Ilustração da Primeira Casa (recompensa do tutorial)")]
        public IllustrationSet initialHouse = new IllustrationSet { displayName = "Primeira Casa" };

        [Header("Ilustrações autorais das construções jogáveis")]
        public BuildingIllustrationEntry[] buildings = Array.Empty<BuildingIllustrationEntry>();

        [Header("Elementos gráficos do manuscrito e símbolos")]
        public Sprite bookSpreadSprite;
        public Sprite checkmarkSprite;
        public Sprite padlockSprite;
        public Sprite dependencyArrowSprite;
        public Sprite progressEmptySprite;
        public Sprite progressFilledSprite;
        public Sprite closeCrossSprite;
        public Sprite confirmPlateSprite;
        public Sprite cancelPlateSprite;
        public Sprite resumeIconSprite;
        public Sprite observatoryIconSprite;
        public Sprite keyboardFocusSprite;
        public Sprite pageArrowSprite;

        public string InitialHouseDisplayName =>
            initialHouse != null && !string.IsNullOrWhiteSpace(initialHouse.displayName)
                ? initialHouse.displayName
                : "Primeira Casa";

        public bool TryGetInitialHouse(out Sprite color, out Sprite ink, out Sprite silhouette)
        {
            if (initialHouse != null)
            {
                color = initialHouse.colorIllustration;
                ink = initialHouse.inkIllustration;
                silhouette = initialHouse.silhouetteIllustration;
                return color != null || ink != null || silhouette != null;
            }

            color = ink = silhouette = null;
            return false;
        }

        public bool TryGetBuilding(BuildingDefinition building, out Sprite color, out Sprite ink, out Sprite silhouette)
        {
            if (building != null && buildings != null)
            {
                for (int i = 0; i < buildings.Length; i++)
                {
                    var entry = buildings[i];
                    if (entry != null && entry.building == building)
                    {
                        color = entry.colorIllustration;
                        ink = entry.inkIllustration;
                        silhouette = entry.silhouetteIllustration;
                        return color != null || ink != null || silhouette != null;
                    }
                }
            }

            color = ink = silhouette = null;
            return false;
        }
    }
}
