using System;
using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using MeuPequenoReino.Core;
using MeuPequenoReino.StimulusBank;
using MeuPequenoReino.Telemetry;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;

[assembly: InternalsVisibleTo("Game.Editor")]
[assembly: InternalsVisibleTo("Tests.PlayMode")]

namespace MeuPequenoReino
{
    public sealed class TrialController : MonoBehaviour
    {
        GameSession session;
        KingdomDefinition kingdom;
        GameUI ui;
        TrialTelemetrySession telemetry;
        ResolvedTrialSpec[][] resolvedTrials;
        Action paused;
        Action<int> finished;
        static readonly WaitForEndOfFrame EndOfFrame = new();
        const string ObserveAgain = "Observe com calma. Não há limite de tempo.";
        const float MaximumFrameSeconds = .1f;

        [SerializeField] internal TrialTimeoutConfig timeoutConfig;
        [Tooltip("Optional calm stabilization interval (seconds) applied strictly BEFORE experimental stimulus reveal so all decorative motion is frozen prior to visibility.")]
        [SerializeField, Min(0f)] internal float preRevealStabilizationSeconds = 0.15f;
        [Tooltip("Blocks all access to the village (UI button, keyboard and Pause callback) until village exploration is unlocked (initial tutorial house or first completed building).")]
        [SerializeField] internal bool restrictVillageBeforeFirstCompletion = true;

        bool bound, waitForInputRelease;
        TrialStateMachine machine;
        int referenceRenderedFrame, candidateRenderedFrame;
        int unstableFrame = -1;
        Vector2Int observedWindowSize;
        double activeElapsed;
        internal Func<TimingSample> ReadTiming { get; set; } = ReadUnityTiming;
        public TrialState? State => machine?.State;
        public double? ResponseTimingOrigin { get; private set; }
        public bool IsMeasuring => CanRespond;
        public bool IsStabilizingForReveal { get; private set; }
        public bool CanPauseToVillage => !restrictVillageBeforeFirstCompletion || (session != null && session.VillageUnlocked);
        public bool AllowsEnvironmentalAdvance =>
            ShowingTrial && !session.Paused && State == TrialState.TRIAL_SETUP &&
            !IsMeasuring && !IsStabilizingForReveal &&
            (ui.trial.portrait == null || !ui.trial.portrait.HasArrived ||
             (ui.trial.villagerQueue != null && ui.trial.villagerQueue.IsAdvancing));
        public double LastFreezeBeforeRevealTime { get; private set; }
        public double LastStimulusRevealTime { get; private set; }
        public bool Busy => machine != null && !session.Paused &&
            State != TrialState.TRIAL_END && !ResponseTimingOrigin.HasValue;

        bool ShowingTrial => isActiveAndEnabled && session?.Screen == GameScreen.Trial &&
            ui.trial.isActiveAndEnabled;

        bool CanRespond => ShowingTrial && !session.Paused &&
            State == TrialState.TRIAL_ACTIVE && ResponseTimingOrigin.HasValue;

        internal readonly struct TimingSample
        {
            public readonly double Now;
            public readonly double FrameSeconds;
            public readonly bool Focused;
            public readonly Vector2Int WindowSize;

            public TimingSample(double now, double frameSeconds, bool focused, Vector2Int windowSize)
            {
                Now = now;
                FrameSeconds = frameSeconds;
                Focused = focused;
                WindowSize = windowSize;
            }
        }

        static TimingSample ReadUnityTiming()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            double frameSeconds = Math.Max(Time.unscaledDeltaTime, now - Time.unscaledTimeAsDouble);
            return new TimingSample(now, frameSeconds, Application.isFocused, new Vector2Int(Screen.width, Screen.height));
        }

        public void Initialize(GameSession gameSession, KingdomDefinition kingdomDefinition, GameUI gameUI, Action onPause, Action<int> onFinished,
            TrialTelemetrySession trialTelemetry, ResolvedTrialSpec[][] sessionResolvedTrials = null)
        {
            CancelPresentation();
            session = gameSession;
            kingdom = kingdomDefinition;
            ui = gameUI;
            telemetry = trialTelemetry;
            resolvedTrials = sessionResolvedTrials;
            paused = onPause;
            finished = onFinished;
            machine = null;
            activeElapsed = 0;
            observedWindowSize = default;
            waitForInputRelease = false;
            if (bound)
                return;
            bound = true;
            ui.trial.servesButton.onClick.AddListener(Serve);
            ui.trial.rejectsButton.onClick.AddListener(Reject);
            ui.trial.visitButton.onClick.AddListener(Pause);
        }

