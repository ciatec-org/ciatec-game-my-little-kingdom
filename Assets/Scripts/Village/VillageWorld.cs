using System;
using System.Collections;
using System.Linq;
using MeuPequenoReino.Core;
using MeuPequenoReino.Gallery;
using UnityEngine;

namespace MeuPequenoReino
{
    public sealed class VillageWorld : MonoBehaviour
    {
        public const string CompositionScene = "VillageAuthoring";
        public const string InitialTutorialHouseLotId = "g4-House";

        public VillageBuilding[] buildings;
        public VillageCameraDrag cameraDrag { get; private set; }
        public GameSession Session { get; private set; }
        public bool Busy { get; private set; }
        public VillagePrototype Composition { get; private set; }
        public VillageAuthoringLayout Layout { get; private set; }
        public GalleryLightingCycle Lighting => lighting;
        public Action<VillageBuilding> Selected;
        public GameObject InitialTutorialHouseArt => initialTutorialHouseArt;
        public bool IsInitialTutorialHouseVisible => initialTutorialHouseArt != null && initialTutorialHouseArt.activeInHierarchy;

        internal float revealDurationScale = 1f;

        KingdomDefinition definition;
        GalleryLightingCycle lighting;
        VillageBuilding bridge;
        GameObject initialTutorialHouseArt;
        Vector3 initialTutorialHouseScale = Vector3.one;
        bool deferInitialHouseVisualReveal;
        GameObject activeFirstHouseFeedback;
        Vector2 viewCenter;
        float viewSize;
        double lightingStartedAt;
        bool showingBackdrop;
        bool bridgeOpen;
        Transform revealingArt;
        Vector3 revealingScale;
        Vector3 revealingLocalPosition;

        public void AttachComposition(VillagePrototype composition)
        {
            Composition = composition;
            Layout = composition.GetComponent<VillageAuthoringLayout>();
            lighting = composition.GetComponent<GalleryLightingCycle>();
            composition.UseInGame();

            cameraDrag = composition.ViewCamera.gameObject.AddComponent<VillageCameraDrag>();
            cameraDrag.mapCamera = composition.ViewCamera;
            cameraDrag.mapCamera.depth = 10;
            cameraDrag.bounds = composition.CameraBounds;
            cameraDrag.MinimumSize = composition.MinimumSize;
            cameraDrag.enabled = false;

            var placements = Layout.Placements().ToDictionary(item => item.StableId);
            foreach (var building in buildings)
            {
                if (!placements.TryGetValue(building.LotId, out var placement) ||
                    placement.Kind != (building.isBridge ? VillagePlacement.Category.Bridge : VillagePlacement.Category.MandatoryLot))
                    throw new InvalidOperationException($"Lote inválido para {building.definition.id}: {building.LotId}.");
                building.BindPlacement(Layout, placement, composition.ViewCamera);
                if (building.isBridge)
                    bridge = building;
            }

            if (placements.TryGetValue(InitialTutorialHouseLotId, out var initialHousePlacement))
            {
                initialTutorialHouseArt = initialHousePlacement.gameObject;
                initialTutorialHouseScale = initialTutorialHouseArt.transform.localScale;
            }

            ResetView();
        }

        public void Initialize(GameSession session, KingdomDefinition kingdom)
        {
            Session = session;
            definition = kingdom;
            lightingStartedAt = -1;
            deferInitialHouseVisualReveal = false;
            ClearFirstHouseFeedback();
            lighting?.ResetGameplayClock();
            bridgeOpen = bridge.BuiltFor(session, kingdom);
            foreach (var building in buildings)
                building.Initialize(session, kingdom, Select);
        }

        public void EnsureGameplayClockStarted()
        {
            if (lightingStartedAt < 0)
                lightingStartedAt = Time.unscaledTimeAsDouble;
            lighting?.StartGameplayClock(lightingStartedAt);
        }

