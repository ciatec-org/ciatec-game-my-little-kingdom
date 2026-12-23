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
            private Vector3[] sampledRoute;
            private float retireThreshold = 2f;
            private float distance;
            private int next;
            private Vector3[] shelterRoute;
            private int shelterStep;
            private VillagePlacement shelter;
            private bool inside;
            private bool returning;

            public bool IsInsideBuilding => inside;
            public VillagePlacement Shelter => shelter;
            public Vector3[] CurrentRoute => sampledRoute ?? route;

            public void SetRetireThreshold(float threshold) => retireThreshold = threshold;

            private void SetVisibility(bool visible)
            {
                if (picture == null) return;
                var color = picture.color;
                color.a = 1f;
                picture.color = color;
                picture.enabled = visible;
            }

            public void UseRoute(Vector3[] points)
            {
                if (sampledRoute != null && sampledRoute.Length == points.Length)
                {
                    bool equal = true;
                    for (int i = 0; i < points.Length && equal; i++)
                        equal = sampledRoute[i] == points[i];
                    if (equal) return;
                }
                sampledRoute = points;
                Initialize();
            }

            public void Initialize()
            {
                var points = sampledRoute ?? route;
                ends = new float[points.Length];
                for (int i = 1; i < points.Length; i++)
                    ends[i] = ends[i - 1] + Vector3.Distance(points[i - 1], points[i]);
                shelterRoute = null;
                shelter = null;
                inside = returning = false;
                SetVisibility(true);
                if (ends.Length < 2 || ends[^1] <= 0f) return;
                distance = Mathf.Repeat(offset, ends[^1]);
                UpdatePatrolPose();
                AlignFeet(0f);
            }

            private void UpdatePatrolPose()
            {
                var points = sampledRoute ?? route;
                int index = Array.BinarySearch(ends, distance);
                next = Mathf.Clamp(index < 0 ? ~index : index + 1, 1, ends.Length - 1);
                Vector3 from = points[next - 1];
                Vector3 to = points[next];
                float fraction = Mathf.InverseLerp(ends[next - 1], ends[next], distance);
                actor.position = Vector3.LerpUnclamped(from, to, fraction);
            }

            public void Sample(float dt, double elapsed, float nightFactor, VillagePatrolNavigation navigation,
                System.Collections.Generic.IReadOnlyList<VillagePlacement> placements)
            {
                if (actor == null || !actor.gameObject.activeInHierarchy || ends == null ||
                    ends.Length < 2 || ends[^1] <= 0f)
                    return;

                Vector3 before = actor.position;
                bool retire = !animal && navigation != null && nightFactor >= retireThreshold;
                float step = Mathf.Max(0f, dt) * speed;
                if (inside)
                {
                    if (retire && navigation.IsAvailableShelter(shelter)) return;
                    inside = false;
                    returning = true;
                    shelterStep = shelterRoute.Length - 2;
                    SetVisibility(true);
                }

                if (shelterRoute != null)
                {
                    // Exit along the very same validated route used on arrival, then resume the
                    // interrupted patrol at its existing waypoint. No repositioning in open areas.
                    if (!returning && (!retire || !navigation.IsAvailableShelter(shelter)))
                    {
                        returning = true;
                        shelterStep = Mathf.Max(0, shelterStep - 1);
                    }

                    actor.position = Vector3.MoveTowards(actor.position, shelterRoute[shelterStep], step);
                    if (actor.position == shelterRoute[shelterStep])
                    {
                        if (returning && shelterStep == 0)
                        {
                            shelterRoute = null;
                            shelter = null;
                            returning = false;
                        }
                        else if (!returning && shelterStep == shelterRoute.Length - 1)
                        {
                            inside = true;
                            SetVisibility(false);
                        }
                        else
                        {
                            shelterStep += returning ? -1 : 1;
                        }
                    }
                }
                else
                {
                    float remaining = ends[next] - distance;
                    if (retire && remaining <= step)
                    {
                        distance = ends[next];
                        actor.position = (sampledRoute ?? route)[next];
                        shelterRoute = navigation.FindShelter(actor.position, placements, out shelter);
                        shelterStep = 1;
                        // Retain this waypoint as the place where the daytime route resumes.
                        distance = Mathf.Repeat(distance, ends[^1]);
                        UpdatePatrolPose();
                    }
                    else
                    {
                        distance = Mathf.Repeat(distance + step, ends[^1]);
                        UpdatePatrolPose();
                    }
                }

                int order = GroundOrder(actor.position.y);
                if (shelterRoute != null && shelter != null && shelter.ElevatedEntrancePointCount > 0)
                {
                    int firstTread = shelterRoute.Length - shelter.ElevatedEntrancePointCount;
                    // A person on the tread must render in front of the stair facade.
                    // Keep that order while walking off the lowest tread on exit.
                    if (shelterStep >= firstTread - (returning ? 1 : 0))
                        order = Mathf.Max(order, shelter.EntranceForegroundOrder);
                }
                depth.sortingOrder = order;
                float deltaX = actor.position.x - before.x;
                if (Mathf.Abs(deltaX) > 0.0001f)
                    picture.flipX = deltaX < 0f;

                double gait = elapsed + offset;
                bool moving = !inside && (actor.position - before).sqrMagnitude > 0.00000001f;
                if (frames.Length > 1)
                    picture.sprite = frames[moving ? (int)(gait * 8) % frames.Length : 0];
                AlignFeet(frames.Length == 1 && moving ? Mathf.Abs(Mathf.Sin((float)gait * 10f)) / 32f : 0f);
            }

            private void AlignFeet(float bob)
            {
                picture.transform.localPosition = Vector3.up * (SpriteGroundOffset(picture) + bob);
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
        [SerializeField, Range(0.5f, 2.5f)] private float villagerScaleMultiplier = 1f;
        [SerializeField] private Patrol[] patrols = Array.Empty<Patrol>();

        private const float BaseVillagerSpriteScale = 0.88f;

        private double startedAt;
        private double nextPatrolSample;
        private bool completedActive;
        private float zoomTarget;
        private Vector2 zoomAnchor;
        private VillageAuthoringLayout authoredLayout;
        private GalleryLightingCycle lighting;
        private VillageAnimalEcosystem animalEcosystem;
        private bool presenting;
        private VillagePatrolNavigation initialNavigation;
        private VillagePatrolNavigation completedNavigation;
        private VillagePatrolNavigation closedBridgeNavigation;
        private bool usedByGame;
        private bool menuView;
        private float lastMenuAspect;
        private bool sampledPatrolsOnce;
        private double lastPatrolSample;
        private VillagePatrolNavigation activeNavigation;
        private VillagePlacement[] shelterPlacements = Array.Empty<VillagePlacement>();

        public System.Collections.Generic.IReadOnlyList<Patrol> Patrols => patrols;
        public VillageAnimalEcosystem AnimalEcosystem => animalEcosystem;
        public float VillagerScaleMultiplier => villagerScaleMultiplier;
        public bool HasActiveAnimals =>
            (animalEcosystem != null && animalEcosystem.ActiveAnimalCount > 0) ||
            Array.Exists(patrols, p => p != null && p.animal && p.actor != null && p.actor.gameObject.activeInHierarchy);

        public void SetVillagerScaleMultiplier(float multiplier)
        {
            villagerScaleMultiplier = Mathf.Clamp(multiplier, 0.5f, 2.5f);
            ApplyVillagerScale();
        }

        public void ApplyVillagerScale()
        {
            float targetScale = BaseVillagerSpriteScale * villagerScaleMultiplier;
            foreach (var patrol in patrols)
            {
                if (patrol == null || patrol.animal || patrol.picture == null)
                    continue;
                patrol.picture.transform.localScale = Vector3.one * targetScale;
            }
        }

        public bool Completed => completedActive;
        public Camera ViewCamera => viewCamera;
        public Canvas Overlay => overlay;
        public Rect CameraBounds => cameraBounds;
        public float MinimumSize => minimumSize;

        public void UseInGame()
        {
            usedByGame = true;
            overlay.enabled = false;
            if (gridOverlay != null) gridOverlay.SetActive(false);
            GetComponent<GalleryLightingCycle>().UseInGame();
            foreach (var motion in GetComponentsInChildren<GalleryMotion>(true))
                motion.UseInGame();
            closedBridgeNavigation = new VillagePatrolNavigation(authoredLayout, false, false);
        }

        public void ShowGameStage(bool menu, bool bridgeOpen)
        {
            menuView = menu;
            completedActive = menu;
            authoredLayout.ShowStage(menu);
            RefreshPatrols(menu, bridgeOpen);
            if (menu) FrameMenu();
        }

        public void RefreshGameRoutes(bool bridgeOpen) => RefreshPatrols(false, bridgeOpen);

        private void FrameMenu()
        {
            lastMenuAspect = viewCamera.aspect;
            var center = authoredLayout.PresentationCenter + new Vector2(-1.25f, .4f);
            viewCamera.transform.position = new Vector3(center.x, center.y, viewCamera.transform.position.z);
            viewCamera.orthographicSize = authoredLayout.PresentationSize * Mathf.Max(1f, (16f / 9f) / lastMenuAspect);
        }

        private void Awake()
        {
            authoredLayout = GetComponent<VillageAuthoringLayout>();
            lighting = GetComponent<GalleryLightingCycle>();
            if (authoredLayout != null)
                shelterPlacements = authoredLayout.Placements();
            animalEcosystem = GetComponent<VillageAnimalEcosystem>();
            ApplyVillagerScale();
            if (authoredLayout == null)
                foreach (var patrol in patrols)
                    patrol.Initialize();
            else
            {
                initialNavigation = new VillagePatrolNavigation(authoredLayout, false);
                completedNavigation = new VillagePatrolNavigation(authoredLayout, true);
            }
            startedAt = Time.unscaledTimeAsDouble;
            ShowCompleted(authoredLayout != null ? authoredLayout.PreviewCompleted : startCompleted);
            ShowOverview();
        }

        private void OnDisable()
        {
            lastPatrolSample = 0d;
        }

        public void ShowCompleted(bool value)
        {
            completedActive = value;
            if (presenting)
            {
                presenting = false;
                if (overlay != null) overlay.enabled = true;
                GetComponent<GalleryLightingCycle>()?.ResumeCycle();
            }
            if (authoredLayout == null)
            {
                initial.SetActive(!value);
                completed.SetActive(value);
            }
            else
            {
                authoredLayout.ShowStage(value);
                RefreshPatrols(false);
            }
            if (caption != null)
                caption.text = (value ? "VILA CONCLUÍDA" : "VILA INICIAL") +
                    (authoredLayout != null ? "\nF1 Inicial   F2 Concluída   F3 Apresentação   Home Mapa   L Lago" :
                    "\nF1 Inicial   F2 Concluída   G Grade   Home Mapa   L Lago") +
                    "\nSetas/WASD ou botão do meio: mover   Roda ou +/−: zoom" +
                    "\n1 Amanhecer   2 Tarde   3 Entardecer   4 Noite   0 Ciclo";
        }

        public void ShowPresentation()
        {
            if (authoredLayout == null) return;
            ShowCompleted(true);
            presenting = true;
            if (overlay != null) overlay.enabled = false;
            if (gridOverlay != null) gridOverlay.SetActive(false);
            viewCamera.orthographicSize = authoredLayout.PresentationSize;
            var center = authoredLayout.PresentationCenter;
            viewCamera.transform.position = new Vector3(center.x, center.y, viewCamera.transform.position.z);
            GetComponent<GalleryLightingCycle>()?.SelectPeriod(authoredLayout.PresentationLight);
            RefreshPatrols(true);
        }

        private void RefreshPatrols(bool presentation, bool bridgeOpen = true)
        {
            var navigation = completedActive ? completedNavigation :
                bridgeOpen ? initialNavigation : closedBridgeNavigation;
            activeNavigation = navigation;
            bool ecosystemReplacesAnimals = animalEcosystem != null && animalEcosystem.ReplaceLegacyAnimalPatrols;
            foreach (var patrol in patrols)
            {
                if (patrol.actor == null) continue;
                if (patrol.animal && ecosystemReplacesAnimals)
                {
                    patrol.actor.gameObject.SetActive(false);
                    continue;
                }
                var parent = patrol.actor.parent;
                if (parent == null || !parent.gameObject.activeInHierarchy) continue;
                bool visible = !presentation || (patrol.animal ?
                    authoredLayout.PresentationAnimals : authoredLayout.PresentationResidents);
                var current = patrol.CurrentRoute;
                var proposed = navigation.IsValid(current, patrol.animal) ? current :
                    navigation.IsValid(patrol.route, patrol.animal) ? patrol.route :
                    navigation.Rebuild(patrol.actor.position, patrol.animal);
                patrol.actor.gameObject.SetActive(visible && proposed != null);
                if (proposed != null)
                    patrol.UseRoute(proposed);
                else if (visible)
                    Debug.LogWarning($"Vila: {patrol.actor.name} ficou sem trajeto transitável.", patrol.actor);
            }

            if (animalEcosystem != null && authoredLayout != null)
            {
                bool showAnimals = !presentation || authoredLayout.PresentationAnimals;
                animalEcosystem.InitializeForStage(authoredLayout, lighting, completedActive, bridgeOpen, showAnimals);
            }

            ApplyVillagerScale();
            AssignNightTrafficThresholds();
        }

        private void AssignNightTrafficThresholds()
        {
            var activeResidents = new System.Collections.Generic.List<Patrol>();
            foreach (var patrol in patrols)
            {
                patrol.SetRetireThreshold(2f);
                if (!patrol.animal && patrol.actor != null && patrol.actor.gameObject.activeInHierarchy)
                    activeResidents.Add(patrol);
            }

            int count = activeResidents.Count;
            if (count <= 2)
                return;

            int nightFloor = Mathf.Clamp(Mathf.RoundToInt(count * 0.24f), 2, count);
            int retiringCount = count - nightFloor;
            if (retiringCount <= 0)
                return;

            int stride = FindCoprimeStride(count);
            for (int i = 0; i < count; i++)
            {
                int rank = (i * stride) % count;
                if (rank < nightFloor)
                    continue;
                float u = retiringCount > 1 ? (rank - nightFloor) / (float)(retiringCount - 1) : 0.5f;
                activeResidents[i].SetRetireThreshold(Mathf.Lerp(0.12f, 0.90f, u));
            }


        }

        private static int FindCoprimeStride(int count)
        {
            int candidate = Mathf.Max(3, (count * 3) / 7);
            if (candidate % 2 == 0)
                candidate++;
            while (GreatestCommonDivisor(candidate, count) != 1)
                candidate += 2;
            return candidate;
        }

        private static int GreatestCommonDivisor(int a, int b)
        {
            while (b != 0)
            {
                int t = a % b;
                a = b;
                b = t;
            }
            return a;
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
            if (!usedByGame)
                HandleView();
            else if (menuView && lastMenuAspect != viewCamera.aspect)
                FrameMenu();
            double now = Time.unscaledTimeAsDouble;
            if (now < nextPatrolSample)
                return;

            nextPatrolSample = now + 1.0 / 30.0;
            float dt = lastPatrolSample > 0d ? Mathf.Min((float)(now - lastPatrolSample), 0.1f) : 0f;
            lastPatrolSample = now;
            float nightFactor = lighting != null ? lighting.NightFactor : 0f;
            bool pauseAmbientPatrols = usedByGame && GamePreferences.ReducedMotion && sampledPatrolsOnce;
            if (!pauseAmbientPatrols)
                foreach (var patrol in patrols)
                    patrol.Sample(dt, now - startedAt, nightFactor, activeNavigation, shelterPlacements);
            sampledPatrolsOnce = true;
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
                if (keyboard.f3Key.wasPressedThisFrame) ShowPresentation();
                if (presenting) return;
                if (keyboard.homeKey.wasPressedThisFrame) ShowOverview();
                if (keyboard.lKey.wasPressedThisFrame) SetView(new Vector2(2, -14), 7f);
                if (gridOverlay != null && keyboard.gKey.wasPressedThisFrame) gridOverlay.SetActive(!gridOverlay.activeSelf);

                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) direction.x--;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) direction.x++;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) direction.y--;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) direction.y++;
                if (keyboard.equalsKey.isPressed || keyboard.numpadPlusKey.isPressed) zoom++;
                if (keyboard.minusKey.isPressed || keyboard.numpadMinusKey.isPressed) zoom--;
            }

            if (presenting) return;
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

        // World Y is the ground-contact anchor for mobile actors and authored
        // spatial groups. A sprite's imported pivot can be anywhere inside its rect.
        public static int GroundOrder(float y) => -Mathf.RoundToInt(y * 112f);

        public static float SpriteGroundOffset(SpriteRenderer renderer) =>
            renderer.sprite != null ? -renderer.sprite.bounds.min.y * renderer.transform.localScale.y : 0f;
    }
}
