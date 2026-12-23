using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// True persistent-identity FIFO continuous narrative villager queue using a bounded, reusable object pool.
    /// Every villager keeps its exact VillagerAppearance (skin, face variant, eyes, hair, garment) from doorway
    /// entrance through each single-file waiting slot up to the counter and departure. Strictly decoupled from
    /// remaining stimuli, CandidateIndex, modelId, expected answers, score or streak.
    /// </summary>
    public sealed class TrialVillagerQueueView : MonoBehaviour
    {
        [Serializable]
        public sealed class QueueSlot
        {
            public RectTransform root;
            public Image[] upperLayers;
            public Image lowerBodyLayer;

            [Header("Camadas modulares 48x64 (Protótipo A)")]
            public Image bodyLayer;
            public Image faceLayer;
            public Image garmentLayer;
            public Image hairLayer;

            public Vector2 restAnchoredPosition;
            public float restScale = 0.8f;

            [NonSerialized]
            internal VillagerLayerRenderer modularRenderer;
        }

        [Header("Catálogo modular 48x64 (Protótipo A)")]
        public VillagerCatalog modularCatalog;

        [Header("Fallback legado (preservado para testes sintéticos)")]
        public PortraitLibrary library;
        public Sprite[] lowerBodyFrames;
        public QueueSlot[] slots = Array.Empty<QueueSlot>();

        [Header("Fila em fila única com profundidade e entrada pela porta")]
        public Color nearQueueTint = new Color(0.68f, 0.64f, 0.66f, 1f);
        public Color farQueueTint = new Color(0.38f, 0.35f, 0.40f, 0.98f);
        public Vector2 doorwaySpawnPosition = new Vector2(-248f, 124f);
        public float doorwaySpawnScale = 0.62f;
        public float advanceDuration = 1.08f;

        private readonly List<VillagerAppearance> waitingIdentities = new();
        private VillagerAppearance activeIdentity;
        private VillagerAppearanceGenerator appearanceGenerator;
        private int sessionSalt = 419;
        private bool hasExplicitSalt;
        private bool sessionInitialized;
        private bool pendingPromotion;
        private bool frozen;
        private bool advancing;
        private float advanceElapsed;
        private int lastWalkFrame = -1;

        public int NarrativeHeadIndex => Math.Max(0, activeIdentity.IdentityId - 1);
        public VillagerAppearance ActiveIdentity => activeIdentity;
        public int ActiveVillagerSeed => activeIdentity.IdentityId;
        public int VisibleWaitingCount => slots != null ? slots.Length : 0;
        public bool IsAdvancing => advancing;
        public bool HasPendingPromotion => pendingPromotion;
        public Color FrontWaitingTint => nearQueueTint;
        public bool UsesModularCatalog => modularCatalog != null && modularCatalog.IsValid;
        public int SessionSeedUsed => appearanceGenerator != null ? appearanceGenerator.SeedUsed : sessionSalt;

        public int TotalActiveModularMaterials
        {
            get
            {
                int total = 0;
                if (slots != null)
                {
                    for (int i = 0; i < slots.Length; i++)
                    {
                        if (slots[i]?.modularRenderer != null)
                            total += slots[i].modularRenderer.ActiveMaterialCount;
                    }
                }
                return total;
            }
        }

        public VillagerAppearance GetWaitingIdentity(int slotIndex)
        {
            EnsureInitializedInternal();
            return slotIndex >= 0 && slotIndex < waitingIdentities.Count
                ? waitingIdentities[slotIndex]
                : default;
        }

        public int GetWaitingSlotSeed(int slotIndex) => GetWaitingIdentity(slotIndex).IdentityId;

        /// <summary>
        /// Resets the bounded continuous FIFO queue for a new gameplay session with a fresh isolated per-session seed.
        /// </summary>
        public void ResetForNewSession()
        {
            hasExplicitSalt = false;
            ResetForNewSessionInternal(VillagerAppearanceGenerator.CreateSessionSeed());
        }

        /// <summary>
        /// Resets the bounded continuous FIFO queue with an explicit deterministic salt (used by reproducible tests).
        /// </summary>
        public void ResetForNewSession(int salt)
        {
            hasExplicitSalt = true;
            ResetForNewSessionInternal(salt);
        }

        private void ResetForNewSessionInternal(int salt)
        {
            sessionSalt = salt;
            EnsureGenerator();
            appearanceGenerator.Reset(salt);
            waitingIdentities.Clear();

            activeIdentity = appearanceGenerator.NextAppearance(default);
            VillagerAppearance prev = activeIdentity;
            int capacity = slots != null ? slots.Length : 0;
            for (int i = 0; i < capacity; i++)
            {
                var next = appearanceGenerator.NextAppearance(prev);
                waitingIdentities.Add(next);
                prev = next;
            }

            sessionInitialized = true;
            pendingPromotion = false;
            advancing = false;
            advanceElapsed = 0f;
            lastWalkFrame = -1;
            ApplyStaticQueue();
        }

        /// <summary>
        /// Ensures the FIFO pool is populated without mutating or regenerating any existing villager
        /// (used on initial display, wrong-answer retry, pause/resume, interruption or village return).
        /// </summary>
        public void EnsurePopulated()
        {
            EnsureInitializedInternal();
            if (!advancing)
                ApplyStaticQueue();
        }

        /// <summary>
        /// Mirrors the exact persistent FIFO identities from another queue view (e.g. Tutorial Screen 1 -> Screen 2)
        /// so villager identities and ordering remain unbroken across tutorial stages.
        /// </summary>
        public void CopyStateFrom(TrialVillagerQueueView source)
        {
            if (source == null)
            {
                EnsurePopulated();
                return;
            }

            source.EnsureInitializedInternal();
            sessionSalt = source.sessionSalt;
            hasExplicitSalt = source.hasExplicitSalt;
            EnsureGenerator();
            appearanceGenerator.CopyStateFrom(source.appearanceGenerator);
            activeIdentity = source.activeIdentity;
            waitingIdentities.Clear();

            int capacity = slots != null ? slots.Length : 0;
            for (int i = 0; i < capacity && i < source.waitingIdentities.Count; i++)
                waitingIdentities.Add(source.waitingIdentities[i]);

            while (waitingIdentities.Count < capacity)
            {
                var prev = waitingIdentities.Count > 0 ? waitingIdentities[waitingIdentities.Count - 1] : activeIdentity;
                waitingIdentities.Add(appearanceGenerator.NextAppearance(prev));
            }

            sessionInitialized = true;
            pendingPromotion = false;
            advancing = false;
            advanceElapsed = 0f;
            lastWalkFrame = -1;
            ApplyStaticQueue();
        }

        /// <summary>
        /// Hides all waiting queue slots inside the doorway prior to the in-engine workshop introduction
        /// without resetting or regenerating the session's FIFO identities.
        /// </summary>
        public void SetIntroHidden()
        {
            EnsureInitializedInternal();
            advancing = false;
            advanceElapsed = 0f;
            lastWalkFrame = -1;
            if (slots == null)
                return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i] != null && slots[i].root != null)
                    slots[i].root.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Drives Phase B of the continuous in-engine workshop introduction: waiting villagers emerge
        /// through the actual doorway in single file behind the first villager, reaching the exact starting
        /// positions of BeginIntroApproachAdvance() so Phase C flows without a single teleport or swap.
        /// </summary>
        public void ApplyIntroQueueFormation(float progress01, int walkFrame)
        {
            EnsureInitializedInternal();
            if (slots == null || slots.Length == 0 || waitingIdentities.Count == 0)
                return;

            float p = Mathf.Clamp01(progress01);
            int count = Mathf.Min(slots.Length, waitingIdentities.Count);

            for (int i = 0; i < count; i++)
            {
                var slot = slots[i];
                if (slot == null || slot.root == null)
                    continue;

                if (i + 1 >= count || slots[i + 1] == null)
                {
                    slot.root.gameObject.SetActive(false);
                    continue;
                }

                float startT = 0.22f + i * 0.24f;
                if (p <= startT)
                {
                    slot.root.gameObject.SetActive(false);
                    continue;
                }

                float localT = Mathf.Clamp01((p - startT) / Mathf.Max(0.05f, 1f - startT));
                float eased = localT * localT * (3f - 2f * localT);

                slot.root.gameObject.SetActive(true);
                slot.root.anchoredPosition = Vector2.Lerp(doorwaySpawnPosition, slots[i + 1].restAnchoredPosition, eased);
                slot.root.localScale = Vector3.one * Mathf.Lerp(doorwaySpawnScale, slots[i + 1].restScale, eased);

                float targetDepthT = count > 1 ? (float)(i + 1) / (count - 1) : 1f;
                Color baseTint = Color.Lerp(nearQueueTint, farQueueTint, targetDepthT);
                float enterShade = Mathf.Lerp(0.45f, 1f, eased);
                float alpha = Mathf.Lerp(0.15f, baseTint.a, Mathf.InverseLerp(0f, 0.45f, eased));
                Color tint = new Color(baseTint.r * enterShade, baseTint.g * enterShade, baseTint.b * enterShade, alpha);

                int frame = localT >= 1f ? 0 : walkFrame;
                ApplyVillagerPose(slot, waitingIdentities[i], tint, frame);
            }
        }

        /// <summary>
        /// Drives Phase C of the in-engine workshop introduction: advances waiting[0..n-2] one step forward
        /// and brings waiting[n-1] out of the doorway while keeping activeIdentity and waitingIdentities intact.
        /// </summary>
        public void BeginIntroApproachAdvance()
        {
            EnsureInitializedInternal();
            frozen = false;
            advancing = true;
            advanceElapsed = 0f;
            lastWalkFrame = -1;
            ApplyQueueVisuals(0f, 1);
        }

        /// <summary>
        /// Marks the active villager as departing after a correct answer while keeping all waiting
        /// villagers visually intact at their current positions until the next arrival begins.
        /// </summary>
        public void MarkActiveDeparting()
        {
            EnsureInitializedInternal();
            pendingPromotion = true;
        }

        /// <summary>
        /// Performs the true FIFO promotion when the next villager steps forward to the counter:
        /// waiting[0] becomes the new active villager (exact same VillagerAppearance), remaining
        /// waiting villagers walk one step forward, and a single new villager enters through the doorway.
        /// </summary>
        public VillagerAppearance ConsumePendingPromotionAndAnimate()
        {
            EnsureInitializedInternal();
            if (!pendingPromotion)
                return activeIdentity;

            pendingPromotion = false;
            EnsureGenerator();
            if (waitingIdentities.Count > 0)
            {
                activeIdentity = waitingIdentities[0];
                for (int i = 0; i < waitingIdentities.Count - 1; i++)
                    waitingIdentities[i] = waitingIdentities[i + 1];

                VillagerAppearance tailPrev = waitingIdentities.Count >= 2
                    ? waitingIdentities[waitingIdentities.Count - 2]
                    : activeIdentity;
                waitingIdentities[waitingIdentities.Count - 1] = appearanceGenerator.NextAppearance(tailPrev);
            }
            else
            {
                activeIdentity = appearanceGenerator.NextAppearance(activeIdentity);
            }

            advancing = true;
            advanceElapsed = 0f;
            lastWalkFrame = -1;
            ApplyQueueVisuals(0f, 1);
            return activeIdentity;
        }

        /// <summary>
        /// Convenience single-step advance for direct unit testing of FIFO promotion semantics.
        /// </summary>
        public VillagerAppearance AdvanceAfterCompletion()
        {
            MarkActiveDeparting();
            return ConsumePendingPromotionAndAnimate();
        }

        /// <summary>
        /// Freezes or unfreezes all queue motion. When frozen (before/during active measurement),
        /// completes any walk step into its calm resting idle pose immediately.
        /// </summary>
        public void SetFrozen(bool isFrozen)
        {
            frozen = isFrozen;
            if (frozen)
            {
                advancing = false;
                advanceElapsed = 0f;
                lastWalkFrame = -1;
                ApplyStaticQueue();
            }
        }

        private void EnsureGenerator()
        {
            if (appearanceGenerator != null)
                return;

            int skinCount = UsesModularCatalog ? modularCatalog.SkinCount : 6;
            int faceCount = UsesModularCatalog ? modularCatalog.FaceVariantCount : 3;
            int eyeCount = UsesModularCatalog ? modularCatalog.EyeColorCount : 5;
            int hairStyleCount = UsesModularCatalog ? modularCatalog.HairStyleCount : 9;
            int hairColorCount = UsesModularCatalog ? modularCatalog.HairColorCount : 7;
            int garmentStyleCount = UsesModularCatalog ? modularCatalog.GarmentStyleCount : 5;
            int garmentColorCount = UsesModularCatalog ? modularCatalog.GarmentColorCount : 6;

            appearanceGenerator = new VillagerAppearanceGenerator(
                skinCount,
                faceCount,
                eyeCount,
                hairStyleCount,
                hairColorCount,
                garmentStyleCount,
                garmentColorCount,
                hasExplicitSalt ? sessionSalt : (int?)null);
        }

        private void EnsureInitializedInternal()
        {
            if (!sessionInitialized || (slots != null && waitingIdentities.Count != slots.Length))
            {
                if (hasExplicitSalt)
                    ResetForNewSessionInternal(sessionSalt);
                else
                    ResetForNewSession();
            }
        }

        private void OnEnable()
        {
            EnsurePopulated();
        }

        private void OnDestroy()
        {
            if (slots == null)
                return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i]?.modularRenderer != null)
                {
                    slots[i].modularRenderer.Dispose();
                    slots[i].modularRenderer = null;
                }
            }
        }

        private void Update()
        {
            if (frozen || !advancing)
                return;

            advanceElapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            float duration = Mathf.Max(0.2f, advanceDuration);
            float t = Mathf.Clamp01(advanceElapsed / duration);
            float eased = t * t * (3f - 2f * t);
            int cycleLen = UsesModularCatalog ? 4 : 6;
            int walkFrame = t >= 1f ? 0 : 1 + Mathf.FloorToInt(advanceElapsed / 0.15f) % cycleLen;

            ApplyQueueVisuals(eased, walkFrame);

            if (t >= 1f)
            {
                advancing = false;
                ApplyStaticQueue();
            }
        }

        private void ApplyStaticQueue()
        {
            ApplyQueueVisuals(1f, 0);
        }

        private void ApplyQueueVisuals(float progress01, int frame)
        {
            if (slots == null || slots.Length == 0 || waitingIdentities.Count == 0)
                return;

            bool updateSprites = frame != lastWalkFrame || progress01 <= 0.001f || progress01 >= 0.999f;
            if (updateSprites)
                lastWalkFrame = frame;

            int count = Mathf.Min(slots.Length, waitingIdentities.Count);
            for (int i = 0; i < count; i++)
            {
                var slot = slots[i];
                if (slot == null || slot.root == null)
                    continue;

                slot.root.gameObject.SetActive(true);

                // Slot i walks smoothly forward from Slot i+1 (or from deep inside the stone doorway for the tail slot).
                Vector2 fromPos = i + 1 < count && slots[i + 1] != null
                    ? slots[i + 1].restAnchoredPosition
                    : doorwaySpawnPosition;
                float fromScale = i + 1 < count && slots[i + 1] != null
                    ? slots[i + 1].restScale
                    : doorwaySpawnScale;

                Vector2 targetPos = slot.restAnchoredPosition;
                float targetScale = slot.restScale;

                slot.root.anchoredPosition = Vector2.Lerp(fromPos, targetPos, progress01);
                slot.root.localScale = Vector3.one * Mathf.Lerp(fromScale, targetScale, progress01);

                float targetDepthT = count > 1 ? (float)i / (count - 1) : 0f;
                float fromDepthT = i + 1 < count ? (float)(i + 1) / (count - 1) : 1f;
                float depthT = Mathf.Lerp(fromDepthT, targetDepthT, progress01);
                Color tint = Color.Lerp(nearQueueTint, farQueueTint, depthT);

                if (i == count - 1 && progress01 < 1f)
                {
                    float enterShade = Mathf.Lerp(0.45f, 1f, progress01);
                    tint = new Color(tint.r * enterShade, tint.g * enterShade, tint.b * enterShade,
                        Mathf.Lerp(0.15f, tint.a, Mathf.InverseLerp(0f, 0.50f, progress01)));
                }

                ApplyVillagerPose(slot, waitingIdentities[i], tint, frame);
            }
        }

        private void ApplyVillagerPose(QueueSlot slot, VillagerAppearance appearance, Color tint, int frame)
        {
            if (UsesModularCatalog && slot.bodyLayer != null)
            {
                slot.modularRenderer ??= new VillagerLayerRenderer();
                slot.modularRenderer.Apply(
                    modularCatalog,
                    slot.bodyLayer,
                    slot.faceLayer,
                    slot.garmentLayer,
                    slot.hairLayer,
                    appearance,
                    frame,
                    tint,
                    visible: true);

                if (slot.lowerBodyLayer != null)
                    slot.lowerBodyLayer.enabled = false;
                return;
            }

            if (library == null || library.rows == null || library.rows.Length < 49)
                return;

            int[] rows = { appearance.SkinRow, appearance.ShirtRow, appearance.HairRow };
            int safeFrame = Mathf.Clamp(frame, 0, 6);

            if (slot.upperLayers != null)
            {
                for (int l = 0; l < slot.upperLayers.Length && l < rows.Length; l++)
                {
                    var img = slot.upperLayers[l];
                    if (img == null) continue;
                    img.sprite = library.rows[rows[l]].frames[safeFrame];
                    img.color = tint;
                }
            }

            if (slot.lowerBodyLayer != null && lowerBodyFrames != null && lowerBodyFrames.Length >= 21)
            {
                slot.lowerBodyLayer.sprite = lowerBodyFrames[appearance.LowerStyle * 7 + safeFrame];
                slot.lowerBodyLayer.color = tint;
                slot.lowerBodyLayer.enabled = slot.lowerBodyLayer.sprite != null;
            }
        }
    }
}
