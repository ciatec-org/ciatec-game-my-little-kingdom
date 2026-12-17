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

        public VillageBuilding[] buildings;
        public VillageCameraDrag cameraDrag { get; private set; }
        public GameSession Session { get; private set; }
        public bool Busy { get; private set; }
        public VillagePrototype Composition { get; private set; }
        public VillageAuthoringLayout Layout { get; private set; }
        public GalleryLightingCycle Lighting => lighting;
        public Action<VillageBuilding> Selected;

        KingdomDefinition definition;
        GalleryLightingCycle lighting;
        VillageBuilding bridge;
        Vector2 viewCenter;
        float viewSize;
        double lightingStartedAt;
        bool showingBackdrop;
        bool bridgeOpen;
        Transform revealingArt;
        Vector3 revealingScale;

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

            ResetView();
        }

        public void Initialize(GameSession session, KingdomDefinition kingdom)
        {
            Session = session;
            definition = kingdom;
            lightingStartedAt = -1;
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
            Composition.gameObject.SetActive(true);
            bridge.completedArt.SetActive(true);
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
            if (bridgeOpen != bridge.Built)
            {
                bridgeOpen = bridge.Built;
                Composition.RefreshGameRoutes(bridgeOpen);
            }
            cameraDrag.Locked = Busy;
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

        public IEnumerator Reveal(int index)
        {
            Busy = true;
            Refresh();
            var building = Find(definition.buildings[index]);
            var art = building.completedArt.transform;
            var focus = building.isBridge ? art.position : building.transform.position;
            cameraDrag.Focus((Vector2)focus + Vector2.up * .55f);
            float elapsed = 0;
            revealingArt = art;
            revealingScale = art.localScale;
            while (elapsed < .7f)
            {
                elapsed += Time.unscaledDeltaTime;
                float n = Mathf.Clamp01(elapsed / .7f);
                float scale = n < .75f ? Mathf.Lerp(.2f, 1.08f, n / .75f) : Mathf.Lerp(1.08f, 1, (n - .75f) / .25f);
                art.localScale = revealingScale * scale;
                yield return null;
            }
            RestoreReveal();
            Busy = false;
            Refresh();
        }

        void RestoreReveal()
        {
            if (revealingArt != null)
                revealingArt.localScale = revealingScale;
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