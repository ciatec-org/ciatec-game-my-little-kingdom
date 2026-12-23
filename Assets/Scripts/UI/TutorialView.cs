using MeuPequenoReino.Gallery;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class TutorialView : MonoBehaviour, IMoveHandler
    {
        const float StimulusHeightRatio = .37f;
        const float MaxStimulusSize = 444f;

        [Header("Introdução narrativa opcional (Tela 1)")]
        public NarrativeIntroView narrativeIntro;

        [Header("Navegação e controles")]
        public Button nextButton;
        public Button backButton;
        public Button skipButton;
        public Button servesButton;
        public Button rejectsButton;

        [Header("Personagem e apresentação de estímulos")]
        public CharacterPortrait portrait;
        public TrialVillagerQueueView villagerQueue;
        public ModelPresentation reference;
        public ModelPresentation candidate;
        public RectTransform referenceFocusFrame;
        public RectTransform candidateFocusFrame;

        [Header("Símbolos visuais, spotlight e ambiente")]
        public Image resultSymbolImage;
        public Sprite checkmarkSprite;
        public Sprite cancelCrossSprite;
        public Sprite retryFeedbackSprite;
        public Image candidatePanel;
        public TutorialSpotlightOverlay spotlight;
        public TrialEnvironmentController environment;
        public VillageCursorController cursorController;

        [Header("Reforço de rotação mental e demonstrações de entrada (somente tutorial guiado)")]
        public GameObject thoughtBubbleRoot;
        public RectTransform thoughtBubbleRect;
        public CanvasGroup thoughtBubbleCanvasGroup;
        public RectTransform thoughtBubbleCloudBody;
        public Image thoughtBubbleCompactImage;
        public Image thoughtBubbleWideImage;
        public RectTransform thoughtBubbleTailRect;
        public ModelPresentation thoughtBubbleReference;
        public CanvasGroup thoughtBubbleReferenceGroup;
        public ModelPresentation thoughtBubbleCandidate;
        public Image thoughtBubbleResultIcon;
        public float thoughtBubbleCompactWidth = 268f;
        public float thoughtBubbleExpandedWidth = 440f;
        public float thoughtBubbleCloudHeight = 178f;
        public float thoughtBubbleTailOverlapHeight = 28f;
        public float thoughtBubbleComparisonModelOffsetX = 128f;
        public float thoughtBubbleCompactTailX = 92f;
        public float thoughtBubbleExpandedTailX = 132f;
        public RectTransform stimuliRowRect;
        public CanvasGroup stimuliRowCanvasGroup;
        public TutorialInputDemoOverlay inputDemoOverlay;

        private Button restrictedGuidedButton;
        private int lastHandledMoveFrame = -1;
        private float thoughtBubbleExpandProgress;

        public bool IsThoughtBubbleVisible => thoughtBubbleRoot != null && thoughtBubbleRoot.activeInHierarchy;
        public float ThoughtBubbleAlpha => thoughtBubbleCanvasGroup != null ? thoughtBubbleCanvasGroup.alpha : (IsThoughtBubbleVisible ? 1f : 0f);
        public float ThoughtBubbleExpandProgress => thoughtBubbleExpandProgress;
        public bool IsThoughtBubbleReferenceVisible => thoughtBubbleReference != null && thoughtBubbleReference.gameObject.activeInHierarchy;
        public bool IsThoughtBubbleResultVisible => thoughtBubbleResultIcon != null && thoughtBubbleResultIcon.enabled;
        public Sprite CurrentThoughtBubbleResultSprite => thoughtBubbleResultIcon != null && thoughtBubbleResultIcon.enabled ? thoughtBubbleResultIcon.sprite : null;
        public float StimuliRevealAlpha => stimuliRowCanvasGroup != null
            ? stimuliRowCanvasGroup.alpha
            : (stimuliRowRect == null || stimuliRowRect.gameObject.activeSelf ? 1f : 0f);
        public bool IsInputDemoVisible => inputDemoOverlay != null && inputDemoOverlay.IsActive;

        void Awake()
        {
            if (servesButton is AccessibleButton serves)
                serves.MoveOverride = MoveFromButton;
            if (rejectsButton is AccessibleButton rejects)
                rejects.MoveOverride = MoveFromButton;
            if (nextButton is AccessibleButton next)
                next.MoveOverride = MoveFromButton;
            if (skipButton is AccessibleButton skip)
                skip.MoveOverride = MoveFromButton;
            if (spotlight != null && skipButton != null)
                spotlight.SetAlwaysAllowedTarget((RectTransform)skipButton.transform);
        }

        void OnEnable() => ResizeStimuli();

        void OnRectTransformDimensionsChange()
        {
            ResizeStimuli();
            if (IsThoughtBubbleVisible)
                PositionThoughtBubbleRelativeToCandidate();
        }

        void LateUpdate()
        {
            if (!gameObject.activeInHierarchy)
                return;
            if (narrativeIntro != null && narrativeIntro.gameObject.activeInHierarchy)
                return;

            bool hasActiveControl = CanSelect(nextButton) || CanSelect(servesButton) || CanSelect(rejectsButton) || CanSelect(skipButton);
            if (!hasActiveControl)
                return;

            UIKeyboardNavigator.ProcessFallbackInput(
                gameObject,
                lastHandledMoveFrame,
                dir => HandleKeyboardMove(dir),
                btn =>
                {
                    if (btn == skipButton && CanSelect(skipButton))
                        return true;
                    if (restrictedGuidedButton != null)
                        return btn == restrictedGuidedButton;
                    return btn == nextButton || btn == servesButton || btn == rejectsButton;
                });
        }

        void ResizeStimuli()
        {
            if (reference == null || candidate == null || reference.surface == null || candidate.surface == null)
                return;

            float height = ((RectTransform)transform).rect.height;
            if (height <= 0f)
                return;

            var size = Vector2.one * Mathf.Min(height * StimulusHeightRatio, MaxStimulusSize);
            reference.surface.rectTransform.sizeDelta = size;
            candidate.surface.rectTransform.sizeDelta = size;
        }

        public void BindEnvironment(GalleryLightingCycle lighting) =>
            environment?.Bind(lighting, null);

        public void SyncEnvironmentImmediate() =>
            environment?.SyncImmediateToAuthoritative();

        public void SetSkipButtonAvailable(bool available)
        {
            if (skipButton == null)
                return;

            skipButton.gameObject.SetActive(available);
            skipButton.interactable = available;
            if (spotlight != null)
                spotlight.SetAlwaysAllowedTarget(available ? (RectTransform)skipButton.transform : null);
            if (!available)
                (skipButton as AccessibleButton)?.CancelPointerPress();
        }

        public void SetAdvanceButtonAvailable(bool available, bool selectWhenShown = false)
        {
            if (nextButton == null)
                return;

            nextButton.gameObject.SetActive(available);
            nextButton.interactable = available;
            if (!available)
                (nextButton as AccessibleButton)?.CancelPointerPress();
            else if (selectWhenShown && EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = true;
                nextButton.Select();
            }
        }

        public void ShowResultSymbol(bool? isMatch)
        {
            if (resultSymbolImage == null)
                return;

            if (!isMatch.HasValue)
            {
                resultSymbolImage.enabled = false;
                return;
            }

            resultSymbolImage.sprite = isMatch.Value ? checkmarkSprite : cancelCrossSprite;
            resultSymbolImage.color = Color.white;
            resultSymbolImage.enabled = resultSymbolImage.sprite != null;
        }

        public void ShowPracticeRetrySymbol()
        {
            if (resultSymbolImage == null)
                return;
            resultSymbolImage.sprite = retryFeedbackSprite;
            resultSymbolImage.color = Color.white;
            resultSymbolImage.enabled = resultSymbolImage.sprite != null;
        }

        public void SetResponseButtons(bool rejectsEnabled, bool servesEnabled, Button guidedExclusiveTarget = null)
        {
            restrictedGuidedButton = guidedExclusiveTarget;

            if (rejectsButton != null)
            {
                rejectsButton.interactable = rejectsEnabled;
                if (!rejectsEnabled)
                    (rejectsButton as AccessibleButton)?.CancelPointerPress();
            }

            if (servesButton != null)
            {
                servesButton.interactable = servesEnabled;
                if (!servesEnabled)
                    (servesButton as AccessibleButton)?.CancelPointerPress();
            }

            if (EventSystem.current == null)
                return;

            if (guidedExclusiveTarget != null && guidedExclusiveTarget.IsActive() && guidedExclusiveTarget.IsInteractable())
            {
                EventSystem.current.sendNavigationEvents = true;
                guidedExclusiveTarget.Select();
            }
            else if (rejectsEnabled && servesEnabled)
            {
                EventSystem.current.sendNavigationEvents = true;
                EventSystem.current.SetSelectedGameObject(gameObject);
            }
            else
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void HideSpotlightImmediate()
        {
            if (spotlight != null)
                spotlight.HideImmediate();
            HideGuidedThoughtBubbleImmediate();
            StopGuidedInputDemoImmediate();
        }

        public void SetStimuliRevealAlpha(float alpha, bool visible)
        {
            if (stimuliRowRect != null)
            {
                if (stimuliRowRect.gameObject.activeSelf != visible)
                    stimuliRowRect.gameObject.SetActive(visible);

                if (stimuliRowCanvasGroup == null)
                    stimuliRowCanvasGroup = stimuliRowRect.GetComponent<CanvasGroup>();
                if (stimuliRowCanvasGroup == null && visible && alpha < 0.999f)
                    stimuliRowCanvasGroup = stimuliRowRect.gameObject.AddComponent<CanvasGroup>();
            }

            if (stimuliRowCanvasGroup != null)
                stimuliRowCanvasGroup.alpha = visible ? Mathf.Clamp01(alpha) : 0f;
        }

        public void ShowGuidedThoughtBubble(TrialModel model, bool mirrored, Quaternion initialPose, float initialAlpha = 1f)
        {
            if (model == null)
                return;
            ShowGuidedThoughtBubble(mirrored ? model.mirroredMesh : model.referenceMesh, model.framingRadius, initialPose, initialAlpha);
        }

        public void ShowGuidedThoughtBubble(Mesh candidateMesh, float framingRadius, Quaternion initialPose, float initialAlpha = 1f)
        {
            if (thoughtBubbleRoot == null || thoughtBubbleCandidate == null || candidateMesh == null)
                return;

            thoughtBubbleRoot.SetActive(true);
            thoughtBubbleCandidate.gameObject.SetActive(true);
            thoughtBubbleCandidate.Present(candidateMesh, framingRadius, initialPose);
            if (thoughtBubbleReference != null)
                thoughtBubbleReference.gameObject.SetActive(false);
            if (thoughtBubbleReferenceGroup != null)
                thoughtBubbleReferenceGroup.alpha = 0f;
            if (thoughtBubbleResultIcon != null)
            {
                thoughtBubbleResultIcon.enabled = false;
                thoughtBubbleResultIcon.color = Color.white;
            }
            SetGuidedThoughtBubbleExpansion(0f);
            SetGuidedThoughtBubbleAlpha(initialAlpha);
            PositionThoughtBubbleRelativeToCandidate();
        }

        public void SetGuidedThoughtBubbleAlpha(float alpha)
        {
            if (thoughtBubbleCanvasGroup != null)
                thoughtBubbleCanvasGroup.alpha = Mathf.Clamp01(alpha);
        }

        /// <summary>
        /// Activates the exact imagined reference model (proper non-mirrored geometry at Quaternion.identity)
        /// inside the left side of the expanded thought bubble for side-by-side mental comparison.
        /// </summary>
        public void PrepareGuidedThoughtComparisonReference(TrialModel referenceModel)
        {
            if (referenceModel == null)
                return;
            PrepareGuidedThoughtComparisonReference(referenceModel.referenceMesh, referenceModel.framingRadius, Quaternion.identity);
        }

        public void PrepareGuidedThoughtComparisonReference(Mesh referenceMesh, float framingRadius, Quaternion referencePose)
        {
            if (thoughtBubbleReference == null || referenceMesh == null)
                return;

            thoughtBubbleReference.gameObject.SetActive(true);
            thoughtBubbleReference.Present(referenceMesh, framingRadius, referencePose);
            if (thoughtBubbleReferenceGroup != null)
                thoughtBubbleReferenceGroup.alpha = 0f;
        }

        /// <summary>
        /// Smoothly morphs the thought bubble between compact single-model mode (0) and expanded
        /// side-by-side mental comparison mode (1) while keeping both models centered inside CloudBody
        /// (excluding the decorative tail) and keeping the right-pointing tail crisp and unstretched.
        /// </summary>
        public void SetGuidedThoughtBubbleExpansion(float progress01)
        {
            float p = Mathf.Clamp01(progress01);
            thoughtBubbleExpandProgress = p;
            float eased = p * p * (3f - 2f * p);

            float width = Mathf.Lerp(thoughtBubbleCompactWidth, thoughtBubbleExpandedWidth, eased);
            float totalH = thoughtBubbleCloudHeight + thoughtBubbleTailOverlapHeight;

            if (thoughtBubbleRect != null && thoughtBubbleCloudBody != null)
            {
                thoughtBubbleRect.sizeDelta = new Vector2(width, totalH);
                thoughtBubbleCloudBody.sizeDelta = new Vector2(width, thoughtBubbleCloudHeight);
            }

            if (thoughtBubbleCompactImage != null)
                thoughtBubbleCompactImage.color = new Color(1f, 1f, 1f, 1f - eased);
            if (thoughtBubbleWideImage != null)
            {
                thoughtBubbleWideImage.enabled = eased > 0.001f;
                thoughtBubbleWideImage.color = new Color(1f, 1f, 1f, eased);
            }

            if (thoughtBubbleTailRect != null)
            {
                float tailX = Mathf.Lerp(thoughtBubbleCompactTailX, thoughtBubbleExpandedTailX, eased);
                thoughtBubbleTailRect.anchoredPosition = new Vector2(tailX, -(thoughtBubbleCloudHeight - 6f));
            }

            if (thoughtBubbleCandidate != null && thoughtBubbleCloudBody != null)
            {
                var candRt = thoughtBubbleCandidate.GetComponent<RectTransform>();
                if (candRt != null)
                    candRt.anchoredPosition = new Vector2(Mathf.Lerp(0f, thoughtBubbleComparisonModelOffsetX, eased), 0f);
            }

            if (thoughtBubbleReference != null && thoughtBubbleCloudBody != null)
            {
                var refRt = thoughtBubbleReference.GetComponent<RectTransform>();
                if (refRt != null)
                    refRt.anchoredPosition = new Vector2(-thoughtBubbleComparisonModelOffsetX, 0f);
            }

            if (thoughtBubbleReferenceGroup != null)
                thoughtBubbleReferenceGroup.alpha = Mathf.InverseLerp(0.25f, 1f, eased);

            if (thoughtBubbleResultIcon != null && thoughtBubbleCloudBody != null)
                thoughtBubbleResultIcon.rectTransform.anchoredPosition = Vector2.zero;

            if (IsThoughtBubbleVisible)
                PositionThoughtBubbleRelativeToCandidate();
        }

        /// <summary>
        /// Places the guided thought bubble in the upper-central region above the combined MODELO + PEÇA
        /// presentation area using responsive bounds derived directly from the stationary stimulus panels,
        /// without ever moving or scaling StimuliRow. Its bottom-right tail points unambiguously toward PEÇA.
        /// </summary>
        public void PositionThoughtBubbleRelativeToCandidate()
        {
            if (thoughtBubbleRect == null)
                return;

            RectTransform refTarget = referenceFocusFrame != null
                ? referenceFocusFrame
                : (reference != null && reference.surface != null ? reference.surface.rectTransform : null);
            RectTransform candTarget = candidateFocusFrame != null
                ? candidateFocusFrame
                : (candidate != null && candidate.surface != null ? candidate.surface.rectTransform : null);
            var parentRect = thoughtBubbleRect.parent as RectTransform;
            if (candTarget == null || parentRect == null)
                return;

            Canvas.ForceUpdateCanvases();
            Vector3[] candCorners = new Vector3[4];
            candTarget.GetWorldCorners(candCorners);
            Vector3 candTopLeft = parentRect.InverseTransformPoint(candCorners[1]);
            Vector3 candTopRight = parentRect.InverseTransformPoint(candCorners[2]);

            float combinedLeft = candTopLeft.x;
            float combinedRight = candTopRight.x;
            float panelsTopY = Mathf.Max(candTopLeft.y, candTopRight.y);

            if (refTarget != null)
            {
                Vector3[] refCorners = new Vector3[4];
                refTarget.GetWorldCorners(refCorners);
                Vector3 refTopLeft = parentRect.InverseTransformPoint(refCorners[1]);
                Vector3 refTopRight = parentRect.InverseTransformPoint(refCorners[2]);
                combinedLeft = Mathf.Min(combinedLeft, refTopLeft.x);
                combinedRight = Mathf.Max(combinedRight, refTopRight.x);
                panelsTopY = Mathf.Max(panelsTopY, Mathf.Max(refTopLeft.y, refTopRight.y));
            }

            float bubbleW = thoughtBubbleRect.sizeDelta.x > 1f ? thoughtBubbleRect.sizeDelta.x : thoughtBubbleRect.rect.width;
            float bubbleH = thoughtBubbleRect.sizeDelta.y > 1f ? thoughtBubbleRect.sizeDelta.y : thoughtBubbleRect.rect.height;
            Rect pRect = parentRect.rect;

            // Horizontally centered over the combined reference + candidate area; stays cleanly above both
            // physical 3D polycubes at all resolutions (1024x768 .. 1920x1080) without moving StimuliRow.
            float targetX = (combinedLeft + combinedRight) * 0.5f;
            float headroom = pRect.yMax - panelsTopY;
            float idealBottomY = headroom >= bubbleH + 10f
                ? panelsTopY + 4f
                : panelsTopY - Mathf.Max(0f, bubbleH - headroom + 6f);
            float targetY = idealBottomY + bubbleH * 0.5f;

            if (pRect.width > bubbleW + 16f)
                targetX = Mathf.Clamp(targetX, pRect.xMin + bubbleW * 0.5f + 12f, pRect.xMax - bubbleW * 0.5f - 12f);
            if (pRect.height > bubbleH + 8f)
                targetY = Mathf.Clamp(targetY, pRect.yMin + bubbleH * 0.5f + 12f, pRect.yMax - bubbleH * 0.5f - 4f);

            thoughtBubbleRect.anchorMin = new Vector2(0.5f, 0.5f);
            thoughtBubbleRect.anchorMax = new Vector2(0.5f, 0.5f);
            thoughtBubbleRect.anchoredPosition = new Vector2(targetX, targetY);
        }

        public void SetGuidedThoughtBubblePose(Quaternion pose)
        {
            if (thoughtBubbleCandidate != null && thoughtBubbleRoot != null && thoughtBubbleRoot.activeInHierarchy)
                thoughtBubbleCandidate.SetPose(pose);
        }

        public void ShowGuidedThoughtResult(bool? isMatch, float alpha = 1f)
        {
            if (thoughtBubbleResultIcon == null)
            {
                ShowResultSymbol(isMatch);
                return;
            }

            if (!isMatch.HasValue)
            {
                thoughtBubbleResultIcon.enabled = false;
                return;
            }

            thoughtBubbleResultIcon.sprite = isMatch.Value ? checkmarkSprite : cancelCrossSprite;
            thoughtBubbleResultIcon.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            thoughtBubbleResultIcon.enabled = thoughtBubbleResultIcon.sprite != null;
        }

        public void HideGuidedThoughtBubbleImmediate()
        {
            if (thoughtBubbleResultIcon != null)
            {
                thoughtBubbleResultIcon.enabled = false;
                thoughtBubbleResultIcon.color = Color.white;
            }
            if (thoughtBubbleReference != null)
                thoughtBubbleReference.gameObject.SetActive(false);
            if (thoughtBubbleReferenceGroup != null)
                thoughtBubbleReferenceGroup.alpha = 0f;
            if (thoughtBubbleCandidate != null)
                thoughtBubbleCandidate.gameObject.SetActive(false);
            if (thoughtBubbleRoot != null)
                thoughtBubbleRoot.SetActive(false);
            if (thoughtBubbleCanvasGroup != null)
                thoughtBubbleCanvasGroup.alpha = 1f;
            SetGuidedThoughtBubbleExpansion(0f);
        }

        public void StartGuidedInputDemo(RectTransform targetButtonRect, bool isRightServesButton)
        {
            if (inputDemoOverlay != null)
                inputDemoOverlay.BeginDemonstration(targetButtonRect, isRightServesButton);
        }

        public void StopGuidedInputDemoImmediate()
        {
            if (inputDemoOverlay != null)
                inputDemoOverlay.StopAndHideImmediate();
        }

        public void OnMove(AxisEventData eventData)
        {
            lastHandledMoveFrame = Time.frameCount;
            if (HandleKeyboardMove(eventData.moveDir))
                eventData.Use();
        }

        bool HandleKeyboardMove(MoveDirection direction)
        {
            if (direction == MoveDirection.Up && CanSelect(skipButton))
            {
                skipButton.Select();
                return true;
            }

            if (restrictedGuidedButton != null)
            {
                if (CanSelect(restrictedGuidedButton))
                    restrictedGuidedButton.Select();
                return true;
            }

            // Passive tutorial advance arrow screen (no response buttons)
            if (servesButton == null && rejectsButton == null)
            {
                if (CanSelect(nextButton) && direction != MoveDirection.None)
                {
                    nextButton.Select();
                    return true;
                }
                if (CanSelect(skipButton) && direction != MoveDirection.None)
                {
                    skipButton.Select();
                    return true;
                }
                return false;
            }

            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == skipButton?.gameObject)
                return MoveFromButton(skipButton as AccessibleButton, direction);
            if (selected == servesButton?.gameObject)
                return MoveFromButton(servesButton as AccessibleButton, direction);
            if (selected == rejectsButton?.gameObject)
                return MoveFromButton(rejectsButton as AccessibleButton, direction);

            // Neutral focus in independent practice: Left = Red X (rejectsButton), Right = Green Check (servesButton).
            var target = direction switch
            {
                MoveDirection.Left => rejectsButton,
                MoveDirection.Right => servesButton,
                _ => null
            };
            if (!CanSelect(target))
                return false;

            target.Select();
            return true;
        }

        bool MoveFromButton(AccessibleButton source, MoveDirection direction)
        {
            lastHandledMoveFrame = Time.frameCount;

            if (direction == MoveDirection.Up && CanSelect(skipButton))
            {
                skipButton.Select();
                return true;
            }

            if (source == skipButton)
            {
                if (direction == MoveDirection.Down)
                {
                    if (restrictedGuidedButton != null && CanSelect(restrictedGuidedButton))
                    {
                        restrictedGuidedButton.Select();
                        return true;
                    }
                    if (CanSelect(nextButton))
                    {
                        nextButton.Select();
                        return true;
                    }
                    if (CanSelect(servesButton))
                    {
                        servesButton.Select();
                        return true;
                    }
                    if (CanSelect(rejectsButton))
                    {
                        rejectsButton.Select();
                        return true;
                    }
                }
                if (direction == MoveDirection.Left && restrictedGuidedButton == null && CanSelect(rejectsButton))
                {
                    rejectsButton.Select();
                    return true;
                }
                if (direction == MoveDirection.Right && restrictedGuidedButton == null && CanSelect(servesButton))
                {
                    servesButton.Select();
                    return true;
                }
                return true;
            }

            if (restrictedGuidedButton != null)
            {
                if (CanSelect(restrictedGuidedButton))
                    restrictedGuidedButton.Select();
                return true;
            }

            if (direction == MoveDirection.Left && source == servesButton && CanSelect(rejectsButton))
            {
                rejectsButton.Select();
                return true;
            }

            if (direction == MoveDirection.Right && source == rejectsButton && CanSelect(servesButton))
            {
                servesButton.Select();
                return true;
            }

            if (source == nextButton && CanSelect(nextButton))
            {
                nextButton.Select();
                return true;
            }

            return false;
        }

        static bool CanSelect(Button button) => button != null && button.IsActive() && button.IsInteractable();
    }
}
