using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Restrained, non-intrusive medieval royal banner celebrating Kingdom Completion while
    /// keeping the completed village panorama itself as the primary visual reward.
    /// Exposes zero scores, reaction times, accuracy metrics, or competitive rankings,
    /// and never forces restart or exit.
    /// </summary>
    public sealed class KingdomCompletionBanner : MonoBehaviour
    {
        public GameObject bannerRoot;
        public Image emblemImage;
        public Image checkmarkImage;
        public Text titleLabel;
        public AccessibleButton continueExploringButton;

        private Action onDismissed;
        private bool wired;
        private bool waitForConfirmRelease;

        public bool IsVisible => bannerRoot != null && bannerRoot.activeSelf;

        public void Initialize()
        {
            if (!wired)
            {
                if (continueExploringButton != null)
                    continueExploringButton.onClick.AddListener(Dismiss);
                wired = true;
            }
            Hide();
        }

        public void Show(Action dismissed = null)
        {
            Initialize();
            onDismissed = dismissed;
            if (bannerRoot != null)
                bannerRoot.SetActive(true);
            gameObject.SetActive(true);
            waitForConfirmRelease = UIKeyboardNavigator.IsAnyConfirmKeyPressed();
            if (EventSystem.current != null && continueExploringButton != null && continueExploringButton.gameObject.activeInHierarchy)
            {
                EventSystem.current.sendNavigationEvents = true;
                EventSystem.current.SetSelectedGameObject(continueExploringButton.gameObject);
            }
        }

        public void Hide()
        {
            onDismissed = null;
            if (bannerRoot != null)
                bannerRoot.SetActive(false);
            if (EventSystem.current != null)
            {
                var sel = EventSystem.current.currentSelectedGameObject;
                if (sel != null && sel.transform.IsChildOf(transform))
                    EventSystem.current.SetSelectedGameObject(null);
            }
        }

        public void Dismiss()
        {
            var cb = onDismissed;
            Hide();
            cb?.Invoke();
        }

        private void Update()
        {
            if (!IsVisible)
                return;

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Dismiss();
                return;
            }

            if (waitForConfirmRelease)
            {
                if (!UIKeyboardNavigator.IsAnyConfirmKeyPressed())
                    waitForConfirmRelease = false;
                else
                    return;
            }

            UIKeyboardNavigator.ProcessFallbackInput(
                bannerRoot != null ? bannerRoot : gameObject,
                -10,
                _ =>
                {
                    if (continueExploringButton != null && continueExploringButton.gameObject.activeInHierarchy)
                        EventSystem.current?.SetSelectedGameObject(continueExploringButton.gameObject);
                },
                btn => !waitForConfirmRelease && btn == continueExploringButton);
        }
    }
}
