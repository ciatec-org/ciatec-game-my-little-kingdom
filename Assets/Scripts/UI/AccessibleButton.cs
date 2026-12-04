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

        internal Func<AccessibleButton, MoveDirection, bool> MoveOverride { get; set; }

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
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            bool selected = state == SelectionState.Selected;
            if (keyboardFocus != null)
                keyboardFocus.enabled = selected;
            if (focus != null)
                focus.enabled = selected;
        }

        protected override void OnDisable()
        {
            CancelPointerPress();
            if (keyboardFocus != null)
                keyboardFocus.enabled = false;
            if (focus != null)
                focus.enabled = false;
            base.OnDisable();
        }

        public override void OnSelect(BaseEventData eventData)
        {
            selectedFrame = Time.frameCount;
            base.OnSelect(eventData);
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            // The Input System submits on a press. A press from the frame that assigned
            // focus must not carry over to a newly shown or newly selected button.
            if (selectedFrame != Time.frameCount)
                base.OnSubmit(eventData);
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (!IsActive() || !IsInteractable())
                return;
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
