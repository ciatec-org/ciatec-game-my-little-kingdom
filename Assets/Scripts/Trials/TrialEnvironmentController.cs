using System;
using MeuPequenoReino.Gallery;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Displays the medieval workshop window (sky, sun, moon, daytime clouds, subtle stars,
    /// occasional shooting stars) and room ambience directly from the single pausable gameplay
    /// environmental clock in GalleryLightingCycle.
    /// Zero catch-up: when frozen, the authoritative environmental clock itself pauses so resuming
    /// continues smoothly from the exact paused phase without jumps, acceleration or reverse motion.
    /// </summary>
    public sealed class TrialEnvironmentController : MonoBehaviour
    {
        [Serializable]
        public sealed class CloudLayer
        {
            public RectTransform rect;
            public Image image;
            public float speedPixelsPerSecond = 5.5f;
            public float baseY = 34f;
            public float minX = -150f;
            public float maxX = 150f;
        }

        [Header("Camadas da janela dinâmica")]
        public Image skyBackdrop;
        public Image skyHorizonGlow;
        public Image starsOverlay;
        public Image starsOverlaySecondary;
        public RectTransform sunTransform;
        public Image sunImage;
        public RectTransform moonTransform;
        public Image moonImage;

        [Header("Nuvens diurnas e estrela cadente ocasional")]
        public CloudLayer[] clouds = Array.Empty<CloudLayer>();
        public RectTransform shootingStarTransform;
        public Image shootingStarImage;
        public bool allowShootingStars = true;
        public float minShootingStarCooldown = 14f;
        public float maxShootingStarCooldown = 26f;
        public float shootingStarDuration = 0.65f;

        [Header("Iluminação ambiente da sala (fora dos estímulos)")]
        public Image roomAmbientOverlay;

        [Header("Trajetória dos astros na janela")]
        public Vector2 arcHorizontalRange = new Vector2(-54f, 54f);
        public float horizonY = -124f;
        public float zenithY = 98f;

        private GalleryLightingCycle lightingSource;
        private TrialController trialController;
        private bool externalFreeze;
        private bool previewActive;
        private float previewPosition = 0.25f;
        private float visualAnimClock;

        private bool shootingStarActive;
        private float shootingStarElapsed;
        private float nextShootingStarCooldown = 16f;
        private Vector2 shootingStarStart;
        private Vector2 shootingStarEnd;
        private System.Random shootingStarRng;

        public float DisplayedCyclePosition { get; private set; } = 0.25f;
        public float AuthoritativeCyclePosition => lightingSource != null ? Wrap01(lightingSource.SampleCurrentCyclePosition()) : DisplayedCyclePosition;
        public bool IsFrozen { get; private set; }
        public bool IsShootingStarActive => shootingStarActive;
        public Vector2 CurrentSunPosition => sunTransform != null ? sunTransform.anchoredPosition : Vector2.zero;
        public Vector2 CurrentMoonPosition => moonTransform != null ? moonTransform.anchoredPosition : Vector2.zero;
        public Color CurrentSkyColor => skyBackdrop != null ? skyBackdrop.color : Color.clear;
        public Vector2 PrimaryCloudPosition => clouds != null && clouds.Length > 0 && clouds[0]?.rect != null
            ? clouds[0].rect.anchoredPosition : Vector2.zero;
        public float CurrentStarsAlpha => starsOverlay != null && starsOverlay.enabled ? starsOverlay.color.a : 0f;

        public void Bind(GalleryLightingCycle lighting, TrialController controller)
        {
            lightingSource = lighting;
            trialController = controller;
            if (!previewActive && lightingSource != null)
                SyncImmediateToAuthoritative();
        }

        public void SyncImmediateToAuthoritative()
        {
            if (previewActive || lightingSource == null)
                return;
            DisplayedCyclePosition = Wrap01(lightingSource.SampleCurrentCyclePosition());
            CancelShootingStar();
            ApplyVisuals(DisplayedCyclePosition, visualAnimClock, 0f);
        }

        /// <summary>
        /// Explicitly freezes or unfreezes workshop environmental presentation AND synchronizes
        /// the pausable gameplay environmental clock (no elapsed time accumulates while frozen).
        /// </summary>
        public void SetExternalFreeze(bool frozen)
        {
            externalFreeze = frozen;
            if (lightingSource != null && gameObject.activeInHierarchy)
                lightingSource.SetGameplayClockRunning(!frozen);

            if (frozen)
            {
                IsFrozen = true;
                CancelShootingStar();
            }
        }

        public void ApplyPreviewCycle(float normalizedPosition, float animPhaseSeconds = 0f)
        {
            previewActive = true;
            previewPosition = Wrap01(normalizedPosition);
            DisplayedCyclePosition = previewPosition;
            IsFrozen = false;
            visualAnimClock = animPhaseSeconds;
            CancelShootingStar();
            ApplyVisuals(DisplayedCyclePosition, visualAnimClock, 0f);
        }

        public void ClearPreview()
        {
            previewActive = false;
            SyncImmediateToAuthoritative();
        }

        public void TriggerShootingStarPreview()
        {
            if (shootingStarTransform == null || shootingStarImage == null)
                return;
            shootingStarActive = true;
            shootingStarElapsed = shootingStarDuration * 0.45f;
            shootingStarStart = new Vector2(-42f, 88f);
            shootingStarEnd = new Vector2(46f, 22f);
            UpdateShootingStarVisual();
        }

        private void Awake()
        {
            shootingStarRng = new System.Random(unchecked(GetInstanceID() * 397 ^ 0x5A17));
            ResetShootingStarCooldown();
            CancelShootingStar();
        }

        private void OnEnable()
        {
            CancelShootingStar();
            if (previewActive)
            {
                ApplyVisuals(previewPosition, visualAnimClock, 0f);
                return;
            }
            if (lightingSource != null)
                DisplayedCyclePosition = Wrap01(lightingSource.SampleCurrentCyclePosition());
            ApplyVisuals(DisplayedCyclePosition, visualAnimClock, 0f);
        }

        private void OnDisable()
        {
            CancelShootingStar();
        }

        internal Func<bool> ReadFocused { get; set; } = () => Application.isFocused;

        private void LateUpdate()
        {
            if (previewActive)
                return;

            // Strict policy: freeze BOTH the authoritative gameplay environmental clock AND all visual
            // environmental motion during stimulus observation, stabilization, feedback, tutorials,
            // focus loss, or technical interruptions. Advance ONLY during permitted inter-villager transitions.
            bool trialBlocks = trialController != null &&
                (trialController.IsMeasuring || trialController.IsStabilizingForReveal || !trialController.AllowsEnvironmentalAdvance);
            bool shouldFreeze = externalFreeze || trialBlocks || !ReadFocused();

            if (lightingSource != null)
                lightingSource.SetGameplayClockRunning(!shouldFreeze);

            if (shouldFreeze)
            {
                IsFrozen = true;
                CancelShootingStar();
                return;
            }

            IsFrozen = false;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            bool reducedMotion = GamePreferences.ReducedMotion;
            float decorativeDt = reducedMotion ? 0f : dt;
            visualAnimClock += decorativeDt;
            if (reducedMotion)
                CancelShootingStar();

            if (lightingSource != null)
            {
                lightingSource.TickGameplayClock(dt);
                DisplayedCyclePosition = Wrap01(lightingSource.SampleCurrentCyclePosition());
            }

            ApplyVisuals(DisplayedCyclePosition, visualAnimClock, decorativeDt);
        }

        private void ApplyVisuals(float cycle, float animTime, float deltaTime)
        {
            cycle = Wrap01(cycle);

            // Four authoritative phases matching GalleryLightingCycle:
            // 0.00 = Dawn, 0.25 = Daytime/Afternoon, 0.50 = Sunset, 0.75 = Night
            Color dawnSky = new Color32(204, 156, 186, 255);
            Color daySky = new Color32(126, 188, 236, 255);
            Color sunsetSky = new Color32(228, 136, 86, 255);
            Color nightSky = new Color32(20, 32, 66, 255);

            Color dawnRoom = new Color32(236, 188, 206, 22);
            Color dayRoom = new Color32(255, 255, 255, 0);
            Color sunsetRoom = new Color32(246, 158, 92, 30);
            Color nightRoom = new Color32(20, 32, 68, 66);

            float scaled = cycle * 4f;
            int idx = Mathf.FloorToInt(scaled) % 4;
            float frac = SmoothStep01(scaled - Mathf.Floor(scaled));

            Color[] skies = { dawnSky, daySky, sunsetSky, nightSky };
            Color[] rooms = { dawnRoom, dayRoom, sunsetRoom, nightRoom };

            Color sky = Color.Lerp(skies[idx], skies[(idx + 1) % 4], frac);
            Color room = Color.Lerp(rooms[idx], rooms[(idx + 1) % 4], frac);

            if (skyBackdrop != null)
                skyBackdrop.color = sky;
            if (skyHorizonGlow != null)
                skyHorizonGlow.enabled = false;
            if (roomAmbientOverlay != null)
                roomAmbientOverlay.color = room;

            float sunAngle = cycle * Mathf.PI * 2f;
            if (sunTransform != null && sunImage != null)
            {
                float sinS = Mathf.Sin(sunAngle);
                float cosS = Mathf.Cos(sunAngle);
                float sx = Mathf.Lerp(arcHorizontalRange.x, arcHorizontalRange.y, 0.5f - 0.5f * cosS);
                float sy = Mathf.Lerp(horizonY, zenithY, Mathf.Clamp01(sinS));
                sunTransform.anchoredPosition = new Vector2(sx, sy);
                float sunAlpha = SmoothStep01(Mathf.InverseLerp(-0.08f, 0.20f, sinS));
                sunImage.color = new Color(1f, 1f, 1f, sunAlpha);
                sunImage.enabled = sunAlpha > 0.01f;
            }

            float moonAngle = (cycle - 0.5f) * Mathf.PI * 2f;
            if (moonTransform != null && moonImage != null)
            {
                float sinM = Mathf.Sin(moonAngle);
                float cosM = Mathf.Cos(moonAngle);
                float mx = Mathf.Lerp(arcHorizontalRange.x, arcHorizontalRange.y, 0.5f - 0.5f * cosM);
                float my = Mathf.Lerp(horizonY, zenithY, Mathf.Clamp01(sinM));
                moonTransform.anchoredPosition = new Vector2(mx, my);
                float moonAlpha = SmoothStep01(Mathf.InverseLerp(-0.08f, 0.20f, sinM));
                moonImage.color = new Color(1f, 1f, 1f, moonAlpha);
                moonImage.enabled = moonAlpha > 0.01f;
            }

            float nightWeight = SmoothStep01(Mathf.InverseLerp(0.24f, 0.08f, ShortestAbsDelta(cycle, 0.75f)));
            float cloudAlpha = Mathf.Lerp(0.86f, 0.16f, nightWeight);
            Color cloudTint = Color.Lerp(Color.white, new Color32(252, 206, 174, 255),
                SmoothStep01(Mathf.InverseLerp(0.18f, 0.02f, ShortestAbsDelta(cycle, 0.50f))) * 0.7f);
            cloudTint = Color.Lerp(cloudTint, new Color32(118, 138, 178, 255), nightWeight * 0.75f);
            cloudTint.a = cloudAlpha;

            if (clouds != null)
            {
                for (int i = 0; i < clouds.Length; i++)
                {
                    var layer = clouds[i];
                    if (layer == null || layer.rect == null || layer.image == null)
                        continue;
                    if (deltaTime > 0f && !IsFrozen)
                    {
                        var pos = layer.rect.anchoredPosition;
                        pos.x += layer.speedPixelsPerSecond * deltaTime;
                        if (pos.x > layer.maxX)
                            pos.x = layer.minX;
                        pos.y = layer.baseY;
                        layer.rect.anchoredPosition = pos;
                    }
                    layer.image.color = cloudTint;
                    layer.image.enabled = cloudAlpha > 0.02f;
                }
            }

            if (starsOverlay != null)
            {
                float twinkleA = animTime > 0f ? (0.91f + 0.09f * Mathf.Sin(animTime * 0.85f)) : 1f;
                starsOverlay.color = new Color(1f, 1f, 1f, nightWeight * twinkleA);
                starsOverlay.enabled = nightWeight > 0.01f;
            }
            if (starsOverlaySecondary != null)
            {
                float twinkleB = animTime > 0f ? (0.86f + 0.14f * Mathf.Sin(animTime * 0.62f + 2.1f)) : 0.92f;
                starsOverlaySecondary.color = new Color(0.92f, 0.96f, 1f, nightWeight * 0.78f * twinkleB);
                starsOverlaySecondary.enabled = nightWeight > 0.01f;
            }

            UpdateShootingStars(nightWeight, deltaTime);
        }

        private void UpdateShootingStars(float nightWeight, float deltaTime)
        {
            if (shootingStarTransform == null || shootingStarImage == null)
                return;

            bool trialPermits = trialController == null ||
                (!trialController.IsMeasuring && !trialController.IsStabilizingForReveal && trialController.AllowsEnvironmentalAdvance);
            if (!allowShootingStars || GamePreferences.ReducedMotion || IsFrozen || !trialPermits || nightWeight < 0.72f)
            {
                CancelShootingStar();
                return;
            }

            if (deltaTime <= 0f)
                return;

            if (shootingStarActive)
            {
                shootingStarElapsed += deltaTime;
                if (shootingStarElapsed >= shootingStarDuration)
                {
                    CancelShootingStar();
                    ResetShootingStarCooldown();
                }
                else
                {
                    UpdateShootingStarVisual();
                }
                return;
            }

            nextShootingStarCooldown -= deltaTime;
            if (nextShootingStarCooldown <= 0f)
            {
                shootingStarActive = true;
                shootingStarElapsed = 0f;
                float startX = -52f + (float)shootingStarRng.NextDouble() * 34f;
                float startY = 42f + (float)shootingStarRng.NextDouble() * 68f;
                shootingStarStart = new Vector2(startX, startY);
                shootingStarEnd = shootingStarStart + new Vector2(78f, -52f);
                UpdateShootingStarVisual();
            }
        }

        private void UpdateShootingStarVisual()
        {
            if (shootingStarTransform == null || shootingStarImage == null)
                return;
            float t = Mathf.Clamp01(shootingStarElapsed / Mathf.Max(0.15f, shootingStarDuration));
            shootingStarTransform.anchoredPosition = Vector2.Lerp(shootingStarStart, shootingStarEnd, t);
            float fadeIn = Mathf.InverseLerp(0f, 0.18f, t);
            float fadeOut = Mathf.InverseLerp(1f, 0.62f, t);
            float alpha = Mathf.Clamp01(fadeIn * fadeOut) * 0.9f;
            shootingStarImage.color = new Color(1f, 0.98f, 0.88f, alpha);
            shootingStarImage.enabled = alpha > 0.01f;
        }

        public void CancelShootingStar()
        {
            shootingStarActive = false;
            shootingStarElapsed = 0f;
            if (shootingStarImage != null)
                shootingStarImage.enabled = false;
        }

        private void ResetShootingStarCooldown()
        {
            double u = shootingStarRng != null ? shootingStarRng.NextDouble() : 0.5;
            nextShootingStarCooldown = Mathf.Lerp(minShootingStarCooldown, maxShootingStarCooldown, (float)u);
        }

        private static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Wrap01(float v) => v - Mathf.Floor(v);

        internal static float ForwardDelta(float from, float to) => Wrap01(Wrap01(to) - Wrap01(from));

        private static float ShortestAbsDelta(float a, float b)
        {
            float fwd = ForwardDelta(a, b);
            return Mathf.Min(fwd, 1f - fwd);
        }
    }
}
