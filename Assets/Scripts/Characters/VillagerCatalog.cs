using System;
using UnityEngine;

namespace MeuPequenoReino
{
    /// <summary>
    /// Data-driven catalog for modular 48x64 pixel-art workshop villagers (Facial Prototype A: eyes + nose,
    /// no mouth, no eyebrows, no expressive facial animation). Used strictly in the trial workshop,
    /// mental-rotation tutorial and in-engine workshop introduction; village residents remain untouched.
    /// </summary>
    [CreateAssetMenu(fileName = "VillagerCatalog", menuName = "Meu Pequeno Reino/Villager Catalog")]
    public sealed class VillagerCatalog : ScriptableObject
    {
        [Serializable]
        public struct PaletteRamp
        {
            public string id;
            public Color outline;
            public Color shadow;
            public Color mid;
            public Color highlight;

            public PaletteRamp(string id, Color outline, Color shadow, Color mid, Color highlight)
            {
                this.id = id;
                this.outline = outline;
                this.shadow = shadow;
                this.mid = mid;
                this.highlight = highlight;
            }
        }

        [Serializable]
        public struct FaceVariantEntry
        {
            public string id;
            public Sprite sprite;
        }

        [Serializable]
        public struct HairStyleEntry
        {
            public string id;
            public Sprite sprite;
            public bool isBald;
        }

        [Serializable]
        public struct GarmentStyleEntry
        {
            public string id;
            public Sprite[] frames;
            public bool useCreamAccent;
        }

        [Header("Material de remapeamento de paleta (UI/VillagerPaletteSwap)")]
        public Material basePaletteMaterial;

        [Header("Corpo base (4 frames: 0=parado, 1..3=caminhada)")]
        public Sprite[] bodyFrames = Array.Empty<Sprite>();

        [Header("Rostos (Protótipo A: olhos + nariz, sem boca e sem sobrancelhas)")]
        public FaceVariantEntry[] faceVariants = Array.Empty<FaceVariantEntry>();

        [Header("Cabelos (inclui opção calvo/raspado)")]
        public HairStyleEntry[] hairStyles = Array.Empty<HairStyleEntry>();

        [Header("Vestimentas medievais (4 frames sincronizados com o corpo)")]
        public GarmentStyleEntry[] garmentStyles = Array.Empty<GarmentStyleEntry>();

        [Header("Paletas naturais")]
        public PaletteRamp[] skinPalettes = Array.Empty<PaletteRamp>();
        public PaletteRamp[] eyePalettes = Array.Empty<PaletteRamp>();
        public PaletteRamp[] hairPalettes = Array.Empty<PaletteRamp>();
        public PaletteRamp[] garmentPalettes = Array.Empty<PaletteRamp>();

        [Header("Paletas auxiliares (botas/cinto/calças e avental/mangas)")]
        public PaletteRamp leatherAccent;
        public PaletteRamp creamAccent;

        private static readonly int PriOutlineId = Shader.PropertyToID("_PriOutline");
        private static readonly int PriShadowId = Shader.PropertyToID("_PriShadow");
        private static readonly int PriMidId = Shader.PropertyToID("_PriMid");
        private static readonly int PriHighlightId = Shader.PropertyToID("_PriHighlight");
        private static readonly int AccOutlineId = Shader.PropertyToID("_AccOutline");
        private static readonly int AccShadowId = Shader.PropertyToID("_AccShadow");
        private static readonly int AccMidId = Shader.PropertyToID("_AccMid");
        private static readonly int AccHighlightId = Shader.PropertyToID("_AccHighlight");

        public int SkinCount => skinPalettes != null ? skinPalettes.Length : 0;
        public int FaceVariantCount => faceVariants != null ? faceVariants.Length : 0;
        public int EyeColorCount => eyePalettes != null ? eyePalettes.Length : 0;
        public int HairStyleCount => hairStyles != null ? hairStyles.Length : 0;
        public int HairColorCount => hairPalettes != null ? hairPalettes.Length : 0;
        public int GarmentStyleCount => garmentStyles != null ? garmentStyles.Length : 0;
        public int GarmentColorCount => garmentPalettes != null ? garmentPalettes.Length : 0;

        public bool IsValid =>
            basePaletteMaterial != null &&
            bodyFrames != null && bodyFrames.Length > 0 && bodyFrames[0] != null &&
            faceVariants != null && faceVariants.Length > 0 &&
            hairStyles != null && hairStyles.Length > 0 &&
            garmentStyles != null && garmentStyles.Length > 0 &&
            skinPalettes != null && skinPalettes.Length > 0 &&
            eyePalettes != null && eyePalettes.Length > 0 &&
            hairPalettes != null && hairPalettes.Length > 0 &&
            garmentPalettes != null && garmentPalettes.Length > 0;

