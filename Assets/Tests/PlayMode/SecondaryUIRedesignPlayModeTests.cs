using System;
using System.Collections;
using System.IO;
using System.Linq;
using MeuPequenoReino;
using MeuPequenoReino.Core;
using MeuPequenoReino.Gallery;
using MeuPequenoReino.Telemetry;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MeuPequenoReino.Tests.PlayMode
{
    /// <summary>
    /// Comprehensive automated PlayMode verification for UI-S01 (Settings and Secondary Interface Redesign),
    /// covering Main Menu and Village Settings, independent Music/SFX routing, PlayerPrefs persistence,
    /// Fullscreen and Reduced Motion preferences, unified Confirmation Dialogs (Restart, Return to Menu, Exit),
    /// Construction & Kingdom Completion presentations, keyboard accessibility, golden cursor preservation,
    /// absence of Trial pause/settings controls, and scientific/telemetry safeguards.
    /// </summary>
    public sealed class SecondaryUIRedesignPlayModeTests
    {
        private bool loadedKingdom;
        private Keyboard syntheticKeyboard;
        private InputSettings.BackgroundBehavior origBg;
        private InputSettings.EditorInputBehaviorInPlayMode origEd;
        private bool inputSettingsChanged;
        private string prefScope;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            prefScope = $"MPR_Test_{Guid.NewGuid():N}_";
            GamePreferences.UseTestScope(prefScope);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GamePreferences.ClearActiveScope();
            GamePreferences.UseTestScope(null);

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
            var clean = SceneManager.CreateScene("SecondaryUICleanScene");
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
        public void GamePreferences_PersistAcrossReload_AndRouteIndependentlyToAudioChannels()
        {
            var routerGo = new GameObject("TestAudioRouter");
            try
            {
                var router = routerGo.AddComponent<GameAudioRouter>();
                GamePreferences.SetMusicVolume(2f / GamePreferences.VolumeStepCount);
                GamePreferences.SetMusicMuted(false);
                GamePreferences.SetSfxVolume(1f);
                GamePreferences.SetSfxMuted(true);
                GamePreferences.SetFullscreen(false, applyToScreen: false);
                GamePreferences.SetReducedMotion(true);

                Assert.That(router.MusicChannel, Is.Not.Null);
                Assert.That(router.SfxChannel, Is.Not.Null);
                Assert.That(router.MusicChannel.volume, Is.EqualTo(0.4f).Within(0.01f));
                Assert.That(router.MusicChannel.mute, Is.False);
                Assert.That(router.SfxChannel.volume, Is.EqualTo(0f).Within(0.01f));
                Assert.That(router.SfxChannel.mute, Is.True);

                // Toggle music mute without affecting SFX channel
                GamePreferences.ToggleMusicMuted();
                Assert.That(router.MusicChannel.mute, Is.True);
                Assert.That(GamePreferences.SfxSteps, Is.EqualTo(5));

                // Reload from PlayerPrefs and confirm full persistence
                GamePreferences.Load();
                Assert.That(GamePreferences.MusicSteps, Is.EqualTo(2));
                Assert.That(GamePreferences.MusicMuted, Is.True);
                Assert.That(GamePreferences.SfxSteps, Is.EqualTo(5));
                Assert.That(GamePreferences.SfxMuted, Is.True);
                Assert.That(GamePreferences.Fullscreen, Is.False);
                Assert.That(GamePreferences.ReducedMotion, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(routerGo);
            }
        }

        [UnityTest]
        public IEnumerator MainMenu_SettingsAndExitConfirmation_WorkWithKeyboardFocusAndGoldenCursor()
        {
            GameApplication app = null;
            yield return BootKingdom(a => app = a);

            var ui = app.ui;
            Assert.That(ui.menu.transform.Find("MenuSettingsButton"), Is.Null, "Redundant upper-left gear must be removed from Main Menu.");
            Assert.That(ui.menu.settingsButton, Is.Not.Null, "Main Menu must connect its existing Configurações button.");
            Assert.That(ui.menu.settingsButton.name, Is.EqualTo("Configurações"), "Main Menu settings entry must be the original Configurações button.");
            Assert.That(ui.menu.settingsButton.gameObject.activeInHierarchy, Is.True);
            Assert.That(ui.menu.settingsButton.interactable, Is.True);
            Assert.That(ui.settings, Is.Not.Null);
            Assert.That(ui.confirmation, Is.Not.Null);

            // Keyboard DownArrow from Novo jogo navigates directly to original Configurações button
            EnsureSyntheticKeyboard();
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.menu.startButton.gameObject));
            yield return PressKey(Key.DownArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.menu.settingsButton.gameObject),
                "Down arrow on Main Menu must navigate from Novo jogo to Configurações, skipping disabled Continuar.");

            // 1. Open Settings from Main Menu via original Configurações button
            ui.menu.settingsButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.settings.IsOpen, Is.True, "Settings should open from Main Menu.");
            Assert.That(ui.settings.ShowingReturnToMenu, Is.False, "Return-to-menu row must stay hidden on Main Menu.");
            Assert.That(ui.menu.InputBlocked, Is.True, "Menu navigation must be blocked while Settings is open.");

            // Golden cursor remains owned by MenuView (never dropped to native cursor)
            Assert.That(VillageCursorController.CurrentCursorTexture, Is.Not.Null, "Golden cursor must remain active when Settings opens from Menu.");

            // 2. Adjust Music, SFX, two-state Display Mode arrows, and Reduced Motion
            int startMusic = GamePreferences.MusicSteps;
            ui.settings.musicMinusButton.onClick.Invoke();
            Assert.That(GamePreferences.MusicSteps, Is.EqualTo(Mathf.Max(0, startMusic - 1)));
            foreach (var button in new[] { ui.settings.musicMuteButton, ui.settings.sfxMuteButton })
            {
                Assert.That(button.GetComponent<UnityEngine.UI.Image>().color.a, Is.Zero);
                Assert.That(button.GetComponent<UnityEngine.UI.Image>().raycastTarget, Is.True);
            }
            Assert.That(ui.settings.musicMuteButton.targetGraphic, Is.SameAs(ui.settings.musicIconImage));
            Assert.That(ui.settings.sfxMuteButton.targetGraphic, Is.SameAs(ui.settings.sfxIconImage));
            ui.settings.musicMuteButton.onClick.Invoke();
            Assert.That(GamePreferences.MusicMuted, Is.True);
            Assert.That(ui.settings.musicIconImage.sprite, Is.SameAs(ui.settings.catalog.musicMutedSprite));
            Assert.That(ui.settings.musicIconImage.sprite, Is.Not.SameAs(ui.settings.catalog.musicOnSprite));
            Assert.That(ui.settings.musicMutedCrossOverlay.gameObject.activeSelf, Is.False,
                "The dedicated muted icon must remain readable without a second cross overlay.");

            ui.settings.sfxMinusButton.onClick.Invoke();
            Assert.That(GamePreferences.SfxMuted, Is.False, "Muting Music must not mute SFX.");
            Assert.That(app.AudioRouter.MusicChannel.mute, Is.True);
            Assert.That(app.AudioRouter.SfxChannel.mute, Is.False);

            // Two-state horizontal arrow Display Mode selector (no checkbox/checkmark)
            Assert.That(ui.settings.displayModePrevButton, Is.Not.Null);
            Assert.That(ui.settings.displayModeNextButton, Is.Not.Null);
            bool startFull = GamePreferences.Fullscreen;
            ui.settings.displayModeNextButton.onClick.Invoke();
            Assert.That(GamePreferences.Fullscreen, Is.EqualTo(!startFull), "Right arrow must switch display mode.");
            Assert.That(ui.settings.displayModeLabel.text, Is.EqualTo(!startFull ? "Tela cheia" : "Janela"));
            ui.settings.displayModePrevButton.onClick.Invoke();
            Assert.That(GamePreferences.Fullscreen, Is.EqualTo(startFull), "Left arrow must switch display mode back.");
            Assert.That(ui.settings.displayModeLabel.text, Is.EqualTo(startFull ? "Tela cheia" : "Janela"));

            // Verify vertical + horizontal keyboard navigation across Display Mode arrows without conflict
            EventSystem.current.SetSelectedGameObject(ui.settings.sfxMuteButton.gameObject);
            yield return null;
            yield return PressKey(Key.DownArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.settings.displayModePrevButton.gameObject),
                "Down arrow from SFX row must land cleanly on Display Mode left arrow.");
            yield return PressKey(Key.RightArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.settings.displayModeNextButton.gameObject),
                "Right arrow must move from Display Mode left arrow to right arrow.");
            yield return PressKey(Key.Enter);
            Assert.That(GamePreferences.Fullscreen, Is.EqualTo(!startFull), "Enter on Display Mode arrow must toggle display mode.");
            yield return PressKey(Key.DownArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.settings.reducedMotionButton.gameObject),
                "Down arrow from Display Mode row must move cleanly to Reduced Motion row.");

            // Confirm persistence after reload
            GamePreferences.Load();
            Assert.That(GamePreferences.Fullscreen, Is.EqualTo(!startFull));

            ui.settings.reducedMotionButton.onClick.Invoke();
            Assert.That(GamePreferences.ReducedMotion, Is.True);
            Assert.That(ui.settings.reducedMotionLabel.text, Does.Contain("Sim"));

            // 3. Close Settings with Escape and confirm focus restores to original Configurações button
            yield return PressKey(Key.Escape);
            Assert.That(ui.settings.IsOpen, Is.False, "Escape must close Settings.");
            Assert.That(ui.menu.InputBlocked, Is.False);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.menu.settingsButton.gameObject),
                "Closing Settings from Menu must restore focus to original Configurações button.");

            // 4. Exit Confirmation from Main Menu: Cancel on LEFT, Confirm on RIGHT, safe initial focus on Cancel
            ui.menu.quitButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.confirmation.IsOpen, Is.True, "Quit button must open unified Exit confirmation dialog.");
            Assert.That(ui.confirmation.cancelButton.transform.position.x, Is.LessThan(ui.confirmation.confirmButton.transform.position.x),
                "Red X Cancel button must be positioned on the left of Green Checkmark Confirm button.");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.confirmation.cancelButton.gameObject),
                "Safe default keyboard focus must start strictly on Cancel.");

            // Navigate right to Confirm then back left to Cancel
            yield return PressKey(Key.RightArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.confirmation.confirmButton.gameObject));
            yield return PressKey(Key.LeftArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.confirmation.cancelButton.gameObject));

            // Cancel with Escape -> stays on Main Menu and restores focus to Quit
            yield return PressKey(Key.Escape);
            Assert.That(ui.confirmation.IsOpen, Is.False);
            Assert.That(ui.menu.gameObject.activeInHierarchy, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.menu.quitButton.gameObject));
            Assert.That(app.Session.CompletedBuildings, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator Village_SettingsReturnToMenu_ReducedMotion_AndTrialHasNoPauseControls()
        {
            GameApplication app = null;
            yield return BootKingdom(a => app = a);
            yield return CompleteTutorialToVillage(app);

            var ui = app.ui;
            Assert.That(app.Session.Screen, Is.EqualTo(GameScreen.Village));
            Assert.That(ui.village.settingsButton.interactable, Is.True, "Village HUD Settings gear must be enabled.");

            // 1. Open Settings from Village -> Return-to-Menu row visible & camera drag blocked
            ui.village.settingsButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.settings.IsOpen, Is.True);
            Assert.That(ui.settings.ShowingReturnToMenu, Is.True, "Settings opened from Village must show Return-to-Menu action.");
            Assert.That(app.Village.cameraDrag.InputBlocked, Is.True, "Village camera drag must be blocked while Settings is open.");
            Assert.That(ui.village.greatBookButton.interactable, Is.False);

            // 2. Click Return to Menu -> opens confirmation dialog -> Cancel returns cleanly to Settings with session preserved
            ui.settings.returnToMenuButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.confirmation.IsOpen, Is.True);
            Assert.That(ui.settings.IsInputSuspended, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.confirmation.cancelButton.gameObject),
                "Return-to-Menu confirmation must focus Cancel safely.");

            ui.confirmation.cancelButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.confirmation.IsOpen, Is.False);
            Assert.That(ui.settings.IsOpen, Is.True);
            Assert.That(ui.settings.IsInputSuspended, Is.False);
            Assert.That(app.Session.Screen, Is.EqualTo(GameScreen.Village), "Canceling Return-to-Menu must preserve active session.");
            Assert.That(app.Session.InitialTutorialHouseBuilt, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.settings.returnToMenuButton.gameObject));

            // 3. Enable Reduced Motion and verify village ambient patrols freeze while session stays intact
            GamePreferences.SetReducedMotion(true);
            ui.settings.closeButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.settings.IsOpen, Is.False);
            Assert.That(app.Village.cameraDrag.InputBlocked, Is.False);

            var activePatrol = app.Village.Composition.Patrols.FirstOrDefault(p => p.actor != null && p.actor.gameObject.activeInHierarchy);
            Assert.That(activePatrol, Is.Not.Null);
            yield return null;
            Vector3 patrolPosBefore = activePatrol.actor.transform.position;
            yield return new WaitForSecondsRealtime(0.20f);
            Vector3 patrolPosAfter = activePatrol.actor.transform.position;
            Assert.That(Vector3.Distance(patrolPosBefore, patrolPosAfter), Is.LessThan(0.001f),
                "Reduced environmental motion must pause decorative village patrol movement.");

            // 4. Start a real measured trial and verify NO pause button or settings control exists on TrialView
            double totalPointsBefore = app.Session.TotalPoints;
            app.StartBuilding(1); // Museu (prerequisite-free)
            yield return WaitUntil(() => app.Session.Screen == GameScreen.Trial && !app.trials.Busy, 5f);

            Assert.That(ui.settings.IsOpen, Is.False);
            Assert.That(ui.confirmation.IsOpen, Is.False);
            var trialButtons = ui.trial.GetComponentsInChildren<Button>(true);
            Assert.That(trialButtons.Any(b => b.name.IndexOf("Settings", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                              b.name.IndexOf("Pause", StringComparison.OrdinalIgnoreCase) >= 0),
                Is.False, "Measured trial screen must NEVER contain a Settings or Pause button.");
            Assert.That(app.Session.TotalPoints, Is.EqualTo(totalPointsBefore),
                "Settings interactions must never award points or alter trial state.");

            // Check Reduced Motion stops decorative cloud drift in TrialEnvironmentController without breaking sky
            var env = ui.trial.environment;
            if (env != null && env.clouds != null && env.clouds.Length > 0 && env.clouds[0].rect != null)
            {
                Vector2 cloudBefore = env.PrimaryCloudPosition;
                yield return new WaitForSecondsRealtime(0.15f);
                Assert.That(Vector2.Distance(cloudBefore, env.PrimaryCloudPosition), Is.LessThan(0.01f),
                    "Reduced motion must suppress decorative cloud drift during trial.");
            }

            // 5. Return to Village from paused trial, open Settings -> Return to Menu -> Confirm -> clean session reset + telemetry end
            ui.trial.visitButton.onClick.Invoke();
            yield return WaitUntil(() => app.Session.Screen == GameScreen.Village && app.Session.Paused, 3f);

            ui.village.settingsButton.onClick.Invoke();
            yield return null;
            ui.settings.returnToMenuButton.onClick.Invoke();
            yield return null;
            ui.confirmation.confirmButton.onClick.Invoke();
            yield return null;

            Assert.That(app.Session.Screen, Is.EqualTo(GameScreen.Menu), "Confirming Return-to-Menu must return cleanly to Main Menu.");
            Assert.That(ui.menu.gameObject.activeInHierarchy, Is.True);
            Assert.That(app.Session.Paused, Is.False);
            Assert.That(app.Session.InitialTutorialHouseBuilt, Is.False);
            Assert.That(ui.settings.IsOpen, Is.False);
            Assert.That(ui.confirmation.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator ConstructionAndKingdomCompletion_PresentCalmCelebration_AndSafeRestartConfirmation()
        {
            GameApplication app = null;
            yield return BootKingdom(a => app = a);
            yield return CompleteTutorialToVillage(app);

            app.Village.revealDurationScale = 0.05f;
            var ui = app.ui;

            // Complete all 5 buildings in valid prerequisite order (1, 0, 3, 4, 2)
            int[] order = { 1, 0, 3, 4, 2 };
            foreach (int bIdx in order)
            {
                app.StartBuilding(bIdx);
                yield return WaitUntil(() => app.Session.Screen == GameScreen.Trial && !app.trials.Busy, 5f);

                for (int t = 0; t < 10; t++)
                {
                    yield return WaitUntil(() => !app.trials.Busy && app.Session.Screen == GameScreen.Trial, 5f);
                    var trial = app.SessionResolvedTrials[app.Session.CurrentBuilding][app.Session.CandidateIndex];
                    if (trial.StructuralMatch)
                        ui.trial.servesButton.onClick.Invoke();
                    else
                        ui.trial.rejectsButton.onClick.Invoke();
                    yield return null;
                }

                yield return WaitUntil(() =>
                    (app.Session.Screen == GameScreen.Village || app.Session.Screen == GameScreen.FinalVillage) &&
                    !app.Village.Busy, 8f);
            }

            // Kingdom Completion verification
            Assert.That(app.Session.Complete, Is.True);
            Assert.That(app.Session.Screen, Is.EqualTo(GameScreen.FinalVillage));
            Assert.That(ui.village.completionBanner, Is.Not.Null);
            Assert.That(ui.village.completionBanner.IsVisible, Is.True, "Kingdom completion banner must appear upon completing all constructions.");

            // Verify zero scores, grades, rankings, or reaction times in completion banner text
            string allBannerText = string.Join(" ", ui.village.completionBanner.GetComponentsInChildren<Text>(true).Select(t => t.text));
            Assert.That(allBannerText, Does.Contain("Reino Completo"));
            Assert.That(allBannerText, Does.Not.Match(@"\d+"), "Kingdom completion banner must not display numeric scores, timings, or rankings.");

            // Dismiss banner -> player continues exploring freely without forced restart
            ui.village.completionBanner.continueExploringButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.village.completionBanner.IsVisible, Is.False);
            Assert.That(app.Session.Complete, Is.True);
            Assert.That(app.Session.Screen, Is.EqualTo(GameScreen.FinalVillage));

            // Restart button opens unified confirmation dialog; Cancel preserves kingdom; Confirm resets cleanly
            Assert.That(ui.village.restartButton.gameObject.activeInHierarchy, Is.True);
            ui.village.restartButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.confirmation.IsOpen, Is.True);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(ui.confirmation.cancelButton.gameObject));

            ui.confirmation.cancelButton.onClick.Invoke();
            yield return null;
            Assert.That(ui.confirmation.IsOpen, Is.False);
            Assert.That(app.Session.Complete, Is.True, "Canceling restart must preserve the completed kingdom.");
            Assert.That(app.Village.cameraDrag.InputBlocked, Is.False);

            ui.village.restartButton.onClick.Invoke();
            yield return null;
            ui.confirmation.confirmButton.onClick.Invoke();
            yield return null;
            Assert.That(app.Session.Complete, Is.False);
            Assert.That(app.Session.Screen, Is.EqualTo(GameScreen.Menu));
            Assert.That(ui.menu.gameObject.activeInHierarchy, Is.True);
        }

        private IEnumerator BootKingdom(Action<GameApplication> onReady)
        {
            loadedKingdom = true;
            yield return SceneManager.LoadSceneAsync("Kingdom", LoadSceneMode.Single);
            yield return WaitUntil(() =>
            {
                var a = Object.FindFirstObjectByType<GameApplication>();
                return a != null && a.Village != null && a.ui != null && a.ui.menu.startButton.interactable;
            }, 15f);

            var app = Object.FindFirstObjectByType<GameApplication>();
            Assert.That(app, Is.Not.Null);
            // Isolate automated UI/flow tests from OS window focus changes while keeping production safeguards intact.
            app.tutorial.ReadFocused = () => true;
            var screenSize = new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            app.trials.ReadTiming = () => new TrialController.TimingSample(
                Time.realtimeSinceStartupAsDouble,
                Math.Min(Time.unscaledDeltaTime, 0.05f),
                true,
                screenSize);
            if (app.ui.menu != null)
                app.ui.menu.ReadFocused = () => true;
            if (app.ui.village != null && app.ui.village.cursorController != null)
                app.ui.village.cursorController.ReadFocused = () => true;
            if (app.ui.trial != null && app.ui.trial.environment != null)
                app.ui.trial.environment.ReadFocused = () => true;
            if (app.Village != null && app.Village.Lighting != null)
                app.Village.Lighting.ReadFocused = () => true;
            app.Village.revealDurationScale = 0.05f;
            onReady(app);
        }

        private IEnumerator CompleteTutorialToVillage(GameApplication app)
        {
            var ui = app.ui;
            ui.menu.startButton.onClick.Invoke();
            yield return null;
            app.tutorial.ApplyFastDurationsForTest(0.02f);

            float deadline = Time.realtimeSinceStartup + 20f;
            while (app.Session.Screen != GameScreen.Village || app.Village.Busy)
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail($"Timed out completing tutorial to village (Screen={app.Session.Screen}, Stage={app.tutorial.CurrentStage}).");

                if (app.tutorial.CurrentStage == TutorialController.Stage.NarrativeIntro &&
                    ui.tutorialFirst.narrativeIntro != null && ui.tutorialFirst.narrativeIntro.advanceButton.IsInteractable())
                {
                    ui.tutorialFirst.narrativeIntro.advanceButton.onClick.Invoke();
                }
                else if (ui.tutorialFirst.gameObject.activeInHierarchy && app.tutorial.AdvanceUnlocked && ui.tutorialFirst.nextButton.IsInteractable())
                {
                    ui.tutorialFirst.nextButton.onClick.Invoke();
                }
                else if (ui.tutorialSecond.gameObject.activeInHierarchy)
                {
                    if (app.tutorial.CurrentStage == TutorialController.Stage.GuidedCompatible &&
                        app.tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse &&
                        ui.tutorialSecond.servesButton.IsInteractable())
                    {
                        ui.tutorialSecond.servesButton.onClick.Invoke();
                    }
                    else if (app.tutorial.CurrentStage == TutorialController.Stage.GuidedIncompatible &&
                        app.tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse &&
                        ui.tutorialSecond.rejectsButton.IsInteractable())
                    {
                        ui.tutorialSecond.rejectsButton.onClick.Invoke();
                    }
                    else if (app.tutorial.CurrentStage == TutorialController.Stage.IndependentPractice &&
                        ui.tutorialSecond.servesButton.IsInteractable() && ui.tutorialSecond.rejectsButton.IsInteractable())
                    {
                        if (app.tutorial.IndependentPracticeExpectedServes)
                            ui.tutorialSecond.servesButton.onClick.Invoke();
                        else
                            ui.tutorialSecond.rejectsButton.onClick.Invoke();
                    }
                }
                yield return null;
            }
        }

        private void EnsureSyntheticKeyboard()
        {
            if (!inputSettingsChanged)
            {
                origBg = InputSystem.settings.backgroundBehavior;
                origEd = InputSystem.settings.editorInputBehaviorInPlayMode;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                inputSettingsChanged = true;
            }
            if (syntheticKeyboard == null)
                syntheticKeyboard = InputSystem.AddDevice<Keyboard>("SecondaryUITestKeyboard");
        }

        private IEnumerator PressKey(Key key)
        {
            InputSystem.QueueStateEvent(syntheticKeyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(syntheticKeyboard, new KeyboardState());
            yield return null;
        }

        private static IEnumerator WaitUntil(Func<bool> predicate, float timeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!predicate())
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail($"WaitUntil timed out after {timeoutSeconds:0.0}s.");
                yield return null;
            }
        }
    }
}
