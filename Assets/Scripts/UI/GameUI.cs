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
            menu.gameObject.SetActive(screen == GameScreen.Menu);
            tutorialFirst.gameObject.SetActive(screen == GameScreen.Tutorial && tutorialStep == 0);
            tutorialSecond.gameObject.SetActive(screen == GameScreen.Tutorial && tutorialStep == 1);
            trial.gameObject.SetActive(screen == GameScreen.Trial);
            village.gameObject.SetActive(screen == GameScreen.Village || screen == GameScreen.FinalVillage || screen == GameScreen.BuildingComplete);
            observatory.gameObject.SetActive(screen == GameScreen.Observatory);
            bool map = screen == GameScreen.Village || screen == GameScreen.FinalVillage || screen == GameScreen.BuildingComplete;
            bool showWorld = map || screen == GameScreen.Menu;
            backdrop.color = showWorld ? Color.clear : new Color32(25, 31, 37, 255);
            backdrop.raycastTarget = !showWorld;
            if (EventSystem.current != null)
            {
                var first = (screen == GameScreen.Menu ? menu.startButton : screen == GameScreen.Tutorial ? (tutorialStep == 0 ? tutorialFirst.nextButton : tutorialSecond.nextButton) : screen == GameScreen.Observatory ? observatory.backButton : null);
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
