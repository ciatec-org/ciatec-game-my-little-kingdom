using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace MeuPequenoReino.Gallery
{
    [DisallowMultipleComponent]
    public sealed class VillagePrototype : MonoBehaviour
    {
        [Serializable]
        public sealed class Patrol
        {
            public Transform actor;
            public SpriteRenderer picture;
            public SortingGroup depth;
            public Vector3[] route;
            public Sprite[] frames;
            public float speed;
            public float offset;
            public bool animal;

            private float[] ends;

            public void Initialize()
            {
                ends = new float[route.Length];
                for (int i = 1; i < route.Length; i++)
                    ends[i] = ends[i - 1] + Vector3.Distance(route[i - 1], route[i]);
            }

            public void Sample(double elapsed)
            {
                if (!actor.gameObject.activeInHierarchy)
                    return;

                float distance = (float)((elapsed * speed + offset) % ends[^1]);
                int index = Array.BinarySearch(ends, distance);
                int next = Mathf.Clamp(index < 0 ? ~index : index + 1, 1, ends.Length - 1);
                Vector3 from = route[next - 1];
                Vector3 to = route[next];
                float fraction = Mathf.InverseLerp(ends[next - 1], ends[next], distance);
                actor.position = Vector3.LerpUnclamped(from, to, fraction);
                depth.sortingOrder = GroundOrder(actor.position.y);
                picture.flipX = to.x < from.x;
                double gait = elapsed + offset;
                if (frames.Length > 1)
                    picture.sprite = frames[(int)(gait * 8) % frames.Length];
                else
                    picture.transform.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin((float)gait * 10f)) / 32f);
            }
        }

        [SerializeField] private Camera viewCamera;
        [SerializeField] private GameObject initial;
        [SerializeField] private GameObject completed;
        [SerializeField] private GameObject gridOverlay;
        [SerializeField] private Text caption;
        [SerializeField] private Canvas overlay;
        [SerializeField] private bool startCompleted;
        [SerializeField] private Rect cameraBounds;
        [SerializeField] private Vector2 overviewCenter;
        [SerializeField] private float overviewSize = 12.4f;
        [SerializeField] private float minimumSize = 3.6f;
        [SerializeField] private Patrol[] patrols = Array.Empty<Patrol>();

        private double startedAt;
        private double nextPatrolSample;
        private bool completedActive;
        private float zoomTarget;
        private Vector2 zoomAnchor;

        public bool Completed => completedActive;
        public Camera ViewCamera => viewCamera;
        public Canvas Overlay => overlay;

        private void Awake()
        {
            foreach (var patrol in patrols)
                patrol.Initialize();
            startedAt = Time.unscaledTimeAsDouble;
            ShowCompleted(startCompleted);
            ShowOverview();
        }

        public void ShowCompleted(bool value)
        {
            completedActive = value;
            initial.SetActive(!value);
            completed.SetActive(value);
            if (caption != null)
                caption.text = (value ? "VILA CONCLUÍDA" : "VILA INICIAL") +
                    "\nF1 Inicial   F2 Concluída   G Grade   Home Mapa   L Lago" +
                    "\nSetas/WASD ou botão do meio: mover   Roda ou +/−: zoom" +
                    "\n1 Amanhecer   2 Tarde   3 Entardecer   4 Noite   0 Ciclo";
        }

        public void ShowOverview()
        {
            SetView(overviewCenter, overviewSize);
        }

        public void SetView(Vector2 center, float size)
        {
            zoomTarget = ClampSize(size);
            zoomAnchor = Vector2.zero;
            ApplyView(center, zoomTarget);
        }

        private float ClampSize(float size)
        {
            float max = Mathf.Min(cameraBounds.height * .5f, cameraBounds.width * .5f / viewCamera.aspect);
            return Mathf.Clamp(size, Mathf.Min(minimumSize, max), max);
        }

        private void ApplyView(Vector2 center, float size)
        {
            viewCamera.orthographicSize = ClampSize(size);
            float halfWidth = viewCamera.orthographicSize * viewCamera.aspect;
            float halfHeight = viewCamera.orthographicSize;
            float x = cameraBounds.center.x + Mathf.Clamp(center.x - cameraBounds.center.x,
                -Mathf.Max(0, cameraBounds.width * .5f - halfWidth), Mathf.Max(0, cameraBounds.width * .5f - halfWidth));
            float y = cameraBounds.center.y + Mathf.Clamp(center.y - cameraBounds.center.y,
                -Mathf.Max(0, cameraBounds.height * .5f - halfHeight), Mathf.Max(0, cameraBounds.height * .5f - halfHeight));
            viewCamera.transform.position = new Vector3(x, y, viewCamera.transform.position.z);
        }

        private void Update()
        {
            HandleView();
            double now = Time.unscaledTimeAsDouble;
            if (now < nextPatrolSample)
                return;

            nextPatrolSample = now + 1.0 / 30.0;
            foreach (var patrol in patrols)
                patrol.Sample(now - startedAt);
        }

        private void HandleView()
        {
            var keyboard = Keyboard.current;
            Vector2 direction = Vector2.zero;
            float zoom = 0f;
            if (keyboard != null)
            {
                if (keyboard.f1Key.wasPressedThisFrame) ShowCompleted(false);
                if (keyboard.f2Key.wasPressedThisFrame) ShowCompleted(true);
                if (keyboard.homeKey.wasPressedThisFrame) ShowOverview();
                if (keyboard.lKey.wasPressedThisFrame) SetView(new Vector2(2, -14), 7f);
                if (keyboard.gKey.wasPressedThisFrame) gridOverlay.SetActive(!gridOverlay.activeSelf);

                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) direction.x--;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) direction.x++;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) direction.y--;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) direction.y++;
                if (keyboard.equalsKey.isPressed || keyboard.numpadPlusKey.isPressed) zoom++;
                if (keyboard.minusKey.isPressed || keyboard.numpadMinusKey.isPressed) zoom--;
            }

            Vector2 center = viewCamera.transform.position;
            float size = viewCamera.orthographicSize;
            float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
            center += direction.normalized * (size * dt);
            if (zoom != 0f)
            {
                zoomTarget *= Mathf.Exp(-zoom * dt);
                zoomAnchor = Vector2.zero;
            }

            var mouse = Mouse.current;
            if (mouse != null && viewCamera.pixelHeight > 0)
            {
                float pixelsToWorld = 2f * size / viewCamera.pixelHeight;
                if (mouse.middleButton.isPressed)
                    center -= mouse.delta.ReadValue() * pixelsToWorld;

                float ticks = mouse.scroll.ReadValue().y;
                if (ticks != 0f)
                {
                    // Input System normalizes wheel notches by default. Also accept raw Windows deltas.
                    float notches = Mathf.Abs(ticks) > 4f ? ticks / 120f : ticks;
                    zoomTarget *= Mathf.Pow(.84f, notches);
                    zoomAnchor = (mouse.position.ReadValue() - viewCamera.pixelRect.center) *
                        (2f / viewCamera.pixelHeight);
                }
            }

            zoomTarget = ClampSize(zoomTarget);
            float nextSize = Mathf.Lerp(size, zoomTarget, 1f - Mathf.Exp(-dt / .075f));
            center += zoomAnchor * (size - nextSize);
            ApplyView(center, nextSize);
        }

        public static int GroundOrder(float y) => -Mathf.RoundToInt(y * 112f);
    }
}
