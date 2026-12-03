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

        void OnEnable() => ResizeStimuli();

        void OnRectTransformDimensionsChange() => ResizeStimuli();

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

        public void SetInteraction(bool enabled)
        {
            servesButton.interactable = rejectsButton.interactable = visitButton.interactable = enabled;
            if (enabled && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);

            if (!enabled)
            {
                (servesButton as AccessibleButton)?.CancelPointerPress();
                (rejectsButton as AccessibleButton)?.CancelPointerPress();
            }
        }

        public void OnMove(AxisEventData eventData)
        {
            if (!servesButton.IsInteractable())
                return;

            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    servesButton.Select();
                    break;
                case MoveDirection.Right:
                    rejectsButton.Select();
                    break;
                default:
                    return;
            }

            eventData.Use();
        }

        public void ShowProgress(int accepted, int total)
        {
            pieceCount.text = accepted + " de " + total + " peças";
            for (int i = 0; i < progress.Length; i++)
                progress[i].color = i < accepted ? new Color32(199, 167, 104, 255) : new Color32(32, 49, 52, 255);
        }
    }
}
