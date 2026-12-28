using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace MeuPequenoReino.Gallery
{
    [DisallowMultipleComponent]
    public sealed class GalleryMotion : MonoBehaviour
    {
        private static readonly int MotionTime = Shader.PropertyToID("_GalleryMotionTime");
        private const float Turn = Mathf.PI * 2f;

        [Serializable]
        private sealed class Rotor
        {
            public Transform hub;
            public float degreesPerSecond = 27f;
            [NonSerialized] public Quaternion rest;

            public void Sample(double seconds)
            {
                if (hub == null) return;
                hub.localRotation = rest * Quaternion.AngleAxis(
                    (float)(seconds * degreesPerSecond % 360.0), Vector3.forward);
            }
        }

        [Serializable]
        private sealed class Wheel
        {
            public Transform hub;
            public Transform[] gondolas = Array.Empty<Transform>();
            [Min(1f)] public float secondsPerTurn = 47f;
            [NonSerialized] public Quaternion rest;
            [NonSerialized] public Vector3[] offsets;

            public void CaptureRest()
            {
                if (hub == null) return;
                rest = hub.localRotation;
                offsets = new Vector3[gondolas.Length];
                for (int i = 0; i < offsets.Length; i++)
                    if (gondolas[i] != null) offsets[i] = gondolas[i].localPosition - hub.localPosition;
            }

            public void Sample(double seconds)
            {
                if (hub == null) return;
                float angle = (float)(seconds % secondsPerTurn / secondsPerTurn * 360.0);
                var spin = Quaternion.AngleAxis(angle, Vector3.forward);
                hub.localRotation = rest * spin;
                // The cabins are siblings of the rotor, so only their hooks follow the rotation.
                for (int i = 0; i < offsets.Length; i++)
                    if (gondolas[i] != null) gondolas[i].localPosition = hub.localPosition + spin * offsets[i];
            }
        }

        [Serializable]
        private sealed class Mount
        {
            public Transform rider;
            public SpriteRenderer horse;
            public Transform upperPole;
            public SortingGroup depth;
        }

        [Serializable]
        private sealed class Carousel
        {
            public Transform center;
            public Mount[] mounts = Array.Empty<Mount>();
            [Min(1f)] public float secondsPerTurn = 17f;
            [Min(.01f)] public float radius = .68f;
            public float poleTop = 1.55f;
            [Min(.01f)] public float poleSpriteHeight = .25f;
            [Range(0f, .12f)] public float rise = .045f;

            public void Sample(double seconds)
            {
                if (center == null) return;
                float angle = (float)(seconds % secondsPerTurn / secondsPerTurn) * Turn;
                for (int i = 0; i < mounts.Length; i++)
                {
                    var mount = mounts[i];
                    if (mount.rider == null || mount.horse == null || mount.upperPole == null || mount.depth == null) continue;
                    float theta = angle + i * Turn / mounts.Length;
                    float depth = Mathf.Sin(theta);
                    float bob = Mathf.Sin(theta * 2f + i * .65f) * rise;
                    var contact = center.localPosition + new Vector3(
                        Mathf.Cos(theta) * radius, depth * radius * .5f, 0f);
                    contact.y += bob;
                    mount.rider.localPosition = contact;
                    int order = depth <= 0f
                        ? 40 + Mathf.RoundToInt(-depth * 8f)
                        : 28 - Mathf.RoundToInt(depth * 8f);
                    if (mount.depth.sortingOrder != order)
                        mount.depth.sortingOrder = order;
                    mount.horse.flipX = depth < 0f;
                    var pole = mount.upperPole.localScale;
                    pole.y = Mathf.Max(.05f, (poleTop - contact.y - mount.upperPole.localPosition.y) / poleSpriteHeight);
                    mount.upperPole.localScale = pole;
                }
            }
        }

        [Serializable]
        private sealed class Drift
        {
            public SpriteRenderer sprite;
            public Vector2 distance;
            [Min(.2f)] public float secondsPerLoop = 6f;
            public float phaseSeconds;
            [Range(.1f, 1f)] public float activeFraction = .75f;
            [Range(1f, 2f)] public float endScale = 1f;
            [NonSerialized] public Vector3 origin;
            [NonSerialized] public Vector3 scale;
            [NonSerialized] public float alpha;

            public void CaptureRest()
            {
                if (sprite == null) return;
                origin = sprite.transform.localPosition;
                scale = sprite.transform.localScale;
                alpha = sprite.color.a;
            }

            public void Sample(double seconds)
            {
                if (sprite == null) return;
                double elapsed = (seconds + phaseSeconds) / secondsPerLoop;
                float cycle = (float)(elapsed - Math.Floor(elapsed));
                if (cycle >= activeFraction)
                {
                    sprite.transform.localPosition = origin + (Vector3)distance;
                    sprite.transform.localScale = scale * endScale;
                    var hidden = sprite.color;
                    hidden.a = 0f;
                    sprite.color = hidden;
                    sprite.enabled = false;
                    return;
                }

                float t = Mathf.Clamp01(cycle / activeFraction);
                sprite.transform.localPosition = origin + (Vector3)distance * t;
                sprite.transform.localScale = scale * Mathf.Lerp(1f, endScale, t);
                float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 4f));
                float fadeOut = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - t) * 2.5f));
                float visibility = alpha * fadeIn * fadeOut;
                var color = sprite.color;
                // RGB comes from the gallery lighting controller; motion owns only the fade.
                color.a = visibility;
                sprite.color = color;
                sprite.enabled = visibility > 0.001f;
            }

            public void RestoreRest()
            {
                if (sprite == null) return;
                sprite.transform.localPosition = origin;
                sprite.transform.localScale = scale;
                var color = sprite.color;
                color.a = alpha;
                sprite.color = color;
                sprite.enabled = true;
            }
        }

        [SerializeField] private Camera galleryCamera;
        [SerializeField, Range(12f, 60f)] private float samplesPerSecond = 30f;
        [SerializeField] private bool playing = true;
        [SerializeField] private Rotor[] rotors = Array.Empty<Rotor>();
        [SerializeField] private Wheel[] wheels = Array.Empty<Wheel>();
        [SerializeField] private Carousel[] carousels = Array.Empty<Carousel>();
        [SerializeField] private Drift[] driftingSprites = Array.Empty<Drift>();

        private bool cached;
        private bool previewControls = true;
        private double elapsed;
        private double nextSample;

        public void UseInGame() => previewControls = false;

        private void OnEnable()
        {
            nextSample = 0.0;
            elapsed = 0.0;
            Sample(0.0);
        }

        private void OnDisable()
        {
            if (!cached)
                return;
            foreach (var item in driftingSprites)
                item.RestoreRest();
        }

        private void LateUpdate()
        {
            if (galleryCamera != null && !galleryCamera.isActiveAndEnabled)
                return;

            var keyboard = previewControls ? Keyboard.current : null;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                playing = !playing;

            if (playing && (!previewControls ? !GamePreferences.ReducedMotion : true))
                elapsed += Time.unscaledDeltaTime;

            double now = Time.unscaledTimeAsDouble;
            if (now < nextSample)
                return;

            nextSample = now + 1.0 / Mathf.Clamp(samplesPerSecond, 12f, 60f);
            Sample(elapsed);
        }