        void OnEnable()
        {
            if (Session == null)
                return;
            showingBackdrop = false;
            Composition.gameObject.SetActive(true);
            Composition.ShowGameStage(false, bridgeOpen);
            if (lightingStartedAt < 0)
                lightingStartedAt = Time.unscaledTimeAsDouble;
            lighting.StartGameplayClock(lightingStartedAt);
            lighting.SetGameLighting(false, lightingStartedAt);
            cameraDrag.enabled = true;
            cameraDrag.SetView(viewCenter, viewSize);
            Refresh();
        }

        void OnDisable()
        {
            if (Composition == null)
                return;
            ClearFirstHouseFeedback();
            if (cameraDrag != null && cameraDrag.enabled)
            {
                viewCenter = cameraDrag.transform.position;
                viewSize = cameraDrag.mapCamera.orthographicSize;
                cameraDrag.enabled = false;
            }
            lighting?.SetGameplayClockRunning(false);
            Composition.gameObject.SetActive(false);
        }

        public void ShowBackdrop()
        {
            showingBackdrop = true;
            deferInitialHouseVisualReveal = false;
            Composition.gameObject.SetActive(true);
            bridge.completedArt.SetActive(true);
            if (initialTutorialHouseArt != null)
                initialTutorialHouseArt.SetActive(true);
            Composition.ShowGameStage(true, true);
            lighting.SetGameLighting(true, Time.unscaledTimeAsDouble);
        }

        public void HideBackdrop()
        {
            if (!showingBackdrop)
                return;
            showingBackdrop = false;
            if (Composition != null)
                Composition.gameObject.SetActive(false);
        }

        public void Refresh()
        {
            foreach (var building in buildings)
                building.Refresh(Busy);
            if (initialTutorialHouseArt != null)
            {
                bool showInitialHouse = Session != null && Session.InitialTutorialHouseBuilt && !deferInitialHouseVisualReveal;
                if (initialTutorialHouseArt.activeSelf != showInitialHouse)
                    initialTutorialHouseArt.SetActive(showInitialHouse);
            }
            if (bridgeOpen != bridge.Built)
            {
                bridgeOpen = bridge.Built;
                Composition.RefreshGameRoutes(bridgeOpen);
            }
            cameraDrag.Locked = Busy;
        }

        public void PrepareFirstHouseReveal()
        {
            Busy = true;
            deferInitialHouseVisualReveal = true;
        }

        public void Select(VillageBuilding building)
        {
            if (Busy || cameraDrag.DraggedThisGesture || cameraDrag.InputBlocked || building.IsCastle)
                return;
            if (Session.Paused && !building.Built)
                return;
            Selected?.Invoke(building);
        }

        public VillageBuilding Find(BuildingDefinition definition)
        {
            foreach (var building in buildings)
                if (building.definition == definition)
                    return building;
            return null;
        }

        public IEnumerator Reveal(int index, Sprite positiveFeedbackSprite = null)
        {
            Busy = true;
            Refresh();
            var building = Find(definition.buildings[index]);
            var art = building.completedArt.transform;
            var focus = building.isBridge ? art.position : building.transform.position;
            Vector2 targetFocus = (Vector2)focus + Vector2.up * .55f;
            float scale = Mathf.Clamp(revealDurationScale, 0.02f, 1f);
            bool reduced = GamePreferences.ReducedMotion;

            cameraDrag.Focus(targetFocus);
            revealingArt = art;
            revealingScale = art.localScale;
            revealingLocalPosition = art.localPosition;
            Vector3 authoredPosition = art.position;

            if (!reduced)
            {
                float elapsed = 0f;
                float buildDuration = 0.70f * scale;
                while (elapsed < buildDuration)
                {
                    elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                    float n = Mathf.Clamp01(elapsed / buildDuration);
                    float pop = n < .75f ? Mathf.Lerp(.2f, 1.08f, n / .75f) : Mathf.Lerp(1.08f, 1f, (n - .75f) / .25f);
                    art.localScale = revealingScale * pop;
                    // Keep the authored lot center fixed while the construction grows.
                    art.position = Vector3.LerpUnclamped(focus, authoredPosition, pop);
                    yield return null;
                }
            }
            art.localScale = revealingScale;
            art.localPosition = revealingLocalPosition;

            if (positiveFeedbackSprite != null)
            {
                Vector3 badgeOrigin = (building.isBridge ? art.position : building.transform.position) + new Vector3(0f, 1.95f, 0f);
                yield return PlayPositiveCheckmarkFeedback(positiveFeedbackSprite, badgeOrigin, 0.85f * scale, reduced);
            }

            RestoreReveal();
            Busy = false;
            Refresh();
        }

