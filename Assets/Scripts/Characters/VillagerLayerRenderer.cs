using System;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Reusable, zero-per-frame-allocation renderer for a single 4-layer modular 48x64 workshop villager
    /// (Body -> Face [Prototype A] -> Garment -> Hair). Allocates its 4 pooled palette-swap material
    /// instances once and updates shader palette colors only when VillagerAppearance changes.
    /// </summary>
    public sealed class VillagerLayerRenderer : IDisposable
    {
        private Material bodyMaterial;
        private Material faceMaterial;
        private Material garmentMaterial;
        private Material hairMaterial;
        private Material boundBaseMaterial;

        private bool hasAppliedAppearance;
        private VillagerAppearance appliedAppearance;
        private int activeMaterialCount;

        public int ActiveMaterialCount => activeMaterialCount;

        public void Apply(
            VillagerCatalog catalog,
            Image bodyImage,
            Image faceImage,
            Image garmentImage,
            Image hairImage,
            VillagerAppearance appearance,
            int walkFrame,
            Color tint,
            bool visible)
        {
            if (catalog == null || !catalog.IsValid)
                return;

            EnsureMaterials(catalog.basePaletteMaterial);

            bool appearanceChanged = !hasAppliedAppearance || !appliedAppearance.SameVisualsAs(appearance);
            if (appearanceChanged)
            {
                appliedAppearance = appearance;
                hasAppliedAppearance = true;

                var skinRamp = catalog.GetSkinPalette(appearance.SkinId);
                var eyeRamp = catalog.GetEyePalette(appearance.EyeColorId);
                var noseRamp = catalog.GetNosePaletteForSkin(appearance.SkinId);
                var hairRamp = catalog.GetHairPalette(appearance.HairColorId);
                var garmentRamp = catalog.GetGarmentPalette(appearance.GarmentColorId);

                catalog.GetGarmentFrame(appearance.GarmentStyleId, 0, out bool useCreamAccent);
                var garmentAccent = useCreamAccent ? catalog.creamAccent : catalog.leatherAccent;

                VillagerCatalog.ApplyPalettes(bodyMaterial, skinRamp, catalog.leatherAccent);
                VillagerCatalog.ApplyPalettes(faceMaterial, eyeRamp, noseRamp);
                VillagerCatalog.ApplyPalettes(garmentMaterial, garmentRamp, garmentAccent);
                VillagerCatalog.ApplyPalettes(hairMaterial, hairRamp, hairRamp);
            }

            // 1. Body base (walk-cycle synced)
            if (bodyImage != null)
            {
                if (bodyImage.material != bodyMaterial)
                    bodyImage.material = bodyMaterial;
                bodyImage.sprite = catalog.GetBodyFrame(walkFrame);
                bodyImage.color = tint;
                bodyImage.enabled = visible && bodyImage.sprite != null;
            }

            // 2. Facial Prototype A overlay (strictly static across all frames: eyes + nose, zero facial animation)
            if (faceImage != null)
            {
                if (faceImage.material != faceMaterial)
                    faceImage.material = faceMaterial;
                faceImage.sprite = catalog.GetFaceSprite(appearance.FaceVariantId);
                faceImage.color = tint;
                faceImage.enabled = visible && faceImage.sprite != null;
            }

            // 3. Garment layer (walk-cycle synced)
            if (garmentImage != null)
            {
                if (garmentImage.material != garmentMaterial)
                    garmentImage.material = garmentMaterial;
                garmentImage.sprite = catalog.GetGarmentFrame(appearance.GarmentStyleId, walkFrame, out _);
                garmentImage.color = tint;
                garmentImage.enabled = visible && garmentImage.sprite != null;
            }

            // 4. Hair layer (hidden cleanly when bald)
            if (hairImage != null)
            {
                bool hasHair = catalog.TryGetHairSprite(appearance.HairStyleId, out Sprite hairSprite);
                if (hasHair && hairImage.material != hairMaterial)
                    hairImage.material = hairMaterial;
                hairImage.sprite = hasHair ? hairSprite : null;
                hairImage.color = tint;
                hairImage.enabled = visible && hasHair;
            }
        }

        public void SetTintAndVisibility(
            Image bodyImage,
            Image faceImage,
            Image garmentImage,
            Image hairImage,
            Color tint,
            bool visible)
        {
            ApplyImageState(bodyImage, tint, visible);
            ApplyImageState(faceImage, tint, visible);
            ApplyImageState(garmentImage, tint, visible);
            ApplyImageState(hairImage, tint, visible);
        }

        private static void ApplyImageState(Image img, Color tint, bool visible)
        {
            if (img == null)
                return;
            img.color = tint;
            img.enabled = visible && img.sprite != null;
        }

        private void EnsureMaterials(Material baseMaterial)
        {
            if (baseMaterial == null)
                return;

            if (boundBaseMaterial == baseMaterial &&
                bodyMaterial != null &&
                faceMaterial != null &&
                garmentMaterial != null &&
                hairMaterial != null)
                return;

            Dispose();

            boundBaseMaterial = baseMaterial;
            bodyMaterial = CreatePooledMaterial(baseMaterial, "VillagerBody_Pooled");
            faceMaterial = CreatePooledMaterial(baseMaterial, "VillagerFace_Pooled");
            garmentMaterial = CreatePooledMaterial(baseMaterial, "VillagerGarment_Pooled");
            hairMaterial = CreatePooledMaterial(baseMaterial, "VillagerHair_Pooled");
            activeMaterialCount = 4;
            hasAppliedAppearance = false;
        }

        private static Material CreatePooledMaterial(Material baseMaterial, string name)
        {
            var mat = new Material(baseMaterial)
            {
                name = name,
                hideFlags = HideFlags.DontSave
            };
            return mat;
        }

        public void Dispose()
        {
            DestroyMaterial(ref bodyMaterial);
            DestroyMaterial(ref faceMaterial);
            DestroyMaterial(ref garmentMaterial);
            DestroyMaterial(ref hairMaterial);
            boundBaseMaterial = null;
            hasAppliedAppearance = false;
            activeMaterialCount = 0;
        }

        private static void DestroyMaterial(ref Material mat)
        {
            if (mat == null)
                return;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(mat);
            else
                UnityEngine.Object.DestroyImmediate(mat);
            mat = null;
        }
    }
}
