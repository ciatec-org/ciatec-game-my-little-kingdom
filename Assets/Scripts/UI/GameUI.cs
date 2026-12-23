using MeuPequenoReino.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    public sealed class GameUI : MonoBehaviour
    {
        static readonly Vector2 LegacyFrameSize = new(1600f, 900f);

        [SerializeField] bool useLegacyFixedFrame;
        public RectTransform canvasRect, frame;
        public Image backdrop;
        public MenuView menu;
        public TutorialView tutorialFirst, tutorialSecond;
        public TrialView trial;
        public VillageHUD village;
        public ObservatoryView observatory;
        public SettingsView settings;
        public ActionConfirmationDialog confirmation;
        public SecondaryUIIconCatalog secondaryIcons;

        public bool IsSecondaryModalOpen =>
            (settings != null && settings.IsOpen) ||
            (confirmation != null && confirmation.IsOpen);

        void Awake()
        {
            if (!useLegacyFixedFrame || frame == null || canvasRect == null)
                return;

            if (TryGetComponent<CanvasScaler>(out var scaler))
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            frame.anchorMin = frame.anchorMax = new Vector2(.5f, .5f);
            frame.anchoredPosition = Vector2.zero;
            frame.sizeDelta = LegacyFrameSize;
            ApplyLegacyFrameScale();
        }

        public void Show(GameScreen screen, int tutorialStep = 0)
        {
            bool showMenu = screen == GameScreen.Menu;
            bool showTutorialFirst = screen == GameScreen.Tutorial && tutorialStep == 0;
            bool showTutorialSecond = screen == GameScreen.Tutorial && tutorialStep == 1;
            bool showTrial = screen == GameScreen.Trial;
            bool map = screen == GameScreen.Village || screen == GameScreen.FinalVillage || screen == GameScreen.BuildingComplete;
            bool showObservatory = screen == GameScreen.Observatory;

            if (confirmation != null && confirmation.IsOpen)
                confirmation.Hide(notifyCancel: false);
            if (settings != null && settings.IsOpen)
                settings.Close(notifyCallback: false);
            if (menu != null)
                menu.InputBlocked = false;
            if (!map && village != null && village.completionBanner != null && village.completionBanner.IsVisible)
                village.completionBanner.Hide();

            // Deactivate outgoing screens before activating the incoming screen so OnDisable()
            // cleanup (such as releasing the golden cursor) never overwrites the incoming screen's OnEnable().
            if (!showMenu && menu != null) menu.gameObject.SetActive(false);
            if (!showTutorialFirst && tutorialFirst != null) tutorialFirst.gameObject.SetActive(false);
            if (!showTutorialSecond && tutorialSecond != null) tutorialSecond.gameObject.SetActive(false);
            if (!showTrial && trial != null) trial.gameObject.SetActive(false);
            if (!map && village != null) village.gameObject.SetActive(false);
            if (!showObservatory && observatory != null) observatory.gameObject.SetActive(false);

            if (showMenu && menu != null) menu.gameObject.SetActive(true);
            if (showTutorialFirst && tutorialFirst != null) tutorialFirst.gameObject.SetActive(true);
            if (showTutorialSecond && tutorialSecond != null) tutorialSecond.gameObject.SetActive(true);
            if (showTrial && trial != null) trial.gameObject.SetActive(true);
            if (map && village != null) village.gameObject.SetActive(true);
            if (showObservatory && observatory != null) observatory.gameObject.SetActive(true);

            bool showWorld = map || showMenu;
            backdrop.color = showWorld ? Color.clear : new Color32(25, 31, 37, 255);
            backdrop.raycastTarget = !showWorld;
            if (EventSystem.current != null)
            {
                var first = showMenu ? menu.startButton :
                    showObservatory ? observatory.backButton : null;
                EventSystem.current.SetSelectedGameObject(first != null ? first.gameObject : null);
            }
        }

        void OnRectTransformDimensionsChange()
        {
            if (useLegacyFixedFrame && frame != null && canvasRect != null)
                ApplyLegacyFrameScale();
        }

        void ApplyLegacyFrameScale()
        {
            float scale = Mathf.Min(canvasRect.rect.width / LegacyFrameSize.x, canvasRect.rect.height / LegacyFrameSize.y);
            if (scale > 0)
                frame.localScale = Vector3.one * scale;
        }
    }
}
