using System;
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
                rest = hub.localRotation;
                offsets = new Vector3[gondolas.Length];
                for (int i = 0; i < offsets.Length; i++)
                    offsets[i] = gondolas[i].localPosition - hub.localPosition;
            }

            public void Sample(double seconds)
            {
                float angle = (float)(seconds % secondsPerTurn / secondsPerTurn * 360.0);
                var spin = Quaternion.AngleAxis(angle, Vector3.forward);
                hub.localRotation = rest * spin;
                // The cabins are siblings of the rotor, so only their hooks follow the rotation.
                for (int i = 0; i < offsets.Length; i++)
                    gondolas[i].localPosition = hub.localPosition + spin * offsets[i];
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
                float angle = (float)(seconds % secondsPerTurn / secondsPerTurn) * Turn;
                for (int i = 0; i < mounts.Length; i++)
                {
                    var mount = mounts[i];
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
                origin = sprite.transform.localPosition;
                scale = sprite.transform.localScale;
                alpha = sprite.color.a;
            }

            public void Sample(double seconds)
            {
                double elapsed = (seconds + phaseSeconds) / secondsPerLoop;
                float t = Mathf.Clamp01((float)(elapsed - Math.Floor(elapsed)) / activeFraction);
                sprite.transform.localPosition = origin + (Vector3)distance * t;
                sprite.transform.localScale = scale * Mathf.Lerp(1f, endScale, t);
                var color = sprite.color;
                // RGB comes from the gallery lighting controller; motion owns only the fade.
                color.a = alpha * Mathf.SmoothStep(0f, 1f, Mathf.Min(t * 5f, (1f - t) * 3f));
                sprite.color = color;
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
        private double elapsed;
        private double nextSample;

        private void OnEnable()
        {
            nextSample = 0.0;
            elapsed = 0.0;
            Sample(0.0);
        }

        private void LateUpdate()
        {
            if (galleryCamera != null && !galleryCamera.isActiveAndEnabled)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                playing = !playing;

            if (playing)
                elapsed += Time.unscaledDeltaTime;

            double now = Time.unscaledTimeAsDouble;
            if (now < nextSample)
                return;

            nextSample = now + 1.0 / Mathf.Clamp(samplesPerSecond, 12f, 60f);
            Sample(elapsed);
        }

        // The gallery capture uses precisely the same evaluation as the running scene.
        public void Sample(double seconds)
        {
            if (!cached)
            {
                foreach (var item in rotors) item.rest = item.hub.localRotation;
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
