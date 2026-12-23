using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MeuPequenoReino.Experimental.StimulusRedesign;
using MeuPequenoReino.StimulusBank;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MeuPequenoReino.Tests.PlayMode
{
    /// <summary>
    /// Verification suite for E1-E2 Experimental Mental Rotation Stimulus Redesign:
    /// - Persistent 3D assets across all 5 families (30 distinct identities + 4 material finishes)
    /// - Mathematical chirality (24-rotation cubic group O + exact principal-inertia-frame theorem on baked meshes)
    /// - Rotational uniqueness across the complete catalog
    /// - Exact geometric reflection integrity for NON_MATCH pairs
    /// - Interactive E2 gallery controls and consistent orthographic camera/material framing
    /// </summary>
    public sealed class ExperimentalStimulusTests
    {
        private const string CatalogPath = "Assets/Experimental/StimulusRedesign/Data/ExperimentalStimulusCatalog.asset";
        private const string GalleryScenePath = "Assets/Experimental/StimulusRedesign/Scenes/ExperimentalStimulusGallery.unity";

        private bool loadedGalleryScene;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!loadedGalleryScene)
                yield break;

            loadedGalleryScene = false;
            var clean = SceneManager.CreateScene("ExperimentalStimulusTestCleanScene");
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc != clean && sc.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(sc);
            }
            yield return null;
        }

        [Test]
        public void Catalog_ContainsFiveFamiliesAllPersistentAssetsAndFourFinishes()
        {
#if UNITY_EDITOR
            var catalog = AssetDatabase.LoadAssetAtPath<ExperimentalStimulusCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, "ExperimentalStimulusCatalog.asset must exist.");
            Assert.AreEqual(30, catalog.items.Length, "Expected 30 total distinct identities (6 per family).");
            Assert.AreEqual(4, catalog.materialFinishes.Length, "Expected 4 neutral matte / wooden toy material finishes.");

            foreach (var finish in catalog.materialFinishes)
            {
                Assert.IsNotNull(finish.material, $"Material missing for finish {finish.finishId}.");
                Assert.AreEqual("Meu Pequeno Reino/Experimental Stimulus", finish.material.shader.name);
            }

            foreach (ExperimentalStimulusFamily fam in System.Enum.GetValues(typeof(ExperimentalStimulusFamily)))
            {
                var famItems = catalog.GetByFamily(fam);
                Assert.AreEqual(6, famItems.Count, $"Family {fam} must have 6 distinct identities.");
            }

            var seenIds = new HashSet<string>();
            foreach (var item in catalog.items)
            {
                Assert.IsNotNull(item);
                Assert.IsTrue(seenIds.Add(item.shapeId), $"Duplicate shapeId: {item.shapeId}");
                Assert.IsNotNull(item.referenceMesh, $"{item.shapeId} missing persistent referenceMesh.");
                Assert.IsNotNull(item.mirroredMesh, $"{item.shapeId} missing persistent mirroredMesh.");
                Assert.IsNotNull(item.prefab, $"{item.shapeId} missing persistent prefab.");
                Assert.Greater(item.framingRadius, 0.5f, $"{item.shapeId} framingRadius invalid.");
                Assert.AreEqual(item.referenceMesh.vertexCount, item.mirroredMesh.vertexCount,
                    $"{item.shapeId} mirrored mesh must preserve exact vertex count.");
                Assert.AreEqual(item.referenceMesh.triangles.Length, item.mirroredMesh.triangles.Length,
                    $"{item.shapeId} mirrored mesh must preserve exact triangle count.");
                Assert.IsFalse(item.isAppearanceVariantOnly,
                    $"{item.shapeId} should be structurally independent in E1.");
            }
#else
            Assert.Pass("Editor asset validation.");
