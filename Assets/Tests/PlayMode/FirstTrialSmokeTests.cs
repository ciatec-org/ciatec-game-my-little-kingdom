using System;
using System.Collections;
using System.IO;
using System.Linq;
using MeuPequenoReino.Core;
using MeuPequenoReino.Telemetry;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MeuPequenoReino.Tests
{
    public sealed class FirstTrialSmokeTests
    {
        GameObject root;
        KingdomDefinition kingdom;
        BuildingDefinition building;
        TrialModel model;
        PortraitLibrary portraits;
        Mesh mesh;
        string dataPath;
        TrialTelemetrySession telemetry;
        TrialController trials;
        TrialView view;
        GameUI ui;
        GameSession session;
        Mouse mouse;
        InputSettings.BackgroundBehavior originalBackgroundBehavior;
        InputSettings.EditorInputBehaviorInPlayMode originalEditorInputBehavior;
        bool inputSettingsChanged;
        bool focused;
        double extraSeconds, frameSeconds;
        Vector2Int windowSize;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("First trial test", typeof(RectTransform), typeof(Canvas));
            root.SetActive(false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var screenCamera = new GameObject("Screen camera", typeof(Camera));
            screenCamera.transform.SetParent(root.transform, false);
            screenCamera.GetComponent<Camera>().cullingMask = 0;
            portraits = ScriptableObject.CreateInstance<PortraitLibrary>();
            ui = CreateUI();
            view = ui.trial;
            trials = root.AddComponent<TrialController>();
            focused = true;
            extraSeconds = frameSeconds = 0;
            windowSize = new Vector2Int(1280, 720);
            trials.ReadTiming = () => new TrialController.TimingSample(
                Time.realtimeSinceStartupAsDouble + extraSeconds, frameSeconds, focused, windowSize);
            CreateKingdom();
            dataPath = Path.Combine(Path.GetTempPath(), $"MPR-FirstTrial-{Guid.NewGuid():N}");
            InitializeSession("first");
            root.SetActive(true);
        }

        void InitializeSession(string directory)
        {
            session = kingdom.CreateSession();
            telemetry = new TrialTelemetrySession(Application.version, Path.Combine(dataPath, directory));
            trials.Initialize(session, kingdom, ui, () => ui.Show(session.Screen), null, telemetry);
            ui.Show(session.Screen);
        }

        [UnityTest]
        public IEnumerator TutorialReachesFirstTrial()
        {
            var tutorial = root.AddComponent<TutorialController>();
            tutorial.ReadFocused = () => focused;
            tutorial.ApplyFastDurationsForTest(0.02f);
            session.Screen = GameScreen.Tutorial;
            tutorial.Initialize(ui, model, StartTrial);

            tutorial.Play();
            Assert.That(ui.tutorialFirst.gameObject.activeInHierarchy, Is.True);
            Assert.That(tutorial.AdvanceUnlocked, Is.False);
            Assert.That(ui.tutorialFirst.nextButton.gameObject.activeSelf, Is.False);

            // Minimum exposure: unlock only after 1 complete MATCH + 1 complete NON_MATCH.
            yield return Until(() => tutorial.AdvanceUnlocked, "Passive tutorial never unlocked advance control.");
            Assert.That(ui.tutorialFirst.nextButton.gameObject.activeSelf, Is.True);
            Assert.That(ui.tutorialFirst.nextButton.IsInteractable(), Is.True);
            Assert.That(ReadRecord("first").trials, Is.Empty, "Passive tutorial must not record experimental trials.");

            ui.tutorialFirst.nextButton.onClick.Invoke();
            Assert.That(ui.tutorialSecond.gameObject.activeInHierarchy, Is.True);

            // Guided 1 (compatible -> servesButton)
            yield return Until(() => tutorial.CurrentStage == TutorialController.Stage.GuidedCompatible &&
                tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse,
                "Guided compatible exercise never awaited response.");
            Assert.That(ui.tutorialSecond.servesButton.IsInteractable(), Is.True);
            Assert.That(ui.tutorialSecond.rejectsButton.IsInteractable(), Is.False);
            Assert.That(Quaternion.Angle(tutorial.LastRestoredCandidatePose, tutorial.LastGuidedInitialPose), Is.LessThan(0.01f));
            ui.tutorialSecond.servesButton.onClick.Invoke();

            // Guided 2 (incompatible -> rejectsButton)
            yield return Until(() => tutorial.CurrentStage == TutorialController.Stage.GuidedIncompatible &&
                tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse,
                "Guided incompatible exercise never awaited response.");
            Assert.That(ui.tutorialSecond.rejectsButton.IsInteractable(), Is.True);
            Assert.That(ui.tutorialSecond.servesButton.IsInteractable(), Is.False);
            Assert.That(Quaternion.Angle(tutorial.LastRestoredCandidatePose, tutorial.LastGuidedInitialPose), Is.LessThan(0.01f));
            ui.tutorialSecond.rejectsButton.onClick.Invoke();

            // Exercise 3 (independent practice -> both buttons enabled, wrong retry allowed without penalty, then correct)
            yield return Until(() => tutorial.CurrentStage == TutorialController.Stage.IndependentPractice &&
                ui.tutorialSecond.servesButton.IsInteractable() && ui.tutorialSecond.rejectsButton.IsInteractable(),
                "Independent practice never became interactive.");
            Assert.That(ui.tutorialSecond.spotlight == null || !ui.tutorialSecond.spotlight.IsSpotlightVisible, Is.True);
            if (tutorial.IndependentPracticeExpectedServes)
                ui.tutorialSecond.servesButton.onClick.Invoke();
            else
                ui.tutorialSecond.rejectsButton.onClick.Invoke();

            yield return Until(() => session.Screen == GameScreen.Trial, "Tutorial never transitioned into first trial.");
            AssertPending(TrialState.TRIAL_SETUP);
            yield return Until(() => !trials.Busy, "The first trial never became interactive.");

            Assert.That(kingdom.GetTrial(session), Is.SameAs(building.trials[0]));
            Assert.That(ui.trial.reference.gameObject.activeInHierarchy, Is.True);
            Assert.That(ui.trial.candidate.gameObject.activeInHierarchy, Is.True);
            Assert.That(ui.trial.reference.meshFilter.sharedMesh, Is.SameAs(mesh));
            Assert.That(ui.trial.candidate.meshFilter.sharedMesh, Is.SameAs(mesh));
            Assert.That(ui.trial.servesButton.IsInteractable(), Is.True);
            Assert.That(ui.trial.rejectsButton.IsInteractable(), Is.True);
            Assert.That(session.TotalPoints, Is.Zero, "Tutorial must not award experimental points.");
            Assert.That(session.Streak, Is.Zero, "Tutorial must not modify streak.");
            Assert.That(trials.LastFreezeBeforeRevealTime, Is.LessThanOrEqualTo(trials.LastStimulusRevealTime));
            Assert.That(trials.LastStimulusRevealTime, Is.LessThanOrEqualTo(trials.ResponseTimingOrigin.Value));
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator RenderedTrialKeepsRawAttemptsAndMeasuresOnlyActiveTime()
        {
            trials.restrictVillageBeforeFirstCompletion = false;
            view.candidate.modelCamera.enabled = false;
            StartTrial();
            AssertPending(TrialState.TRIAL_SETUP);
            Assert.That(ReadRecord("first").trials, Is.Empty);

            yield return Until(() => view.servesButton.IsInteractable(), "Controls were not prepared.");
            double initialReveal = Time.realtimeSinceStartupAsDouble;
            yield return null;
            AssertPending(TrialState.TRIAL_SETUP);
            var initial = ReadRecord("first").trials.Single();
            Assert.That(initial.attempts, Is.Empty);
            Assert.That(initial.candidate_index, Is.Zero);
            AssertUtcTimestamp(initial.started_at_utc);
            Assert.That(initial.ended_at_utc, Is.Empty);

            view.candidate.modelCamera.enabled = true;
            yield return Until(() => trials.ResponseTimingOrigin.HasValue, "Both model cameras never rendered.");
            Assert.That(trials.State, Is.EqualTo(TrialState.TRIAL_ACTIVE));
            double firstOrigin = trials.ResponseTimingOrigin.Value;
            Assert.That(firstOrigin, Is.GreaterThanOrEqualTo(initialReveal));
            Assert.That(((RenderTexture)view.reference.surface.texture).IsCreated(), Is.True);
            Assert.That(((RenderTexture)view.candidate.surface.texture).IsCreated(), Is.True);

            double firstBefore = Time.realtimeSinceStartupAsDouble;
            view.rejectsButton.onClick.Invoke();
            double firstAfter = Time.realtimeSinceStartupAsDouble;
            AssertPending(TrialState.FEEDBACK);
            Assert.That(view.feedback.text, Is.EqualTo("Vamos observar mais uma vez."));
            Assert.That(session.Pieces(0), Is.Zero);
            var wrong = ReadRecord("first").trials.Single().attempts.Single();
            Assert.That(wrong.is_correct, Is.False);
            Assert.That(wrong.attempt_index, Is.EqualTo(1));
            AssertRecordedTime(wrong, firstBefore - firstOrigin, firstAfter - firstOrigin);

            yield return Until(() => trials.ResponseTimingOrigin.HasValue, "Retry did not become active.");
            double retryOrigin = trials.ResponseTimingOrigin.Value;
            Assert.That(retryOrigin - firstBefore, Is.GreaterThanOrEqualTo(1.2));
            Assert.That(trials.State, Is.EqualTo(TrialState.TRIAL_ACTIVE));
            var retried = ReadRecord("first").trials.Single();
            Assert.That(retried.trial_id, Is.EqualTo(initial.trial_id));
            Assert.That(retried.started_at_utc, Is.EqualTo(initial.started_at_utc));
            Assert.That(retried.ended_at_utc, Is.Empty);

            yield return new WaitForSecondsRealtime(.12f);
            double pauseBefore = Time.realtimeSinceStartupAsDouble;
            view.visitButton.onClick.Invoke();
            double pauseAfter = Time.realtimeSinceStartupAsDouble;
            Assert.That(session.Paused, Is.True);
            Assert.That(session.Screen, Is.EqualTo(GameScreen.Village));
            Assert.That(trials.Busy, Is.False);
            AssertPending(TrialState.TRIAL_ACTIVE);
            yield return new WaitForSecondsRealtime(.2f);

            view.candidate.modelCamera.enabled = false;
            double resumeBefore = Time.realtimeSinceStartupAsDouble;
            trials.Resume();
            double resumeAfter = Time.realtimeSinceStartupAsDouble;
            Assert.That(session.Paused, Is.False);
            yield return Until(() => view.servesButton.IsInteractable(), "Resume controls were not prepared.");
            yield return new WaitForSecondsRealtime(.15f);
            AssertPending(TrialState.TRIAL_ACTIVE);
            Assert.That(ReadRecord("first").trials.Single().attempts.Count, Is.EqualTo(1));

            view.candidate.modelCamera.enabled = true;
            yield return Until(() => trials.ResponseTimingOrigin.HasValue, "Resume did not render.");
            double resumedOrigin = trials.ResponseTimingOrigin.Value;
            Assert.That(resumedOrigin - resumeAfter, Is.GreaterThanOrEqualTo(.15));

            double lastBefore = Time.realtimeSinceStartupAsDouble;
            view.servesButton.onClick.Invoke();
            double lastAfter = Time.realtimeSinceStartupAsDouble;
            AssertPending(TrialState.FEEDBACK);
            yield return Until(() => trials.State == TrialState.TRIAL_END, "Correct feedback did not finish.");
            AssertPending(TrialState.TRIAL_END);
            Assert.That(session.IsBuilt(0), Is.True);

            var final = ReadRecord("first").trials.Single();
            Assert.That(final.trial_id, Is.EqualTo(initial.trial_id));
            Assert.That(final.status, Is.EqualTo("completed"));
            Assert.That(final.started_at_utc, Is.EqualTo(initial.started_at_utc));
            Assert.That(final.candidate_index, Is.EqualTo(initial.candidate_index));
            AssertUtcTimestamp(final.ended_at_utc);
            Assert.That(final.attempts.Count, Is.EqualTo(2));
            Assert.That(final.attempts[0].response_time_ms, Is.EqualTo(wrong.response_time_ms));
            Assert.That(final.attempts[1].is_correct, Is.True);
            Assert.That(final.attempts[1].attempt_index, Is.EqualTo(2));
            Assert.That(final.attempts[1].streak_after, Is.EqualTo(1));
            Assert.That(final.attempts[1].points_earned, Is.EqualTo(100));
            Assert.That(session.TotalPoints, Is.EqualTo(100));
            Assert.That(final.paused_duration_ms, Is.InRange(
                Milliseconds(resumeBefore - pauseAfter - .001),
                Milliseconds(resumeAfter - pauseBefore + .001)));
            AssertRecordedTime(final.attempts[1],
                pauseBefore - retryOrigin + lastBefore - resumedOrigin,
                pauseAfter - retryOrigin + lastAfter - resumedOrigin);
        }

        [UnityTest]
        public IEnumerator LeavingOrRestartingDiscardsPendingRenderWork()
        {
            view.candidate.modelCamera.enabled = false;
            StartTrial();
            yield return Until(() => view.servesButton.IsInteractable(), "Controls were not prepared.");
            AssertPending(TrialState.TRIAL_SETUP);
            session.Screen = GameScreen.Village;
            ui.Show(session.Screen);
            view.candidate.modelCamera.enabled = true;
            yield return null;
            yield return null;
            AssertPending(TrialState.TRIAL_SETUP);
            Assert.That(view.servesButton.IsInteractable(), Is.False);
            Assert.That(ReadRecord("first").trials.Single().attempts, Is.Empty);

            telemetry.End(Time.realtimeSinceStartupAsDouble);
            InitializeSession("before-restart");
            view.candidate.modelCamera.enabled = false;
            StartTrial();
            yield return Until(() => view.servesButton.IsInteractable(), "Controls were not prepared before restart.");
            AssertPending(TrialState.TRIAL_SETUP);
            telemetry.End(Time.realtimeSinceStartupAsDouble);
            InitializeSession("after-restart");
            view.candidate.modelCamera.enabled = true;
            yield return null;
            yield return null;
            AssertPending(null);
            Assert.That(ReadRecord("after-restart").trials, Is.Empty);
            var beforeRestart = ReadRecord("before-restart").trials.Single();
            Assert.That(beforeRestart.attempts, Is.Empty);
            Assert.That(beforeRestart.status, Is.EqualTo("interrupted"));
            AssertUtcTimestamp(beforeRestart.ended_at_utc);

            StartTrial();
            yield return Until(() => trials.ResponseTimingOrigin.HasValue, "New trial did not render after restart.");
            Assert.That(trials.State, Is.EqualTo(TrialState.TRIAL_ACTIVE));
            Assert.That(ReadRecord("after-restart").trials.Count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TechnicalEventsCloseImmediatelyAndRetryTheSameStimulus()
        {
            StartTrial();
            yield return Until(() => !trials.Busy, "Initial occurrence did not activate.");
            trials.Answer(false);
            var wrong = ReadRecord("first").trials.Single().attempts.Single();

            // These signals are delivered without a frame/Update between changing the sample and sending input.
            focused = false;
            trials.OnApplicationFocus(false);
            windowSize.x += 1;
            frameSeconds = .14;
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.That(ReadRecord("first").trials.Single().status, Is.EqualTo("in_progress"));
            Assert.That(trials.ResponseTimingOrigin, Is.Null);
            Assert.That(view.servesButton.interactable, Is.False);
            focused = true;
            frameSeconds = 0;
            yield return Until(() => !trials.Busy, "Feedback did not recover after focus returned.");

            var original = ReadRecord("first").trials.Single();
            // The controller receives simulated focus changes independently of the Editor window.
            var settings = InputSystem.settings;
            originalBackgroundBehavior = settings.backgroundBehavior;
            originalEditorInputBehavior = settings.editorInputBehaviorInPlayMode;
            inputSettingsChanged = true;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            mouse = InputSystem.AddDevice<Mouse>();
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            yield return Until(() => mouse.leftButton.isPressed, "Synthetic mouse press was not delivered.");
            focused = false;
            frameSeconds = .14;
            windowSize.x += 1;
            trials.Answer(true);
            trials.OnApplicationFocus(false);
            AssertInterrupted(original, 1);
            Assert.That(ReadRecord("first").trials.Single().attempts[0].response_time_ms, Is.EqualTo(wrong.response_time_ms));
            yield return new WaitForSecondsRealtime(.2f);
            AssertPending(TrialState.TRIAL_SETUP);
            Assert.That(view.servesButton.interactable, Is.False);
            Assert.That(ReadRecord("first").trials.Count, Is.EqualTo(1));

            focused = true;
            yield return null;
            AssertPending(TrialState.TRIAL_SETUP);
            frameSeconds = 0;
            yield return new WaitForSecondsRealtime(1.25f);
            AssertPending(TrialState.TRIAL_SETUP);
            Assert.That(view.servesButton.interactable, Is.False);
            Assert.That(ReadRecord("first").trials.Count, Is.EqualTo(1));

            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Until(() => !trials.Busy, "Stable window did not recover.");
            var afterFocus = AssertReplayed(original, 2);

            windowSize.y += 1;
            trials.Answer(true);
            AssertInterrupted(afterFocus, 0);
            yield return Until(() => !trials.Busy, "Window resize did not recover.");
            var afterResize = AssertReplayed(afterFocus, 3);

            frameSeconds = .14;
            trials.Answer(true);
            AssertInterrupted(afterResize, 0);
            frameSeconds = 0;
            yield return Until(() => !trials.Busy, "Slow frame did not recover.");
            var afterSlowFrame = AssertReplayed(afterResize, 4);

            double beforeAnswer = Time.realtimeSinceStartupAsDouble;
            double origin = trials.ResponseTimingOrigin.Value;
            trials.Answer(true);
            var completed = ReadRecord("first").trials.Last();
            Assert.That(completed.trial_id, Is.EqualTo(afterSlowFrame.trial_id));
            Assert.That(completed.status, Is.EqualTo("completed"));
            AssertRecordedTime(completed.attempts.Single(), beforeAnswer - origin,
                Time.realtimeSinceStartupAsDouble - origin);
        }

        [UnityTest]
        public IEnumerator ActiveTimeoutUsesDefaultLimitAndExcludesVoluntaryPause()
        {
            trials.restrictVillageBeforeFirstCompletion = false;
            StartTrial();
            yield return Until(() => !trials.Busy, "Initial occurrence did not activate.");
            var original = ReadRecord("first").trials.Single();
            extraSeconds += 74;
            trials.Pause();
            Assert.That(session.Paused, Is.True);
            extraSeconds += 100;
            focused = false;
            trials.OnApplicationFocus(false);
            yield return null;
            Assert.That(ReadRecord("first").trials.Single().status, Is.EqualTo("in_progress"));
            focused = true;
            trials.Resume();
            yield return Until(() => !trials.Busy, "Pause did not recover.");
            Assert.That(ReadRecord("first").trials.Single().trial_id, Is.EqualTo(original.trial_id));

            extraSeconds += 2;
            trials.Answer(true);
            AssertInterrupted(original, 0);

            // Closing the session while recovery is pending must discard the presentation.
            trials.CancelTrial();
            telemetry.End(Time.realtimeSinceStartupAsDouble + extraSeconds);
            yield return null;
            AssertPending(null);
            Assert.That(ReadRecord("first").trials.Count, Is.EqualTo(1));
            InitializeSession("after-timeout");
            StartTrial();
            yield return Until(() => !trials.Busy, "A new session did not activate.");
            var newSession = ReadRecord("after-timeout").trials.Single();
            Assert.That(newSession.trial_id, Is.Not.EqualTo(original.trial_id));
            Assert.That(newSession.trial_index, Is.EqualTo(1));
            Assert.That(newSession.attempts, Is.Empty);
        }

        void AssertInterrupted(TelemetryTrialRecord previous, int attempts)
        {
            AssertPending(TrialState.TRIAL_SETUP);
            Assert.That(view.servesButton.interactable, Is.False);
            var closed = ReadRecord("first").trials.Last();
            Assert.That(closed.trial_id, Is.EqualTo(previous.trial_id));
            Assert.That(closed.status, Is.EqualTo("interrupted"));
            Assert.That(closed.started_at_utc, Is.EqualTo(previous.started_at_utc));
            Assert.That(closed.candidate_index, Is.EqualTo(previous.candidate_index));
            AssertUtcTimestamp(closed.ended_at_utc);
            Assert.That(closed.attempts.Count, Is.EqualTo(attempts));
            Assert.That(session.Streak, Is.Zero);
            Assert.That(session.TotalPoints, Is.Zero);
            Assert.That(session.CandidateIndex, Is.Zero);
            Assert.That(session.Pieces(0), Is.Zero);
        }

        TelemetryTrialRecord AssertReplayed(TelemetryTrialRecord previous, int count)
        {
            var record = ReadRecord("first");
            Assert.That(record.schema_version, Is.EqualTo("1.0"));
            Assert.That(record.trials.Count, Is.EqualTo(count));
            var replay = record.trials.Last();
            Assert.That(replay.trial_id, Is.Not.EqualTo(previous.trial_id));
            Assert.That(replay.trial_index, Is.EqualTo(count));
            Assert.That(replay.candidate_index, Is.EqualTo(previous.candidate_index));
            AssertUtcTimestamp(replay.started_at_utc);
            Assert.That(replay.started_at_utc, Is.Not.EqualTo(previous.started_at_utc));
            Assert.That(replay.ended_at_utc, Is.Empty);
            Assert.That(replay.model_id, Is.EqualTo(previous.model_id));
            Assert.That(replay.condition, Is.EqualTo(previous.condition));
            Assert.That(replay.rotation_angle_degrees, Is.EqualTo(previous.rotation_angle_degrees));
            Assert.That(replay.rotation_axis, Is.EqualTo(previous.rotation_axis));
            Assert.That(replay.expected_answer, Is.EqualTo(previous.expected_answer));
            Assert.That(replay.attempts, Is.Empty);
            return replay;
        }

        void StartTrial()
        {
            Assert.That(session.StartBuilding(0), Is.True);
            trials.Present(false);
        }

        void AssertPending(TrialState? expected)
        {
            Assert.That(trials.State, Is.EqualTo(expected));
            Assert.That(trials.ResponseTimingOrigin, Is.Null);
            trials.Answer(false);
            trials.Answer(true);
            Assert.That(trials.State, Is.EqualTo(expected));
            Assert.That(trials.ResponseTimingOrigin, Is.Null);
        }

        TelemetrySessionRecord ReadRecord(string directory) => JsonUtility.FromJson<TelemetrySessionRecord>(
            File.ReadAllText(Directory.GetFiles(Path.Combine(dataPath, directory, "Telemetry"), "session_*.json").Single()));

        static IEnumerator Until(Func<bool> condition, string failure)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(condition(), Is.True, failure);
        }

        static void AssertUtcTimestamp(string value) => Assert.That(
            DateTime.TryParseExact(value, "O", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.RoundtripKind, out var timestamp) && timestamp.Kind == DateTimeKind.Utc,
            Is.True, $"Invalid UTC timestamp: {value}");

        static long Milliseconds(double seconds) => (long)Math.Round(seconds * 1000);

        static void AssertRecordedTime(TelemetryAttemptRecord attempt, double lower, double upper) =>
            Assert.That(attempt.response_time_ms, Is.InRange(Milliseconds(lower - .001), Milliseconds(upper + .001)));

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (mouse != null && mouse.added)
                InputSystem.RemoveDevice(mouse);
            if (inputSettingsChanged)
            {
                var settings = InputSystem.settings;
                settings.backgroundBehavior = originalBackgroundBehavior;
                settings.editorInputBehaviorInPlayMode = originalEditorInputBehavior;
                inputSettingsChanged = false;
            }
            telemetry?.End(Time.realtimeSinceStartupAsDouble);
            Object.Destroy(root);
            Object.Destroy(kingdom);
            Object.Destroy(building);
            Object.Destroy(model);
            Object.Destroy(portraits);
            Object.Destroy(mesh);
            yield return null;
            if (Directory.Exists(dataPath))
                Directory.Delete(dataPath, true);
        }

        KingdomDefinition CreateKingdom()
        {
            mesh = new Mesh
            {
                vertices = new[] { Vector3.zero, Vector3.right, Vector3.up },
                triangles = new[] { 0, 1, 2 }
            };
            model = ScriptableObject.CreateInstance<TrialModel>();
            model.referenceMesh = mesh;
            model.mirroredMesh = mesh;
            model.framingRadius = 1;
            building = ScriptableObject.CreateInstance<BuildingDefinition>();
            building.id = "smoke-test";
            building.requiredPieces = 1;
            building.trials = new[] { new TrialDefinition { model = model, structuralMatch = true } };
            kingdom = ScriptableObject.CreateInstance<KingdomDefinition>();
            kingdom.buildings = new[] { building };
            kingdom.firstBuilding = building;
            return kingdom;
        }

        GameUI CreateUI()
        {
            var ui = root.AddComponent<GameUI>();
            ui.canvasRect = ui.frame = (RectTransform)root.transform;
            ui.backdrop = AddUI<Image>(root.transform);
            ui.menu = AddUI<MenuView>(root.transform);
            ui.menu.startButton = CreateButton(ui.menu.transform, 0f);
            ui.tutorialFirst = CreateTutorialView();
            ui.tutorialSecond = CreateTutorialView();
            ui.village = AddUI<VillageHUD>(root.transform);
            ui.observatory = AddUI<ObservatoryView>(root.transform);
            ui.trial = AddUI<TrialView>(root.transform);
            var trial = ui.trial;
            trial.servesButton = CreateButton(trial.transform, -80f);
            trial.rejectsButton = CreateButton(trial.transform, 80f);
            trial.visitButton = CreateButton(trial.transform, 0f);
            trial.buildingName = AddUI<Text>(trial.transform);
            trial.pieceCount = AddUI<Text>(trial.transform);
            trial.feedback = AddUI<Text>(trial.transform);
            trial.candidatePanel = AddUI<Image>(trial.transform);
            trial.progress = Array.Empty<Image>();
            trial.portrait = CreatePortrait(trial.transform);
            trial.reference = CreateModelPresentation(trial.transform);
            trial.candidate = CreateModelPresentation(trial.transform);
            return ui;
        }

        TutorialView CreateTutorialView()
        {
            var view = AddUI<TutorialView>(root.transform);
            view.nextButton = AddUI<Button>(view.transform);
            view.backButton = AddUI<Button>(view.transform);
            view.servesButton = CreateButton(view.transform, 80f);
            view.rejectsButton = CreateButton(view.transform, -80f);
            view.portrait = CreatePortrait(view.transform);
            view.reference = CreateModelPresentation(view.transform);
            view.candidate = CreateModelPresentation(view.transform);
            return view;
        }

        CharacterPortrait CreatePortrait(Transform parent)
        {
            var portrait = AddUI<CharacterPortrait>(parent);
            portrait.figure = (RectTransform)portrait.transform;
            portrait.library = portraits;
            portrait.layers = Array.Empty<Image>();
            return portrait;
        }

        static Button CreateButton(Transform parent, float x)
        {
            var image = AddUI<Image>(parent);
            image.rectTransform.anchoredPosition = new Vector2(x, -75);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            return button;
        }

        static ModelPresentation CreateModelPresentation(Transform parent)
        {
            var presentation = AddUI<ModelPresentation>(parent);
            presentation.surface = presentation.gameObject.AddComponent<RawImage>();
            presentation.rig = new GameObject("Model rig").transform;
            presentation.rig.SetParent(presentation.transform, false);
            var camera = new GameObject("Model camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(presentation.rig, false);
            camera.transform.localPosition = Vector3.back * 5;
            presentation.modelCamera = camera;
            presentation.modelCamera.orthographic = true;
            var shape = new GameObject("Shape", typeof(MeshFilter), typeof(MeshRenderer));
            shape.transform.SetParent(presentation.rig, false);
            presentation.meshFilter = shape.GetComponent<MeshFilter>();
            presentation.meshRenderer = shape.GetComponent<MeshRenderer>();
            presentation.meshRenderer.sharedMaterial = GraphicsSettings.currentRenderPipeline.defaultMaterial;
            return presentation;
        }

        static T AddUI<T>(Transform parent) where T : Component
        {
            var child = new GameObject(typeof(T).Name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            return child.AddComponent<T>();
        }
    }
}
