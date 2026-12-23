using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class MenuView : MonoBehaviour, IMoveHandler
    {
        public Button startButton;
        public Button settingsButton;
        public Button quitButton;
        [SerializeField] Button ciatecLink;
        [SerializeField] Texture2D arrowCursor;
        [SerializeField] Texture2D handCursor;

        readonly List<RaycastResult> pointerHits = new();
        readonly List<Button> availableButtons = new(4);
        PointerEventData pointer;
        EventSystem pointerEvents;
        VillageWorld scenery;
        Texture2D appliedCursor;
        Button lastSelectedAvailable;
        int lastHandledMoveFrame = -10;
        MoveDirection lastHandledMoveDir = MoveDirection.None;
        bool waitForConfirmRelease;

        public Action OnQuitRequested;
        public bool InputBlocked { get; set; }
        public Button CiatecLink => ciatecLink;
        public bool IsAcceptingConfirmInput => !waitForConfirmRelease && !InputBlocked;

        public Texture2D ArrowCursor => arrowCursor;
        public Texture2D HandCursor => handCursor;
        public Texture2D AppliedCursor => appliedCursor;

        void Awake()
        {
            if (quitButton != null)
                quitButton.onClick.AddListener(HandleQuitClicked);
            if (ciatecLink != null)
                ciatecLink.onClick.AddListener(HandleOpenCiatecClicked);

            ConfigureMenuButtons();
        }

        void ConfigureMenuButtons()
        {
            // Explicitly disable unfinished menu buttons (Continuar, Configurações, Créditos) so they
            // can never steal keyboard focus or be activated, while preserving their existing artwork.
            var allButtons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < allButtons.Length; i++)
            {
                var btn = allButtons[i];
                if (btn == null)
                    continue;
                bool implemented = btn == startButton || btn == settingsButton || btn == quitButton || btn == ciatecLink;
                if (!implemented)
                {
                    btn.interactable = false;
                    btn.navigation = new Navigation { mode = Navigation.Mode.None };
                }
                else if (btn is AccessibleButton acc)
                {
                    acc.MoveOverride = MoveFromButton;
                }
            }
        }

        void OnEnable()
        {
            ConfigureMenuButtons();
            waitForConfirmRelease = UIKeyboardNavigator.IsAnyConfirmKeyPressed();
            UpdateCursor(arrowCursor);
            SelectDefaultAction(forceReselect: true);
        }

        public void SelectDefaultAction(bool forceReselect = false)
        {
            var events = EventSystem.current;
            if (events == null || !gameObject.activeInHierarchy)
                return;

            events.sendNavigationEvents = true;
            RefreshAvailableButtons();
            if (availableButtons.Count == 0)
                return;

            var target = availableButtons[0];
            if (forceReselect && events.currentSelectedGameObject == target.gameObject)
                events.SetSelectedGameObject(null);
            target.Select();
            lastSelectedAvailable = target;
        }

        public IReadOnlyList<Button> GetAvailableButtons()
        {
            RefreshAvailableButtons();
            return availableButtons;
        }

        public void FocusAction(Button target)
        {
            waitForConfirmRelease = UIKeyboardNavigator.IsAnyConfirmKeyPressed();
            var events = EventSystem.current;
            if (events == null || !gameObject.activeInHierarchy)
                return;
            events.sendNavigationEvents = true;
            RefreshAvailableButtons();
            if (target != null && IsAvailableAction(target))
            {
                if (events.currentSelectedGameObject == target.gameObject)
                    events.SetSelectedGameObject(null);
                target.Select();
                lastSelectedAvailable = target;
                return;
            }
            SelectDefaultAction(forceReselect: true);
        }

        void RefreshAvailableButtons()
        {
            availableButtons.Clear();
            TryAddAvailable(startButton);
            TryAddAvailable(settingsButton);
            TryAddAvailable(quitButton);
            TryAddAvailable(ciatecLink);
        }

        void TryAddAvailable(Button btn)
        {
            if (btn != null && btn.IsActive() && btn.IsInteractable())
                availableButtons.Add(btn);
        }

        bool IsAvailableAction(Button btn)
        {
            if (btn == null || !btn.IsActive() || !btn.IsInteractable())
                return false;
            return btn == startButton || btn == settingsButton || btn == quitButton || btn == ciatecLink;
        }

        internal Func<bool> ReadFocused { get; set; } = () => Application.isFocused;

        void LateUpdate()
        {
            var events = EventSystem.current;
            if (!ReadFocused() || events == null)
            {
                UpdateCursor(null);
                return;
            }

            if (waitForConfirmRelease && !UIKeyboardNavigator.IsAnyConfirmKeyPressed())
                waitForConfirmRelease = false;

            // Mouse cursor feedback (independent of keyboard navigation — never block keyboard when mouse is absent).
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (pointerEvents != events)
                {
                    pointerEvents = events;
                    pointer = new PointerEventData(events);
                }
                pointer.position = mouse.position.ReadValue();
                events.RaycastAll(pointer, pointerHits);
                var hovered = pointerHits.Count > 0
                    ? pointerHits[0].gameObject.GetComponentInParent<Button>()
                    : null;
                pointerHits.Clear();

                bool actionable = InputBlocked
                    ? (hovered != null && hovered.IsActive() && hovered.IsInteractable())
                    : IsAvailableAction(hovered);
                UpdateCursor(actionable && handCursor != null ? handCursor : arrowCursor);
            }

            if (InputBlocked)
                return;

            // Keyboard accessibility for all genuinely available menu actions.
            RefreshAvailableButtons();
            if (availableButtons.Count == 0)
                return;

            if (!events.sendNavigationEvents)
                events.sendNavigationEvents = true;

            // Recover focus cleanly after background clicks or if an unavailable/stale object held selection.
            var selectedObj = events.currentSelectedGameObject;
            var selectedButton = selectedObj != null ? selectedObj.GetComponent<Button>() : null;
            if (selectedButton == null || !IsAvailableAction(selectedButton))
            {
                var restore = IsAvailableAction(lastSelectedAvailable) ? lastSelectedAvailable : availableButtons[0];
                restore.Select();
                lastSelectedAvailable = restore;
            }
            else
            {
                lastSelectedAvailable = selectedButton;
            }

            UIKeyboardNavigator.ProcessFallbackInput(
                gameObject,
                lastHandledMoveFrame,
                dir => HandleKeyboardMove(dir),
                btn => !waitForConfirmRelease && IsAvailableAction(btn));
        }

        public void OnMove(AxisEventData eventData)
        {
            if (HandleKeyboardMove(eventData.moveDir))
                eventData.Use();
        }

        bool MoveFromButton(AccessibleButton source, MoveDirection direction)
        {
            return HandleKeyboardMove(direction);
        }

        bool HandleKeyboardMove(MoveDirection direction)
        {
            if (InputBlocked || direction == MoveDirection.None)
                return false;
            if (direction == lastHandledMoveDir && (Time.frameCount - lastHandledMoveFrame) <= 1)
                return true;

            RefreshAvailableButtons();
            if (availableButtons.Count == 0)
                return false;

            var events = EventSystem.current;
            var currentObj = events != null ? events.currentSelectedGameObject : null;
            int currentIndex = -1;
            for (int i = 0; i < availableButtons.Count; i++)
            {
                if (availableButtons[i].gameObject == currentObj)
                {
                    currentIndex = i;
                    break;
                }
            }

            int nextIndex;
            if (currentIndex < 0)
            {
                nextIndex = 0;
            }
            else if (direction == MoveDirection.Down)
            {
                nextIndex = (currentIndex + 1) % availableButtons.Count;
            }
            else if (direction == MoveDirection.Up)
            {
                nextIndex = (currentIndex - 1 + availableButtons.Count) % availableButtons.Count;
            }
            else
            {
                return false;
            }

            lastHandledMoveFrame = Time.frameCount;
            lastHandledMoveDir = direction;
            var target = availableButtons[nextIndex];
            target.Select();
            lastSelectedAvailable = target;
            return true;
        }

        void UpdateCursor(Texture2D cursor)
        {
            appliedCursor = cursor;
            if (cursor == null)
            {
                VillageCursorController.ReleaseOwnedCursor(this);
                return;
            }

            var hotspot = cursor == handCursor ? new Vector2(11, 2) : new Vector2(3, 2);
            VillageCursorController.ApplyOwnedCursor(this, cursor, hotspot);
        }

        public void ShowScenery(VillageWorld source)
        {
            scenery = source;
            scenery.ShowBackdrop();
        }

        void OnDisable()
        {
            UpdateCursor(null);
            pointer = null;
            pointerEvents = null;
            if (scenery != null)
                scenery.HideBackdrop();
            scenery = null;
        }

        void HandleOpenCiatecClicked()
        {
            if (waitForConfirmRelease || InputBlocked)
                return;
            OpenCiatec();
        }

        void HandleQuitClicked()
        {
            if (waitForConfirmRelease || InputBlocked)
                return;
            if (OnQuitRequested != null)
            {
                OnQuitRequested.Invoke();
                return;
            }
            Quit();
        }

        public static void ExecuteApplicationQuit() => Quit();

        static void OpenCiatec() => Application.OpenURL("https://github.com/ciatec-org/");

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
