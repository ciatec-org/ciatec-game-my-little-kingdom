using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Extends the approved golden pixel-art arrow and hand cursors to the playable village HUD and plot signs.
    /// </summary>
    public sealed class VillageCursorController : MonoBehaviour
    {
        [SerializeField] private Texture2D arrowCursor;
        [SerializeField] private Texture2D handCursor;

        private readonly List<RaycastResult> pointerHits = new();
        private PointerEventData pointer;
        private EventSystem pointerEvents;
        private Texture2D appliedCursor;

        public Texture2D ArrowCursor => arrowCursor;
        public Texture2D HandCursor => handCursor;
        public bool ShowingHandCursor => appliedCursor != null && appliedCursor == handCursor;

        private void OnEnable() => UpdateCursor(arrowCursor);

        private void LateUpdate()
        {
            var events = EventSystem.current;
            var mouse = Mouse.current;
            if (!Application.isFocused || events == null || mouse == null)
            {
                UpdateCursor(null);
                return;
            }

            if (pointerEvents != events)
            {
                pointerEvents = events;
                pointer = new PointerEventData(events);
            }

            pointer.position = mouse.position.ReadValue();
            pointerHits.Clear();
            events.RaycastAll(pointer, pointerHits);

            Button hovered = null;
            for (int i = 0; i < pointerHits.Count; i++)
            {
                var hit = pointerHits[i].gameObject;
                if (hit == null)
                    continue;
                hovered = hit.GetComponentInParent<Button>();
                break;
            }
            pointerHits.Clear();

            bool actionable = hovered != null && hovered.IsActive() && hovered.IsInteractable();
            UpdateCursor(actionable && handCursor != null ? handCursor : arrowCursor);
        }

        private void UpdateCursor(Texture2D cursor)
        {
            if (appliedCursor == cursor)
                return;
            appliedCursor = cursor;
            Vector2 hotspot = cursor != null && cursor == handCursor
                ? new Vector2(11, 2)
                : cursor != null ? new Vector2(3, 2) : Vector2.zero;
            Cursor.SetCursor(cursor, hotspot, CursorMode.Auto);
        }

        private void OnDisable()
        {
            UpdateCursor(null);
            pointer = null;
            pointerEvents = null;
        }
    }
}
