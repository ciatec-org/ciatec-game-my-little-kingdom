using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Four-card reading-independent visual narrative introduction presented after New Game
    /// and followed directly by the continuous in-engine Stage 5 workshop introduction:
    ///   Card 0 (Card 1): Small medieval house under construction.
    ///   Card 1 (Card 2): Villagers bringing recognizable 3D geometric pieces.
    ///   Card 2 (Card 3): Reference and rotated candidate comparison (4-cube L-structure).
    ///   Card 3 (Card 4): Child observing both stationary Card-3 pieces on the table while imagining
    ///                    a rigid 3D proper rotation of an exact 4-cube L-copy inside a thought bubble:
    ///                    1.5s stationary recognition hold -> 2.4s rigid rotation -> 1.5s aligned hold + checkmark.
    /// Strictly child-paced (never auto-skips), supports mouse and keyboard (Enter/Space/arrows),
    /// and generates zero experimental telemetry, scoring or village access.
    /// </summary>
    public sealed class NarrativeIntroView : MonoBehaviour, IMoveHandler
    {
        public enum Card4Phase
        {
            Inactive,
            RecognitionHold,
            RigidRotation,
            AlignedConfirmHold,
            LoopResetPause
        }

        [Header("Ilustrações e apresentação das 4 cartas ilustradas (Etapa 5 ocorre in-engine)")]
        public Image illustrationImage;
        public RectTransform illustrationRect;
        public Sprite[] cardSprites = Array.Empty<Sprite>();
        public Button advanceButton;
        public Button skipButton;

        [Header("Carta 4 — Rotação mental contínua da peça L de 4 cubos (isolada)")]
        public TrialModel narrativeL4Model;
        public GameObject thoughtBubbleModelRoot;
        public RectTransform thoughtBubbleModelRect;
        public ModelPresentation thoughtBubbleModel;
        public Image card4MatchCheckmark;
        [SerializeField] public Vector2 card4BubbleAnchor = new Vector2(0.66f, 0.755f);
        [SerializeField] public Vector2 card4BubbleHalfSpan = new Vector2(0.115f, 0.155f);
        [SerializeField] public float card4StartYawDegrees = -14f;
        [SerializeField] public float card4TargetYawDegrees = 30f;
        [SerializeField, Min(0.2f)] public float card4RecognitionHoldSeconds = 1.5f;
        [SerializeField, Min(0.3f)] public float card4RotateSeconds = 2.4f;
        [SerializeField, Min(0.3f)] public float card4AlignedHoldSeconds = 1.6f;
        [SerializeField, Min(0.1f)] public float card4LoopPauseSeconds = 0.45f;

        [Header("Animação ilustrativa calma nas demais cartas (configurável)")]
        [SerializeField, Range(0f, 0.05f)] public float gentleZoomAmount = 0.020f;
        [SerializeField, Min(0.5f)] public float gentleZoomPeriodSeconds = 6f;

        public Action OnAdvanceRequested;
        public Action OnSkipRequested;

        private int currentCardIndex = -1;
        private float cardElapsed;
        private float currentYawDegrees;
        private Card4Phase card4Phase = Card4Phase.Inactive;
        private int lastHandledMoveFrame = -1;
        private bool waitForKeyRelease;
        private bool buttonBound;
        private bool skipButtonBound;
        private TrialModel activeBubbleModel;

        public int CurrentCardIndex => currentCardIndex;
        public int CardCount => cardSprites != null && cardSprites.Length > 0 ? cardSprites.Length : 4;
        public Card4Phase CurrentCard4Phase => card4Phase;
        public float CurrentCard4YawDegrees => currentYawDegrees;
        public TrialModel ActiveBubbleModel => activeBubbleModel;
        public bool IsThoughtBubbleAnimating =>
            currentCardIndex == 3 &&
            thoughtBubbleModelRoot != null && thoughtBubbleModelRoot.activeInHierarchy;
        public bool IsCard4CheckmarkVisible =>
            currentCardIndex == 3 && card4MatchCheckmark != null && card4MatchCheckmark.enabled;

        private void Awake()
        {
            EnsureButtonBound();
        }

        private void EnsureButtonBound()
        {
            if (!buttonBound && advanceButton != null)
            {
                buttonBound = true;
                advanceButton.onClick.AddListener(HandleAdvanceClicked);
                if (advanceButton is AccessibleButton acc)
                    acc.MoveOverride = OnButtonMove;
            }

            if (!skipButtonBound && skipButton != null)
            {
                skipButtonBound = true;
                skipButton.onClick.AddListener(HandleSkipClicked);
                if (skipButton is AccessibleButton skipAcc)
                    skipAcc.MoveOverride = OnButtonMove;
            }
        }

        public void ShowCard(int index, TrialModel fallbackModel = null)
        {
            EnsureButtonBound();
            activeBubbleModel = narrativeL4Model != null ? narrativeL4Model : fallbackModel;
            currentCardIndex = Mathf.Clamp(index, 0, CardCount - 1);
            cardElapsed = 0f;
            currentYawDegrees = card4StartYawDegrees;
            card4Phase = currentCardIndex == 3 ? Card4Phase.RecognitionHold : Card4Phase.Inactive;
            waitForKeyRelease = UIKeyboardNavigator.IsAnyConfirmKeyPressed();

            gameObject.SetActive(true);

            if (illustrationImage != null && cardSprites != null && currentCardIndex < cardSprites.Length)
            {
                illustrationImage.sprite = cardSprites[currentCardIndex];
                illustrationImage.color = Color.white;
            }

            if (illustrationRect != null)
                illustrationRect.localScale = Vector3.one;

            bool showThoughtPiece = currentCardIndex == 3 &&
                thoughtBubbleModel != null && activeBubbleModel != null;
            if (thoughtBubbleModelRoot != null)
                thoughtBubbleModelRoot.SetActive(showThoughtPiece);

            if (showThoughtPiece)
            {
                if (thoughtBubbleModelRect != null)
                {
                    thoughtBubbleModelRect.anchorMin = card4BubbleAnchor - card4BubbleHalfSpan;
                    thoughtBubbleModelRect.anchorMax = card4BubbleAnchor + card4BubbleHalfSpan;
                    thoughtBubbleModelRect.anchoredPosition = Vector2.zero;
                    thoughtBubbleModelRect.sizeDelta = Vector2.zero;
                }
                // Always present proper (non-mirrored) L-geometry in the exact right-hand candidate orientation.
                thoughtBubbleModel.Present(activeBubbleModel, false, Quaternion.AngleAxis(card4StartYawDegrees, Vector3.up));
            }

            if (card4MatchCheckmark != null)
                card4MatchCheckmark.enabled = false;

            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(true);
                skipButton.interactable = true;
                (skipButton as AccessibleButton)?.CancelPointerPress();
            }

            if (advanceButton != null)
            {
                advanceButton.gameObject.SetActive(true);
                advanceButton.interactable = true;
                (advanceButton as AccessibleButton)?.CancelPointerPress();
                if (EventSystem.current != null)
                {
                    EventSystem.current.sendNavigationEvents = true;
                    advanceButton.Select();
                }
            }
        }

        public void Hide()
        {
            if (thoughtBubbleModelRoot != null)
                thoughtBubbleModelRoot.SetActive(false);
            if (card4MatchCheckmark != null)
                card4MatchCheckmark.enabled = false;
            if (advanceButton != null)
            {
                advanceButton.interactable = false;
                (advanceButton as AccessibleButton)?.CancelPointerPress();
            }
            if (skipButton != null)
            {
                skipButton.interactable = false;
                (skipButton as AccessibleButton)?.CancelPointerPress();
            }
            card4Phase = Card4Phase.Inactive;
            currentCardIndex = -1;
            gameObject.SetActive(false);
        }

        internal void ApplyFastDurationsForTest(float scale)
        {
            float s = Mathf.Clamp(scale, 0.02f, 1f);
            card4RecognitionHoldSeconds = 1.5f * s;
            card4RotateSeconds = 2.4f * s;
            card4AlignedHoldSeconds = 1.6f * s;
            card4LoopPauseSeconds = 0.45f * s;
        }

        private void Update()
        {
            if (currentCardIndex < 0)
                return;

            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            cardElapsed += dt;

            if (waitForKeyRelease && !UIKeyboardNavigator.IsAnyConfirmKeyPressed())
                waitForKeyRelease = false;

            // Cards 3 and 4 stay 100% stationary so the physical table pieces NEVER move or shift!
            bool keepIllustrationStatic = currentCardIndex == 2 || currentCardIndex == 3;
            if (illustrationRect != null)
            {
                if (!keepIllustrationStatic && gentleZoomAmount > 0.0001f)
                {
                    float phase = 0.5f - 0.5f * Mathf.Cos(cardElapsed * Mathf.PI * 2f / Mathf.Max(0.5f, gentleZoomPeriodSeconds));
                    illustrationRect.localScale = Vector3.one * (1f + gentleZoomAmount * phase);
                }
                else
                {
                    illustrationRect.localScale = Vector3.one;
                }
            }

            if (currentCardIndex == 3 && thoughtBubbleModel != null && thoughtBubbleModelRoot != null && thoughtBubbleModelRoot.activeInHierarchy)
                UpdateCard4MentalRotationCycle();
        }

        private void UpdateCard4MentalRotationCycle()
        {
            float pHold = Mathf.Max(0.1f, card4RecognitionHoldSeconds);
            float pRot = pHold + Mathf.Max(0.2f, card4RotateSeconds);
            float pAlign = pRot + Mathf.Max(0.2f, card4AlignedHoldSeconds);
            float total = pAlign + Mathf.Max(0.05f, card4LoopPauseSeconds);
            float t = cardElapsed % total;

            if (t < pHold)
            {
                // Phase 1: Stationary recognition hold matching exact right-hand candidate pose.
                card4Phase = Card4Phase.RecognitionHold;
                currentYawDegrees = card4StartYawDegrees;
                if (card4MatchCheckmark != null)
                    card4MatchCheckmark.enabled = false;
            }
            else if (t < pRot)
            {
                // Phase 2: Smooth proper 3D rigid rotation (no reflection, no morphing, no scaling).
                card4Phase = Card4Phase.RigidRotation;
                float u = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - pHold) / (pRot - pHold)));
                currentYawDegrees = Mathf.Lerp(card4StartYawDegrees, card4TargetYawDegrees, u);
                if (card4MatchCheckmark != null)
                    card4MatchCheckmark.enabled = false;
            }
            else if (t < pAlign)
            {
                // Phase 3: Final matching reference orientation + calm green checkmark confirmation.
                card4Phase = Card4Phase.AlignedConfirmHold;
                currentYawDegrees = card4TargetYawDegrees;
                if (card4MatchCheckmark != null)
                {
                    card4MatchCheckmark.enabled = card4MatchCheckmark.sprite != null;
                    float fadeIn = Mathf.Clamp01((t - pRot) / 0.25f);
                    card4MatchCheckmark.color = new Color(1f, 1f, 1f, fadeIn);
                }
            }
            else
            {
                // Brief reset pause before smoothly restarting at the candidate's initial pose.
                card4Phase = Card4Phase.LoopResetPause;
                currentYawDegrees = card4StartYawDegrees;
                if (card4MatchCheckmark != null)
                    card4MatchCheckmark.enabled = false;
            }

            thoughtBubbleModel.SetPose(Quaternion.AngleAxis(currentYawDegrees, Vector3.up));
        }

        private void LateUpdate()
        {
            if (currentCardIndex < 0 || !gameObject.activeInHierarchy)
                return;

            var events = EventSystem.current;
            if (events != null)
            {
                if (!events.sendNavigationEvents)
                    events.sendNavigationEvents = true;

                bool advanceValid = advanceButton != null && advanceButton.IsActive() && advanceButton.IsInteractable();
                bool skipValid = skipButton != null && skipButton.IsActive() && skipButton.IsInteractable();
                var cur = events.currentSelectedGameObject;
                bool curIsValid = (advanceValid && cur == advanceButton.gameObject) || (skipValid && cur == skipButton.gameObject);
                if (!curIsValid)
                {
                    if (advanceValid)
                        advanceButton.Select();
                    else if (skipValid)
                        skipButton.Select();
                }
            }

            UIKeyboardNavigator.ProcessFallbackInput(
                gameObject,
                lastHandledMoveFrame,
                HandleKeyboardMove,
                btn => !waitForKeyRelease && (btn == advanceButton || btn == skipButton));
        }

        public void OnMove(AxisEventData eventData)
        {
            lastHandledMoveFrame = Time.frameCount;
            HandleKeyboardMove(eventData.moveDir);
            eventData.Use();
        }

        private bool OnButtonMove(AccessibleButton source, MoveDirection direction)
        {
            lastHandledMoveFrame = Time.frameCount;
            HandleKeyboardMove(direction);
            return true;
        }

        private void HandleKeyboardMove(MoveDirection direction)
        {
            bool advanceValid = advanceButton != null && advanceButton.IsActive() && advanceButton.IsInteractable();
            bool skipValid = skipButton != null && skipButton.IsActive() && skipButton.IsInteractable();
            if (direction == MoveDirection.Up && skipValid)
            {
                skipButton.Select();
                return;
            }
            if (direction == MoveDirection.Down && advanceValid)
            {
                advanceButton.Select();
                return;
            }
            var cur = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (cur == skipButton?.gameObject && skipValid)
                return;
            if (advanceValid)
                advanceButton.Select();
            else if (skipValid)
                skipButton.Select();
        }

        private void HandleAdvanceClicked()
        {
            if (waitForKeyRelease || currentCardIndex < 0)
                return;
            OnAdvanceRequested?.Invoke();
        }

        private void HandleSkipClicked()
        {
            if (waitForKeyRelease || currentCardIndex < 0)
                return;
            OnSkipRequested?.Invoke();
        }
    }
}
