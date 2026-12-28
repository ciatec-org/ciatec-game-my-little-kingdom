using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Unified medieval parchment confirmation dialog for potentially destructive actions
    /// (Restart kingdom, Return to main menu during session, Exit application).
    /// Always places red X cancellation on the left, green checkmark confirmation on the right,
    /// and initializes safe keyboard focus strictly on Cancel.
    /// </summary>
    public sealed class ActionConfirmationDialog : MonoBehaviour
    {
        public GameObject modalRoot;
        public Text titleLabel;
        public Image actionIcon;
        public AccessibleButton cancelButton;
        public AccessibleButton confirmButton;

        private Action onConfirm;
        private Action onCancel;
        private bool wired;
        private bool waitForConfirmRelease;
        private int lastHandledMoveFrame = -1;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;
        public string DisplayedTitle => titleLabel != null ? titleLabel.text : string.Empty;

        public void Initialize()
        {
            if (!wired)
            {
                if (cancelButton != null)
                {
                    cancelButton.onClick.AddListener(HandleCancel);
                    cancelButton.MoveOverride = HandleButtonMove;
                }
                if (confirmButton != null)
                {
                    confirmButton.onClick.AddListener(HandleConfirm);
                    confirmButton.MoveOverride = HandleButtonMove;
                }
                wired = true;
            }
            Hide(notifyCancel: false);
        }

        public void Show(string title, Sprite icon, Action confirmAction, Action cancelAction = null)
        {
            Initialize();
            onConfirm = confirmAction;
            onCancel = cancelAction;

            if (titleLabel != null)
                titleLabel.text = title ?? string.Empty;

            if (actionIcon != null)
            {
                actionIcon.sprite = icon;
                actionIcon.preserveAspect = true;
                actionIcon.enabled = icon != null;
            }

            if (modalRoot != null)
                modalRoot.SetActive(true);
            gameObject.SetActive(true);

            // Prevent held Enter/Space from opening action from immediately confirming an irreversible action.
            waitForConfirmRelease = UIKeyboardNavigator.IsAnyConfirmKeyPressed();
            FocusSafeCancel();
        }

        public void Hide(bool notifyCancel = false)
        {
            bool wasOpen = IsOpen;
            var cancelCb = onCancel;
            onConfirm = null;
            onCancel = null;

            if (modalRoot != null)
                modalRoot.SetActive(false);

            if (EventSystem.current != null)
            {
                var selected = EventSystem.current.currentSelectedGameObject;
                if (selected != null && selected.transform.IsChildOf(transform))
                    EventSystem.current.SetSelectedGameObject(null);
            }

            if (wasOpen && notifyCancel)
                cancelCb?.Invoke();
        }

        private void FocusSafeCancel()
        {
            if (EventSystem.current == null)
                return;
            EventSystem.current.sendNavigationEvents = true;
            if (cancelButton != null && cancelButton.gameObject.activeInHierarchy && cancelButton.IsInteractable())
                EventSystem.current.SetSelectedGameObject(cancelButton.gameObject);
        }

        private void Update()
        {
            if (!IsOpen)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                HandleCancel();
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
                btn => !waitForConfirmRelease && btn != null && btn.IsActive() && btn.IsInteractable());
        }

        private bool HandleButtonMove(AccessibleButton source, MoveDirection direction)
        {
            lastHandledMoveFrame = Time.frameCount;
            if (direction == MoveDirection.Right && source == cancelButton && confirmButton != null && confirmButton.IsInteractable())
            {
                EventSystem.current?.SetSelectedGameObject(confirmButton.gameObject);
                return true;
            }
            if (direction == MoveDirection.Left && source == confirmButton && cancelButton != null && cancelButton.IsInteractable())
            {
                EventSystem.current?.SetSelectedGameObject(cancelButton.gameObject);
                return true;
            }
            return true;
        }

        private void HandleFallbackMove(MoveDirection direction)
        {
            lastHandledMoveFrame = Time.frameCount;
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == cancelButton?.gameObject)
                HandleButtonMove(cancelButton, direction);
            else if (selected == confirmButton?.gameObject)
                HandleButtonMove(confirmButton, direction);
            else
                FocusSafeCancel();
        }

        private void HandleCancel()
        {
            if (waitForConfirmRelease && UIKeyboardNavigator.IsAnyConfirmKeyPressed())
                return;
            Hide(notifyCancel: true);
        }

        private void HandleConfirm()
        {
            if (waitForConfirmRelease && UIKeyboardNavigator.IsAnyConfirmKeyPressed())
                return;
            var confirmCb = onConfirm;
            Hide(notifyCancel: false);
            confirmCb?.Invoke();
        }
    }
}
