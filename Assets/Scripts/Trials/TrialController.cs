using System;
using System.Collections;
using System.Globalization;
using MeuPequenoReino.Core;
using MeuPequenoReino.Telemetry;
using UnityEngine;
using UnityEngine.Rendering;

namespace MeuPequenoReino
{
    public sealed class TrialController : MonoBehaviour
    {
        GameSession session;
        KingdomDefinition kingdom;
        GameUI ui;
        TrialTelemetrySession telemetry;
        Action paused;
        Action<int> finished;
        static readonly WaitForEndOfFrame EndOfFrame = new();
        const string ObserveAgain = "Observe com calma. Não há limite de tempo.";

        bool bound;
        TrialStateMachine machine;
        int referenceRenderedFrame, candidateRenderedFrame;
        double activeElapsed;
        public TrialState? State => machine?.State;
        public double? ResponseTimingOrigin { get; private set; }
        public bool Busy => machine != null && !session.Paused &&
            State != TrialState.TRIAL_END && !ResponseTimingOrigin.HasValue;

        bool ShowingTrial => isActiveAndEnabled && session?.Screen == GameScreen.Trial &&
            ui.trial.isActiveAndEnabled;

        bool CanRespond => ShowingTrial && !session.Paused &&
            State == TrialState.TRIAL_ACTIVE && ResponseTimingOrigin.HasValue;

        public void Initialize(GameSession gameSession, KingdomDefinition kingdomDefinition, GameUI gameUI, Action onPause, Action<int> onFinished,
            TrialTelemetrySession trialTelemetry)
        {
            CancelPresentation();
            session = gameSession;
            kingdom = kingdomDefinition;
            ui = gameUI;
            telemetry = trialTelemetry;
            paused = onPause;
            finished = onFinished;
            machine = null;
            activeElapsed = 0;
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
                machine = new TrialStateMachine(TrialType.VALID);
                activeElapsed = 0;
            }

            session.Screen = GameScreen.Trial;
            ui.Show(GameScreen.Trial);
            var definition = kingdom.buildings[session.CurrentBuilding];
            var trial = kingdom.GetTrial(session);
            var view = ui.trial;
            view.buildingName.text = definition.displayName;
            view.ShowProgress(session.Pieces(session.CurrentBuilding), definition.requiredPieces);
            view.candidatePanel.color = new Color32(241, 230, 200, 255);
            view.feedback.text = ObserveAgain;
            view.reference.Present(trial.model, false, Quaternion.identity);
            view.candidate.Present(trial.model, !trial.structuralMatch, Quaternion.AngleAxis(trial.rotation, ToUnityAxis(trial.rotationAxis)));
            view.reference.gameObject.SetActive(false);
            view.candidate.gameObject.SetActive(false);
            view.SetInteraction(false);
            view.portrait.Present(100 + trial.model.modelId, !resuming);
            StartCoroutine(Reveal(resuming));
        }

        IEnumerator Reveal(bool resuming)
        {
            while (ShowingTrial && !ui.trial.portrait.HasArrived)
                yield return null;
            if (!ShowingTrial)
                yield break;

            if (!resuming)
            {
                var trial = kingdom.GetTrial(session);
                telemetry.BeginTrial(kingdom.buildings[session.CurrentBuilding].id, trial.model.modelId,
                    trial.structuralMatch, trial.rotation, AxisName(ToUnityAxis(trial.rotationAxis)), Time.realtimeSinceStartupAsDouble);
            }
            ui.trial.reference.gameObject.SetActive(true);
            ui.trial.candidate.gameObject.SetActive(true);
            yield return AwaitResponseFrame();
        }

