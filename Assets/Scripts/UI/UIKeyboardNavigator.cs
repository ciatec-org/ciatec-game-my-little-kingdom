using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Reliable New Input System keyboard navigation and confirmation helper for UI views.
    /// Ensures physical keyboard arrow keys, WASD, Enter, NumpadEnter and Space work identically
    /// in Editor and Standalone Windows Player even after mouse clicks, without double-firing
    /// events already processed by InputSystemUIInputModule.
    /// </summary>
    public static class UIKeyboardNavigator
    {
        public static bool IsAnyConfirmKeyPressed()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return false;
            return kb.enterKey.isPressed || kb.numpadEnterKey.isPressed || kb.spaceKey.isPressed;
        }

        public static bool WasAnyConfirmKeyPressedThisFrame()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return false;
            return kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
        }

        public static MoveDirection ReadMovePressedThisFrame()
        {
            var kb = Keyboard.current;
            if (kb == null)
                return MoveDirection.None;

            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame)
                return MoveDirection.Left;
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame)
                return MoveDirection.Right;
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
                return MoveDirection.Up;
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
                return MoveDirection.Down;

            return MoveDirection.None;
        }

        /// <summary>
        /// Ensures UI navigation events are enabled on EventSystem and dispatches any physical
        /// keyboard move or Enter/Space submit not already handled by InputSystemUIInputModule this frame.
        /// </summary>
        public static void ProcessFallbackInput(
            GameObject viewRoot,
            int lastHandledMoveFrame,
            Action<MoveDirection> handleMove,
            Func<Button, bool> isAllowedSubmitButton = null)
        {
            var events = EventSystem.current;
            if (events == null || viewRoot == null || !viewRoot.activeInHierarchy)
                return;

            if (!events.sendNavigationEvents)
                events.sendNavigationEvents = true;

            // Check if a move key was pressed this frame and not yet handled by IMoveHandler / AccessibleButton.OnMove.
            var selected = events.currentSelectedGameObject;
            var selectedBtn = selected != null ? selected.GetComponent<AccessibleButton>() : null;
            bool moveAlreadyHandled = (Time.frameCount - lastHandledMoveFrame) <= 1 ||
                (selectedBtn != null && (Time.frameCount - selectedBtn.LastMoveFrame) <= 1);

            if (!moveAlreadyHandled)
            {
                MoveDirection dir = ReadMovePressedThisFrame();
                if (dir != MoveDirection.None)
                    handleMove?.Invoke(dir);
            }

            // Handle Enter, NumpadEnter and Space confirmation cleanly with double-submit & same-frame guards.
            if (WasAnyConfirmKeyPressedThisFrame())
            {
                selected = events.currentSelectedGameObject;
                if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(viewRoot.transform))
                    return;

                var btn = selected.GetComponent<Button>();
                if (btn == null || !btn.IsActive() || !btn.IsInteractable())
                    return;
                if (isAllowedSubmitButton != null && !isAllowedSubmitButton(btn))
                    return;

                if (btn is AccessibleButton acc)
                    acc.TryKeyboardSubmit();
                else
                    btn.onClick.Invoke();
            }
        }
    }
}