        public void Present(bool resuming)
        {
            CancelPresentation();
            if (!resuming)
            {
                StartNewTrial();
            }

            ShowPresentation(resuming);
        }

        void StartNewTrial()
        {
            machine = new TrialStateMachine(TrialType.VALID);
            activeElapsed = 0;
        }

        bool TryGetActiveResolvedSpec(out ResolvedTrialSpec spec)
        {
            if (resolvedTrials != null && session != null &&
                session.CurrentBuilding >= 0 && session.CurrentBuilding < resolvedTrials.Length)
            {
                var arr = resolvedTrials[session.CurrentBuilding];
                if (arr != null && session.CandidateIndex >= 0 && session.CandidateIndex < arr.Length && arr[session.CandidateIndex].IsValid)
                {
                    spec = arr[session.CandidateIndex];
                    return true;
                }
            }
            spec = default;
            return false;
        }

        void ShowPresentation(bool resuming)
        {
            session.Screen = GameScreen.Trial;
            ui.Show(GameScreen.Trial);
            var definition = kingdom.buildings[session.CurrentBuilding];
            var view = ui.trial;
            if (view.buildingName != null)
                view.buildingName.text = definition.displayName;
            view.ShowProgress(session.Pieces(session.CurrentBuilding), definition.requiredPieces, animateLatest: false);
            view.candidatePanel.color = new Color32(241, 230, 200, 255);
            view.SetVillageReturnAllowed(CanPauseToVillage);
            view.SetResponseFeedback(null, string.Empty);

            int villagerSeedId;
            if (TryGetActiveResolvedSpec(out var spec))
            {
                view.reference.Present(spec.ReferenceMesh, spec.FramingRadius, spec.ReferenceInitialRotation);
                view.candidate.Present(spec.CandidateMesh, spec.FramingRadius, spec.CandidateRotation);
                villagerSeedId = 100 + spec.LegacyModelIndex;
            }
            else
            {
                var trial = kingdom.GetTrial(session);
                view.reference.Present(trial.EffectiveReferenceMesh, trial.EffectiveFramingRadius, trial.EffectiveReferenceRotation);
                view.candidate.Present(trial.structuralMatch ? trial.EffectiveReferenceMesh : trial.EffectiveMirroredMesh,
                    trial.EffectiveFramingRadius, trial.EffectiveCandidateRotation);
                villagerSeedId = 100 + trial.EffectiveModelId;
            }

            view.reference.gameObject.SetActive(false);
            view.candidate.gameObject.SetActive(false);
            view.SetInteraction(false);
            view.SetPresentationFrozen(false);
            if (resuming)
                view.SyncEnvironmentImmediate();
            view.PresentActiveVillager(villagerSeedId, !resuming);
            StartCoroutine(Reveal(resuming));
        }

        IEnumerator Reveal(bool resuming)
        {
            while (ShowingTrial && (!ui.trial.portrait.HasArrived ||
                (ui.trial.villagerQueue != null && ui.trial.villagerQueue.IsAdvancing) ||
                !ObserveStableFrame(ReadTiming()) || !InputReleased()))
                yield return null;
            if (!ShowingTrial)
                yield break;

            // Freeze ALL decorative environmental and character motion STRICTLY BEFORE revealing
            // the experimental stimuli, then hold a calm condition-independent stabilization beat.
            IsStabilizingForReveal = true;
            ui.trial.SetPresentationFrozen(true);
            LastFreezeBeforeRevealTime = ReadTiming().Now;
            if (preRevealStabilizationSeconds > 0f)
            {
                double stabilizeUntil = ReadTiming().Now + preRevealStabilizationSeconds;
                while (ShowingTrial && ReadTiming().Now < stabilizeUntil)
                {
                    if (!ObserveStableFrame(ReadTiming()) || !InputReleased())
                        stabilizeUntil = ReadTiming().Now + preRevealStabilizationSeconds;
                    yield return null;
                }
            }
            if (!ShowingTrial)
                yield break;

            if (!resuming)
            {
                if (TryGetActiveResolvedSpec(out var spec))
                {
                    telemetry.BeginTrial(kingdom.buildings[session.CurrentBuilding].id, session.CandidateIndex,
                        spec.LegacyModelIndex, spec.StructuralMatch, spec.NominalAngleDeg, spec.RotationAxisLabel,
                        ReadTiming().Now,
                        spec.CatalogVersion, spec.StimulusId, spec.PresentationConfigId,
                        spec.ReferencePresetIndex, spec.EffectiveDisparityDeg, spec.ProvisionalComplexityLevel);
                }
                else
                {
                    var trial = kingdom.GetTrial(session);
                    float effDeg = trial.effectiveDisparityDeg > 0.1f
                        ? trial.effectiveDisparityDeg
                        : Quaternion.Angle(Quaternion.identity, Quaternion.AngleAxis(trial.rotation, ToUnityAxis(trial.rotationAxis)));
                    telemetry.BeginTrial(kingdom.buildings[session.CurrentBuilding].id, session.CandidateIndex,
                        trial.EffectiveModelId, trial.structuralMatch, trial.rotation, AxisName(ToUnityAxis(trial.rotationAxis)),
                        ReadTiming().Now,
                        trial.catalogVersion, trial.stimulusId, trial.presentationConfigId,
                        trial.referencePresetIndex, effDeg, trial.provisionalComplexityLevel);
                }
            }
            LastStimulusRevealTime = ReadTiming().Now;
            ui.trial.reference.gameObject.SetActive(true);
            ui.trial.candidate.gameObject.SetActive(true);
            yield return AwaitResponseFrame();
        }