        IEnumerator AwaitResponseFrame()
        {
            var view = ui.trial;
            referenceRenderedFrame = candidateRenderedFrame = -1;
            RenderPipelineManager.endCameraRendering += OnStimulusCameraRendered;
            // Draw the controls enabled. The controller still rejects input until this frame ends.
            view.SetInteraction(true);
            while (ShowingTrial)
            {
                yield return EndOfFrame;
                if (!ShowingTrial)
                    break;

                int frame = Time.frameCount;
                if (referenceRenderedFrame != frame || candidateRenderedFrame != frame ||
                    !OnActiveCanvas(view.reference.surface) || !OnActiveCanvas(view.candidate.surface) ||
                    !OnActiveCanvas(view.servesButton.targetGraphic) || !view.servesButton.IsInteractable() ||
                    !OnActiveCanvas(view.rejectsButton.targetGraphic) || !view.rejectsButton.IsInteractable())
                    continue;

                double now = Time.realtimeSinceStartupAsDouble;
                // A resumed trial keeps its active phase. A retry closes feedback on the same machine.
                bool active = State switch
                {
                    TrialState.TRIAL_SETUP => machine.TryActivate(),
                    TrialState.FEEDBACK => machine.TryFinishFeedback(),
                    TrialState.TRIAL_ACTIVE => true,
                    _ => false
                };
                if (active && State == TrialState.TRIAL_ACTIVE)
                    ResponseTimingOrigin = now;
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
        }

        void OnDisable()
        {
            CancelPresentation();
            if (ui != null && ui.trial != null)
                ui.trial.SetInteraction(false);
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
            if (!CanRespond)
                return;

            double now = Time.realtimeSinceStartupAsDouble;
            if (!machine.TryReceiveResponse())
                return;
            double rt = activeElapsed + (now - ResponseTimingOrigin.Value);
            ResponseTimingOrigin = null;
            ui.trial.SetInteraction(false);
            var definition = kingdom.buildings[session.CurrentBuilding];
            var trial = kingdom.GetTrial(session);
            bool correct = session.IsCorrect(serves);
            machine.TryBeginFeedback(correct);
            Debug.Log($"building={definition.id} candidate_index={session.CandidateIndex} model_id={trial.model.modelId} " + $"stimulus=3D rotation={trial.rotation} axis={ToUnityAxis(trial.rotationAxis)} candidate_condition={(trial.structuralMatch ? "MATCH" : "MIRRORED")} " + $"structural_match={trial.structuralMatch} response={(serves ? "SERVE" : "NAO_SERVE")} correct={correct} accepted_pieces={session.Pieces(session.CurrentBuilding)} reaction_time={rt.ToString("F3", CultureInfo.InvariantCulture)}");
            StartCoroutine(Resolve(correct, trial.structuralMatch));
            telemetry.RecordAttempt(serves, correct, rt);
        }

        IEnumerator Resolve(bool correct, bool structuralMatch)
        {
            if (!correct)
            {
                ui.trial.feedback.text = "Vamos observar mais uma vez.";
                yield return new WaitForSecondsRealtime(1.2f);
                if (!ShowingTrial)
                    yield break;
                ui.trial.feedback.text = ObserveAgain;
                activeElapsed = 0;
                yield return AwaitResponseFrame();
                yield break;
            }

            ui.trial.feedback.text = structuralMatch ? "Isso! É a mesma peça, em outra posição." : "Isso! A peça espelhada é diferente.";
            ui.trial.candidatePanel.color = structuralMatch ? new Color32(217, 232, 200, 255) : new Color32(231, 220, 194, 255);
            int building = session.CurrentBuilding;
            var result = session.ApplyCorrectAnswer();
            yield return new WaitForSecondsRealtime(1.2f);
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
            if (!CanRespond)
                return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (!session.Pause())
                return;

            activeElapsed += now - ResponseTimingOrigin.Value;
            ResponseTimingOrigin = null;
            ui.trial.SetInteraction(false);
            Debug.Log($"building={kingdom.buildings[session.CurrentBuilding].id} candidate_index={session.CandidateIndex} trial_status=PAUSED");
            telemetry.PauseTrial(now);
            paused?.Invoke();
        }

        public void Resume()
        {
            if (!isActiveAndEnabled || session == null || !session.Resume())
                return;
            telemetry.ResumeTrial(Time.realtimeSinceStartupAsDouble);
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
