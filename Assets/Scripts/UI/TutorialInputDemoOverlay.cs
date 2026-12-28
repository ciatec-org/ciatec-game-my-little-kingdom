using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Purely visual, non-verbal, tutorial-only instructional overlay demonstrating how to activate
    /// a highlighted guided-tutorial response button via mouse (animated golden cursor) and via
    /// keyboard (animated pixel-art Left/Right/Enter keycaps).
    ///
    /// Strict safety guarantees:
    /// - Never moves or captures the OS cursor.
    /// - Never intercepts pointer raycasts (all graphics raycastTarget = false).
    /// - Never modifies EventSystem.currentSelectedGameObject or simulates gameplay input.
    /// - Never submits an answer, invokes Button.onClick, or advances tutorial progression.
    /// - Stops immediately the instant the child performs a valid response.
    /// </summary>
    public sealed class TutorialInputDemoOverlay : MonoBehaviour
    {
        public enum DemoPhase
        {
            None,
            MouseMove,
            MouseClick,
            KeyboardSelect,
            KeyboardConfirm,
            IdlePause
        }

        [Header("Demonstração de mouse (cursor dourado separado do cursor real)")]
        public RectTransform mouseDemoRoot;
        public RawImage cursorImage;
        public Image clickPulseImage;
        public Texture2D arrowCursorTexture;
        public Texture2D handCursorTexture;

        [Header("Demonstração de teclado (teclas pixel art sem texto)")]
        public RectTransform keyboardDemoRoot;
        public Image leftKeyImage;
        public Image rightKeyImage;
        public Image enterKeyImage;
        public Image keyboardHighlightHalo;
        public Sprite leftKeyNormal;
        public Sprite leftKeyPressed;
        public Sprite rightKeyNormal;
        public Sprite rightKeyPressed;
        public Sprite enterKeyNormal;
        public Sprite enterKeyPressed;

        [Header("Tempos provisórios (segundos, calmos e sem piscar)")]
        [SerializeField, Min(0.1f)] public float mouseMoveSeconds = 1.05f;
        [SerializeField, Min(0.1f)] public float mouseClickSeconds = 0.70f;
        [SerializeField, Min(0.1f)] public float mouseFadeOutSeconds = 0.35f;
        [SerializeField, Min(0.1f)] public float keyboardSelectSeconds = 1.05f;
        [SerializeField, Min(0.1f)] public float keyboardConfirmSeconds = 0.95f;
        [SerializeField, Min(0.1f)] public float idleRepeatPauseSeconds = 1.60f;

        private bool active;
        private bool targetIsRightServes;
        private RectTransform targetButtonRect;
        private DemoPhase phase = DemoPhase.None;
        private float phaseElapsed;
        private Vector2 buttonLocalCenter;

        public bool IsActive => active;
        public DemoPhase CurrentPhase => phase;
        public int CompletedMouseDemos { get; private set; }
        public int CompletedKeyboardDemos { get; private set; }

        private void Awake()
        {
            DisableRaycastsRecursively();
            HideAllVisuals();
        }

        private void OnDisable()
        {
            StopAndHideImmediate();
        }

        public void BeginDemonstration(RectTransform targetButton, bool isRightServesButton)
        {
            DisableRaycastsRecursively();
            targetButtonRect = targetButton;
            targetIsRightServes = isRightServesButton;
            active = targetButton != null;
            CompletedMouseDemos = 0;
            CompletedKeyboardDemos = 0;

            if (!active)
            {
                HideAllVisuals();
                return;
            }

            gameObject.SetActive(true);
            UpdateTargetLocalCenter();
            EnterPhase(DemoPhase.MouseMove);
        }

        public void StopAndHideImmediate()
        {
            active = false;
            targetButtonRect = null;
            phase = DemoPhase.None;
            phaseElapsed = 0f;
            HideAllVisuals();
        }

        internal void ApplyFastDurationsForTest(float scale)
        {
            float s = Mathf.Clamp(scale, 0.02f, 1f);
            mouseMoveSeconds = 1.05f * s;
            mouseClickSeconds = 0.70f * s;
            mouseFadeOutSeconds = 0.35f * s;
            keyboardSelectSeconds = 1.05f * s;
            keyboardConfirmSeconds = 0.95f * s;
            idleRepeatPauseSeconds = 1.60f * s;
        }

        private void DisableRaycastsRecursively()
        {
            var graphics = GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                graphics[i].raycastTarget = false;

            if (TryGetComponent<CanvasGroup>(out var cg))
            {
                cg.blocksRaycasts = false;
                cg.interactable = false;
            }
        }

        private void HideAllVisuals()
        {
            if (mouseDemoRoot != null)
                mouseDemoRoot.gameObject.SetActive(false);
            if (clickPulseImage != null)
                clickPulseImage.enabled = false;
            if (keyboardDemoRoot != null)
                keyboardDemoRoot.gameObject.SetActive(false);
            if (keyboardHighlightHalo != null)
                keyboardHighlightHalo.enabled = false;
        }

        private void EnterPhase(DemoPhase next)
        {
            phase = next;
            phaseElapsed = 0f;
            UpdateTargetLocalCenter();

            switch (phase)
            {
                case DemoPhase.MouseMove:
                    if (keyboardDemoRoot != null) keyboardDemoRoot.gameObject.SetActive(false);
                    if (keyboardHighlightHalo != null) keyboardHighlightHalo.enabled = false;
                    if (mouseDemoRoot != null) mouseDemoRoot.gameObject.SetActive(true);
                    if (cursorImage != null)
                    {
                        cursorImage.enabled = true;
                        cursorImage.texture = arrowCursorTexture != null ? arrowCursorTexture : handCursorTexture;
                        cursorImage.color = Color.white;
                        cursorImage.rectTransform.localScale = Vector3.one;
                    }
                    if (clickPulseImage != null)
                    {
                        clickPulseImage.enabled = false;
                        clickPulseImage.rectTransform.anchoredPosition = buttonLocalCenter;
                    }
                    break;

                case DemoPhase.MouseClick:
                    if (cursorImage != null)
                    {
                        cursorImage.texture = handCursorTexture != null ? handCursorTexture : arrowCursorTexture;
                        cursorImage.rectTransform.anchoredPosition = buttonLocalCenter + new Vector2(12f, -14f);
                    }
                    if (clickPulseImage != null)
                    {
                        clickPulseImage.rectTransform.anchoredPosition = buttonLocalCenter;
                        clickPulseImage.enabled = true;
                    }
                    break;

                case DemoPhase.KeyboardSelect:
                    if (mouseDemoRoot != null) mouseDemoRoot.gameObject.SetActive(false);
                    if (clickPulseImage != null) clickPulseImage.enabled = false;
                    if (keyboardDemoRoot != null)
                    {
                        keyboardDemoRoot.gameObject.SetActive(true);
                        // Position cleanly just above the response button row (or beside target) without overlapping stimuli.
                        keyboardDemoRoot.anchoredPosition = new Vector2(buttonLocalCenter.x, buttonLocalCenter.y + 114f);
                    }
                    ApplyKeycapSprites(leftPressed: !targetIsRightServes, rightPressed: targetIsRightServes, enterPressed: false);
                    if (keyboardHighlightHalo != null)
                    {
                        keyboardHighlightHalo.enabled = true;
                        keyboardHighlightHalo.rectTransform.anchoredPosition = buttonLocalCenter;
                        keyboardHighlightHalo.rectTransform.sizeDelta = targetButtonRect != null
                            ? targetButtonRect.rect.size + new Vector2(18f, 18f)
                            : new Vector2(458f, 168f);
                        keyboardHighlightHalo.color = new Color(1f, 0.90f, 0.54f, 0.45f);
                    }
                    break;

                case DemoPhase.KeyboardConfirm:
                    ApplyKeycapSprites(leftPressed: false, rightPressed: false, enterPressed: true);
                    if (keyboardHighlightHalo != null)
                    {
                        keyboardHighlightHalo.enabled = true;
                        keyboardHighlightHalo.color = new Color(1f, 0.94f, 0.68f, 0.72f);
                    }
                    break;

                case DemoPhase.IdlePause:
                    HideAllVisuals();
                    break;
            }
        }

        private void ApplyKeycapSprites(bool leftPressed, bool rightPressed, bool enterPressed)
        {
            if (leftKeyImage != null)
            {
                leftKeyImage.sprite = leftPressed && leftKeyPressed != null ? leftKeyPressed : leftKeyNormal;
                leftKeyImage.rectTransform.localScale = Vector3.one * (leftPressed ? 0.93f : 1f);
                leftKeyImage.color = leftPressed ? Color.white : new Color(0.86f, 0.84f, 0.80f, 0.92f);
            }
            if (rightKeyImage != null)
            {
                rightKeyImage.sprite = rightPressed && rightKeyPressed != null ? rightKeyPressed : rightKeyNormal;
                rightKeyImage.rectTransform.localScale = Vector3.one * (rightPressed ? 0.93f : 1f);
                rightKeyImage.color = rightPressed ? Color.white : new Color(0.86f, 0.84f, 0.80f, 0.92f);
            }
            if (enterKeyImage != null)
            {
                enterKeyImage.sprite = enterPressed && enterKeyPressed != null ? enterKeyPressed : enterKeyNormal;
                enterKeyImage.rectTransform.localScale = Vector3.one * (enterPressed ? 0.93f : 1f);
                enterKeyImage.color = enterPressed ? Color.white : new Color(0.86f, 0.84f, 0.80f, 0.92f);
            }
        }

        private void UpdateTargetLocalCenter()
        {
            if (targetButtonRect == null)
                return;
            var myRect = (RectTransform)transform;
            Vector3 worldCenter = targetButtonRect.TransformPoint(targetButtonRect.rect.center);
            Vector3 local = myRect.InverseTransformPoint(worldCenter);
            buttonLocalCenter = new Vector2(local.x, local.y);
        }

        private void Update()
        {
            if (!active || targetButtonRect == null)
                return;

            UpdateTargetLocalCenter();
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f);
            phaseElapsed += dt;

            switch (phase)
            {
                case DemoPhase.MouseMove:
                {
                    float t = Mathf.Clamp01(phaseElapsed / Mathf.Max(0.05f, mouseMoveSeconds));
                    float eased = Mathf.SmoothStep(0f, 1f, t);
                    Vector2 startOffset = targetIsRightServes ? new Vector2(-115f, -75f) : new Vector2(115f, -75f);
                    Vector2 endPos = buttonLocalCenter + new Vector2(12f, -14f);
                    if (cursorImage != null)
                    {
                        cursorImage.rectTransform.anchoredPosition = Vector2.Lerp(buttonLocalCenter + startOffset, endPos, eased);
                        cursorImage.texture = t > 0.72f && handCursorTexture != null ? handCursorTexture : arrowCursorTexture;
                        float fadeIn = Mathf.Clamp01(t / 0.22f);
                        cursorImage.color = new Color(1f, 1f, 1f, fadeIn);
                    }
                    if (t >= 1f)
                        EnterPhase(DemoPhase.MouseClick);
                    break;
                }

                case DemoPhase.MouseClick:
                {
                    float total = Mathf.Max(0.1f, mouseClickSeconds + mouseFadeOutSeconds);
                    float clickT = Mathf.Clamp01(phaseElapsed / Mathf.Max(0.05f, mouseClickSeconds));
                    float pressCurve = clickT < 0.45f
                        ? Mathf.Lerp(1f, 0.84f, clickT / 0.45f)
                        : Mathf.Lerp(0.84f, 1f, (clickT - 0.45f) / 0.55f);
                    float fadeOut = phaseElapsed > mouseClickSeconds
                        ? 1f - Mathf.Clamp01((phaseElapsed - mouseClickSeconds) / Mathf.Max(0.05f, mouseFadeOutSeconds))
                        : 1f;

                    if (cursorImage != null)
                    {
                        cursorImage.rectTransform.anchoredPosition = buttonLocalCenter + new Vector2(12f, -14f);
                        cursorImage.rectTransform.localScale = Vector3.one * pressCurve;
                        cursorImage.color = new Color(1f, 1f, 1f, fadeOut);
                    }
                    if (clickPulseImage != null)
                    {
                        clickPulseImage.rectTransform.anchoredPosition = buttonLocalCenter;
                        float pulseScale = Mathf.Lerp(0.75f, 1.35f, clickT);
                        clickPulseImage.rectTransform.localScale = Vector3.one * pulseScale;
                        clickPulseImage.color = new Color(1f, 0.93f, 0.62f, (1f - clickT) * 0.65f * fadeOut);
                    }
                    if (phaseElapsed >= total)
                    {
                        CompletedMouseDemos++;
                        EnterPhase(DemoPhase.KeyboardSelect);
                    }
                    break;
                }

                case DemoPhase.KeyboardSelect:
                {
                    float t = Mathf.Clamp01(phaseElapsed / Mathf.Max(0.05f, keyboardSelectSeconds));
                    if (keyboardDemoRoot != null)
                        keyboardDemoRoot.anchoredPosition = new Vector2(buttonLocalCenter.x, buttonLocalCenter.y + 114f);
                    if (keyboardHighlightHalo != null)
                    {
                        keyboardHighlightHalo.rectTransform.anchoredPosition = buttonLocalCenter;
                        float alpha = Mathf.Lerp(0.25f, 0.58f, Mathf.SmoothStep(0f, 1f, t));
                        keyboardHighlightHalo.color = new Color(1f, 0.90f, 0.54f, alpha);
                    }
                    if (t >= 1f)
                        EnterPhase(DemoPhase.KeyboardConfirm);
                    break;
                }

                case DemoPhase.KeyboardConfirm:
                {
                    float t = Mathf.Clamp01(phaseElapsed / Mathf.Max(0.05f, keyboardConfirmSeconds));
                    if (keyboardDemoRoot != null)
                        keyboardDemoRoot.anchoredPosition = new Vector2(buttonLocalCenter.x, buttonLocalCenter.y + 114f);
                    if (keyboardHighlightHalo != null)
                    {
                        keyboardHighlightHalo.rectTransform.anchoredPosition = buttonLocalCenter;
                        float fade = t > 0.70f ? 1f - (t - 0.70f) / 0.30f : 1f;
                        keyboardHighlightHalo.color = new Color(1f, 0.94f, 0.68f, 0.70f * fade);
                    }
                    if (t >= 1f)
                    {
                        CompletedKeyboardDemos++;
                        EnterPhase(DemoPhase.IdlePause);
                    }
                    break;
                }

                case DemoPhase.IdlePause:
                {
                    if (phaseElapsed >= Mathf.Max(0.1f, idleRepeatPauseSeconds))
                        EnterPhase(DemoPhase.MouseMove);
                    break;
                }
            }
        }
    }
}
