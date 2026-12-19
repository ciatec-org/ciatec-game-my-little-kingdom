using System;
using MeuPequenoReino.Core;
using MeuPequenoReino.Gallery;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Redesigned medieval pixel-art HUD for the playable village.
    /// Separates visual presentation from gameplay progression, scoring, telemetry, and camera simulation.
    /// </summary>
    public sealed class VillageHUD : MonoBehaviour
    {
        [Header("Controles principais do HUD")]
        public Button settingsButton;
        public VillageDayNightClock dayNightClock;
        public VillagePopulationPresenter population;
        public Button greatBookButton;
        public Button zoomInButton;
        public Button zoomOutButton;
        public Button recenterButton;

        [Header("Retorno ao desafio e conclusão")]
        // Kept named actionButton so existing telemetry/playmode resume entry points remain wired cleanly.
        public Button actionButton;
        public Button restartButton;
        public Text actionLabel;

        [Header("Diálogo central de seleção")]
        public VillageConstructionDialog constructionDialog;

        [Header("Grande Livro de Projetos")]
        public GreatBookView greatBookView;

        [Header("Conclusão do reino")]
        public KingdomCompletionBanner completionBanner;

        [Header("Cursores da vila")]
        public VillageCursorController cursorController;

        // Legacy optional references kept null-safe for clean migration without breaking scene deserialization.
        [HideInInspector] public Text heading;
        [HideInInspector] public Text message;

        private VillageWorld boundVillage;
        private bool cameraButtonsWired;

        public Func<bool> IsExternalModalOpen;
        public bool IsDialogOpen => constructionDialog != null && constructionDialog.IsOpen;
        public bool IsBookOpen => greatBookView != null && greatBookView.IsOpen;
        public bool IsAnyModalOpen => IsDialogOpen || IsBookOpen || (IsExternalModalOpen != null && IsExternalModalOpen());

        public void BindVillage(VillageWorld village)
        {
            boundVillage = village;
            if (dayNightClock != null && village != null)
                dayNightClock.Bind(village.Lighting);

            if (!cameraButtonsWired)
            {
                if (zoomInButton != null)
                    zoomInButton.onClick.AddListener(ZoomIn);
                if (zoomOutButton != null)
                    zoomOutButton.onClick.AddListener(ZoomOut);
                if (recenterButton != null)
                    recenterButton.onClick.AddListener(RecenterCamera);
                cameraButtonsWired = true;
            }

            // Settings and Great Book are active on playable village screens when not blocked by modals.
            if (settingsButton != null)
                settingsButton.interactable = true;
            if (greatBookButton != null)
                greatBookButton.interactable = greatBookView != null;
        }

        public void Refresh(GameSession session, bool busy)
        {
            if (session == null)
                return;

            if (population != null)
                population.Refresh(session.TotalPoints);

            if (dayNightClock != null && boundVillage != null)
                dayNightClock.Bind(boundVillage.Lighting);

            bool modalOpen = IsAnyModalOpen;

            // Return-to-trial button is visible ONLY when an existing trial can be resumed.
            bool canResume = session.Paused && !busy && !modalOpen && session.Screen != GameScreen.BuildingComplete;
            if (actionButton != null)
            {
                actionButton.gameObject.SetActive(canResume);
                actionButton.interactable = canResume;
            }

            // Restart control is visible ONLY on the completed FinalVillage screen.
            bool canRestart = session.Complete && !busy && !modalOpen && session.Screen == GameScreen.FinalVillage;
            if (restartButton != null)
            {
                restartButton.gameObject.SetActive(canRestart);
                restartButton.interactable = canRestart;
            }

            if (actionLabel != null)
                actionLabel.text = canRestart ? "REINICIAR" : "";

            bool canUseHudModals = !busy && !modalOpen && session.Screen != GameScreen.BuildingComplete;
            if (settingsButton != null)
                settingsButton.interactable = canUseHudModals;
            if (greatBookButton != null)
                greatBookButton.interactable = greatBookView != null && canUseHudModals;

            RefreshCameraButtons(busy);
        }

        private void LateUpdate()
        {
            if (boundVillage == null)
                return;
            RefreshCameraButtons(boundVillage.Busy);
        }

        private void RefreshCameraButtons(bool busy)
        {
            bool modalOpen = IsAnyModalOpen;
            bool blocked = busy || modalOpen || boundVillage == null || boundVillage.cameraDrag == null;
            if (zoomInButton != null)
                zoomInButton.interactable = !blocked && boundVillage.cameraDrag.CanZoomIn;
            if (zoomOutButton != null)
                zoomOutButton.interactable = !blocked && boundVillage.cameraDrag.CanZoomOut;
            if (recenterButton != null)
                recenterButton.interactable = !blocked;
            if (boundVillage != null && boundVillage.Session != null)
            {
                bool canUseHudModals = !busy && !modalOpen && boundVillage.Session.Screen != GameScreen.BuildingComplete;
                if (settingsButton != null)
                    settingsButton.interactable = canUseHudModals;
                if (greatBookButton != null)
                    greatBookButton.interactable = greatBookView != null && canUseHudModals;
            }
        }

        private void ZoomIn()
        {
            if (boundVillage == null || boundVillage.Busy || IsAnyModalOpen || boundVillage.cameraDrag == null)
                return;
            boundVillage.cameraDrag.ZoomByStep(1.5f);
        }

        private void ZoomOut()
        {
            if (boundVillage == null || boundVillage.Busy || IsAnyModalOpen || boundVillage.cameraDrag == null)
                return;
            boundVillage.cameraDrag.ZoomByStep(-1.5f);
        }

        private void RecenterCamera()
        {
            if (boundVillage == null || boundVillage.Busy || IsAnyModalOpen)
                return;
            boundVillage.RecenterView();
        }
    }
}
