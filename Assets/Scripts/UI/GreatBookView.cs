using System;
using System.Collections.Generic;
using MeuPequenoReino.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Great Book of Projects (Grande Livro de Projetos) — medieval illustrated two-page manuscript
    /// complementing village navigation. Reads all states strictly from GameSession and KingdomDefinition
    /// and delegates Start / Resume / Observatory actions to authoritative GameApplication methods.
    /// </summary>
    public sealed class GreatBookView : MonoBehaviour
    {
        public const int ItemsPerPage = 6;
        private const int GridColumns = 2;

        [Header("Catálogo de ilustrações autorais")]
        public GreatBookIllustrationCatalog catalog;

        [Header("Estrutura principal do livro")]
        public GameObject modalRoot;
        public Image bookSpreadImage;
        public AccessibleButton closeButton;

        [Header("Página esquerda — Catálogo de projetos")]
        public GreatBookCatalogItemView[] catalogSlots = Array.Empty<GreatBookCatalogItemView>();
        public AccessibleButton previousPageButton;
        public AccessibleButton nextPageButton;

        [Header("Página direita — Projeto selecionado")]
        public Text projectTitleLabel;
        public Image detailSilhouetteImage;
        public Image detailInkImage;
        public Image detailColorImage;
        public Image detailCheckmarkBadge;
        public Image detailPadlockBadge;

        [Header("Progresso visual (EM ANDAMENTO)")]
        public GameObject progressRowRoot;
        public Image[] progressOrbs = Array.Empty<Image>();

        [Header("Dependência visual (BLOQUEADO)")]
        public GameObject dependencyStripRoot;
        public Image prereqSilhouetteImage;
        public Image prereqInkImage;
        public Image prereqColorImage;
        public Image prereqCheckBadge;
        public Image prereqPadlockBadge;
        public Image dependencyArrowImage;
        public Image targetDepSilhouetteImage;

        [Header("Ação contextual (INICIAR / RETOMAR / OBSERVATÓRIO)")]
        public AccessibleButton primaryActionButton;
        public Image primaryActionPlate;
        public Image primaryActionIcon;

        private readonly List<GreatBookProjectEntry> entries = new();
        private GameSession session;
        private KingdomDefinition kingdom;
        private Action<int> onRequestStartBuilding;
        private Action onRequestResumeBuilding;
        private Action onRequestOpenObservatory;
        private Action onClosed;

        private int selectedIndex = -1;
        private int currentPage;
        private bool wired;
        private bool waitForConfirmRelease;
        private int lastHandledMoveFrame = -1;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;
        public int EntryCount => entries.Count;
        public int SelectedIndex => selectedIndex;
        public int CurrentPage => currentPage;
        public int TotalPages => Mathf.Max(1, Mathf.CeilToInt(entries.Count / (float)ItemsPerPage));
        public bool HasSelectedEntry => selectedIndex >= 0 && selectedIndex < entries.Count;
        public GreatBookProjectEntry SelectedEntry => HasSelectedEntry ? entries[selectedIndex] : default;
        public IReadOnlyList<GreatBookProjectEntry> Entries => entries;

        public void Initialize(
            Action<int> requestStartBuilding,
            Action requestResumeBuilding,
            Action requestOpenObservatory,
            Action closed)
        {
            onRequestStartBuilding = requestStartBuilding;
            onRequestResumeBuilding = requestResumeBuilding;
            onRequestOpenObservatory = requestOpenObservatory;
            onClosed = closed;

            if (!wired)
            {
                if (closeButton != null)
                {
                    closeButton.onClick.AddListener(HandleCloseClicked);
                    closeButton.MoveOverride = HandleButtonMove;
                }
                if (primaryActionButton != null)
                {
                    primaryActionButton.onClick.AddListener(HandlePrimaryActionClicked);
                    primaryActionButton.MoveOverride = HandleButtonMove;
                }
                if (previousPageButton != null)
                {
                    previousPageButton.onClick.AddListener(PreviousPage);
                    previousPageButton.MoveOverride = HandleButtonMove;
                }
                if (nextPageButton != null)
                {
                    nextPageButton.onClick.AddListener(NextPage);
                    nextPageButton.MoveOverride = HandleButtonMove;
                }
                if (catalogSlots != null)
                {
                    for (int i = 0; i < catalogSlots.Length; i++)
                    {
                        if (catalogSlots[i] != null && catalogSlots[i].button != null)
                            catalogSlots[i].button.MoveOverride = HandleButtonMove;
                    }
                }
                wired = true;
            }

            Close(notifyCallback: false);
        }

        public void Open(GameSession gameSession, KingdomDefinition kingdomDefinition)
        {
            session = gameSession;
            kingdom = kingdomDefinition;
            RebuildEntries();

            selectedIndex = GreatBookProjectModel.ChooseInitialSelectionIndex(entries, session);
            currentPage = selectedIndex >= 0 ? selectedIndex / ItemsPerPage : 0;

            if (modalRoot != null)
                modalRoot.SetActive(true);
            gameObject.SetActive(true);

            waitForConfirmRelease = UIKeyboardNavigator.IsAnyConfirmKeyPressed();
            RenderBook();
            FocusCurrentCatalogSlot();
        }

        public void Close(bool notifyCallback = true)
        {
            bool wasOpen = IsOpen;
            if (modalRoot != null)
                modalRoot.SetActive(false);

            if (EventSystem.current != null)
            {
                var current = EventSystem.current.currentSelectedGameObject;
                if (current != null && current.transform.IsChildOf(transform))
                    EventSystem.current.SetSelectedGameObject(null);
            }

            if (wasOpen && notifyCallback)
                onClosed?.Invoke();
        }

        public void SelectProject(int index, bool focusSlot = false)
        {
            if (index < 0 || index >= entries.Count)
                return;

            bool alreadySelected = selectedIndex == index;
            selectedIndex = index;
            currentPage = index / ItemsPerPage;
            RenderBook();

            if (focusSlot)
                FocusCurrentCatalogSlot();
            else if (alreadySelected && IsPrimaryActionAvailable() && IsCurrentFocusOnSlot(index))
                FocusButton(primaryActionButton);
        }

        public void SelectProjectById(string projectId, bool focusSlot = false)
        {
            for (int i = 0; i < entries.Count; i++)
            {
                if (string.Equals(entries[i].ProjectId, projectId, StringComparison.Ordinal))
                {
                    SelectProject(i, focusSlot);
                    return;
                }
            }
        }

        public void PreviousPage()
        {
            if (currentPage <= 0)
                return;
            currentPage--;
            selectedIndex = Mathf.Clamp(currentPage * ItemsPerPage, 0, entries.Count - 1);
            RenderBook();
            FocusCurrentCatalogSlot();
        }

        public void NextPage()
        {
            if (currentPage + 1 >= TotalPages)
                return;
            currentPage++;
            selectedIndex = Mathf.Clamp(currentPage * ItemsPerPage, 0, entries.Count - 1);
            RenderBook();
            FocusCurrentCatalogSlot();
        }

        private void RebuildEntries()
        {
            string houseName = catalog != null ? catalog.InitialHouseDisplayName : "Primeira Casa";
            GreatBookProjectModel.BuildCatalog(session, kingdom, entries, houseName);
        }

        private void RenderBook()
        {
            int totalPages = TotalPages;
            currentPage = Mathf.Clamp(currentPage, 0, totalPages - 1);
            if (selectedIndex >= entries.Count)
                selectedIndex = entries.Count - 1;

            int pageStart = currentPage * ItemsPerPage;
            Sprite emptyOrb = catalog != null ? catalog.progressEmptySprite : null;
            Sprite filledOrb = catalog != null ? catalog.progressFilledSprite : null;

            // Left Page: populate visible page slots cleanly
            for (int slot = 0; slot < catalogSlots.Length; slot++)
            {
                var view = catalogSlots[slot];
                if (view == null)
                    continue;
                int entryIndex = pageStart + slot;
                if (entryIndex >= 0 && entryIndex < entries.Count)
                {
                    var entry = entries[entryIndex];
                    ResolveIllustrations(entry, out var col, out var ink, out var sil);
                    view.Bind(entry, entryIndex, col, ink, sil, emptyOrb, filledOrb, entryIndex == selectedIndex, HandleCatalogSlotClicked);
                }
                else
                {
                    view.Hide();
                }
            }

            // Pagination controls appear ONLY when total entries exceed one page (zero clutter for 6 projects).
            bool showPagination = totalPages > 1;
            if (previousPageButton != null)
            {
                previousPageButton.gameObject.SetActive(showPagination);
                previousPageButton.interactable = showPagination && currentPage > 0;
            }
            if (nextPageButton != null)
            {
                nextPageButton.gameObject.SetActive(showPagination);
                nextPageButton.interactable = showPagination && currentPage + 1 < totalPages;
            }

            RenderRightPage();
        }

        private void RenderRightPage()
        {
            if (!HasSelectedEntry)
            {
                if (projectTitleLabel != null) projectTitleLabel.text = string.Empty;
                if (progressRowRoot != null) progressRowRoot.SetActive(false);
                if (dependencyStripRoot != null) dependencyStripRoot.SetActive(false);
                if (primaryActionButton != null) primaryActionButton.gameObject.SetActive(false);
                return;
            }

            var entry = entries[selectedIndex];
            ResolveIllustrations(entry, out var col, out var ink, out var sil);

            if (projectTitleLabel != null)
                projectTitleLabel.text = entry.DisplayName;

            GreatBookCatalogItemView.ApplyIllustrationLayers(
                entry.Status,
                entry.CompletedUnits,
                entry.ProgressNormalized,
                col,
                ink,
                sil,
                detailSilhouetteImage,
                detailInkImage,
                detailColorImage);

            if (detailCheckmarkBadge != null)
                detailCheckmarkBadge.gameObject.SetActive(entry.Status == GreatBookProjectStatus.Completed);

            if (detailPadlockBadge != null)
                detailPadlockBadge.gameObject.SetActive(entry.Status == GreatBookProjectStatus.Locked);

            // Visual progress orbs for IN_PROGRESS
            bool showProgress = entry.Status == GreatBookProjectStatus.InProgress && entry.RequiredUnits > 0;
            if (progressRowRoot != null)
                progressRowRoot.SetActive(showProgress);
            if (showProgress && progressOrbs != null)
            {
                Sprite emptyOrb = catalog != null ? catalog.progressEmptySprite : null;
                Sprite filledOrb = catalog != null ? catalog.progressFilledSprite : null;
                for (int i = 0; i < progressOrbs.Length; i++)
                {
                    var orb = progressOrbs[i];
                    if (orb == null)
                        continue;
                    bool used = i < entry.RequiredUnits;
                    orb.gameObject.SetActive(used);
                    if (!used)
                        continue;
                    orb.sprite = i < entry.CompletedUnits ? filledOrb : emptyOrb;
                    orb.color = Color.white;
                }
            }

            // Visual prerequisites for LOCKED (reflecting actual prerequisite state: silhouette/ink/color!)
            bool showDependency = entry.Status == GreatBookProjectStatus.Locked && entry.PrerequisiteBuilding != null;
            if (dependencyStripRoot != null)
                dependencyStripRoot.SetActive(showDependency);
            if (showDependency)
            {
                ResolveBuildingIllustrations(entry.PrerequisiteBuilding, out var pCol, out var pInk, out var pSil);
                int prereqPieces = session != null && entry.PrerequisiteBuildingIndex >= 0
                    ? session.Pieces(entry.PrerequisiteBuildingIndex)
                    : 0;
                float prereqNorm = entry.PrerequisiteBuilding.requiredPieces > 0
                    ? (float)prereqPieces / entry.PrerequisiteBuilding.requiredPieces
                    : 0f;

                GreatBookCatalogItemView.ApplyIllustrationLayers(
                    entry.PrerequisiteStatus,
                    prereqPieces,
                    prereqNorm,
                    pCol,
                    pInk,
                    pSil,
                    prereqSilhouetteImage,
                    prereqInkImage,
                    prereqColorImage);

                if (prereqCheckBadge != null)
                    prereqCheckBadge.gameObject.SetActive(entry.PrerequisiteStatus == GreatBookProjectStatus.Completed);
                if (prereqPadlockBadge != null)
                    prereqPadlockBadge.gameObject.SetActive(entry.PrerequisiteStatus == GreatBookProjectStatus.Locked);

                if (dependencyArrowImage != null)
                    dependencyArrowImage.enabled = true;

                if (targetDepSilhouetteImage != null)
                {
                    targetDepSilhouetteImage.sprite = sil != null ? sil : col;
                    targetDepSilhouetteImage.color = Color.black;
                    targetDepSilhouetteImage.preserveAspect = true;
                    targetDepSilhouetteImage.enabled = targetDepSilhouetteImage.sprite != null;
                }
            }

            // Contextual primary action button (only shown when a legitimate action is available)
            bool showAction = IsPrimaryActionAvailable();
            if (primaryActionButton != null)
            {
                primaryActionButton.gameObject.SetActive(showAction);
                primaryActionButton.interactable = showAction;
            }
            if (showAction && primaryActionIcon != null && catalog != null)
            {
                if (entry.CanResume)
                    primaryActionIcon.sprite = catalog.resumeIconSprite != null ? catalog.resumeIconSprite : catalog.checkmarkSprite;
                else if (entry.CanOpenObservatory)
                    primaryActionIcon.sprite = catalog.observatoryIconSprite != null ? catalog.observatoryIconSprite : catalog.checkmarkSprite;
                else
                    primaryActionIcon.sprite = catalog.checkmarkSprite;
                primaryActionIcon.preserveAspect = true;
                primaryActionIcon.color = Color.white;
            }
        }

        private bool IsPrimaryActionAvailable()
        {
            if (!HasSelectedEntry)
                return false;
            var entry = entries[selectedIndex];
            return entry.CanStart || entry.CanResume || entry.CanOpenObservatory;
        }

        private void ResolveIllustrations(GreatBookProjectEntry entry, out Sprite color, out Sprite ink, out Sprite silhouette)
        {
            if (entry.IsInitialHouse)
            {
                if (catalog != null)
                    catalog.TryGetInitialHouse(out color, out ink, out silhouette);
                else
                    color = ink = silhouette = null;
                return;
            }
            ResolveBuildingIllustrations(entry.Building, out color, out ink, out silhouette);
        }

        private void ResolveBuildingIllustrations(BuildingDefinition building, out Sprite color, out Sprite ink, out Sprite silhouette)
        {
            if (catalog != null)
                catalog.TryGetBuilding(building, out color, out ink, out silhouette);
            else
                color = ink = silhouette = null;
        }

        private void HandleCatalogSlotClicked(int catalogIndex)
        {
            if (!IsOpen)
                return;
            bool wasAlreadySelected = selectedIndex == catalogIndex;
            SelectProject(catalogIndex, focusSlot: false);
            if (wasAlreadySelected && IsPrimaryActionAvailable())
                FocusButton(primaryActionButton);
        }

        private void HandlePrimaryActionClicked()
        {
            if (!IsOpen || !HasSelectedEntry)
                return;

            var entry = entries[selectedIndex];
            if (entry.CanStart)
                onRequestStartBuilding?.Invoke(entry.BuildingIndex);
            else if (entry.CanResume)
                onRequestResumeBuilding?.Invoke();
            else if (entry.CanOpenObservatory)
                onRequestOpenObservatory?.Invoke();
        }

        private void HandleCloseClicked()
        {
            Close(notifyCallback: true);
        }

        private void Update()
        {
            if (!IsOpen)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Close(notifyCallback: true);
                return;
            }

            if (waitForConfirmRelease)
            {
                if (!UIKeyboardNavigator.IsAnyConfirmKeyPressed())
                    waitForConfirmRelease = false;
                else
                    return;
            }

            UIKeyboardNavigator.ProcessFallbackInput(
                modalRoot != null ? modalRoot : gameObject,
                lastHandledMoveFrame,
                HandleFallbackMove,
                btn => btn != null && btn.IsActive() && btn.IsInteractable());
        }

        private bool HandleButtonMove(AccessibleButton source, MoveDirection direction)
        {
            lastHandledMoveFrame = Time.frameCount;
            return NavigateFrom(source, direction);
        }

        private void HandleFallbackMove(MoveDirection direction)
        {
            lastHandledMoveFrame = Time.frameCount;
            var currentObj = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            var source = currentObj != null ? currentObj.GetComponent<AccessibleButton>() : null;
            if (source == null || !source.transform.IsChildOf(transform))
            {
                FocusCurrentCatalogSlot();
                return;
            }
            NavigateFrom(source, direction);
        }

        private bool NavigateFrom(AccessibleButton source, MoveDirection direction)
        {
            if (source == closeButton)
            {
                if (direction == MoveDirection.Down && IsPrimaryActionAvailable())
                    return FocusButton(primaryActionButton);
                if (direction == MoveDirection.Left)
                    return FocusCurrentCatalogSlot();
                return true;
            }

            if (source == primaryActionButton)
            {
                if (direction == MoveDirection.Up)
                    return FocusButton(closeButton);
                if (direction == MoveDirection.Left)
                    return FocusCurrentCatalogSlot();
                return true;
            }

            if (source == previousPageButton || source == nextPageButton)
            {
                if (direction == MoveDirection.Up)
                    return FocusCurrentCatalogSlot();
                if (direction == MoveDirection.Left && previousPageButton != null && previousPageButton.IsInteractable())
                    return FocusButton(previousPageButton);
                if (direction == MoveDirection.Right)
                {
                    if (source == previousPageButton && nextPageButton != null && nextPageButton.IsInteractable())
                        return FocusButton(nextPageButton);
                    return FocusRightPageControl();
                }
                return true;
            }

            int slotIdx = FindCatalogSlotIndex(source);
            if (slotIdx < 0)
                return FocusCurrentCatalogSlot();

            int pageStart = currentPage * ItemsPerPage;
            int visibleOnPage = Mathf.Min(ItemsPerPage, entries.Count - pageStart);
            int row = slotIdx / GridColumns;
            int col = slotIdx % GridColumns;

            switch (direction)
            {
                case MoveDirection.Right:
                    if (col + 1 < GridColumns && slotIdx + 1 < visibleOnPage)
                    {
                        SelectProject(pageStart + slotIdx + 1, focusSlot: true);
                        return true;
                    }
                    return FocusRightPageControl();

                case MoveDirection.Left:
                    if (col > 0)
                    {
                        SelectProject(pageStart + slotIdx - 1, focusSlot: true);
                        return true;
                    }
                    if (currentPage > 0)
                    {
                        PreviousPage();
                        return true;
                    }
                    return true;

                case MoveDirection.Down:
                    if (slotIdx + GridColumns < visibleOnPage)
                    {
                        SelectProject(pageStart + slotIdx + GridColumns, focusSlot: true);
                        return true;
                    }
                    if (nextPageButton != null && nextPageButton.gameObject.activeInHierarchy && nextPageButton.IsInteractable())
                        return FocusButton(nextPageButton);
                    if (previousPageButton != null && previousPageButton.gameObject.activeInHierarchy && previousPageButton.IsInteractable())
                        return FocusButton(previousPageButton);
                    return true;

                case MoveDirection.Up:
                    if (row > 0)
                    {
                        SelectProject(pageStart + slotIdx - GridColumns, focusSlot: true);
                        return true;
                    }
                    return true;
            }

            return true;
        }

        private bool FocusRightPageControl()
        {
            if (IsPrimaryActionAvailable() && FocusButton(primaryActionButton))
                return true;
            return FocusButton(closeButton);
        }

        private bool FocusCurrentCatalogSlot()
        {
            if (selectedIndex < 0 || selectedIndex >= entries.Count)
                return FocusButton(closeButton);

            int slot = selectedIndex - currentPage * ItemsPerPage;
            if (slot >= 0 && slot < catalogSlots.Length && catalogSlots[slot] != null && catalogSlots[slot].button != null)
                return FocusButton(catalogSlots[slot].button);

            return FocusButton(closeButton);
        }

        private bool IsCurrentFocusOnSlot(int catalogIndex)
        {
            if (EventSystem.current == null)
                return false;
            var sel = EventSystem.current.currentSelectedGameObject;
            if (sel == null)
                return false;
            int slot = catalogIndex - currentPage * ItemsPerPage;
            return slot >= 0 && slot < catalogSlots.Length && catalogSlots[slot] != null &&
                catalogSlots[slot].button != null && sel == catalogSlots[slot].button.gameObject;
        }

        private int FindCatalogSlotIndex(AccessibleButton btn)
        {
            if (btn == null || catalogSlots == null)
                return -1;
            for (int i = 0; i < catalogSlots.Length; i++)
                if (catalogSlots[i] != null && catalogSlots[i].button == btn)
                    return i;
            return -1;
        }

        private static bool FocusButton(AccessibleButton btn)
        {
            if (btn == null || !btn.gameObject.activeInHierarchy || !btn.IsInteractable())
                return false;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(btn.gameObject);
            return true;
        }
    }
}
