using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class CharacterPortrait : MonoBehaviour
    {
        public PortraitLibrary library;
        public RectTransform figure;
        public Image[] layers;

        [Header("Catálogo modular 48x64 (Protótipo A — oficina e tutorial)")]
        public VillagerCatalog modularCatalog;
        public Image bodyLayer;
        public Image faceLayer;
        public Image garmentLayer;
        public Image hairLayer;

        [Header("Extensão opcional de corpo inteiro e percurso no piso")]
        public Image lowerBodyLayer;
        public Sprite[] lowerBodyFrames;
        public bool useWorkshopWalkPath;
        public Vector2 arrivalStartPosition = new Vector2(-136f, 102f);
        public Vector2 arrivalEndPosition = new Vector2(0f, 96f);
        public float arrivalStartScale = 0.86f;
        public float arrivalEndScale = 0.98f;
        public Vector2 departureOffset = new Vector2(150f, -12f);

        public enum PortraitLifecycleState
        {
            Hidden,
            Arriving,
            AtCounter,
            Departing,
            DepartedHidden
        }

        float elapsed;
        PortraitLifecycleState lifecycleState = PortraitLifecycleState.Hidden;
        float departureDuration = 0.78f;
        bool frozen;
        int lastFrame = -1;
        Color startTint = Color.white;
        Color appliedTint = Color.white;
        VillagerAppearance currentAppearance;
        bool hasAppearance;
        VillagerLayerRenderer modularRenderer;

        public PortraitLifecycleState LifecycleState => lifecycleState;
        public bool HasArrived => lifecycleState != PortraitLifecycleState.Arriving;
        public bool IsDeparting => lifecycleState == PortraitLifecycleState.Departing;
        public bool IsDepartedHidden => lifecycleState == PortraitLifecycleState.DepartedHidden;
        public bool UsesModularCatalog => modularCatalog != null && modularCatalog.IsValid && bodyLayer != null;
        public int ActiveModularMaterialCount => modularRenderer != null ? modularRenderer.ActiveMaterialCount : 0;

        public bool IsVisuallyVisible
        {
            get
            {
                if (appliedTint.a <= 0.001f)
                    return false;
                if (UsesModularCatalog)
                    return bodyLayer != null && bodyLayer.enabled;
                return layers != null && layers.Length > 0 && layers[0] != null && layers[0].enabled;
            }
        }

        public float CurrentAlpha => appliedTint.a;
        public Vector2 CurrentAnchoredPosition => figure != null ? figure.anchoredPosition : Vector2.zero;
        public int CurrentSeed => currentAppearance.IdentityId;
        public VillagerAppearance CurrentAppearance => currentAppearance;
        public bool HasAppearance => hasAppearance;

        void OnDestroy()
        {
            modularRenderer?.Dispose();
            modularRenderer = null;
        }

        public void SetFrozen(bool isFrozen)
        {
            frozen = isFrozen;
            if (!frozen)
                return;

            // Never pull a departing or already-departed villager back to the counter or make it visible again.
            if (lifecycleState == PortraitLifecycleState.Departing ||
                lifecycleState == PortraitLifecycleState.DepartedHidden ||
                lifecycleState == PortraitLifecycleState.Hidden)
                return;

            if (lifecycleState == PortraitLifecycleState.Arriving)
            {
                lifecycleState = PortraitLifecycleState.AtCounter;
                elapsed = 1.08f;
                Tick(0f);
            }

            ApplyFrame(0);
        }

        public void Present(int seed, bool animateArrival)
        {
            PresentAppearance(VillagerAppearance.FromSeed(seed, seed), animateArrival, Color.white);
        }

        /// <summary>
        /// Hides the portrait cleanly before an in-engine entrance begins (e.g. Workshop Establishment phase).
        /// </summary>
        public void HideImmediate()
        {
            lifecycleState = PortraitLifecycleState.Hidden;
            frozen = true;
            elapsed = 0f;
            lastFrame = -1;
            ApplyTintAndAlpha(Color.white, 0f);
            SetLayersVisible(false);
        }

        /// <summary>
        /// Drives a deterministic doorway-to-queue walk for the first villager during the continuous
        /// in-engine workshop introduction before handing off seamlessly to PresentAppearance(animateArrival: true).
        /// </summary>
        public void PresentWorkshopIntroWalk(
            VillagerAppearance appearance,
            Vector2 startPosition,
            Vector2 endPosition,
            float startScale,
            float endScale,
            Color fromTint,
            Color toTint,
            float progress01,
            int walkFrame)
        {
            currentAppearance = appearance;
            hasAppearance = true;
            lifecycleState = PortraitLifecycleState.Arriving;
            frozen = true;

            float t = Mathf.Clamp01(progress01);
            float eased = t * t * (3f - 2f * t);
            if (figure != null)
            {
                figure.anchoredPosition = Vector2.Lerp(startPosition, endPosition, eased);
                figure.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, eased);
            }

            float fadeIn = Mathf.InverseLerp(0f, 0.22f, t);
            Color tint = Color.Lerp(fromTint, toTint, eased);
            SetLayersVisible(true);
            ApplyTintAndAlpha(tint, Mathf.Clamp01(fadeIn));
            ApplyFrame(Mathf.Clamp(walkFrame, 0, 6));
        }

        /// <summary>
        /// Presents a villager using its exact persistent VillagerAppearance descriptor (never regenerating random traits),
        /// smoothly transitioning from the waiting queue's dimmed tint into full color as they approach the counter.
        /// </summary>
        public void PresentAppearance(VillagerAppearance appearance, bool animateArrival, Color arrivalStartTint)
        {
            currentAppearance = appearance;
            hasAppearance = true;
            startTint = animateArrival ? arrivalStartTint : Color.white;
            lifecycleState = animateArrival ? PortraitLifecycleState.Arriving : PortraitLifecycleState.AtCounter;
            frozen = false;
            elapsed = 0f;
            lastFrame = -1;
            SetLayersVisible(true);
            ApplyTintAndAlpha(startTint, 1f);
            Tick(0f);
        }

        public void PlayDeparture(float duration = 0.78f)
        {
            if (!useWorkshopWalkPath || figure == null)
            {
                lifecycleState = PortraitLifecycleState.DepartedHidden;
                ApplyTintAndAlpha(Color.white, 0f);
                SetLayersVisible(false);
                return;
            }

            lifecycleState = PortraitLifecycleState.Departing;
            frozen = false;
            departureDuration = Mathf.Max(0.2f, duration);
            elapsed = 0f;
            lastFrame = -1;
            SetLayersVisible(true);
            Tick(0f);
        }

        void Update()
        {
            if (frozen)
                return;
            Tick(Time.unscaledDeltaTime);
        }

        void Tick(float delta)
        {
            if (figure == null || !hasAppearance)
                return;

            bool useModular = UsesModularCatalog;
            if (!useModular && library == null)
                return;

            if (lifecycleState == PortraitLifecycleState.Hidden || lifecycleState == PortraitLifecycleState.DepartedHidden)
            {
                if (useWorkshopWalkPath)
                    figure.anchoredPosition = arrivalEndPosition + departureOffset;
                ApplyTintAndAlpha(Color.white, 0f);
                SetLayersVisible(false);
                return;
            }

            elapsed += Mathf.Max(0f, delta);

            if (lifecycleState == PortraitLifecycleState.Departing)
            {
                float linear = Mathf.Clamp01(elapsed / departureDuration);
                float dt = Mathf.SmoothStep(0f, 1f, linear);
                figure.localScale = Vector3.one * arrivalEndScale;
                figure.anchoredPosition = Vector2.Lerp(arrivalEndPosition, arrivalEndPosition + departureOffset, dt);
                float alpha = Mathf.Lerp(1f, 0f, Mathf.InverseLerp(0.45f, 1f, dt));
                ApplyTintAndAlpha(Color.white, alpha);
                int cycleLen = useModular ? 4 : 6;
                int depFrame = linear >= 1f ? 0 : 1 + Mathf.FloorToInt(elapsed / .14f) % cycleLen;
                ApplyFrame(depFrame);
                if (linear >= 1f)
                {
                    // Latch cleanly into DepartedHidden so the villager NEVER snaps back to the counter
                    // or reappears for even a single frame while waiting for the next villager promotion.
                    lifecycleState = PortraitLifecycleState.DepartedHidden;
                    ApplyTintAndAlpha(Color.white, 0f);
                    SetLayersVisible(false);
                }
                return;
            }

            bool arriving = lifecycleState == PortraitLifecycleState.Arriving;
            float linearArrive = arriving ? Mathf.Clamp01(elapsed / 1.08f) : 1f;
            float t = arriving ? Mathf.SmoothStep(0f, 1f, linearArrive) : 1f;
            if (useWorkshopWalkPath)
            {
                figure.localScale = Vector3.one * Mathf.Lerp(arrivalStartScale, arrivalEndScale, t);
                figure.anchoredPosition = Vector2.Lerp(arrivalStartPosition, arrivalEndPosition, t);
                Color tint = Color.Lerp(startTint, Color.white, t);
                ApplyTintAndAlpha(tint, 1f);
            }
            else
            {
                figure.localScale = Vector3.one * Mathf.Lerp(.78f, 1f, t);
                figure.anchoredPosition = new Vector2(0f, Mathf.Lerp(-112f, -170f, t));
                ApplyTintAndAlpha(Color.white, 1f);
            }

            if (arriving && linearArrive >= 1f)
                lifecycleState = PortraitLifecycleState.AtCounter;

            int walkCycleLen = useModular ? 4 : 6;
            int frame = lifecycleState == PortraitLifecycleState.AtCounter ? 0 : 1 + Mathf.FloorToInt(elapsed / .15f) % walkCycleLen;
            ApplyFrame(frame);
        }

        void SetLayersVisible(bool visible)
        {
            if (UsesModularCatalog)
            {
                if (modularRenderer != null)
                {
                    modularRenderer.SetTintAndVisibility(bodyLayer, faceLayer, garmentLayer, hairLayer, appliedTint, visible);
                }
                else
                {
                    if (bodyLayer != null) bodyLayer.enabled = visible;
                    if (faceLayer != null) faceLayer.enabled = visible;
                    if (garmentLayer != null) garmentLayer.enabled = visible;
                    if (hairLayer != null) hairLayer.enabled = visible && hairLayer.sprite != null;
                }

                if (lowerBodyLayer != null)
                    lowerBodyLayer.enabled = false;
                return;
            }

            if (layers != null)
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i] != null)
                        layers[i].enabled = visible;
                }
            }

            if (lowerBodyLayer != null)
                lowerBodyLayer.enabled = visible && lowerBodyLayer.sprite != null;
        }

        void ApplyFrame(int frame)
        {
            if (lifecycleState == PortraitLifecycleState.Hidden || lifecycleState == PortraitLifecycleState.DepartedHidden)
                return;

            if (frame == lastFrame)
                return;
            lastFrame = frame;

            if (UsesModularCatalog)
            {
                modularRenderer ??= new VillagerLayerRenderer();
                modularRenderer.Apply(
                    modularCatalog,
                    bodyLayer,
                    faceLayer,
                    garmentLayer,
                    hairLayer,
                    currentAppearance,
                    frame,
                    appliedTint,
                    visible: true);

                if (lowerBodyLayer != null)
                    lowerBodyLayer.enabled = false;
                return;
            }

            int[] rows = { currentAppearance.SkinRow, currentAppearance.ShirtRow, currentAppearance.HairRow };
            if (library != null && library.rows != null && library.rows.Length >= 49)
            {
                for (int i = 0; i < layers.Length && i < rows.Length; i++)
                    if (layers[i] != null)
                        layers[i].sprite = library.rows[rows[i]].frames[frame];
            }

            if (lowerBodyLayer != null && lowerBodyFrames != null && lowerBodyFrames.Length >= 21)
            {
                int idx = currentAppearance.LowerStyle * 7 + Mathf.Clamp(frame, 0, 6);
                lowerBodyLayer.sprite = lowerBodyFrames[idx];
                lowerBodyLayer.enabled = lowerBodyLayer.sprite != null;
            }
        }

        void ApplyTintAndAlpha(Color tint, float alpha)
        {
            appliedTint = new Color(tint.r, tint.g, tint.b, alpha);

            if (UsesModularCatalog)
            {
                bool visible = lifecycleState != PortraitLifecycleState.Hidden &&
                               lifecycleState != PortraitLifecycleState.DepartedHidden;
                if (modularRenderer != null)
                    modularRenderer.SetTintAndVisibility(bodyLayer, faceLayer, garmentLayer, hairLayer, appliedTint, visible);
                else
                {
                    if (bodyLayer != null) bodyLayer.color = appliedTint;
                    if (faceLayer != null) faceLayer.color = appliedTint;
                    if (garmentLayer != null) garmentLayer.color = appliedTint;
                    if (hairLayer != null) hairLayer.color = appliedTint;
                }
                if (lowerBodyLayer != null)
                    lowerBodyLayer.enabled = false;
                return;
            }

            if (layers != null)
            {
                for (int i = 0; i < layers.Length; i++)
                {
                    if (layers[i] == null) continue;
                    layers[i].color = appliedTint;
                }
            }
            if (lowerBodyLayer != null)
                lowerBodyLayer.color = appliedTint;
        }
    }
}