        public IEnumerator RevealKingdomOverview()
        {
            Busy = true;
            Refresh();
            Vector2 overviewCenter = Layout != null ? Layout.PresentationCenter : Vector2.zero;
            const float kingdomOverviewSize = 9.4f;
            float scale = Mathf.Clamp(revealDurationScale, 0.02f, 1f);

            if (GamePreferences.ReducedMotion || cameraDrag == null)
            {
                viewCenter = overviewCenter;
                viewSize = kingdomOverviewSize;
                cameraDrag?.SetView(viewCenter, viewSize);
            }
            else
            {
                Vector2 startPos = cameraDrag.transform.position;
                float startSize = cameraDrag.mapCamera.orthographicSize;
                float duration = 0.75f * scale;
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                    cameraDrag.SetView(Vector2.Lerp(startPos, overviewCenter, t), Mathf.Lerp(startSize, kingdomOverviewSize, t));
                    yield return null;
                }
                viewCenter = overviewCenter;
                viewSize = kingdomOverviewSize;
                cameraDrag.SetView(viewCenter, viewSize);
            }

            Busy = false;
            Refresh();
        }

        public IEnumerator RevealFirstHouse(Sprite positiveFeedbackSprite = null)
        {
            Busy = true;
            deferInitialHouseVisualReveal = true;
            Refresh();

            if (initialTutorialHouseArt == null)
            {
                deferInitialHouseVisualReveal = false;
                Busy = false;
                Refresh();
                yield break;
            }

            float scale = Mathf.Clamp(revealDurationScale, 0.02f, 1f);
            bool reduced = GamePreferences.ReducedMotion;
            Vector2 overviewCenter = Layout != null ? Layout.PresentationCenter : Vector2.zero;
            const float overviewSize = 8.4f;
            Vector2 houseFocus = (Vector2)initialTutorialHouseArt.transform.position + Vector2.up * 0.45f;
            const float focusSize = 6.2f;

            // Beat 1: Calm camera pan from village overview toward the initial house lot before construction appears.
            if (reduced)
            {
                cameraDrag.SetView(houseFocus, focusSize);
                yield return WaitUnscaledSeconds(0.18f * scale);
            }
            else
            {
                float approachDuration = 0.40f * scale;
                float elapsed = 0f;
                while (elapsed < approachDuration)
                {
                    elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / approachDuration));
                    cameraDrag.SetView(Vector2.Lerp(overviewCenter, houseFocus, t * 0.65f), Mathf.Lerp(overviewSize, focusSize, t * 0.65f));
                    yield return null;
                }
            }

            // Beat 2: Smooth construction reveal of the authored initial house while completing camera focus.
            deferInitialHouseVisualReveal = false;
            var art = initialTutorialHouseArt.transform;
            revealingArt = art;
            revealingScale = initialTutorialHouseScale;
            revealingLocalPosition = art.localPosition;
            initialTutorialHouseArt.SetActive(true);

            if (!reduced)
            {
                art.localScale = revealingScale * 0.2f;
                float buildDuration = 0.72f * scale;
                float elapsed = 0f;
                while (elapsed < buildDuration)
                {
                    elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                    float n = Mathf.Clamp01(elapsed / buildDuration);
                    float pop = n < 0.75f
                        ? Mathf.Lerp(0.2f, 1.08f, n / 0.75f)
                        : Mathf.Lerp(1.08f, 1f, (n - 0.75f) / 0.25f);
                    art.localScale = revealingScale * pop;
                    float camT = Mathf.SmoothStep(0f, 1f, n);
                    cameraDrag.SetView(Vector2.Lerp(overviewCenter, houseFocus, Mathf.Lerp(0.65f, 1f, camT)),
                        Mathf.Lerp(overviewSize, focusSize, Mathf.Lerp(0.65f, 1f, camT)));
                    yield return null;
                }
            }
            art.localScale = revealingScale;
            cameraDrag.SetView(houseFocus, focusSize);

            // Beat 3: Calm, minimalist positive feedback using the approved pixel-art green checkmark.
            if (positiveFeedbackSprite != null)
                yield return PlayPositiveCheckmarkFeedback(positiveFeedbackSprite, art.position + new Vector3(0f, 1.85f, 0f), 0.95f * scale, reduced);
            else
                yield return WaitUnscaledSeconds(0.50f * scale);

            // Beat 4: Smooth return to comfortable village overview so all available constructions are clearly visible.
            if (!reduced)
            {
                float returnDuration = 0.60f * scale;
                float elapsed = 0f;
                while (elapsed < returnDuration)
                {
                    elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / returnDuration));
                    cameraDrag.SetView(Vector2.Lerp(houseFocus, overviewCenter, t), Mathf.Lerp(focusSize, overviewSize, t));
                    yield return null;
                }
            }

            viewCenter = overviewCenter;
            viewSize = overviewSize;
            cameraDrag.SetView(viewCenter, viewSize);
            RestoreReveal();
            Busy = false;
            Refresh();
        }

        private IEnumerator PlayPositiveCheckmarkFeedback(Sprite sprite, Vector3 startPos, float duration, bool reducedMotion)
        {
            ClearFirstHouseFeedback();
            activeFirstHouseFeedback = new GameObject("FirstHousePositiveFeedback");
            activeFirstHouseFeedback.transform.SetParent(Composition != null ? Composition.transform : transform, true);
            activeFirstHouseFeedback.transform.position = startPos;
            float spriteHeight = Mathf.Max(0.01f, sprite.bounds.size.y);
            activeFirstHouseFeedback.transform.localScale = Vector3.one * (0.85f / spriteHeight);
            var feedbackRenderer = activeFirstHouseFeedback.AddComponent<SpriteRenderer>();
            feedbackRenderer.sprite = sprite;
            feedbackRenderer.sortingOrder = 5000;
            feedbackRenderer.color = reducedMotion ? Color.white : new Color(1f, 1f, 1f, 0f);

            float elapsed = 0f;
            float holdDuration = Mathf.Max(0.05f, duration);
            while (elapsed < holdDuration)
            {
                elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                float n = Mathf.Clamp01(elapsed / holdDuration);
                if (!reducedMotion && feedbackRenderer != null)
                {
                    float alpha = n < 0.22f
                        ? Mathf.SmoothStep(0f, 1f, n / 0.22f)
                        : n > 0.72f
                            ? Mathf.SmoothStep(1f, 0f, (n - 0.72f) / 0.28f)
                            : 1f;
                    feedbackRenderer.color = new Color(1f, 1f, 1f, alpha);
                    activeFirstHouseFeedback.transform.position = startPos + Vector3.up * (0.32f * Mathf.SmoothStep(0f, 1f, n));
                }
                yield return null;
            }
            ClearFirstHouseFeedback();
        }

        private static IEnumerator WaitUnscaledSeconds(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
                yield return null;
            }
        }

        void ClearFirstHouseFeedback()
        {
            if (activeFirstHouseFeedback != null)
            {
                Destroy(activeFirstHouseFeedback);
                activeFirstHouseFeedback = null;
            }
        }

        void RestoreReveal()
        {
            deferInitialHouseVisualReveal = false;
            ClearFirstHouseFeedback();
            if (revealingArt != null)
            {
                revealingArt.localScale = revealingScale;
                revealingArt.localPosition = revealingLocalPosition;
            }
            revealingArt = null;
        }

        public void RecenterView()
        {
            if (Busy || Layout == null)
                return;
            viewCenter = Layout.PresentationCenter;
            viewSize = 8.4f;
            if (cameraDrag != null && cameraDrag.enabled)
                cameraDrag.SetView(viewCenter, viewSize);
        }

        public void ResetView()
        {
            Busy = false;
            viewCenter = Layout.PresentationCenter;
            viewSize = 8.4f;
            RestoreReveal();
            if (cameraDrag != null && cameraDrag.enabled)
                cameraDrag.SetView(viewCenter, viewSize);
        }
    }
}