        public Sprite GetBodyFrame(int walkFrameIndex)
        {
            if (bodyFrames == null || bodyFrames.Length == 0)
                return null;
            return bodyFrames[MapWalkFrame(walkFrameIndex, bodyFrames.Length)];
        }

        public Sprite GetFaceSprite(int faceVariantId)
        {
            if (faceVariants == null || faceVariants.Length == 0)
                return null;
            int idx = WrapIndex(faceVariantId, faceVariants.Length);
            return faceVariants[idx].sprite;
        }

        public bool TryGetHairSprite(int hairStyleId, out Sprite sprite)
        {
            sprite = null;
            if (hairStyles == null || hairStyles.Length == 0)
                return false;
            var entry = hairStyles[WrapIndex(hairStyleId, hairStyles.Length)];
            if (entry.isBald || entry.sprite == null)
                return false;
            sprite = entry.sprite;
            return true;
        }

        public Sprite GetGarmentFrame(int garmentStyleId, int walkFrameIndex, out bool useCreamAccent)
        {
            useCreamAccent = false;
            if (garmentStyles == null || garmentStyles.Length == 0)
                return null;
            var entry = garmentStyles[WrapIndex(garmentStyleId, garmentStyles.Length)];
            useCreamAccent = entry.useCreamAccent;
            if (entry.frames == null || entry.frames.Length == 0)
                return null;
            return entry.frames[MapWalkFrame(walkFrameIndex, entry.frames.Length)];
        }

        public PaletteRamp GetSkinPalette(int skinId) => GetClampedRamp(skinPalettes, skinId);
        public PaletteRamp GetEyePalette(int eyeColorId) => GetClampedRamp(eyePalettes, eyeColorId);
        public PaletteRamp GetHairPalette(int hairColorId) => GetClampedRamp(hairPalettes, hairColorId);
        public PaletteRamp GetGarmentPalette(int garmentColorId) => GetClampedRamp(garmentPalettes, garmentColorId);

        public PaletteRamp GetNosePaletteForSkin(int skinId)
        {
            var skin = GetSkinPalette(skinId);
            int idx = SkinCount > 0 ? WrapIndex(skinId, SkinCount) : 0;
            // On deepest skin tones, nudge the subtle nose shadow slightly darker so it remains readable without harshness.
            if (idx >= 4)
            {
                var deepShadow = new Color(
                    Mathf.Max(0f, skin.shadow.r - 0.047f),
                    Mathf.Max(0f, skin.shadow.g - 0.031f),
                    Mathf.Max(0f, skin.shadow.b - 0.024f),
                    1f);
                return new PaletteRamp(skin.id, skin.outline, deepShadow, skin.mid, skin.highlight);
            }
            return skin;
        }

        public static void ApplyPalettes(Material material, PaletteRamp primary, PaletteRamp accent)
        {
            if (material == null)
                return;
            material.SetColor(PriOutlineId, primary.outline);
            material.SetColor(PriShadowId, primary.shadow);
            material.SetColor(PriMidId, primary.mid);
            material.SetColor(PriHighlightId, primary.highlight);
            material.SetColor(AccOutlineId, accent.outline);
            material.SetColor(AccShadowId, accent.shadow);
            material.SetColor(AccMidId, accent.mid);
            material.SetColor(AccHighlightId, accent.highlight);
        }

        public static int MapWalkFrame(int logicalFrame, int frameCount)
        {
            if (frameCount <= 1 || logicalFrame <= 0)
                return 0;
            if (frameCount == 4)
            {
                // Smooth 4-step walk loop: left-step (1) -> passing (0) -> right-step (2) -> stride (3)
                int step = (logicalFrame - 1) % 4;
                return step switch
                {
                    0 => 1,
                    1 => 0,
                    2 => 2,
                    _ => 3
                };
            }
            return logicalFrame % frameCount;
        }

        private static PaletteRamp GetClampedRamp(PaletteRamp[] ramps, int id)
        {
            if (ramps == null || ramps.Length == 0)
                return new PaletteRamp("fallback", Color.black, Color.gray, Color.white, Color.white);
            return ramps[WrapIndex(id, ramps.Length)];
        }

        private static int WrapIndex(int value, int length)
        {
            if (length <= 0) return 0;
            int m = value % length;
            return m < 0 ? m + length : m;
        }
    }
}