        IEnumerator AwaitResponseFrame()
        {
            var view = ui.trial;
            referenceRenderedFrame = candidateRenderedFrame = -1;
            RenderPipelineManager.endCameraRendering += OnStimulusCameraRendered;
            while (ShowingTrial)
            {
                if (!ObserveStableFrame(ReadTiming()))
                {
                    if (view.servesButton.interactable)
                        view.SetInteraction(false);
                    yield return null;
                    continue;
                }

                // Draw the controls enabled. Input stays closed until the frame ends.
                if (!view.servesButton.interactable)
                    view.SetInteraction(true);
                yield return EndOfFrame;
                if (!ShowingTrial)
                    break;

                var timing = ReadTiming();
                if (!ObserveStableFrame(timing))
                {
                    view.SetInteraction(false);
                    yield return null;
                    continue;
                }
                int frame = Time.frameCount;
                if (referenceRenderedFrame != frame || candidateRenderedFrame != frame ||
                    !OnActiveCanvas(view.reference.surface) || !OnActiveCanvas(view.candidate.surface) ||
                    !OnActiveCanvas(view.servesButton.targetGraphic) || !view.servesButton.IsInteractable() ||
                    !OnActiveCanvas(view.rejectsButton.targetGraphic) || !view.rejectsButton.IsInteractable())
                {
                    yield return null;
                    continue;
                }

                // A resumed trial keeps its active phase. A retry closes feedback on the same machine.
                bool active = State switch
                {
                    TrialState.TRIAL_SETUP => machine.TryActivate(),
                    TrialState.FEEDBACK => machine.TryFinishFeedback(),
                    TrialState.TRIAL_ACTIVE => true,
                    _ => false
                };
                if (active && State == TrialState.TRIAL_ACTIVE)
                {
                    ResponseTimingOrigin = timing.Now;
                    IsStabilizingForReveal = false;
                    view.SetPresentationFrozen(true);
                }
                break;
            }
            RenderPipelineManager.endCameraRendering -= OnStimulusCameraRendered;
            if (!ResponseTimingOrigin.HasValue)
                view.SetInteraction(false);
        }

        static bool OnActiveCanvas(UnityEngine.UI.Graphic graphic) =>
            graphic != null && graphic.isActiveAndEnabled && graphic.canvas != null && graphic.canvas.isActiveAndEnabled;

        void OnStimulusCameraRendered(ScriptableRenderContext context, Camera camera)
        {
            if (camera.targetTexture == null)
                return;
            if (camera == ui.trial.reference.modelCamera)
                referenceRenderedFrame = Time.frameCount;
            else if (camera == ui.trial.candidate.modelCamera)
                candidateRenderedFrame = Time.frameCount;
        }

        void CancelPresentation()
        {
            StopAllCoroutines();
            RenderPipelineManager.endCameraRendering -= OnStimulusCameraRendered;
            ResponseTimingOrigin = null;
            IsStabilizingForReveal = false;
        }

        internal void CancelTrial()
        {
            CancelPresentation();
            machine = null;
            if (ui != null && ui.trial != null)
            {
                ui.trial.SetInteraction(false);
                ui.trial.SetPresentationFrozen(false);
            }
        }

