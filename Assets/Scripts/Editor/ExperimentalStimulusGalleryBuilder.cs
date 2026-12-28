using System;
using System.IO;
using MeuPequenoReino.Experimental.StimulusRedesign;
using MeuPequenoReino.StimulusBank;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MeuPequenoReino.Editor
{
    /// <summary>
    /// Builds the isolated E2 interactive experimental gallery scene reusing the approved Trial.prefab
    /// workshop interface without modifying Kingdom.unity, Village.unity, Trial.prefab or gameplay.
    /// </summary>
    public static class ExperimentalStimulusGalleryBuilder
    {
        public const string ScenePath = "Assets/Experimental/StimulusRedesign/Scenes/ExperimentalStimulusGallery.unity";
        private const string CatalogPath = "Assets/Experimental/StimulusRedesign/Data/ExperimentalStimulusCatalog.asset";
        private const string E3CatalogPath = "Assets/Experimental/StimulusRedesign/E3/Data/ShepardMetzlerE3Catalog.asset";
        private const string E4BankPath = "Assets/Data/StimulusBank/Data/ShepardMetzlerStimulusBank.asset";
        private const string TrialPrefabPath = "Assets/Prefabs/UI/Trial.prefab";

        [MenuItem("Meu Pequeno Reino/Experimental/Construir Cena da Galeria E4")]
        public static void Run()
        {
            try
            {
                string sceneDir = Path.GetDirectoryName(ScenePath).Replace("\\", "/");
                if (!AssetDatabase.IsValidFolder(sceneDir))
                    AssetDatabase.CreateFolder("Assets/Experimental/StimulusRedesign", "Scenes");

                var catalog = AssetDatabase.LoadAssetAtPath<ExperimentalStimulusCatalog>(CatalogPath);
                if (catalog == null)
                    throw new InvalidOperationException("Run ExperimentalStimulusGenerator.Run first: catalog missing at " + CatalogPath);

                var e3Catalog = AssetDatabase.LoadAssetAtPath<ShepardMetzlerE3Catalog>(E3CatalogPath);
                if (e3Catalog == null)
                    throw new InvalidOperationException("Run ShepardMetzlerE3Builder.Run first: E3 catalog missing at " + E3CatalogPath);

                var e4Bank = AssetDatabase.LoadAssetAtPath<ShepardMetzlerStimulusBank>(E4BankPath);
                if (e4Bank == null)
                    throw new InvalidOperationException("Run ShepardMetzlerBankBuilder.Run first: E4 bank missing at " + E4BankPath);

                var trialPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrialPrefabPath);
                if (trialPrefab == null)
                    throw new InvalidOperationException("Approved Trial.prefab missing at " + TrialPrefabPath);

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

                // Main camera (clean solid backdrop behind Canvas)
                var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                camGo.tag = "MainCamera";
                var cam = camGo.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.10f, 0.12f, 0.15f, 1f);
                cam.orthographic = true;

                // EventSystem using exclusively New Input System (InputSystemUIInputModule)
                var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                esGo.GetComponent<EventSystem>().sendNavigationEvents = true;

                // Approved 1600x900 CanvasScaler matching GameUI.prefab exactly!
                var canvasGo = new GameObject("GalleryWorkshopCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1600f, 900f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;

                // Instantiate approved Trial.prefab as a linked Prefab instance (ZERO changes to Trial.prefab!)
                var trialInstance = (GameObject)PrefabUtility.InstantiatePrefab(trialPrefab, canvasGo.transform);
                trialInstance.name = "ApprovedTrialWorkshop";
                var trialRt = trialInstance.GetComponent<RectTransform>();
                trialRt.anchorMin = Vector2.zero;
                trialRt.anchorMax = Vector2.one;
                trialRt.offsetMin = Vector2.zero;
                trialRt.offsetMax = Vector2.zero;
                trialRt.localScale = Vector3.one;

                var trialView = trialInstance.GetComponent<TrialView>();
                if (trialView == null)
                    throw new InvalidOperationException("TrialView component missing on Trial.prefab instance.");

                // Gallery Controller root
                var ctrlGo = new GameObject("ExperimentalStimulusGallery", typeof(ExperimentalStimulusGalleryController));
                var ctrl = ctrlGo.GetComponent<ExperimentalStimulusGalleryController>();
                ctrl.catalog = catalog;
                ctrl.e3Catalog = e3Catalog;
                ctrl.e4Bank = e4Bank;
                ctrl.trialView = trialView;

                EditorSceneManager.SaveScene(scene, ScenePath);
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Debug.Log($"[ExperimentalStimulusGalleryBuilder] SUCCESS! Saved isolated gallery scene at {ScenePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError("[ExperimentalStimulusGalleryBuilder] FAILED: " + ex);
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        [MenuItem("Meu Pequeno Reino/Experimental/Build Windows x64 da Galeria E2")]
        public static void BuildStandaloneGalleryWindows64()
        {
            const string outputExe = @"D:\MPR-Stimulus-Build\MeuPequenoReino-StimulusGallery.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(outputExe));

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outputExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[ExperimentalStimulusGalleryBuilder] Windows64 Build result={report.summary.result}, errors={report.summary.totalErrors}, path={outputExe}");
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
