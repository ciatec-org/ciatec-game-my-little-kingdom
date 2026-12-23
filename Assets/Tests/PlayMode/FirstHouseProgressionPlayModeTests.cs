using System;
using System.Collections;
using System.Linq;
using MeuPequenoReino;
using MeuPequenoReino.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MeuPequenoReino.Tests.PlayMode
{
    /// <summary>
    /// End-to-end PlayMode verification for the experimental First House as the Tutorial Reward progression:
    /// - Initial house starts unbuilt in gameplay state and hidden in gameplay village prior to tutorial completion.
    /// - Main menu backdrop preserves the completed village composition (including the house).
    /// - Tutorial keeps village inaccessible, completes into first house construction + smooth reveal + village access.
    /// - Zero measured trials, points, or streaks are added by the tutorial or first house reward.
    /// - All prerequisite-free functional buildings are selectable (Observatory is no longer mandatory), while Mill stays locked by Bridge.
    /// - Restart cleanly resets initial house state and returns to menu.
    /// </summary>
    public sealed class FirstHouseProgressionPlayModeTests
    {
        private bool loadedKingdom;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (!loadedKingdom)
                yield break;

            loadedKingdom = false;
            var clean = SceneManager.CreateScene("FirstHouseProgressionCleanScene");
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
        public IEnumerator BeforeTutorialCompletion_GameplayVillageHidesInitialHouse_WhileMenuBackdropPreservesIt()
        {
            loadedKingdom = true;
            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var app = Object.FindFirstObjectByType<GameApplication>(FindObjectsInactive.Include);
            Assert.IsNotNull(app);
            yield return WaitForVillage(app);

            Assert.IsFalse(app.Session.InitialTutorialHouseBuilt, "Fresh session must start with first house unbuilt.");
            Assert.IsFalse(app.Session.VillageUnlocked, "Fresh session must start with village locked.");
            Assert.IsNotNull(app.Village.InitialTutorialHouseArt, "Authored initial house placement (g4-House) must be bound.");
            Assert.IsTrue(app.Village.IsInitialTutorialHouseVisible, "Main menu completed backdrop must keep the authored house visible.");

            // Opening gameplay village prior to tutorial completion must hide the initial house.
            app.ShowVillage();
            yield return null;
            Assert.IsFalse(app.Village.IsInitialTutorialHouseVisible, "Initial house must NOT appear constructed in gameplay village before tutorial completion.");

            // Constructing initial tutorial house makes it visible immediately upon refresh without adding points or buildings.
            Assert.IsTrue(app.Session.TryCompleteInitialTutorialHouse());
            app.Village.Refresh();
            yield return null;
            Assert.IsTrue(app.Village.IsInitialTutorialHouseVisible, "Initial house must appear once constructed.");
            Assert.AreEqual(0, app.Session.CompletedBuildings);
            Assert.AreEqual(0d, app.Session.TotalPoints);
            Assert.AreEqual(0, app.Session.Streak);
        }

        [UnityTest]
        public IEnumerator TutorialCompletion_ConstructsFirstHouse_RevealsVillage_AndUnlocksAllEligibleBuildings()
        {
            loadedKingdom = true;
            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var app = Object.FindFirstObjectByType<GameApplication>(FindObjectsInactive.Include);
            Assert.IsNotNull(app);
            yield return WaitForVillage(app);

            app.tutorial.ReadFocused = () => true;
            app.tutorial.ApplyFastDurationsForTest(0.03f);
            app.Village.revealDurationScale = 0.08f;

            // 1. Start from Main Menu -> Tutorial (village remains strictly inactive throughout tutorial)
            Assert.AreEqual(GameScreen.Menu, app.Session.Screen);
            app.ui.menu.startButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(GameScreen.Tutorial, app.Session.Screen);
            Assert.IsFalse(app.Village.gameObject.activeSelf, "Village must remain hidden during tutorial.");
            Assert.IsFalse(app.ui.village.gameObject.activeInHierarchy, "Village HUD must remain hidden during tutorial.");

            // 2. Drive Narrative Intro + Passive Demos + Guided 1 & 2 + Independent Practice
            float deadline = Time.realtimeSinceStartup + 25f;
            bool sawBuildingCompleteReveal = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (app.Session.Screen == GameScreen.Tutorial)
                {
                    Assert.IsFalse(app.Village.gameObject.activeSelf, "Village must never open mid-tutorial.");
                    Assert.IsFalse(app.Session.InitialTutorialHouseBuilt, "First house must stay unbuilt until tutorial completes.");
                    DriveTutorialStep(app);
                }
                else if (app.Session.Screen == GameScreen.BuildingComplete)
                {
                    sawBuildingCompleteReveal = true;
                }
                else if (app.Session.Screen == GameScreen.Village && !app.Village.Busy)
                {
                    break;
                }
                yield return null;
            }

            Assert.IsTrue(sawBuildingCompleteReveal, "Tutorial completion must play the calm first-house construction reveal.");
            Assert.AreEqual(GameScreen.Village, app.Session.Screen, "Tutorial completion must transition to the playable village.");
            Assert.IsFalse(app.Village.Busy, "Village exploration controls must be unlocked after first-house reveal.");
            Assert.IsFalse(app.Village.cameraDrag.Locked, "Camera navigation must be enabled after first-house reveal.");
            Assert.IsTrue(app.Session.InitialTutorialHouseBuilt, "First house state must be marked constructed.");
            Assert.IsTrue(app.Session.VillageUnlocked, "Village must be unlocked after first house construction.");
            Assert.IsTrue(app.Village.IsInitialTutorialHouseVisible, "Constructed first house must be visible in the village.");

            // 3. Scientific & scoring separation: 0 measured buildings, 0 points, 0 streak; construction-based population == 1 (First House)
            Assert.AreEqual(0, app.Session.CompletedBuildings, "First house must not count among the 5 measured functional constructions.");
            Assert.AreEqual(1, app.Session.Population, "First house counts as 1 completed construction for kingdom population.");
            Assert.AreEqual(1, app.ui.village.population.DisplayedPopulation, "Village HUD population must reflect the constructed First House.");
            Assert.AreEqual(0d, app.Session.TotalPoints, "Tutorial and first house must not award synthetic trial points.");
            Assert.AreEqual(0, app.Session.Streak, "Tutorial and first house must not increment streak.");
            Assert.IsFalse(app.Session.TryCompleteInitialTutorialHouse(), "Repeat first-house completion must be idempotent.");
            Assert.AreEqual(1, app.Session.Population, "Idempotent repeat must never double-count population.");

            // 4. All prerequisite-free buildings are unlocked; Observatory is NOT mandatory; Mill stays locked by Bridge.
            var buildings = app.definition.buildings;
            Assert.AreEqual(5, buildings.Length);
            for (int i = 0; i < buildings.Length; i++)
            {
                bool expectedUnlocked = buildings[i].prerequisite == null;
                Assert.AreEqual(expectedUnlocked, app.Session.IsUnlocked(i),
                    $"Unexpected unlock state for {buildings[i].id} after first house.");
            }

            // 5. Select a non-Observatory building (Ferraria) first to confirm Observatory is no longer mandatory!
            var ferraria = app.Village.buildings.First(b => b.definition != null && !b.definition.opensObservatory && b.definition.prerequisite == null);
            ferraria.button.onClick.Invoke();
            yield return null;
            Assert.IsTrue(app.ui.village.constructionDialog.IsOpen && !app.ui.village.constructionDialog.IsLockedView,
                "Non-Observatory unlocked building must open confirmation dialog.");
            app.ui.village.constructionDialog.confirmButton.onClick.Invoke();
            yield return null;

            Assert.AreEqual(GameScreen.Trial, app.Session.Screen);
            Assert.AreEqual(ferraria.Index, app.Session.CurrentBuilding);
            Assert.IsTrue(app.trials.CanPauseToVillage, "Player must be able to return to village during first measured building once first house is built.");

            // 6. Restart resets initial house state and population cleanly and returns to main menu backdrop
            app.Restart();
            yield return null;
            Assert.AreEqual(GameScreen.Menu, app.Session.Screen);
            Assert.IsFalse(app.Session.InitialTutorialHouseBuilt, "Restart must reset first house constructed state.");
            Assert.IsFalse(app.Session.VillageUnlocked, "Restart must reset village unlock state.");
            Assert.AreEqual(0, app.Session.Population, "Restart must restore initial 0 population.");
            Assert.IsTrue(app.Village.IsInitialTutorialHouseVisible, "Main menu backdrop must remain complete after restart.");
        }

        [UnityTest]
        public IEnumerator TutorialSkip_FromFirstNarrativeCard_ConstructsFirstHouseOnceWithZeroMeasuredTrials()
        {
            loadedKingdom = true;
            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var app = Object.FindFirstObjectByType<GameApplication>(FindObjectsInactive.Include);
            Assert.IsNotNull(app);
            yield return WaitForVillage(app);

            app.tutorial.ReadFocused = () => true;
            app.Village.revealDurationScale = 0.08f;

            app.ui.menu.startButton.onClick.Invoke();
            yield return null;

            Assert.AreEqual(GameScreen.Tutorial, app.Session.Screen);
            Assert.AreEqual(TutorialController.Stage.NarrativeIntro, app.tutorial.CurrentStage);
            Assert.AreEqual(0, app.tutorial.CurrentIntroCardIndex);
            var introSkip = app.ui.tutorialFirst.narrativeIntro.skipButton;
            Assert.IsNotNull(introSkip, "Skip button must be wired on NarrativeIntroView from card 0.");
            Assert.IsTrue(introSkip.gameObject.activeInHierarchy && introSkip.IsInteractable(), "Skip button must be visible and interactable from the first narrative card.");

            // Trigger skip (and double-click immediately to verify idempotence!)
            introSkip.onClick.Invoke();
            app.tutorial.SkipTutorial();

            float deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline && (app.Session.Screen != GameScreen.Village || app.Village.Busy))
                yield return null;

            Assert.AreEqual(GameScreen.Village, app.Session.Screen);
            Assert.IsTrue(app.tutorial.WasSkipped);
            Assert.IsTrue(app.Session.InitialTutorialHouseBuilt, "Skipping tutorial must construct the First House reward.");
            Assert.IsTrue(app.Session.VillageUnlocked);
            Assert.IsTrue(app.Village.IsInitialTutorialHouseVisible);
            Assert.AreEqual(0, app.Session.CompletedBuildings, "Skipping tutorial must not create measured building completions.");
            Assert.AreEqual(1, app.Session.Population, "First House reward must grant exactly 1 inhabitant.");
            Assert.AreEqual(1, app.ui.village.population.DisplayedPopulation);
            Assert.AreEqual(0d, app.Session.TotalPoints, "Skipping tutorial must grant zero synthetic points.");
            Assert.AreEqual(0, app.Session.Streak, "Skipping tutorial must grant zero synthetic streak.");
        }

        [UnityTest]
        public IEnumerator TutorialSkip_DuringDemonstrationsAndGuidedPractice_ExitsCleanlyWithoutStuckState()
        {
            loadedKingdom = true;
            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var app = Object.FindFirstObjectByType<GameApplication>(FindObjectsInactive.Include);
            Assert.IsNotNull(app);
            yield return WaitForVillage(app);

            app.tutorial.ReadFocused = () => true;
            app.tutorial.ApplyFastDurationsForTest(0.03f);
            app.Village.revealDurationScale = 0.08f;

            // 1. Advance to PassiveDemonstrations and skip via tutorialFirst.skipButton
            app.ui.menu.startButton.onClick.Invoke();
            yield return null;
            float deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline && app.tutorial.CurrentStage != TutorialController.Stage.PassiveDemonstrations)
            {
                if (app.tutorial.CurrentStage == TutorialController.Stage.NarrativeIntro)
                    app.ui.tutorialFirst.narrativeIntro.advanceButton.onClick.Invoke();
                yield return null;
            }
            Assert.AreEqual(TutorialController.Stage.PassiveDemonstrations, app.tutorial.CurrentStage);
            Assert.IsNotNull(app.ui.tutorialFirst.skipButton);
            Assert.IsTrue(app.ui.tutorialFirst.skipButton.gameObject.activeInHierarchy && app.ui.tutorialFirst.skipButton.IsInteractable());

            app.ui.tutorialFirst.skipButton.onClick.Invoke();
            deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline && (app.Session.Screen != GameScreen.Village || app.Village.Busy))
                yield return null;

            Assert.AreEqual(GameScreen.Village, app.Session.Screen);
            Assert.AreEqual(1, app.Session.Population);
            Assert.AreEqual(0d, app.Session.TotalPoints);

            // 2. Restart, advance into Screen 2 (GuidedCompatible with Spotlight active) and skip via tutorialSecond.skipButton!
            app.Restart();
            yield return null;
            app.ui.menu.startButton.onClick.Invoke();
            yield return null;
            deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline && app.tutorial.CurrentStage != TutorialController.Stage.GuidedCompatible)
            {
                DriveTutorialStep(app);
                yield return null;
            }
            Assert.AreEqual(TutorialController.Stage.GuidedCompatible, app.tutorial.CurrentStage);
            Assert.IsNotNull(app.ui.tutorialSecond.skipButton);
            Assert.IsTrue(app.ui.tutorialSecond.skipButton.gameObject.activeInHierarchy && app.ui.tutorialSecond.skipButton.IsInteractable());

            app.ui.tutorialSecond.skipButton.onClick.Invoke();
            deadline = Time.realtimeSinceStartup + 10f;
            while (Time.realtimeSinceStartup < deadline && (app.Session.Screen != GameScreen.Village || app.Village.Busy))
                yield return null;

            Assert.AreEqual(GameScreen.Village, app.Session.Screen);
            Assert.IsFalse(app.ui.tutorialSecond.spotlight.IsSpotlightVisible, "Spotlight must be dismissed cleanly on skip.");
            Assert.AreEqual(1, app.Session.Population);
            Assert.AreEqual(0, app.Session.CompletedBuildings);
            Assert.AreEqual(0d, app.Session.TotalPoints);
        }

        private static void DriveTutorialStep(GameApplication app)
        {
            var ui = app.ui;
            var tutorial = app.tutorial;
            if (ui.tutorialFirst.gameObject.activeInHierarchy)
            {
                if (tutorial.CurrentStage == TutorialController.Stage.NarrativeIntro &&
                    ui.tutorialFirst.narrativeIntro != null && ui.tutorialFirst.narrativeIntro.advanceButton != null &&
                    ui.tutorialFirst.narrativeIntro.advanceButton.IsInteractable())
                    ui.tutorialFirst.narrativeIntro.advanceButton.onClick.Invoke();
                else if (tutorial.AdvanceUnlocked && ui.tutorialFirst.nextButton != null && ui.tutorialFirst.nextButton.IsInteractable())
                    ui.tutorialFirst.nextButton.onClick.Invoke();
            }
            else if (ui.tutorialSecond.gameObject.activeInHierarchy)
            {
                if (tutorial.CurrentStage == TutorialController.Stage.GuidedCompatible &&
                    tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse &&
                    ui.tutorialSecond.servesButton != null && ui.tutorialSecond.servesButton.IsInteractable())
                    ui.tutorialSecond.servesButton.onClick.Invoke();
                else if (tutorial.CurrentStage == TutorialController.Stage.GuidedIncompatible &&
                    tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse &&
                    ui.tutorialSecond.rejectsButton != null && ui.tutorialSecond.rejectsButton.IsInteractable())
                    ui.tutorialSecond.rejectsButton.onClick.Invoke();
                else if (tutorial.CurrentStage == TutorialController.Stage.IndependentPractice &&
                    ui.tutorialSecond.servesButton != null && ui.tutorialSecond.servesButton.IsInteractable() &&
                    ui.tutorialSecond.rejectsButton != null && ui.tutorialSecond.rejectsButton.IsInteractable())
                    (tutorial.IndependentPracticeExpectedServes ? ui.tutorialSecond.servesButton : ui.tutorialSecond.rejectsButton).onClick.Invoke();
            }
        }

        private static IEnumerator WaitForVillage(GameApplication app, float timeoutSeconds = 8f)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (app != null && app.Village == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
        }
    }
}
