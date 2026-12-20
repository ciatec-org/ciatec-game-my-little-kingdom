using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace MeuPequenoReino.Gallery
{
    [DisallowMultipleComponent]
    public sealed class GalleryLightingCycle : MonoBehaviour
    {
        public enum Period { Dawn, Afternoon, Sunset, Night }

        private const double SampleInterval = 1.0 / 24.0;

        [SerializeField] private Camera galleryCamera;
        [SerializeField] private Transform scenery;
        [SerializeField] private SpriteRenderer[] luminousDetails = Array.Empty<SpriteRenderer>();
        [SerializeField] private SpriteRenderer[] groundLights = Array.Empty<SpriteRenderer>();

        [SerializeField, Min(1f)] private float cycleSeconds = 600f;
        [SerializeField, Min(.05f)] private float manualBlendSeconds = 1f;
        [SerializeField] private bool automatic = true;
        [SerializeField] private Period selectedPeriod = Period.Afternoon;

        [SerializeField] private Color dawnAmbient = new Color32(227, 203, 226, 255);
        [SerializeField] private Color afternoonAmbient = Color.white;
        [SerializeField] private Color sunsetAmbient = new Color32(253, 199, 147, 255);
        [SerializeField] private Color nightAmbient = new Color32(147, 168, 211, 255);
        [SerializeField] private Color dawnBackdrop = new Color32(89, 80, 105, 255);
        [SerializeField] private Color afternoonBackdrop = new Color32(51, 69, 66, 255);
        [SerializeField] private Color sunsetBackdrop = new Color32(102, 67, 55, 255);
        [SerializeField] private Color nightBackdrop = new Color32(26, 35, 57, 255);

        private SpriteRenderer[] ambientSprites;
        private Tilemap[] ambientTilemaps;
        private Color[] originalSprites;
        private Color[] originalTilemaps;
        private Color[] originalDetails;
        private Color[] originalGroundLights;
        private bool[] enabledDetails;
        private bool[] enabledGroundLights;
        private SpriteRenderer[] serializedGroundLights;
        private readonly List<GameObject> runtimeGroundLights = new();
        private readonly Dictionary<SpriteRenderer, Transform> groundLightSources = new();
        private Color originalBackdrop;

        private Look sampledLook;
        private Look blendFrom;
        private Color32 lastAmbient;
        private Color32 lastBackdrop;
        private byte lastLampLevel;
        private bool hasRendered;
        private bool wasAutomatic;
        private Period observedPeriod;
        private float observedDuration;
        private double cycleOrigin;
        private double blendStartedAt;
        private double nextSample;
        private bool previewControls = true;
        private bool menuLighting;
        private bool gameplayClockPaused = true;
        private double gameplayElapsedSeconds;
        private double lastGameplayTickTime = -1d;
        private int lastGameplayTickFrame = -1;
        private const float GameplayInitialPhase = 0.25f;
        private const float MenuCycleSeconds = 40f;

        private float ActiveCycleSeconds => menuLighting ? MenuCycleSeconds : Mathf.Max(1f, cycleSeconds);
        public float GameplayCycleSeconds => Mathf.Max(1f, cycleSeconds);
        public double GameplayElapsedSeconds => gameplayElapsedSeconds;
        public bool IsGameplayClockRunning => !menuLighting && !gameplayClockPaused && automatic;
        public float NightFactor => sampledLook.NightFactor;
        public float CyclePosition { get; private set; } = .25f;

        /// <summary>
        /// Explicitly starts or pauses the single shared pausable gameplay environmental clock (600 s).
        /// Never accumulates time while paused and never catches up elapsed real time after resuming.
        /// Completely independent of scientific reaction-time measurement.
        /// </summary>
        public void SetGameplayClockRunning(bool running)
        {
            if (gameplayClockPaused == !running)
                return;
            gameplayClockPaused = !running;
            lastGameplayTickTime = Time.unscaledTimeAsDouble;
        }

        public void StartGameplayClock(double startedAt)
        {
            menuLighting = false;
            observedPeriod = selectedPeriod = Period.Afternoon;
            observedDuration = GameplayCycleSeconds;
            CyclePosition = SampleCurrentCyclePosition();
        }

        public void ResetGameplayClock()
        {
            gameplayElapsedSeconds = 0d;
            gameplayClockPaused = true;
            lastGameplayTickTime = -1d;
            lastGameplayTickFrame = -1;
            CyclePosition = GameplayInitialPhase;
        }

        internal Func<bool> ReadFocused { get; set; } = () => Application.isFocused;

        /// <summary>
        /// Advances the pausable gameplay clock by deltaSeconds strictly when permitted and at most once per frame.
        /// </summary>
        public void TickGameplayClock(double deltaSeconds)
        {
            if (!IsGameplayClockRunning || !ReadFocused() || deltaSeconds <= 0d)
                return;
            int frame = Time.frameCount;
            if (frame == lastGameplayTickFrame)
                return;
            lastGameplayTickFrame = frame;
            double clamped = Math.Min(deltaSeconds, 0.05d);
            gameplayElapsedSeconds += clamped;
            CyclePosition = SampleCurrentCyclePosition();
        }

        /// <summary>
        /// Simulates elapsed real time under the current pause/run state (for automated tests):
        /// advances environmental time ONLY when IsGameplayClockRunning is true, proving frozen intervals
        /// accumulate zero environmental elapsed time and perform zero catch-up.
        /// </summary>
        public void SimulateElapsedTimeForTest(double deltaSeconds, bool forcePermitted = false)
        {
            if (deltaSeconds <= 0d)
                return;
            if (!forcePermitted && !IsGameplayClockRunning)
                return;
            gameplayElapsedSeconds += deltaSeconds;
            CyclePosition = SampleCurrentCyclePosition();
            if (!menuLighting && ambientSprites != null)
                Apply(AtCyclePosition(CyclePosition));
        }

        public void AdvanceGameplayClockForTest(double deltaSeconds) =>
            SimulateElapsedTimeForTest(deltaSeconds, forcePermitted: true);

        /// <summary>
        /// Evaluates the single shared pausable gameplay day/night phase (600 s cycle, smooth midnight wraparound).
        /// </summary>
        public float SampleCurrentCyclePosition()
        {
            if (!automatic)
                return CyclePosition;
            double duration = GameplayCycleSeconds;
            if (duration <= 0d)
                return CyclePosition;
            double pos = (gameplayElapsedSeconds / duration) + GameplayInitialPhase;
            return (float)(pos - Math.Floor(pos));
        }

        public void UseInGame() => previewControls = false;

        public void SetGameLighting(bool menu, double gameplayStartedAt)
        {
            double now = Time.unscaledTimeAsDouble;
            menuLighting = menu;
            automatic = wasAutomatic = true;
            observedDuration = ActiveCycleSeconds;
            observedPeriod = selectedPeriod = Period.Afternoon;
            blendStartedAt = now - Mathf.Max(.05f, manualBlendSeconds);
            if (menu)
            {
                gameplayClockPaused = true;
                cycleOrigin = now;
                double pos = GameplayInitialPhase;
                CyclePosition = (float)pos;
                Apply(AtCyclePosition(pos));
            }
            else
            {
                gameplayClockPaused = false;
                lastGameplayTickTime = now;
                lastGameplayTickFrame = Time.frameCount;
                double pos = (gameplayElapsedSeconds / GameplayCycleSeconds) + GameplayInitialPhase;
                CyclePosition = (float)(pos - Math.Floor(pos));
                Apply(AtCyclePosition(pos));
            }
        }

        private readonly struct Look
        {
            public readonly Color Ambient;
            public readonly Color Backdrop;
            public readonly float LampLevel;
            public readonly float NightFactor;

            public Look(Color ambient, Color backdrop, float lampLevel, float nightFactor)
            {
                Ambient = ambient;
                Backdrop = backdrop;
                LampLevel = lampLevel;
                NightFactor = nightFactor;
            }

            public static Look Blend(Look first, Look second, float weight) => new(
                Color.Lerp(first.Ambient, second.Ambient, weight),
                Color.Lerp(first.Backdrop, second.Backdrop, weight),
                Mathf.Lerp(first.LampLevel, second.LampLevel, weight),
                Mathf.Lerp(first.NightFactor, second.NightFactor, weight));
        }

        private void CacheScenery()
        {
            luminousDetails = Array.FindAll(luminousDetails, renderer => renderer != null);
            serializedGroundLights = Array.FindAll(groundLights, renderer => renderer != null);
            groundLights = serializedGroundLights;
            if (TryGetComponent<VillageAuthoringLayout>(out var layout))
            {
                var details = new HashSet<SpriteRenderer>(luminousDetails);
                foreach (var sprite in scenery.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    var name = sprite.sprite != null ? sprite.sprite.name : "";
                    if (name.EndsWith("_Light", StringComparison.Ordinal) ||
                        name.EndsWith("_Luz", StringComparison.Ordinal) || sprite.name == "Luz - chama")
                    {
                        sprite.gameObject.SetActive(true);
                        details.Add(sprite);
                    }
                }
                luminousDetails = new List<SpriteRenderer>(details).ToArray();
                if (Application.isPlaying)
                    EnsureAnchorGroundLights(layout);
            }
            var lights = new HashSet<SpriteRenderer>(luminousDetails);
            lights.UnionWith(groundLights);
            var surfaces = new List<SpriteRenderer>();
            foreach (var renderer in scenery.GetComponentsInChildren<SpriteRenderer>(true))
                if (!lights.Contains(renderer))
                    surfaces.Add(renderer);

            ambientSprites = surfaces.ToArray();
            ambientTilemaps = scenery.GetComponentsInChildren<Tilemap>(true);
            originalSprites = Array.ConvertAll(ambientSprites, renderer => renderer.color);
            originalTilemaps = Array.ConvertAll(ambientTilemaps, map => map.color);
            originalDetails = Array.ConvertAll(luminousDetails, renderer => renderer.color);
            originalGroundLights = Array.ConvertAll(groundLights, renderer => renderer.color);
            enabledDetails = Array.ConvertAll(luminousDetails, renderer => renderer.enabled);
            enabledGroundLights = Array.ConvertAll(groundLights, renderer => renderer.enabled);
            originalBackdrop = galleryCamera.backgroundColor;
        }

        private void OnEnable()
        {
            if (scenery == null || galleryCamera == null)
                return;

            CacheScenery();
            var now = Time.unscaledTimeAsDouble;
            wasAutomatic = automatic;
            observedPeriod = selectedPeriod;
            observedDuration = ActiveCycleSeconds;
            blendStartedAt = now - Mathf.Max(.05f, manualBlendSeconds);
            nextSample = now;
            if (!menuLighting && automatic)
            {
                double pos = (gameplayElapsedSeconds / GameplayCycleSeconds) + GameplayInitialPhase;
                CyclePosition = (float)(pos - Math.Floor(pos));
                sampledLook = AtCyclePosition(pos);
            }
            else
            {
                cycleOrigin = now;
                sampledLook = Preset(selectedPeriod);
                CyclePosition = (int)selectedPeriod * .25f;
            }
            blendFrom = sampledLook;
            Apply(sampledLook);
        }

        private void OnDisable()
        {
            if (ambientSprites == null)
                return;

            for (int i = 0; i < ambientSprites.Length; i++)
            {
                if (ambientSprites[i] == null)
                    continue;
                Color restored = originalSprites[i];
                restored.a = ambientSprites[i].color.a;
                ambientSprites[i].color = restored;
            }
            for (int i = 0; i < ambientTilemaps.Length; i++)
                if (ambientTilemaps[i] != null)
                    ambientTilemaps[i].color = originalTilemaps[i];
            RestoreLights(luminousDetails, originalDetails, enabledDetails);
            RestoreLights(groundLights, originalGroundLights, enabledGroundLights);
            ClearRuntimeGroundLights();
            if (serializedGroundLights != null)
                groundLights = serializedGroundLights;
            galleryCamera.backgroundColor = originalBackdrop;
            ambientSprites = null;
            hasRendered = false;
        }

        private void EnsureAnchorGroundLights(VillageAuthoringLayout layout)
        {
            ClearRuntimeGroundLights();
            SpriteRenderer template = null;
            foreach (var existing in serializedGroundLights)
            {
                if (existing == null || existing.sprite == null)
                    continue;
                template = existing;
                if (existing.sharedMaterial != null &&
                    existing.sharedMaterial.shader != null &&
                    existing.sharedMaterial.shader.name == "MeuPequenoReino/Gallery Motion Sprite")
                    break;
            }

            if (template == null)
                return;

            var pools = new List<SpriteRenderer>(serializedGroundLights);
            foreach (var anchor in scenery.GetComponentsInChildren<Transform>(true))
            {
                if (anchor.name != "Âncora de iluminação no chão" || anchor.parent == null)
                    continue;

                Vector3 world = anchor.position;
                SpriteRenderer covered = null;
                for (int i = 0; i < pools.Count; i++)
                {
                    if (pools[i] != null && !groundLightSources.ContainsKey(pools[i]) && ((Vector2)(pools[i].transform.position - world)).sqrMagnitude < 0.0625f)
                    {
                        covered = pools[i];
                        break;
                    }
                }
                if (covered != null)
                {
                    groundLightSources[covered] = anchor;
                    continue;
                }

                Transform container = scenery;
                if (layout.Completed != null && anchor.IsChildOf(layout.Completed.transform))
                    container = layout.Completed.transform;
                else if (layout.Initial != null && anchor.IsChildOf(layout.Initial.transform))
                    container = layout.Initial.transform;

                string sourceName = anchor.parent.name;
                float size = sourceName.StartsWith("Poste", StringComparison.Ordinal) ? 0.78f :
                    sourceName.StartsWith("Tocha", StringComparison.Ordinal) ? 0.72f : 0.74f;
                float alpha = sourceName.StartsWith("Poste", StringComparison.Ordinal) ? 0.30f :
                    sourceName.StartsWith("Tocha", StringComparison.Ordinal) ? 0.26f : 0.24f;

                var node = new GameObject($"Luz de chão · {sourceName}");
                node.transform.SetParent(container, false);
                node.transform.position = world;
                node.transform.localScale = new Vector3(size, size, 1f);
                var sprite = node.AddComponent<SpriteRenderer>();
                sprite.sprite = template.sprite;
                sprite.sharedMaterial = template.sharedMaterial;
                sprite.sortingLayerID = template.sortingLayerID;
                sprite.sortingOrder = template.sortingOrder;
                sprite.color = new Color(1f, 0.65f, 0.30f, alpha);
                sprite.enabled = false;
                runtimeGroundLights.Add(node);
                groundLightSources[sprite] = anchor;
                pools.Add(sprite);
            }

            groundLights = pools.ToArray();
        }

        private void ClearRuntimeGroundLights()
        {
            for (int i = 0; i < runtimeGroundLights.Count; i++)
                if (runtimeGroundLights[i] != null)
                    Destroy(runtimeGroundLights[i]);
            runtimeGroundLights.Clear();
            groundLightSources.Clear();
        }

        private void Update()
        {
            if (ambientSprites == null || !galleryCamera.isActiveAndEnabled)
                return;

            var keyboard = previewControls ? Keyboard.current : null;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) SelectPeriod(Period.Dawn);
                else if (keyboard.digit2Key.wasPressedThisFrame) SelectPeriod(Period.Afternoon);
                else if (keyboard.digit3Key.wasPressedThisFrame) SelectPeriod(Period.Sunset);
                else if (keyboard.digit4Key.wasPressedThisFrame) SelectPeriod(Period.Night);
                else if (keyboard.digit0Key.wasPressedThisFrame) ResumeCycle();
            }

            if (!menuLighting && automatic)
                TickGameplayClock(Time.unscaledDeltaTime);

            double now = Time.unscaledTimeAsDouble;
            if (now < nextSample)
                return;
            nextSample = now + SampleInterval;

            float duration = ActiveCycleSeconds;
            if (automatic != wasAutomatic || selectedPeriod != observedPeriod || duration != observedDuration)
            {
                blendFrom = sampledLook;
                blendStartedAt = now;
                cycleOrigin = now;
                wasAutomatic = automatic;
                observedPeriod = selectedPeriod;
                observedDuration = duration;
            }

            double goalPos;
            if (!automatic)
                goalPos = (int)selectedPeriod * .25;
            else if (menuLighting)
                goalPos = (now - cycleOrigin) / duration + (int)selectedPeriod * .25;
            else
                goalPos = (gameplayElapsedSeconds / GameplayCycleSeconds) + GameplayInitialPhase;

            CyclePosition = (float)(goalPos - Math.Floor(goalPos));
            var goal = automatic
                ? AtCyclePosition(goalPos)
                : Preset(selectedPeriod);
            float weight = Ease((float)((now - blendStartedAt) / Mathf.Max(.05f, manualBlendSeconds)));
            Apply(Look.Blend(blendFrom, goal, weight));
        }

        public void SelectPeriod(Period period)
        {
            selectedPeriod = period;
            automatic = false;
        }

        public void ResumeCycle() => automatic = true;

        // Immediate visual sampling for the gallery's offline capture and verification.
        public void ApplyPreview(float normalizedPosition)
        {
            if (ambientSprites == null)
                CacheScenery();
            CyclePosition = normalizedPosition - Mathf.Floor(normalizedPosition);
            Apply(AtCyclePosition(normalizedPosition));
        }

        private Look AtCyclePosition(double position)
        {
            double phase = (position - Math.Floor(position)) * 4;
            int index = (int)phase;
            return Look.Blend(Preset((Period)index), Preset((Period)((index + 1) % 4)), Ease((float)(phase - index)));
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private Look Preset(Period period)
        {
            switch (period)
            {
                case Period.Dawn: return new Look(dawnAmbient, dawnBackdrop, .84f, .45f);
                case Period.Sunset: return new Look(sunsetAmbient, sunsetBackdrop, 0f, .25f);
                case Period.Night: return new Look(nightAmbient, nightBackdrop, 1f, 1f);
                default: return new Look(afternoonAmbient, afternoonBackdrop, 0f, 0f);
            }
        }

        private void Apply(Look look)
        {
            sampledLook = look;
            Color32 ambient = look.Ambient;
            Color32 backdrop = look.Backdrop;
            byte lampLevel = (byte)Mathf.RoundToInt(look.LampLevel * 255f);
            if (!hasRendered || !SameColor(ambient, lastAmbient))
            {
                for (int i = 0; i < ambientSprites.Length; i++)
                {
                    if (ambientSprites[i] == null)
                        continue;
                    Color tinted = originalSprites[i] * ambient;
                    // Preserve alpha owned by animation/fade controllers (smoke, water crests, night traffic).
                    tinted.a = ambientSprites[i].color.a;
                    ambientSprites[i].color = tinted;
                }
                for (int i = 0; i < ambientTilemaps.Length; i++)
                    if (ambientTilemaps[i] != null)
                        ambientTilemaps[i].color = originalTilemaps[i] * ambient;
                lastAmbient = ambient;
            }

            if (!hasRendered || !SameColor(backdrop, lastBackdrop))
            {
                galleryCamera.backgroundColor = backdrop;
                lastBackdrop = backdrop;
            }

            if (!hasRendered || lampLevel != lastLampLevel)
            {
                ApplyLights(luminousDetails, originalDetails, lampLevel);
                ApplyLights(groundLights, originalGroundLights, lampLevel);
                lastLampLevel = lampLevel;
            }

            // Ground pools render at floor depth outside the source's SortingGroup.
            // Their visibility follows the actual lamp, including construction-stage changes.
            foreach (var pair in groundLightSources)
                if (pair.Key != null)
                    pair.Key.enabled = lampLevel != 0 && pair.Value != null && pair.Value.gameObject.activeInHierarchy;

            hasRendered = true;
        }

        private static bool SameColor(Color32 a, Color32 b) =>
            a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a;

        private static void ApplyLights(SpriteRenderer[] renderers, Color[] colors, byte level)
        {
            for (int i = 0; i < renderers.Length; i++)
            {
                var renderer = renderers[i];
                renderer.enabled = level != 0;
                if (level == 0)
                    continue;
                Color color = colors[i];
                color.a *= level / 255f;
                renderer.color = color;
            }
        }

        private static void RestoreLights(SpriteRenderer[] renderers, Color[] colors, bool[] enabledStates)
        {
            if (renderers == null)
                return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null)
                    continue;
                renderers[i].color = colors[i];
                renderers[i].enabled = enabledStates[i];
            }
        }
    }
}
