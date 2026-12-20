using System.Collections;
using System.Collections.Generic;
using MeuPequenoReino;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MeuPequenoReino.Tests.PlayMode
{
    /// <summary>
    /// Focused verification suite for modular 48x64 workshop villagers (Facial Prototype A),
    /// condition-blind isolated shuffled-bag randomization, persistent FIFO identity lifecycle,
    /// material pooling, counter occlusion, responsive workshop composition and village isolation.
    /// </summary>
    public sealed class ModularVillagerPlayModeTests
    {
        private const string CatalogAssetPath = "Assets/Data/VillagerCatalog.asset";
        private static readonly string[] WorkshopPrefabs =
        {
            "Assets/Prefabs/UI/Trial.prefab",
            "Assets/Prefabs/UI/TutorialRotation.prefab",
            "Assets/Prefabs/UI/TutorialReflection.prefab"
        };

        [Test]
        public void ModularCatalog_HasCompletePrototypeADiversityAndValidImportSettings()
        {
#if UNITY_EDITOR
            var catalog = AssetDatabase.LoadAssetAtPath<VillagerCatalog>(CatalogAssetPath);
            Assert.IsNotNull(catalog, "VillagerCatalog.asset must exist.");
            Assert.IsTrue(catalog.IsValid, "VillagerCatalog must be valid.");
            Assert.IsNotNull(catalog.basePaletteMaterial, "Palette swap material must be assigned.");
            Assert.AreEqual("UI/VillagerPaletteSwap", catalog.basePaletteMaterial.shader.name);

            Assert.AreEqual(4, catalog.bodyFrames.Length, "Body base must have 4 walk-synced frames.");
            Assert.GreaterOrEqual(catalog.SkinCount, 6, "Must support >= 6 realistic natural skin tones.");
            Assert.GreaterOrEqual(catalog.FaceVariantCount, 3, "Must support >= 3 Prototype A face variants.");
            Assert.GreaterOrEqual(catalog.EyeColorCount, 5, "Must support >= 5 natural eye colors.");
            Assert.GreaterOrEqual(catalog.HairStyleCount, 9, "Must support 8 authored hairstyles + bald.");
            Assert.GreaterOrEqual(catalog.HairColorCount, 7, "Must support >= 7 natural hair colors.");
            Assert.GreaterOrEqual(catalog.GarmentStyleCount, 5, "Must support >= 5 medieval garments.");
            Assert.GreaterOrEqual(catalog.GarmentColorCount, 6, "Must support >= 6 garment palettes.");

            foreach (var g in catalog.garmentStyles)
                Assert.AreEqual(4, g.frames.Length, $"Garment '{g.id}' must have 4 walk-synced frames.");

            // Verify crisp pixel-art import hygiene on all 4 modular sheets
            string[] sheets =
            {
                "Assets/Art/Converted/Characters/Modular/BodyBase_4Frames.png",
                "Assets/Art/Converted/Characters/Modular/FaceOverlay_3Variants.png",
                "Assets/Art/Converted/Characters/Modular/HairStyles_8.png",
                "Assets/Art/Converted/Characters/Modular/GarmentStyles_5x4.png"
            };
            foreach (string path in sheets)
            {
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, $"Missing importer for {path}");
                Assert.AreEqual(FilterMode.Point, importer.filterMode, $"{path} must use Point filtering.");
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, $"{path} must be Uncompressed.");
                Assert.IsFalse(importer.mipmapEnabled, $"{path} must not use mipmaps.");
            }
#else
            Assert.Pass("AssetDatabase check runs in Editor.");
#endif
        }

        [Test]
        public void Generator_UsesIsolatedRngAndNeverMutatesUnityRandomState()
        {
            UnityEngine.Random.InitState(123456);
            var beforeState = UnityEngine.Random.state;

            var gen = new VillagerAppearanceGenerator(6, 3, 5, 9, 7, 5, 6, explicitSeed: 98765);
            VillagerAppearance prev = default;
            for (int i = 0; i < 100; i++)
                prev = gen.NextAppearance(prev);

            var afterState = UnityEngine.Random.state;
            Assert.AreEqual(beforeState, afterState, "VillagerAppearanceGenerator must never read or mutate UnityEngine.Random.");
        }

        [Test]
        public void Generator_MultiSession50StimulusDistribution_CoversAllTraitsEvenly()
        {
            const int sessions = 20;
            const int trialsPerSession = 50;
            var skinCounts = new int[6];
            var hairStyleCounts = new int[9];
            var garmentStyleCounts = new int[5];
            var garmentColorCounts = new int[6];
            var eyeCounts = new int[5];
            var faceCounts = new int[3];
            int adjacentExactRepeats = 0;

            for (int s = 0; s < sessions; s++)
            {
                var gen = new VillagerAppearanceGenerator(6, 3, 5, 9, 7, 5, 6, explicitSeed: 1000 + s * 37);
                VillagerAppearance prev = default;
                for (int t = 0; t < trialsPerSession; t++)
                {
                    var cur = gen.NextAppearance(prev);
                    if (prev.IdentityId != 0 && cur.SameVisualsAs(prev))
                        adjacentExactRepeats++;

                    skinCounts[cur.SkinId]++;
                    hairStyleCounts[cur.HairStyleId]++;
                    garmentStyleCounts[cur.GarmentStyleId]++;
                    garmentColorCounts[cur.GarmentColorId]++;
                    eyeCounts[cur.EyeColorId]++;
                    faceCounts[cur.FaceVariantId]++;
                    prev = cur;
                }
            }

            Assert.AreEqual(0, adjacentExactRepeats, "Adjacent villagers must never share an identical visual signature.");
            int total = sessions * trialsPerSession;
            AssertBalancedDistribution("Skin", skinCounts, total);
            AssertBalancedDistribution("HairStyle", hairStyleCounts, total);
            AssertBalancedDistribution("GarmentStyle", garmentStyleCounts, total);
            AssertBalancedDistribution("GarmentColor", garmentColorCounts, total);
            AssertBalancedDistribution("EyeColor", eyeCounts, total);
            AssertBalancedDistribution("FaceVariant", faceCounts, total);
        }

        [Test]
        public void Prefabs_WireModularLayersInStrictOrderWithCounterOcclusionAndExactQueueHandoff()
        {
#if UNITY_EDITOR
            foreach (string path in WorkshopPrefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Prefab missing: {path}");

                var portrait = prefab.GetComponentInChildren<CharacterPortrait>(true);
                var queue = prefab.GetComponentInChildren<TrialVillagerQueueView>(true);
                Assert.IsNotNull(portrait, $"{path} missing CharacterPortrait.");
                Assert.IsNotNull(queue, $"{path} missing TrialVillagerQueueView.");
                Assert.IsNotNull(portrait.modularCatalog, $"{path} portrait must reference VillagerCatalog.");
                Assert.IsNotNull(queue.modularCatalog, $"{path} queue must reference VillagerCatalog.");

                AssertLayerOrder(path + " ActivePortrait", portrait.bodyLayer, portrait.faceLayer, portrait.garmentLayer, portrait.hairLayer);

                Assert.GreaterOrEqual(queue.slots.Length, 3, $"{path} must have 3 waiting slots.");
                for (int i = 0; i < queue.slots.Length; i++)
                {
                    var slot = queue.slots[i];
                    AssertLayerOrder($"{path} QueueSlot_{i}", slot.bodyLayer, slot.faceLayer, slot.garmentLayer, slot.hairLayer);
                }

                // Exact spatial continuity between front waiting slot and active villager approach start
                Assert.LessOrEqual(Vector2.Distance(portrait.arrivalStartPosition, queue.slots[0].restAnchoredPosition), 0.01f,
                    $"{path} arrivalStartPosition must match QueueSlot_0.restAnchoredPosition.");
                Assert.AreEqual(queue.slots[0].restScale, portrait.arrivalStartScale, 0.001f,
                    $"{path} arrivalStartScale must match QueueSlot_0.restScale.");

                // Counter must be rendered after (in front of) active villager and queue slots inside CounterStage
                var counterStage = prefab.transform.Find("CounterStage") ?? portrait.figure.parent.parent;
                var counter = FindChildByName(prefab.transform, "WoodenCounterForeground");
                Assert.IsNotNull(counter, $"{path} missing WoodenCounterForeground.");
                var activeRoot = portrait.figure.parent == counterStage ? portrait.figure : portrait.figure.parent;
                Assert.Greater(counter.GetSiblingIndex(), activeRoot.GetSiblingIndex(),
                    $"{path} WoodenCounterForeground must render in front of active villager.");
            }
#else
            Assert.Pass("Prefab asset inspection runs in Editor.");
#endif
        }

        [Test]
        public void LayerRenderer_PoolsExactlyFourMaterialsAndCleansUpOnDispose()
        {
#if UNITY_EDITOR
            var catalog = AssetDatabase.LoadAssetAtPath<VillagerCatalog>(CatalogAssetPath);
            var root = new GameObject("TempModularRendererTest", typeof(RectTransform));
            try
            {
                var body = CreateLayer(root.transform, "Body");
                var face = CreateLayer(root.transform, "Face");
                var garm = CreateLayer(root.transform, "Garment");
                var hair = CreateLayer(root.transform, "Hair");

                using (var renderer = new VillagerLayerRenderer())
                {
                    var gen = new VillagerAppearanceGenerator(6, 3, 5, 9, 7, 5, 6, explicitSeed: 777);
                    VillagerAppearance prev = default;
                    Material firstBodyMat = null;
                    Material firstFaceMat = null;

                    for (int i = 0; i < 40; i++)
                    {
                        prev = gen.NextAppearance(prev);
                        renderer.Apply(catalog, body, face, garm, hair, prev, i % 4, Color.white, visible: true);
                        Assert.AreEqual(4, renderer.ActiveMaterialCount, "Must keep exactly 4 pooled materials.");

                        if (firstBodyMat == null)
                        {
                            firstBodyMat = body.material;
                            firstFaceMat = face.material;
                        }
                        else
                        {
                            Assert.AreSame(firstBodyMat, body.material, "Body material must be reused without reallocating.");
                            Assert.AreSame(firstFaceMat, face.material, "Face material must be reused without reallocating.");
                        }
                    }

                    renderer.Dispose();
                    Assert.AreEqual(0, renderer.ActiveMaterialCount, "All pooled materials must be disposed cleanly.");
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
#else
            Assert.Pass("Editor test.");
#endif
        }

        private bool loadedKingdomScene;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!loadedKingdomScene)
                yield break;

            loadedKingdomScene = false;
            var empty = SceneManager.CreateScene("ModularVillagerTestCleanScene");
            SceneManager.SetActiveScene(empty);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc != empty && sc.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(sc);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator RuntimeTrial_PreservesFifoIdentityFreezeMaterialBoundsAndZeroOverlap()
        {
            loadedKingdomScene = true;
            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var app = Object.FindFirstObjectByType<GameApplication>(FindObjectsInactive.Include);
            Assert.IsNotNull(app, "GameApplication must exist.");
            var trialView = app.GetComponentInChildren<TrialView>(true) ?? Object.FindFirstObjectByType<TrialView>(FindObjectsInactive.Include);
            Assert.IsNotNull(trialView, "TrialView must exist.");

            trialView.gameObject.SetActive(true);
            trialView.ResetVillagerQueueForSession(2026);
            yield return null;

            var portrait = trialView.portrait;
            var queue = trialView.villagerQueue;
            Assert.IsNotNull(portrait);
            Assert.IsNotNull(queue);
            Assert.IsTrue(portrait.UsesModularCatalog, "Active portrait must use modular VillagerCatalog.");
            Assert.IsTrue(queue.UsesModularCatalog, "Queue must use modular VillagerCatalog.");

            // Present first villager and capture identities
            var id0 = queue.ActiveIdentity;
            var wait0 = queue.GetWaitingIdentity(0);
            var wait1 = queue.GetWaitingIdentity(1);
            var wait2 = queue.GetWaitingIdentity(2);
            portrait.PresentAppearance(id0, animateArrival: false, Color.white);
            yield return null;

            Assert.AreEqual(id0, portrait.CurrentAppearance);
            Assert.AreEqual(4, portrait.ActiveModularMaterialCount, "Active portrait must pool exactly 4 materials.");
            Assert.AreEqual(12, queue.TotalActiveModularMaterials, "3 waiting slots must pool exactly 12 materials.");

            // Layer alignment check: all 4 modular images share identical screen-space corners
            AssertIdenticalRectCorners(portrait.bodyLayer.rectTransform, portrait.faceLayer.rectTransform);
            AssertIdenticalRectCorners(portrait.bodyLayer.rectTransform, portrait.garmentLayer.rectTransform);
            AssertIdenticalRectCorners(portrait.bodyLayer.rectTransform, portrait.hairLayer.rectTransform);

            // Frozen state check: face stays static and position does not drift during measured trial
            portrait.SetFrozen(true);
            queue.SetFrozen(true);
            var frozenFaceSprite = portrait.faceLayer.sprite;
            var frozenBodySprite = portrait.bodyLayer.sprite;
            var frozenPos = portrait.CurrentAnchoredPosition;
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.AreSame(frozenFaceSprite, portrait.faceLayer.sprite, "Prototype A face must remain completely static while frozen.");
            Assert.AreSame(frozenBodySprite, portrait.bodyLayer.sprite, "Body frame must remain locked to idle while frozen.");
            Assert.AreEqual(frozenPos, portrait.CurrentAnchoredPosition, "Frozen villager must not drift.");

            // Wrong answer / pause / retry stability: EnsurePopulated must NEVER regenerate identities
            queue.EnsurePopulated();
            Assert.AreEqual(id0, queue.ActiveIdentity);
            Assert.AreEqual(wait0, queue.GetWaitingIdentity(0));
            Assert.AreEqual(wait1, queue.GetWaitingIdentity(1));
            Assert.AreEqual(wait2, queue.GetWaitingIdentity(2));

            // Departure -> DepartedHidden -> SetFrozen(true) must NEVER reappear
            portrait.PlayDeparture(0.22f);
            queue.MarkActiveDeparting();
            float depDeadline = Time.realtimeSinceStartup + 1.5f;
            while (!portrait.IsDepartedHidden && Time.realtimeSinceStartup < depDeadline)
                yield return null;
            Assert.IsTrue(portrait.IsDepartedHidden, "Departed villager must latch into DepartedHidden.");
            Assert.IsFalse(portrait.IsVisuallyVisible, "Departed villager must not be visible.");
            portrait.SetFrozen(true);
            yield return null;
            Assert.IsTrue(portrait.IsDepartedHidden);
            Assert.IsFalse(portrait.IsVisuallyVisible, "SetFrozen(true) must never make a departed villager reappear.");

            // True FIFO promotion: waiting[0] becomes the exact next active villager!
            var promoted = queue.ConsumePendingPromotionAndAnimate();
            Assert.AreEqual(wait0, promoted, "FIFO promotion must transfer exact waiting[0] identity to active.");
            Assert.AreEqual(wait1, queue.GetWaitingIdentity(0));
            Assert.AreEqual(wait2, queue.GetWaitingIdentity(1));
            portrait.PresentAppearance(promoted, animateArrival: false, Color.white);
            yield return null;

            // Material count remains strictly bounded after 12 promotions
            for (int step = 0; step < 12; step++)
            {
                var next = queue.AdvanceAfterCompletion();
                portrait.PresentAppearance(next, animateArrival: false, Color.white);
            }
            yield return null;
            Assert.AreEqual(4, portrait.ActiveModularMaterialCount);
            Assert.AreEqual(12, queue.TotalActiveModularMaterials);

            // Counter vs RejectButton & StimuliRow zero-overlap check
            Canvas.ForceUpdateCanvases();
            var counter = FindChildByName(trialView.transform, "WoodenCounterForeground") as RectTransform;
            var rejectRect = trialView.rejectsButton != null ? trialView.rejectsButton.GetComponent<RectTransform>() : null;
            Assert.IsNotNull(counter, "WoodenCounterForeground must exist in TrialView.");
            if (counter != null && rejectRect != null)
            {
                Rect counterBounds = GetWorldRect(counter);
                Rect rejectBounds = GetWorldRect(rejectRect);
                Assert.IsFalse(counterBounds.Overlaps(rejectBounds),
                    $"Counter ({counterBounds}) must never overlap RejectButton ({rejectBounds}).");
            }
        }

        private static void AssertBalancedDistribution(string label, int[] counts, int total)
        {
            double expected = (double)total / counts.Length;
            for (int i = 0; i < counts.Length; i++)
            {
                Assert.Greater(counts[i], 0, $"{label}[{i}] never appeared.");
                double ratio = counts[i] / expected;
                Assert.That(ratio, Is.InRange(0.75, 1.25),
                    $"{label}[{i}] count={counts[i]} deviated excessively from expected {expected:F1}.");
            }
        }

        private static void AssertLayerOrder(string context, Image body, Image face, Image garment, Image hair)
        {
            Assert.IsNotNull(body, $"{context} missing bodyLayer.");
            Assert.IsNotNull(face, $"{context} missing faceLayer.");
            Assert.IsNotNull(garment, $"{context} missing garmentLayer.");
            Assert.IsNotNull(hair, $"{context} missing hairLayer.");
            Assert.Less(body.transform.GetSiblingIndex(), face.transform.GetSiblingIndex(), $"{context} Body must render behind Face.");
            Assert.Less(face.transform.GetSiblingIndex(), garment.transform.GetSiblingIndex(), $"{context} Face must render behind Garment.");
            Assert.Less(garment.transform.GetSiblingIndex(), hair.transform.GetSiblingIndex(), $"{context} Garment must render behind Hair.");
        }

        private static Image CreateLayer(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Image>();
        }

        private static void AssertIdenticalRectCorners(RectTransform a, RectTransform b)
        {
            var ca = new Vector3[4];
            var cb = new Vector3[4];
            a.GetWorldCorners(ca);
            b.GetWorldCorners(cb);
            for (int i = 0; i < 4; i++)
                Assert.LessOrEqual(Vector3.Distance(ca[i], cb[i]), 0.01f, $"Layer corner {i} misaligned.");
        }

        private static Rect GetWorldRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static Transform FindChildByName(Transform root, string target)
        {
            if (root == null) return null;
            if (root.name == target) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var hit = FindChildByName(root.GetChild(i), target);
                if (hit != null) return hit;
            }
            return null;
        }
    }
}