        void OnDisable() => CancelTrial();

        bool ObserveStableFrame(TimingSample timing)
        {
            if (!timing.Focused || timing.FrameSeconds > MaximumFrameSeconds ||
                timing.WindowSize != observedWindowSize || timing.WindowSize.x <= 0 || timing.WindowSize.y <= 0)
                unstableFrame = Time.frameCount;
            observedWindowSize = timing.WindowSize;
            return unstableFrame != Time.frameCount;
        }

        bool InputReleased()
        {
            if (!waitForInputRelease)
                return true;

            var input = EventSystem.current?.currentInputModule as InputSystemUIInputModule;
            if (Mouse.current?.leftButton.isPressed == true ||
                input?.submit?.action?.IsPressed() == true ||
                UIKeyboardNavigator.IsAnyConfirmKeyPressed())
                return false;

            waitForInputRelease = false;
            return true;
        }

        void Update() => TryGetActiveTime(out _, out _);

        internal void OnApplicationFocus(bool focused)
        {
            if (focused)
                return;

            unstableFrame = Time.frameCount;
            if (CanRespond)
                InterruptTrial(ReadTiming().Now);
            else if (ShowingTrial)
                ui.trial.SetInteraction(false);
        }

        bool TryGetActiveTime(out double now, out double elapsed)
        {
            now = elapsed = 0;
            if (!CanRespond)
                return false;

            var timing = ReadTiming();
            now = timing.Now;
            elapsed = activeElapsed + (now - ResponseTimingOrigin.Value);
            float timeout = timeoutConfig != null ? timeoutConfig.interruptionSeconds : TrialTimeoutConfig.DefaultInterruptionSeconds;
            if (ObserveStableFrame(timing) && elapsed < timeout)
                return true;

            InterruptTrial(now);
            return false;
        }

        void InterruptTrial(double now)
        {
            if (!machine.TryInterrupt())
                return;

            CancelPresentation();
            var view = ui.trial;
            view.SetInteraction(false);
            view.SetPresentationFrozen(true);
            view.SetResponseFeedback(null, string.Empty);
            view.reference.gameObject.SetActive(false);
            view.candidate.gameObject.SetActive(false);
            telemetry.InterruptTrial(now);
            waitForInputRelease = true;
            StartNewTrial();
            StartCoroutine(RePresentWhenStable());
        }

        IEnumerator RePresentWhenStable()
        {
            // Recovery never reuses an input/render callback from the interrupted frame.
            yield return null;
            while (ShowingTrial && !ObserveStableFrame(ReadTiming()))
                yield return null;
            if (ShowingTrial)
                ShowPresentation(false);
        }

        void Serve()
        {
            Answer(true);
        }

        void Reject()
        {
            Answer(false);
        }

        public void Answer(bool serves)
        {
            if (!TryGetActiveTime(out _, out double rt))
                return;

            if (!machine.TryReceiveResponse())
                return;
            ResponseTimingOrigin = null;
            waitForInputRelease = true;
            ui.trial.SetInteraction(false);
            // Keep environmental clock paused during response feedback (advances only during villager transitions or village).
            ui.trial.environment?.SetExternalFreeze(true);
            var definition = kingdom.buildings[session.CurrentBuilding];
            bool structuralMatch;
            if (TryGetActiveResolvedSpec(out var spec))
            {
                structuralMatch = spec.StructuralMatch;
                bool correct = session.IsCorrect(serves);
                var score = session.ScoreAcceptedAnswer(correct);
                machine.TryBeginFeedback(correct);
                Debug.Log($"building={definition.id} candidate_index={session.CandidateIndex} model_id={spec.LegacyModelIndex} stimulus_id={spec.StimulusId} config_id={spec.PresentationConfigId} " +
                    $"stimulus=3D rotation={spec.NominalAngleDeg} effective_disparity={spec.EffectiveDisparityDeg} axis={spec.RotationAxis} candidate_condition={(structuralMatch ? "MATCH" : "MIRRORED")} " +
                    $"structural_match={structuralMatch} response={(serves ? "SERVE" : "NAO_SERVE")} correct={correct} accepted_pieces={session.Pieces(session.CurrentBuilding)} reaction_time={rt.ToString("F3", CultureInfo.InvariantCulture)}");
                StartCoroutine(Resolve(correct, structuralMatch));
                telemetry.RecordAttempt(serves, correct, rt, score);
            }
            else
            {
                var trial = kingdom.GetTrial(session);
                structuralMatch = trial.structuralMatch;
                bool correct = session.IsCorrect(serves);
                var score = session.ScoreAcceptedAnswer(correct);
                machine.TryBeginFeedback(correct);
                Debug.Log($"building={definition.id} candidate_index={session.CandidateIndex} model_id={trial.EffectiveModelId} " + $"stimulus=3D rotation={trial.rotation} axis={ToUnityAxis(trial.rotationAxis)} candidate_condition={(structuralMatch ? "MATCH" : "MIRRORED")} " + $"structural_match={structuralMatch} response={(serves ? "SERVE" : "NAO_SERVE")} correct={correct} accepted_pieces={session.Pieces(session.CurrentBuilding)} reaction_time={rt.ToString("F3", CultureInfo.InvariantCulture)}");
                StartCoroutine(Resolve(correct, structuralMatch));
                telemetry.RecordAttempt(serves, correct, rt, score);
            }
        }

