using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class VillageCameraDrag : MonoBehaviour
    {
        public Camera mapCamera;
        public Rect bounds = new Rect(-21.875f, -13.541667f, 43.75f, 27.083334f);
        public float MinimumSize { get; set; } = 3.6f;
        public bool Locked { get; set; }
        public bool InputBlocked { get; set; }
        public bool DraggedThisGesture { get; private set; }

        public float MaximumSize => mapCamera != null
            ? Mathf.Min(bounds.height * .5f, bounds.width * .5f / Mathf.Max(0.01f, mapCamera.aspect))
            : MinimumSize;
        public bool CanZoomIn => mapCamera != null && mapCamera.orthographicSize > Mathf.Min(MinimumSize, MaximumSize) + 0.05f;
        public bool CanZoomOut => mapCamera != null && mapCamera.orthographicSize < MaximumSize - 0.05f;
        bool EffectiveLocked => Locked || InputBlocked;

        bool dragging;
        Vector2 previous, start;
        EventSystem navigationOwner;
        bool savedNavigationEvents;

        void OnEnable()
        {
            UpdateNavigationSuppression();
        }

        void Update()
        {
            UpdateNavigationSuppression();
            if (!EffectiveLocked)
                HandleZoom();

            Vector2 point;
            bool pressed, held;
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                point = touch.primaryTouch.position.ReadValue();
                pressed = touch.primaryTouch.press.wasPressedThisFrame;
                held = true;
            }
            else if (Mouse.current != null)
            {
                point = Mouse.current.position.ReadValue();
                pressed = Mouse.current.leftButton.wasPressedThisFrame;
                held = Mouse.current.leftButton.isPressed;
            }
            else
                return;
            if (pressed)
            {
                DraggedThisGesture = false;
                dragging = !EffectiveLocked && !OverlayAt(point);
                previous = start = point;
            }

            if (!held || EffectiveLocked)
            {
                dragging = false;
                return;
            }

            if (!dragging)
                return;
            if ((point - start).sqrMagnitude > 64)
                DraggedThisGesture = true;
            if (DraggedThisGesture)
            {
                Vector3 delta = mapCamera.ScreenToWorldPoint(new Vector3(previous.x, previous.y, -mapCamera.transform.position.z)) - mapCamera.ScreenToWorldPoint(new Vector3(point.x, point.y, -mapCamera.transform.position.z));
                Focus((Vector2)transform.position + (Vector2)delta);
            }

            previous = point;
        }

        void HandleZoom()
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            float size = mapCamera.orthographicSize;
            float target = size;
            Vector2 center = transform.position;
            if (keyboard != null && !IsTextInputFocused())
            {
                bool closer = keyboard.equalsKey.isPressed || keyboard.numpadPlusKey.isPressed;
                bool farther = keyboard.minusKey.isPressed || keyboard.numpadMinusKey.isPressed;
                target *= Mathf.Exp(((farther ? 1 : 0) - (closer ? 1 : 0)) * Time.unscaledDeltaTime);

                int horizontal = ((keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) ? 1 : 0)
                    - ((keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) ? 1 : 0);
                int vertical = ((keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) ? 1 : 0)
                    - ((keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) ? 1 : 0);
                Vector2 direction = new(horizontal, vertical);
                center += direction.normalized * (size * Time.unscaledDeltaTime);
            }

            if (mouse != null)
            {
                float ticks = mouse.scroll.ReadValue().y;
                if (ticks != 0 && !OverlayAt(mouse.position.ReadValue()) && mapCamera.pixelHeight > 0)
                {
                    float notches = Mathf.Abs(ticks) > 4f ? ticks / 120f : ticks;
                    target = ClampSize(target * Mathf.Pow(.84f, notches));
                    center += (mouse.position.ReadValue() - mapCamera.pixelRect.center) *
                        (2f * (size - target) / mapCamera.pixelHeight);
                }
            }

            SetView(center, target);
        }

        float ClampSize(float size)
        {
            float maximum = Mathf.Min(bounds.height * .5f, bounds.width * .5f / mapCamera.aspect);
            return Mathf.Clamp(size, Mathf.Min(MinimumSize, maximum), maximum);
        }

        public void ZoomByStep(float notches)
        {
            if (EffectiveLocked || mapCamera == null || Mathf.Approximately(notches, 0f))
                return;
            float target = ClampSize(mapCamera.orthographicSize * Mathf.Pow(.84f, notches));
            SetView(transform.position, target);
        }

        public void SetView(Vector2 center, float size)
        {
            mapCamera.orthographicSize = ClampSize(size);
            Focus(center);
        }

        bool OverlayAt(Vector2 point)
        {
            if (EventSystem.current == null)
                return false;
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
            foreach (var hit in hits)
            {
                var canvas = hit.gameObject.GetComponentInParent<Canvas>();
                if (canvas != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                    return true;
            }

            return false;
        }

        public void Focus(Vector2 position)
        {
            float h = mapCamera.orthographicSize, w = h * mapCamera.aspect;
            position.x = bounds.width <= w * 2 ? bounds.center.x : Mathf.Clamp(position.x, bounds.xMin + w, bounds.xMax - w);
            position.y = bounds.height <= h * 2 ? bounds.center.y : Mathf.Clamp(position.y, bounds.yMin + h, bounds.yMax - h);
            transform.position = new Vector3(position.x, position.y, -10);
        }

        static bool IsTextInputFocused()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null && selected.GetComponent<InputField>() != null;
        }

        void UpdateNavigationSuppression()
        {
            var events = EventSystem.current;
            bool shouldSuppress = enabled && gameObject.activeInHierarchy && !EffectiveLocked && !IsTextInputFocused();
            if (!shouldSuppress || events == null)
            {
                RestoreNavigationEvents();
                return;
            }

            if (navigationOwner != events)
            {
                RestoreNavigationEvents();
                navigationOwner = events;
                savedNavigationEvents = events.sendNavigationEvents;
            }

            if (navigationOwner.sendNavigationEvents)
                navigationOwner.sendNavigationEvents = false;
        }

        void RestoreNavigationEvents()
        {
            if (navigationOwner != null)
            {
                navigationOwner.sendNavigationEvents = savedNavigationEvents;
                navigationOwner = null;
            }
        }

        void OnDisable()
        {
            dragging = false;
            RestoreNavigationEvents();
        }

        void OnDestroy()
        {
            RestoreNavigationEvents();
        }
    }
}
