using MeuPequenoReino.Gallery;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class TrialView : MonoBehaviour, IMoveHandler
    {
        const float StimulusHeightRatio = .37f;
        const float MaxStimulusSize = 444f;

        public Button servesButton, rejectsButton, visitButton;
        public Text buildingName, pieceCount, feedback;
        public Image candidatePanel;
        public Image[] progress;
        public CharacterPortrait portrait;
        public ModelPresentation reference, candidate;

        [Header("Apresentação redesenhada da oficina (opcional)")]
        public TrialEnvironmentController environment;
        public TrialVillagerQueueView villagerQueue;
        public VillageCursorController cursorController;
        public GameObject feedbackBannerRoot;
        public Image responseFeedbackIcon;
        public Sprite correctFeedbackSprite;
        public Sprite retryFeedbackSprite;
        public Sprite progressEmptySprite;
        public Sprite progressFilledSprite;

        [Header("Indicadores visuais de progresso (sem texto)")]
        public GameObject progressBarRoot;

        Button focusBeforeVillage;
        bool villageReturnAllowed = true;
        int lastHandledMoveFrame = -1;
        int activeProgressTotal;
        int filledProgressCount;
        int animatingProgressSlot = -1;
        float progressPopElapsed;
        const float ProgressPopDuration = 0.36f;

        public bool VillageReturnAllowed => villageReturnAllowed;
        public bool IsResponseFeedbackIconVisible => responseFeedbackIcon != null && responseFeedbackIcon.enabled;
        public Sprite CurrentResponseFeedbackSprite => responseFeedbackIcon != null && responseFeedbackIcon.enabled ? responseFeedbackIcon.sprite : null;
        public int ActiveProgressSlotCount => activeProgressTotal;
        public int FilledProgressSlotCount => filledProgressCount;
        public bool IsProgressAnimating => animatingProgressSlot >= 0;

        void Awake()
        {
            if (servesButton is AccessibleButton serves)
                serves.MoveOverride = MoveFromButton;
            if (rejectsButton is AccessibleButton rejects)
                rejects.MoveOverride = MoveFromButton;
            if (visitButton is AccessibleButton visit)
                visit.MoveOverride = MoveFromButton;
        }

        void OnEnable() => ResizeStimuli();

        void OnRectTransformDimensionsChange() => ResizeStimuli();

        void LateUpdate()
        {
            if (!gameObject.activeInHierarchy)
                return;

            TickProgressAnimation();

            // Keep keyboard navigation responsive in Editor and Standalone Windows Player
            // even after mouse clicks, while preserving neutral initial focus and guided guards.
            if (CanSelect(rejectsButton) || CanSelect(servesButton) || (villageReturnAllowed && CanSelect(visitButton)))
            {
                UIKeyboardNavigator.ProcessFallbackInput(
                    gameObject,
                    lastHandledMoveFrame,
                    dir => HandleKeyboardMove(dir),
                    btn => btn == rejectsButton || btn == servesButton || (villageReturnAllowed && btn == visitButton));
            }
        }

        void TickProgressAnimation()
        {
            if (animatingProgressSlot < 0 || progress == null || animatingProgressSlot >= progress.Length)
                return;

            var slot = progress[animatingProgressSlot];
            if (slot == null)
            {
                animatingProgressSlot = -1;
                return;
            }

            progressPopElapsed += Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            float t = Mathf.Clamp01(progressPopElapsed / ProgressPopDuration);
            // Calm brief settle pulse (strictly during post-response feedback, never during active observation).
            float scale = t < 0.45f
                ? Mathf.Lerp(1f, 1.24f, Mathf.SmoothStep(0f, 1f, t / 0.45f))
                : Mathf.Lerp(1.24f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f));
            slot.rectTransform.localScale = Vector3.one * scale;
            if (t >= 1f)
            {
                slot.rectTransform.localScale = Vector3.one;
                animatingProgressSlot = -1;
            }
        }

        void StopProgressAnimationImmediate()
        {
            animatingProgressSlot = -1;
            progressPopElapsed = 0f;
            if (progress == null)
                return;
            for (int i = 0; i < progress.Length; i++)
            {
                if (progress[i] != null)
                    progress[i].rectTransform.localScale = Vector3.one;
            }
        }

        void ResizeStimuli()
        {
            if (reference == null || candidate == null || reference.surface == null || candidate.surface == null)
                return;

            float height = ((RectTransform)transform).rect.height;
            if (height <= 0)
                return;

            var size = Vector2.one * Mathf.Min(height * StimulusHeightRatio, MaxStimulusSize);
            reference.surface.rectTransform.sizeDelta = size;
            candidate.surface.rectTransform.sizeDelta = size;
        }

        public void SetVillageReturnAllowed(bool allowed)
        {
            villageReturnAllowed = allowed;
            if (visitButton == null)
                return;

            visitButton.gameObject.SetActive(allowed);
            if (!allowed)
            {
                visitButton.interactable = false;
                (visitButton as AccessibleButton)?.CancelPointerPress();
                if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == visitButton.gameObject)
                    EventSystem.current.SetSelectedGameObject(gameObject);
            }
        }

        public void SetInteraction(bool enabled)
        {
            focusBeforeVillage = null;
            servesButton.interactable = rejectsButton.interactable = enabled;
            if (visitButton != null)
            {
                visitButton.gameObject.SetActive(villageReturnAllowed);
                visitButton.interactable = enabled && villageReturnAllowed;
            }

            if (enabled && EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = true;
                EventSystem.current.SetSelectedGameObject(gameObject);
            }

            if (!enabled)
            {
                (servesButton as AccessibleButton)?.CancelPointerPress();
                (rejectsButton as AccessibleButton)?.CancelPointerPress();
                (visitButton as AccessibleButton)?.CancelPointerPress();
            }
        }

        public void OnMove(AxisEventData eventData)
        {
            lastHandledMoveFrame = Time.frameCount;
            if (HandleKeyboardMove(eventData.moveDir))
                eventData.Use();
        }

        bool HandleKeyboardMove(MoveDirection direction)
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == servesButton?.gameObject)
                return MoveFromButton(servesButton as AccessibleButton, direction);
            if (selected == rejectsButton?.gameObject)
                return MoveFromButton(rejectsButton as AccessibleButton, direction);
            if (selected == visitButton?.gameObject)
                return MoveFromButton(visitButton as AccessibleButton, direction);

            // Neutral focus (Trial root or recovered null): Left = Red X (NAO_SERVE), Right = Green Check (SERVE), Up = Castle (only if allowed).
            var target = direction switch
            {
                MoveDirection.Left => rejectsButton,
                MoveDirection.Right => servesButton,
                MoveDirection.Up => villageReturnAllowed ? visitButton : null,
                _ => null
            };
            if (!CanSelect(target))
                return false;

            if (target == visitButton)
                focusBeforeVillage = null;
            target.Select();
            return true;
        }

        bool MoveFromButton(AccessibleButton source, MoveDirection direction)
        {
            lastHandledMoveFrame = Time.frameCount;

            if (direction == MoveDirection.Up && source != visitButton && villageReturnAllowed && CanSelect(visitButton))
            {
                focusBeforeVillage = source;
                visitButton.Select();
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

            if (direction != MoveDirection.Down || source != visitButton)
                return false;

            if (CanSelect(focusBeforeVillage))
                focusBeforeVillage.Select();
            else if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
            return true;
        }

        static bool CanSelect(Button button) => button != null && button.IsActive() && button.IsInteractable();

        public void ShowProgress(int accepted, int total, bool animateLatest = false)
        {
            if (pieceCount != null)
                pieceCount.text = accepted + " de " + total + " peças";

            int clampedTotal = Mathf.Max(0, total);
            int clampedAccepted = Mathf.Clamp(accepted, 0, clampedTotal);
            activeProgressTotal = clampedTotal;
            filledProgressCount = clampedAccepted;

            if (progressBarRoot != null)
                progressBarRoot.SetActive(clampedTotal > 0);

            if (progress == null || progress.Length == 0)
                return;

            // Dynamically expand slot array if a future construction defines more required progress units than pre-built slots.
            if (clampedTotal > progress.Length && progress[0] != null)
            {
                var expanded = new Image[clampedTotal];
                for (int i = 0; i < progress.Length; i++)
                    expanded[i] = progress[i];
                var parent = progress[0].transform.parent;
                for (int i = progress.Length; i < clampedTotal; i++)
                {
                    var clone = Instantiate(progress[0], parent);
                    clone.name = "ProgressSlot_" + i;
                    expanded[i] = clone;
                }
                progress = expanded;
            }

            StopProgressAnimationImmediate();
            bool useSprites = progressEmptySprite != null && progressFilledSprite != null;
            for (int i = 0; i < progress.Length; i++)
            {
                if (progress[i] == null)
                    continue;
                bool active = i < clampedTotal;
                progress[i].gameObject.SetActive(active);
                if (!active)
                    continue;

                bool filled = i < clampedAccepted;
                if (useSprites)
                {
                    progress[i].sprite = filled ? progressFilledSprite : progressEmptySprite;
                    progress[i].color = Color.white;
                }
                else
                {
                    progress[i].color = filled ? new Color32(199, 167, 104, 255) : new Color32(32, 49, 52, 255);
                }
            }

            if (animateLatest && clampedAccepted > 0 && clampedAccepted <= progress.Length)
            {
                animatingProgressSlot = clampedAccepted - 1;
                progressPopElapsed = 0f;
            }
        }

        /// <summary>
        /// Updates non-verbal calm visual response feedback (green checkmark on correct response,
        /// neutral amber circular retry arrow on incorrect response) while keeping textual banners hidden.
        /// Internal diagnostic text string is still recorded on the non-rendered Text reference if present.
        /// </summary>
        public void SetResponseFeedback(bool? isCorrect, string internalDiagnosticMessage = "")
        {
            if (feedback != null)
                feedback.text = internalDiagnosticMessage ?? string.Empty;

            // Never show textual feedback banner on screen.
            if (feedbackBannerRoot != null)
                feedbackBannerRoot.SetActive(false);

            if (responseFeedbackIcon == null)
                return;

            if (!isCorrect.HasValue)
            {
                responseFeedbackIcon.enabled = false;
                return;
            }

            responseFeedbackIcon.sprite = isCorrect.Value ? correctFeedbackSprite : retryFeedbackSprite;
            responseFeedbackIcon.color = Color.white;
            responseFeedbackIcon.enabled = responseFeedbackIcon.sprite != null;
        }

        public void BindEnvironment(GalleryLightingCycle lighting, TrialController controller) =>
            environment?.Bind(lighting, controller);

        public void SyncEnvironmentImmediate() =>
            environment?.SyncImmediateToAuthoritative();

        public void ResetVillagerQueueForSession() =>
            villagerQueue?.ResetForNewSession();

        public void ResetVillagerQueueForSession(int salt) =>
            villagerQueue?.ResetForNewSession(salt);

        /// <summary>
        /// Presents the active villager at the counter using true persistent FIFO identity.
        /// If a correct response just completed, promotes waiting[0] (exact same VillagerAppearance)
        /// into the active counter position while advancing the single-file queue simultaneously.
        /// Otherwise keeps the exact same active villager and waiting queue intact.
        /// </summary>
        public void PresentActiveVillager(int fallbackSeed, bool animateArrival)
        {
            if (villagerQueue == null)
            {
                portrait?.Present(fallbackSeed, animateArrival);
                return;
            }

            villagerQueue.EnsurePopulated();
            bool promoted = villagerQueue.HasPendingPromotion;
            VillagerAppearance active = promoted
                ? villagerQueue.ConsumePendingPromotionAndAnimate()
                : villagerQueue.ActiveIdentity;

            Color startTint = promoted ? villagerQueue.FrontWaitingTint : Color.white;
            portrait?.PresentAppearance(active, animateArrival, startTint);
        }

        public void BeginActiveVillagerDeparture()
        {
            portrait?.PlayDeparture();
            villagerQueue?.MarkActiveDeparting();
        }

        public void SetPresentationFrozen(bool frozen)
        {
            if (frozen)
                StopProgressAnimationImmediate();
            portrait?.SetFrozen(frozen);
            villagerQueue?.SetFrozen(frozen);
            environment?.SetExternalFreeze(frozen);
        }
    }
}
