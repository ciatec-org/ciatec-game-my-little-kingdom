using System;
using System.IO;
using System.Linq;
using MeuPequenoReino;
using MeuPequenoReino.Core;
using MeuPequenoReino.Gallery;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Real player-loop input, movement and editable-Tilemap checks in an isolated test run.</summary>
[InitializeOnLoad]
public static class VillageInteractionChecks
{
    const string Key = "MPRInteractionStage";
    static Mouse mouse;
    static Keyboard keyboard;
    static Vector2 start, drag;
    static Vector3 cameraStart;
    static VillagePrototype.Patrol[] walkers;
    static Transform[] animalRoots;
    static SpriteRenderer[] animalPictures;
    static Vector3[] walkerPositions;
    static float zoomStart;
    static Vector3[] animalPositions;
    static Sprite[] animalFrames;
    static double nextTick, stageStarted;
    static bool savedInputSettings;
    static InputSettings.BackgroundBehavior previousBackground;
    static InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
    static VillageInteractionChecks()
    {
        Install();
    }

    [InitializeOnEnterPlayMode]
    static void Enter(EnterPlayModeOptions options)
    {
        Install();
    }

    static void Install()
    {
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged -= Stopped;
        EditorApplication.playModeStateChanged += Stopped;
    }

    public static void RunWithStructure()
    {
        KingdomValidation.Run();
        Run();
    }

    [MenuItem("Meu Pequeno Reino/Verificar interação da vila em Play Mode")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Execute a verificação a partir do modo de edição.");
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
            if (UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty)
                throw new InvalidOperationException("Salve as cenas modificadas antes de executar esta verificação.");
        Directory.CreateDirectory("Migration");
        File.WriteAllText("Migration/interaction-validation.txt", "RUNNING\n");
        SessionState.SetInt(Key, 1);
        SessionState.SetFloat("MPRInteractionStart", (float)EditorApplication.timeSinceStartup);
        SessionState.SetBool("MPRInteractionBackground", PlayerSettings.runInBackground);
        EditorApplication.isPaused = false;
        Application.runInBackground = true;
        EditorSceneManager.OpenScene("Assets/Scenes/Kingdom.unity");
        EditorApplication.isPlaying = true;
    }

    static void Check(bool value, string description)
    {
        if (!value)
            throw new InvalidOperationException(description);
        File.AppendAllText("Migration/interaction-validation.txt", "PASS " + description + "\n");
    }

    static void Stage(int stage)
    {
        SessionState.SetInt(Key, stage);
        stageStarted = EditorApplication.timeSinceStartup;
    }

    static void State(Vector2 point, bool held, float wheel = 0)
    {
        mouse.MakeCurrent();
        var state = new MouseState
        {
            position = point,
            scroll = new Vector2(0, wheel)
        };
        if (held)
            state = state.WithButton(MouseButton.Left);
        InputSystem.QueueStateEvent(mouse, state);
    }

