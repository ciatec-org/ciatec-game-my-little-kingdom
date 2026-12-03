using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class AccessibleButton : Button
    {
        Outline focus;
        bool pointerPressStarted;

        protected override void OnEnable()
        {
            if (Application.IsPlaying(gameObject) && focus == null)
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
            if (focus != null)
                focus.enabled = state == SelectionState.Selected;
        }

        protected override void OnDisable()
        {
            CancelPointerPress();
            if (focus != null)
                focus.enabled = false;
            base.OnDisable();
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
