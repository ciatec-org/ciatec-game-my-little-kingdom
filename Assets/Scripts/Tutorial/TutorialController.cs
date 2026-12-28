using System;
using System.Collections;
using System.Collections.Generic;
using MeuPequenoReino.Core;
using MeuPequenoReino.StimulusBank;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MeuPequenoReino
{
    /// <summary>
    /// Reading-independent 2-screen visual tutorial:
    /// Screen 1: Passive alternating demonstrations (6 cases: MATCH / NON_MATCH x3) with
    ///           minimum-exposure unlocking (1 complete MATCH + 1 complete NON_MATCH with focus intact).
    /// Screen 2: Guided interactive training (compatible + incompatible with reusable spotlight
    ///           and mandatory exact candidate orientation restoration) followed by independent practice.
    /// Strictly isolated from experimental trials, scoring, streaks, progression and telemetry.
    /// </summary>
    public sealed class TutorialController : MonoBehaviour
    {
        public enum Stage
        {
            Inactive,
            NarrativeIntro,
            WorkshopIntro,
            PassiveDemonstrations,
            GuidedCompatible,
            GuidedIncompatible,
            IndependentPractice,
            Completed
        }

        public enum WorkshopIntroSubStep
        {
            None,
            EstablishWorkshop,
            VillagersEnterQueue,
            FirstVillagerApproach,
            RevealStimuli
        }

        public enum GuidedSubStep
        {
            None,
            HighlightReference,
            HighlightCandidate,
            ShowThoughtBubble,
            RecognitionHold,
            RotateDemonstration,
            ExpandForComparison,
            CompareObservation,
            ShowResult,
            RestoreOrientation,
            AwaitGuidedResponse
        }

        public readonly struct DemoCase
        {
            public readonly TrialModel Model;
            public readonly Mesh ReferenceMesh;
            public readonly Mesh MirroredMesh;
            public readonly float FramingRadius;
            public readonly Quaternion ReferenceInitialPose;
            public readonly string StimulusId;
            public readonly string ConfigId;
            public readonly bool IsMatch;
            public readonly float RotationDegrees;
            public readonly Vector3 RotationAxis;

            public Mesh EffectiveReferenceMesh => ReferenceMesh != null ? ReferenceMesh : (Model != null ? Model.referenceMesh : null);
            public Mesh EffectiveCandidateMesh => IsMatch ? EffectiveReferenceMesh : (MirroredMesh != null ? MirroredMesh : (Model != null ? Model.mirroredMesh : null));
            public float EffectiveFramingRadius => FramingRadius > 0.1f ? FramingRadius : (Model != null ? Model.framingRadius : 1f);
            public Quaternion InitialCandidatePose => Quaternion.AngleAxis(RotationDegrees, RotationAxis) * ReferenceInitialPose;
            public Quaternion PoseAtAngle(float angleDeg) => Quaternion.AngleAxis(angleDeg, RotationAxis) * ReferenceInitialPose;
            public bool HasGeometry => EffectiveReferenceMesh != null && EffectiveCandidateMesh != null;

            public DemoCase(TrialModel model, bool isMatch, float rotationDegrees, Vector3 rotationAxis)
            {
                Model = model;
                ReferenceMesh = model != null ? model.referenceMesh : null;
                MirroredMesh = model != null ? model.mirroredMesh : null;
                FramingRadius = model != null ? model.framingRadius : 1f;
                ReferenceInitialPose = Quaternion.identity;
                StimulusId = string.Empty;
                ConfigId = string.Empty;
                IsMatch = isMatch;
                RotationDegrees = rotationDegrees;
                RotationAxis = rotationAxis;
            }

            public DemoCase(ResolvedTrialSpec spec)
            {
                Model = null;
                ReferenceMesh = spec.ReferenceMesh;
                MirroredMesh = spec.MirroredMesh;
                FramingRadius = spec.FramingRadius;
                ReferenceInitialPose = spec.ReferenceInitialRotation;
                StimulusId = spec.StimulusId;
                ConfigId = spec.PresentationConfigId;
                IsMatch = spec.StructuralMatch;
                RotationDegrees = spec.NominalAngleDeg;
                RotationAxis = spec.RotationAxis;
            }
        }

        [Header("Tempos provisórios da Etapa 5 — Introdução in-engine da oficina (segundos)")]
        [SerializeField, Min(0.05f)] public float workshopIntroEstablishSeconds = 0.45f;
        [SerializeField, Min(0.1f)] public float workshopIntroQueueEnterSeconds = 1.05f;
        [SerializeField, Min(0.1f)] public float workshopIntroApproachSeconds = 1.08f;
        [SerializeField, Min(0.05f)] public float workshopIntroStimuliFadeSeconds = 0.45f;

        [Header("Tempos provisórios da Tela 1 — Demonstrações passivas (segundos)")]
        [SerializeField, Min(0.1f)] public float passiveInitialObservationSeconds = 1.6f;
        [SerializeField, Min(0.2f)] public float passiveRotationSeconds = 2.4f;
        [SerializeField, Min(0.1f)] public float passiveFinalObservationSeconds = 1.4f;
        [SerializeField, Min(0.1f)] public float passiveResultDisplaySeconds = 1.8f;
        [SerializeField, Min(0.05f)] public float passiveTransitionSeconds = 0.6f;

        [Header("Tempos provisórios da Tela 2 — Treino guiado e prática (segundos)")]
        [SerializeField, Min(0.1f)] public float guidedFocusSeconds = 1.6f;
        [SerializeField, Min(0.05f)] public float guidedBubbleFadeInSeconds = 0.28f;
        [SerializeField, Min(0.1f)] public float guidedRecognitionHoldSeconds = 1.5f;
        [SerializeField, Min(0.2f)] public float guidedRotationSeconds = 2.2f;
        [SerializeField, Min(0.05f)] public float guidedAlignedHoldSeconds = 0.40f;
        [SerializeField, Min(0.05f)] public float guidedExpandSeconds = 0.45f;
        [SerializeField, Min(0.1f)] public float guidedCompareObservationSeconds = 1.0f;
        [SerializeField, Min(0.1f)] public float guidedResultDisplaySeconds = 1.5f;
        [SerializeField, Min(0.05f)] public float guidedBubbleFadeOutSeconds = 0.22f;
        [SerializeField, Min(0.1f)] public float guidedRestoreHoldSeconds = 0.70f;
        [SerializeField, Min(0.1f)] public float practiceFeedbackSeconds = 1.2f;

        private GameUI ui;
        private TrialModel fallbackModel;
        private Action completed;
        private bool bound;

        private readonly List<DemoCase> passiveCases = new();
        private DemoCase guidedCompatibleCase;
        private DemoCase guidedIncompatibleCase;
        private DemoCase independentPracticeCase;

        private bool completedCompatibleDemo;
        private bool completedIncompatibleDemo;
        private bool waitingForGuidedClick;
        private bool guidedExpectedServes;
        private bool guidedClickSatisfied;
        private bool awaitingPracticeAnswer;
        private bool resolvingPracticeFeedback;
        private bool workshopIntroProceedRequested;
        private bool waitForWorkshopIntroKeyRelease;

        internal Func<bool> ReadFocused { get; set; } = () => Application.isFocused;

        public Stage CurrentStage { get; private set; } = Stage.Inactive;
        public bool WasSkipped { get; private set; }
        public WorkshopIntroSubStep CurrentWorkshopIntroStep { get; private set; } = WorkshopIntroSubStep.None;
        public GuidedSubStep CurrentGuidedStep { get; private set; } = GuidedSubStep.None;
        public int CurrentIntroCardIndex => ui?.tutorialFirst?.narrativeIntro != null && CurrentStage == Stage.NarrativeIntro
            ? ui.tutorialFirst.narrativeIntro.CurrentCardIndex
            : -1;
        public int CurrentPassiveDemoIndex { get; private set; } = -1;
        public bool CompletedCompatibleDemo => completedCompatibleDemo;
        public bool CompletedIncompatibleDemo => completedIncompatibleDemo;
        public bool AdvanceUnlocked => completedCompatibleDemo && completedIncompatibleDemo;
        public int PassiveCaseCount => passiveCases.Count;
        public Quaternion LastGuidedInitialPose { get; private set; } = Quaternion.identity;
        public Quaternion LastRestoredCandidatePose { get; private set; } = Quaternion.identity;
        public bool IndependentPracticeExpectedServes => independentPracticeCase.IsMatch;
        public int IndependentPracticeAttempts { get; private set; }
        public int IndependentPracticeWrongAttempts { get; private set; }

        public DemoCase GetPassiveCase(int index) => passiveCases[index];
        public DemoCase GuidedCompatibleCase => guidedCompatibleCase;
        public DemoCase GuidedIncompatibleCase => guidedIncompatibleCase;
        public DemoCase IndependentPracticeCase => independentPracticeCase;

        /// <summary>
        /// Initializes tutorial using validated low-complexity E4 TRAIN configurations from KingdomDefinition's
        /// StimulusBank when available, falling back to TrialModel pool for isolated unit/smoke tests.
        /// </summary>
        public void Initialize(GameUI gameUI, KingdomDefinition kingdom, Action onCompleted, ResolvedTrialSpec[] preResolvedCases = null)
        {
            if (preResolvedCases != null && preResolvedCases.Length >= 9)
            {
                InitializeWithResolvedCases(gameUI, preResolvedCases, onCompleted);
                return;
            }

            if (kingdom != null && kingdom.UsesStimulusBank)
            {
                var selector = new DeterministicStimulusSelector();
                var resolved = selector.SelectTutorialCases(kingdom.stimulusBank, kingdom.stimulusSelectionSeed, new HashSet<string>(StringComparer.Ordinal));
                InitializeWithResolvedCases(gameUI, resolved, onCompleted);
                return;
            }

            var models = CollectDistinctModels(kingdom);
            var primary = models.Count > 0 ? models[0] : (kingdom != null && kingdom.firstBuilding != null && kingdom.firstBuilding.trials.Length > 0 ? kingdom.firstBuilding.trials[0].model : null);
            InitializeInternal(gameUI, primary, models, onCompleted);
        }

        public void ApplyResolvedTutorialCases(ResolvedTrialSpec[] cases)
        {
            if (cases == null || cases.Length < 9)
                return;
            passiveCases.Clear();
            for (int i = 0; i < 6; i++)
                passiveCases.Add(new DemoCase(cases[i]));
            guidedCompatibleCase = new DemoCase(cases[6]);
            guidedIncompatibleCase = new DemoCase(cases[7]);
            independentPracticeCase = new DemoCase(cases[8]);
        }

        private void InitializeWithResolvedCases(GameUI gameUI, ResolvedTrialSpec[] cases, Action onCompleted)
        {
            ui = gameUI;
            fallbackModel = null;
            completed = onCompleted;
            ApplyResolvedTutorialCases(cases);
            BindButtonsOnce();
        }

        /// <summary>
        /// Backward-compatible single-model overload (used by isolated unit/smoke tests).
        /// </summary>
        public void Initialize(GameUI gameUI, TrialModel firstModel, Action onCompleted)
        {
            var list = new List<TrialModel>();
            if (firstModel != null)
                list.Add(firstModel);
            InitializeInternal(gameUI, firstModel, list, onCompleted);
        }

        private void InitializeInternal(GameUI gameUI, TrialModel primaryModel, List<TrialModel> availableModels, Action onCompleted)
        {
            ui = gameUI;
            fallbackModel = primaryModel;
            completed = onCompleted;

            BuildTutorialCases(availableModels, primaryModel);
            BindButtonsOnce();
        }

        private void BindButtonsOnce()
        {
            if (bound)
                return;
            bound = true;

            if (ui.tutorialFirst != null)
            {
                if (ui.tutorialFirst.nextButton != null)
                    ui.tutorialFirst.nextButton.onClick.AddListener(OnPassiveAdvanceClicked);
                if (ui.tutorialFirst.skipButton != null)
                    ui.tutorialFirst.skipButton.onClick.AddListener(SkipTutorial);
                if (ui.tutorialFirst.narrativeIntro != null)
                {
                    ui.tutorialFirst.narrativeIntro.OnAdvanceRequested = OnIntroAdvanceRequested;
                    ui.tutorialFirst.narrativeIntro.OnSkipRequested = SkipTutorial;
                }
            }

            if (ui.tutorialSecond != null)
            {
                if (ui.tutorialSecond.skipButton != null)
                    ui.tutorialSecond.skipButton.onClick.AddListener(SkipTutorial);
                if (ui.tutorialSecond.servesButton != null)
                    ui.tutorialSecond.servesButton.onClick.AddListener(() => OnSecondScreenResponse(true));
                if (ui.tutorialSecond.rejectsButton != null)
                    ui.tutorialSecond.rejectsButton.onClick.AddListener(() => OnSecondScreenResponse(false));
                // Legacy fallback: only active if a test prefab has nextButton but no response buttons.
                if (ui.tutorialSecond.servesButton == null && ui.tutorialSecond.rejectsButton == null && ui.tutorialSecond.nextButton != null)
                    ui.tutorialSecond.nextButton.onClick.AddListener(FinishTutorial);
            }
        }

        private void BuildTutorialCases(List<TrialModel> pool, TrialModel fallback)
        {
            passiveCases.Clear();
            TrialModel Pick(int idx) => pool != null && pool.Count > 0 ? pool[idx % pool.Count] : fallback;

            // Six alternating passive demonstrations: MATCH -> NON_MATCH -> MATCH -> NON_MATCH -> MATCH -> NON_MATCH
            // Using visually clear chiral models and clear rotation angles around Y/Z/X.
            passiveCases.Add(new DemoCase(Pick(0), true, 120f, Vector3.up));
            passiveCases.Add(new DemoCase(Pick(1), false, 120f, Vector3.up));
            passiveCases.Add(new DemoCase(Pick(2), true, 135f, Vector3.forward));
            passiveCases.Add(new DemoCase(Pick(3), false, 90f, Vector3.right));
            passiveCases.Add(new DemoCase(Pick(4), true, 90f, Vector3.up));
            passiveCases.Add(new DemoCase(Pick(5), false, 90f, Vector3.right));

            // Screen 2: Guided compatible, guided incompatible, and independent practice (distinct models when pool >= 9).
            guidedCompatibleCase = new DemoCase(Pick(6), true, 120f, Vector3.up);
            guidedIncompatibleCase = new DemoCase(Pick(7), false, 120f, Vector3.up);
            independentPracticeCase = new DemoCase(Pick(8), true, 90f, Vector3.up);
        }

        private static List<TrialModel> CollectDistinctModels(KingdomDefinition kingdom)
        {
            var result = new List<TrialModel>();
            if (kingdom == null || kingdom.buildings == null)
                return result;

            var seen = new HashSet<int>();
            // Prefer clear 8-10 cube chiral polycubes from existing validated assets without modifying them.
            foreach (var b in kingdom.buildings)
            {
                if (b == null || b.trials == null)
                    continue;
                foreach (var t in b.trials)
                {
                    if (t.model != null && seen.Add(t.model.modelId))
                        result.Add(t.model);
                }
            }
            return result;
        }

        public void Play()
        {
            StopAllCoroutines();
            WasSkipped = false;
            CurrentWorkshopIntroStep = WorkshopIntroSubStep.None;
            CurrentGuidedStep = GuidedSubStep.None;
            CurrentPassiveDemoIndex = -1;
            completedCompatibleDemo = false;
            completedIncompatibleDemo = false;
            waitingForGuidedClick = false;
            guidedClickSatisfied = false;
            awaitingPracticeAnswer = false;
            resolvingPracticeFeedback = false;
            workshopIntroProceedRequested = false;
            waitForWorkshopIntroKeyRelease = false;
            IndependentPracticeAttempts = 0;
            IndependentPracticeWrongAttempts = 0;

            ui.Show(GameScreen.Tutorial, 0);
            if (ui.tutorialSecond != null)
                ui.tutorialSecond.HideSpotlightImmediate();

            var view = ui.tutorialFirst;
            view.SyncEnvironmentImmediate();
            if (view.environment != null)
                view.environment.SetExternalFreeze(true);
            view.HideSpotlightImmediate();
            view.ShowResultSymbol(null);
            view.SetAdvanceButtonAvailable(false);
            view.SetSkipButtonAvailable(true);
            if (ui.tutorialSecond != null)
                ui.tutorialSecond.SetSkipButtonAvailable(true);

            if (view.narrativeIntro != null)
            {
                // Prepare the actual underlying workshop cleanly for the continuous Stage 5 entrance
                // (stimuli hidden, FIFO session identities ready, villagers waiting behind the doorway).
                view.SetStimuliRevealAlpha(0f, false);
                if (view.villagerQueue != null)
                {
                    view.villagerQueue.ResetForNewSession();
                    view.villagerQueue.SetIntroHidden();
                }
                if (view.portrait != null)
                    view.portrait.HideImmediate();

                CurrentStage = Stage.NarrativeIntro;
                var bubbleModel = passiveCases.Count > 0 ? passiveCases[0].Model : fallbackModel;
                view.narrativeIntro.ShowCard(0, bubbleModel);
                return;
            }

            view.SetStimuliRevealAlpha(1f, true);
            if (view.villagerQueue != null)
            {
                view.villagerQueue.EnsurePopulated();
                if (view.portrait != null)
                    view.portrait.PresentAppearance(view.villagerQueue.ActiveIdentity, false, Color.white);
            }
            else if (view.portrait != null)
            {
                view.portrait.Present(19, false);
            }

            StartPassiveDemonstrations(preservePresentedWorkshop: false);
        }

        private void OnIntroAdvanceRequested()
        {
            if (CurrentStage != Stage.NarrativeIntro || ui?.tutorialFirst?.narrativeIntro == null)
                return;

            var intro = ui.tutorialFirst.narrativeIntro;
            int nextIndex = intro.CurrentCardIndex + 1;
            if (nextIndex < intro.CardCount)
            {
                var bubbleModel = passiveCases.Count > 0 ? passiveCases[0].Model : fallbackModel;
                intro.ShowCard(nextIndex, bubbleModel);
                return;
            }

            intro.Hide();
            StartWorkshopIntro();
        }

        private void StartWorkshopIntro()
        {
            StopAllCoroutines();
            CurrentStage = Stage.WorkshopIntro;
            CurrentWorkshopIntroStep = WorkshopIntroSubStep.EstablishWorkshop;
            workshopIntroProceedRequested = false;
            waitForWorkshopIntroKeyRelease = UIKeyboardNavigator.IsAnyConfirmKeyPressed();
            StartCoroutine(RunWorkshopIntroSequence());
        }

        private IEnumerator RunWorkshopIntroSequence()
        {
            var view = ui.tutorialFirst;
            if (view == null)
            {
                StartPassiveDemonstrations(preservePresentedWorkshop: false);
                yield break;
            }

            if (view.narrativeIntro != null)
                view.narrativeIntro.Hide();
            view.ShowResultSymbol(null);
            view.SetStimuliRevealAlpha(0f, false);

            // Allow environmental lighting & villager motion during the non-measured in-engine entrance.
            view.SyncEnvironmentImmediate();
            if (view.environment != null)
                view.environment.SetExternalFreeze(false);

            VillagerAppearance firstVillager = default;
            Color frontTint = Color.white;
            if (view.villagerQueue != null)
            {
                view.villagerQueue.EnsurePopulated();
                view.villagerQueue.SetFrozen(false);
                view.villagerQueue.SetIntroHidden();
                firstVillager = view.villagerQueue.ActiveIdentity;
                frontTint = view.villagerQueue.FrontWaitingTint;
            }
            if (view.portrait != null)
                view.portrait.HideImmediate();

            // Expose the golden advance arrow immediately (mouse + keyboard) so the child can
            // proceed at any time without mandatory waiting while avoiding held-key accidental skips.
            view.SetAdvanceButtonAvailable(true, selectWhenShown: true);

            // A. Workshop establishment (actual doorway, window, 130% counter, no stimuli yet)
            CurrentWorkshopIntroStep = WorkshopIntroSubStep.EstablishWorkshop;
            yield return WaitWorkshopIntroSegment(workshopIntroEstablishSeconds);

            // B. Villagers emerge through the actual doorway into the approved single-file queue
            if (!workshopIntroProceedRequested)
            {
                CurrentWorkshopIntroStep = WorkshopIntroSubStep.VillagersEnterQueue;
                float enterDur = Mathf.Max(0.1f, workshopIntroQueueEnterSeconds);
                float elapsed = 0f;
                Vector2 spawnPos = view.villagerQueue != null ? view.villagerQueue.doorwaySpawnPosition : new Vector2(-194f, 126f);
                float spawnScale = view.villagerQueue != null ? view.villagerQueue.doorwaySpawnScale : 0.59f;
                Vector2 queueFrontPos = view.portrait != null ? view.portrait.arrivalStartPosition : new Vector2(-102f, 94f);
                float queueFrontScale = view.portrait != null ? view.portrait.arrivalStartScale : 0.86f;
                Color doorwayTint = new Color(frontTint.r * 0.45f, frontTint.g * 0.45f, frontTint.b * 0.45f, 1f);

                while (elapsed < enterDur && !workshopIntroProceedRequested)
                {
                    UpdateWorkshopIntroKeyGuard();
                    elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                    float t = Mathf.Clamp01(elapsed / enterDur);
                    int walkFrame = t >= 1f ? 0 : 1 + Mathf.FloorToInt(elapsed / 0.135f) % 6;

                    if (view.portrait != null && firstVillager.IdentityId > 0)
                    {
                        view.portrait.PresentWorkshopIntroWalk(
                            firstVillager,
                            spawnPos,
                            queueFrontPos,
                            spawnScale,
                            queueFrontScale,
                            doorwayTint,
                            frontTint,
                            t,
                            walkFrame);
                    }

                    if (view.villagerQueue != null)
                        view.villagerQueue.ApplyIntroQueueFormation(t, walkFrame);

                    yield return null;
                }
            }

            // C. First villager approaches the counter (exact persistent FIFO identity preserved!)
            bool naturalApproachCompleted = false;
            if (!workshopIntroProceedRequested)
            {
                CurrentWorkshopIntroStep = WorkshopIntroSubStep.FirstVillagerApproach;
                if (view.portrait != null && firstVillager.IdentityId > 0)
                    view.portrait.PresentAppearance(firstVillager, animateArrival: true, frontTint);
                if (view.villagerQueue != null)
                    view.villagerQueue.BeginIntroApproachAdvance();

                float approachDur = Mathf.Max(0.1f, workshopIntroApproachSeconds);
                float elapsed = 0f;
                while (elapsed < approachDur && !workshopIntroProceedRequested)
                {
                    UpdateWorkshopIntroKeyGuard();
                    elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                    bool portraitDone = view.portrait == null || view.portrait.HasArrived;
                    bool queueDone = view.villagerQueue == null || !view.villagerQueue.IsAdvancing;
                    if (portraitDone && queueDone)
                    {
                        naturalApproachCompleted = true;
                        break;
                    }
                    yield return null;
                }
            }

            // Settle villagers cleanly at the counter and waiting slots without regenerating identities
            if (view.portrait != null && firstVillager.IdentityId > 0)
            {
                if (!naturalApproachCompleted && view.portrait.LifecycleState != CharacterPortrait.PortraitLifecycleState.AtCounter)
                    view.portrait.PresentAppearance(firstVillager, animateArrival: false, Color.white);
                view.portrait.SetFrozen(true);
            }
            if (view.villagerQueue != null)
                view.villagerQueue.SetFrozen(true);
            if (view.environment != null)
                view.environment.SetExternalFreeze(true);

            // Hide advance arrow now as we enter the passive tutorial (re-unlocked after 1 MATCH + 1 NON_MATCH)
            view.SetAdvanceButtonAvailable(false);

            // D. Smooth stationary reveal of MODELO and PEÇA panels in their definitive positions
            CurrentWorkshopIntroStep = WorkshopIntroSubStep.RevealStimuli;
            if (passiveCases.Count > 0 && view.reference != null && view.candidate != null)
            {
                var firstDemo = passiveCases[0];
                view.reference.Present(firstDemo.EffectiveReferenceMesh, firstDemo.EffectiveFramingRadius, firstDemo.ReferenceInitialPose);
                view.candidate.Present(firstDemo.EffectiveCandidateMesh, firstDemo.EffectiveFramingRadius, firstDemo.InitialCandidatePose);
            }

            view.SetStimuliRevealAlpha(0f, true);
            float fadeDur = Mathf.Max(0.05f, workshopIntroStimuliFadeSeconds);
            float fadeElapsed = 0f;
            while (fadeElapsed < fadeDur)
            {
                fadeElapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                view.SetStimuliRevealAlpha(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fadeElapsed / fadeDur)), true);
                yield return null;
            }
            view.SetStimuliRevealAlpha(1f, true);

            // E. Seamless handoff directly into PassiveDemonstrations on the exact same workshop hierarchy
            CurrentWorkshopIntroStep = WorkshopIntroSubStep.None;
            StartPassiveDemonstrations(preservePresentedWorkshop: true);
        }

        private IEnumerator WaitWorkshopIntroSegment(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds && !workshopIntroProceedRequested)
            {
                UpdateWorkshopIntroKeyGuard();
                elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                yield return null;
            }
        }

        private void UpdateWorkshopIntroKeyGuard()
        {
            if (waitForWorkshopIntroKeyRelease && !UIKeyboardNavigator.IsAnyConfirmKeyPressed())
                waitForWorkshopIntroKeyRelease = false;
        }

        private void StartPassiveDemonstrations(bool preservePresentedWorkshop)
        {
            StopAllCoroutines();
            CurrentStage = Stage.PassiveDemonstrations;
            CurrentWorkshopIntroStep = WorkshopIntroSubStep.None;
            var view = ui.tutorialFirst;
            if (view.narrativeIntro != null)
                view.narrativeIntro.Hide();
            if (view.environment != null)
                view.environment.SetExternalFreeze(true);
            view.SetStimuliRevealAlpha(1f, true);
            view.ShowResultSymbol(null);
            view.SetAdvanceButtonAvailable(false);
            view.SetSkipButtonAvailable(true);
            if (!preservePresentedWorkshop && view.villagerQueue != null)
            {
                view.villagerQueue.EnsurePopulated();
                view.villagerQueue.SetFrozen(true);
                if (view.portrait != null && !view.portrait.HasAppearance)
                    view.portrait.PresentAppearance(view.villagerQueue.ActiveIdentity, false, Color.white);
            }
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(view.gameObject);
            StartCoroutine(RunPassiveDemonstrations(preservePresentedWorkshop));
        }

        public void CancelTutorial()
        {
            StopAllCoroutines();
            CurrentStage = Stage.Inactive;
            CurrentWorkshopIntroStep = WorkshopIntroSubStep.None;
            CurrentGuidedStep = GuidedSubStep.None;
            waitingForGuidedClick = false;
            awaitingPracticeAnswer = false;
            resolvingPracticeFeedback = false;
            workshopIntroProceedRequested = false;
            waitForWorkshopIntroKeyRelease = false;
            if (ui != null)
            {
                if (ui.tutorialFirst != null)
                {
                    if (ui.tutorialFirst.narrativeIntro != null)
                        ui.tutorialFirst.narrativeIntro.Hide();
                    ui.tutorialFirst.SetStimuliRevealAlpha(1f, true);
                    ui.tutorialFirst.HideSpotlightImmediate();
                    ui.tutorialFirst.SetSkipButtonAvailable(false);
                }
                if (ui.tutorialSecond != null)
                {
                    ui.tutorialSecond.HideSpotlightImmediate();
                    ui.tutorialSecond.SetSkipButtonAvailable(false);
                }
            }
        }

        private void OnDisable() => CancelTutorial();

        private IEnumerator RunPassiveDemonstrations(bool firstCaseAlreadyPresented = false)
        {
            var view = ui.tutorialFirst;
            int index = 0;

            while (CurrentStage == Stage.PassiveDemonstrations && view != null && view.gameObject.activeInHierarchy)
            {
                if (passiveCases.Count == 0)
                    yield break;

                CurrentPassiveDemoIndex = index;
                var demo = passiveCases[index];

                view.ShowResultSymbol(null);
                if (!firstCaseAlreadyPresented || index != 0)
                {
                    view.reference.Present(demo.EffectiveReferenceMesh, demo.EffectiveFramingRadius, demo.ReferenceInitialPose);
                    view.candidate.Present(demo.EffectiveCandidateMesh, demo.EffectiveFramingRadius, demo.InitialCandidatePose);
                }
                firstCaseAlreadyPresented = false;
                if (view.environment != null)
                    view.environment.SetExternalFreeze(true);

                // Wait if application is currently unfocused before starting this demonstration.
                while (!ReadFocused())
                    yield return null;

                bool interrupted = false;

                // 1. Initial observation
                yield return WaitFocusedUnscaled(passiveInitialObservationSeconds, () => interrupted = true);
                if (interrupted)
                {
                    yield return WaitUntilFocusedAgain();
                    continue; // Restart same example; do NOT count as presented!
                }

                // 2. Smooth rigid rotation (no morphing/deforming)
                float elapsed = 0f;
                float rotDuration = Mathf.Max(0.15f, passiveRotationSeconds);
                while (elapsed < rotDuration)
                {
                    if (!ReadFocused())
                    {
                        interrupted = true;
                        break;
                    }
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / rotDuration));
                    float angle = Mathf.Lerp(demo.RotationDegrees, 0f, t);
                    view.candidate.SetPose(demo.PoseAtAngle(angle));
                    yield return null;
                }
                if (interrupted)
                {
                    yield return WaitUntilFocusedAgain();
                    continue;
                }
                view.candidate.SetPose(demo.ReferenceInitialPose);

                // 3. Final observation
                yield return WaitFocusedUnscaled(passiveFinalObservationSeconds, () => interrupted = true);
                if (interrupted)
                {
                    yield return WaitUntilFocusedAgain();
                    continue;
                }

                // 4. Large green checkmark (MATCH) or red X (NON_MATCH)
                view.ShowResultSymbol(demo.IsMatch);
                yield return WaitFocusedUnscaled(passiveResultDisplaySeconds, () => interrupted = true);
                if (interrupted)
                {
                    view.ShowResultSymbol(null);
                    yield return WaitUntilFocusedAgain();
                    continue;
                }

                // Demonstration completed uninterrupted with focus intact!
                bool wasUnlocked = AdvanceUnlocked;
                if (demo.IsMatch)
                    completedCompatibleDemo = true;
                else
                    completedIncompatibleDemo = true;

                if (!wasUnlocked && AdvanceUnlocked)
                    view.SetAdvanceButtonAvailable(true, selectWhenShown: true);

                // 5. Calm transition to next example (looping after #6 if child hasn't advanced)
                view.ShowResultSymbol(null);
                yield return WaitFocusedUnscaled(passiveTransitionSeconds, () => interrupted = true);
                if (interrupted)
                    yield return WaitUntilFocusedAgain();

                index = (index + 1) % passiveCases.Count;
            }
        }

        private void OnPassiveAdvanceClicked()
        {
            if (CurrentStage == Stage.WorkshopIntro)
            {
                UpdateWorkshopIntroKeyGuard();
                if (!waitForWorkshopIntroKeyRelease)
                    workshopIntroProceedRequested = true;
                return;
            }

            if (CurrentStage != Stage.PassiveDemonstrations || !AdvanceUnlocked)
                return;

            StopAllCoroutines();
            if (ui.tutorialFirst != null)
            {
                ui.tutorialFirst.ShowResultSymbol(null);
                if (ui.tutorialFirst.environment != null)
                    ui.tutorialFirst.environment.SetExternalFreeze(false);
            }

            StartSecondScreen();
        }

        private void StartSecondScreen()
        {
            var previousQueue = ui.tutorialFirst != null ? ui.tutorialFirst.villagerQueue : null;
            ui.Show(GameScreen.Tutorial, 1);
            var view = ui.tutorialSecond;
            view.SyncEnvironmentImmediate();
            view.SetStimuliRevealAlpha(1f, true);
            view.ShowResultSymbol(null);
            view.SetAdvanceButtonAvailable(false);
            view.SetSkipButtonAvailable(true);
            if (view.backButton != null)
                view.backButton.gameObject.SetActive(false);
            if (view.villagerQueue != null)
            {
                if (previousQueue != null)
                    view.villagerQueue.CopyStateFrom(previousQueue);
                else
                    view.villagerQueue.EnsurePopulated();
                view.villagerQueue.SetFrozen(true);
            }
            if (view.portrait != null)
            {
                if (view.villagerQueue != null && view.villagerQueue.ActiveIdentity.IdentityId > 0)
                {
                    view.portrait.PresentAppearance(view.villagerQueue.ActiveIdentity, false, Color.white);
                    view.portrait.SetFrozen(true);
                }
                else
                {
                    view.portrait.Present(23, false);
                }
            }

            // Fallback for minimal test prefabs that do not have response buttons wired.
            if (view.servesButton == null || view.rejectsButton == null)
            {
                CurrentStage = Stage.IndependentPractice;
                view.reference.Present(independentPracticeCase.EffectiveReferenceMesh, independentPracticeCase.EffectiveFramingRadius, independentPracticeCase.ReferenceInitialPose);
                view.candidate.Present(independentPracticeCase.EffectiveCandidateMesh, independentPracticeCase.EffectiveFramingRadius, independentPracticeCase.InitialCandidatePose);
                return;
            }

            StartCoroutine(RunGuidedAndPracticeSequence());
        }

        private IEnumerator RunGuidedAndPracticeSequence()
        {
            var view = ui.tutorialSecond;
            if (view.environment != null)
                view.environment.SetExternalFreeze(true);

            // Exercise 1: Guided compatible (MATCH -> right green checkmark button)
            CurrentStage = Stage.GuidedCompatible;
            yield return RunSingleGuidedExercise(view, guidedCompatibleCase, expectedServes: true);
            if (CurrentStage != Stage.GuidedCompatible)
                yield break;

            // Exercise 2: Guided incompatible (NON_MATCH -> left red X button)
            CurrentStage = Stage.GuidedIncompatible;
            yield return RunSingleGuidedExercise(view, guidedIncompatibleCase, expectedServes: false);
            if (CurrentStage != Stage.GuidedIncompatible)
                yield break;

            // Exercise 3: Independent practice (NO spotlight, NO auto-rotation, BOTH buttons enabled)
            BeginIndependentPractice(view);
        }

        private IEnumerator RunSingleGuidedExercise(TutorialView view, DemoCase demo, bool expectedServes)
        {
            Quaternion initialPose = demo.InitialCandidatePose;
            LastGuidedInitialPose = initialPose;
            waitingForGuidedClick = false;
            guidedClickSatisfied = false;
            guidedExpectedServes = expectedServes;

            view.ShowResultSymbol(null);
            view.SetResponseButtons(false, false, null);
            if (view.candidatePanel != null)
                view.candidatePanel.color = new Color32(241, 230, 200, 255);

            view.reference.Present(demo.EffectiveReferenceMesh, demo.EffectiveFramingRadius, demo.ReferenceInitialPose);
            view.candidate.Present(demo.EffectiveCandidateMesh, demo.EffectiveFramingRadius, initialPose);

            RectTransform refRect = view.referenceFocusFrame != null ? view.referenceFocusFrame : view.reference.surface.rectTransform;
            RectTransform candRect = view.candidateFocusFrame != null ? view.candidateFocusFrame : view.candidate.surface.rectTransform;
            var expectedButton = expectedServes ? view.servesButton : view.rejectsButton;

            // STEP A — Highlight Reference
            CurrentGuidedStep = GuidedSubStep.HighlightReference;
            if (view.spotlight != null)
                view.spotlight.FocusTarget(refRect, TutorialSpotlightOverlay.HoleShape.RoundedRect, new Vector2(22f, 22f), null, snap: CurrentStage == Stage.GuidedCompatible);
            yield return WaitUnscaled(guidedFocusSeconds);

            // STEP B — Highlight Candidate
            CurrentGuidedStep = GuidedSubStep.HighlightCandidate;
            if (view.spotlight != null)
                view.spotlight.FocusTarget(candRect, TutorialSpotlightOverlay.HoleShape.RoundedRect, new Vector2(22f, 22f), null);
            yield return WaitUnscaled(guidedFocusSeconds);

            // PHASE B — Thought Bubble Appearance (anchored directly above PEÇA; exact candidate copy at initialPose)
            bool useThoughtBubble = view.thoughtBubbleRoot != null && view.thoughtBubbleCandidate != null && demo.HasGeometry;
            if (useThoughtBubble)
            {
                CurrentGuidedStep = GuidedSubStep.ShowThoughtBubble;
                view.ShowGuidedThoughtBubble(demo.EffectiveCandidateMesh, demo.EffectiveFramingRadius, initialPose, initialAlpha: 0f);
                if (view.spotlight != null)
                {
                    // Illuminate ONLY MODELO + PEÇA + ThoughtBubble (never doorway/window/villagers!).
                    view.spotlight.FocusTargets(refRect, candRect, view.thoughtBubbleRect,
                        TutorialSpotlightOverlay.HoleShape.RoundedRect, new Vector2(24f, 18f));
                }

                float fadeElapsed = 0f;
                float fadeDur = Mathf.Max(0.05f, guidedBubbleFadeInSeconds);
                while (fadeElapsed < fadeDur)
                {
                    fadeElapsed += Time.unscaledDeltaTime;
                    view.SetGuidedThoughtBubbleAlpha(Mathf.Clamp01(fadeElapsed / fadeDur));
                    view.PositionThoughtBubbleRelativeToCandidate();
                    yield return null;
                }
                view.SetGuidedThoughtBubbleAlpha(1f);

                // PHASE C — Mandatory Stationary Recognition Hold (~1.5s AFTER full visibility!)
                // Imagined copy stays 100% stationary at exact initialPose so child recognizes identity with PEÇA.
                CurrentGuidedStep = GuidedSubStep.RecognitionHold;
                view.SetGuidedThoughtBubblePose(initialPose);
                yield return WaitUnscaled(guidedRecognitionHoldSeconds);
            }
            else if (view.spotlight != null)
            {
                view.spotlight.FocusTargets(refRect, candRect, TutorialSpotlightOverlay.HoleShape.RoundedRect, new Vector2(26f, 22f));
            }

            // PHASE B — Mental Rotation Demonstration (ONLY imagined copy rotates; physical MODELO & PEÇA stay 100% STATIONARY!)
            CurrentGuidedStep = GuidedSubStep.RotateDemonstration;
            float elapsed = 0f;
            float rotDuration = Mathf.Max(0.15f, guidedRotationSeconds);
            while (elapsed < rotDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / rotDuration));
                float angle = Mathf.Lerp(demo.RotationDegrees, 0f, t);
                if (useThoughtBubble)
                    view.SetGuidedThoughtBubblePose(demo.PoseAtAngle(angle));
                else
                    view.candidate.SetPose(demo.PoseAtAngle(angle));
                yield return null;
            }
            if (useThoughtBubble)
                view.SetGuidedThoughtBubblePose(demo.ReferenceInitialPose);
            else
                view.candidate.SetPose(demo.ReferenceInitialPose);
            yield return WaitUnscaled(guidedAlignedHoldSeconds);

            // PHASE C — Mental Comparison (expand bubble horizontally, introduce exact imagined reference on the left
            // and keep rotated imagined candidate on the right; observe side-by-side BEFORE showing result symbol!)
            if (useThoughtBubble)
            {
                CurrentGuidedStep = GuidedSubStep.ExpandForComparison;
                view.PrepareGuidedThoughtComparisonReference(demo.EffectiveReferenceMesh, demo.EffectiveFramingRadius, demo.ReferenceInitialPose);
                float expElapsed = 0f;
                float expDur = Mathf.Max(0.05f, guidedExpandSeconds);
                while (expElapsed < expDur)
                {
                    expElapsed += Time.unscaledDeltaTime;
                    view.SetGuidedThoughtBubbleExpansion(Mathf.Clamp01(expElapsed / expDur));
                    yield return null;
                }
                view.SetGuidedThoughtBubbleExpansion(1f);

                CurrentGuidedStep = GuidedSubStep.CompareObservation;
                yield return WaitUnscaled(guidedCompareObservationSeconds);
            }

            // PHASE D — Comparison Result Symbol (Green check for MATCH, Red X for NON_MATCH) between both imagined models
            CurrentGuidedStep = GuidedSubStep.ShowResult;
            if (useThoughtBubble)
            {
                float resFade = 0f;
                float resFadeDur = Mathf.Min(0.22f, guidedResultDisplaySeconds * 0.4f);
                while (resFade < resFadeDur)
                {
                    resFade += Time.unscaledDeltaTime;
                    view.ShowGuidedThoughtResult(demo.IsMatch, Mathf.Clamp01(resFade / Mathf.Max(0.02f, resFadeDur)));
                    yield return null;
                }
                view.ShowGuidedThoughtResult(demo.IsMatch, 1f);
                yield return WaitUnscaled(Mathf.Max(0.05f, guidedResultDisplaySeconds - resFadeDur));
            }
            else
            {
                view.ShowResultSymbol(demo.IsMatch);
                yield return WaitUnscaled(guidedResultDisplaySeconds);
            }

            // PHASE E-prep — Smoothly dismiss Thought Bubble & confirm stationary physical pieces in original pose
            CurrentGuidedStep = GuidedSubStep.RestoreOrientation;
            if (useThoughtBubble)
            {
                float outElapsed = 0f;
                float outDur = Mathf.Max(0.04f, guidedBubbleFadeOutSeconds);
                while (outElapsed < outDur)
                {
                    outElapsed += Time.unscaledDeltaTime;
                    view.SetGuidedThoughtBubbleAlpha(1f - Mathf.Clamp01(outElapsed / outDur));
                    yield return null;
                }
            }
            view.HideGuidedThoughtBubbleImmediate();
            view.ShowResultSymbol(null);
            view.candidate.SetPose(initialPose);
            LastRestoredCandidatePose = initialPose;
            if (useThoughtBubble && view.spotlight != null)
                view.spotlight.FocusTargets(refRect, candRect, TutorialSpotlightOverlay.HoleShape.RoundedRect, new Vector2(24f, 20f));
            yield return WaitUnscaled(guidedRestoreHoldSeconds);

            // STEP F — Spotlight Expected Response Button, Launch Calm Non-Verbal Input Demos & Wait for Child Interaction
            CurrentGuidedStep = GuidedSubStep.AwaitGuidedResponse;
            if (view.spotlight != null && expectedButton != null)
            {
                view.spotlight.FocusTarget(
                    (RectTransform)expectedButton.transform,
                    TutorialSpotlightOverlay.HoleShape.RoundedRect,
                    new Vector2(20f, 18f),
                    allowedClickTarget: (RectTransform)expectedButton.transform);
            }

            waitingForGuidedClick = true;
            guidedClickSatisfied = false;
            view.SetResponseButtons(
                rejectsEnabled: !expectedServes,
                servesEnabled: expectedServes,
                guidedExclusiveTarget: expectedButton);

            if (expectedButton != null)
                view.StartGuidedInputDemo((RectTransform)expectedButton.transform, expectedServes);

            // Child may respond immediately at any moment (mouse or keyboard) without waiting for demo completion.
            while (!guidedClickSatisfied)
                yield return null;

            waitingForGuidedClick = false;
            view.StopGuidedInputDemoImmediate();
            view.SetResponseButtons(false, false, null);
            yield return WaitUnscaled(0.35f);
        }

        private void BeginIndependentPractice(TutorialView view)
        {
            CurrentStage = Stage.IndependentPractice;
            CurrentGuidedStep = GuidedSubStep.None;
            awaitingPracticeAnswer = true;
            resolvingPracticeFeedback = false;

            // Remove spotlight completely; no auto-rotation; no hint; enable BOTH buttons.
            view.HideSpotlightImmediate();
            view.ShowResultSymbol(null);
            if (view.candidatePanel != null)
                view.candidatePanel.color = new Color32(241, 230, 200, 255);

            view.reference.Present(independentPracticeCase.EffectiveReferenceMesh, independentPracticeCase.EffectiveFramingRadius, independentPracticeCase.ReferenceInitialPose);
            view.candidate.Present(independentPracticeCase.EffectiveCandidateMesh, independentPracticeCase.EffectiveFramingRadius, independentPracticeCase.InitialCandidatePose);
            view.SetResponseButtons(rejectsEnabled: true, servesEnabled: true, guidedExclusiveTarget: null);
        }

        private void OnSecondScreenResponse(bool serves)
        {
            if (waitingForGuidedClick)
            {
                if (serves == guidedExpectedServes)
                {
                    guidedClickSatisfied = true;
                    ui?.tutorialSecond?.StopGuidedInputDemoImmediate();
                }
                return;
            }

            if (CurrentStage != Stage.IndependentPractice || !awaitingPracticeAnswer || resolvingPracticeFeedback)
                return;

            StartCoroutine(ResolveIndependentPracticeResponse(serves));
        }

        private IEnumerator ResolveIndependentPracticeResponse(bool serves)
        {
            var view = ui.tutorialSecond;
            resolvingPracticeFeedback = true;
            awaitingPracticeAnswer = false;
            IndependentPracticeAttempts++;
            view.SetResponseButtons(false, false, null);

            bool correct = serves == independentPracticeCase.IsMatch;
            if (!correct)
            {
                // Provisional training-only non-punitive retry policy: calm neutral amber retry icon,
                // zero penalty, zero experimental side-effects, allow another attempt.
                IndependentPracticeWrongAttempts++;
                view.ShowPracticeRetrySymbol();
                yield return WaitUnscaled(practiceFeedbackSeconds);
                if (CurrentStage != Stage.IndependentPractice)
                    yield break;
                view.ShowResultSymbol(null);
                resolvingPracticeFeedback = false;
                awaitingPracticeAnswer = true;
                view.SetResponseButtons(rejectsEnabled: true, servesEnabled: true, guidedExclusiveTarget: null);
                yield break;
            }

            // Correct independent practice answer -> calm green checkmark -> transition to existing game flow!
            view.ShowResultSymbol(true);
            yield return WaitUnscaled(practiceFeedbackSeconds);
            FinishTutorial();
        }

        /// <summary>
        /// Immediately and idempotently skips the tutorial from any active stage (narrative, workshop intro,
        /// passive demonstrations, guided training, or independent practice), transitioning cleanly into the
        /// same progression state as normal completion (including the First House reward) without generating
        /// artificial trials, points, streaks, or telemetry entries.
        /// </summary>
        public void SkipTutorial()
        {
            if (CurrentStage == Stage.Inactive || CurrentStage == Stage.Completed)
                return;
            WasSkipped = true;
            FinishTutorial();
        }

        private void FinishTutorial()
        {
            StopAllCoroutines();
            CurrentStage = Stage.Completed;
            CurrentWorkshopIntroStep = WorkshopIntroSubStep.None;
            CurrentGuidedStep = GuidedSubStep.None;
            waitingForGuidedClick = false;
            awaitingPracticeAnswer = false;
            resolvingPracticeFeedback = false;
            workshopIntroProceedRequested = false;
            waitForWorkshopIntroKeyRelease = false;

            if (ui != null)
            {
                if (ui.tutorialFirst != null)
                {
                    if (ui.tutorialFirst.narrativeIntro != null)
                        ui.tutorialFirst.narrativeIntro.Hide();
                    ui.tutorialFirst.SetStimuliRevealAlpha(1f, true);
                    ui.tutorialFirst.HideSpotlightImmediate();
                    ui.tutorialFirst.ShowResultSymbol(null);
                    ui.tutorialFirst.SetAdvanceButtonAvailable(false);
                    ui.tutorialFirst.SetSkipButtonAvailable(false);
                    if (ui.tutorialFirst.environment != null)
                        ui.tutorialFirst.environment.SetExternalFreeze(false);
                }
                if (ui.tutorialSecond != null)
                {
                    ui.tutorialSecond.HideSpotlightImmediate();
                    ui.tutorialSecond.ShowResultSymbol(null);
                    ui.tutorialSecond.SetResponseButtons(false, false, null);
                    ui.tutorialSecond.SetSkipButtonAvailable(false);
                    if (ui.tutorialSecond.environment != null)
                        ui.tutorialSecond.environment.SetExternalFreeze(false);
                }
            }

            completed?.Invoke();
        }

        private IEnumerator WaitFocusedUnscaled(float seconds, Action onFocusLost)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                if (!ReadFocused())
                {
                    onFocusLost?.Invoke();
                    yield break;
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private IEnumerator WaitUntilFocusedAgain()
        {
            while (!ReadFocused())
                yield return null;
            yield return null;
        }

        private static IEnumerator WaitUnscaled(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        /// <summary>
        /// Accelerates provisional tutorial durations for automated functional tests while executing
        /// every single state, rotation, spotlight step, orientation restore and interaction guard.
        /// Idempotent across repeated calls.
        /// </summary>
        internal void ApplyFastDurationsForTest(float scale = 0.04f)
        {
            float s = Mathf.Clamp(scale, 0.01f, 1f);
            workshopIntroEstablishSeconds = 0.45f * s;
            workshopIntroQueueEnterSeconds = 1.05f * s;
            workshopIntroApproachSeconds = 1.08f * s;
            workshopIntroStimuliFadeSeconds = 0.45f * s;
            passiveInitialObservationSeconds = 1.6f * s;
            passiveRotationSeconds = 2.4f * s;
            passiveFinalObservationSeconds = 1.4f * s;
            passiveResultDisplaySeconds = 1.8f * s;
            passiveTransitionSeconds = 0.6f * s;
            guidedFocusSeconds = 1.6f * s;
            guidedBubbleFadeInSeconds = 0.28f * s;
            guidedRecognitionHoldSeconds = 1.5f * s;
            guidedRotationSeconds = 2.2f * s;
            guidedAlignedHoldSeconds = 0.40f * s;
            guidedExpandSeconds = 0.45f * s;
            guidedCompareObservationSeconds = 1.0f * s;
            guidedResultDisplaySeconds = 1.5f * s;
            guidedBubbleFadeOutSeconds = 0.22f * s;
            guidedRestoreHoldSeconds = 0.70f * s;
            practiceFeedbackSeconds = 1.2f * s;
            if (ui?.tutorialFirst?.narrativeIntro != null)
                ui.tutorialFirst.narrativeIntro.ApplyFastDurationsForTest(s);
            if (ui?.tutorialSecond?.inputDemoOverlay != null)
                ui.tutorialSecond.inputDemoOverlay.ApplyFastDurationsForTest(s);
        }
    }
}
