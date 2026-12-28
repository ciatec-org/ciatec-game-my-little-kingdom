using System;
using System.Collections.Generic;
using System.Linq;
using MeuPequenoReino.StimulusBank;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino.Experimental.StimulusRedesign
{
    public enum GalleryViewMode
    {
        E4StimulusBank = 0,
        E3Refinement = 1,
        LegacyE1E2 = 2
    }

    /// <summary>
    /// Isolated E2/E3/E4 interactive validation gallery reusing the approved Trial.prefab workshop
    /// interface without modifying Kingdom.unity, Village.unity, Trial.prefab or gameplay.
    ///
    /// Primary E4 mode provides full interactive exploration of the 260-identity scalable
    /// Shepard-Metzler stimulus bank: browsing, search by stable stimulus_id, filtering by
    /// provisional complexity (N1-N5) and cube count (5-8), axis/angle/MATCH/NON_MATCH controls,
    /// inspection of approved & rejected presentation configurations, random validated sampling,
    /// 5-level comparative grid + bank distribution overview, and developer-only diagnostics.
    /// </summary>
    public sealed class ExperimentalStimulusGalleryController : MonoBehaviour
    {
        public ExperimentalStimulusCatalog catalog;
        public ShepardMetzlerE3Catalog e3Catalog;
        public ShepardMetzlerStimulusBank e4Bank;
        public TrialView trialView;

        private static readonly float[] LegacyAngles = { 0f, 30f, 45f, 60f, 90f, 120f, 135f, 150f, 180f };
        private static readonly float[] ApprovedAngles = { 0f, 45f, 90f, 135f, 180f, 225f };
        private static readonly Vector3[] InitialRefPresets =
        {
            Vector3.zero,
            new Vector3(0f, 90f, 0f),
            new Vector3(90f, 0f, 0f),
            new Vector3(0f, 0f, 90f),
            new Vector3(0f, 25f, 0f)
        };
        private static readonly string[] InitialRefLabels = { "R0(0°)", "R1(Y90°)", "R2(X90°)", "R3(Z90°)", "Y+25°" };
        private static readonly Quaternion LegacyStudioView = Quaternion.Euler(22f, -34f, 0f);

        private GalleryViewMode viewMode = GalleryViewMode.E4StimulusBank;

        // E4 Stimulus Bank state
        private readonly List<GeometricIdentityRecord> filteredE4Identities = new();
        private int currentE4FilteredIndex;
        private int e4ComplexityFilter; // 0=All, 1..5
        private int e4CubeFilter;       // 0=All, 5..8
        private string e4SearchQuery = "";
        private int e4ConfigCursor = -1;
        private bool e4InspectingRejected;
        private bool e4HasActiveConfig;
        private TrialPresentationConfig e4ActiveConfig;
        private int e4SampleCounter = 1;
        private bool e4CompareLevelsMode;
        private int e4ComparePageOffset;

        // E3 state
        private bool useRefinedE3Visual = true;
        private int currentE3ItemIndex;
        private int currentE3ShadeIndex;
        private int currentCameraIndex = 1;
        private int currentInitialRefIndex;
        private int currentFlaggedPoseIndex = -1;
        private bool diagnosticHudVisible;

        // Legacy E1-E2 state
        private ExperimentalStimulusFamily currentFamily = ExperimentalStimulusFamily.SimplifiedShepardMetzler;
        private int currentShapeIndex;
        private int currentFinishIndex;
        private bool overviewMode;
        private int overviewColumnOffset;

        // Shared orientation state
        private bool isNonMatch;
        private int currentAxisIndex = 1; // 0=X, 1=Y, 2=Z
        private int currentAngleIndex = 2; // 90 deg in ApprovedAngles

        private Quaternion refInspectOffset = Quaternion.identity;
        private Quaternion candInspectOffset = Quaternion.identity;
        private bool draggingRef;
        private bool draggingCand;
        private Vector2 lastPointerPos;

        private StimulusCameraConfig[] cameraPresets;

        // UI references
        private Canvas overlayCanvas;
        private GameObject e4ToolbarRoot;
        private GameObject e3ToolbarRoot;
        private GameObject legacyToolbarRoot;
        private GameObject overviewPanelRoot;
        private GameObject diagnosticPanelRoot;
        private Text diagnosticBodyText;
        private Text infoBannerText;
        private Text overviewHeaderText;

        // E4 UI controls
        private Text e4ShapeLabelText;
        private Text e4LevelFilterLabel;
        private Text e4CubeFilterLabel;
        private Text e4ConditionLabel;
        private Text e4AxisAngleLabel;
        private Text e4ConfigStatusLabel;
        private Text e4CompareButtonLabel;
        private Text e4DiagButtonLabel;
        private Button e4DiagButton;
        private Button e4RejectedButton;
        private InputField e4SearchInput;

        // E3 UI controls
        private Text e3ShapeLabelText;
        private Text e3VisualButtonLabel;
        private Text e3ShadeButtonLabel;
        private Text e3CameraButtonLabel;
        private Text e3DiagButtonLabel;
        private Text e3ConditionButtonLabel;
        private Text e3AxisAngleLabelText;
        private Text e3InitialRefButtonLabel;
        private Text e3FlaggedButtonLabel;
        private Button e3VisualButton;
        private Button e3CameraButton;
        private Button e3DiagButton;

        // Legacy UI controls
        private Text legacyShapeLabelText;
        private Text legacyConditionLabelText;
        private Text legacyAxisAngleLabelText;
        private Text legacyOverviewButtonLabel;
        private readonly List<Button> familyButtons = new();
        private readonly List<Button> finishButtons = new();

        // Shared 5-column x 2-row comparative rigs (used for both E4 N1-N5 comparison AND E1-E2 5-family overview!)
        private sealed class OverviewRig
        {
            public GameObject rigRoot;
            public Camera cam;
            public MeshFilter meshFilter;
            public MeshRenderer meshRenderer;
            public RenderTexture rt;
            public RawImage rawImage;
            public Text caption;
            public Button clickButton;
            public string boundId;
            public bool boundIsE4;
        }

        private readonly List<OverviewRig> overviewRigs = new();
        private readonly List<Text> overviewColumnHeaders = new();
        private const int OverviewRowsPerColumn = 2;

        // =========================================================================
        // PUBLIC PROPERTIES (TESTS & CAPTURE SCRIPTS)
        // =========================================================================

        public GalleryViewMode CurrentViewMode => viewMode;
        public bool IsE4Mode => viewMode == GalleryViewMode.E4StimulusBank && e4Bank != null && e4Bank.identities != null && e4Bank.identities.Length > 0;
        public bool IsE3Mode => viewMode == GalleryViewMode.E3Refinement && e3Catalog != null && e3Catalog.items != null && e3Catalog.items.Length > 0;
        public bool IsRefinedE3Visual => useRefinedE3Visual;
        public bool IsDiagnosticHudVisible => diagnosticHudVisible;
        public bool IsE4CompareLevelsMode => e4CompareLevelsMode;
        public bool IsE4InspectingRejected => e4InspectingRejected;
        public int FilteredE4Count => filteredE4Identities.Count;
        public int CurrentE4ComplexityFilter => e4ComplexityFilter;
        public int CurrentE4CubeFilter => e4CubeFilter;
        public bool IsNonMatch => isNonMatch;
        public bool IsOverviewMode => overviewMode;
        public ExperimentalStimulusFamily CurrentFamily => currentFamily;
        public int CurrentFinishIndex => currentFinishIndex;
        public Vector3 CurrentAxis => currentAxisIndex == 0 ? Vector3.right : (currentAxisIndex == 1 ? Vector3.up : Vector3.forward);
        public Quaternion ReferenceInspectOffset => refInspectOffset;
        public Quaternion CandidateInspectOffset => candInspectOffset;
        public ShepardMetzlerPerceptualAuditor.OrientationAuditReport LastReferenceAudit { get; private set; }
        public ShepardMetzlerPerceptualAuditor.OrientationAuditReport LastCandidateAudit { get; private set; }

        public float CurrentAngleDegrees
        {
            get
            {
                var arr = viewMode == GalleryViewMode.LegacyE1E2 ? LegacyAngles : ApprovedAngles;
                return arr[Mathf.Clamp(currentAngleIndex, 0, arr.Length - 1)];
            }
        }

        public bool TryGetCurrentE4Identity(out GeometricIdentityRecord record)
        {
            if (IsE4Mode && filteredE4Identities.Count > 0)
            {
                record = filteredE4Identities[Mathf.Clamp(currentE4FilteredIndex, 0, filteredE4Identities.Count - 1)];
                return true;
            }
            record = default;
            return false;
        }

        public ShepardMetzlerE3Item CurrentE3Item
        {
            get
            {
                if (e3Catalog == null || e3Catalog.items == null || e3Catalog.items.Length == 0) return null;
                return e3Catalog.items[Mathf.Clamp(currentE3ItemIndex, 0, e3Catalog.items.Length - 1)];
            }
        }

        public ExperimentalStimulusItem CurrentItem
        {
            get
            {
                if (catalog == null) return null;
                var list = catalog.GetByFamily(currentFamily);
                if (list.Count == 0) return null;
                return list[Mathf.Clamp(currentShapeIndex, 0, list.Count - 1)];
            }
        }

        public StimulusCameraConfig ActiveCameraConfig
        {
            get
            {
                if (IsE4Mode) return e4Bank.standardizedCamera;
                EnsureCameraPresets();
                return cameraPresets[Mathf.Clamp(currentCameraIndex, 0, cameraPresets.Length - 1)];
            }
        }

        // =========================================================================
        // LIFECYCLE
        // =========================================================================

        private void Awake()
        {
            EnsureCameraPresets();
            if (e4Bank != null && e4Bank.identities != null && e4Bank.identities.Length > 0)
            {
                viewMode = GalleryViewMode.E4StimulusBank;
                currentAngleIndex = 2; // 90 deg
                RefreshE4FilteredList(preserveCurrentId: false);
            }
            else if (e3Catalog != null && e3Catalog.items != null && e3Catalog.items.Length > 0)
            {
                viewMode = GalleryViewMode.E3Refinement;
                currentAngleIndex = 2;
                currentCameraIndex = FindCameraIndex(e3Catalog.recommendedCamera.id, 1);
            }
            else
            {
                viewMode = GalleryViewMode.LegacyE1E2;
                currentAngleIndex = 4;
                currentCameraIndex = 0;
            }
        }

        private void Start()
        {
            if (trialView != null)
            {
                trialView.gameObject.SetActive(true);
                if (trialView.villagerQueue != null)
                {
                    trialView.villagerQueue.ResetForNewSession(202612);
                    if (trialView.portrait != null)
                    {
                        trialView.portrait.PresentAppearance(trialView.villagerQueue.ActiveIdentity, animateArrival: false, Color.white);
                        trialView.portrait.SetFrozen(true);
                    }
                    trialView.villagerQueue.SetFrozen(true);
                }
                trialView.environment?.ApplyPreviewCycle(0.45f, 0f);
                trialView.environment?.SetExternalFreeze(true);

                if (trialView.servesButton != null) trialView.servesButton.interactable = true;
                if (trialView.rejectsButton != null) trialView.rejectsButton.interactable = true;
                if (trialView.visitButton != null) trialView.visitButton.gameObject.SetActive(false);
                var progRow = trialView.transform.Find("ConstructionProgressRow");
                if (progRow != null) progRow.gameObject.SetActive(false);
                if (trialView.reference != null) trialView.reference.gameObject.SetActive(true);
                if (trialView.candidate != null) trialView.candidate.gameObject.SetActive(true);
            }

            BuildGalleryOverlayUI();
            BuildDiagnosticOverlayUI();
            BuildOverviewGridUI();
            SetViewMode(viewMode);
            SetDiagnosticHudVisible(false);
            SetOverviewMode(false);
        }

        private void OnDestroy()
        {
            for (int i = 0; i < overviewRigs.Count; i++)
            {
                var r = overviewRigs[i];
                if (r.cam != null) r.cam.targetTexture = null;
                if (r.rt != null) { r.rt.Release(); Destroy(r.rt); }
                if (r.rigRoot != null) Destroy(r.rigRoot);
            }
            overviewRigs.Clear();
        }

        private void Update()
        {
            HandleKeyboardShortcuts();
            HandleIndependentDragRotation();
        }

        private void EnsureCameraPresets()
        {
            if (cameraPresets != null && cameraPresets.Length > 0) return;
            if (e3Catalog != null && e3Catalog.cameraBenchmarks != null && e3Catalog.cameraBenchmarks.Length > 0)
            {
                cameraPresets = new StimulusCameraConfig[e3Catalog.cameraBenchmarks.Length];
                for (int i = 0; i < e3Catalog.cameraBenchmarks.Length; i++)
                    cameraPresets[i] = e3Catalog.cameraBenchmarks[i].config;
            }
            else
            {
                cameraPresets = new[]
                {
                    StimulusCameraConfig.BaselineOrtho,
                    StimulusCameraConfig.ElevatedOrtho,
                    StimulusCameraConfig.TrimetricOrtho,
                    StimulusCameraConfig.GentlePerspMatched,
                    StimulusCameraConfig.ModeratePerspElevated
                };
            }
        }

        private int FindCameraIndex(string id, int fallbackIndex)
        {
            EnsureCameraPresets();
            if (!string.IsNullOrEmpty(id))
            {
                for (int i = 0; i < cameraPresets.Length; i++)
                    if (cameraPresets[i].id == id) return i;
            }
            return Mathf.Clamp(fallbackIndex, 0, cameraPresets.Length - 1);
        }

        private void HandleKeyboardShortcuts()
        {
            // Do not hijack keyboard shortcuts while user is typing in the search input field
            if (e4SearchInput != null && e4SearchInput.isFocused)
                return;

            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.leftArrowKey.wasPressedThisFrame) StepShape(-1);
            else if (kb.rightArrowKey.wasPressedThisFrame) StepShape(1);
            else if (kb.mKey.wasPressedThisFrame) SetNonMatch(!isNonMatch);
            else if (kb.aKey.wasPressedThisFrame) StepAxis(1);
            else if (kb.upArrowKey.wasPressedThisFrame) StepAngle(1);
            else if (kb.downArrowKey.wasPressedThisFrame) StepAngle(-1);
            else if (kb.rKey.wasPressedThisFrame) ResetOrientations();
            else if (kb.dKey.wasPressedThisFrame && (IsE4Mode || IsE3Mode)) SetDiagnosticHudVisible(!diagnosticHudVisible);
            else if (IsE4Mode)
            {
                if (kb.lKey.wasPressedThisFrame) StepE4ComplexityFilter();
                else if (kb.nKey.wasPressedThisFrame) StepE4CubeFilter();
                else if (kb.gKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) SampleRandomValidatedE4Configuration();
                else if (kb.pKey.wasPressedThisFrame) StepE4PresentationConfig(rejectedOnly: false);
                else if (kb.xKey.wasPressedThisFrame) StepE4PresentationConfig(rejectedOnly: true);
                else if (kb.tabKey.wasPressedThisFrame) SetE4CompareLevelsMode(!e4CompareLevelsMode);
            }
            else if (IsE3Mode)
            {
                if (kb.vKey.wasPressedThisFrame) SetRefinedE3Visual(!useRefinedE3Visual);
                else if (kb.fKey.wasPressedThisFrame) StepE3Shade(1);
                else if (kb.cKey.wasPressedThisFrame)
                {
                    if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed) StepCamera(1);
                    else ToggleBaselineVsRecommendedCamera();
                }
                else if (kb.oKey.wasPressedThisFrame) StepInitialRefOrientation(1);
                else if (kb.pKey.wasPressedThisFrame) StepFlaggedPose();
            }
            else
            {
                if (kb.fKey.wasPressedThisFrame) StepFinish(1);
                else if (kb.tabKey.wasPressedThisFrame) SetOverviewMode(!overviewMode);
                else if (kb.digit1Key.wasPressedThisFrame) SelectFamily(ExperimentalStimulusFamily.SimplifiedShepardMetzler);
                else if (kb.digit2Key.wasPressedThisFrame) SelectFamily(ExperimentalStimulusFamily.CompactPolycubes);
                else if (kb.digit3Key.wasPressedThisFrame) SelectFamily(ExperimentalStimulusFamily.SolidSculpturalVolumes);
                else if (kb.digit4Key.wasPressedThisFrame) SelectFamily(ExperimentalStimulusFamily.ModularPrisms);
                else if (kb.digit5Key.wasPressedThisFrame) SelectFamily(ExperimentalStimulusFamily.ConnectedGeometricVolumes);
            }
        }

        private void HandleIndependentDragRotation()
        {
            if (overviewMode || e4CompareLevelsMode || trialView == null) return;
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 pos = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                draggingRef = IsPointerOverPresentation(trialView.reference, pos);
                draggingCand = !draggingRef && IsPointerOverPresentation(trialView.candidate, pos);
                lastPointerPos = pos;
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                draggingRef = false;
                draggingCand = false;
            }
            else if (mouse.leftButton.isPressed && (draggingRef || draggingCand))
            {
                Vector2 delta = pos - lastPointerPos;
                lastPointerPos = pos;
                if (delta.sqrMagnitude > 0.01f)
                {
                    Quaternion spin = Quaternion.AngleAxis(-delta.x * 0.45f, Vector3.up) * Quaternion.AngleAxis(delta.y * 0.45f, Vector3.right);
                    if (draggingRef) refInspectOffset = spin * refInspectOffset;
                    else if (draggingCand) candInspectOffset = spin * candInspectOffset;
                    UpdatePosesOnly();
                }
            }
        }

        private static bool IsPointerOverPresentation(ModelPresentation pres, Vector2 screenPos)
        {
            if (pres == null || pres.surface == null) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(pres.surface.rectTransform, screenPos, null);
        }

        // =========================================================================
        // MODE SWITCHING & E4 BANK API
        // =========================================================================

        public void SetViewMode(GalleryViewMode mode)
        {
            if (mode == GalleryViewMode.E4StimulusBank && (e4Bank == null || e4Bank.identities == null || e4Bank.identities.Length == 0))
                mode = (e3Catalog != null && e3Catalog.items != null && e3Catalog.items.Length > 0) ? GalleryViewMode.E3Refinement : GalleryViewMode.LegacyE1E2;
            else if (mode == GalleryViewMode.E3Refinement && (e3Catalog == null || e3Catalog.items == null || e3Catalog.items.Length == 0))
                mode = GalleryViewMode.LegacyE1E2;

            viewMode = mode;
            overviewMode = false;
            e4CompareLevelsMode = false;
            if (overviewPanelRoot != null) overviewPanelRoot.SetActive(false);

            if (viewMode == GalleryViewMode.LegacyE1E2)
            {
                diagnosticHudVisible = false;
                if (diagnosticPanelRoot != null) diagnosticPanelRoot.SetActive(false);
                currentAngleIndex = Mathf.Clamp(currentAngleIndex, 0, LegacyAngles.Length - 1);
            }
            else
            {
                currentAngleIndex = Mathf.Clamp(currentAngleIndex, 0, ApprovedAngles.Length - 1);
            }

            if (e4ToolbarRoot != null) e4ToolbarRoot.SetActive(viewMode == GalleryViewMode.E4StimulusBank);
            if (e3ToolbarRoot != null) e3ToolbarRoot.SetActive(viewMode == GalleryViewMode.E3Refinement);
            if (legacyToolbarRoot != null) legacyToolbarRoot.SetActive(viewMode == GalleryViewMode.LegacyE1E2);

            if (viewMode == GalleryViewMode.E4StimulusBank)
            {
                RefreshE4FilteredList(preserveCurrentId: true);
                SyncFirstValidE4ConfigForCurrent();
            }

            ApplySelection();
        }

        public void SetE4Mode(bool enabled) => SetViewMode(enabled ? GalleryViewMode.E4StimulusBank : GalleryViewMode.E3Refinement);
        public void SetE3Mode(bool enabled) => SetViewMode(enabled ? GalleryViewMode.E3Refinement : GalleryViewMode.LegacyE1E2);

        public void SetE4ComplexityFilter(int level)
        {
            e4ComplexityFilter = Mathf.Clamp(level, 0, 5);
            RefreshE4FilteredList(preserveCurrentId: false);
            SyncFirstValidE4ConfigForCurrent();
            ApplySelection();
        }

        public void StepE4ComplexityFilter() => SetE4ComplexityFilter((e4ComplexityFilter + 1) % 6);

        public void SetE4CubeFilter(int cubes)
        {
            e4CubeFilter = (cubes >= 5 && cubes <= 8) ? cubes : 0;
            RefreshE4FilteredList(preserveCurrentId: false);
            SyncFirstValidE4ConfigForCurrent();
            ApplySelection();
        }

        public void StepE4CubeFilter()
        {
            int next = e4CubeFilter == 0 ? 5 : (e4CubeFilter < 8 ? e4CubeFilter + 1 : 0);
            SetE4CubeFilter(next);
        }

        public void SetE4SearchQuery(string query)
        {
            e4SearchQuery = query != null ? query.Trim() : "";
            RefreshE4FilteredList(preserveCurrentId: false);
            SyncFirstValidE4ConfigForCurrent();
            ApplySelection();
        }

        public void SelectE4IdentityByIndex(int filteredIdx)
        {
            if (!IsE4Mode || filteredE4Identities.Count == 0) return;
            int n = filteredE4Identities.Count;
            currentE4FilteredIndex = ((filteredIdx % n) + n) % n;
            e4ConfigCursor = -1;
            e4InspectingRejected = false;
            ResetOrientationsInternal();
            SyncFirstValidE4ConfigForCurrent();
            ApplySelection();
        }

        public void SelectE4IdentityById(string stimulusId)
        {
            if (e4Bank == null || string.IsNullOrEmpty(stimulusId)) return;
            SetViewMode(GalleryViewMode.E4StimulusBank);
            // Reset filters if needed so exact ID can be opened directly
            int idx = filteredE4Identities.FindIndex(r => string.Equals(r.stimulusId, stimulusId, StringComparison.OrdinalIgnoreCase));
            if (idx < 0)
            {
                e4ComplexityFilter = 0;
                e4CubeFilter = 0;
                e4SearchQuery = "";
                if (e4SearchInput != null) e4SearchInput.SetTextWithoutNotify("");
                RefreshE4FilteredList(preserveCurrentId: false);
                idx = filteredE4Identities.FindIndex(r => string.Equals(r.stimulusId, stimulusId, StringComparison.OrdinalIgnoreCase));
            }
            if (idx >= 0) SelectE4IdentityByIndex(idx);
        }

        public void StepE4PresentationConfig(bool rejectedOnly)
        {
            if (!TryGetCurrentE4Identity(out var id)) return;
            var all = e4Bank.GetConfigurationsForStimulus(id.stimulusId, includeRejectedSamples: true);
            var pool = all.Where(c => rejectedOnly ? !c.accepted : c.accepted).ToList();
            if (pool.Count == 0)
            {
                // Fallback: if this identity has no rejected sample recorded, pick first rejected sample in bank
                if (rejectedOnly && e4Bank.rejectedSampleConfigurations != null && e4Bank.rejectedSampleConfigurations.Length > 0)
                {
                    var sample = e4Bank.rejectedSampleConfigurations[Mathf.Abs(e4SampleCounter++) % e4Bank.rejectedSampleConfigurations.Length];
                    ApplyE4PresentationConfig(sample, inspectingRejected: true);
                }
                return;
            }
            e4ConfigCursor = (e4ConfigCursor + 1) % pool.Count;
            ApplyE4PresentationConfig(pool[e4ConfigCursor], inspectingRejected: rejectedOnly);
        }

        public bool SampleRandomValidatedE4Configuration(int explicitSeed = -1)
        {
            if (!IsE4Mode) SetViewMode(GalleryViewMode.E4StimulusBank);
            if (!IsE4Mode) return false;

            int seed = explicitSeed >= 0 ? explicitSeed : (e4Bank.generationSeed + e4SampleCounter++ * 7919);
            if (!e4Bank.TrySampleDeterministicConfiguration(
                seed, out var sampled,
                complexityLevel: e4ComplexityFilter,
                cubeCount: e4CubeFilter,
                requiredPartition: null))
            {
                if (!e4Bank.TrySampleDeterministicConfiguration(seed, out sampled, requiredPartition: null))
                    return false;
            }

            ApplyE4PresentationConfig(sampled, inspectingRejected: false);
            return true;
        }

        public void ApplyE4PresentationConfig(TrialPresentationConfig cfg, bool inspectingRejected)
        {
            if (e4Bank == null) return;
            int idx = filteredE4Identities.FindIndex(r => string.Equals(r.stimulusId, cfg.stimulusId, StringComparison.Ordinal));
            if (idx < 0)
            {
                e4ComplexityFilter = 0;
                e4CubeFilter = 0;
                e4SearchQuery = "";
                if (e4SearchInput != null) e4SearchInput.SetTextWithoutNotify("");
                RefreshE4FilteredList(preserveCurrentId: false);
                idx = filteredE4Identities.FindIndex(r => string.Equals(r.stimulusId, cfg.stimulusId, StringComparison.Ordinal));
            }
            if (idx >= 0) currentE4FilteredIndex = idx;

            e4HasActiveConfig = true;
            e4ActiveConfig = cfg;
            e4InspectingRejected = inspectingRejected;
            isNonMatch = cfg.isMirrored;
            currentAxisIndex = cfg.rotationAxisLabel == "X" ? 0 : (cfg.rotationAxisLabel == "Y" ? 1 : 2);
            currentInitialRefIndex = Mathf.Clamp(cfg.refPresetIndex, 0, InitialRefPresets.Length - 1);

            int bestAng = 0;
            float bestDiff = float.MaxValue;
            for (int i = 0; i < ApprovedAngles.Length; i++)
            {
                float d = Mathf.Abs(ApprovedAngles[i] - cfg.nominalAngleDeg);
                if (d < bestDiff) { bestDiff = d; bestAng = i; }
            }
            currentAngleIndex = bestAng;
            ResetOrientationsInternal();
            ApplySelection();
        }

        public void SetE4CompareLevelsMode(bool enabled)
        {
            if (!IsE4Mode) return;
            e4CompareLevelsMode = enabled;
            overviewMode = false;
            if (overviewPanelRoot != null) overviewPanelRoot.SetActive(e4CompareLevelsMode);
            if (e4CompareButtonLabel != null)
                e4CompareButtonLabel.text = e4CompareLevelsMode ? "Voltar à Oficina" : "Comparar N1–N5";
            if (e4CompareLevelsMode)
                RefreshOverviewGrid();
        }

        private void RefreshE4FilteredList(bool preserveCurrentId)
        {
            string prevId = preserveCurrentId && currentE4FilteredIndex >= 0 && currentE4FilteredIndex < filteredE4Identities.Count
                ? filteredE4Identities[currentE4FilteredIndex].stimulusId : null;

            filteredE4Identities.Clear();
            if (e4Bank == null) return;
            filteredE4Identities.AddRange(e4Bank.QueryIdentities(
                complexityLevel: e4ComplexityFilter,
                cubeCount: e4CubeFilter,
                requiredPartition: null,
                idSubstring: e4SearchQuery));

            if (!string.IsNullOrEmpty(prevId))
            {
                int found = filteredE4Identities.FindIndex(r => r.stimulusId == prevId);
                currentE4FilteredIndex = found >= 0 ? found : 0;
            }
            else
            {
                currentE4FilteredIndex = 0;
            }
        }

        private void SyncFirstValidE4ConfigForCurrent()
        {
            e4HasActiveConfig = false;
            e4InspectingRejected = false;
            if (!TryGetCurrentE4Identity(out var id)) return;
            var cfgs = e4Bank.GetConfigurationsForStimulus(id.stimulusId, includeRejectedSamples: false);
            if (cfgs.Count > 0)
            {
                var c = cfgs[0];
                e4HasActiveConfig = true;
                e4ActiveConfig = c;
                isNonMatch = c.isMirrored;
                currentAxisIndex = c.rotationAxisLabel == "X" ? 0 : (c.rotationAxisLabel == "Y" ? 1 : 2);
                currentInitialRefIndex = Mathf.Clamp(c.refPresetIndex, 0, InitialRefPresets.Length - 1);
                for (int i = 0; i < ApprovedAngles.Length; i++)
                    if (Mathf.Abs(ApprovedAngles[i] - c.nominalAngleDeg) < 0.5f) { currentAngleIndex = i; break; }
            }
        }

        // =========================================================================
        // E3 & LEGACY E1-E2 PUBLIC API (PRESERVED 100% COMPATIBLE)
        // =========================================================================

        public void SelectE3ItemByIndex(int index)
        {
            if (e3Catalog == null || e3Catalog.items == null || e3Catalog.items.Length == 0) return;
            if (viewMode != GalleryViewMode.E3Refinement) SetViewMode(GalleryViewMode.E3Refinement);
            int n = e3Catalog.items.Length;
            currentE3ItemIndex = ((index % n) + n) % n;
            currentFlaggedPoseIndex = -1;
            ResetOrientationsInternal();
            ApplySelection();
        }

        public void SelectE3ItemById(string itemId)
        {
            if (e3Catalog == null) return;
            var found = e3Catalog.FindById(itemId);
            if (found == null) return;
            int idx = Array.IndexOf(e3Catalog.items, found);
            if (idx >= 0) SelectE3ItemByIndex(idx);
        }

        public void SetRefinedE3Visual(bool refined) { useRefinedE3Visual = refined; ApplySelection(); }
        public void SelectE3Shade(int shadeIndex) { currentE3ShadeIndex = ((shadeIndex % 3) + 3) % 3; useRefinedE3Visual = true; ApplySelection(); }
        public void StepE3Shade(int delta) => SelectE3Shade(currentE3ShadeIndex + delta);

        public void SelectCameraByIndex(int index)
        {
            EnsureCameraPresets();
            currentCameraIndex = ((index % cameraPresets.Length) + cameraPresets.Length) % cameraPresets.Length;
            ApplySelection();
        }

        public void StepCamera(int delta) => SelectCameraByIndex(currentCameraIndex + delta);

        public void ToggleBaselineVsRecommendedCamera()
        {
            EnsureCameraPresets();
            int baseIdx = FindCameraIndex(StimulusCameraConfig.BaselineOrtho.id, 0);
            int recIdx = e3Catalog != null ? FindCameraIndex(e3Catalog.recommendedCamera.id, 1) : 1;
            currentCameraIndex = (currentCameraIndex == recIdx) ? baseIdx : recIdx;
            ApplySelection();
        }

        public void SelectInitialRefOrientation(int index)
        {
            currentInitialRefIndex = ((index % InitialRefPresets.Length) + InitialRefPresets.Length) % InitialRefPresets.Length;
            currentFlaggedPoseIndex = -1;
            e4HasActiveConfig = false;
            ResetOrientationsInternal();
            ApplySelection();
        }

        public void StepInitialRefOrientation(int delta) => SelectInitialRefOrientation(currentInitialRefIndex + delta);

        public void StepFlaggedPose()
        {
            var item = CurrentE3Item;
            if (item == null || item.highlightedPoses == null || item.highlightedPoses.Length == 0) return;
            currentFlaggedPoseIndex = (currentFlaggedPoseIndex + 1) % item.highlightedPoses.Length;
            ApplyFlaggedPose(item.highlightedPoses[currentFlaggedPoseIndex]);
        }

        public void ApplyFlaggedPose(FlaggedPoseRecord pose)
        {
            isNonMatch = pose.isMirrored;
            currentAxisIndex = Mathf.Abs(pose.axis.x) > 0.5f ? 0 : (Mathf.Abs(pose.axis.y) > 0.5f ? 1 : 2);
            int bestAngIdx = 0;
            float bestDiff = float.MaxValue;
            for (int i = 0; i < ApprovedAngles.Length; i++)
            {
                float d = Mathf.Abs(ApprovedAngles[i] - pose.angleDeg);
                if (d < bestDiff) { bestDiff = d; bestAngIdx = i; }
            }
            currentAngleIndex = bestAngIdx;
            currentInitialRefIndex = 0;
            ResetOrientationsInternal();
            ApplySelection();
        }

        public void SetDiagnosticHudVisible(bool visible)
        {
            diagnosticHudVisible = visible && (IsE4Mode || IsE3Mode);
            if (diagnosticPanelRoot != null) diagnosticPanelRoot.SetActive(diagnosticHudVisible);
            if (e4DiagButtonLabel != null) e4DiagButtonLabel.text = diagnosticHudVisible ? "Diag: ON" : "Diag: OFF";
            if (e3DiagButtonLabel != null) e3DiagButtonLabel.text = diagnosticHudVisible ? "Diag: ON" : "Diag: OFF";
            SetButtonHighlight(e4DiagButton, diagnosticHudVisible);
            SetButtonHighlight(e3DiagButton, diagnosticHudVisible);
            if (diagnosticHudVisible) UpdateDiagnosticHudText();
        }

        public void SetOverlayVisible(bool visible)
        {
            if (overlayCanvas != null) overlayCanvas.gameObject.SetActive(visible);
        }

        public void SelectFamily(ExperimentalStimulusFamily family)
        {
            if (viewMode != GalleryViewMode.LegacyE1E2) SetViewMode(GalleryViewMode.LegacyE1E2);
            currentFamily = family;
            currentShapeIndex = 0;
            ResetOrientationsInternal();
            ApplySelection();
        }

        public void SelectShapeByIndex(int index)
        {
            if (IsE4Mode) { SelectE4IdentityByIndex(index); return; }
            if (IsE3Mode) { SelectE3ItemByIndex(index); return; }
            if (catalog == null) return;
            var list = catalog.GetByFamily(currentFamily);
            if (list.Count == 0) return;
            currentShapeIndex = ((index % list.Count) + list.Count) % list.Count;
            ResetOrientationsInternal();
            ApplySelection();
        }

        public void SelectShapeById(string shapeId)
        {
            if (e4Bank != null && e4Bank.TryFindIdentity(shapeId, out _)) { SelectE4IdentityById(shapeId); return; }
            if (e3Catalog != null && e3Catalog.FindById(shapeId) != null) { SelectE3ItemById(shapeId); return; }
            if (catalog == null) return;
            var item = catalog.FindById(shapeId);
            if (item == null) return;
            SetViewMode(GalleryViewMode.LegacyE1E2);
            currentFamily = item.family;
            var list = catalog.GetByFamily(currentFamily);
            currentShapeIndex = Mathf.Max(0, list.IndexOf(item));
            ResetOrientationsInternal();
            ApplySelection();
        }

        public void StepShape(int delta)
        {
            if (IsE4Mode) SelectE4IdentityByIndex(currentE4FilteredIndex + delta);
            else if (IsE3Mode) SelectE3ItemByIndex(currentE3ItemIndex + delta);
            else SelectShapeByIndex(currentShapeIndex + delta);
        }

        public void SelectFinish(int finishIndex)
        {
            if (catalog == null || catalog.materialFinishes == null || catalog.materialFinishes.Length == 0) return;
            int len = catalog.materialFinishes.Length;
            currentFinishIndex = ((finishIndex % len) + len) % len;
            ApplySelection();
            RefreshOverviewGrid();
        }

        public void StepFinish(int delta) => SelectFinish(currentFinishIndex + delta);

        public void SetNonMatch(bool nonMatch) { isNonMatch = nonMatch; e4HasActiveConfig = false; e4InspectingRejected = false; currentFlaggedPoseIndex = -1; ApplySelection(); }
        public void SetAxis(int axisIndex) { currentAxisIndex = ((axisIndex % 3) + 3) % 3; e4HasActiveConfig = false; e4InspectingRejected = false; currentFlaggedPoseIndex = -1; ApplySelection(); }
        public void StepAxis(int delta) => SetAxis(currentAxisIndex + delta);

        public void SetAngleIndex(int idx)
        {
            var arr = viewMode == GalleryViewMode.LegacyE1E2 ? LegacyAngles : ApprovedAngles;
            currentAngleIndex = ((idx % arr.Length) + arr.Length) % arr.Length;
            e4HasActiveConfig = false;
            e4InspectingRejected = false;
            currentFlaggedPoseIndex = -1;
            ApplySelection();
        }

        public void StepAngle(int delta) => SetAngleIndex(currentAngleIndex + delta);

        public void SetInspectionOffsets(Quaternion refOffset, Quaternion candOffset)
        {
            refInspectOffset = refOffset;
            candInspectOffset = candOffset;
            UpdatePosesOnly();
        }

        public void ResetOrientations()
        {
            currentInitialRefIndex = 0;
            currentFlaggedPoseIndex = -1;
            e4HasActiveConfig = false;
            e4InspectingRejected = false;
            ResetOrientationsInternal();
            ApplySelection();
        }

        private void ResetOrientationsInternal()
        {
            refInspectOffset = Quaternion.identity;
            candInspectOffset = Quaternion.identity;
        }

        public void SetOverviewMode(bool enabled)
        {
            if (enabled && viewMode != GalleryViewMode.LegacyE1E2) SetViewMode(GalleryViewMode.LegacyE1E2);
            overviewMode = enabled;
            e4CompareLevelsMode = false;
            if (overviewPanelRoot != null) overviewPanelRoot.SetActive(overviewMode);
            if (legacyOverviewButtonLabel != null)
                legacyOverviewButtonLabel.text = overviewMode ? "Voltar à Oficina" : "Comparar 5 Famílias";
            if (overviewMode) RefreshOverviewGrid();
        }

        public void StepOverviewPage(int delta)
        {
            if (e4CompareLevelsMode) e4ComparePageOffset = ((e4ComparePageOffset + delta) % 10 + 10) % 10;
            else overviewColumnOffset = ((overviewColumnOffset + delta) % 3 + 3) % 3;
            RefreshOverviewGrid();
        }

        // =========================================================================
        // PRESENTATION & LIVE AUDIT UPDATE
        // =========================================================================

        public void ApplySelection()
        {
            if (trialView == null) return;

            if (IsE4Mode)
            {
                if (!TryGetCurrentE4Identity(out var id))
                {
                    UpdateE4EmptyLabels();
                    return;
                }
                Material mat = e4Bank.approvedSlateBlueMaterial;
                StimulusCameraConfig camCfg = e4Bank.standardizedCamera;
                ApplyPresentation(trialView.reference, id.referenceMesh, id.framingRadius, mat, camCfg);
                ApplyPresentation(trialView.candidate, isNonMatch ? id.mirroredMesh : id.referenceMesh, id.framingRadius, mat, camCfg);
                UpdatePosesOnly();
                UpdateE4UiLabels(id);
            }
            else if (IsE3Mode)
            {
                var item = CurrentE3Item;
                if (item == null) return;
                Material mat = GetActiveE3Material();
                StimulusCameraConfig camCfg = ActiveCameraConfig;
                ApplyPresentation(trialView.reference, item.referenceMesh, item.framingRadius, mat, camCfg);
                ApplyPresentation(trialView.candidate, isNonMatch ? item.mirroredMesh : item.referenceMesh, item.framingRadius, mat, camCfg);
                UpdatePosesOnly();
                UpdateE3UiLabels(item);
            }
            else
            {
                var item = CurrentItem;
                if (item == null) return;
                Material mat = (catalog != null && catalog.materialFinishes != null && catalog.materialFinishes.Length > 0)
                    ? catalog.materialFinishes[Mathf.Clamp(currentFinishIndex, 0, catalog.materialFinishes.Length - 1)].material : null;
                var baseline = StimulusCameraConfig.BaselineOrtho;
                ApplyPresentation(trialView.reference, item.referenceMesh, item.framingRadius, mat, baseline);
                ApplyPresentation(trialView.candidate, isNonMatch ? item.mirroredMesh : item.referenceMesh, item.framingRadius, mat, baseline);
                UpdatePosesOnly();
                UpdateLegacyUiLabels(item);
            }
        }

        private Material GetActiveE3Material()
        {
            if (e3Catalog == null) return null;
            if (!useRefinedE3Visual && e3Catalog.legacyE1SlateMaterial != null) return e3Catalog.legacyE1SlateMaterial;
            switch (currentE3ShadeIndex)
            {
                case 1: return e3Catalog.deepSlateBlueMaterial != null ? e3Catalog.deepSlateBlueMaterial : e3Catalog.refinedSlateBlueMaterial;
                case 2: return e3Catalog.softSlateBlueMaterial != null ? e3Catalog.softSlateBlueMaterial : e3Catalog.refinedSlateBlueMaterial;
                default: return e3Catalog.refinedSlateBlueMaterial;
            }
        }

        private string GetActiveE3ShadeShortName() => currentE3ShadeIndex == 1 ? "Ardósia Escura" : (currentE3ShadeIndex == 2 ? "Ardósia Suave" : "Ardósia E3");

        private static void ApplyPresentation(ModelPresentation pres, Mesh mesh, float radius, Material mat, StimulusCameraConfig camCfg)
        {
            if (pres == null) return;
            if (pres.meshFilter != null) pres.meshFilter.sharedMesh = mesh;
            if (pres.meshRenderer != null && mat != null) pres.meshRenderer.sharedMaterial = mat;
            if (pres.modelCamera != null) camCfg.ApplyToCamera(pres.modelCamera, radius);
        }

        private void UpdatePosesOnly()
        {
            if (trialView == null) return;
            Quaternion experimentalRot = Quaternion.AngleAxis(CurrentAngleDegrees, CurrentAxis);

            if (IsE4Mode || IsE3Mode)
            {
                StimulusCameraConfig camCfg = ActiveCameraConfig;
                Quaternion initRef = Quaternion.Euler(InitialRefPresets[Mathf.Clamp(currentInitialRefIndex, 0, InitialRefPresets.Length - 1)]);
                Quaternion refRot = refInspectOffset * initRef;
                Quaternion candRot = candInspectOffset * experimentalRot * initRef;

                if (trialView.reference != null && trialView.reference.meshFilter != null)
                    trialView.reference.meshFilter.transform.localRotation = camCfg.ViewRotation * refRot;
                if (trialView.candidate != null && trialView.candidate.meshFilter != null)
                    trialView.candidate.meshFilter.transform.localRotation = camCfg.ViewRotation * candRot;

                Vector3Int[] cells = null;
                float radius = 1f;
                if (IsE4Mode && TryGetCurrentE4Identity(out var e4Id))
                {
                    cells = e4Id.canonicalGeometry;
                    radius = e4Id.framingRadius;
                }
                else if (IsE3Mode && CurrentE3Item != null)
                {
                    cells = CurrentE3Item.cells;
                    radius = CurrentE3Item.framingRadius;
                }

                if (cells != null && cells.Length > 0)
                {
                    LastReferenceAudit = ShepardMetzlerPerceptualAuditor.AuditOrientation(cells, false, camCfg, refRot, Vector3.up, 0f, radius);
                    LastCandidateAudit = ShepardMetzlerPerceptualAuditor.AuditOrientation(cells, isNonMatch, camCfg, candInspectOffset * initRef, CurrentAxis, CurrentAngleDegrees, radius);
                }

                if (diagnosticHudVisible) UpdateDiagnosticHudText();
            }
            else
            {
                trialView.reference?.SetPose(refInspectOffset);
                trialView.candidate?.SetPose(candInspectOffset * experimentalRot);
            }
        }

        private void UpdateE4EmptyLabels()
        {
            if (e4ShapeLabelText != null) e4ShapeLabelText.text = "Nenhum item no filtro (0)";
            if (infoBannerText != null) infoBannerText.text = "[BANCO E4] Nenhuma identidade corresponde à busca/filtro atual.";
        }

        private void UpdateE4UiLabels(GeometricIdentityRecord id)
        {
            if (e4ShapeLabelText != null)
                e4ShapeLabelText.text = $"{id.stimulusId} (N{id.provisionalComplexityLevel}|{id.cubeCount}c) [{currentE4FilteredIndex + 1}/{filteredE4Identities.Count}]";

            if (e4LevelFilterLabel != null)
                e4LevelFilterLabel.text = e4ComplexityFilter == 0 ? "Nível: Todos" : $"Nível: N{e4ComplexityFilter}";

            if (e4CubeFilterLabel != null)
                e4CubeFilterLabel.text = e4CubeFilter == 0 ? "Cubos: 5–8" : $"Cubos: {e4CubeFilter}c";

            if (e4ConditionLabel != null)
                e4ConditionLabel.text = isNonMatch ? "NON_MATCH (Espelho)" : "MATCH (Rotação)";

            if (e4AxisAngleLabel != null)
            {
                string ax = currentAxisIndex == 0 ? "X" : (currentAxisIndex == 1 ? "Y" : "Z");
                e4AxisAngleLabel.text = $"Eixo {ax} | {CurrentAngleDegrees:0}°";
            }

            bool liveOk = LastReferenceAudit.IsAcceptableProvisional && LastCandidateAudit.IsAcceptableProvisional;
            if (e4ConfigStatusLabel != null)
                e4ConfigStatusLabel.text = e4InspectingRejected ? "REJEITADA (Amostra)" : (liveOk ? "APROVADA (Par Casado)" : "POSE SINALIZADA");
            SetButtonHighlight(e4RejectedButton, e4InspectingRejected);

            if (infoBannerText != null)
            {
                var cov = e4Bank.coverageSummary;
                string status = liveOk ? "APROVADA (provisório)" : $"REJEITADA: {LastCandidateAudit.BuildWarningSummary()}";
                infoBannerText.text =
                    $"[BANCO E4 v{e4Bank.catalogVersion} — {cov.uniqueGeometricIdentities} IDs | {cov.usableMatchTrials} MATCH + {cov.usableNonMatchTrials} NON_MATCH]  {id.stimulusId} (N{id.provisionalComplexityLevel}, {id.datasetPartition}, sym={id.properSymmetryOrder})  |  Nominal {LastCandidateAudit.nominalDisparityDeg:0}° (Efet. {LastCandidateAudit.effectiveDisparityDeg:0}°)  |  {status}";
            }
        }

        private void UpdateE3UiLabels(ShepardMetzlerE3Item item)
        {
            if (e3ShapeLabelText != null && e3Catalog != null)
                e3ShapeLabelText.text = $"{item.shapeId} ({item.cubeCount}c) [{currentE3ItemIndex + 1}/{e3Catalog.items.Length}]";
            if (e3VisualButtonLabel != null)
                e3VisualButtonLabel.text = useRefinedE3Visual ? "Visual: Refinado E3" : "Visual: Original E1";
            SetButtonHighlight(e3VisualButton, useRefinedE3Visual);
            if (e3ShadeButtonLabel != null)
                e3ShadeButtonLabel.text = useRefinedE3Visual ? $"Tom: {GetActiveE3ShadeShortName()}" : "Tom: E1 Base";

            var cam = ActiveCameraConfig;
            bool isRec = e3Catalog != null && cam.id == e3Catalog.recommendedCamera.id;
            if (e3CameraButtonLabel != null) e3CameraButtonLabel.text = isRec ? "Câm: Recom. (26°)" : $"Câm: {cam.displayName.Split(' ')[0]}";
            SetButtonHighlight(e3CameraButton, isRec);
            if (e3ConditionButtonLabel != null) e3ConditionButtonLabel.text = isNonMatch ? "NON_MATCH (Espelho)" : "MATCH (Rotação)";
            if (e3AxisAngleLabelText != null)
            {
                string ax = currentAxisIndex == 0 ? "X" : (currentAxisIndex == 1 ? "Y" : "Z");
                e3AxisAngleLabelText.text = $"Eixo {ax} | {CurrentAngleDegrees:0}°";
            }
            if (e3InitialRefButtonLabel != null) e3InitialRefButtonLabel.text = $"Ref: {InitialRefLabels[currentInitialRefIndex]}";
            if (e3FlaggedButtonLabel != null)
            {
                int count = item.highlightedPoses != null ? item.highlightedPoses.Length : 0;
                e3FlaggedButtonLabel.text = currentFlaggedPoseIndex >= 0 && currentFlaggedPoseIndex < count
                    ? $"Pose: {item.highlightedPoses[currentFlaggedPoseIndex].label}" : $"Poses Sinaliz. ({count})";
            }
            if (infoBannerText != null)
            {
                string status = LastCandidateAudit.IsAcceptableProvisional ? "PEÇA OK (provisório)" : $"ALERTA: {LastCandidateAudit.BuildWarningSummary()}";
                infoBannerText.text =
                    $"[E3 PROTÓTIPOS (12)]  {item.displayName}  |  Câm: {cam.displayName}  |  Disparidade: {LastCandidateAudit.nominalDisparityDeg:0}° (efet. {LastCandidateAudit.effectiveDisparityDeg:0}°)  |  {status}";
            }
        }

        private void UpdateDiagnosticHudText()
        {
            if (diagnosticBodyText == null) return;
            var cam = ActiveCameraConfig;
            var rA = LastReferenceAudit;
            var cA = LastCandidateAudit;
            string ax = currentAxisIndex == 0 ? "X" : (currentAxisIndex == 1 ? "Y" : "Z");

            if (IsE4Mode && TryGetCurrentE4Identity(out var id))
            {
                string dirStr = id.directionChangeCountDefined ? id.directionChangeCount.ToString() : "N/A (ramificada)";
                string segStr = id.segmentLengthDistribution != null ? string.Join("-", id.segmentLengthDistribution) : "-";
                string cfgInfo = e4HasActiveConfig
                    ? $"{e4ActiveConfig.configId} ({(e4ActiveConfig.accepted ? "APROVADA" : "REJEITADA: " + e4ActiveConfig.rejectionReason)})"
                    : "Inspeção interativa livre";

                diagnosticBodyText.text =
                    "<b>[DIAGNÓSTICO DEV E4 — ISOLADO DOS TRIALS]</b>\n" +
                    $"<b>ID Estável:</b> {id.stimulusId}  |  <b>Partição:</b> {id.datasetPartition}\n" +
                    $"<b>Par Espelhado:</b> {id.mirrorPairId}  |  <b>Versão:</b> {id.catalogVersion}\n" +
                    $"<b>Complexidade Provisória:</b> N{id.provisionalComplexityLevel} ({id.provisionalComplexityTag}, score={id.provisionalComplexityScore:F3})\n" +
                    $"<b>Descritores Brutos:</b> {id.cubeCount} cubos | ramos={id.branchCount} (grau máx={id.maxBranchDegree}) | dobras cadeia={dirStr} | junções/dobras={id.elbowAndJunctionCount}\n" +
                    $"<b>Segmentos / Extensão:</b> [{segStr}] | {id.spatialExtentX}×{id.spatialExtentY}×{id.spatialExtentZ} | faces={id.exposedFaceCount} | fill={id.compactness.bboxFillRatio:F2} | Rg={id.compactness.radiusOfGyration:F2}\n" +
                    $"<b>Validação Exata (24 rot.):</b> {id.geometryValidationStatus} | sym={id.properSymmetryOrder} ({id.symmetryGroupLabel}) | malha dev={id.maxMeshVertexDeviation:F4}\n" +
                    $"<b>Configuração:</b> {cfgInfo}\n" +
                    $"<b>Disparidade:</b> Nominal {cA.nominalDisparityDeg:0}° | Geodésica/Efetiva {cA.effectiveDisparityDeg:0}° | Ref {InitialRefLabels[currentInitialRefIndex]}\n\n" +
                    $"<b>MODELO (Ref):</b> {(rA.IsAcceptableProvisional ? "OK" : "SINALIZADA")} | Visib mín/méd: {rA.minCubeVisibleRatio:P0}/{rA.meanCubeVisibleRatio:P0} | Ocultos: {rA.fullyHiddenCubes} | Eixos: {rA.visibleFaceAxisCount}/3\n" +
                    $"  Alertas Ref: {rA.BuildWarningSummary()}\n" +
                    $"<b>PEÇA ({(isNonMatch ? "NON_MATCH" : "MATCH")}, {ax} {CurrentAngleDegrees:0}°):</b> {(cA.IsAcceptableProvisional ? "OK" : "SINALIZADA")} | Visib mín/méd: {cA.minCubeVisibleRatio:P0}/{cA.meanCubeVisibleRatio:P0} | Ocultos: {cA.fullyHiddenCubes} | IoU Esp: {cA.mirrorSilhouetteIoU:F2}\n" +
                    $"  Alertas Peça: {cA.BuildWarningSummary()}\n" +
                    $"<b>Cobertura da Peça:</b> {id.usableMatchedPairCount}/15 pares casados ({id.usableTotalConfigCount} configs)\n\n" +
                    "<i>Atalhos E4: ←/→ peça, L nível, N cubos, M match, A eixo, ↑/↓ ângulo, P aprovadas, X rejeitadas, G/Espaço amostra aleatória, Tab comparar N1-N5, D diag, R reset.</i>";
            }
            else if (IsE3Mode && CurrentE3Item != null)
            {
                var item = CurrentE3Item;
                diagnosticBodyText.text =
                    "<b>[DIAGNÓSTICO DEV E3 — ISOLADO DOS TRIALS]</b>\n" +
                    $"<b>Peça:</b> {item.shapeId} ({item.structuralCategory}) | {item.cubeCount}c | sym={item.properSymmetryOrder}\n" +
                    $"<b>Câmera:</b> {cam.displayName} | Disparidade: {cA.nominalDisparityDeg:0}° (efet. {cA.effectiveDisparityDeg:0}°)\n\n" +
                    $"<b>MODELO:</b> {(rA.IsAcceptableProvisional ? "OK" : "SINALIZADA")} | mín={rA.minCubeVisibleRatio:P0} | ocultos={rA.fullyHiddenCubes} | {rA.BuildWarningSummary()}\n" +
                    $"<b>PEÇA ({(isNonMatch ? "NON_MATCH" : "MATCH")}, {ax} {CurrentAngleDegrees:0}°):</b> {(cA.IsAcceptableProvisional ? "OK" : "SINALIZADA")} | mín={cA.minCubeVisibleRatio:P0} | ocultos={cA.fullyHiddenCubes} | IoU={cA.mirrorSilhouetteIoU:F2}\n" +
                    $"  {cA.BuildWarningSummary()}";
            }
        }

        private void UpdateLegacyUiLabels(ExperimentalStimulusItem item)
        {
            if (legacyShapeLabelText != null && catalog != null)
            {
                var list = catalog.GetByFamily(currentFamily);
                legacyShapeLabelText.text = $"{item.displayName}  ({currentShapeIndex + 1}/{list.Count})";
            }
            if (legacyConditionLabelText != null) legacyConditionLabelText.text = isNonMatch ? "NON_MATCH (Espelho)" : "MATCH (Rotação)";
            if (legacyAxisAngleLabelText != null)
            {
                string ax = currentAxisIndex == 0 ? "X" : (currentAxisIndex == 1 ? "Y" : "Z");
                legacyAxisAngleLabelText.text = $"Eixo {ax} | {CurrentAngleDegrees:0}°";
            }
            if (infoBannerText != null)
            {
                string badge = item.IsProvenChiral ? "QUIRAL VERIFICADO" : "REVISÃO NECESSÁRIA";
                infoBannerText.text = $"[ARQUIVO HISTÓRICO E1-E2]  {ExperimentalStimulusCatalog.GetFamilyDisplayName(item.family)}  |  {item.shapeId}  |  {badge}";
            }
            for (int i = 0; i < familyButtons.Count; i++) SetButtonHighlight(familyButtons[i], i == (int)currentFamily);
            for (int i = 0; i < finishButtons.Count; i++) SetButtonHighlight(finishButtons[i], i == currentFinishIndex);
        }

        // =========================================================================
        // DEVELOPER OVERLAY UI (E4 PRIMARY + E3 + LEGACY E1-E2)
        // =========================================================================

        private void BuildGalleryOverlayUI()
        {
            var canvasGo = new GameObject("ExperimentalGalleryOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            overlayCanvas = canvasGo.GetComponent<Canvas>();
            overlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            overlayCanvas.sortingOrder = 250;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.matchWidthOrHeight = 0.5f;

            // 1. E4 STIMULUS BANK TOOLBAR (top 72px)
            e4ToolbarRoot = CreatePanel(canvasGo.transform, "E4TopToolbar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 72f),
                new Color(0.12f, 0.10f, 0.08f, 0.96f));

            var e4Row1 = CreateRow(e4ToolbarRoot.transform, "E4Row1", new Vector2(0f, 0.5f), new Vector2(1f, 1f));
            CreateSmallButton(e4Row1, "◀", 32f, () => StepShape(-1));
            e4ShapeLabelText = CreateReadout(e4Row1, "SM_C05", 268f);
            CreateSmallButton(e4Row1, "▶", 32f, () => StepShape(1));
            e4SearchInput = CreateSearchField(e4Row1, 148f, "Buscar ID...", SetE4SearchQuery);
            var lvlBtn = CreateSmallButton(e4Row1, "Nível: Todos", 112f, StepE4ComplexityFilter);
            e4LevelFilterLabel = lvlBtn.GetComponentInChildren<Text>();
            var cubeBtn = CreateSmallButton(e4Row1, "Cubos: 5–8", 104f, StepE4CubeFilter);
            e4CubeFilterLabel = cubeBtn.GetComponentInChildren<Text>();
            var cmpBtn = CreateSmallButton(e4Row1, "Comparar N1–N5", 136f, () => SetE4CompareLevelsMode(!e4CompareLevelsMode));
            e4CompareButtonLabel = cmpBtn.GetComponentInChildren<Text>();
            e4DiagButton = CreateSmallButton(e4Row1, "Diag: OFF", 92f, () => SetDiagnosticHudVisible(!diagnosticHudVisible));
            e4DiagButtonLabel = e4DiagButton.GetComponentInChildren<Text>();
            CreateSmallButton(e4Row1, "Modo E3", 78f, () => SetViewMode(GalleryViewMode.E3Refinement));
            CreateSmallButton(e4Row1, "E1-E2", 62f, () => SetViewMode(GalleryViewMode.LegacyE1E2));

            var e4Row2 = CreateRow(e4ToolbarRoot.transform, "E4Row2", new Vector2(0f, 0f), new Vector2(1f, 0.5f));
            var e4CondBtn = CreateSmallButton(e4Row2, "MATCH (Rotação)", 168f, () => SetNonMatch(!isNonMatch));
            e4ConditionLabel = e4CondBtn.GetComponentInChildren<Text>();
            CreateSmallButton(e4Row2, "Eixo", 52f, () => StepAxis(1));
            CreateSmallButton(e4Row2, "-°", 32f, () => StepAngle(-1));
            e4AxisAngleLabel = CreateReadout(e4Row2, "Eixo Y | 90°", 118f);
            CreateSmallButton(e4Row2, "+°", 32f, () => StepAngle(1));
            AddSpacer(e4Row2, 6f);
            CreateSmallButton(e4Row2, "Aprovadas ↻", 114f, () => StepE4PresentationConfig(rejectedOnly: false));
            e4RejectedButton = CreateSmallButton(e4Row2, "Rejeitadas ↻", 114f, () => StepE4PresentationConfig(rejectedOnly: true));
            e4ConfigStatusLabel = CreateReadout(e4Row2, "APROVADA", 190f);
            AddSpacer(e4Row2, 6f);
            CreateSmallButton(e4Row2, "Amostra Aleatória", 148f, () => SampleRandomValidatedE4Configuration());
            CreateSmallButton(e4Row2, "Resetar", 82f, ResetOrientations);

            // 2. E3 TOOLBAR
            e3ToolbarRoot = CreatePanel(canvasGo.transform, "E3TopToolbar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 72f),
                new Color(0.13f, 0.11f, 0.09f, 0.95f));

            var e3Row1 = CreateRow(e3ToolbarRoot.transform, "E3Row1", new Vector2(0f, 0.5f), new Vector2(1f, 1f));
            CreateSmallButton(e3Row1, "← Banco E4", 104f, () => SetViewMode(GalleryViewMode.E4StimulusBank));
            CreateSmallButton(e3Row1, "◀", 32f, () => StepShape(-1));
            e3ShapeLabelText = CreateReadout(e3Row1, "SM01", 232f);
            CreateSmallButton(e3Row1, "▶", 32f, () => StepShape(1));
            e3VisualButton = CreateSmallButton(e3Row1, "Visual: Refinado E3", 162f, () => SetRefinedE3Visual(!useRefinedE3Visual));
            e3VisualButtonLabel = e3VisualButton.GetComponentInChildren<Text>();
            var shadeBtn = CreateSmallButton(e3Row1, "Tom: Ardósia E3", 148f, () => StepE3Shade(1));
            e3ShadeButtonLabel = shadeBtn.GetComponentInChildren<Text>();
            e3CameraButton = CreateSmallButton(e3Row1, "Câm: Recom. (26°)", 156f, ToggleBaselineVsRecommendedCamera);
            e3CameraButtonLabel = e3CameraButton.GetComponentInChildren<Text>();
            CreateSmallButton(e3Row1, "5 Câms", 68f, () => StepCamera(1));
            e3DiagButton = CreateSmallButton(e3Row1, "Diag: OFF", 92f, () => SetDiagnosticHudVisible(!diagnosticHudVisible));
            e3DiagButtonLabel = e3DiagButton.GetComponentInChildren<Text>();

            var e3Row2 = CreateRow(e3ToolbarRoot.transform, "E3Row2", new Vector2(0f, 0f), new Vector2(1f, 0.5f));
            var e3CondBtn = CreateSmallButton(e3Row2, "MATCH (Rotação)", 168f, () => SetNonMatch(!isNonMatch));
            e3ConditionButtonLabel = e3CondBtn.GetComponentInChildren<Text>();
            CreateSmallButton(e3Row2, "Eixo", 52f, () => StepAxis(1));
            CreateSmallButton(e3Row2, "-°", 32f, () => StepAngle(-1));
            e3AxisAngleLabelText = CreateReadout(e3Row2, "Eixo Y | 90°", 118f);
            CreateSmallButton(e3Row2, "+°", 32f, () => StepAngle(1));
            var refBtn = CreateSmallButton(e3Row2, "Ref: R0", 98f, () => StepInitialRefOrientation(1));
            e3InitialRefButtonLabel = refBtn.GetComponentInChildren<Text>();
            var flagBtn = CreateSmallButton(e3Row2, "Poses Sinaliz.", 250f, StepFlaggedPose);
            e3FlaggedButtonLabel = flagBtn.GetComponentInChildren<Text>();
            CreateSmallButton(e3Row2, "Resetar", 84f, ResetOrientations);

            // 3. LEGACY E1-E2 ARCHIVE TOOLBAR
            legacyToolbarRoot = CreatePanel(canvasGo.transform, "LegacyTopToolbar",
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                Vector2.zero, new Vector2(0f, 72f),
                new Color(0.14f, 0.11f, 0.09f, 0.94f));

            var row1 = CreateRow(legacyToolbarRoot.transform, "Row1", new Vector2(0, 0.5f), new Vector2(1, 1f));
            CreateSmallButton(row1, "← Banco E4", 104f, () => SetViewMode(GalleryViewMode.E4StimulusBank));
            string[] famShort = { "A. Shepard-M.", "B. Policubos", "C. Esculturais", "D. Prismas", "E. Conectados" };
            for (int i = 0; i < 5; i++)
            {
                int famIdx = i;
                familyButtons.Add(CreateSmallButton(row1, famShort[i], 122f, () => SelectFamily((ExperimentalStimulusFamily)famIdx)));
            }
            CreateSmallButton(row1, "◀", 30f, () => StepShape(-1));
            legacyShapeLabelText = CreateReadout(row1, "Forma", 200f);
            CreateSmallButton(row1, "▶", 30f, () => StepShape(1));
            var modeBtn = CreateSmallButton(row1, "Comparar 5 Famílias", 154f, () => SetOverviewMode(!overviewMode));
            legacyOverviewButtonLabel = modeBtn.GetComponentInChildren<Text>();

            var row2 = CreateRow(legacyToolbarRoot.transform, "Row2", new Vector2(0, 0f), new Vector2(1, 0.5f));
            string[] finShort = { "Ardósia", "Calcária", "Madeira Clara", "Nogueira" };
            for (int i = 0; i < 4; i++)
            {
                int fIdx = i;
                finishButtons.Add(CreateSmallButton(row2, finShort[i], 116f, () => SelectFinish(fIdx)));
            }
            AddSpacer(row2, 10f);
            var condBtn = CreateSmallButton(row2, "MATCH (Rotação)", 168f, () => SetNonMatch(!isNonMatch));
            legacyConditionLabelText = condBtn.GetComponentInChildren<Text>();
            CreateSmallButton(row2, "Eixo", 52f, () => StepAxis(1));
            CreateSmallButton(row2, "-°", 32f, () => StepAngle(-1));
            legacyAxisAngleLabelText = CreateReadout(row2, "Eixo Y | 90°", 118f);
            CreateSmallButton(row2, "+°", 32f, () => StepAngle(1));
            CreateSmallButton(row2, "Resetar", 82f, ResetOrientations);

            // 4. Footer strip
            var footer = CreatePanel(canvasGo.transform, "InfoFooter",
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                Vector2.zero, new Vector2(0f, 26f),
                new Color(0.12f, 0.10f, 0.08f, 0.94f));
            infoBannerText = CreateText(footer.transform, "InfoBanner", "", 13, TextAnchor.MiddleCenter, new Color(0.95f, 0.90f, 0.78f, 1f));
            StretchFull(infoBannerText.rectTransform, 8f, 2f);
        }

        private void BuildDiagnosticOverlayUI()
        {
            diagnosticPanelRoot = CreatePanel(overlayCanvas.transform, "DeveloperDiagnosticHud",
                new Vector2(0.012f, 0.045f), new Vector2(0.392f, 0.905f), new Vector2(0f, 0.5f),
                Vector2.zero, Vector2.zero,
                new Color(0.09f, 0.08f, 0.07f, 0.94f));
            var rt = diagnosticPanelRoot.GetComponent<RectTransform>();
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            diagnosticBodyText = CreateText(diagnosticPanelRoot.transform, "DiagBody", "", 13, TextAnchor.UpperLeft, new Color(0.95f, 0.92f, 0.84f, 1f));
            diagnosticBodyText.supportRichText = true;
            diagnosticBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            diagnosticBodyText.verticalOverflow = VerticalWrapMode.Overflow;
            StretchFull(diagnosticBodyText.rectTransform, 14f, 12f);
            diagnosticPanelRoot.SetActive(false);
        }

        private void BuildOverviewGridUI()
        {
            overviewPanelRoot = CreatePanel(overlayCanvas.transform, "ComparativeOverview",
                new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero,
                new Color(0.15f, 0.12f, 0.09f, 0.98f));
            var ovRt = overviewPanelRoot.GetComponent<RectTransform>();
            ovRt.offsetMin = new Vector2(0f, 26f);
            ovRt.offsetMax = new Vector2(0f, -72f);

            var header = CreatePanel(overviewPanelRoot.transform, "OverviewHeader",
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                Vector2.zero, new Vector2(0, 44f),
                new Color(0.22f, 0.17f, 0.13f, 1f));
            var hRow = CreateRow(header.transform, "HRow", Vector2.zero, Vector2.one);
            overviewHeaderText = CreateReadout(hRow, "Visão Comparativa", 1120f);
            overviewHeaderText.alignment = TextAnchor.MiddleLeft;
            CreateSmallButton(hRow, "◀ Página", 112f, () => StepOverviewPage(-1));
            CreateSmallButton(hRow, "Página ▶", 112f, () => StepOverviewPage(1));

            var gridGo = new GameObject("OverviewGrid", typeof(RectTransform));
            gridGo.transform.SetParent(overviewPanelRoot.transform, false);
            var gridRt = gridGo.GetComponent<RectTransform>();
            gridRt.anchorMin = Vector2.zero;
            gridRt.anchorMax = Vector2.one;
            gridRt.offsetMin = new Vector2(16f, 12f);
            gridRt.offsetMax = new Vector2(-16f, -52f);

            int stageCounter = 0;
            for (int col = 0; col < 5; col++)
            {
                var colGo = new GameObject($"Col_{col}", typeof(RectTransform));
                colGo.transform.SetParent(gridRt, false);
                var colRt = colGo.GetComponent<RectTransform>();
                colRt.anchorMin = new Vector2(col / 5f, 0f);
                colRt.anchorMax = new Vector2((col + 1) / 5f, 1f);
                colRt.offsetMin = new Vector2(6f, 0f);
                colRt.offsetMax = new Vector2(-6f, 0f);

                var colTitleBg = CreatePanel(colRt, "ColTitle",
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                    Vector2.zero, new Vector2(0, 38f),
                    new Color(0.25f, 0.19f, 0.14f, 1f));
                var colText = CreateText(colTitleBg.transform, "Text", "", 12, TextAnchor.MiddleCenter, new Color(0.97f, 0.92f, 0.80f, 1f));
                StretchFull(colText.rectTransform, 4f, 2f);
                overviewColumnHeaders.Add(colText);

                for (int r = 0; r < OverviewRowsPerColumn; r++)
                {
                    float yMax = r == 0 ? 0.93f : 0.45f;
                    float yMin = r == 0 ? 0.47f : 0.00f;

                    var card = CreatePanel(colRt, $"Card_{col}_{r}",
                        new Vector2(0, yMin), new Vector2(1, yMax), new Vector2(0.5f, 0.5f),
                        Vector2.zero, Vector2.zero,
                        new Color(0.941f, 0.890f, 0.749f, 1f));
                    var cardBtn = card.AddComponent<Button>();

                    var rawGo = new GameObject("Render", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));
                    rawGo.transform.SetParent(card.transform, false);
                    var rawImg = rawGo.GetComponent<RawImage>();
                    var arf = rawGo.GetComponent<AspectRatioFitter>();
                    arf.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                    arf.aspectRatio = 1f;
                    var rawRt = rawImg.rectTransform;
                    rawRt.anchorMin = new Vector2(0.04f, 0.15f);
                    rawRt.anchorMax = new Vector2(0.96f, 0.96f);
                    rawRt.offsetMin = Vector2.zero;
                    rawRt.offsetMax = Vector2.zero;

                    var cap = CreateText(card.transform, "Caption", "", 12, TextAnchor.MiddleCenter, new Color(0.18f, 0.13f, 0.09f, 1f));
                    cap.rectTransform.anchorMin = new Vector2(0.02f, 0.01f);
                    cap.rectTransform.anchorMax = new Vector2(0.98f, 0.16f);
                    cap.rectTransform.offsetMin = Vector2.zero;
                    cap.rectTransform.offsetMax = Vector2.zero;

                    var rig = CreateOverviewRig(stageCounter++, rawImg, cap, cardBtn);
                    int rigIdx = overviewRigs.Count;
                    cardBtn.onClick.AddListener(() =>
                    {
                        var clicked = overviewRigs[rigIdx];
                        if (!string.IsNullOrEmpty(clicked.boundId))
                        {
                            if (clicked.boundIsE4)
                            {
                                SelectE4IdentityById(clicked.boundId);
                                SetE4CompareLevelsMode(false);
                            }
                            else
                            {
                                SelectShapeById(clicked.boundId);
                                SetOverviewMode(false);
                            }
                        }
                    });
                    overviewRigs.Add(rig);
                }
            }
        }

        private OverviewRig CreateOverviewRig(int idx, RawImage targetImage, Text caption, Button btn)
        {
            var root = new GameObject($"OverviewRig_{idx}");
            root.transform.position = new Vector3(12000f + idx * 32f, 10000f, 0f);

            var camGo = new GameObject("Camera", typeof(Camera));
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0f, -10f);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 40f;
            cam.cullingMask = ~0;

            var rt = new RenderTexture(384, 384, 24, RenderTextureFormat.ARGB32) { name = $"OverviewRT_{idx}", antiAliasing = 1 };
            cam.targetTexture = rt;
            targetImage.texture = rt;

            var meshGo = new GameObject("Mesh", typeof(MeshFilter), typeof(MeshRenderer));
            meshGo.transform.SetParent(root.transform, false);

            return new OverviewRig
            {
                rigRoot = root,
                cam = cam,
                meshFilter = meshGo.GetComponent<MeshFilter>(),
                meshRenderer = meshGo.GetComponent<MeshRenderer>(),
                rt = rt,
                rawImage = targetImage,
                caption = caption,
                clickButton = btn
            };
        }

        private void RefreshOverviewGrid()
        {
            if (overviewRigs.Count == 0) return;

            if (e4CompareLevelsMode && e4Bank != null)
            {
                var cov = e4Bank.coverageSummary;
                if (overviewHeaderText != null)
                {
                    overviewHeaderText.text =
                        $"Banco E4 ({cov.uniqueGeometricIdentities} IDs: {cov.trainIdentities} TRAIN / {cov.heldoutIdentities} HELDOUT | {cov.usableMatchTrials} MATCH + {cov.usableNonMatchTrials} NON_MATCH) — Comparação N1–N5 (clique p/ abrir)";
                }

                var camCfg = e4Bank.standardizedCamera;
                int rigCursor = 0;
                for (int col = 0; col < 5; col++)
                {
                    int lv = col + 1;
                    var lvList = e4Bank.QueryIdentities(complexityLevel: lv);
                    if (col < overviewColumnHeaders.Count && cov.complexitySummaries != null && col < cov.complexitySummaries.Length)
                    {
                        var cs = cov.complexitySummaries[col];
                        overviewColumnHeaders[col].text = $"Nível {lv} ({cs.identityCount} IDs | {cs.usableMatchConfigs} pares)\nMédia: {cs.meanCubeCount:F1}c, {cs.meanBranchCount:F1} ramos";
                    }

                    for (int r = 0; r < OverviewRowsPerColumn; r++)
                    {
                        var rig = overviewRigs[rigCursor++];
                        if (lvList.Count == 0) { rig.boundId = null; continue; }
                        var id = lvList[(e4ComparePageOffset * OverviewRowsPerColumn + r) % lvList.Count];
                        rig.boundId = id.stimulusId;
                        rig.boundIsE4 = true;
                        rig.meshFilter.sharedMesh = id.referenceMesh;
                        rig.meshRenderer.sharedMaterial = e4Bank.approvedSlateBlueMaterial;
                        camCfg.ApplyToCamera(rig.cam, id.framingRadius);
                        rig.meshFilter.transform.localRotation = camCfg.ViewRotation;
                        rig.caption.text = $"{id.stimulusId} ({id.cubeCount}c, ramos={id.branchCount}, {id.usableMatchedPairCount}/15 pares)";
                    }
                }
            }
            else if (catalog != null)
            {
                if (overviewHeaderText != null)
                    overviewHeaderText.text = "Arquivo Histórico E1-E2 (5 Famílias — clique numa peça para abrir na Oficina)";

                Material mat = catalog.materialFinishes.Length > 0
                    ? catalog.materialFinishes[Mathf.Clamp(currentFinishIndex, 0, catalog.materialFinishes.Length - 1)].material : null;

                int rigCursor = 0;
                for (int f = 0; f < 5; f++)
                {
                    if (f < overviewColumnHeaders.Count)
                        overviewColumnHeaders[f].text = ExperimentalStimulusCatalog.GetFamilyDisplayName((ExperimentalStimulusFamily)f);
                    var list = catalog.GetByFamily((ExperimentalStimulusFamily)f);
                    for (int r = 0; r < OverviewRowsPerColumn; r++)
                    {
                        var rig = overviewRigs[rigCursor++];
                        int idx = list.Count > 0 ? (overviewColumnOffset * OverviewRowsPerColumn + r) % list.Count : -1;
                        var item = idx >= 0 ? list[idx] : null;
                        rig.boundId = item != null ? item.shapeId : null;
                        rig.boundIsE4 = false;
                        if (item == null) continue;
                        rig.meshFilter.sharedMesh = item.referenceMesh;
                        if (mat != null) rig.meshRenderer.sharedMaterial = mat;
                        rig.cam.orthographic = true;
                        rig.cam.orthographicSize = Mathf.Max(0.5f, item.framingRadius) / 0.91f;
                        rig.cam.transform.localPosition = new Vector3(0f, 0f, -10f);
                        rig.meshFilter.transform.localRotation = LegacyStudioView;
                        rig.caption.text = $"{item.shapeId} ({item.componentCount} pcs)";
                    }
                }
            }
        }

        // =========================================================================
        // MINIMAL UI HELPERS
        // =========================================================================

        private static GameObject CreatePanel(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot; rt.anchoredPosition = pos; rt.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Transform CreateRow(Transform parent, string name, Vector2 aMin, Vector2 aMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = new Vector2(8f, 3f); rt.offsetMax = new Vector2(-8f, -3f);
            var hlg = go.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 5f; hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = true;
            return go.transform;
        }

        private static Button CreateSmallButton(Transform parent, string label, float width, Action onClick)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width; le.minWidth = width;
            var img = go.GetComponent<Image>();
            img.color = new Color(0.28f, 0.22f, 0.17f, 1f);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());
            var txt = CreateText(go.transform, "Text", label, 13, TextAnchor.MiddleCenter, new Color(0.97f, 0.94f, 0.85f, 1f));
            StretchFull(txt.rectTransform, 4f, 2f);
            return btn;
        }

        private static InputField CreateSearchField(Transform parent, float width, string placeholder, Action<string> onChanged)
        {
            var go = new GameObject("SearchField", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(InputField), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width; le.minWidth = width;
            go.GetComponent<Image>().color = new Color(0.20f, 0.17f, 0.14f, 1f);

            var txt = CreateText(go.transform, "Text", "", 13, TextAnchor.MiddleLeft, new Color(0.98f, 0.95f, 0.86f, 1f));
            StretchFull(txt.rectTransform, 6f, 2f);
            var ph = CreateText(go.transform, "Placeholder", placeholder, 12, TextAnchor.MiddleLeft, new Color(0.68f, 0.62f, 0.54f, 0.85f));
            StretchFull(ph.rectTransform, 6f, 2f);

            var field = go.GetComponent<InputField>();
            field.textComponent = txt;
            field.placeholder = ph;
            field.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return field;
        }

        private static Text CreateReadout(Transform parent, string initial, float width)
        {
            var go = new GameObject("Readout", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = width; le.minWidth = width;
            var txt = CreateText(go.transform, "Text", initial, 13, TextAnchor.MiddleCenter, new Color(0.98f, 0.91f, 0.72f, 1f));
            StretchFull(txt.rectTransform, 2f, 0f);
            return txt;
        }

        private static void AddSpacer(Transform parent, float width)
        {
            var go = new GameObject("Spacer", typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            go.GetComponent<LayoutElement>().preferredWidth = width;
        }

        private static Text CreateText(Transform parent, string name, string text, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.alignment = align; t.color = color; t.text = text; t.raycastTarget = false;
            return t;
        }

        private static void StretchFull(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY); rt.offsetMax = new Vector2(-padX, -padY);
        }

        private static void SetButtonHighlight(Button btn, bool active)
        {
            if (btn == null || btn.targetGraphic == null) return;
            btn.targetGraphic.color = active ? new Color(0.62f, 0.44f, 0.20f, 1f) : new Color(0.26f, 0.21f, 0.16f, 1f);
        }
    }
}