    static void Keys(params Key[] pressed)
    {
        if (keyboard == null)
            return;
        keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(pressed));
    }

    static void Tick()
    {
        int stage = SessionState.GetInt(Key, 0);
        if (stage == 0 || stage == 100)
            return;
        EditorApplication.QueuePlayerLoopUpdate();
        if (EditorApplication.isPaused)
            EditorApplication.isPaused = false;
        if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < nextTick)
            return;
        nextTick = EditorApplication.timeSinceStartup + .1;
        try
        {
            if (EditorApplication.timeSinceStartup - SessionState.GetFloat("MPRInteractionStart", 0) > 90)
                throw new TimeoutException("Interaction test timed out.");
            var app = UnityEngine.Object.FindFirstObjectByType<GameApplication>();
            if (app == null || app.Village == null)
                return;
            Application.runInBackground = true;
            var world = app.Village;
            double elapsed = EditorApplication.timeSinceStartup - stageStarted;
            if (stage == 1)
            {
                app.ShowVillage();
                Check(world.GetComponentsInChildren<Canvas>(true).All(c => c.worldCamera == world.cameraDrag.mapCamera),
                    "World-space UI uses the authored scene camera");
                if (!savedInputSettings)
                {
                    previousBackground = InputSystem.settings.backgroundBehavior;
                    previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
                    savedInputSettings = true;
                }
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode =
                    InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                mouse = InputSystem.AddDevice<Mouse>("KingdomTestMouse");
                mouse.MakeCurrent();
                keyboard = InputSystem.AddDevice<Keyboard>("KingdomTestKeyboard");
                keyboard.MakeCurrent();
                cameraStart = world.cameraDrag.transform.position;
                start = new Vector2(Screen.width * .5f, Screen.height * .5f);
                drag = start + new Vector2(120, 0);
                var activePatrols = world.Composition.Patrols.Where(p => p.actor != null && p.actor.gameObject.activeInHierarchy).ToArray();
                walkers = activePatrols.Where(p => !p.animal).ToArray();
                var ecosystem = world.Composition.AnimalEcosystem;
                if (ecosystem != null && ecosystem.ReplaceLegacyAnimalPatrols)
                {
                    animalRoots = ecosystem.Agents.Where(a => a.IsActive).Select(a => a.Root).ToArray();
                    animalPictures = animalRoots.Select(root => root.GetComponentInChildren<SpriteRenderer>()).ToArray();
                }
                else
                {
                    var animals = activePatrols.Where(p => p.animal).ToArray();
                    animalRoots = animals.Select(a => a.actor).ToArray();
                    animalPictures = animals.Select(a => a.picture).ToArray();
                }
                walkerPositions = walkers.Select(v => v.actor.position).ToArray();
                animalPositions = animalRoots.Select(root => root.position).ToArray();
                animalFrames = animalPictures.Select(picture => picture.sprite).ToArray();
                State(start, true);
                Stage(2);
            }
            else if (stage == 2 && elapsed > .25)
            {
                State(drag, true);
                Stage(3);
            }
            else if (stage == 3 && elapsed > .35)
            {
                Check(world.cameraDrag.DraggedThisGesture && Vector3.Distance(cameraStart, world.cameraDrag.transform.position) > .01f, "Synthetic mouse drag moves native world camera");
                State(drag, false);
                Stage(4);
            }
            else if (stage == 4 && elapsed > .25)
            {
                world.cameraDrag.Locked = true;
                cameraStart = world.cameraDrag.transform.position;
                State(start, true);
                Stage(5);
            }
            else if (stage == 5 && elapsed > .25)
            {
                State(drag, true);
                Stage(6);
            }
            else if (stage == 6 && elapsed > .35)
            {
                Check(Vector3.Distance(cameraStart, world.cameraDrag.transform.position) < .0001f, "Construction camera lock blocks drag");
                State(drag, false);
                world.cameraDrag.Locked = false;
                var layout = world.Layout;
                var closedRoad = layout.Navigation(false, false);
                var layer = layout.Roads.First(r => r.Scope == VillageEditScope.Shared && !r.Rural);
                var cell = closedRoad.Keys.First(c => layout.RoadOwner(c, false) == layer &&
                    layout.FindLayer(VillageEditScope.Initial, false).Map.GetTile(VillageAuthoringLayout.TileCell(c)) == null);
                var position = VillageAuthoringLayout.TileCell(cell);
                var tile = layer.Map.GetTile(position);
                layer.Map.SetTile(position, null);
                Check(!layout.Navigation(false, false).ContainsKey(cell), "Removing an authored path changes the navigation graph");
                layer.Map.SetTile(position, tile);
                Check(layout.Navigation(false, false).ContainsKey(cell), "Restoring the path restores connectivity");
                zoomStart = world.cameraDrag.mapCamera.orthographicSize;
                State(start, false, 1);
                Stage(7);
            }
            else if (stage == 7 && elapsed > 8)
            {
                Check(world.cameraDrag.mapCamera.orthographicSize < zoomStart, "Synthetic wheel zooms the playable village");
                Check(walkers.Where((v, i) => Vector3.Distance(v.actor.position, walkerPositions[i]) > .01f).Any(),
                    "Authored residents move in the player loop");
                Check(animalRoots.Where((root, i) => root != null && Vector3.Distance(root.position, animalPositions[i]) > .01f).Any(),
                    "Authored animals patrol their habitats");
                Check(animalPictures.Where((picture, i) => picture != null && picture.sprite != animalFrames[i]).Any(), "Animal animation frames advance");
                Check(EventSystem.current == null || !EventSystem.current.sendNavigationEvents,
                    "Village camera suspends UI navigation events while active");
                world.cameraDrag.SetView(world.Layout.PresentationCenter, 6f);
                cameraStart = world.cameraDrag.transform.position;
                Keys(UnityEngine.InputSystem.Key.D);
                Stage(71);
            }
            else if (stage == 71 && elapsed > .25)
            {
                Check(world.cameraDrag.transform.position.x > cameraStart.x + .05f, "WASD moves the playable village camera");
                Keys();
                cameraStart = world.cameraDrag.transform.position;
                Keys(UnityEngine.InputSystem.Key.LeftArrow, UnityEngine.InputSystem.Key.UpArrow);
                Stage(72);
            }
            else if (stage == 72 && elapsed > .25)
            {
                Check(world.cameraDrag.transform.position.x < cameraStart.x - .05f &&
                    world.cameraDrag.transform.position.y > cameraStart.y + .05f,
                    "Arrow keys move the playable village camera alongside WASD");
                Keys();
                var bridge = world.buildings.First(b => b.isBridge);
                world.cameraDrag.Focus(bridge.transform.position);
                start = world.cameraDrag.mapCamera.WorldToScreenPoint(bridge.labelBackground.rectTransform.TransformPoint(bridge.labelBackground.rectTransform.rect.center));
                State(start, false);
                Stage(8);
            }
            else if (stage == 8 && elapsed > .25)
            {
                State(start, true);
                Stage(9);
            }
            else if (stage == 9 && elapsed > .25)
            {
                State(start, false);
                Stage(10);
            }
            else if (stage == 10 && elapsed > .35)
            {
                var bridge = world.buildings.First(b => b.isBridge);
                var dialog = app.ui.village.constructionDialog;
                Check(dialog != null && dialog.IsOpen && !dialog.IsLockedView && dialog.DisplayedBuilding == bridge.definition,
                    "Mouse click selects a construction and opens confirmation dialog");
                Check(world.cameraDrag.InputBlocked && (EventSystem.current == null || EventSystem.current.sendNavigationEvents),
                    "Confirmation dialog blocks village camera input and enables dialog keyboard navigation");
                Check(VillagePopulationPresenter.ComputePopulation(0) == 0 &&
                    VillagePopulationPresenter.ComputePopulation(1) == 1 &&
                    VillagePopulationPresenter.ComputePopulation(6) == 6 &&
                    app.ui.village.population != null &&
                    app.ui.village.population.DisplayedPopulation == app.Session.Population,
                    "Population grows strictly by completed constructions (1 per building) and stays synced with HUD");
                Check(app.ui.village.dayNightClock != null &&
                    Mathf.Abs(app.ui.village.dayNightClock.SynchronizedCyclePosition - world.Lighting.CyclePosition) < 0.02f,
                    "Visual day/night clock stays synchronized with GalleryLightingCycle");
                Canvas.ForceUpdateCanvases();
                var buttonRect = (RectTransform)dialog.confirmButton.transform;
                start = RectTransformUtility.WorldToScreenPoint(null, buttonRect.TransformPoint(buttonRect.rect.center));
                State(start, false);
                Stage(11);
            }
            else if (stage == 11 && elapsed > .25)
            {
                State(start, true);
                Stage(12);
            }
            else if (stage == 12 && elapsed > .25)
            {
                State(start, false);
                Stage(13);
            }
            else if (stage == 13 && elapsed > .35)
            {
                var bridge = world.buildings.First(b => b.isBridge);
                Check(app.Session.Screen == GameScreen.Trial && app.Session.CurrentBuilding == app.definition.IndexOf(bridge.definition), "Mouse click on confirmation dialog starts selected construction");
                Check(EventSystem.current == null || EventSystem.current.sendNavigationEvents,
                    "Entering trial restores UI navigation events without conflict");
                File.AppendAllText("Migration/interaction-validation.txt", "COMPLETE — input and village interactions passed\n");
                Finish();
            }
        }
        catch (Exception exception)
        {
            File.AppendAllText("Migration/interaction-validation.txt", "FAIL " + exception + "\n");
            Finish();
        }
    }

    static void Finish()
    {
        if (mouse != null)
        {
            InputSystem.RemoveDevice(mouse);
            mouse = null;
        }
        if (keyboard != null)
        {
            InputSystem.RemoveDevice(keyboard);
            keyboard = null;
        }

        RestoreInputSettings();
        Stage(100);
        EditorApplication.isPlaying = false;
    }

    static void RestoreInputSettings()
    {
        if (!savedInputSettings)
            return;
        InputSystem.settings.backgroundBehavior = previousBackground;
        InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
        savedInputSettings = false;
    }

    static void Stopped(PlayModeStateChange mode)
    {
        int stage = SessionState.GetInt(Key, 0);
        if (mode != PlayModeStateChange.EnteredEditMode || stage == 0)
            return;
        if (mouse != null)
        {
            if (InputSystem.devices.Contains(mouse))
                InputSystem.RemoveDevice(mouse);
            mouse = null;
        }
        if (keyboard != null)
        {
            if (InputSystem.devices.Contains(keyboard))
                InputSystem.RemoveDevice(keyboard);
            keyboard = null;
        }
        RestoreInputSettings();
        PlayerSettings.runInBackground = SessionState.GetBool("MPRInteractionBackground", false);
        if (stage != 100)
            File.AppendAllText("Migration/interaction-validation.txt", "CANCELLED — Play Mode stopped before completion\n");
        SessionState.SetInt(Key, 0);
        if (Application.isBatchMode)
        {
            string result = File.ReadAllText("Migration/interaction-validation.txt");
            EditorApplication.Exit(result.Contains("COMPLETE —") && !result.Contains("FAIL ") ? 0 : 1);
        }
    }
}
