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

        private static Object activeCursorOwner;
        private static Texture2D currentCursorTexture;

        public static Object ActiveCursorOwner => activeCursorOwner;
        public static Texture2D CurrentCursorTexture => currentCursorTexture;

        public Texture2D ArrowCursor => arrowCursor;
        public Texture2D HandCursor => handCursor;
        public bool ShowingHandCursor => appliedCursor != null && appliedCursor == handCursor;

        public static void ApplyOwnedCursor(Object owner, Texture2D cursor, Vector2 hotspot)
        {
            if (owner == null)
                return;
            if (activeCursorOwner == owner && currentCursorTexture == cursor)
                return;
            activeCursorOwner = owner;
            currentCursorTexture = cursor;
            Cursor.SetCursor(cursor, cursor != null ? hotspot : Vector2.zero, CursorMode.Auto);
        }

        public static void ReleaseOwnedCursor(Object owner)
        {
            if (activeCursorOwner != owner)
                return;
            activeCursorOwner = null;
            currentCursorTexture = null;
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }

        private void OnEnable() => UpdateCursor(arrowCursor);

        internal System.Func<bool> ReadFocused { get; set; } = () => Application.isFocused;

        private void LateUpdate()
        {
            var events = EventSystem.current;
            var mouse = Mouse.current;
            if (!ReadFocused() || events == null || mouse == null)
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
            appliedCursor = cursor;
            if (cursor == null)
            {
                ReleaseOwnedCursor(this);
                return;
            }

            Vector2 hotspot = cursor == handCursor ? new Vector2(11, 2) : new Vector2(3, 2);
            ApplyOwnedCursor(this, cursor, hotspot);
        }

        private void OnDisable()
        {
            UpdateCursor(null);
            pointer = null;
            pointerEvents = null;
        }
    }
}
