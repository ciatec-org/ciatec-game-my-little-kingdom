using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MeuPequenoReino;
using MeuPequenoReino.Core;
using MeuPequenoReino.Gallery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MeuPequenoReino.Tests.PlayMode
{
    /// <summary>
    /// Targeted automated verification for AN-01 engineering architecture:
    /// - Valid habitat placement and strict Section 15.2 perimeter rules (only Chicken & Bird inside Town).
    /// - Movement, terrain, water, and obstacle avoidance.
    /// - Organic behavioral state transitions (Idle, Wander, GrazeOrPeck, Rest, Swim, Fly).
    /// - Day/night activity modulation without abrupt despawning.
    /// - ReducedMotion freezing and seamless resumption.
    /// - Population cap enforcement.
    /// - Environmental RNG isolation from scientific trial selection.
    /// - Villager scale consistency across Main Menu and Playable Village stages.
    /// </summary>
    public sealed class VillageAnimalEcosystemPlayModeTests
    {
        private bool loadedKingdom;
        private string prefScope;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            prefScope = $"MPR_AN01_Test_{Guid.NewGuid():N}_";
            GamePreferences.UseTestScope(prefScope);
            GamePreferences.SetReducedMotion(false);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GamePreferences.ClearActiveScope();
            GamePreferences.UseTestScope(null);

            if (!loadedKingdom)
                yield break;

            loadedKingdom = false;
            var clean = SceneManager.CreateScene("AN01CleanScene");
            SceneManager.SetActiveScene(clean);
            for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
            {
                var sc = SceneManager.GetSceneAt(i);
                if (sc != clean && sc.isLoaded)
                    yield return SceneManager.UnloadSceneAsync(sc);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator Ecosystem_EnforcesPerimeterHabitats_ObstacleAvoidance_PopulationCap_AndOrganicTransitions()
        {
            GameApplication app = null;
            yield return BootKingdom(a => app = a);

            var proto = app.Village.Composition;
            var eco = proto.AnimalEcosystem;
            Assert.That(eco, Is.Not.Null, "VillageAnimalEcosystem must be attached to VillageAuthoring.");
            Assert.That(eco.ActiveAnimalCount, Is.GreaterThan(0), "Menu completed stage must spawn organic animals.");
            Assert.That(eco.ActiveAnimalCount, Is.LessThanOrEqualTo(eco.MaxTotalAnimals), "Population cap must never be exceeded.");

            // Check Menu (completed stage) AND Playable Village (initial stage)
            AssertAllAgentsRespectSpatialInvariants(eco, "Menu/Completed");
            Assert.That(eco.Agents.Select(a => a.Profile.kind).Distinct().Count(), Is.EqualTo(6));
            var flyingBirds = new HashSet<VillageAnimalAgent>();
            bool witnessedLanding = false;
            bool witnessedLandingPose = false;
            bool witnessedSwim = false;

            // Every active rendered animal must use verified authorial art and ZERO ground shadows
            foreach (var ag in eco.Agents)
            {
                Assert.That(ag.Profile.isAuthorialArt, Is.True,
                    $"Active animal {ag.Profile.displayName} must use original authorial sprites (no legacy third-party placeholders in gameplay).");
                Assert.That(ag.Root.Find("Shadow"), Is.Null,
                    $"Animal {ag.Profile.displayName} must have no ground shadow child.");
                Assert.That(ag.Root.GetComponentInChildren<SpriteRenderer>().sprite, Is.Not.Null, "Every active animal must render an imported sprite.");
                Assert.That(ag.Root.GetComponentsInChildren<SpriteRenderer>(true).Length, Is.EqualTo(1),
                    $"Animal {ag.Profile.displayName} must render only its body sprite with zero replacement shadow.");
            }

            // Verify internal perimeter allows Chicken/Bird and STRICTLY excludes Cow/Sheep/Duck/Woodland
            var grid = eco.ActiveGrid;
            Assert.That(eco.Agents.Any(a => a.Profile.CanInhabitVillageInterior && grid.IsInsideVillagePerimeter(a.CurrentCell)),
                Is.True, "At least one authorial Chicken should inhabit the village interior.");
            Assert.That(eco.Agents.Any(a => !a.Profile.CanInhabitVillageInterior && grid.IsInsideVillagePerimeter(a.CurrentCell)),
                Is.False, "No restricted species (Cow/Sheep/Duck/Woodland) may spawn inside the village perimeter.");

            // Simulate 90 seconds of daytime organic activity in deterministic 0.1s steps
            var observedStates = new HashSet<AnimalBehaviorState>();
            int totalTransitionsBefore = eco.Agents.Sum(a => a.TransitionCount);
            for (int step = 0; step < 900; step++)
            {
                eco.StepSimulation(0.1f, overrideNightFactor: 0f, overrideReducedMotion: false);
                for (int i = 0; i < eco.Agents.Count; i++)
                {
                    var ag = eco.Agents[i];
                    observedStates.Add(ag.State);
                    if (ag.Profile.kind == AnimalSpeciesKind.Duck)
                    {
                        Assert.That(grid.IsWaterCell(ag.CurrentCell), Is.True);
                        Assert.That(grid.IsWaterCell(grid.WorldToCell(ag.WorldPosition)), Is.True);
                        Assert.That(Vector2Int.Distance(ag.CurrentCell, ag.HomeCell), Is.LessThanOrEqualTo(7f));
                        witnessedSwim |= ag.State == AnimalBehaviorState.Swim;
                    }
                    if (ag.Profile.kind == AnimalSpeciesKind.Bird)
                    {
                        if (ag.State == AnimalBehaviorState.Fly)
                            {
                            flyingBirds.Add(ag);
                            witnessedLandingPose |= ag.Profile.landingFrames.Contains(ag.Root.GetComponentInChildren<SpriteRenderer>().sprite);
                        }
                        else if (flyingBirds.Contains(ag))
                        {
                            Assert.That(grid.IsValidHabitatCell(ag.Profile, ag.CurrentCell), Is.True);
                            witnessedLanding = true;
                        }
                    }
                    if (ag.State != AnimalBehaviorState.Fly)
                    {
                        var cell = grid.WorldToCell(ag.WorldPosition);
                        if (!ag.Profile.CanInhabitVillageInterior)
                            Assert.That(grid.IsInsideVillagePerimeter(cell), Is.False,
                                $"Restricted species {ag.Profile.displayName} entered village perimeter at {cell}.");
                        Assert.That(grid.IsObstacleCell(ag.CurrentCell), Is.False,
                            $"Animal {ag.Profile.displayName} occupied obstacle cell {ag.CurrentCell}.");
                    }
                }
            }

            int totalTransitionsAfter = eco.Agents.Sum(a => a.TransitionCount);
            Assert.That(totalTransitionsAfter, Is.GreaterThan(totalTransitionsBefore + 15),
                "Animals must transition organically between behavioral states over time.");
            Assert.That(observedStates.Contains(AnimalBehaviorState.Idle), Is.True);
            Assert.That(observedStates.Contains(AnimalBehaviorState.Wander), Is.True);
            Assert.That(observedStates.Contains(AnimalBehaviorState.GrazeOrPeck), Is.True);
            Assert.That(observedStates.Contains(AnimalBehaviorState.Rest), Is.True);
            Assert.That(witnessedSwim, Is.True, "Ducks must swim.");
            Assert.That(flyingBirds, Is.Not.Empty, "Birds must fly.");
            Assert.That(witnessedLanding, Is.True, "Birds must land on valid dry cells.");
            Assert.That(witnessedLandingPose, Is.True, "Landing must display the generated landing sprite.");

            // Verify minimalist villager visual diversity (multiple skin tones x shirt colors at 1.75x)
            var activeResidentSprites = proto.Patrols
                .Where(p => p != null && !p.animal && p.picture != null && p.picture.sprite != null)
                .Select(p => p.picture.sprite.name)
                .Distinct()
                .ToArray();
            Assert.That(activeResidentSprites.Length, Is.GreaterThanOrEqualTo(12),
                "Village residents must exhibit rich visual diversity across skin tones and shirt colors.");
            Assert.That(activeResidentSprites.Any(n => n.Contains("_fair_") || n.Contains("_peach_")), Is.True);
            Assert.That(activeResidentSprites.Any(n => n.Contains("_tan_") || n.Contains("_brown_")), Is.True);
            Assert.That(activeResidentSprites.Any(n => n.Contains("_deep_") || n.Contains("_ebony_")), Is.True);

            // Switch to Initial Playable Village stage and verify invariants hold there too
            app.Session.TryCompleteInitialTutorialHouse();
            app.ShowVillage();
            yield return null;
            Assert.That(eco.ActiveAnimalCount, Is.GreaterThan(0));
            Assert.That(eco.ActiveAnimalCount, Is.LessThanOrEqualTo(eco.MaxTotalAnimals));
            AssertAllAgentsRespectSpatialInvariants(eco, "InitialVillage");
            Assert.That(eco.Agents.Select(a => a.Profile.kind).Distinct().Count(), Is.EqualTo(6));
        }

        [UnityTest]
        public IEnumerator Ecosystem_ModulatesDayNightActivity_RespectsReducedMotion_AndIsolatesTrialRandomness()
        {
            GameApplication app = null;
            yield return BootKingdom(a => app = a);

            var eco = app.Village.Composition.AnimalEcosystem;
            Assert.That(eco, Is.Not.Null);
            int initialCount = eco.ActiveAnimalCount;

            // 1. Daytime vs Nighttime rest fraction comparison (without abrupt despawning)
            int dayRestSamples = 0, dayTotalSamples = 0;
            for (int step = 0; step < 300; step++)
            {
                eco.StepSimulation(0.1f, overrideNightFactor: 0f, overrideReducedMotion: false);
                foreach (var a in eco.Agents)
                {
                    if (a.Profile.nightRestBias < 0.7f) continue;
                    dayTotalSamples++;
                    if (a.State == AnimalBehaviorState.Rest) dayRestSamples++;
                }
            }

            int nightRestSamples = 0, nightTotalSamples = 0;
            for (int step = 0; step < 400; step++)
            {
                eco.StepSimulation(0.1f, overrideNightFactor: 1f, overrideReducedMotion: false);
                if (step >= 100) // Allow gradual transition into nighttime resting
                {
                    foreach (var a in eco.Agents)
                    {
                        if (a.Profile.nightRestBias < 0.7f) continue;
                        nightTotalSamples++;
                        if (a.State == AnimalBehaviorState.Rest) nightRestSamples++;
                    }
                }
            }

            float dayRestRatio = dayRestSamples / (float)Mathf.Max(1, dayTotalSamples);
            float nightRestRatio = nightRestSamples / (float)Mathf.Max(1, nightTotalSamples);
            Assert.That(eco.ActiveAnimalCount, Is.EqualTo(initialCount), "Day/night transitions must not abruptly despawn animals.");
            Assert.That(nightRestRatio, Is.GreaterThan(dayRestRatio + 0.08f),
                $"Diurnal animals should rest more at night (day={dayRestRatio:0.00}, night={nightRestRatio:0.00}).");

            // 2. ReducedMotion freezes animal positions cleanly and resumes smoothly
            GamePreferences.SetReducedMotion(true);
            eco.StepSimulation(0.05f, overrideNightFactor: 0f, overrideReducedMotion: true);
            var frozenPositions = eco.Agents.Select(a => a.WorldPosition).ToArray();
            for (int step = 0; step < 60; step++)
                eco.StepSimulation(0.1f, overrideNightFactor: 0f, overrideReducedMotion: true);

            Assert.That(eco.ActiveAnimalCount, Is.EqualTo(initialCount), "ReducedMotion must not despawn animals.");
            for (int i = 0; i < eco.Agents.Count; i++)
            {
                Assert.That(Vector3.Distance(frozenPositions[i], eco.Agents[i].WorldPosition), Is.LessThan(0.0001f),
                    "ReducedMotion must freeze animal positions cleanly.");
            }

            GamePreferences.SetReducedMotion(false);
            for (int step = 0; step < 120; step++)
                eco.StepSimulation(0.1f, overrideNightFactor: 0f, overrideReducedMotion: false);
            bool anyMovedAfterResume = false;
            for (int i = 0; i < eco.Agents.Count; i++)
                if (Vector3.Distance(frozenPositions[i], eco.Agents[i].WorldPosition) > 0.05f)
                    anyMovedAfterResume = true;
            Assert.That(anyMovedAfterResume, Is.True, "Disabling ReducedMotion must smoothly resume organic movement.");

            // 3. Environmental RNG isolation: UnityEngine.Random state and trial selection stay 100% untouched
            UnityEngine.Random.InitState(123456);
            var randomStateBefore = UnityEngine.Random.state;
            for (int step = 0; step < 100; step++)
                eco.StepSimulation(0.1f, overrideNightFactor: 0.25f, overrideReducedMotion: false);
            var randomStateAfter = UnityEngine.Random.state;
            Assert.That(randomStateAfter, Is.EqualTo(randomStateBefore),
                "Animal ecosystem must never consume or mutate UnityEngine.Random state.");

            // 4. Villager scale multiplier applies consistently across both Menu and Playable Village
            var proto = app.Village.Composition;
            float configuredMult = proto.VillagerScaleMultiplier;
            Assert.That(configuredMult, Is.GreaterThanOrEqualTo(1.0f));
            var menuResidents = proto.Patrols.Where(p => !p.animal && p.picture != null).ToArray();
            Assert.That(menuResidents.Length, Is.GreaterThan(0));
            foreach (var r in menuResidents)
                Assert.That(r.picture.transform.localScale.x, Is.EqualTo(0.88f * configuredMult).Within(0.01f));

            app.Session.TryCompleteInitialTutorialHouse();
            app.ShowVillage();
            yield return null;
            foreach (var r in menuResidents)
                Assert.That(r.picture.transform.localScale.x, Is.EqualTo(0.88f * configuredMult).Within(0.01f),
                    "Villager scale must remain identical between Main Menu and Playable Village.");
        }

        [Test]
        public void SpeciesProfile_StrictlyForbidsNonChickenNonBirdInsideVillagePerimeter()
        {
            var restrictedKinds = new[]
            {
                AnimalSpeciesKind.Sheep,
                AnimalSpeciesKind.Cow,
                AnimalSpeciesKind.Duck,
                AnimalSpeciesKind.Woodland
            };

            foreach (var kind in restrictedKinds)
            {
                var p = ScriptableObject.CreateInstance<VillageAnimalSpeciesProfile>();
                try
                {
                    p.kind = kind;
                    p.allowInsideVillagePerimeter = true; // Attempt misconfiguration
                    Assert.That(p.CanInhabitVillageInterior, Is.False,
                        $"Species {kind} must NEVER be allowed inside the village perimeter.");
                }
                finally
                {
                    Object.DestroyImmediate(p);
                }
            }

            foreach (var allowedKind in new[] { AnimalSpeciesKind.Chicken, AnimalSpeciesKind.Bird })
            {
                var p = ScriptableObject.CreateInstance<VillageAnimalSpeciesProfile>();
                try
                {
                    p.kind = allowedKind;
                    p.allowInsideVillagePerimeter = true;
                    Assert.That(p.CanInhabitVillageInterior, Is.True);
                }
                finally
                {
                    Object.DestroyImmediate(p);
                }
            }
        }

        private static void AssertAllAgentsRespectSpatialInvariants(VillageAnimalEcosystem eco, string stageLabel)
        {
            var grid = eco.ActiveGrid;
            Assert.That(grid, Is.Not.Null);
            foreach (var ag in eco.Agents)
            {
                Assert.That(grid.IsValidHabitatCell(ag.Profile, ag.CurrentCell), Is.True,
                    $"[{stageLabel}] {ag.Profile.displayName} spawned on invalid cell {ag.CurrentCell}.");
                Assert.That(grid.IsObstacleCell(ag.CurrentCell), Is.False,
                    $"[{stageLabel}] {ag.Profile.displayName} spawned on obstacle cell {ag.CurrentCell}.");
                if (!ag.Profile.CanInhabitVillageInterior)
                    Assert.That(grid.IsInsideVillagePerimeter(ag.CurrentCell), Is.False,
                        $"[{stageLabel}] External-only {ag.Profile.displayName} spawned inside Town at {ag.CurrentCell}.");
            }
        }

        private IEnumerator BootKingdom(Action<GameApplication> onReady)
        {
            loadedKingdom = true;
            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            float deadline = Time.realtimeSinceStartup + 15f;
            while (Time.realtimeSinceStartup < deadline)
            {
                var a = Object.FindFirstObjectByType<GameApplication>();
                if (a != null && a.Village != null && a.ui != null && a.ui.menu.startButton.interactable)
                {
                    onReady(a);
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("Timed out booting Kingdom scene.");
        }
    }
}