#if UNITY_EDITOR
        public bool TryGetWheelBounds(Transform selection, out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (var wheel in wheels)
            {
                if (wheel.hub == null || !wheel.hub.IsChildOf(selection)) continue;
                var hub = wheel.hub.position;
                float radius = 0;
                foreach (var gondola in wheel.gondolas)
                {
                    if (gondola == null) continue;
                    foreach (var sprite in gondola.GetComponentsInChildren<SpriteRenderer>(true))
                        radius = Mathf.Max(radius, Vector2.Distance(hub, sprite.bounds.center) +
                            ((Vector2)sprite.bounds.extents).magnitude);
                }
                if (radius <= 0) continue;
                var swept = new Bounds(hub, new Vector3(2 * radius, 2 * radius, 0));
                if (found) bounds.Encapsulate(swept);
                else bounds = swept;
                found = true;
            }
            return found;
        }

        public void BindCopy(Transform source, Transform instance)
        {
            Transform Remap(Transform part)
            {
                if (part == null || !part.IsChildOf(source)) return null;
                if (part == source) return instance;
                var parent = Remap(part.parent);
                return parent != null ? parent.Find(part.name) : null;
            }

            var nextRotors = new List<Rotor>(rotors);
            foreach (var rotor in rotors)
                if (Remap(rotor.hub) is { } hub)
                    nextRotors.Add(new Rotor { hub = hub, degreesPerSecond = rotor.degreesPerSecond });
            rotors = nextRotors.ToArray();

            var nextWheels = new List<Wheel>(wheels);
            foreach (var wheel in wheels)
            {
                var hub = Remap(wheel.hub);
                if (hub == null) continue;
                var gondolas = Array.ConvertAll(wheel.gondolas, Remap);
                if (Array.Exists(gondolas, gondola => gondola == null)) continue;
                nextWheels.Add(new Wheel { hub = hub, gondolas = gondolas, secondsPerTurn = wheel.secondsPerTurn });
            }
            wheels = nextWheels.ToArray();

            var nextCarousels = new List<Carousel>(carousels);
            foreach (var carousel in carousels)
            {
                var center = Remap(carousel.center);
                if (center == null) continue;
                var mounts = Array.ConvertAll(carousel.mounts, mount => new Mount
                {
                    rider = Remap(mount.rider),
                    horse = Remap(mount.horse != null ? mount.horse.transform : null)?.GetComponent<SpriteRenderer>(),
                    upperPole = Remap(mount.upperPole),
                    depth = Remap(mount.depth != null ? mount.depth.transform : null)?.GetComponent<SortingGroup>()
                });
                if (Array.Exists(mounts, mount => mount.rider == null || mount.horse == null ||
                    mount.upperPole == null || mount.depth == null)) continue;
                nextCarousels.Add(new Carousel
                {
                    center = center, mounts = mounts, secondsPerTurn = carousel.secondsPerTurn,
                    radius = carousel.radius, poleTop = carousel.poleTop,
                    poleSpriteHeight = carousel.poleSpriteHeight, rise = carousel.rise
                });
            }
            carousels = nextCarousels.ToArray();

            var nextDrifts = new List<Drift>(driftingSprites);
            foreach (var drift in driftingSprites)
            {
                var sprite = Remap(drift.sprite != null ? drift.sprite.transform : null)?.GetComponent<SpriteRenderer>();
                if (sprite == null) continue;
                nextDrifts.Add(new Drift
                {
                    sprite = sprite, distance = drift.distance, secondsPerLoop = drift.secondsPerLoop,
                    phaseSeconds = drift.phaseSeconds, activeFraction = drift.activeFraction, endScale = drift.endScale
                });
            }
            driftingSprites = nextDrifts.ToArray();
        }
#endif

        // The gallery capture uses precisely the same evaluation as the running scene.
        public void Sample(double seconds)
        {
            if (!cached)
            {
                foreach (var item in rotors)
                    if (item.hub != null) item.rest = item.hub.localRotation;
                foreach (var item in wheels) item.CaptureRest();
                foreach (var item in driftingSprites) item.CaptureRest();
                cached = true;
            }

            Shader.SetGlobalFloat(MotionTime, (float)seconds);
            foreach (var item in rotors) item.Sample(seconds);
            foreach (var item in wheels) item.Sample(seconds);
            foreach (var item in carousels) item.Sample(seconds);
            foreach (var item in driftingSprites) item.Sample(seconds);
        }
    }
}
