using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class MenuView : MonoBehaviour
    {
        public Button startButton;
        public Button quitButton;
        [SerializeField] Button ciatecLink;
        [SerializeField] Texture2D arrowCursor;
        [SerializeField] Texture2D handCursor;

        readonly List<RaycastResult> pointerHits = new();
        PointerEventData pointer;
        EventSystem pointerEvents;
        VillageWorld scenery;
        Texture2D appliedCursor;

        public Texture2D ArrowCursor => arrowCursor;
        public Texture2D HandCursor => handCursor;
        public Texture2D AppliedCursor => appliedCursor;

        void Awake()
        {
            if (quitButton != null)
                quitButton.onClick.AddListener(Quit);
            if (ciatecLink != null)
                ciatecLink.onClick.AddListener(OpenCiatec);
        }

        void OnEnable() => UpdateCursor(arrowCursor);

        void LateUpdate()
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
            events.RaycastAll(pointer, pointerHits);
            var hovered = pointerHits.Count > 0
                ? pointerHits[0].gameObject.GetComponentInParent<Button>()
                : null;
            pointerHits.Clear();

            // Only the implemented actions advertise a clickable cursor.
            bool actionable = hovered != null && hovered.IsInteractable() &&
                (hovered == startButton || hovered == quitButton || hovered == ciatecLink);
            UpdateCursor(actionable && handCursor != null ? handCursor : arrowCursor);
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
