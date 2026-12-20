using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MeuPequenoReino
{
    /// <summary>
    /// Central medieval parchment Settings modal accessible from both Main Menu and Village HUD.
    /// Provides functional Music/SFX volume + mute controls, Fullscreen/Windowed mode,
    /// Reduced Environmental Motion toggle, contextual Return to Main Menu (in-session only),
    /// and a clear red X close button. Complete mouse + keyboard accessibility.
    /// </summary>
    public sealed class SettingsView : MonoBehaviour
    {
        public SecondaryUIIconCatalog catalog;
        public GameObject modalRoot;
        public AccessibleButton closeButton;

        [Header("Música")]
        public AccessibleButton musicMuteButton;
        public Image musicIconImage;
        public Image musicMutedCrossOverlay;
        public AccessibleButton musicMinusButton;
        public AccessibleButton musicPlusButton;
        public Image[] musicOrbs = Array.Empty<Image>();

        [Header("Efeitos sonoros")]
        public AccessibleButton sfxMuteButton;
        public Image sfxIconImage;
        public Image sfxMutedCrossOverlay;
        public AccessibleButton sfxMinusButton;
        public AccessibleButton sfxPlusButton;
        public Image[] sfxOrbs = Array.Empty<Image>();

        [Header("Modo de exibição (Tela cheia / Janela)")]
        public AccessibleButton displayModePrevButton;
        public AccessibleButton displayModeNextButton;
        public Image displayModeIcon;
        public Text displayModeLabel;

        [Header("Movimento reduzido")]
        public AccessibleButton reducedMotionButton;
        public Image reducedMotionIcon;
        public Text reducedMotionLabel;
        public Image reducedMotionBadge;

        [Header("Voltar ao menu (somente em sessão ativa)")]
        public RectTransform settingsCardRect;
        public GameObject returnToMenuRow;
        public AccessibleButton returnToMenuButton;

        private Action onRequestReturnToMenu;
        private Action onClosed;
        private bool fromActiveSession;
        private bool wired;
        private bool waitForConfirmRelease;
        private int lastHandledMoveFrame = -1;

        public bool IsOpen => modalRoot != null && modalRoot.activeSelf;
        public bool IsInputSuspended { get; set; }
        public bool ShowingReturnToMenu => returnToMenuRow != null && returnToMenuRow.activeSelf;

        public void Initialize()
        {
            if (!wired)
            {
                WireButton(closeButton, HandleCloseClicked);
                WireButton(musicMuteButton, () => { GamePreferences.ToggleMusicMuted(); RefreshVisuals(); });
                WireButton(musicMinusButton, () => { GamePreferences.StepMusicVolume(-1); RefreshVisuals(); });
                WireButton(musicPlusButton, () => { GamePreferences.StepMusicVolume(1); RefreshVisuals(); });
                WireButton(sfxMuteButton, () => { GamePreferences.ToggleSfxMuted(); RefreshVisuals(); });
                WireButton(sfxMinusButton, () => { GamePreferences.StepSfxVolume(-1); RefreshVisuals(); });
                WireButton(sfxPlusButton, () => { GamePreferences.StepSfxVolume(1); RefreshVisuals(); });
                WireButton(displayModePrevButton, () => { GamePreferences.ToggleFullscreen(); RefreshVisuals(); });
                WireButton(displayModeNextButton, () => { GamePreferences.ToggleFullscreen(); RefreshVisuals(); });
                WireButton(reducedMotionButton, () => { GamePreferences.ToggleReducedMotion(); RefreshVisuals(); });
                WireButton(returnToMenuButton, HandleReturnToMenuClicked);
                wired = true;
            }
            Close(notifyCallback: false);
        }

        private void WireButton(AccessibleButton button, Action handler)
        {
            if (button == null)
                return;
            button.onClick.AddListener(() =>
            {
                if (!IsOpen || IsInputSuspended)
                    return;
                handler?.Invoke();
            });
            button.MoveOverride = HandleButtonMove;
        }

        public void Open(bool activeSession, Action requestReturnToMenu, Action closed)
        {
            Initialize();
            GamePreferences.EnsureLoaded();
            fromActiveSession = activeSession;
            onRequestReturnToMenu = requestReturnToMenu;
            onClosed = closed;
            IsInputSuspended = false;

            if (returnToMenuRow != null)
                returnToMenuRow.SetActive(fromActiveSession);
            if (settingsCardRect != null)
                settingsCardRect.sizeDelta = new Vector2(settingsCardRect.sizeDelta.x, fromActiveSession ? 560f : 486f);

            if (modalRoot != null)
                modalRoot.SetActive(true);
            gameObject.SetActive(true);

            waitForConfirmRelease = UIKeyboardNavigator.IsAnyConfirmKeyPressed();
            RefreshVisuals();
            FocusFirstControl();
        }

        public void Close(bool notifyCallback = true)
        {
            bool wasOpen = IsOpen;
            var closeCb = onClosed;
            IsInputSuspended = false;
            if (modalRoot != null)
                modalRoot.SetActive(false);

            if (EventSystem.current != null)
            {
                var current = EventSystem.current.currentSelectedGameObject;
                if (current != null && current.transform.IsChildOf(transform))
                    EventSystem.current.SetSelectedGameObject(null);
            }

            if (wasOpen && notifyCallback)
                closeCb?.Invoke();
        }

        public void RestoreFocusAfterSubDialog()
        {
            IsInputSuspended = false;
            waitForConfirmRelease = UIKeyboardNavigator.IsAnyConfirmKeyPressed();
            if (!IsOpen)
                return;
            if (fromActiveSession && returnToMenuButton != null && returnToMenuButton.gameObject.activeInHierarchy)
                FocusButton(returnToMenuButton);
            else
                FocusFirstControl();
        }

        public void RefreshVisuals()
        {
            GamePreferences.EnsureLoaded();
            Sprite emptyOrb = catalog != null ? catalog.orbEmptySprite : null;
            Sprite filledOrb = catalog != null ? catalog.orbFilledSprite : null;

            bool musicMuted = GamePreferences.MusicMuted || GamePreferences.MusicSteps == 0;
            int musicSteps = musicMuted ? 0 : GamePreferences.MusicSteps;
            bool musicHasMutedArt = musicIconImage != null && catalog != null &&
                catalog.musicMutedSprite != null && catalog.musicMutedSprite != catalog.musicOnSprite;
            if (musicIconImage != null && catalog != null)
            {
                musicIconImage.sprite = musicMuted && catalog.musicMutedSprite != null ? catalog.musicMutedSprite : catalog.musicOnSprite;
                musicIconImage.color = musicMuted && !musicHasMutedArt ? new Color(0.55f, 0.50f, 0.45f, 0.85f) : Color.white;
            }
            if (musicMutedCrossOverlay != null)
                musicMutedCrossOverlay.gameObject.SetActive(musicMuted && !musicHasMutedArt);
            ApplyOrbs(musicOrbs, musicSteps, emptyOrb, filledOrb);

            bool sfxMuted = GamePreferences.SfxMuted || GamePreferences.SfxSteps == 0;
            int sfxSteps = sfxMuted ? 0 : GamePreferences.SfxSteps;
            bool sfxHasMutedArt = sfxIconImage != null && catalog != null &&
                catalog.sfxMutedSprite != null && catalog.sfxMutedSprite != catalog.sfxOnSprite;
            if (sfxIconImage != null && catalog != null)
            {
                sfxIconImage.sprite = sfxMuted && catalog.sfxMutedSprite != null ? catalog.sfxMutedSprite : catalog.sfxOnSprite;
                sfxIconImage.color = sfxMuted && !sfxHasMutedArt ? new Color(0.55f, 0.50f, 0.45f, 0.85f) : Color.white;
            }
            if (sfxMutedCrossOverlay != null)
                sfxMutedCrossOverlay.gameObject.SetActive(sfxMuted && !sfxHasMutedArt);
            ApplyOrbs(sfxOrbs, sfxSteps, emptyOrb, filledOrb);

            bool full = GamePreferences.Fullscreen;
            if (displayModeLabel != null)
                displayModeLabel.text = full ? "Tela cheia" : "Janela";
            if (displayModeIcon != null && catalog != null)
                displayModeIcon.sprite = full ? catalog.fullscreenSprite : (catalog.windowedSprite != null ? catalog.windowedSprite : catalog.fullscreenSprite);

            bool reduced = GamePreferences.ReducedMotion;
            if (reducedMotionLabel != null)
                reducedMotionLabel.text = reduced ? "Movimento reduzido: Sim" : "Movimento reduzido: Não";
            if (reducedMotionIcon != null && catalog != null)
                reducedMotionIcon.sprite = reduced ? catalog.reducedMotionOnSprite : catalog.reducedMotionOffSprite;
            if (reducedMotionBadge != null && catalog != null)
            {
                reducedMotionBadge.sprite = reduced ? catalog.checkmarkSprite : catalog.orbEmptySprite;
                reducedMotionBadge.color = reduced ? Color.white : new Color(0.75f, 0.68f, 0.58f, 0.9f);
            }
        }

        private static void ApplyOrbs(Image[] orbs, int filledCount, Sprite emptySprite, Sprite filledSprite)
        {
            if (orbs == null)
                return;
            for (int i = 0; i < orbs.Length; i++)
            {
                if (orbs[i] == null)
                    continue;
                orbs[i].sprite = i < filledCount ? filledSprite : emptySprite;
                orbs[i].color = Color.white;
            }
        }

        private void HandleCloseClicked()
        {
            Close(notifyCallback: true);
        }

        private void HandleReturnToMenuClicked()
        {
            if (!fromActiveSession)
                return;
            IsInputSuspended = true;
            onRequestReturnToMenu?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen || IsInputSuspended)
                return;

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Close(notifyCallback: true);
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
                modalRoot != null ? modalRoot : gameObject,
                lastHandledMoveFrame,
                HandleFallbackMove,
                btn => !waitForConfirmRelease && btn != null && btn.IsActive() && btn.IsInteractable());
        }

        private bool HandleButtonMove(AccessibleButton source, MoveDirection direction)
        {
            lastHandledMoveFrame = Time.frameCount;
            return NavigateFrom(source, direction);
        }

        private void HandleFallbackMove(MoveDirection direction)
        {
            lastHandledMoveFrame = Time.frameCount;
            var currentObj = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            var source = currentObj != null ? currentObj.GetComponent<AccessibleButton>() : null;
            if (source == null || !source.transform.IsChildOf(transform))
            {
                FocusFirstControl();
                return;
            }
            NavigateFrom(source, direction);
        }

        private bool NavigateFrom(AccessibleButton source, MoveDirection direction)
        {
            var rows = BuildNavigationRows();
            int rowIdx = -1, colIdx = -1;
            for (int r = 0; r < rows.Count; r++)
            {
                for (int c = 0; c < rows[r].Count; c++)
                {
                    if (rows[r][c] == source)
                    {
                        rowIdx = r;
                        colIdx = c;
                        break;
                    }
                }
                if (rowIdx >= 0) break;
            }

            if (rowIdx < 0)
                return FocusFirstControl();

            if (direction == MoveDirection.Left)
            {
                if (colIdx > 0)
                    return FocusButton(rows[rowIdx][colIdx - 1]);
                return true;
            }
            if (direction == MoveDirection.Right)
            {
                if (colIdx + 1 < rows[rowIdx].Count)
                    return FocusButton(rows[rowIdx][colIdx + 1]);
                return true;
            }
            if (direction == MoveDirection.Down)
            {
                int nextRow = (rowIdx + 1) % rows.Count;
                int nextCol = Mathf.Min(colIdx, rows[nextRow].Count - 1);
                return FocusButton(rows[nextRow][nextCol]);
            }
            if (direction == MoveDirection.Up)
            {
                int prevRow = (rowIdx - 1 + rows.Count) % rows.Count;
                int prevCol = Mathf.Min(colIdx, rows[prevRow].Count - 1);
                return FocusButton(rows[prevRow][prevCol]);
            }
            return true;
        }

        private List<List<AccessibleButton>> BuildNavigationRows()
        {
            var rows = new List<List<AccessibleButton>>();
            AddRow(rows, musicMuteButton, musicMinusButton, musicPlusButton, closeButton);
            AddRow(rows, sfxMuteButton, sfxMinusButton, sfxPlusButton);
            AddRow(rows, displayModePrevButton, displayModeNextButton);
            AddRow(rows, reducedMotionButton);
            if (ShowingReturnToMenu)
                AddRow(rows, returnToMenuButton);
            return rows;
        }

        private static void AddRow(List<List<AccessibleButton>> rows, params AccessibleButton[] buttons)
        {
            var row = new List<AccessibleButton>();
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i] != null && buttons[i].gameObject.activeInHierarchy && buttons[i].IsInteractable())
                    row.Add(buttons[i]);
            if (row.Count > 0)
                rows.Add(row);
        }

        private bool FocusFirstControl()
        {
            if (EventSystem.current != null)
                EventSystem.current.sendNavigationEvents = true;
            if (FocusButton(musicMuteButton)) return true;
            if (FocusButton(displayModePrevButton)) return true;
            return FocusButton(closeButton);
        }

        private static bool FocusButton(AccessibleButton btn)
        {
            if (btn == null || !btn.gameObject.activeInHierarchy || !btn.IsInteractable())
                return false;
            EventSystem.current?.SetSelectedGameObject(btn.gameObject);
            return true;
        }
    }
}