        IEnumerator Resolve(bool correct, bool structuralMatch)
        {
            if (!correct)
            {
                // Calm non-verbal retry symbol (neutral amber circular arrow), keeping internal diagnostic string only.
                ui.trial.SetResponseFeedback(false, "Vamos observar mais uma vez.");
                yield return new WaitForSecondsRealtime(1.2f);
                if (!ShowingTrial)
                    yield break;
                ui.trial.SetResponseFeedback(null, string.Empty);
                ui.trial.SetPresentationFrozen(true);
                while (ShowingTrial && !InputReleased())
                    yield return null;
                if (!ShowingTrial)
                    yield break;
                activeElapsed = 0;
                yield return AwaitResponseFrame();
                yield break;
            }

            // Positive calm green checkmark for BOTH correct acceptance (SERVE) and correct rejection (NAO_SERVE).
            ui.trial.SetResponseFeedback(true, structuralMatch ? "Isso! É a mesma peça, em outra posição." : "Isso! A peça espelhada é diferente.");
            ui.trial.portrait?.SetFrozen(false);
            ui.trial.BeginActiveVillagerDeparture();
            int building = session.CurrentBuilding;
            int piecesBefore = session.Pieces(building);
            var result = session.ApplyCorrectAnswer();
            int piecesAfter = session.Pieces(building);
            if (piecesAfter > piecesBefore)
                ui.trial.ShowProgress(piecesAfter, kingdom.buildings[building].requiredPieces, animateLatest: true);
            yield return new WaitForSecondsRealtime(1.2f);
            ui.trial.SetResponseFeedback(null, string.Empty);
            machine.TryFinishFeedback();
            if (result == AnswerResult.BuildingCompleted)
            {
                activeElapsed = 0;
                finished?.Invoke(building);
                yield break;
            }

            activeElapsed = 0;
            Present(false);
        }

        public void Pause()
        {
            // Functional restriction: village is strictly inaccessible during initial construction activity.
            if (!CanPauseToVillage)
                return;
            if (!TryGetActiveTime(out double now, out double elapsed))
                return;
            if (!session.Pause())
                return;

            activeElapsed = elapsed;
            ResponseTimingOrigin = null;
            ui.trial.SetInteraction(false);
            ui.trial.SetPresentationFrozen(true);
            Debug.Log($"building={kingdom.buildings[session.CurrentBuilding].id} candidate_index={session.CandidateIndex} trial_status=PAUSED");
            telemetry.PauseTrial(now);
            paused?.Invoke();
        }

        public void Resume()
        {
            if (!isActiveAndEnabled || session == null || !session.Resume())
                return;
            telemetry.ResumeTrial(ReadTiming().Now);
            Debug.Log($"building={kingdom.buildings[session.CurrentBuilding].id} candidate_index={session.CandidateIndex} trial_status=RESUMED");
            Present(true);
        }

        static Vector3 ToUnityAxis(TrialAxis axis) => new Vector3(axis.x, axis.y, axis.z);

        static string AxisName(Vector3 axis)
        {
            if (axis.Equals(Vector3.right))
                return "X";
            if (axis.Equals(Vector3.up))
                return "Y";
            if (axis.Equals(Vector3.forward))
                return "Z";
            Debug.LogWarning($"[Telemetry] Eixo de rotação fora do esquema 1.0: {axis}.");
            return string.Empty;
        }
    }
}
