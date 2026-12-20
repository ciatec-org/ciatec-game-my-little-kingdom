using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MeuPequenoReino;
using MeuPequenoReino.Core;
using MeuPequenoReino.Telemetry;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace MeuPequenoReino.Tests.PlayMode
{
    /// <summary>
    /// End-to-end functional, accessibility, and scientific-safeguard tests for GLP-01 (Great Book of Projects).
    /// </summary>
    public sealed class GreatBookOfProjectsPlayModeTests
    {
        private bool loadedKingdom;
        private Keyboard syntheticKeyboard;
        private InputSettings.BackgroundBehavior origBg;
        private InputSettings.EditorInputBehaviorInPlayMode origEd;
        private bool inputSettingsChanged;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (syntheticKeyboard != null)
            {
                if (InputSystem.devices.Contains(syntheticKeyboard))
                    InputSystem.RemoveDevice(syntheticKeyboard);
                syntheticKeyboard = null;
            }
            if (inputSettingsChanged)
            {
                InputSystem.settings.backgroundBehavior = origBg;
                InputSystem.settings.editorInputBehaviorInPlayMode = origEd;
                inputSettingsChanged = false;
            }
            if (!loadedKingdom)
                yield break;

            loadedKingdom = false;
            var clean = SceneManager.CreateScene("GreatBookCleanScene");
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
        public void CatalogModel_SupportsArbitraryFutureBuildingCounts_AndEnforcesSingleSourceOfTruth()
        {
            var tempKingdom = ScriptableObject.CreateInstance<KingdomDefinition>();
            var buildings = new BuildingDefinition[8];
            for (int i = 0; i < buildings.Length; i++)
            {
                buildings[i] = ScriptableObject.CreateInstance<BuildingDefinition>();
                buildings[i].id = $"Future_{i}";
                buildings[i].displayName = $"Construção {i}";
                buildings[i].requiredPieces = 5;
                buildings[i].trials = Enumerable.Range(0, 10)
                    .Select(t => new TrialDefinition { structuralMatch = t % 2 == 0 })
                    .ToArray();
            }
            buildings[5].prerequisite = buildings[4];
            tempKingdom.buildings = buildings;

            var session = tempKingdom.CreateSession();
            var list = new List<GreatBookProjectEntry>();

            // Before tutorial: initial house absent; 7 Available + 1 Locked
            GreatBookProjectModel.BuildCatalog(session, tempKingdom, list);
            Assert.AreEqual(8, list.Count);
            Assert.IsFalse(list.Any(e => e.IsInitialHouse));
            Assert.AreEqual(GreatBookProjectStatus.Locked, list[5].Status);
            Assert.AreEqual(GreatBookProjectStatus.Available, list[5].PrerequisiteStatus);

            // After tutorial: initial house appears as Completed (0 measured units); total 9 entries (> 6 -> multi-page ready)
            Assert.IsTrue(session.TryCompleteInitialTutorialHouse());
            GreatBookProjectModel.BuildCatalog(session, tempKingdom, list);
            Assert.AreEqual(9, list.Count);
            Assert.IsTrue(list[0].IsInitialHouse);
            Assert.AreEqual(GreatBookProjectStatus.Completed, list[0].Status);
            Assert.AreEqual(0, list[0].RequiredUnits);
            Assert.IsFalse(list[0].CanStart || list[0].CanResume || list[0].CanOpenObservatory);

            // Pause building 4 at 2/5 pieces -> building 4 is InProgress & resumable; building 5 sees prerequisite InProgress; others cannot start concurrently
            Assert.IsTrue(session.StartBuilding(4));
            session.ApplyCorrectAnswer(); // match -> 1
            session.ApplyCorrectAnswer(); // non-match -> 1
            session.ApplyCorrectAnswer(); // match -> 2
            Assert.IsTrue(session.Pause());

            GreatBookProjectModel.BuildCatalog(session, tempKingdom, list);
            var b4 = list.Single(e => e.BuildingIndex == 4);
            var b5 = list.Single(e => e.BuildingIndex == 5);
            var b0 = list.Single(e => e.BuildingIndex == 0);
            Assert.AreEqual(GreatBookProjectStatus.InProgress, b4.Status);
            Assert.AreEqual(2, b4.CompletedUnits);
            Assert.AreEqual(5, b4.RequiredUnits);
            Assert.IsTrue(b4.CanResume);
            Assert.AreEqual(GreatBookProjectStatus.InProgress, b5.PrerequisiteStatus);
            Assert.AreEqual(GreatBookProjectStatus.Available, b0.Status);
            Assert.IsFalse(b0.CanStart, "Concurrent construction must remain blocked while another construction is paused.");

            foreach (var b in buildings) Object.DestroyImmediate(b);
            Object.DestroyImmediate(tempKingdom);
        }

        [UnityTest]
        public IEnumerator GreatBook_FullFlow_States_KeyboardNavigation_StartResumeObservatory_AndZeroTelemetryImpact()
        {
            loadedKingdom = true;
            var kb = AddSyntheticKeyboard();

            string telemetryDir = Path.Combine(Application.persistentDataPath, "Telemetry");
            var existingFiles = Directory.Exists(telemetryDir)
                ? new HashSet<string>(Directory.GetFiles(telemetryDir, "session_*.json"))
                : new HashSet<string>();

            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            yield return null;
            yield return null;

            var app = Object.FindFirstObjectByType<GameApplication>(FindObjectsInactive.Include);
            Assert.IsNotNull(app);
            yield return WaitForVillage(app);

            var book = app.ui.village.greatBookView;
            Assert.IsNotNull(book, "GreatBookView must be wired on VillageHUD.");
            Assert.IsNotNull(book.catalog, "GreatBookIllustrationCatalog must be assigned.");
            Assert.IsNotNull(book.catalog.bookSpreadSprite, "Original open book spread sprite must be assigned.");
            Assert.IsNotNull(book.catalog.initialHouse.colorIllustration, "Original initial house illustration must be assigned.");
            Assert.AreEqual(5, book.catalog.buildings.Length, "All 5 playable buildings must have original manuscript illustrations.");

            // Complete tutorial -> first house constructed -> enter village
            app.tutorial.ReadFocused = () => true;
            var screenSize = new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            app.trials.ReadTiming = () => new TrialController.TimingSample(
                Time.realtimeSinceStartupAsDouble,
                System.Math.Min(Time.unscaledDeltaTime, 0.05f),
                true,
                screenSize);
            app.tutorial.ApplyFastDurationsForTest(0.03f);
            app.Village.revealDurationScale = 0.05f;
            app.ui.menu.startButton.onClick.Invoke();
            yield return DriveTutorialToVillage(app);

            Assert.AreEqual(GameScreen.Village, app.Session.Screen);
            Assert.IsTrue(app.Session.InitialTutorialHouseBuilt);
            Assert.IsTrue(app.ui.village.greatBookButton.interactable, "Great Book button must be enabled on playable village.");

            string activeTelemetryFile = Directory.Exists(telemetryDir)
                ? Directory.GetFiles(telemetryDir, "session_*.json").FirstOrDefault(f => !existingFiles.Contains(f))
                : null;
            Assert.IsNotNull(activeTelemetryFile, "Telemetry session file must exist after Novo jogo.");

            // 1. Open Great Book right after tutorial completion
            app.ui.village.greatBookButton.onClick.Invoke();
            yield return null;

            Assert.IsTrue(book.IsOpen, "Great Book must open on button click.");
            Assert.IsTrue(app.Village.cameraDrag.InputBlocked, "Village camera input must be blocked while book is open.");
            Assert.IsTrue(EventSystem.current.sendNavigationEvents, "UI keyboard navigation must be enabled while book is open.");
            Assert.AreEqual(6, book.EntryCount, "Book must display Primeira Casa + 5 playable buildings.");
            Assert.AreEqual(1, book.TotalPages, "6 entries fit cleanly on one page without unnecessary pagination clutter.");
            Assert.IsFalse(book.previousPageButton.gameObject.activeSelf);
            Assert.IsFalse(book.nextPageButton.gameObject.activeSelf);

            // Inspect Primeira Casa (COMPLETED)
            book.SelectProjectById(GreatBookProjectModel.InitialHouseProjectId, focusSlot: true);
            yield return null;
            Assert.AreEqual(GreatBookProjectStatus.Completed, book.SelectedEntry.Status);
            Assert.IsTrue(book.detailColorImage.enabled, "Completed Primeira Casa must show full-color manuscript illustration.");
            Assert.IsTrue(book.detailCheckmarkBadge.gameObject.activeSelf, "Completed Primeira Casa must show discrete checkmark.");
            Assert.IsFalse(book.primaryActionButton.gameObject.activeSelf, "Completed Primeira Casa must not show unnecessary action button.");

            // Keyboard navigation across Left Page grid + Right Page + Escape close
            yield return TapKey(kb, Key.RightArrow);
            Assert.AreEqual(1, book.SelectedIndex, "RightArrow must advance selection from slot 0 to slot 1.");
            Assert.AreEqual(GreatBookProjectStatus.Available, book.SelectedEntry.Status);
            Assert.IsTrue(book.detailSilhouetteImage.enabled, "Available construction must display black architectural silhouette.");
            Assert.IsTrue(book.primaryActionButton.gameObject.activeSelf && book.primaryActionButton.interactable);
            Assert.IsTrue(book.catalogSlots[1].button.IsKeyboardFocused, "Visible keyboard focus must track active catalog slot.");

            // Navigate to Locked Mill (index 5 = row 2, col 1)
            yield return TapKey(kb, Key.DownArrow);
            yield return TapKey(kb, Key.DownArrow);
            Assert.AreEqual(5, book.SelectedIndex, "Down arrows must navigate vertically to Moinho.");
            Assert.AreEqual("Moinho", book.SelectedEntry.ProjectId);
            Assert.AreEqual(GreatBookProjectStatus.Locked, book.SelectedEntry.Status);
            Assert.IsTrue(book.detailPadlockBadge.gameObject.activeSelf, "Locked construction must show padlock.");
            Assert.IsTrue(book.dependencyStripRoot.activeSelf, "Locked construction must show visual dependency strip.");
            Assert.IsTrue(book.prereqSilhouetteImage.enabled && !book.prereqColorImage.enabled,
                "Unfinished prerequisite (Ponte) must NOT appear as fully colored inside dependency diagram.");
            Assert.IsFalse(book.primaryActionButton.gameObject.activeSelf, "Locked construction must not show Start button.");

            // Press Escape to close book cleanly and return to village
            yield return TapKey(kb, Key.Escape);
            Assert.IsFalse(book.IsOpen, "Escape must close the Great Book cleanly.");
            Assert.IsFalse(app.Village.cameraDrag.InputBlocked, "Closing book must restore village camera controls.");
            Assert.AreEqual(GameScreen.Village, app.Session.Screen);

            // Verify ZERO telemetry / scoring / progression contamination from opening & navigating the book!
            var telAfterBrowse = JsonUtility.FromJson<TelemetrySessionRecord>(File.ReadAllText(activeTelemetryFile));
            Assert.AreEqual(0, telAfterBrowse.trials.Count, "Opening and navigating Great Book must record zero measured trials.");
            Assert.AreEqual(0d, app.Session.TotalPoints);
            Assert.AreEqual(0, app.Session.Streak);
            Assert.AreEqual(0, app.Session.CompletedBuildings);

            // 2. Start Bridge directly from the Great Book (reusing existing VillageConstructionDialog confirmation flow!)
            app.OpenGreatBook();
            yield return null;
            book.SelectProjectById("Ponte", focusSlot: true);
            yield return null;
            Assert.AreEqual(GreatBookProjectStatus.Available, book.SelectedEntry.Status);
            book.primaryActionButton.onClick.Invoke();
            yield return null;

            Assert.IsFalse(book.IsOpen, "Requesting start from book must hand off cleanly to confirmation dialog.");
            Assert.IsTrue(app.ui.village.constructionDialog.IsOpen && !app.ui.village.constructionDialog.IsLockedView,
                "Starting from book must reuse existing VillageConstructionDialog confirmation flow.");
            app.ui.village.constructionDialog.confirmButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(GameScreen.Trial, app.Session.Screen);

            // 3. Complete 2 matching pieces on Bridge, pause to village, inspect IN_PROGRESS state & Resume from Book!
            int bridgeIdx = app.definition.IndexOf(app.definition.buildings.First(b => b.id == "Ponte"));
            Assert.AreEqual(bridgeIdx, app.Session.CurrentBuilding);
            while (app.Session.Pieces(bridgeIdx) < 2)
            {
                yield return WaitUntilTrialReady(app);
                bool expected = app.definition.GetTrial(app.Session).structuralMatch;
                (expected ? app.ui.trial.servesButton : app.ui.trial.rejectsButton).onClick.Invoke();
                yield return null;
            }
            yield return WaitUntilTrialReady(app);
            int pausedCandidateBeforeBook = app.Session.CandidateIndex;
            app.ui.trial.visitButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(app.Session.Paused && app.Session.Screen == GameScreen.Village);

            app.OpenGreatBook();
            yield return null;
            Assert.AreEqual("Ponte", book.SelectedEntry.ProjectId, "Opening book while paused must auto-select the IN_PROGRESS building.");
            Assert.AreEqual(GreatBookProjectStatus.InProgress, book.SelectedEntry.Status);
            Assert.AreEqual(2, book.SelectedEntry.CompletedUnits);
            Assert.IsTrue(book.detailInkImage.enabled, "IN_PROGRESS must display unfinished sepia-ink illustration.");
            Assert.IsTrue(book.detailColorImage.enabled && book.detailColorImage.color.a > 0.1f && book.detailColorImage.color.a < 0.95f,
                "IN_PROGRESS with completed pieces must display progressive watercolor wash over ink.");
            Assert.IsTrue(book.progressRowRoot.activeSelf, "IN_PROGRESS must show visual progress orbs.");
            Assert.IsTrue(book.primaryActionButton.gameObject.activeSelf && book.primaryActionButton.interactable);

            // Also verify locked Mill now shows Bridge as IN_PROGRESS ink (not fully colored!)
            book.SelectProjectById("Moinho", focusSlot: false);
            yield return null;
            Assert.IsTrue(book.prereqInkImage.enabled && book.prereqColorImage.color.a < 0.95f,
                "Prerequisite in progress must show ink/progressive state, not fully colored completed art.");

            // Resume Bridge directly from the book
            book.SelectProjectById("Ponte", focusSlot: false);
            yield return null;
            book.primaryActionButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(book.IsOpen);
            Assert.IsFalse(app.Session.Paused);
            Assert.AreEqual(GameScreen.Trial, app.Session.Screen);
            Assert.AreEqual(bridgeIdx, app.Session.CurrentBuilding);
            Assert.AreEqual(pausedCandidateBeforeBook, app.Session.CandidateIndex, "Resuming from book must preserve exact trial progress.");

            // 4. Complete kingdom via GameSession & verify Completed catalog + Observatory entry from Book!
            app.trials.CancelTrial();
            CompleteRemainingBuildings(app);
            app.ShowVillage();
            yield return null;
            Assert.AreEqual(GameScreen.FinalVillage, app.Session.Screen);

            app.OpenGreatBook();
            yield return null;
            Assert.AreEqual(6, book.EntryCount);
            Assert.IsTrue(book.Entries.All(e => e.Status == GreatBookProjectStatus.Completed), "All 6 projects must appear Completed in FinalVillage.");

            book.SelectProjectById("Observatorio", focusSlot: false);
            yield return null;
            Assert.IsTrue(book.detailColorImage.enabled && book.detailColorImage.color.a >= 0.99f);
            Assert.IsTrue(book.detailCheckmarkBadge.gameObject.activeSelf);
            Assert.IsTrue(book.primaryActionButton.gameObject.activeSelf && book.primaryActionButton.interactable,
                "Completed Observatory must preserve legitimate interaction to enter the Observatory.");

            book.primaryActionButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(book.IsOpen);
            Assert.AreEqual(GameScreen.Observatory, app.Session.Screen, "Opening Observatory from Great Book must enter Observatory screen.");
        }

        private Keyboard AddSyntheticKeyboard()
        {
            if (!inputSettingsChanged)
            {
                origBg = InputSystem.settings.backgroundBehavior;
                origEd = InputSystem.settings.editorInputBehaviorInPlayMode;
                inputSettingsChanged = true;
            }
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            syntheticKeyboard = InputSystem.AddDevice<Keyboard>();
            return syntheticKeyboard;
        }

        private static IEnumerator TapKey(Keyboard kb, Key key)
        {
            InputSystem.QueueStateEvent(kb, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
        }

        private static IEnumerator WaitForVillage(GameApplication app, float timeoutSeconds = 8f)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (app != null && app.Village == null && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return null;
        }

        private static IEnumerator WaitUntilTrialReady(GameApplication app, float timeoutSeconds = 12f)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline && (app.Session.Screen != GameScreen.Trial || app.trials.Busy))
                yield return null;
            Assert.IsFalse(app.trials.Busy, "Trial never became interactive.");
        }

        private static IEnumerator DriveTutorialToVillage(GameApplication app, float timeoutSeconds = 25f)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (app.Session.Screen == GameScreen.Village && !app.Village.Busy)
                    yield break;

                if (app.Session.Screen == GameScreen.Tutorial)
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
                yield return null;
            }
            Assert.Fail("Tutorial did not complete to village within timeout.");
        }

        private static void CompleteRemainingBuildings(GameApplication app)
        {
            if (app.Session.Paused)
                app.Session.Resume();
            int safety = 0;
            while (!app.Session.Complete && safety++ < 200)
            {
                if (app.Session.CurrentBuilding >= 0)
                {
                    app.Session.ApplyCorrectAnswer();
                    continue;
                }
                for (int i = 0; i < app.definition.buildings.Length; i++)
                {
                    if (!app.Session.IsBuilt(i) && app.Session.IsUnlocked(i))
                    {
                        app.Session.StartBuilding(i);
                        break;
                    }
                }
            }
            Assert.IsTrue(app.Session.Complete);
        }
    }
}
