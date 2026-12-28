using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class AccessibleButton : Button
    {
        [SerializeField] Image keyboardFocus;

        Outline focus;
        bool pointerPressStarted;
        int selectedFrame = -1;
        int lastSubmittedFrame = -1;
        int lastMoveFrame = -1;

        internal Func<AccessibleButton, MoveDirection, bool> MoveOverride { get; set; }
        public bool IsKeyboardFocused { get; private set; }
        internal int LastMoveFrame => lastMoveFrame;
        internal int LastSubmittedFrame => lastSubmittedFrame;

        protected override void OnEnable()
        {
            if (Application.IsPlaying(gameObject) && keyboardFocus == null && focus == null)
            {
                focus = gameObject.AddComponent<Outline>();
                focus.effectColor = new Color32(255, 224, 151, 255);
                focus.effectDistance = new Vector2(5, 5);
                focus.useGraphicAlpha = false;
                focus.enabled = false;
            }

            base.OnEnable();
            RefreshFocusVisual(false);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            bool selected = state == SelectionState.Selected || IsSelectedByEventSystem();
            RefreshFocusVisual(selected);
        }

        void LateUpdate()
        {
            if (!Application.IsPlaying(gameObject))
                return;
            bool selected = IsSelectedByEventSystem();
            if (selected != IsKeyboardFocused)
                RefreshFocusVisual(selected);
        }

        bool IsSelectedByEventSystem()
        {
            var events = EventSystem.current;
            return events != null && events.currentSelectedGameObject == gameObject && IsActive() && IsInteractable();
        }

        void RefreshFocusVisual(bool visible)
        {
            IsKeyboardFocused = visible && IsActive() && IsInteractable();
            if (keyboardFocus != null)
                keyboardFocus.enabled = IsKeyboardFocused;
            if (focus != null)
                focus.enabled = IsKeyboardFocused;
        }

        protected override void OnDisable()
        {
            CancelPointerPress();
            RefreshFocusVisual(false);
            base.OnDisable();
        }

        public override void OnSelect(BaseEventData eventData)
        {
            selectedFrame = Time.frameCount;
            base.OnSelect(eventData);
            RefreshFocusVisual(IsActive() && IsInteractable());
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            base.OnDeselect(eventData);
            RefreshFocusVisual(false);
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            // The Input System submits on press. A press from the frame that assigned
            // focus or already submitted this frame must not carry over.
            if (!IsActive() || !IsInteractable())
                return;
            if (selectedFrame == Time.frameCount || lastSubmittedFrame == Time.frameCount)
                return;

            lastSubmittedFrame = Time.frameCount;
            base.OnSubmit(eventData);
        }

        internal bool TryKeyboardSubmit()
        {
            if (!IsActive() || !IsInteractable())
                return false;
            if (selectedFrame == Time.frameCount || lastSubmittedFrame == Time.frameCount)
                return false;

            lastSubmittedFrame = Time.frameCount;
            onClick.Invoke();
            return true;
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (!IsActive() || !IsInteractable())
                return;
            lastMoveFrame = Time.frameCount;
            if (MoveOverride?.Invoke(this, eventData.moveDir) == true)
                eventData.Use();
            else
                base.OnMove(eventData);
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                pointerPressStarted = IsActive() && IsInteractable();
            base.OnPointerDown(eventData);
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || !pointerPressStarted)
                return;

            CancelPointerPress();
            base.OnPointerClick(eventData);
        }

        internal void CancelPointerPress() => pointerPressStarted = false;
    }
}
