using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Reusable responsive spotlight overlay for guided tutorial steps.
    /// Darkens irrelevant screen regions while preserving 100% original target brightness through
    /// a smooth transparent opening, blocks irrelevant pointer clicks via ICanvasRaycastFilter,
    /// and is strictly inactive during all experimental trials.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class TutorialSpotlightOverlay : MonoBehaviour, ICanvasRaycastFilter
    {
        public enum HoleShape
        {
            Ellipse = 0,
            RoundedRect = 1
        }

        [Header("Aparência e transição suave")]
        public Material spotlightMaterialTemplate;
        public Color overlayColor = new Color(0.04f, 0.06f, 0.11f, 0.72f);
        public float transitionSpeed = 7.5f;
        public float edgeFeather = 0.020f;
        public float cornerRadius = 0.028f;

        private static readonly int PropHoleCenter = Shader.PropertyToID("_HoleCenter");
        private static readonly int PropHoleRadii = Shader.PropertyToID("_HoleRadii");
        private static readonly int PropFeather = Shader.PropertyToID("_Feather");
        private static readonly int PropShapeMode = Shader.PropertyToID("_ShapeMode");
        private static readonly int PropCornerRadius = Shader.PropertyToID("_CornerRadius");
        private static readonly int PropAspect = Shader.PropertyToID("_Aspect");

        private Image overlayImage;
        private Material runtimeMaterial;
        private RectTransform overlayRect;
        private readonly Vector3[] cornerBuffer = new Vector3[4];

        private RectTransform primaryTarget;
        private RectTransform secondaryTarget;
        private RectTransform tertiaryTarget;
        private RectTransform interactiveTarget;
        private RectTransform alwaysAllowedTarget;
        private Vector2 paddingPixels = new Vector2(28f, 24f);
        private float targetAlpha;
        private float currentAlpha;
        private float targetShapeMode;
        private float currentShapeMode;
        private Vector2 currentCenter = new Vector2(0.5f, 0.5f);
        private Vector2 currentRadii = new Vector2(0.22f, 0.28f);
        private bool hasPositioned;

        public bool IsSpotlightVisible => gameObject.activeSelf && (targetAlpha > 0.01f || currentAlpha > 0.01f);
        public RectTransform CurrentPrimaryTarget => primaryTarget;
        public RectTransform CurrentSecondaryTarget => secondaryTarget;
        public RectTransform CurrentInteractiveTarget => interactiveTarget;
        public Vector2 CurrentCenterUV => currentCenter;
        public Vector2 CurrentRadiiUV => currentRadii;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (overlayImage == null)
                overlayImage = GetComponent<Image>();
            if (overlayRect == null)
                overlayRect = (RectTransform)transform;
            if (runtimeMaterial == null && overlayImage != null)
            {
                if (spotlightMaterialTemplate != null)
                {
                    runtimeMaterial = new Material(spotlightMaterialTemplate);
                }
                else
                {
                    var shader = Shader.Find("MeuPequenoReino/TutorialSpotlight");
                    if (shader != null)
                        runtimeMaterial = new Material(shader);
                }

                if (runtimeMaterial != null)
                {
                    overlayImage.material = runtimeMaterial;
                    overlayImage.color = Color.white;
                }
            }
        }

        private void OnDestroy()
        {
            if (runtimeMaterial != null)
            {
                if (Application.isPlaying)
                    Destroy(runtimeMaterial);
                else
                    DestroyImmediate(runtimeMaterial);
                runtimeMaterial = null;
            }
        }

        /// <summary>
        /// Highlights a single RectTransform target with an elliptical or rounded-rectangle opening.
        /// </summary>
        public void FocusTarget(
            RectTransform target,
            HoleShape shape = HoleShape.Ellipse,
            Vector2? extraPadding = null,
            RectTransform allowedClickTarget = null,
            bool snap = false)
        {
            EnsureInitialized();
            primaryTarget = target;
            secondaryTarget = null;
            tertiaryTarget = null;
            interactiveTarget = allowedClickTarget;
            paddingPixels = extraPadding ?? new Vector2(30f, 26f);
            targetShapeMode = shape == HoleShape.RoundedRect ? 1f : 0f;
            targetAlpha = overlayColor.a;
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
            if (overlayImage != null)
                overlayImage.raycastTarget = true;

            if (snap || !hasPositioned)
            {
                if (ComputeTargetBoundsUV(out var center, out var radii))
                {
                    currentCenter = center;
                    currentRadii = radii;
                    hasPositioned = true;
                }
                currentShapeMode = targetShapeMode;
                if (snap)
                    currentAlpha = targetAlpha;
            }
            ApplyShaderProperties();
        }

        /// <summary>
        /// Highlights the combined area of two RectTransform targets (e.g. comparing Reference and Candidate).
        /// </summary>
        public void FocusTargets(
            RectTransform first,
            RectTransform second,
            HoleShape shape = HoleShape.RoundedRect,
            Vector2? extraPadding = null,
            bool snap = false)
        {
            FocusTargets(first, second, null, shape, extraPadding, snap);
        }

        /// <summary>
        /// Highlights the combined area of up to three RectTransform targets (e.g. Reference, Candidate, and Candidate-anchored Thought Bubble)
        /// without illuminating unrelated background elements such as the doorway.
        /// </summary>
        public void FocusTargets(
            RectTransform first,
            RectTransform second,
            RectTransform third,
            HoleShape shape = HoleShape.RoundedRect,
            Vector2? extraPadding = null,
            bool snap = false)
        {
            EnsureInitialized();
            primaryTarget = first;
            secondaryTarget = second;
            tertiaryTarget = third;
            interactiveTarget = null;
            paddingPixels = extraPadding ?? new Vector2(32f, 26f);
            targetShapeMode = shape == HoleShape.RoundedRect ? 1f : 0f;
            targetAlpha = overlayColor.a;
            if (!gameObject.activeSelf)
                gameObject.SetActive(true);
            if (overlayImage != null)
                overlayImage.raycastTarget = true;

            if (snap || !hasPositioned)
            {
                if (ComputeTargetBoundsUV(out var center, out var radii))
                {
                    currentCenter = center;
                    currentRadii = radii;
                    hasPositioned = true;
                }
                currentShapeMode = targetShapeMode;
                if (snap)
                    currentAlpha = targetAlpha;
            }
            ApplyShaderProperties();
        }

        public void HideImmediate()
        {
            EnsureInitialized();
            primaryTarget = null;
            secondaryTarget = null;
            tertiaryTarget = null;
            interactiveTarget = null;
            targetAlpha = 0f;
            currentAlpha = 0f;
            hasPositioned = false;
            if (overlayImage != null)
                overlayImage.raycastTarget = false;
            ApplyShaderProperties();
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (overlayRect == null)
                return;

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            float blend = 1f - Mathf.Exp(-Mathf.Max(1f, transitionSpeed) * dt);

            if (ComputeTargetBoundsUV(out var goalCenter, out var goalRadii))
            {
                if (!hasPositioned)
                {
                    currentCenter = goalCenter;
                    currentRadii = goalRadii;
                    hasPositioned = true;
                }
                else
                {
                    currentCenter = Vector2.Lerp(currentCenter, goalCenter, blend);
                    currentRadii = Vector2.Lerp(currentRadii, goalRadii, blend);
                }
            }

            currentAlpha = Mathf.Lerp(currentAlpha, targetAlpha, blend);
            currentShapeMode = Mathf.Lerp(currentShapeMode, targetShapeMode, blend);
            ApplyShaderProperties();
        }

        public void SetAlwaysAllowedTarget(RectTransform target)
        {
            alwaysAllowedTarget = target;
        }

        public bool IsRaycastLocationValid(Vector2 sp, Camera eventCamera)
        {
            if (!gameObject.activeInHierarchy || targetAlpha <= 0.01f)
                return false;

            // Always allow interaction with persistent tutorial accessibility controls (e.g. Skip button).
            if (alwaysAllowedTarget != null && alwaysAllowedTarget.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(alwaysAllowedTarget, sp, eventCamera))
            {
                return false;
            }

            // Allow pointer interaction ONLY inside the explicitly permitted target control.
            if (interactiveTarget != null && interactiveTarget.gameObject.activeInHierarchy &&
                RectTransformUtility.RectangleContainsScreenPoint(interactiveTarget, sp, eventCamera))
            {
                return false;
            }

            // Block all other clicks across the screen during guided steps.
            return true;
        }

        private bool ComputeTargetBoundsUV(out Vector2 centerUV, out Vector2 radiiUV)
        {
            centerUV = currentCenter;
            radiiUV = currentRadii;
            if (overlayRect == null || primaryTarget == null)
                return false;

            Rect rect = overlayRect.rect;
            if (rect.width <= 1f || rect.height <= 1f)
                return false;

            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            AccumulateTarget(primaryTarget, ref min, ref max);
            if (secondaryTarget != null)
                AccumulateTarget(secondaryTarget, ref min, ref max);
            if (tertiaryTarget != null)
                AccumulateTarget(tertiaryTarget, ref min, ref max);

            if (min.x > max.x || min.y > max.y)
                return false;

            min -= paddingPixels;
            max += paddingPixels;

            float minU = (min.x - rect.xMin) / rect.width;
            float maxU = (max.x - rect.xMin) / rect.width;
            float minV = (min.y - rect.yMin) / rect.height;
            float maxV = (max.y - rect.yMin) / rect.height;

            centerUV = new Vector2((minU + maxU) * 0.5f, (minV + maxV) * 0.5f);
            radiiUV = new Vector2(Mathf.Max(0.02f, (maxU - minU) * 0.5f), Mathf.Max(0.02f, (maxV - minV) * 0.5f));
            return true;
        }

        private void AccumulateTarget(RectTransform target, ref Vector2 min, ref Vector2 max)
        {
            target.GetWorldCorners(cornerBuffer);
            for (int i = 0; i < 4; i++)
            {
                Vector3 local = overlayRect.InverseTransformPoint(cornerBuffer[i]);
                if (local.x < min.x) min.x = local.x;
                if (local.y < min.y) min.y = local.y;
                if (local.x > max.x) max.x = local.x;
                if (local.y > max.y) max.y = local.y;
            }
        }

        private void ApplyShaderProperties()
        {
            if (overlayImage == null)
                return;

            Color c = overlayColor;
            c.a = currentAlpha;
            overlayImage.color = c;

            if (runtimeMaterial == null)
                return;

            float aspect = overlayRect != null && overlayRect.rect.height > 1f
                ? overlayRect.rect.width / overlayRect.rect.height
                : 16f / 9f;

            runtimeMaterial.SetVector(PropHoleCenter, new Vector4(currentCenter.x, currentCenter.y, 0f, 0f));
            runtimeMaterial.SetVector(PropHoleRadii, new Vector4(currentRadii.x, currentRadii.y, 0f, 0f));
            runtimeMaterial.SetFloat(PropFeather, edgeFeather);
            runtimeMaterial.SetFloat(PropShapeMode, currentShapeMode);
            runtimeMaterial.SetFloat(PropCornerRadius, cornerRadius);
            runtimeMaterial.SetFloat(PropAspect, aspect);
        }
    }
}
