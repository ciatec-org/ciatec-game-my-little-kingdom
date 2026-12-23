using System;
using System.Collections;
using System.Collections.Generic;
using MeuPequenoReino.Core;
using MeuPequenoReino.Gallery;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MeuPequenoReino.Tests
{
    public sealed class TrialRefinement2PlayModeTests
    {
        GameObject root;
        Keyboard syntheticKeyboard;
        InputSettings.BackgroundBehavior originalBg;
        InputSettings.EditorInputBehaviorInPlayMode originalEd;
        bool inputSettingsChanged;

        [TearDown]
        public void TearDown()
        {
            if (syntheticKeyboard != null)
            {
                InputSystem.RemoveDevice(syntheticKeyboard);
                syntheticKeyboard = null;
            }
            if (inputSettingsChanged)
            {
                InputSystem.settings.backgroundBehavior = originalBg;
                InputSystem.settings.editorInputBehaviorInPlayMode = originalEd;
                inputSettingsChanged = false;
            }
            if (root != null)
                Object.Destroy(root);
        }

        Keyboard AddSyntheticKeyboard()
        {
            var settings = InputSystem.settings;
            if (!inputSettingsChanged)
            {
                originalBg = settings.backgroundBehavior;
                originalEd = settings.editorInputBehaviorInPlayMode;
                inputSettingsChanged = true;
            }
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            syntheticKeyboard = InputSystem.AddDevice<Keyboard>();
            return syntheticKeyboard;
        }

        static IEnumerator TapKey(Keyboard kb, Key key)
        {
            InputSystem.QueueStateEvent(kb, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return null;
        }

        [UnityTest]
        public IEnumerator PhysicalKeyboardNavigationAndEnterSpaceSubmitWorkEndToEnd()
        {
            var kb = AddSyntheticKeyboard();
            root = new GameObject("KeyboardE2ETest", typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.transform.SetParent(root.transform, false);

            var trialGo = new GameObject("Trial", typeof(RectTransform));
            trialGo.transform.SetParent(root.transform, false);
            var view = trialGo.AddComponent<TrialView>();
            view.rejectsButton = CreateAccButton(trialGo.transform, "NaoServeButton");
            view.servesButton = CreateAccButton(trialGo.transform, "ServeButton");
            view.visitButton = CreateAccButton(trialGo.transform, "VoltarParaVilaButton");

            int rejectsClicks = 0, servesClicks = 0, visitClicks = 0;
            view.rejectsButton.onClick.AddListener(() => rejectsClicks++);
            view.servesButton.onClick.AddListener(() => servesClicks++);
            view.visitButton.onClick.AddListener(() => visitClicks++);

            root.SetActive(true);
            yield return null;

            // Village return disabled (initial construction lock) -> neutral focus, Up must NOT focus visitButton!
            view.SetVillageReturnAllowed(false);
            view.SetInteraction(true);
            yield return null;

            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(view.gameObject), "Initial focus is neutral.");
            Assert.That(view.visitButton.gameObject.activeSelf, Is.False);

            // Up arrow blocked while village return is locked
            yield return TapKey(kb, Key.UpArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.Not.EqualTo(view.visitButton.gameObject));

            // Left arrow selects LEFT red X button (rejectsButton)
            yield return TapKey(kb, Key.LeftArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(view.rejectsButton.gameObject));
            Assert.That(((AccessibleButton)view.rejectsButton).IsKeyboardFocused, Is.True);

            // Space confirms selected red X button exactly once
            yield return TapKey(kb, Key.Space);
            Assert.That(rejectsClicks, Is.EqualTo(1));
            Assert.That(servesClicks, Is.Zero);

            // Right arrow selects RIGHT green checkmark button (servesButton)
            yield return TapKey(kb, Key.RightArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(view.servesButton.gameObject));
            Assert.That(((AccessibleButton)view.servesButton).IsKeyboardFocused, Is.True);

            // Enter confirms selected green checkmark button exactly once
            yield return TapKey(kb, Key.Enter);
            Assert.That(servesClicks, Is.EqualTo(1));

            // Even if focus becomes null (e.g., background mouse click), LeftArrow recovers cleanly onto red X!
            EventSystem.current.SetSelectedGameObject(null);
            yield return null;
            yield return TapKey(kb, Key.LeftArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(view.rejectsButton.gameObject));

            // Unlock village return (post-initial construction) -> Up arrow selects Castle button!
            view.SetVillageReturnAllowed(true);
            view.SetInteraction(true);
            yield return null;
            yield return TapKey(kb, Key.UpArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(view.visitButton.gameObject));
            yield return TapKey(kb, Key.Enter);
            Assert.That(visitClicks, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TrueFifoQueuePreservesExactVillagerIdentitiesAcrossFiveAdvances()
        {
            root = new GameObject("TrueFifoQueueTest", typeof(RectTransform), typeof(Canvas));
            var queueGo = new GameObject("Queue", typeof(RectTransform));
            queueGo.transform.SetParent(root.transform, false);
            var queue = queueGo.AddComponent<TrialVillagerQueueView>();
            queue.advanceDuration = 0.05f;
            queue.slots = new TrialVillagerQueueView.QueueSlot[3];
            for (int i = 0; i < 3; i++)
            {
                var sr = new GameObject($"Slot_{i}", typeof(RectTransform));
                sr.transform.SetParent(queueGo.transform, false);
                queue.slots[i] = new TrialVillagerQueueView.QueueSlot
                {
                    root = (RectTransform)sr.transform,
                    restAnchoredPosition = new Vector2(-132f - i * 54f, 102f + i * 12f),
                    restScale = 0.86f - i * 0.09f
                };
            }

            var portraitGo = new GameObject("Portrait", typeof(RectTransform));
            portraitGo.transform.SetParent(root.transform, false);
            var portrait = portraitGo.AddComponent<CharacterPortrait>();
            portrait.useWorkshopWalkPath = true;
            portrait.figure = (RectTransform)portraitGo.transform;
            portrait.layers = Array.Empty<Image>();

            queue.ResetForNewSession(419);
            portrait.PresentAppearance(queue.ActiveIdentity, false, Color.white);
            int childCountBefore = queueGo.transform.childCount;

            // Non-completion events (wrong answer / pause / interruption) must NEVER modify active or waiting identities!
            var snapActive = queue.ActiveIdentity;
            var snapW0 = queue.GetWaitingIdentity(0);
            var snapW1 = queue.GetWaitingIdentity(1);
            var snapW2 = queue.GetWaitingIdentity(2);
            queue.EnsurePopulated();
            Assert.That(queue.ActiveIdentity, Is.EqualTo(snapActive));
            Assert.That(queue.GetWaitingIdentity(0), Is.EqualTo(snapW0));
            Assert.That(queue.GetWaitingIdentity(1), Is.EqualTo(snapW1));
            Assert.That(queue.GetWaitingIdentity(2), Is.EqualTo(snapW2));

            // Perform 5 consecutive true FIFO advances and verify 100% identity continuity with zero duplicates!
            for (int step = 0; step < 5; step++)
            {
                var prevActive = queue.ActiveIdentity;
                var prevW0 = queue.GetWaitingIdentity(0);
                var prevW1 = queue.GetWaitingIdentity(1);
                var prevW2 = queue.GetWaitingIdentity(2);

                queue.MarkActiveDeparting();
                // Waiting villagers must remain unchanged while active villager departs!
                Assert.That(queue.GetWaitingIdentity(0), Is.EqualTo(prevW0));
                Assert.That(queue.GetWaitingIdentity(1), Is.EqualTo(prevW1));
                Assert.That(queue.GetWaitingIdentity(2), Is.EqualTo(prevW2));

                var promoted = queue.ConsumePendingPromotionAndAnimate();
                portrait.PresentAppearance(promoted, true, queue.FrontWaitingTint);

                Assert.That(promoted, Is.EqualTo(prevW0), $"Step {step}: waiting[0] MUST become the next active villager.");
                Assert.That(portrait.CurrentAppearance, Is.EqualTo(prevW0), $"Step {step}: portrait MUST carry exact descriptor.");
                Assert.That(queue.GetWaitingIdentity(0), Is.EqualTo(prevW1), $"Step {step}: waiting[1] shifts to waiting[0].");
                Assert.That(queue.GetWaitingIdentity(1), Is.EqualTo(prevW2), $"Step {step}: waiting[2] shifts to waiting[1].");
                var entered = queue.GetWaitingIdentity(2);
                Assert.That(entered.IdentityId, Is.GreaterThan(prevW2.IdentityId), $"Step {step}: brand-new identity enters ONLY at tail.");

                var uniqueIds = new HashSet<int> { promoted.IdentityId, queue.GetWaitingIdentity(0).IdentityId, queue.GetWaitingIdentity(1).IdentityId, entered.IdentityId };
                Assert.That(uniqueIds.Count, Is.EqualTo(4), $"Step {step}: no duplicated identities in pool.");
                Assert.That(prevActive.IdentityId, Is.Not.EqualTo(promoted.IdentityId));
                Assert.That(queue.VisibleWaitingCount, Is.EqualTo(3));
                Assert.That(queueGo.transform.childCount, Is.EqualTo(childCountBefore), "Pool remains bounded.");

                queue.SetFrozen(true);
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator PausableEnvironmentalClockFreezesDuringLongSimulatedTrialAndResumesWithoutCatchup()
        {
            root = new GameObject("PausableClockTest", typeof(RectTransform), typeof(Canvas));
            var lightingGo = new GameObject("Lighting");
            lightingGo.transform.SetParent(root.transform, false);
            var lighting = lightingGo.AddComponent<GalleryLightingCycle>();
            lighting.ReadFocused = () => true;
            lighting.ResetGameplayClock();
            lighting.StartGameplayClock(0d);

            var envGo = new GameObject("Env", typeof(RectTransform));
            envGo.transform.SetParent(root.transform, false);
            var env = envGo.AddComponent<TrialEnvironmentController>();
            env.ReadFocused = () => true;
            env.skyBackdrop = new GameObject("Sky", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            env.skyBackdrop.transform.SetParent(envGo.transform, false);
            env.sunImage = new GameObject("Sun", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            env.sunImage.transform.SetParent(envGo.transform, false);
            env.sunTransform = env.sunImage.rectTransform;
            env.moonImage = new GameObject("Moon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            env.moonImage.transform.SetParent(envGo.transform, false);
            env.moonTransform = env.moonImage.rectTransform;
            env.shootingStarImage = new GameObject("Shoot", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            env.shootingStarImage.transform.SetParent(envGo.transform, false);
            env.shootingStarTransform = env.shootingStarImage.rectTransform;

            env.Bind(lighting, null);
            env.SetExternalFreeze(true);
            Assert.That(lighting.IsGameplayClockRunning, Is.False);
            double elapsedBefore = lighting.GameplayElapsedSeconds;
            float phaseBefore = env.DisplayedCyclePosition;
            Vector2 sunBefore = env.CurrentSunPosition;

            // Simulate a LONG 120-second active trial observation period while clock is frozen:
            // environmental time MUST advance by 0.000 s and perform ZERO catch-up when unfrozen!
            lighting.SimulateElapsedTimeForTest(120d, forcePermitted: false);
            yield return null;
            Assert.That(lighting.GameplayElapsedSeconds, Is.EqualTo(elapsedBefore));
            Assert.That(env.DisplayedCyclePosition, Is.EqualTo(phaseBefore));
            Assert.That(env.CurrentSunPosition, Is.EqualTo(sunBefore));

            // Resume clock (e.g. village or villager transition) -> resumes smoothly from exact paused phase, NO jump!
            env.SetExternalFreeze(false);
            Assert.That(lighting.IsGameplayClockRunning, Is.True);
            yield return null;
            Assert.That(Mathf.Abs(env.DisplayedCyclePosition - phaseBefore), Is.LessThan(0.01f), "Zero catch-up jump after long frozen trial.");

            // Advance 480 s while permitted (crossing midnight 0.25 -> 1.05 -> 0.05 cleanly!)
            lighting.SimulateElapsedTimeForTest(480d, forcePermitted: false);
            env.SyncImmediateToAuthoritative();
            Assert.That(env.DisplayedCyclePosition, Is.InRange(0.04f, 0.07f), "Smooth midnight wraparound across 600s cycle.");
        }

        [Test]
        public void NonVerbalVisualFeedbackShowsCheckmarkOnCorrectAndAmberRetryOnError()
        {
            root = new GameObject("FeedbackTest", typeof(RectTransform), typeof(Canvas));
            var view = root.AddComponent<TrialView>();
            var banner = new GameObject("Banner", typeof(RectTransform));
            banner.transform.SetParent(root.transform, false);
            view.feedbackBannerRoot = banner;
            var fbIcon = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            fbIcon.transform.SetParent(root.transform, false);
            view.responseFeedbackIcon = fbIcon;
            view.correctFeedbackSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            view.retryFeedbackSprite = Sprite.Create(Texture2D.blackTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);

            // Correct response (both SERVE and NAO_SERVE) -> green checkmark, zero textual banner
            view.SetResponseFeedback(true, "diag");
            Assert.That(banner.activeSelf, Is.False);
            Assert.That(view.IsResponseFeedbackIconVisible, Is.True);
            Assert.That(view.CurrentResponseFeedbackSprite, Is.SameAs(view.correctFeedbackSprite));

            // Incorrect response -> calm neutral amber retry arrow, zero textual banner
            view.SetResponseFeedback(false, "Vamos observar mais uma vez.");
            Assert.That(banner.activeSelf, Is.False);
            Assert.That(view.IsResponseFeedbackIconVisible, Is.True);
            Assert.That(view.CurrentResponseFeedbackSprite, Is.SameAs(view.retryFeedbackSprite));

            // Cleared when returning to active trial
            view.SetResponseFeedback(null, string.Empty);
            Assert.That(view.IsResponseFeedbackIconVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator NarrativeIntroFourCardsAndContinuousInEngineWorkshopStage5()
        {
            var kb = AddSyntheticKeyboard();
            root = new GameObject("IntroCardsTest", typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.transform.SetParent(root.transform, false);

            var ui = CreateMinimalUI(root.transform, out var experimentalModel);

            // Wire real StimuliRow + Portrait + FIFO VillagerQueue on tutorialFirst & tutorialSecond
            var stimRow = new GameObject("StimuliRow", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            stimRow.SetParent(ui.tutorialFirst.transform, false);
            stimRow.anchorMin = stimRow.anchorMax = new Vector2(0.5f, 0.64f);
            stimRow.sizeDelta = new Vector2(908f, 434f);
            ui.tutorialFirst.stimuliRowRect = stimRow;
            ui.tutorialFirst.stimuliRowCanvasGroup = stimRow.GetComponent<CanvasGroup>();

            var lib = ScriptableObject.CreateInstance<PortraitLibrary>();
            var sp = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            lib.rows = new PortraitFrames[49];
            for (int r = 0; r < 49; r++)
                lib.rows[r] = new PortraitFrames { frames = new[] { sp, sp, sp, sp, sp, sp, sp } };

            ui.tutorialFirst.villagerQueue = CreateTestQueue(ui.tutorialFirst.transform, lib);
            ui.tutorialFirst.portrait = CreateTestPortrait(ui.tutorialFirst.transform, lib);
            ui.tutorialSecond.villagerQueue = CreateTestQueue(ui.tutorialSecond.transform, lib);
            ui.tutorialSecond.portrait = CreateTestPortrait(ui.tutorialSecond.transform, lib);

            var introGo = new GameObject("Intro", typeof(RectTransform), typeof(NarrativeIntroView));
            introGo.transform.SetParent(ui.tutorialFirst.transform, false);
            var intro = introGo.GetComponent<NarrativeIntroView>();
            intro.illustrationImage = new GameObject("Art", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            intro.illustrationImage.transform.SetParent(introGo.transform, false);
            intro.illustrationRect = intro.illustrationImage.rectTransform;
            intro.advanceButton = CreateAccButton(introGo.transform, "IntroAdvance");
            intro.cardSprites = new[] { sp, sp, sp, sp }; // Exactly 4 preserved illustrated cards!

            // Dedicated isolated tutorial-only 4-cube L-model (separate from experimentalModel!)
            var l4Model = ScriptableObject.CreateInstance<TrialModel>();
            l4Model.modelId = -1;
            l4Model.cells = new[]
            {
                new Vector3Int(0, 0, 0),
                new Vector3Int(1, 0, 0),
                new Vector3Int(2, 0, 0),
                new Vector3Int(2, 1, 0)
            };
            l4Model.framingRadius = 2.1f;
            l4Model.referenceMesh = new Mesh();
            l4Model.mirroredMesh = new Mesh();
            intro.narrativeL4Model = l4Model;

            intro.thoughtBubbleModelRoot = new GameObject("BubbleRoot", typeof(RectTransform));
            intro.thoughtBubbleModelRoot.transform.SetParent(introGo.transform, false);
            intro.thoughtBubbleModelRect = intro.thoughtBubbleModelRoot.GetComponent<RectTransform>();
            intro.thoughtBubbleModel = CreateModelPres(intro.thoughtBubbleModelRoot.transform, "BubbleModel");
            intro.card4MatchCheckmark = new GameObject("Card4Check", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            intro.card4MatchCheckmark.transform.SetParent(introGo.transform, false);
            intro.card4MatchCheckmark.sprite = sp;
            ui.tutorialFirst.narrativeIntro = intro;

            var tutorial = root.AddComponent<TutorialController>();
            tutorial.ReadFocused = () => true;
            tutorial.ApplyFastDurationsForTest(0.03f);
            intro.card4RecognitionHoldSeconds = 0.14f;
            intro.card4RotateSeconds = 0.16f;
            intro.card4AlignedHoldSeconds = 0.35f;
            intro.card4LoopPauseSeconds = 0.08f;
            tutorial.workshopIntroEstablishSeconds = 0.06f;
            tutorial.workshopIntroQueueEnterSeconds = 0.14f;
            tutorial.workshopIntroApproachSeconds = 0.16f;
            tutorial.workshopIntroStimuliFadeSeconds = 0.08f;
            root.SetActive(true);
            yield return null;

            tutorial.Initialize(ui, experimentalModel, () => { });
            tutorial.Play();
            yield return null;

            Assert.That(tutorial.CurrentStage, Is.EqualTo(TutorialController.Stage.NarrativeIntro));
            Assert.That(intro.CardCount, Is.EqualTo(4), "Introduction must have exactly 4 illustrated cards before Stage 5 in-engine.");
            Assert.That(tutorial.CurrentIntroCardIndex, Is.EqualTo(0));
            Assert.That(ui.tutorialFirst.StimuliRevealAlpha, Is.EqualTo(0f), "Stimuli must be hidden underneath intro.");

            // Must NOT auto-skip after waiting
            yield return new WaitForSecondsRealtime(0.20f);
            Assert.That(tutorial.CurrentIntroCardIndex, Is.EqualTo(0), "Intro cards must be child-paced and never auto-skip.");

            // Advance Cards 0 -> 1 -> 2 -> 3 (Card 4: mental rotation of exact isolated L4 model)
            yield return TapKey(kb, Key.Enter);
            Assert.That(tutorial.CurrentIntroCardIndex, Is.EqualTo(1));
            yield return TapKey(kb, Key.Space);
            Assert.That(tutorial.CurrentIntroCardIndex, Is.EqualTo(2));
            Assert.That(intro.illustrationRect.localScale, Is.EqualTo(Vector3.one), "Card 3 physical pieces stay stationary.");

            yield return TapKey(kb, Key.Enter);
            Assert.That(tutorial.CurrentIntroCardIndex, Is.EqualTo(3), "Card 4 active.");
            Assert.That(intro.IsThoughtBubbleAnimating, Is.True);
            Assert.That(intro.ActiveBubbleModel, Is.EqualTo(l4Model), "Card 4 must use the isolated tutorial-only L4 model.");
            Assert.That(intro.thoughtBubbleModel.meshFilter.sharedMesh, Is.EqualTo(l4Model.referenceMesh), "Proper (non-mirrored) L4 mesh only.");
            Assert.That(intro.thoughtBubbleModel.meshFilter.transform.localScale, Is.EqualTo(Vector3.one), "Rigid proper rotation — zero negative scaling.");

            // Phase 1: Recognition hold keeps yaw stationary at exact candidate start yaw!
            Assert.That(intro.CurrentCard4Phase, Is.EqualTo(NarrativeIntroView.Card4Phase.RecognitionHold));
            Assert.That(intro.CurrentCard4YawDegrees, Is.EqualTo(intro.card4StartYawDegrees).Within(0.01f));
            yield return new WaitForSecondsRealtime(0.06f);
            Assert.That(intro.CurrentCard4Phase, Is.EqualTo(NarrativeIntroView.Card4Phase.RecognitionHold));
            Assert.That(intro.CurrentCard4YawDegrees, Is.EqualTo(intro.card4StartYawDegrees).Within(0.01f));
            Assert.That(intro.illustrationRect.localScale, Is.EqualTo(Vector3.one));

            // Phase 2 & 3: Rigid rotation aligns to target reference yaw and reveals calm checkmark
            yield return WaitUntil(() => intro.IsCard4CheckmarkVisible, 2f, "Card 4 must display calm checkmark after rigid rotation aligns.");
            Assert.That(intro.CurrentCard4YawDegrees, Is.EqualTo(intro.card4TargetYawDegrees).Within(0.05f));

            // Record FIFO session identities prepared for Stage 5 before advancing past Card 4
            var expectedActive = ui.tutorialFirst.villagerQueue.ActiveIdentity;
            var expectedWait0 = ui.tutorialFirst.villagerQueue.GetWaitingIdentity(0);
            var expectedWait1 = ui.tutorialFirst.villagerQueue.GetWaitingIdentity(1);
            var expectedWait2 = ui.tutorialFirst.villagerQueue.GetWaitingIdentity(2);
            Vector2 stimPosBefore = stimRow.anchoredPosition;
            Vector3 stimScaleBefore = stimRow.localScale;

            // Advance Card 4 -> enters Stage 5 (In-Engine Continuous Workshop Intro) on exact same tutorialFirst hierarchy!
            yield return TapKey(kb, Key.Space);
            Assert.That(tutorial.CurrentStage, Is.EqualTo(TutorialController.Stage.WorkshopIntro), "Stage 5 must be in-engine WorkshopIntro.");
            Assert.That(intro.gameObject.activeSelf, Is.False);
            Assert.That(ui.tutorialFirst.gameObject.activeInHierarchy, Is.True);
            Assert.That(ui.tutorialFirst.StimuliRevealAlpha, Is.EqualTo(0f), "Stimuli hidden during workshop establishment.");

            // Observe continuous in-engine arrival -> approach -> reveal -> seamless handoff into PassiveDemonstrations!
            bool sawVillagersEnter = false;
            bool sawApproach = false;
            bool sawReveal = false;
            yield return WaitUntil(() =>
            {
                if (tutorial.CurrentWorkshopIntroStep == TutorialController.WorkshopIntroSubStep.VillagersEnterQueue)
                    sawVillagersEnter = true;
                if (tutorial.CurrentWorkshopIntroStep == TutorialController.WorkshopIntroSubStep.FirstVillagerApproach)
                    sawApproach = true;
                if (tutorial.CurrentWorkshopIntroStep == TutorialController.WorkshopIntroSubStep.RevealStimuli)
                    sawReveal = true;
                return tutorial.CurrentStage == TutorialController.Stage.PassiveDemonstrations;
            }, 4f, "Stage 5 WorkshopIntro did not seamlessly hand off to PassiveDemonstrations.");

            Assert.That(sawVillagersEnter, Is.True, "Villagers must emerge through doorway during Stage 5.");
            Assert.That(sawApproach, Is.True, "First villager must approach the counter during Stage 5.");
            Assert.That(sawReveal, Is.True, "Stimuli panels must fade in smoothly before tutorial handoff.");
            Assert.That(ui.tutorialFirst.StimuliRevealAlpha, Is.EqualTo(1f).Within(0.01f));
            Assert.That(stimRow.anchoredPosition, Is.EqualTo(stimPosBefore), "StimuliRow must never shift during reveal.");
            Assert.That(stimRow.localScale, Is.EqualTo(stimScaleBefore), "StimuliRow must never scale during reveal.");

            // Verify 100% persistent FIFO villager identity across Stage 5 -> PassiveDemonstrations!
            Assert.That(ui.tutorialFirst.portrait.CurrentAppearance, Is.EqualTo(expectedActive), "First villager identity must persist into tutorial.");
            Assert.That(ui.tutorialFirst.villagerQueue.ActiveIdentity, Is.EqualTo(expectedActive));
            Assert.That(ui.tutorialFirst.villagerQueue.GetWaitingIdentity(0), Is.EqualTo(expectedWait0));
            Assert.That(ui.tutorialFirst.villagerQueue.GetWaitingIdentity(1), Is.EqualTo(expectedWait1));
            Assert.That(ui.tutorialFirst.villagerQueue.GetWaitingIdentity(2), Is.EqualTo(expectedWait2));

            // Verify child-controlled keyboard proceed during Stage 5 works immediately without breaking identities!
            tutorial.Play();
            yield return null;
            for (int c = 0; c < 4; c++)
                yield return TapKey(kb, Key.Enter);
            Assert.That(tutorial.CurrentStage, Is.EqualTo(TutorialController.Stage.WorkshopIntro));
            var skipActive = ui.tutorialFirst.villagerQueue.ActiveIdentity;
            yield return TapKey(kb, Key.Space); // Child proceeds immediately via keyboard!
            yield return WaitUntil(() => tutorial.CurrentStage == TutorialController.Stage.PassiveDemonstrations, 2f,
                "Keyboard proceed during Stage 5 must smoothly settle and enter PassiveDemonstrations.");
            Assert.That(ui.tutorialFirst.portrait.CurrentAppearance, Is.EqualTo(skipActive), "Skipping Stage 5 must preserve FIFO villager identity.");

            UnityEngine.Object.Destroy(l4Model);
            UnityEngine.Object.Destroy(lib);
        }

        private static TrialVillagerQueueView CreateTestQueue(Transform parent, PortraitLibrary lib)
        {
            var qGo = new GameObject("VillagerQueue", typeof(RectTransform), typeof(TrialVillagerQueueView));
            qGo.transform.SetParent(parent, false);
            var q = qGo.GetComponent<TrialVillagerQueueView>();
            q.library = lib;
            q.doorwaySpawnPosition = new Vector2(-194f, 126f);
            q.doorwaySpawnScale = 0.59f;
            q.slots = new TrialVillagerQueueView.QueueSlot[3];
            Vector2[] pos = { new Vector2(-102f, 94f), new Vector2(-135f, 106f), new Vector2(-164f, 117f) };
            float[] sc = { 0.86f, 0.76f, 0.67f };
            for (int i = 0; i < 3; i++)
            {
                var sGo = new GameObject("Slot_" + i, typeof(RectTransform));
                sGo.transform.SetParent(qGo.transform, false);
                var img = new GameObject("Img", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(sGo.transform, false);
                q.slots[i] = new TrialVillagerQueueView.QueueSlot
                {
                    root = sGo.GetComponent<RectTransform>(),
                    upperLayers = new[] { img },
                    restAnchoredPosition = pos[i],
                    restScale = sc[i]
                };
            }
            return q;
        }

        private static CharacterPortrait CreateTestPortrait(Transform parent, PortraitLibrary lib)
        {
            var pGo = new GameObject("Portrait", typeof(RectTransform), typeof(CharacterPortrait));
            pGo.transform.SetParent(parent, false);
            var p = pGo.GetComponent<CharacterPortrait>();
            p.library = lib;
            p.useWorkshopWalkPath = true;
            p.arrivalStartPosition = new Vector2(-102f, 94f);
            p.arrivalEndPosition = new Vector2(0f, 88f);
            p.arrivalStartScale = 0.86f;
            p.arrivalEndScale = 0.98f;
            var fig = new GameObject("Fig", typeof(RectTransform)).GetComponent<RectTransform>();
            fig.SetParent(pGo.transform, false);
            p.figure = fig;
            var l0 = new GameObject("L0", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            l0.transform.SetParent(fig, false);
            p.layers = new[] { l0 };
            return p;
        }

        [UnityTest]
        public IEnumerator PassiveTutorialFocusLossDoesNotCountCompletionAndLoopsSixAlternatingCases()
        {
            root = new GameObject("PassiveTutorialTest", typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var ui = CreateMinimalUI(root.transform, out var model);
            var tutorial = root.AddComponent<TutorialController>();
            bool focused = true;
            tutorial.ReadFocused = () => focused;
            tutorial.ApplyFastDurationsForTest(0.02f);
            root.SetActive(true);

            bool finished = false;
            tutorial.Initialize(ui, model, () => finished = true);

            Assert.That(tutorial.PassiveCaseCount, Is.EqualTo(6));
            for (int i = 0; i < 6; i++)
                Assert.That(tutorial.GetPassiveCase(i).IsMatch, Is.EqualTo(i % 2 == 0), "Alternating MATCH/NON_MATCH sequence.");

            tutorial.Play();
            Assert.That(tutorial.AdvanceUnlocked, Is.False);
            Assert.That(ui.tutorialFirst.nextButton.gameObject.activeSelf, Is.False);

            yield return new WaitForSecondsRealtime(0.03f);
            focused = false;
            yield return new WaitForSecondsRealtime(0.05f);
            Assert.That(tutorial.CompletedCompatibleDemo, Is.False);
            Assert.That(tutorial.AdvanceUnlocked, Is.False);
            focused = true;

            yield return WaitUntil(() => tutorial.AdvanceUnlocked, 5f, "Advance never unlocked after focus returned.");
            Assert.That(tutorial.CompletedCompatibleDemo, Is.True);
            Assert.That(tutorial.CompletedIncompatibleDemo, Is.True);
            Assert.That(ui.tutorialFirst.nextButton.gameObject.activeSelf, Is.True);
            Assert.That(ui.tutorialFirst.nextButton.IsInteractable(), Is.True);

            bool sawLateDemo = false;
            yield return WaitUntil(() =>
            {
                if (tutorial.CurrentPassiveDemoIndex >= 4)
                    sawLateDemo = true;
                return sawLateDemo && tutorial.CurrentPassiveDemoIndex == 0;
            }, 8f, "Passive tutorial did not cycle through all 6 cases and loop.");

            Assert.That(tutorial.AdvanceUnlocked, Is.True);
            Assert.That(finished, Is.False);
        }

        [UnityTest]
        public IEnumerator MainMenuKeyboardNavigationSkipsDisabledRecoversFocusAndPreventsDuplicates()
        {
            var kb = AddSyntheticKeyboard();
            root = new GameObject("MenuKeyboardTest", typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.transform.SetParent(root.transform, false);

            var menuGo = new GameObject("Menu", typeof(RectTransform), typeof(MenuView));
            menuGo.transform.SetParent(root.transform, false);
            var menu = menuGo.GetComponent<MenuView>();
            menu.ReadFocused = () => true;
            menu.startButton = CreateAccButton(menuGo.transform, "NovoJogo");
            var disabledContinue = CreateAccButton(menuGo.transform, "Continuar");
            var disabledSettings = CreateAccButton(menuGo.transform, "Configuracoes");
            menu.quitButton = CreateAccButton(menuGo.transform, "Sair");

            int startClicks = 0;
            menu.startButton.onClick.AddListener(() => startClicks++);

            root.SetActive(true);
            yield return null;
            yield return null;

            Assert.That(disabledContinue.interactable, Is.False, "Unimplemented Continuar must stay disabled.");
            Assert.That(disabledSettings.interactable, Is.False, "Unimplemented Configuracoes must stay disabled.");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(menu.startButton.gameObject));

            // DownArrow skips disabled actions straight to Sair
            yield return TapKey(kb, Key.DownArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(menu.quitButton.gameObject));

            // Background click nulls selection -> MenuView recovers focus automatically
            EventSystem.current.SetSelectedGameObject(null);
            yield return null;
            yield return null;
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(menu.quitButton.gameObject));

            // UpArrow navigates cleanly back to NovoJogo
            yield return TapKey(kb, Key.UpArrow);
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(menu.startButton.gameObject));

            // Single Enter triggers exactly ONE submission (zero duplicate submissions!)
            yield return TapKey(kb, Key.Enter);
            Assert.That(startClicks, Is.EqualTo(1));

            // Space also submits cleanly once
            yield return TapKey(kb, Key.Space);
            Assert.That(startClicks, Is.EqualTo(2));

            // Held Enter when returning to menu must NOT auto-submit!
            menuGo.SetActive(false);
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Enter));
            InputSystem.Update();
            menuGo.SetActive(true);
            yield return null;
            yield return null;
            Assert.That(menu.IsAcceptingConfirmInput, Is.False, "Held Enter across transition must be blocked.");
            Assert.That(startClicks, Is.EqualTo(2));
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            InputSystem.Update();
            yield return null;
        }

        [UnityTest]
        public IEnumerator GuidedThoughtBubbleKeepsPhysicalPieceStationaryAndDemosNeverAutoSubmit()
        {
            var kb = AddSyntheticKeyboard();
            root = new GameObject("GuidedThoughtAndDemoTest", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            root.SetActive(false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            esGo.transform.SetParent(root.transform, false);

            var ui = CreateMinimalUI(root.transform, out var model);
            var uiRt = (RectTransform)ui.transform;
            uiRt.anchorMin = Vector2.zero;
            uiRt.anchorMax = Vector2.one;
            uiRt.offsetMin = Vector2.zero;
            uiRt.offsetMax = Vector2.zero;
            var t2 = ui.tutorialSecond;
            var t2Rt = (RectTransform)t2.transform;
            t2Rt.anchorMin = Vector2.zero;
            t2Rt.anchorMax = Vector2.one;
            t2Rt.offsetMin = Vector2.zero;
            t2Rt.offsetMax = Vector2.zero;

            // Attach stationary StimuliRow with Reference (left) & Candidate (right) + Thought Bubble + TutorialInputDemoOverlay
            var stimRow = new GameObject("StimuliRow", typeof(RectTransform)).GetComponent<RectTransform>();
            stimRow.SetParent(t2.transform, false);
            stimRow.anchorMin = stimRow.anchorMax = new Vector2(0.5f, 0.64f);
            stimRow.sizeDelta = new Vector2(908f, 434f);
            t2.stimuliRowRect = stimRow;

            var refRt = t2.reference.GetComponent<RectTransform>();
            refRt.SetParent(stimRow, false);
            refRt.anchorMin = refRt.anchorMax = new Vector2(0.5f, 0.5f);
            refRt.anchoredPosition = new Vector2(-234f, 0f);
            refRt.sizeDelta = new Vector2(440f, 434f);
            t2.referenceFocusFrame = refRt;

            var candRt = t2.candidate.GetComponent<RectTransform>();
            candRt.SetParent(stimRow, false);
            candRt.anchorMin = candRt.anchorMax = new Vector2(0.5f, 0.5f);
            candRt.anchoredPosition = new Vector2(234f, 0f);
            candRt.sizeDelta = new Vector2(440f, 434f);
            t2.candidateFocusFrame = candRt;

            var bubbleGo = new GameObject("ThoughtBubble", typeof(RectTransform), typeof(CanvasGroup));
            bubbleGo.transform.SetParent(t2.transform, false);
            t2.thoughtBubbleRoot = bubbleGo;
            t2.thoughtBubbleRect = bubbleGo.GetComponent<RectTransform>();
            t2.thoughtBubbleRect.sizeDelta = new Vector2(268f, 206f);
            t2.thoughtBubbleCanvasGroup = bubbleGo.GetComponent<CanvasGroup>();

            var cloudBody = new GameObject("CloudBody", typeof(RectTransform)).GetComponent<RectTransform>();
            cloudBody.SetParent(bubbleGo.transform, false);
            cloudBody.anchorMin = cloudBody.anchorMax = new Vector2(0.5f, 1f);
            cloudBody.pivot = new Vector2(0.5f, 1f);
            cloudBody.sizeDelta = new Vector2(268f, 178f);
            t2.thoughtBubbleCloudBody = cloudBody;
            t2.thoughtBubbleCompactImage = new GameObject("CompactCloud", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            t2.thoughtBubbleCompactImage.transform.SetParent(cloudBody, false);
            t2.thoughtBubbleWideImage = new GameObject("WideCloud", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            t2.thoughtBubbleWideImage.transform.SetParent(cloudBody, false);
            t2.thoughtBubbleTailRect = new GameObject("Tail", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            t2.thoughtBubbleTailRect.SetParent(bubbleGo.transform, false);

            t2.thoughtBubbleReference = CreateModelPres(cloudBody, "ThoughtRefModel");
            t2.thoughtBubbleReferenceGroup = t2.thoughtBubbleReference.gameObject.AddComponent<CanvasGroup>();
            t2.thoughtBubbleReference.gameObject.SetActive(false);
            t2.thoughtBubbleCandidate = CreateModelPres(cloudBody, "ThoughtCandModel");
            t2.thoughtBubbleResultIcon = new GameObject("BubbleRes", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            t2.thoughtBubbleResultIcon.transform.SetParent(cloudBody, false);
            var checkSp = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            var crossSp = Sprite.Create(Texture2D.blackTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            t2.checkmarkSprite = checkSp;
            t2.cancelCrossSprite = crossSp;
            bubbleGo.SetActive(false);

            var demoGo = new GameObject("InputDemos", typeof(RectTransform), typeof(CanvasGroup), typeof(TutorialInputDemoOverlay));
            demoGo.transform.SetParent(t2.transform, false);
            var demo = demoGo.GetComponent<TutorialInputDemoOverlay>();
            demo.mouseDemoRoot = new GameObject("MouseRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            demo.mouseDemoRoot.SetParent(demoGo.transform, false);
            demo.cursorImage = new GameObject("Cursor", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            demo.cursorImage.transform.SetParent(demo.mouseDemoRoot, false);
            demo.keyboardDemoRoot = new GameObject("KbRoot", typeof(RectTransform)).GetComponent<RectTransform>();
            demo.keyboardDemoRoot.SetParent(demoGo.transform, false);
            demo.leftKeyImage = new GameObject("KL", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            demo.leftKeyImage.transform.SetParent(demo.keyboardDemoRoot, false);
            demo.rightKeyImage = new GameObject("KR", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            demo.rightKeyImage.transform.SetParent(demo.keyboardDemoRoot, false);
            demo.enterKeyImage = new GameObject("KE", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            demo.enterKeyImage.transform.SetParent(demo.keyboardDemoRoot, false);
            demo.leftKeyNormal = demo.leftKeyPressed = demo.rightKeyNormal = demo.rightKeyPressed = demo.enterKeyNormal = demo.enterKeyPressed = checkSp;
            t2.inputDemoOverlay = demo;

            var tutorial = root.AddComponent<TutorialController>();
            tutorial.ReadFocused = () => true;
            tutorial.ApplyFastDurationsForTest(0.05f);
            tutorial.guidedBubbleFadeInSeconds = 0.05f;
            tutorial.guidedRecognitionHoldSeconds = 0.14f;
            tutorial.guidedExpandSeconds = 0.08f;
            tutorial.guidedCompareObservationSeconds = 0.10f;
            tutorial.guidedResultDisplaySeconds = 0.14f;
            tutorial.guidedBubbleFadeOutSeconds = 0.05f;
            root.SetActive(true);
            yield return null;

            tutorial.Initialize(ui, model, () => { });
            tutorial.Play();

            // Unlock & advance Passive -> Guided 1 (MATCH)
            yield return WaitUntil(() => tutorial.AdvanceUnlocked, 5f, "Passive tutorial did not unlock.");
            ui.tutorialFirst.nextButton.onClick.Invoke();
            yield return null;

            // Capture baseline stationary panel bounds BEFORE thought bubble appears
            Canvas.ForceUpdateCanvases();
            Vector3[] baselineRef = new Vector3[4], baselineCand = new Vector3[4];
            refRt.GetWorldCorners(baselineRef);
            candRt.GetWorldCorners(baselineCand);
            Vector2 baselineRowAnchorMin = stimRow.anchorMin;
            Vector2 baselineRowAnchorMax = stimRow.anchorMax;
            Vector2 baselineRowPos = stimRow.anchoredPosition;
            Vector3 baselineRowScale = stimRow.localScale;

            void AssertPanelsInvariant(string phase)
            {
                Assert.That(stimRow.anchorMin, Is.EqualTo(baselineRowAnchorMin), "StimuliRow anchorMin shifted during " + phase);
                Assert.That(stimRow.anchorMax, Is.EqualTo(baselineRowAnchorMax), "StimuliRow anchorMax shifted during " + phase);
                Assert.That(stimRow.anchoredPosition, Is.EqualTo(baselineRowPos), "StimuliRow anchoredPosition shifted during " + phase);
                Assert.That(stimRow.localScale, Is.EqualTo(baselineRowScale), "StimuliRow localScale resized during " + phase);
                Vector3[] curRef = new Vector3[4], curCand = new Vector3[4];
                refRt.GetWorldCorners(curRef);
                candRt.GetWorldCorners(curCand);
                for (int i = 0; i < 4; i++)
                {
                    Assert.That(Vector3.Distance(curRef[i], baselineRef[i]), Is.LessThan(0.01f), "Reference panel corner moved during " + phase);
                    Assert.That(Vector3.Distance(curCand[i], baselineCand[i]), Is.LessThan(0.01f), "Candidate panel corner moved during " + phase);
                }
            }

            // === GUIDED 1 (MATCH): Recognition -> Rigid Rotation -> Expansion & Side-by-Side Comparison -> Green Check ===
            yield return WaitUntil(() => tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.RecognitionHold, 4f, "Never entered Phase A RecognitionHold.");
            Assert.That(t2.IsThoughtBubbleVisible, Is.True);
            Assert.That(t2.ThoughtBubbleAlpha, Is.EqualTo(1f).Within(0.01f), "Recognition hold must start AFTER bubble is fully visible.");
            Assert.That(t2.IsThoughtBubbleReferenceVisible, Is.False, "Imagined reference must stay hidden during RecognitionHold.");
            Assert.That(t2.thoughtBubbleCandidate.GetComponent<RectTransform>().anchoredPosition, Is.EqualTo(Vector2.zero),
                "Imagined candidate must be centered inside CloudBody (excluding tail) during RecognitionHold.");
            Assert.That(t2.thoughtBubbleRect.sizeDelta.x, Is.EqualTo(t2.thoughtBubbleCompactWidth).Within(0.1f));
            AssertPanelsInvariant("Match_RecognitionHoldStart");

            // Verify bubble sits in the upper-central region above combined MODELO + PEÇA panels!
            Vector3[] rCorners = new Vector3[4], cCorners = new Vector3[4], bCorners = new Vector3[4];
            t2.referenceFocusFrame.GetWorldCorners(rCorners);
            t2.candidateFocusFrame.GetWorldCorners(cCorners);
            t2.thoughtBubbleRect.GetWorldCorners(bCorners);
            float combinedCenterX = (rCorners[0].x + cCorners[2].x) * 0.5f;
            float bubbleCenterX = (bCorners[0].x + bCorners[2].x) * 0.5f;
            Assert.That(Mathf.Abs(bubbleCenterX - combinedCenterX), Is.LessThan(25f),
                "Thought bubble must be horizontally centered in the upper-central region above MODELO and PEÇA.");
            Assert.That((bCorners[0].y + bCorners[1].y) * 0.5f, Is.GreaterThan((cCorners[0].y + cCorners[1].y) * 0.5f),
                "Thought bubble must sit in the upper region above the panels.");

            // Phase A: ZERO rotation during RecognitionHold + invariant panels
            Quaternion physicalPose = t2.candidate.meshFilter.transform.localRotation;
            Quaternion bubbleHoldPose = t2.thoughtBubbleCandidate.meshFilter.transform.localRotation;
            Assert.That(Quaternion.Angle(physicalPose, bubbleHoldPose), Is.LessThan(0.01f),
                "Imagined copy must initially match exact physical candidate orientation.");
            Assert.That(t2.thoughtBubbleCandidate.meshFilter.sharedMesh, Is.SameAs(model.referenceMesh), "MATCH candidate must use exact referenceMesh.");
            while (tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.RecognitionHold)
            {
                AssertPanelsInvariant("Match_RecognitionHold");
                Assert.That(Quaternion.Angle(bubbleHoldPose, t2.thoughtBubbleCandidate.meshFilter.transform.localRotation), Is.LessThan(0.01f),
                    "Imagined copy must remain completely stationary throughout RecognitionHold.");
                yield return null;
            }

            // Phase B: ONLY imagined copy rotates rigidly while physical PEÇA AND panel bounds stay stationary!
            Assert.That(tutorial.CurrentGuidedStep, Is.EqualTo(TutorialController.GuidedSubStep.RotateDemonstration));
            while (tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.RotateDemonstration)
            {
                AssertPanelsInvariant("Match_RotateDemonstration");
                Assert.That(Quaternion.Angle(physicalPose, t2.candidate.meshFilter.transform.localRotation), Is.LessThan(0.01f),
                    "Physical PEÇA stimulus must remain completely stationary during thought-bubble rotation.");
                Assert.That(t2.thoughtBubbleCandidate.meshFilter.transform.localScale, Is.EqualTo(Vector3.one), "Proper rigid rotation only.");
                yield return null;
            }

            // Phase C: Horizontal expansion & side-by-side mental comparison BEFORE result symbol!
            yield return WaitUntil(() => tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.CompareObservation, 4f,
                "Never entered Phase C CompareObservation.");
            AssertPanelsInvariant("Match_CompareObservation");
            Assert.That(t2.ThoughtBubbleExpandProgress, Is.EqualTo(1f).Within(0.01f), "Bubble must be fully expanded for comparison.");
            Assert.That(t2.thoughtBubbleRect.sizeDelta.x, Is.EqualTo(t2.thoughtBubbleExpandedWidth).Within(0.1f));
            Assert.That(t2.IsThoughtBubbleReferenceVisible, Is.True, "Exact imagined reference must be visible on left.");
            Assert.That(t2.IsThoughtBubbleResultVisible, Is.False, "Result symbol must NOT appear during initial comparison observation.");
            Assert.That(t2.thoughtBubbleReference.meshFilter.sharedMesh, Is.SameAs(model.referenceMesh), "Imagined reference must match physical reference geometry.");
            Assert.That(Quaternion.Angle(t2.thoughtBubbleReference.meshFilter.transform.localRotation, t2.reference.meshFilter.transform.localRotation), Is.LessThan(0.01f),
                "Imagined reference must preserve exact physical reference orientation.");
            Assert.That(Quaternion.Angle(t2.thoughtBubbleCandidate.meshFilter.transform.localRotation, t2.thoughtBubbleReference.meshFilter.transform.localRotation), Is.LessThan(0.01f),
                "Matching imagined candidate must be aligned identically to imagined reference.");
            Assert.That(t2.thoughtBubbleReference.GetComponent<RectTransform>().anchoredPosition.x, Is.LessThan(0f), "Imagined reference on left.");
            Assert.That(t2.thoughtBubbleCandidate.GetComponent<RectTransform>().anchoredPosition.x, Is.GreaterThan(0f), "Imagined candidate on right.");

            // Phase D: Matching result symbol (green checkmark) centered between both imagined models!
            yield return WaitUntil(() => tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.ShowResult && t2.IsThoughtBubbleResultVisible, 4f,
                "Never displayed green check result symbol on MATCH.");
            AssertPanelsInvariant("Match_ShowResult");
            Assert.That(t2.CurrentThoughtBubbleResultSprite, Is.SameAs(checkSp), "MATCH comparison must display green checkmark.");
            Assert.That(t2.thoughtBubbleResultIcon.rectTransform.anchoredPosition, Is.EqualTo(Vector2.zero), "Result symbol centered between imagined models.");

            // Phase E: Bubble dismissed & cleaned up; green servesButton highlighted; demos never auto-submit!
            yield return WaitUntil(() => tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse, 4f, "Never entered Phase E.");
            AssertPanelsInvariant("Match_AwaitGuidedResponse");
            Assert.That(t2.IsThoughtBubbleVisible, Is.False, "Thought bubble must be removed before AwaitGuidedResponse.");
            Assert.That(t2.IsThoughtBubbleReferenceVisible, Is.False, "Imagined reference camera rig must be deactivated on cleanup.");
            Assert.That(t2.servesButton.IsInteractable(), Is.True, "MATCH comparison must highlight right green serves button.");
            Assert.That(t2.rejectsButton.IsInteractable(), Is.False);
            Assert.That(t2.IsInputDemoVisible, Is.True, "Instructional overlay must activate on AwaitGuidedResponse.");

            // Let a full mouse + keyboard demo cycle run -> must NEVER submit or change real selection!
            var selectedBefore = EventSystem.current.currentSelectedGameObject;
            yield return WaitUntil(() => demo.CompletedMouseDemos >= 1 && demo.CompletedKeyboardDemos >= 1, 5f,
                "Both mouse and keyboard instructional demos should complete cleanly.");
            Assert.That(tutorial.CurrentStage, Is.EqualTo(TutorialController.Stage.GuidedCompatible),
                "Instructional animations must NEVER auto-submit or advance tutorial progression.");
            Assert.That(EventSystem.current.currentSelectedGameObject, Is.EqualTo(selectedBefore),
                "Keyboard demo must NEVER mutate real EventSystem selection.");

            // Real child input immediately stops overlay and advances to Guided 2 (NON_MATCH)!
            yield return TapKey(kb, Key.Enter);
            Assert.That(t2.IsInputDemoVisible, Is.False, "Instructional overlay must stop immediately on accepted response.");

            // === GUIDED 2 (NON_MATCH): Verify chiral mirrored incompatibility + Red X + rejectsButton ===
            yield return WaitUntil(() => tutorial.CurrentStage == TutorialController.Stage.GuidedIncompatible &&
                tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.CompareObservation, 5f,
                "Guided 2 never reached CompareObservation.");
            AssertPanelsInvariant("NonMatch_CompareObservation");
            Assert.That(t2.thoughtBubbleReference.meshFilter.sharedMesh, Is.SameAs(model.referenceMesh), "NON_MATCH left model must be referenceMesh.");
            Assert.That(t2.thoughtBubbleCandidate.meshFilter.sharedMesh, Is.SameAs(model.mirroredMesh), "NON_MATCH right model must remain true mirroredMesh (never turned into match!).");
            Assert.That(t2.thoughtBubbleCandidate.meshFilter.transform.localScale, Is.EqualTo(Vector3.one), "Zero negative scaling.");
            Assert.That(t2.IsThoughtBubbleResultVisible, Is.False, "No result symbol during NON_MATCH CompareObservation.");

            yield return WaitUntil(() => tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.ShowResult && t2.IsThoughtBubbleResultVisible, 4f,
                "Never displayed red X symbol on NON_MATCH.");
            AssertPanelsInvariant("NonMatch_ShowResult");
            Assert.That(t2.CurrentThoughtBubbleResultSprite, Is.SameAs(crossSp), "NON_MATCH comparison must display red X.");

            yield return WaitUntil(() => tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse, 4f, "Never entered Guided 2 Phase E.");
            AssertPanelsInvariant("NonMatch_AwaitGuidedResponse");
            Assert.That(t2.rejectsButton.IsInteractable(), Is.True, "NON_MATCH comparison must highlight left red rejects button.");
            Assert.That(t2.servesButton.IsInteractable(), Is.False);
            yield return TapKey(kb, Key.Space);

            // Verify ALL overlays & bubble resources completely absent in Independent Practice!
            yield return WaitUntil(() => tutorial.CurrentStage == TutorialController.Stage.IndependentPractice, 4f, "Never reached Independent Practice.");
            AssertPanelsInvariant("IndependentPractice");
            Assert.That(t2.IsThoughtBubbleVisible, Is.False);
            Assert.That(t2.IsThoughtBubbleReferenceVisible, Is.False);
            Assert.That(t2.IsInputDemoVisible, Is.False);
        }

        [UnityTest]
        public IEnumerator DepartingVillagerNeverReappearsAtCounterAcrossFrames()
        {
            root = new GameObject("DepartureTraceTest", typeof(RectTransform), typeof(Canvas));
            var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(CharacterPortrait));
            portraitGo.transform.SetParent(root.transform, false);
            var portrait = portraitGo.GetComponent<CharacterPortrait>();
            portrait.useWorkshopWalkPath = true;
            portrait.arrivalStartPosition = new Vector2(-114f, 104f);
            portrait.arrivalEndPosition = new Vector2(0f, 96f);
            portrait.departureOffset = new Vector2(152f, -12f);

            var figGo = new GameObject("Figure", typeof(RectTransform));
            figGo.transform.SetParent(portraitGo.transform, false);
            portrait.figure = figGo.GetComponent<RectTransform>();
            var img0 = new GameObject("L0", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img0.transform.SetParent(figGo.transform, false);
            portrait.layers = new[] { img0 };

            var lib = ScriptableObject.CreateInstance<PortraitLibrary>();
            var sp = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            lib.rows = new PortraitFrames[49];
            for (int r = 0; r < 49; r++)
                lib.rows[r] = new PortraitFrames { frames = new[] { sp, sp, sp, sp, sp, sp, sp } };
            portrait.library = lib;

            var v1 = new VillagerAppearance(1, 2, 14, 26, 0);
            portrait.PresentAppearance(v1, animateArrival: false, Color.white);
            Assert.That(portrait.LifecycleState, Is.EqualTo(CharacterPortrait.PortraitLifecycleState.AtCounter));
            Assert.That(portrait.IsVisuallyVisible, Is.True);

            // Start departure (0.20s duration) and inspect EVERY frame for 0.45s (past completion!)
            portrait.PlayDeparture(0.20f);
            bool sawHidden = false;
            float maxX = portrait.CurrentAnchoredPosition.x;
            float elapsed = 0f;
            while (elapsed < 0.45f)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                var pos = portrait.CurrentAnchoredPosition;
                if (sawHidden)
                {
                    Assert.That(portrait.LifecycleState, Is.EqualTo(CharacterPortrait.PortraitLifecycleState.DepartedHidden),
                        "Departed villager must remain strictly DepartedHidden until next promotion.");
                    Assert.That(portrait.IsVisuallyVisible, Is.False,
                        "Departed villager must NEVER reappear for even a single frame!");
                    Assert.That(portrait.CurrentAlpha, Is.EqualTo(0f));
                    Assert.That(pos.x, Is.GreaterThanOrEqualTo(150f),
                        "Departed villager transform must NEVER snap back to counter.");
                }
                else
                {
                    Assert.That(pos.x, Is.GreaterThanOrEqualTo(maxX - 0.1f), "Departure must move continuously without jumping back.");
                    maxX = Mathf.Max(maxX, pos.x);
                    if (portrait.LifecycleState == CharacterPortrait.PortraitLifecycleState.DepartedHidden)
                        sawHidden = true;
                }
                Assert.That(portrait.CurrentAppearance, Is.EqualTo(v1), "Departing villager appearance must stay unchanged.");
            }
            Assert.That(sawHidden, Is.True, "Departure must reach DepartedHidden cleanly.");

            // Even SetFrozen(true) while DepartedHidden must NOT make villager reappear!
            portrait.SetFrozen(true);
            yield return null;
            Assert.That(portrait.IsVisuallyVisible, Is.False);
            Assert.That(portrait.LifecycleState, Is.EqualTo(CharacterPortrait.PortraitLifecycleState.DepartedHidden));

            UnityEngine.Object.Destroy(lib);
        }

        [UnityTest]
        public IEnumerator VisualProgressIndicatorsTrackContractWithoutErrorAdvanceOrActiveAnimation()
        {
            root = new GameObject("ProgressIndicatorTest", typeof(RectTransform), typeof(Canvas));
            var tvGo = new GameObject("TrialView", typeof(RectTransform), typeof(TrialView));
            tvGo.transform.SetParent(root.transform, false);
            var tv = tvGo.GetComponent<TrialView>();

            var rowGo = new GameObject("ProgressRow", typeof(RectTransform));
            rowGo.transform.SetParent(tvGo.transform, false);
            tv.progressBarRoot = rowGo;
            tv.progress = new Image[5];
            var emptySp = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            var filledSp = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            tv.progressEmptySprite = emptySp;
            tv.progressFilledSprite = filledSp;
            for (int i = 0; i < 5; i++)
            {
                var img = new GameObject("Slot_" + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(rowGo.transform, false);
                tv.progress[i] = img;
            }

            // Dynamic required count (e.g., 3 units — proves NOT hardcoded to 5 or 10!)
            tv.ShowProgress(0, 3, animateLatest: false);
            Assert.That(tv.ActiveProgressSlotCount, Is.EqualTo(3));
            Assert.That(tv.FilledProgressSlotCount, Is.EqualTo(0));
            Assert.That(tv.progress[2].gameObject.activeSelf, Is.True);
            Assert.That(tv.progress[3].gameObject.activeSelf, Is.False);
            Assert.That(tv.IsProgressAnimating, Is.False);

            // Standard 5-piece building contract: 2 filled with calm brief animation during feedback
            tv.ShowProgress(2, 5, animateLatest: true);
            Assert.That(tv.ActiveProgressSlotCount, Is.EqualTo(5));
            Assert.That(tv.FilledProgressSlotCount, Is.EqualTo(2));
            Assert.That(tv.progress[0].sprite, Is.EqualTo(filledSp));
            Assert.That(tv.progress[1].sprite, Is.EqualTo(filledSp));
            Assert.That(tv.progress[2].sprite, Is.EqualTo(emptySp));
            Assert.That(tv.IsProgressAnimating, Is.True);

            // Freezing before active experimental observation immediately settles animation (ZERO motion during active trial!)
            tv.SetPresentationFrozen(true);
            yield return null;
            Assert.That(tv.IsProgressAnimating, Is.False);
            Assert.That(tv.progress[1].rectTransform.localScale, Is.EqualTo(Vector3.one));

            // Resuming same progress from village does NOT duplicate or animate progress
            tv.ShowProgress(2, 5, animateLatest: false);
            Assert.That(tv.FilledProgressSlotCount, Is.EqualTo(2));
            Assert.That(tv.IsProgressAnimating, Is.False);
        }

        static AccessibleButton CreateAccButton(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            return go.AddComponent<AccessibleButton>();
        }

        static GameUI CreateMinimalUI(Transform parent, out TrialModel model)
        {
            var ui = new GameObject("UI", typeof(RectTransform)).AddComponent<GameUI>();
            ui.transform.SetParent(parent, false);
            ui.backdrop = new GameObject("Backdrop", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ui.backdrop.transform.SetParent(ui.transform, false);
            ui.menu = new GameObject("Menu", typeof(RectTransform)).AddComponent<MenuView>();
            ui.menu.transform.SetParent(ui.transform, false);
            ui.trial = new GameObject("Trial", typeof(RectTransform)).AddComponent<TrialView>();
            ui.trial.transform.SetParent(ui.transform, false);
            ui.village = new GameObject("Village", typeof(RectTransform)).AddComponent<VillageHUD>();
            ui.village.transform.SetParent(ui.transform, false);
            ui.observatory = new GameObject("Observatory", typeof(RectTransform)).AddComponent<ObservatoryView>();
            ui.observatory.transform.SetParent(ui.transform, false);
            ui.tutorialFirst = CreateTutView(ui.transform, "Tut1");
            ui.tutorialSecond = CreateTutView(ui.transform, "Tut2");

            model = ScriptableObject.CreateInstance<TrialModel>();
            model.modelId = 77;
            model.framingRadius = 2.5f;
            model.referenceMesh = new Mesh();
            model.mirroredMesh = new Mesh();
            return ui;
        }

        static TutorialView CreateTutView(Transform parent, string name)
        {
            var v = new GameObject(name, typeof(RectTransform)).AddComponent<TutorialView>();
            v.transform.SetParent(parent, false);
            v.nextButton = CreateAccButton(v.transform, "Next");
            v.servesButton = CreateAccButton(v.transform, "Serve");
            v.rejectsButton = CreateAccButton(v.transform, "Reject");
            v.reference = CreateModelPres(v.transform, "Ref");
            v.candidate = CreateModelPres(v.transform, "Cand");
            return v;
        }

        static ModelPresentation CreateModelPres(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<ModelPresentation>();
            p.surface = go.GetComponent<RawImage>();
            var rig = new GameObject(name + "Rig").transform;
            rig.SetParent(go.transform, false);
            p.rig = rig;
            var camGo = new GameObject("Cam", typeof(Camera));
            camGo.transform.SetParent(rig, false);
            p.modelCamera = camGo.GetComponent<Camera>();
            p.modelCamera.orthographic = true;
            var meshGo = new GameObject("Mesh", typeof(MeshFilter), typeof(MeshRenderer));
            meshGo.transform.SetParent(rig, false);
            p.meshFilter = meshGo.GetComponent<MeshFilter>();
            p.meshRenderer = meshGo.GetComponent<MeshRenderer>();
            return p;
        }

        static IEnumerator WaitUntil(Func<bool> predicate, float timeoutSeconds, string message)
        {
            float end = Time.realtimeSinceStartup + timeoutSeconds;
            while (!predicate())
            {
                if (Time.realtimeSinceStartup > end)
                    Assert.Fail(message);
                yield return null;
            }
        }
    }
}