#endif
        }

        [Test]
        public void All30Stimuli_AreMathematicallyProvenChiralAndRotationallyDistinct()
        {
#if UNITY_EDITOR
            var catalog = AssetDatabase.LoadAssetAtPath<ExperimentalStimulusCatalog>(CatalogPath);
            Assert.IsNotNull(catalog);

            // Re-run exact grid 24-rotation validation on Families A & B
            var gridItems = catalog.items.Where(it => it.gridCells != null && it.gridCells.Length > 0).ToList();
            Assert.AreEqual(12, gridItems.Count, "Families A and B must have 12 grid-backed polycubes.");
            for (int i = 0; i < gridItems.Count; i++)
            {
                var gRes = StimulusChiralityValidator.ValidateGridPolycube(gridItems[i].gridCells);
                Assert.IsTrue(gRes.isConnected3D, $"{gridItems[i].shapeId} must be 6-connected.");
                Assert.IsTrue(gRes.spansAllThreeAxes, $"{gridItems[i].shapeId} must span all 3 axes.");
                Assert.IsTrue(gRes.isChiral, $"{gridItems[i].shapeId} must be strictly chiral under all 24 cubic rotations.");
                for (int j = 0; j < i; j++)
                {
                    Assert.IsFalse(StimulusChiralityValidator.AreGridsRotationallyEquivalent(gridItems[i].gridCells, gridItems[j].gridCells),
                        $"Rotational duplicate found: {gridItems[i].shapeId} vs {gridItems[j].shapeId}");
                }
            }

            // Re-run exact final-mesh inertia-frame chirality validation on ALL 30 items
            foreach (var item in catalog.items)
            {
                bool hasGrid = item.gridCells != null && item.gridCells.Length > 0;
                var mRes = StimulusChiralityValidator.ValidateFinalMeshPair(
                    item.referenceMesh, item.mirroredMesh, item.framingRadius, hasGrid);

                Assert.IsTrue(
                    mRes.status == ChiralityValidationStatus.ProvenGrid24AndMeshInertia ||
                    mRes.status == ChiralityValidationStatus.ProvenMeshInertiaExact,
                    $"{item.shapeId} expected proven chirality, got {mRes.status} (gap={mRes.minInertiaGapRatio:F4}, hd={mRes.minMirrorHausdorffNormalized:F4}).");
                Assert.Greater(mRes.minInertiaGapRatio, StimulusChiralityValidator.NonDegenerateInertiaGapThreshold,
                    $"{item.shapeId} inertia eigenvalues must be strictly non-degenerate.");
                Assert.Greater(mRes.minMirrorHausdorffNormalized, StimulusChiralityValidator.ChiralHausdorffNormalizedThreshold,
                    $"{item.shapeId} mirror Hausdorff distance must exceed chirality threshold.");
                Assert.Greater(item.minCrossShapeHausdorffNormalized, StimulusChiralityValidator.CongruenceToleranceNormalized,
                    $"{item.shapeId} must not duplicate {item.nearestShapeId}.");
            }
#else
            Assert.Pass("Editor geometry validation.");
#endif
        }

        [Test]
        public void E5ProductionIntegration_AllTrialsAndTutorials_UseApprovedE4TrainBankWithZeroHeldoutOrRejectedLeakage()
        {
#if UNITY_EDITOR
            var kingdom = AssetDatabase.LoadAssetAtPath<KingdomDefinition>("Assets/Data/Kingdom.asset");
            Assert.IsNotNull(kingdom);
            Assert.IsTrue(kingdom.UsesStimulusBank, "Production Kingdom.asset must be wired to E4 ShepardMetzlerStimulusBank.");
            Assert.AreEqual(5, kingdom.buildings.Length, "KingdomDefinition must preserve all 5 buildings.");
            Assert.IsFalse(AssetDatabase.IsValidFolder("Assets/Data/Models"), "Obsolete legacy Assets/Data/Models folder must be removed.");

            var bank = kingdom.stimulusBank;
            var usableMap = bank.usableConfigurations.ToDictionary(c => c.configId, System.StringComparer.Ordinal);
            var approvedMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stimuli/Mat_E3_SlateBlueRefined.mat");
            Assert.IsNotNull(approvedMat);

            // Reproducibility: resolving twice with identical seed must produce bit-identical sequences
            var run1 = kingdom.ResolveSessionTrials(out var tut1);
            var run2 = kingdom.ResolveSessionTrials(out var tut2);
            Assert.AreEqual(9, tut1.Length, "Tutorial must resolve 9 distinct low-complexity E4 cases.");
            Assert.AreEqual(9, tut2.Length);
            for (int i = 0; i < 9; i++)
                Assert.AreEqual(tut1[i].PresentationConfigId, tut2[i].PresentationConfigId, "Tutorial selection must be deterministic.");

            var sessionUsedIds = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (var tc in tut1)
            {
                Assert.IsTrue(sessionUsedIds.Add(tc.StimulusId), $"Duplicate tutorial stimulus_id: {tc.StimulusId}");
                Assert.IsTrue(bank.TryFindIdentity(tc.StimulusId, out var id));
                Assert.AreEqual(DeterministicStimulusSelector.TrainingPartition, id.datasetPartition, "Tutorial must never leak HELDOUT_ASSESSMENT.");
                Assert.IsTrue(usableMap.TryGetValue(tc.PresentationConfigId, out var cfg) && cfg.accepted && cfg.matchedPairAccepted);
                Assert.LessOrEqual(tc.ProvisionalComplexityLevel, 2, "Tutorial cases must use low-complexity N1/N2 stimuli.");
            }

            // PR #604 refinement: Tutorial demonstrations 5 (index 4, MATCH) and 6 (index 5, NON_MATCH)
            // must use open linear geometries with rotation <= 90 degrees and zero HELDOUT leakage.
            Assert.IsTrue(tut1[4].StructuralMatch, "Tutorial demo 5 must remain MATCH.");
            Assert.IsFalse(tut1[5].StructuralMatch, "Tutorial demo 6 must remain NON_MATCH.");
            Assert.LessOrEqual(tut1[4].NominalAngleDeg, 90.01f, "Tutorial demo 5 rotation must be <= 90 deg.");
            Assert.LessOrEqual(tut1[5].NominalAngleDeg, 90.01f, "Tutorial demo 6 rotation must be <= 90 deg.");
            Assert.IsTrue(bank.TryFindIdentity(tut1[4].StimulusId, out var d5Id) && d5Id.isLinearChain && d5Id.branchCount == 0,
                "Tutorial demo 5 must use an open non-branched linear geometry.");
            Assert.IsTrue(bank.TryFindIdentity(tut1[5].StimulusId, out var d6Id) && d6Id.isLinearChain && d6Id.branchCount == 0,
                "Tutorial demo 6 must use an open non-branched linear geometry.");

            int totalTrials = 0, matchCount = 0, nonMatchCount = 0;
            for (int b = 0; b < 5; b++)
            {
                Assert.AreEqual(10, run1[b].Length);
                int bMatch = 0;
                for (int t = 0; t < 10; t++)
                {
                    var s1 = run1[b][t];
                    var s2 = run2[b][t];
                    Assert.AreEqual(s1.PresentationConfigId, s2.PresentationConfigId, "Gameplay trial selection must be deterministic.");
                    Assert.AreEqual(kingdom.buildings[b].trials[t].stimulusId, s1.StimulusId,
                        $"Production stimulus assignment must remain unchanged for {kingdom.buildings[b].id}[{t}].");
                    Assert.AreEqual(kingdom.buildings[b].trials[t].presentationConfigId, s1.PresentationConfigId,
                        $"Production presentation config must remain unchanged for {kingdom.buildings[b].id}[{t}].");
                    Assert.IsTrue(sessionUsedIds.Add(s1.StimulusId), $"Repeated stimulus_id across session: {s1.StimulusId}");
                    Assert.IsTrue(bank.TryFindIdentity(s1.StimulusId, out var id));
                    Assert.AreEqual(DeterministicStimulusSelector.TrainingPartition, id.datasetPartition, "Gameplay must never expose HELDOUT_ASSESSMENT.");
                    Assert.AreEqual(1, id.properSymmetryOrder);
                    Assert.IsTrue(usableMap.TryGetValue(s1.PresentationConfigId, out var cfg) && cfg.accepted && cfg.matchedPairAccepted);

                    // Final schema 2.0 traceability invariant: (model_id, condition, rotation_axis, rotation_angle_degrees)
                    // must identify the exact bank presentation configuration (including reference orientation preset) unambiguously.
                    Assert.GreaterOrEqual(s1.LegacyModelIndex, 0);
                    Assert.Less(s1.LegacyModelIndex, bank.identities.Length);
                    Assert.AreEqual(s1.StimulusId, bank.identities[s1.LegacyModelIndex].stimulusId,
                        $"model_id={s1.LegacyModelIndex} must index {s1.StimulusId} in ShepardMetzlerStimulusBank.identities.");
                    var bankMatches = bank.usableConfigurations
                        .Where(c => c.stimulusId == s1.StimulusId &&
                            c.isMirrored == !s1.StructuralMatch &&
                            c.rotationAxisLabel == s1.RotationAxisLabel &&
                            Mathf.Abs(c.nominalAngleDeg - s1.NominalAngleDeg) < 0.5f)
                        .ToList();
                    Assert.AreEqual(1, bankMatches.Count,
                        $"Ambiguous bank lookup for {kingdom.buildings[b].id}[{t}] ({s1.LegacyModelIndex}, {s1.StructuralMatch}, {s1.RotationAxisLabel}, {s1.NominalAngleDeg}).");
                    Assert.AreEqual(s1.PresentationConfigId, bankMatches[0].configId);
                    Assert.AreEqual(s1.ReferencePresetIndex, bankMatches[0].refPresetIndex);

                    if (Mathf.Abs(s1.NominalAngleDeg - 225f) < 0.5f)
                        Assert.AreEqual(135f, s1.EffectiveDisparityDeg, 0.5f, "Nominal 225 deg must track 135 deg principal geodesic disparity.");
                    totalTrials++;
                    if (s1.StructuralMatch) { matchCount++; bMatch++; } else nonMatchCount++;
                }
                Assert.AreEqual(5, bMatch, $"Building {kingdom.buildings[b].id} must preserve 5 MATCH / 5 NON_MATCH balance.");
            }
            Assert.AreEqual(50, totalTrials);
            Assert.AreEqual(25, matchCount);
            Assert.AreEqual(25, nonMatchCount);

            // Multi-seed heldout isolation guard across 5 distinct seeds
            foreach (int seed in new[] { 20260501, 20260502, 20260503, 20260504, 20260505 })
            {
                var alt = kingdom.ResolveSessionTrials(out var altTut, seedOverride: seed);
                foreach (var s in altTut.Concat(alt.SelectMany(x => x)))
                {
                    Assert.IsTrue(bank.TryFindIdentity(s.StimulusId, out var id));
                    Assert.AreEqual(DeterministicStimulusSelector.TrainingPartition, id.datasetPartition, $"Seed {seed} leaked HELDOUT_ASSESSMENT!");
                }
            }

            // Future-building extensibility: a brand-new building with ONLY BuildingStimulusProfile (no trials[]) resolves cleanly!
            var tempKingdom = ScriptableObject.CreateInstance<KingdomDefinition>();
            var futureBuilding = ScriptableObject.CreateInstance<BuildingDefinition>();
            futureBuilding.id = "CasaFutura";
            futureBuilding.requiredPieces = 5;
            futureBuilding.stimulusProfile = BuildingStimulusProfile.Create(1, 3, 10, 5);
            futureBuilding.trials = null;
            tempKingdom.buildings = new[] { futureBuilding };
            tempKingdom.stimulusBank = bank;
            var futureResolved = tempKingdom.ResolveSessionTrials(out _);
            Assert.AreEqual(10, futureResolved[0].Length);
            Assert.AreEqual(5, futureResolved[0].Count(x => x.StructuralMatch));
            Object.DestroyImmediate(futureBuilding);
            Object.DestroyImmediate(tempKingdom);

            // Verify all 5 production UI prefabs use approved E3/E4 slate-blue material with clear cube boundaries
            foreach (var pPath in new[] {
                "Assets/Prefabs/UI/ModelPresentation.prefab",
                "Assets/Prefabs/UI/Trial.prefab",
                "Assets/Prefabs/UI/TutorialRotation.prefab",
                "Assets/Prefabs/UI/TutorialReflection.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(pPath);
                Assert.IsNotNull(prefab, pPath);
                foreach (var pres in prefab.GetComponentsInChildren<ModelPresentation>(true))
                    Assert.AreSame(approvedMat, pres.meshRenderer.sharedMaterial, $"Prefab {pPath} must use Mat_E3_SlateBlueRefined.");
            }
#else
            Assert.Pass("Editor asset validation.");
#endif
        }

        [UnityTest]
        public IEnumerator ExperimentalGallery_ControlsSwitchFamiliesFinishesConditionsPosesAndOverviewCleanly()
        {
#if UNITY_EDITOR
            loadedGalleryScene = true;
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                GalleryScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return op;
            yield return null;
            yield return null;

            var gallery = Object.FindFirstObjectByType<ExperimentalStimulusGalleryController>();
            Assert.IsNotNull(gallery, "ExperimentalStimulusGalleryController must exist in gallery scene.");
            Assert.IsNotNull(gallery.trialView, "Approved TrialView must be bound.");
            Assert.IsNotNull(gallery.catalog, "ExperimentalStimulusCatalog must be bound.");

            var refPres = gallery.trialView.reference;
            var candPres = gallery.trialView.candidate;
            Assert.IsNotNull(refPres);
            Assert.IsNotNull(candPres);

            // Switch through all 5 families and verify identical projection, framing and material between Reference and Candidate
            foreach (ExperimentalStimulusFamily fam in System.Enum.GetValues(typeof(ExperimentalStimulusFamily)))
            {
                gallery.SelectFamily(fam);
                yield return null;

                var item = gallery.CurrentItem;
                Assert.IsNotNull(item);
                Assert.AreEqual(fam, item.family);

                // MATCH mode: both show referenceMesh with identical orthographic size & material
                gallery.SetNonMatch(false);
                Assert.AreSame(item.referenceMesh, refPres.meshFilter.sharedMesh);
                Assert.AreSame(item.referenceMesh, candPres.meshFilter.sharedMesh);
                Assert.AreEqual(refPres.modelCamera.orthographicSize, candPres.modelCamera.orthographicSize, 0.0001f);
                Assert.AreSame(refPres.meshRenderer.sharedMaterial, candPres.meshRenderer.sharedMaterial);

                // NON_MATCH mode: candidate switches to genuinely reflected mirroredMesh, preserving size & material
                gallery.SetNonMatch(true);
                Assert.AreSame(item.referenceMesh, refPres.meshFilter.sharedMesh);
                Assert.AreSame(item.mirroredMesh, candPres.meshFilter.sharedMesh);
                Assert.AreEqual(refPres.modelCamera.orthographicSize, candPres.modelCamera.orthographicSize, 0.0001f);
                Assert.AreSame(refPres.meshRenderer.sharedMaterial, candPres.meshRenderer.sharedMaterial);
            }

            // Switch material finishes and verify both panels update identically
            for (int f = 0; f < gallery.catalog.materialFinishes.Length; f++)
            {
                gallery.SelectFinish(f);
                Assert.AreSame(gallery.catalog.materialFinishes[f].material, refPres.meshRenderer.sharedMaterial);
                Assert.AreSame(gallery.catalog.materialFinishes[f].material, candPres.meshRenderer.sharedMaterial);
            }

            // Independent inspection rotation + ResetOrientations
            gallery.SetNonMatch(false);
            gallery.SetAxis(1);
            gallery.SetAngleIndex(4); // 90 deg
            Quaternion baseRefRot = refPres.meshFilter.transform.localRotation;
            Quaternion baseCandRot = candPres.meshFilter.transform.localRotation;

            gallery.SetInspectionOffsets(Quaternion.Euler(30f, 40f, 0f), Quaternion.Euler(-20f, 55f, 0f));
            Assert.AreNotEqual(baseRefRot, refPres.meshFilter.transform.localRotation);
            Assert.AreNotEqual(baseCandRot, candPres.meshFilter.transform.localRotation);

            gallery.ResetOrientations();
            Assert.Less(Quaternion.Angle(baseRefRot, refPres.meshFilter.transform.localRotation), 0.01f);
            Assert.Less(Quaternion.Angle(baseCandRot, candPres.meshFilter.transform.localRotation), 0.01f);

            // Toggle 5-Family Comparative Overview on and off
            gallery.SetOverviewMode(true);
            yield return null;
            Assert.IsTrue(gallery.IsOverviewMode);
            gallery.StepOverviewPage(1);
            yield return null;
            gallery.SetOverviewMode(false);
            yield return null;
            Assert.IsFalse(gallery.IsOverviewMode);
#else
            yield break;
#endif
        }

        [Test]
        public void E3Catalog_All12Prototypes_PassExactDiscreteChiralityConnectivityUniquenessAndMirrorPairs()
        {
#if UNITY_EDITOR
            var e3 = AssetDatabase.LoadAssetAtPath<ShepardMetzlerE3Catalog>(
                "Assets/Experimental/StimulusRedesign/E3/Data/ShepardMetzlerE3Catalog.asset");
            Assert.IsNotNull(e3, "ShepardMetzlerE3Catalog.asset must exist.");
            Assert.AreEqual(12, e3.items.Length, "E3 must contain 12 refined Shepard-Metzler prototypes.");
            Assert.IsNotNull(e3.refinedSlateBlueMaterial, "Refined E3 slate-blue material must be assigned.");
            Assert.IsNotNull(e3.deepSlateBlueMaterial, "Deep E3 slate-blue material must be assigned.");
            Assert.IsNotNull(e3.softSlateBlueMaterial, "Soft E3 slate-blue material must be assigned.");
            Assert.IsNotNull(e3.legacyE1SlateMaterial, "Legacy E1 slate material must be assigned for before/after comparison.");

            for (int i = 0; i < e3.items.Length; i++)
            {
                var item = e3.items[i];
                Assert.IsNotNull(item, $"E3 item {i} is null.");
                Assert.IsNotNull(item.referenceMesh, $"{item.shapeId}: referenceMesh null.");
                Assert.IsNotNull(item.mirroredMesh, $"{item.shapeId}: mirroredMesh null.");
                Assert.IsNotNull(item.prefab, $"{item.shapeId}: prefab null.");

                var dRep = ShepardMetzlerPerceptualAuditor.AuditDiscreteGeometry(item.cells);
                Assert.IsTrue(dRep.isSixConnected, $"{item.shapeId} must be 6-connected.");
                Assert.IsTrue(dRep.spansAllThreeAxes, $"{item.shapeId} must span all 3 axes.");
                Assert.IsTrue(dRep.isExactChiral, $"{item.shapeId} must be exact 3D chiral under all 24 proper rotations.");
                Assert.IsTrue(dRep.isExactMatchRotationallyEquivalent, $"{item.shapeId} MATCH must be rotationally equivalent.");
                Assert.IsTrue(dRep.isExactNonMatchRotationallyNonEquivalent, $"{item.shapeId} NON_MATCH must be rotationally non-equivalent.");

                var meshCorr = ShepardMetzlerPerceptualAuditor.VerifyMeshMatchesDiscreteCells(item.cells, item.referenceMesh, item.mirroredMesh);
                Assert.IsTrue(meshCorr.passed, $"{item.shapeId} baked mesh must match discrete lattice within tolerance.");
                Assert.IsTrue(meshCorr.allNormalsOutward, $"{item.shapeId} normals must point strictly outward.");
                Assert.LessOrEqual(meshCorr.maxVertexDeviationFromLattice, ShepardMetzlerPerceptualAuditor.MeshCorrespondenceTolerance);

                for (int j = 0; j < i; j++)
                {
                    Assert.IsFalse(StimulusChiralityValidator.AreGridsRotationallyEquivalent(item.cells, e3.items[j].cells),
                        $"Rotational duplicate between {item.shapeId} and {e3.items[j].shapeId}.");
                    Assert.IsFalse(ShepardMetzlerPerceptualAuditor.BelongToSameMirrorPair(item.cells, e3.items[j].cells),
                        $"Mirror-pair duplicate between {item.shapeId} and {e3.items[j].shapeId}.");
                }
            }
#endif
        }

        [Test]
        public void E3PerceptualAuditor_SymmetryEffectiveDisparityAndCameraBenchmarks_AreConsistent()
        {
#if UNITY_EDITOR
            var e3 = AssetDatabase.LoadAssetAtPath<ShepardMetzlerE3Catalog>(
                "Assets/Experimental/StimulusRedesign/E3/Data/ShepardMetzlerE3Catalog.asset");
            Assert.IsNotNull(e3);

            // Benchmark completeness: 5 cameras x 360 poses = 1,800 poses
            Assert.AreEqual(5, e3.cameraBenchmarks.Length);
            foreach (var bench in e3.cameraBenchmarks)
                Assert.AreEqual(360, bench.totalPosesEvaluated, $"Camera {bench.config.id} must evaluate 360 poses.");

            Assert.IsFalse(e3.recommendedCamera.usePerspective, "Recommended standardized E3 camera should be orthographic based on benchmark.");
            var recBench = e3.cameraBenchmarks.First(b => b.config.id == e3.recommendedCamera.id);
            Assert.AreEqual(0, recBench.posesWithEdgeOnDegeneracy, "Recommended camera must have 0 edge-on poses across approved rotations.");
            Assert.AreEqual(0, recBench.posesWithNearCollinearBasis, "Recommended camera must have 0 near-collinear basis poses.");

            // SM01 explicitly demonstrates C2 symmetry (order 2); SM02 has trivial symmetry (order 1)
            var sm01 = e3.FindById("SM01_QuadTwist4");
            var sm02 = e3.FindById("SM02_Hook5");
            Assert.IsNotNull(sm01);
            Assert.IsNotNull(sm02);
            Assert.AreEqual(2, sm01.properSymmetryOrder);
            Assert.AreEqual(1, sm02.properSymmetryOrder);

            // For sym=1 shape, effective disparity at 225 deg equals geodesic SO(3) angle 135 deg without false symmetry mismatch
            var sm02Audit = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                sm02.cells, false, e3.recommendedCamera, Quaternion.identity, Vector3.up, 225f, sm02.framingRadius);
            Assert.AreEqual(135f, sm02Audit.effectiveDisparityDeg, 0.5f);
            Assert.AreEqual(PerceptualAuditFlags.None, sm02Audit.flags & PerceptualAuditFlags.SymmetryDisparityMismatch);

            // For SM01 (C2), there exists a 180-deg proper symmetry rotation where effective disparity collapses to 0 deg
            var sm01Disc = ShepardMetzlerPerceptualAuditor.AuditDiscreteGeometry(sm01.cells);
            Assert.AreEqual(2, sm01Disc.properSymmetryRotations.Length);
            bool foundNonIdentitySym = sm01Disc.properSymmetryRotations.Any(q => Quaternion.Angle(Quaternion.identity, q) > 90f);
            Assert.IsTrue(foundNonIdentitySym, "SM01 must report its non-trivial 180-deg C2 proper symmetry rotation.");

            // Confirm perceptual auditor flags known hidden-cube pose cleanly
            var sm03 = e3.FindById("SM03_StepS5");
            var occludedAudit = ShepardMetzlerPerceptualAuditor.AuditOrientation(
                sm03.cells, true, e3.recommendedCamera, Quaternion.identity, Vector3.forward, 225f, sm03.framingRadius);
            Assert.Greater(occludedAudit.fullyHiddenCubes, 0);
            Assert.IsFalse(occludedAudit.IsAcceptableProvisional);
            Assert.AreNotEqual(PerceptualAuditFlags.None, occludedAudit.flags & PerceptualAuditFlags.FullyHiddenCube);
#endif
        }

        [UnityTest]
        public IEnumerator E3GalleryScene_SupportsRefinedPresentationCameraToggleFlaggedPosesAndDiagnosticHud()
        {
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Experimental/StimulusRedesign/Scenes/ExperimentalStimulusGallery.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;

            var gallery = Object.FindFirstObjectByType<ExperimentalStimulusGalleryController>();
            Assert.IsNotNull(gallery);
            gallery.SetViewMode(GalleryViewMode.E3Refinement);
            yield return null;
            Assert.IsTrue(gallery.IsE3Mode, "Gallery must support E3 Shepard-Metzler validation mode.");
            Assert.IsTrue(gallery.IsRefinedE3Visual, "Gallery must start with refined E3 visual presentation.");
            Assert.IsNotNull(gallery.CurrentE3Item);

            var refPres = gallery.trialView.reference;
            var candPres = gallery.trialView.candidate;

            // Toggle Original (E1) vs Refined (E3) presentation and verify symmetric material assignment
            gallery.SetRefinedE3Visual(false);
            Assert.AreSame(gallery.e3Catalog.legacyE1SlateMaterial, refPres.meshRenderer.sharedMaterial);
            Assert.AreSame(gallery.e3Catalog.legacyE1SlateMaterial, candPres.meshRenderer.sharedMaterial);

            gallery.SetRefinedE3Visual(true);
            for (int shade = 0; shade < 3; shade++)
            {
                gallery.SelectE3Shade(shade);
                Assert.AreSame(refPres.meshRenderer.sharedMaterial, candPres.meshRenderer.sharedMaterial);
            }

            // Toggle Baseline vs Recommended camera and verify consistent orthographic framing on both panels
            string recCamId = gallery.ActiveCameraConfig.id;
            gallery.ToggleBaselineVsRecommendedCamera();
            Assert.AreNotEqual(recCamId, gallery.ActiveCameraConfig.id);
            Assert.AreEqual(refPres.modelCamera.orthographicSize, candPres.modelCamera.orthographicSize, 0.0001f);
            gallery.ToggleBaselineVsRecommendedCamera();
            Assert.AreEqual(recCamId, gallery.ActiveCameraConfig.id);

            // Step through flagged poses and toggle developer diagnostic HUD
            gallery.SelectE3ItemById("SM03_StepS5");
            gallery.StepFlaggedPose();
            yield return null;
            gallery.SetDiagnosticHudVisible(true);
            yield return null;
            Assert.IsTrue(gallery.IsDiagnosticHudVisible);
            Assert.AreEqual(gallery.CurrentE3Item.cubeCount, gallery.LastCandidateAudit.cubeCount);

            gallery.SetDiagnosticHudVisible(false);
            yield return null;
            Assert.IsFalse(gallery.IsDiagnosticHudVisible);
#else
            yield break;
#endif
        }

        [Test]
        public void E4StimulusBank_AllIdentities_AreUniqueExactChiralSym1WithValidDescriptorsAndMeshes()
        {
#if UNITY_EDITOR
            var bank = AssetDatabase.LoadAssetAtPath<ShepardMetzlerStimulusBank>(
                "Assets/Data/StimulusBank/Data/ShepardMetzlerStimulusBank.asset");
            Assert.IsNotNull(bank, "E4 ShepardMetzlerStimulusBank.asset must exist.");
            Assert.GreaterOrEqual(bank.identities.Length, 250, "E4 bank must contain at least 250 unique geometric identities.");
            Assert.AreEqual(bank.identities.Length, bank.empiricalEstimates.Length, "Concept C empirical slots must align 1:1 with Concept A identities.");
            Assert.IsNotNull(bank.approvedSlateBlueMaterial);
            Assert.IsFalse(bank.standardizedCamera.usePerspective, "Standardized E3/E4 camera must be orthographic.");

            var seenIds = new HashSet<string>(System.StringComparer.Ordinal);
            var seenMirrorPairs = new HashSet<string>(System.StringComparer.Ordinal);
            var seenCanon = new HashSet<string>(System.StringComparer.Ordinal);

            for (int i = 0; i < bank.identities.Length; i++)
            {
                var id = bank.identities[i];
                Assert.IsTrue(seenIds.Add(id.stimulusId), $"Duplicate stimulus_id: {id.stimulusId}");
                Assert.IsTrue(seenMirrorPairs.Add(id.mirrorPairId), $"Duplicate mirror_pair_id: {id.mirrorPairId}");
                Assert.IsTrue(seenCanon.Add(id.canonicalSignature), $"Duplicate canonical_signature: {id.stimulusId}");

                Assert.GreaterOrEqual(id.cubeCount, 5);
                Assert.LessOrEqual(id.cubeCount, 8);
                Assert.LessOrEqual(id.maxBranchDegree, 3, $"{id.stimulusId} exceeds E3 maxBranchDegree <= 3.");
                Assert.AreEqual(1, id.properSymmetryOrder, $"{id.stimulusId} must have properSymmetryOrder == 1.");
                Assert.AreEqual("EXACT_CHIRAL_VERIFIED", id.geometryValidationStatus);
                Assert.AreEqual(id.isLinearChain, id.directionChangeCountDefined,
                    $"{id.stimulusId}: direction_change_count must be defined iff isLinearChain.");
                if (!id.directionChangeCountDefined)
                    Assert.AreEqual(-1, id.directionChangeCount, $"{id.stimulusId}: branched shape must not invent direction_change_count.");

                Assert.GreaterOrEqual(id.usableMatchedPairCount, 1, $"{id.stimulusId} must have >= 1 usable matched pair.");
                Assert.IsNotNull(id.referenceMesh, $"{id.stimulusId}: referenceMesh null.");
                Assert.IsNotNull(id.mirroredMesh, $"{id.stimulusId}: mirroredMesh null.");
                Assert.IsNotNull(id.prefab, $"{id.stimulusId}: prefab null.");
                Assert.IsTrue(id.meshCorrespondencePassed, $"{id.stimulusId}: mesh correspondence must pass.");
                Assert.LessOrEqual(id.maxMeshVertexDeviation, ShepardMetzlerPerceptualAuditor.MeshCorrespondenceTolerance);

                Assert.AreEqual(id.stimulusId, bank.empiricalEstimates[i].stimulusId);
                Assert.AreEqual("UNCALIBRATED_AWAITING_EMPIRICAL_DATA", bank.empiricalEstimates[i].calibrationStatus);
                Assert.AreEqual(0, bank.empiricalEstimates[i].sampleSizeN);
            }

            // Re-verify exact 24-rotation discrete chirality & mesh correspondence on a stratified sample across all 5 levels
            for (int lv = 1; lv <= 5; lv++)
            {
                var inLv = bank.QueryIdentities(complexityLevel: lv);
                Assert.GreaterOrEqual(inLv.Count, 20, $"Complexity level {lv} must have healthy geometric coverage.");
                for (int k = 0; k < Mathf.Min(5, inLv.Count); k++)
                {
                    var sample = inLv[k];
                    var dRep = ShepardMetzlerPerceptualAuditor.AuditDiscreteGeometry(sample.canonicalGeometry);
                    Assert.IsTrue(dRep.isExactChiral && dRep.isSixConnected && dRep.spansAllThreeAxes && dRep.properSymmetryOrder == 1);
                    var mRep = ShepardMetzlerPerceptualAuditor.VerifyMeshMatchesDiscreteCells(sample.canonicalGeometry, sample.referenceMesh, sample.mirroredMesh);
                    Assert.IsTrue(mRep.passed && mRep.allNormalsOutward);
                }
            }
#endif
        }

        [Test]
        public void E4StimulusBank_MatchedPairScreening_HasExactConditionParityCoverageAndHeldoutIsolation()
        {
#if UNITY_EDITOR
            var bank = AssetDatabase.LoadAssetAtPath<ShepardMetzlerStimulusBank>(
                "Assets/Data/StimulusBank/Data/ShepardMetzlerStimulusBank.asset");
            Assert.IsNotNull(bank);

            var cov = bank.coverageSummary;
            Assert.Greater(cov.usableMatchTrials, 2000);
            Assert.AreEqual(cov.usableMatchTrials, cov.usableNonMatchTrials, "Usable MATCH and NON_MATCH counts must be strictly equal.");
            Assert.AreEqual(cov.usableMatchTrials * 2, bank.usableConfigurations.Length);

            // Joint Complexity (1..5) x Approved Angle (45..225) exact 50/50 parity & non-empty coverage
            float[] angles = { 45f, 90f, 135f, 180f, 225f };
            for (int lv = 1; lv <= 5; lv++)
            {
                var heldoutInLv = bank.QueryIdentities(complexityLevel: lv, requiredPartition: "HELDOUT_ASSESSMENT");
                Assert.GreaterOrEqual(heldoutInLv.Count, 3, $"Level {lv} must reserve unseen identities in HELDOUT_ASSESSMENT.");

                foreach (float ang in angles)
                {
                    var m = bank.QueryUsableConfigurations(complexityLevel: lv, nominalAngleDeg: ang, conditionFilter: 1);
                    var nm = bank.QueryUsableConfigurations(complexityLevel: lv, nominalAngleDeg: ang, conditionFilter: 2);
                    Assert.AreEqual(m.Count, nm.Count, $"Parity mismatch at L{lv} {ang} deg.");
                    Assert.GreaterOrEqual(m.Count, 25, $"Sparse coverage at L{lv} {ang} deg.");

                    // Verify SO(3) geodesic disparity for 225 deg is 135 deg
                    if (Mathf.Abs(ang - 225f) < 0.5f && m.Count > 0)
                    {
                        Assert.AreEqual(225f, m[0].nominalAngleDeg, 0.1f);
                        Assert.AreEqual(135f, m[0].geodesicAngleDeg, 0.5f);
                        Assert.AreEqual(135f, m[0].effectiveDisparityDeg, 0.5f);
                    }
                }
            }

            // Deterministic sampling & TRAIN/HELDOUT + exposure isolation
            Assert.IsTrue(bank.TrySampleDeterministicConfiguration(12345, out var s1, complexityLevel: 3, requiredPartition: "TRAIN"));
            Assert.IsTrue(bank.TrySampleDeterministicConfiguration(12345, out var s2, complexityLevel: 3, requiredPartition: "TRAIN"));
            Assert.AreEqual(s1.configId, s2.configId, "Deterministic sampling with identical seed must match.");
            Assert.AreEqual("TRAIN", s1.datasetPartition, "TRAIN sampling must never leak HELDOUT_ASSESSMENT items.");

            var exclude = new HashSet<string> { s1.stimulusId };
            Assert.IsTrue(bank.TrySampleDeterministicConfiguration(12345, out var s3, complexityLevel: 3, requiredPartition: "TRAIN", excludeStimulusIds: exclude));
            Assert.AreNotEqual(s1.stimulusId, s3.stimulusId, "Exposure exclusion must prevent selecting an already-seen stimulus.");
#endif
        }

        [UnityTest]
        public IEnumerator E4GalleryScene_SupportsBrowseSearchFiltersApprovedRejectedSamplingCompareAndDiagnostic()
        {
#if UNITY_EDITOR
            var op = UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                "Assets/Experimental/StimulusRedesign/Scenes/ExperimentalStimulusGallery.unity",
                new LoadSceneParameters(LoadSceneMode.Single));
            while (!op.isDone) yield return null;
            yield return null;

            var gallery = Object.FindFirstObjectByType<ExperimentalStimulusGalleryController>();
            Assert.IsNotNull(gallery);
            Assert.IsTrue(gallery.IsE4Mode, "Gallery must start in E4 Stimulus Bank mode.");
            Assert.GreaterOrEqual(gallery.FilteredE4Count, 250);

            // Complexity filter & cube count filter
            gallery.SetE4ComplexityFilter(5);
            Assert.Greater(gallery.FilteredE4Count, 0);
            Assert.IsTrue(gallery.TryGetCurrentE4Identity(out var lv5Id));
            Assert.AreEqual(5, lv5Id.provisionalComplexityLevel);

            gallery.SetE4ComplexityFilter(0);
            gallery.SetE4CubeFilter(6);
            Assert.IsTrue(gallery.TryGetCurrentE4Identity(out var c6Id));
            Assert.AreEqual(6, c6Id.cubeCount);

            // Search by stable stimulus_id
            gallery.SetE4CubeFilter(0);
            gallery.SetE4SearchQuery(lv5Id.stimulusId);
            Assert.AreEqual(1, gallery.FilteredE4Count);
            Assert.IsTrue(gallery.TryGetCurrentE4Identity(out var found));
            Assert.AreEqual(lv5Id.stimulusId, found.stimulusId);

            // Clear search, sample random validated configuration, inspect rejected sample, compare N1-N5 & Diagnostic HUD
            gallery.SetE4SearchQuery("");
            Assert.IsTrue(gallery.SampleRandomValidatedE4Configuration(99911));
            Assert.IsFalse(gallery.IsE4InspectingRejected);
            Assert.AreSame(gallery.trialView.reference.meshRenderer.sharedMaterial, gallery.trialView.candidate.meshRenderer.sharedMaterial);

            gallery.StepE4PresentationConfig(rejectedOnly: true);
            Assert.IsTrue(gallery.IsE4InspectingRejected);

            gallery.SetDiagnosticHudVisible(true);
            yield return null;
            Assert.IsTrue(gallery.IsDiagnosticHudVisible);
            gallery.SetDiagnosticHudVisible(false);

            gallery.SetE4CompareLevelsMode(true);
            yield return null;
            Assert.IsTrue(gallery.IsE4CompareLevelsMode);
            gallery.StepOverviewPage(1);
            yield return null;
            gallery.SetE4CompareLevelsMode(false);
            yield return null;
            Assert.IsFalse(gallery.IsE4CompareLevelsMode);
#else
            yield break;
#endif
        }
    }
}
