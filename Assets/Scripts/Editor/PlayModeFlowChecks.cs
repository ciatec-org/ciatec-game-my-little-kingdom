using System;
using System.IO;
using System.Linq;
using MeuPequenoReino;
using MeuPequenoReino.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Functional regression driver. Invokes configured UI events in real Play Mode.</summary>
[InitializeOnLoad]
public static class PlayModeFlowChecks
{
    const string Key = "MPRSmokeStage";
    static double nextTick;
    static bool failing;
    static PlayModeFlowChecks()
    {
        Install();
    }

    [InitializeOnEnterPlayMode]
    static void EnterPlayMode(EnterPlayModeOptions options)
    {
        Install();
    }

    static void Install()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= ModeChanged;
        EditorApplication.playModeStateChanged += ModeChanged;
    }

    [MenuItem("Meu Pequeno Reino/Verificar fluxo em Play Mode")]
    public static void Run()
    {
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Salve as cenas modificadas antes de executar esta verificação.");
        if (EditorApplication.isPlaying)
            throw new InvalidOperationException("Já está em Play Mode.");
        Directory.CreateDirectory("Migration");
        File.WriteAllText("Migration/play-validation.txt", "RUNNING\n");
        SessionState.SetInt(Key, 1);
        SessionState.SetFloat("MPRSmokeStart", (float)EditorApplication.timeSinceStartup);
        SessionState.SetBool("MPRSmokePausedObservatory", false);
        SessionState.SetBool("MPRSmokeVisitedObservatory", false);
        SessionState.SetBool("MPRSmokeCheckedLockedDialog", false);
        SessionState.SetBool("MPRSmokeRendered", false);
        SessionState.SetBool("MPRSmokeBackground", PlayerSettings.runInBackground);
        EditorApplication.isPaused = false;
        Application.runInBackground = true;
        EditorSceneManager.OpenScene("Assets/Scenes/Kingdom.unity");
        EditorApplication.isPlaying = true;
    }

    static void Check(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
        File.AppendAllText("Migration/play-validation.txt", "PASS " + message + "\n");
    }

    static void Stage(int stage)
    {
        SessionState.SetInt(Key, stage);
        SessionState.SetFloat("MPRSmokeStageStart", (float)EditorApplication.timeSinceStartup);
    }

    static void Tick()
    {
        int stage = SessionState.GetInt(Key, 0);
        if (stage == 0 || stage == 100 || failing)
            return;
        EditorApplication.QueuePlayerLoopUpdate();
        if (EditorApplication.isPaused)
            EditorApplication.isPaused = false;
        if (!EditorApplication.isPlaying)
            return;
        if (EditorApplication.timeSinceStartup < nextTick)
            return;
        nextTick = EditorApplication.timeSinceStartup + .1;
        try
        {
            File.WriteAllText("Migration/play-heartbeat.txt", $"stage={stage} playing={EditorApplication.isPlaying} time={EditorApplication.timeSinceStartup}");
            if (EditorApplication.timeSinceStartup - SessionState.GetFloat("MPRSmokeStart", 0) > 600)
                throw new TimeoutException("Play Mode smoke test timed out.");
            Application.runInBackground = true;
            var app = UnityEngine.Object.FindFirstObjectByType<GameApplication>();
            if (app == null || app.Session == null || app.Village == null)
                return;
            var session = app.Session;
            var definition = app.definition;
            var ui = app.ui;
            double since = EditorApplication.timeSinceStartup - SessionState.GetFloat("MPRSmokeStageStart", 0);
            if (stage == 1)
            {
                Check(session.Screen == GameScreen.Menu && ui.menu.gameObject.activeInHierarchy, "Menu and application initialized");
                Check(UnityEngine.Object.FindObjectsByType<GameApplication>(FindObjectsSortMode.None).Length == 1, "Single game application");
                Check(app.Village.Composition.Completed && !app.Village.gameObject.activeSelf &&
                    !app.Village.cameraDrag.enabled && session.CompletedBuildings == 0 && !session.InitialTutorialHouseBuilt &&
                    app.Village.buildings.Single(b => b.isBridge).completedArt.activeInHierarchy,
                    "Menu uses the completed composition with no active gameplay interactions");
                app.Village.revealDurationScale = 0.08f;
                app.tutorial.ReadFocused = () => true;
                var screenSize = new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
                app.trials.ReadTiming = () => new TrialController.TimingSample(
                    Time.realtimeSinceStartupAsDouble,
                    Math.Min(Time.unscaledDeltaTime, 0.05f),
                    true,
                    screenSize);
                CaptureUI(app, "Migration/menu.png");
                ui.menu.startButton.onClick.Invoke();
                Stage(2);
            }
            else if (stage == 2)
            {
                app.tutorial.ApplyFastDurationsForTest(0.03f);
                if (app.tutorial.CurrentStage == TutorialController.Stage.NarrativeIntro &&
                    ui.tutorialFirst.narrativeIntro != null && ui.tutorialFirst.narrativeIntro.advanceButton.IsInteractable())
                {
                    ui.tutorialFirst.narrativeIntro.advanceButton.onClick.Invoke();
                    return;
                }
                if (!app.tutorial.AdvanceUnlocked)
                    return;
                Check(ui.tutorialFirst.gameObject.activeInHierarchy, "Passive visual tutorial opens");
                Check(ui.tutorialFirst.nextButton.gameObject.activeInHierarchy && ui.tutorialFirst.nextButton.IsInteractable(), "Passive tutorial unlocks advance arrow after 1 MATCH + 1 NON_MATCH");
                CaptureUI(app, "Migration/tutorial.png");
                ui.tutorialFirst.nextButton.onClick.Invoke();
                Stage(3);
            }
            else if (stage == 3)
            {
                if (ui.tutorialSecond.gameObject.activeInHierarchy)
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
                    return;
                }
                if (session.Screen != GameScreen.Village || app.Village.Busy)
                    return;
                Check(ui.tutorialSecond.spotlight == null || !ui.tutorialSecond.spotlight.IsSpotlightVisible, "Spotlight disabled after tutorial");
                Check(session.InitialTutorialHouseBuilt && app.Village.IsInitialTutorialHouseVisible, "Tutorial completion constructs and displays the first house");
                Check(session.CompletedBuildings == 0 && session.TotalPoints == 0 && session.Streak == 0, "First house reward adds zero measured trials, points, or streaks");
                Check(!session.TryCompleteInitialTutorialHouse(), "First house completion is idempotent");
                Check(session.IsUnlocked(0) && session.IsUnlocked(1) && session.IsUnlocked(2) && session.IsUnlocked(3) && !session.IsUnlocked(4),
                    "All prerequisite-free buildings are available on first village access while Mill stays locked by Bridge");
                // Select a non-Observatory building first (Museu = index 1) to prove Observatory is no longer mandatory.
                var firstChoice = app.Village.Find(definition.buildings[1]);
                firstChoice.button.onClick.Invoke();
                Check(ui.village.constructionDialog != null && ui.village.constructionDialog.IsOpen && ui.village.constructionDialog.confirmButton.interactable,
                    "Player can choose non-Observatory building first from unlocked village");
                ui.village.constructionDialog.confirmButton.onClick.Invoke();
                Stage(4);
            }
            else if (stage == 4)
            {
                if (app.trials.Busy || session.Screen != GameScreen.Trial)
                    return;
                Check(session.CurrentBuilding == 1 && session.CandidateIndex == 0, "Selected initial building and first trial started cleanly");
                if (definition.GetTrial(session).structuralMatch)
                    ui.trial.rejectsButton.onClick.Invoke();
                else
                    ui.trial.servesButton.onClick.Invoke();
                Stage(5);
            }
            else if (stage == 5)
            {
                if (app.trials.Busy)
                    return;
                Check(session.CandidateIndex == 0 && session.Pieces(session.CurrentBuilding) == 0, "Incorrect response repeats stimulus without reward");
                Check(app.trials.CanPauseToVillage && ui.trial.visitButton.gameObject.activeSelf, "Village return control is available once the first house unlocks the village");
                ui.trial.visitButton.onClick.Invoke();
                Check(session.Paused && session.Screen == GameScreen.Village && ui.village.actionButton.gameObject.activeInHierarchy, "Pause to village works during first measured building");
                ui.village.actionButton.onClick.Invoke();
                Stage(6);
            }
            else if (stage == 6)
            {
                if (app.trials.Busy)
                    return;
                Check(!session.Paused && session.CandidateIndex == 0, "Resume preserves stimulus");
                Stage(7);
            }
            else if (stage == 7)
            {
                if (session.Screen == GameScreen.Trial)
                {
                    if (app.trials.Busy)
                        return;
                    var trial = definition.GetTrial(session);
                    Mesh expRef = app.SessionResolvedTrials != null
                        ? app.SessionResolvedTrials[session.CurrentBuilding][session.CandidateIndex].ReferenceMesh
                        : trial.EffectiveReferenceMesh;
                    Mesh expCand = app.SessionResolvedTrials != null
                        ? app.SessionResolvedTrials[session.CurrentBuilding][session.CandidateIndex].CandidateMesh
                        : (trial.structuralMatch ? trial.EffectiveReferenceMesh : trial.EffectiveMirroredMesh);
                    Check(ui.trial.reference.meshFilter.sharedMesh == expRef && ui.trial.candidate.meshFilter.sharedMesh == expCand, "Displayed meshes match stimulus " + trial.EffectiveModelId);
                    if (!SessionState.GetBool("MPRSmokeRendered", false))
                    {
                        CaptureModel(ui.trial.reference, "Migration/model-reference.png");
                        CaptureModel(ui.trial.candidate, "Migration/model-candidate.png");
                        CaptureUI(app, "Migration/trial.png");
                        SessionState.SetBool("MPRSmokeRendered", true);
                    }

                    if (session.IsBuilt(definition.IndexOf(definition.firstBuilding)) && session.CandidateIndex == 0 && !SessionState.GetBool("MPRSmokePausedObservatory", false))
                    {
                        int building = session.CurrentBuilding;
                        ui.trial.visitButton.onClick.Invoke();
                        var observatory = app.Village.buildings.First(b => b.definition != null && b.definition.opensObservatory);
                        observatory.button.onClick.Invoke();
                        Check(session.Screen == GameScreen.Observatory && session.Paused, "Observatory accessible during paused trial");
                        ui.observatory.backButton.onClick.Invoke();
                        Check(session.Paused && session.CurrentBuilding == building, "Return from observatory preserves paused building");
                        ui.village.actionButton.onClick.Invoke();
                        SessionState.SetBool("MPRSmokePausedObservatory", true);
                        return;
                    }

                    if (trial.structuralMatch)
                        ui.trial.servesButton.onClick.Invoke();
                    else
                        ui.trial.rejectsButton.onClick.Invoke();
                }
                else if (session.Screen == GameScreen.Village || session.Screen == GameScreen.FinalVillage)
                {
                    if (app.Village.Busy)
                        return;
                    Check(!app.Village.Composition.Completed && app.Village.buildings.All(b =>
                        b.completedArt.activeInHierarchy == b.Built &&
                        (b.plotArt == null || b.plotArt.activeInHierarchy != b.Built)),
                        "Initial composition preserves all session lot states");
                    if (session.Complete)
                    {
                        Check(session.CompletedBuildings == 5 && ui.village.restartButton != null && ui.village.restartButton.gameObject.activeInHierarchy && ui.village.actionLabel.text == "REINICIAR", "All five buildings complete and restart available");
                        Check(ui.village.completionBanner != null && ui.village.completionBanner.IsVisible, "Kingdom completion banner appears on FinalVillage without forcing restart");
                        Check(!ui.village.actionButton.gameObject.activeInHierarchy, "Return-to-trial button hidden when no trial is paused");
                        var patrols = app.Village.Composition.Patrols.Where(p => p.actor != null && p.actor.gameObject.activeInHierarchy);
                        Check(app.Village.Composition.HasActiveAnimals && patrols.Any(p => !p.animal), "Village contains authored residents and organic animals");
                        CaptureWorld(app.Village.cameraDrag.mapCamera, "Migration/village-complete.png");
                        var camera = app.Village.cameraDrag;
                        camera.Focus(new Vector2(10000, 10000));
                        Check(camera.transform.position.x < 30 && camera.transform.position.y < 30, "Camera drag bounds clamp navigation");
                        ui.village.restartButton.onClick.Invoke();
                        Check(ui.confirmation != null && ui.confirmation.IsOpen, "Restart button opens unified confirmation dialog");
                        ui.confirmation.cancelButton.onClick.Invoke();
                        Check(!ui.confirmation.IsOpen && app.Session.Complete && app.Session.Screen == GameScreen.FinalVillage, "Cancelling restart confirmation preserves completed kingdom");
                        ui.village.restartButton.onClick.Invoke();
                        Check(ui.confirmation.IsOpen, "Restart confirmation reopens cleanly");
                        ui.confirmation.confirmButton.onClick.Invoke();
                        Check(!app.Session.Complete && !app.Session.InitialTutorialHouseBuilt && app.Session.CurrentBuilding == -1 && ui.menu.gameObject.activeInHierarchy, "Restart confirmation clears session including first house and returns to menu");
                        ui.menu.startButton.onClick.Invoke();
                        Stage(8);
                        return;
                    }

                    if (!SessionState.GetBool("MPRSmokeVisitedObservatory", false) && session.IsBuilt(definition.IndexOf(definition.firstBuilding)))
                    {
                        var observatory = app.Village.buildings.First(b => b.definition != null && b.definition.opensObservatory);
                        Check((observatory.plotIcon == null || !observatory.plotIcon.gameObject.activeInHierarchy) &&
                            (observatory.label == null || !observatory.label.gameObject.activeInHierarchy) &&
                            (observatory.labelBackground == null || observatory.labelBackground.color.a <= 0.01f),
                            "Completed observatory retains no visible construction marker or label");
                        observatory.button.onClick.Invoke();
                        Check(ui.observatory.gameObject.activeInHierarchy, "Completed observatory opens");
                        CaptureUI(app, "Migration/observatory.png");
                        var target = ui.observatory.GetComponentsInChildren<CelestialTarget>().First();
                        target.OnPointerEnter(new PointerEventData(EventSystem.current));
                        Check(ui.observatory.objectName.text == target.objectName && ui.observatory.objectType.text == target.objectType, "Observatory information responds to pointer");
                        target.OnPointerExit(null);
                        ui.observatory.backButton.onClick.Invoke();
                        Check((observatory.plotIcon == null || !observatory.plotIcon.gameObject.activeInHierarchy) &&
                            (observatory.labelBackground == null || observatory.labelBackground.color.a <= 0.01f),
                            "Completed observatory marker remains absent after returning to village");
                        SessionState.SetBool("MPRSmokeVisitedObservatory", true);
                    }

                    var lockedMill = app.Village.Find(definition.buildings.First(b => b.prerequisite != null));
                    if (!app.Session.IsUnlocked(lockedMill.Index) && !SessionState.GetBool("MPRSmokeCheckedLockedDialog", false))
                    {
                        lockedMill.button.onClick.Invoke();
                        Check(ui.village.constructionDialog != null && ui.village.constructionDialog.IsOpen &&
                            ui.village.constructionDialog.IsLockedView && !ui.village.constructionDialog.confirmButton.interactable &&
                            ui.village.constructionDialog.prerequisiteIconImage != null &&
                            ui.village.constructionDialog.prerequisiteIconImage.color == Color.black &&
                            ui.village.constructionDialog.targetPreviewImage != null &&
                            ui.village.constructionDialog.targetPreviewImage.color == Color.black,
                            "Locked construction shows black silhouettes for unfinished prerequisite and target without allowing confirmation");
                        ui.village.constructionDialog.cancelButton.onClick.Invoke();
                        Check(!ui.village.constructionDialog.IsOpen && app.Session.Screen == GameScreen.Village,
                            "Cancelling locked dialog returns cleanly to village");
                        SessionState.SetBool("MPRSmokeCheckedLockedDialog", true);
                    }

                    int[] order =
                    {
                        1,
                        0,
                        3,
                        4,
                        2
                    };
                    int next = order.First(i => !app.Session.IsBuilt(i));
                    var building = app.Village.Find(definition.buildings[next]);
                    Check(building.button.interactable, "Next building is unlocked: " + building.definition.id);
                    building.button.onClick.Invoke();
                    Check(ui.village.constructionDialog != null && ui.village.constructionDialog.IsOpen &&
                        !ui.village.constructionDialog.IsLockedView && ui.village.constructionDialog.confirmButton.interactable,
                        "Available construction opens confirmation dialog: " + building.definition.id);
                    ui.village.constructionDialog.confirmButton.onClick.Invoke();
                }
            }
            else if (stage == 8)
            {
                if (ui.tutorialFirst.gameObject.activeInHierarchy)
                {
                    if (app.tutorial.CurrentStage == TutorialController.Stage.NarrativeIntro &&
                        ui.tutorialFirst.narrativeIntro != null && ui.tutorialFirst.narrativeIntro.advanceButton.IsInteractable())
                    {
                        ui.tutorialFirst.narrativeIntro.advanceButton.onClick.Invoke();
                        return;
                    }
                    if (app.tutorial.AdvanceUnlocked && ui.tutorialFirst.nextButton.IsInteractable())
                        ui.tutorialFirst.nextButton.onClick.Invoke();
                    return;
                }
                if (ui.tutorialSecond.gameObject.activeInHierarchy)
                {
                    if (app.tutorial.CurrentStage == TutorialController.Stage.GuidedCompatible &&
                        app.tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse &&
                        ui.tutorialSecond.servesButton.IsInteractable())
                        ui.tutorialSecond.servesButton.onClick.Invoke();
                    else if (app.tutorial.CurrentStage == TutorialController.Stage.GuidedIncompatible &&
                        app.tutorial.CurrentGuidedStep == TutorialController.GuidedSubStep.AwaitGuidedResponse &&
                        ui.tutorialSecond.rejectsButton.IsInteractable())
                        ui.tutorialSecond.rejectsButton.onClick.Invoke();
                    else if (app.tutorial.CurrentStage == TutorialController.Stage.IndependentPractice &&
                        ui.tutorialSecond.servesButton.IsInteractable() && ui.tutorialSecond.rejectsButton.IsInteractable())
                    {
                        if (app.tutorial.IndependentPracticeExpectedServes)
                            ui.tutorialSecond.servesButton.onClick.Invoke();
                        else
                            ui.tutorialSecond.rejectsButton.onClick.Invoke();
                    }
                    return;
                }
                if (session.Screen == GameScreen.Village && !app.Village.Busy)
                {
                    Check(session.InitialTutorialHouseBuilt && session.CompletedBuildings == 0, "Second run completes first house and reaches village cleanly");
                    var secondRunBuilding = app.Village.Find(definition.buildings[0]);
                    secondRunBuilding.button.onClick.Invoke();
                    ui.village.constructionDialog.confirmButton.onClick.Invoke();
                    return;
                }
                if (app.trials.Busy || session.Screen != GameScreen.Trial)
                    return;
                Check(session.CandidateIndex == 0 && session.Pieces(session.CurrentBuilding) == 0, "Second run starts cleanly");
                File.AppendAllText("Migration/play-validation.txt", "COMPLETE — real Play Mode flow passed\n");
                Stage(100);
                EditorApplication.isPlaying = false;
            }
        }
        catch (Exception exception)
        {
            failing = true;
            File.AppendAllText("Migration/play-validation.txt", "FAIL " + exception + "\n");
            Stage(100);
            EditorApplication.isPlaying = false;

        }
    }

    static void CaptureModel(ModelPresentation presentation, string path)
    {
        var target = presentation.surface.texture as RenderTexture;
        Check(target != null && target.IsCreated(), "Model RenderTexture exists");
        var previous = RenderTexture.active;
        RenderTexture.active = target;
        var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
        try
        {
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            Check(image.GetPixels32().Count(p => p.a > 0) > 100, "Model is rendered with visible pixels");
            Check(image.GetPixels32().Count(p => p.a == 0) > 100, "Model viewport preserves transparent background");
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(image);
        }
    }

    static void CaptureUI(GameApplication app, string path)
    {
        var canvas = app.ui.GetComponent<Canvas>();
        var oldMode = canvas.renderMode;
        var oldCamera = canvas.worldCamera;
        float oldDistance = canvas.planeDistance;
        var go = new GameObject("UI capture camera", typeof(Camera));
        var camera = go.GetComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = 450;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color32(25, 31, 37, 255);
        camera.cullingMask = 1 << 5;
        camera.nearClipPlane = .1f;
        camera.farClipPlane = 100;
        go.transform.position = new Vector3(0, 0, -10);
        var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        target.Create();
        camera.targetTexture = target;
        var previous = RenderTexture.active;
        var image = new Texture2D(1600, 900, TextureFormat.RGBA32, false);
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            canvas.renderMode = oldMode;
            canvas.worldCamera = oldCamera;
            canvas.planeDistance = oldDistance;
            Canvas.ForceUpdateCanvases();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    static void CaptureWorld(Camera camera, string path)
    {
        Canvas.ForceUpdateCanvases();
        var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
        target.Create();
        var previous = RenderTexture.active;
        var image = new Texture2D(1600, 900, TextureFormat.RGBA32, false);
        try
        {
            RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(image);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }

    static void ModeChanged(PlayModeStateChange mode)
    {
        int stage = SessionState.GetInt(Key, 0);
        if (mode != PlayModeStateChange.EnteredEditMode || stage == 0)
            return;
        PlayerSettings.runInBackground = SessionState.GetBool("MPRSmokeBackground", false);
        if (stage != 100)
            File.AppendAllText("Migration/play-validation.txt", "CANCELLED — Play Mode stopped before completion\n");
        SessionState.SetInt(Key, 0);
        if (Application.isBatchMode)
        {
            string result = File.ReadAllText("Migration/play-validation.txt");
            EditorApplication.Exit(result.Contains("COMPLETE —") && !result.Contains("FAIL ") ? 0 : 1);
        }
    }
}
