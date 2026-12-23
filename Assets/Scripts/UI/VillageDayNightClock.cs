using MeuPequenoReino.Gallery;
using UnityEngine;

namespace MeuPequenoReino
{
    /// <summary>
    /// Visual pixel-art day/night clock synchronized directly to GalleryLightingCycle.
    /// Performs no independent time simulation and displays no numeric hours or text.
    /// </summary>
    public sealed class VillageDayNightClock : MonoBehaviour
    {
        [SerializeField] private RectTransform skyWheel;
        [SerializeField] private RectTransform sun;
        [SerializeField] private RectTransform moon;
        [SerializeField] private Vector2 orbitCenter = new(0f, -6f);
        [SerializeField, Min(4f)] private float orbitRadius = 26f;

        private GalleryLightingCycle source;
        private float lastCyclePosition = -1f;

        public float SynchronizedCyclePosition { get; private set; }

        public void Bind(GalleryLightingCycle lighting)
        {
            source = lighting;
            lastCyclePosition = -1f;
            if (source != null)
                ApplyCyclePosition(source.SampleCurrentCyclePosition());
        }

        private void LateUpdate()
        {
            if (source == null)
                return;
            float position = source.SampleCurrentCyclePosition();
            if (Mathf.Abs(position - lastCyclePosition) > 0.0002f)
                ApplyCyclePosition(position);
        }

        public void ApplyCyclePosition(float cyclePosition)
        {
            float normalized = cyclePosition - Mathf.Floor(cyclePosition);
            lastCyclePosition = normalized;
            SynchronizedCyclePosition = normalized;

            // GalleryLightingCycle periods: 0.00 Dawn, 0.25 Afternoon, 0.50 Sunset, 0.75 Night.
            // Sky wheel art has Afternoon at top (12h), Sunset at right (3h), Night at bottom (6h), Dawn at left (9h).
            float deltaFromAfternoon = normalized - 0.25f;
            if (skyWheel != null)
                skyWheel.localEulerAngles = new Vector3(0f, 0f, deltaFromAfternoon * 360f);

            // Sun rises on the left at Dawn (180 deg), peaks at top at Afternoon (90 deg),
            // sets on the right at Sunset (0 deg), and hides behind the horizon plate at Night (-90 deg).
            float sunDeg = 90f - deltaFromAfternoon * 360f;
            float moonDeg = sunDeg + 180f;

            PositionOrb(sun, sunDeg);
            PositionOrb(moon, moonDeg);
        }

        private void PositionOrb(RectTransform orb, float angleDegrees)
        {
            if (orb == null)
                return;
            float rad = angleDegrees * Mathf.Deg2Rad;
            orb.anchoredPosition = orbitCenter + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * orbitRadius;
            orb.localRotation = Quaternion.identity;
        }
    }
}
