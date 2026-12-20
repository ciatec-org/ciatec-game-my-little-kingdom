using System;
using MeuPequenoReino.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Central confirmation and locked-dependency modal dialog for village construction plots.
    /// Purely visual/interactive; delegates actual construction start to GameApplication.
    /// </summary>
    public sealed class VillageConstructionDialog : MonoBehaviour
    {
        [Header("Referências principais")]
        public GameObject panelRoot;
        public Text titleLabel;
        public Image silhouetteImage;
        public Image padlockOverlay;
        public GameObject dependencyStrip;
        public Image prerequisiteIconImage;
        public Image dependencyArrowImage;
        public Image targetPreviewImage;
        public Button cancelButton;
        public Button confirmButton;
        public Image confirmCheckIcon;

        [Header("Catálogo visual")]
        public VillageBuildingArtCatalog artCatalog;

        private Action onConfirm;
        private Action onCancel;
        private bool wired;

        public bool IsOpen => panelRoot != null && panelRoot.activeSelf;
        public BuildingDefinition DisplayedBuilding { get; private set; }
        public bool IsLockedView { get; private set; }

        public void Initialize(Action confirmAction, Action cancelAction)
        {
            onConfirm = confirmAction;
            onCancel = cancelAction;
            if (!wired)
            {
                if (confirmButton != null)
                    confirmButton.onClick.AddListener(HandleConfirm);
                if (cancelButton != null)
                    cancelButton.onClick.AddListener(HandleCancel);
                wired = true;
            }
            Hide();
        }

        public void ShowAvailable(BuildingDefinition building)
        {
            if (building == null)
                return;
            DisplayedBuilding = building;
            IsLockedView = false;

            if (titleLabel != null)
                titleLabel.text = building.displayName;

            Sprite icon = null, silhouette = null;
            if (artCatalog != null)
                artCatalog.TryGet(building, out icon, out silhouette);

            if (silhouetteImage != null)
            {
                silhouetteImage.sprite = silhouette != null ? silhouette : icon;
                silhouetteImage.color = Color.black;
                silhouetteImage.preserveAspect = true;
                silhouetteImage.enabled = silhouetteImage.sprite != null;
            }

            if (padlockOverlay != null)
                padlockOverlay.gameObject.SetActive(false);

            if (dependencyStrip != null)
                dependencyStrip.SetActive(false);

            if (confirmButton != null)
            {
                confirmButton.gameObject.SetActive(true);
                confirmButton.interactable = true;
            }
            if (confirmCheckIcon != null)
                confirmCheckIcon.color = Color.white;

            if (panelRoot != null)
                panelRoot.SetActive(true);
            gameObject.SetActive(true);

            SelectDefaultButton();
        }

        public void ShowLocked(BuildingDefinition building, GameSession session, KingdomDefinition kingdom)
        {
            if (building == null)
                return;
            DisplayedBuilding = building;
            IsLockedView = true;

            if (titleLabel != null)
                titleLabel.text = building.displayName;

            Sprite targetIcon = null, targetSilhouette = null;
            if (artCatalog != null)
                artCatalog.TryGet(building, out targetIcon, out targetSilhouette);

            if (silhouetteImage != null)
            {
                silhouetteImage.sprite = targetSilhouette != null ? targetSilhouette : targetIcon;
                silhouetteImage.color = Color.black;
                silhouetteImage.preserveAspect = true;
                silhouetteImage.enabled = silhouetteImage.sprite != null;
            }

            if (padlockOverlay != null)
                padlockOverlay.gameObject.SetActive(true);

            bool hasPrerequisite = building.prerequisite != null;
            if (dependencyStrip != null)
                dependencyStrip.SetActive(hasPrerequisite);

            if (hasPrerequisite)
            {
                Sprite prereqIcon = null, prereqSilhouette = null;
                if (artCatalog != null)
                    artCatalog.TryGet(building.prerequisite, out prereqIcon, out prereqSilhouette);

                bool prereqBuilt = IsCompleted(session, kingdom, building.prerequisite);
                bool targetBuilt = IsCompleted(session, kingdom, building);

                if (prerequisiteIconImage != null)
                {
                    ApplyCompletionArt(prerequisiteIconImage, prereqIcon, prereqSilhouette, prereqBuilt);
                }

                if (dependencyArrowImage != null)
                    dependencyArrowImage.enabled = true;

                if (targetPreviewImage != null)
                {
                    ApplyCompletionArt(targetPreviewImage, targetIcon, targetSilhouette, targetBuilt);
                }
            }

            // Locked constructions must never permit confirmation while prerequisites remain unmet.
            if (confirmButton != null)
            {
                confirmButton.gameObject.SetActive(true);
                confirmButton.interactable = false;
            }
            if (confirmCheckIcon != null)
                confirmCheckIcon.color = new Color(1f, 1f, 1f, 0.45f);

            if (panelRoot != null)
                panelRoot.SetActive(true);
            gameObject.SetActive(true);

            SelectDefaultButton();
        }

        public void Hide()
        {
            DisplayedBuilding = null;
            IsLockedView = false;
            if (panelRoot != null)
                panelRoot.SetActive(false);
            if (EventSystem.current != null)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                if (selected != null && selected.transform.IsChildOf(transform))
                    EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void SelectDefaultButton()
        {
            if (EventSystem.current == null)
                return;
            var preferred = (!IsLockedView && confirmButton != null && confirmButton.interactable)
                ? confirmButton
                : cancelButton;
            if (preferred != null && preferred.gameObject.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(preferred.gameObject);
        }

        private void Update()
        {
            if (!IsOpen)
                return;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                HandleCancel();
        }

        private void HandleConfirm()
        {
            if (IsLockedView || DisplayedBuilding == null)
                return;
            onConfirm?.Invoke();
        }

        private void HandleCancel()
        {
            onCancel?.Invoke();
        }

        private static bool IsCompleted(GameSession session, KingdomDefinition kingdom, BuildingDefinition building)
        {
            if (session == null || kingdom == null || building == null)
                return false;
            int index = kingdom.IndexOf(building);
            return index >= 0 && session.IsBuilt(index);
        }

        private static void ApplyCompletionArt(Image target, Sprite colorIcon, Sprite blackSilhouette, bool completed)
        {
            if (completed)
            {
                target.sprite = colorIcon != null ? colorIcon : blackSilhouette;
                target.color = Color.white;
            }
            else
            {
                target.sprite = blackSilhouette != null ? blackSilhouette : colorIcon;
                target.color = Color.black;
            }
            target.preserveAspect = true;
            target.enabled = target.sprite != null;
        }
    }
}
