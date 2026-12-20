using System;
using MeuPequenoReino;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino.Editor
{
    /// <summary>
    /// Authorial prefab and catalog builder for UI-S01 (Settings and Secondary Interface Redesign).
    /// Creates SecondaryUIIconCatalog.asset, ActionConfirmationDialog.prefab, SettingsDialog.prefab,
    /// KingdomCompletionBanner.prefab, adds the minimalist top-left Settings gear to Menu.prefab,
    /// and wires all secondary interfaces into GameUI.prefab cleanly without modifying Trial.prefab.
    /// </summary>
    public static class SecondaryUIRedesignBuilder
    {
        private const string HudArtRoot = "Assets/Art/Converted/UI/VillageHUD";
        private const string TrialArtRoot = "Assets/Art/Converted/UI/TrialUI";
        private const string MenuArtRoot = "Assets/Art/Converted/UI/ExperimentalMenu";

        private const string CatalogAssetPath = "Assets/Data/SecondaryUIIconCatalog.asset";
        private const string ConfirmPrefabPath = "Assets/Prefabs/UI/ActionConfirmationDialog.prefab";
        private const string SettingsPrefabPath = "Assets/Prefabs/UI/SettingsDialog.prefab";
        private const string BannerPrefabPath = "Assets/Prefabs/UI/KingdomCompletionBanner.prefab";
        private const string MenuPrefabPath = "Assets/Prefabs/UI/Menu.prefab";
        private const string GameUIPrefabPath = "Assets/Prefabs/UI/GameUI.prefab";

        private static readonly Color32 InkDark = new Color32(46, 26, 11, 255);
        private static readonly Color32 InkMuted = new Color32(92, 60, 32, 255);
        private static readonly Color32 WarmCream = new Color32(255, 246, 229, 255);
        private static readonly Color32 FocusGold = new Color32(255, 226, 138, 255);
        private static readonly Color32 RowStripTint = new Color32(214, 191, 148, 92);

        [MenuItem("Meu Pequeno Reino/UI-S01 — Construir Interfaces Secundárias")]
        public static void BuildAll()
        {
            var font = LoadDefaultUiFont();
            var catalog = BuildOrUpdateCatalog();
            var confirmPrefab = BuildConfirmationDialogPrefab(catalog, font);
            var settingsPrefab = BuildSettingsDialogPrefab(catalog, font);
            var bannerPrefab = BuildKingdomCompletionBannerPrefab(catalog, font);

            WireIntoMenuPrefab(catalog);
            WireIntoGameUIPrefab(catalog, settingsPrefab, confirmPrefab, bannerPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[UI-S01] Secondary UI catalog, prefabs, Menu gear, and GameUI wiring completed.");
        }

        private static SecondaryUIIconCatalog BuildOrUpdateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<SecondaryUIIconCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<SecondaryUIIconCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            // Reuse strictly approved authorial pixel-art sprites from the repository.
            // Dedicated bespoke slots remain separate fields so custom audio/display/crown sprites can drop in later with zero code changes.
            catalog.parchmentPanelSprite = LoadSprite($"{HudArtRoot}/PanelParchmentFrame.png");
            catalog.squarePlateSprite = LoadSprite($"{HudArtRoot}/HudSquareButtonNormal.png");
            catalog.confirmPlateSprite = LoadSprite($"{HudArtRoot}/ButtonConfirmPlate.png");
            catalog.cancelPlateSprite = LoadSprite($"{HudArtRoot}/ButtonCancelPlate.png");
            catalog.keyboardFocusSprite = LoadSprite($"{MenuArtRoot}/KeyboardFocus.png");

            catalog.settingsGearSprite = LoadSprite($"{HudArtRoot}/IconSettingsGear.png");
            catalog.checkmarkSprite = LoadSprite($"{HudArtRoot}/IconCheckmark.png");
            catalog.cancelCrossSprite = LoadSprite($"{HudArtRoot}/IconCancelCross.png");
            catalog.plusSprite = LoadSprite($"{HudArtRoot}/IconZoomIn.png");
            catalog.minusSprite = LoadSprite($"{HudArtRoot}/IconZoomOut.png");
            catalog.horizontalArrowSprite = LoadSprite($"{TrialArtRoot}/IconTutorialAdvanceArrow.png");
            catalog.orbEmptySprite = LoadSprite($"{TrialArtRoot}/TrialProgressEmpty.png");
            catalog.orbFilledSprite = LoadSprite($"{TrialArtRoot}/TrialProgressFilled.png");

            catalog.musicOnSprite = LoadSprite($"{HudArtRoot}/SettingsMusic.png");
            catalog.musicMutedSprite = LoadSprite($"{HudArtRoot}/SettingsMusicMuted.png");
            catalog.sfxOnSprite = LoadSprite($"{HudArtRoot}/SettingsSfx.png");
            catalog.sfxMutedSprite = LoadSprite($"{HudArtRoot}/SettingsSfxMuted.png");

            catalog.fullscreenSprite = LoadSprite($"{HudArtRoot}/SettingsFullscreen.png");
            catalog.windowedSprite = LoadSprite($"{HudArtRoot}/SettingsWindowed.png");
            catalog.reducedMotionOnSprite = LoadSprite($"{HudArtRoot}/SettingsReducedMotion.png");
            catalog.reducedMotionOffSprite = LoadSprite($"{HudArtRoot}/SettingsMotion.png");

            catalog.returnHomeSprite = LoadSprite($"{TrialArtRoot}/IconReturnToVillageCastle.png");
            catalog.restartSprite = LoadSprite($"{TrialArtRoot}/IconRetryNeutral.png");
            catalog.exitDoorSprite = LoadSprite($"{HudArtRoot}/IconReturnToTrial.png");
            catalog.kingdomCelebrationEmblemSprite = LoadSprite($"{TrialArtRoot}/IconReturnToVillageCastle.png");

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static ActionConfirmationDialog BuildConfirmationDialogPrefab(SecondaryUIIconCatalog catalog, Font font)
        {
            var root = new GameObject("ActionConfirmationDialog", typeof(RectTransform), typeof(ActionConfirmationDialog));
            Stretch((RectTransform)root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var modalRoot = new GameObject("ModalRoot", typeof(RectTransform));
            modalRoot.transform.SetParent(root.transform, false);
            Stretch((RectTransform)modalRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var dim = CreateImage(modalRoot.transform, "DimBackdrop", null, new Color(0.06f, 0.04f, 0.02f, 0.60f));
            Stretch(dim.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.raycastTarget = true;

            var card = CreateImage(modalRoot.transform, "DialogCard", catalog.parchmentPanelSprite, Color.white);
            card.type = catalog.parchmentPanelSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            card.raycastTarget = true;
            CenterFixed(card.rectTransform, new Vector2(540f, 340f), Vector2.zero);

            var title = CreateText(card.transform, "TitleLabel", "Confirmar?", font, 30, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 20;
            title.resizeTextMaxSize = 30;
            Stretch(title.rectTransform, new Vector2(0.08f, 0.72f), new Vector2(0.92f, 0.89f), Vector2.zero, Vector2.zero);

            var icon = CreateImage(card.transform, "ActionIcon", catalog.returnHomeSprite, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Stretch(icon.rectTransform, new Vector2(0.36f, 0.37f), new Vector2(0.64f, 0.69f), Vector2.zero, Vector2.zero);

            // LEFT = Red X Cancel (always safe default focus), RIGHT = Green Checkmark Confirm
            var cancelBtn = CreatePlateIconButton(
                card.transform, "CancelButton", catalog.cancelPlateSprite, catalog.cancelCrossSprite, catalog.keyboardFocusSprite, 0.56f);
            Stretch((RectTransform)cancelBtn.transform, new Vector2(0.13f, 0.11f), new Vector2(0.45f, 0.32f), Vector2.zero, Vector2.zero);

            var confirmBtn = CreatePlateIconButton(
                card.transform, "ConfirmButton", catalog.confirmPlateSprite, catalog.checkmarkSprite, catalog.keyboardFocusSprite, 0.56f);
            Stretch((RectTransform)confirmBtn.transform, new Vector2(0.55f, 0.11f), new Vector2(0.87f, 0.32f), Vector2.zero, Vector2.zero);

            var dialog = root.GetComponent<ActionConfirmationDialog>();
            dialog.modalRoot = modalRoot;
            dialog.titleLabel = title;
            dialog.actionIcon = icon;
            dialog.cancelButton = cancelBtn;
            dialog.confirmButton = confirmBtn;

            modalRoot.SetActive(false);
            SetLayerRecursively(root, 5);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, ConfirmPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<ActionConfirmationDialog>();
        }

        private static SettingsView BuildSettingsDialogPrefab(SecondaryUIIconCatalog catalog, Font font)
        {
            var root = new GameObject("SettingsDialog", typeof(RectTransform), typeof(SettingsView));
            Stretch((RectTransform)root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var modalRoot = new GameObject("ModalRoot", typeof(RectTransform));
            modalRoot.transform.SetParent(root.transform, false);
            Stretch((RectTransform)modalRoot.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var dim = CreateImage(modalRoot.transform, "DimBackdrop", null, new Color(0.06f, 0.04f, 0.02f, 0.58f));
            Stretch(dim.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dim.raycastTarget = true;

            var card = CreateImage(modalRoot.transform, "SettingsCard", catalog.parchmentPanelSprite, Color.white);
            card.type = catalog.parchmentPanelSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            card.raycastTarget = true;
            CenterFixed(card.rectTransform, new Vector2(700f, 560f), Vector2.zero);

            // Header: small gear + title (fixed top-anchored band so card height adapts cleanly for 4 vs 5 rows)
            var headerRow = new GameObject("HeaderRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            headerRow.transform.SetParent(card.transform, false);
            var headerRt = (RectTransform)headerRow.transform;
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.anchoredPosition = new Vector2(0f, -34f);
            headerRt.sizeDelta = new Vector2(-140f, 48f);
            var headerHlg = headerRow.GetComponent<HorizontalLayoutGroup>();
            headerHlg.childAlignment = TextAnchor.MiddleCenter;
            headerHlg.spacing = 12f;
            headerHlg.childControlWidth = false;
            headerHlg.childControlHeight = false;
            headerHlg.childForceExpandWidth = false;
            headerHlg.childForceExpandHeight = false;

            var headerGear = CreateImage(headerRow.transform, "HeaderGear", catalog.settingsGearSprite, Color.white);
            headerGear.preserveAspect = true;
            headerGear.raycastTarget = false;
            headerGear.rectTransform.sizeDelta = new Vector2(36f, 36f);

            var headerTitle = CreateText(headerRow.transform, "TitleLabel", "Configurações", font, 28, FontStyle.Bold, InkDark, TextAnchor.MiddleLeft);
            headerTitle.rectTransform.sizeDelta = new Vector2(240f, 44f);

            // Top-right close red X button inset cleanly inside the wooden corner stud (zero AspectRatioFitter NaN risk)
            var closeBtn = CreatePlateIconButton(
                card.transform, "CloseButton", catalog.squarePlateSprite, catalog.cancelCrossSprite, catalog.keyboardFocusSprite, 0.56f);
            var closeRt = (RectTransform)closeBtn.transform;
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-36f, -34f);
            closeRt.sizeDelta = new Vector2(46f, 46f);

            // Vertical content stack with fixed pixel insets so 4-row (Menu) and 5-row (Village) layouts align identically
            var stackGo = new GameObject("ControlsStack", typeof(RectTransform), typeof(VerticalLayoutGroup));
            stackGo.transform.SetParent(card.transform, false);
            Stretch((RectTransform)stackGo.transform, Vector2.zero, Vector2.one, new Vector2(56f, 40f), new Vector2(-56f, -96f));
            var vlg = stackGo.GetComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.spacing = 14f;
            vlg.padding = new RectOffset(4, 4, 4, 4);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var settings = root.GetComponent<SettingsView>();
            settings.catalog = catalog;
            settings.modalRoot = modalRoot;
            settings.settingsCardRect = card.rectTransform;
            settings.closeButton = closeBtn;

            // Row 1: Music volume
            BuildAudioRow(
                stackGo.transform, "MusicRow", "Música", catalog.musicOnSprite, catalog, font,
                out settings.musicMuteButton, out settings.musicIconImage, out settings.musicMutedCrossOverlay,
                out settings.musicMinusButton, out settings.musicPlusButton, out settings.musicOrbs);

            // Row 2: Sound effects volume
            BuildAudioRow(
                stackGo.transform, "SfxRow", "Efeitos", catalog.sfxOnSprite, catalog, font,
                out settings.sfxMuteButton, out settings.sfxIconImage, out settings.sfxMutedCrossOverlay,
                out settings.sfxMinusButton, out settings.sfxPlusButton, out settings.sfxOrbs);

            // Row 3: Two-state horizontal Display Mode selector (Tela cheia <-> Janela, no checkmark/checkbox)
            BuildDisplayModeSelectorRow(
                stackGo.transform, "DisplayModeRow", catalog, font,
                out settings.displayModeIcon, out settings.displayModePrevButton, out settings.displayModeLabel, out settings.displayModeNextButton);

            // Row 4: Reduced environmental motion toggle
            BuildToggleRow(
                stackGo.transform, "ReducedMotionRow", "Movimento reduzido: Não", catalog.reducedMotionOffSprite, catalog, font,
                out settings.reducedMotionButton, out settings.reducedMotionIcon, out settings.reducedMotionLabel, out settings.reducedMotionBadge);

            // Row 5: Contextual Return to Main Menu (active ONLY during an active game session)
            var returnRow = new GameObject("ReturnToMenuRow", typeof(RectTransform));
            returnRow.transform.SetParent(stackGo.transform, false);
            var returnRt = (RectTransform)returnRow.transform;
            returnRt.sizeDelta = new Vector2(0f, 66f);

            var returnBtn = CreateLabeledActionButton(
                returnRow.transform, "ReturnToMenuButton", "Voltar ao menu", catalog.cancelPlateSprite,
                catalog.returnHomeSprite, catalog.keyboardFocusSprite, font, WarmCream, withOutline: true);
            Stretch((RectTransform)returnBtn.transform, new Vector2(0.16f, 0.04f), new Vector2(0.84f, 0.96f), Vector2.zero, Vector2.zero);

            settings.returnToMenuRow = returnRow;
            settings.returnToMenuButton = returnBtn;

            modalRoot.SetActive(false);
            SetLayerRecursively(root, 5);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, SettingsPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<SettingsView>();
        }

        private static void BuildAudioRow(
            Transform parent,
            string rowName,
            string labelText,
            Sprite channelIconSprite,
            SecondaryUIIconCatalog catalog,
            Font font,
            out AccessibleButton muteBtn,
            out Image channelIcon,
            out Image mutedCross,
            out AccessibleButton minusBtn,
            out AccessibleButton plusBtn,
            out Image[] orbs)
        {
            var row = CreateImage(parent, rowName, null, RowStripTint);
            row.raycastTarget = false;
            row.rectTransform.sizeDelta = new Vector2(0f, 68f);

            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 12f;
            hlg.padding = new RectOffset(14, 14, 6, 6);
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Mute toggle button
            muteBtn = CreatePlateIconButton(
                row.transform, "MuteButton", null, channelIconSprite, catalog.keyboardFocusSprite, 0.60f);
            ((RectTransform)muteBtn.transform).sizeDelta = new Vector2(54f, 54f);
            channelIcon = muteBtn.transform.Find("Icon").GetComponent<Image>();
            // Retain the full 54×54 raycast target while the symbol receives hover/press feedback.
            muteBtn.GetComponent<Image>().color = Color.clear;
            muteBtn.targetGraphic = channelIcon;

            mutedCross = CreateImage(muteBtn.transform, "MutedCrossOverlay", catalog.cancelCrossSprite, Color.white);
            Stretch(mutedCross.rectTransform, new Vector2(0.18f, 0.18f), new Vector2(0.82f, 0.82f), Vector2.zero, Vector2.zero);
            mutedCross.preserveAspect = true;
            mutedCross.raycastTarget = false;
            mutedCross.gameObject.SetActive(false);

            // Compact text label
            var label = CreateText(row.transform, "Label", labelText, font, 21, FontStyle.Bold, InkDark, TextAnchor.MiddleLeft);
            label.rectTransform.sizeDelta = new Vector2(96f, 44f);

            // Minus stepper
            minusBtn = CreatePlateIconButton(
                row.transform, "MinusButton", catalog.squarePlateSprite, catalog.minusSprite, catalog.keyboardFocusSprite, 0.56f);
            ((RectTransform)minusBtn.transform).sizeDelta = new Vector2(48f, 48f);

            // 5 volume step orbs
            var orbsGo = new GameObject("VolumeOrbs", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            orbsGo.transform.SetParent(row.transform, false);
            ((RectTransform)orbsGo.transform).sizeDelta = new Vector2(214f, 40f);
            var orbsHlg = orbsGo.GetComponent<HorizontalLayoutGroup>();
            orbsHlg.childAlignment = TextAnchor.MiddleCenter;
            orbsHlg.spacing = 10f;
            orbsHlg.childControlWidth = false;
            orbsHlg.childControlHeight = false;
            orbsHlg.childForceExpandWidth = false;
            orbsHlg.childForceExpandHeight = false;

            orbs = new Image[GamePreferences.VolumeStepCount];
            for (int i = 0; i < orbs.Length; i++)
            {
                var orb = CreateImage(orbsGo.transform, $"Orb_{i + 1}", catalog.orbFilledSprite, Color.white);
                orb.preserveAspect = true;
                orb.raycastTarget = false;
                orb.rectTransform.sizeDelta = new Vector2(32f, 32f);
                orbs[i] = orb;
            }

            // Plus stepper
            plusBtn = CreatePlateIconButton(
                row.transform, "PlusButton", catalog.squarePlateSprite, catalog.plusSprite, catalog.keyboardFocusSprite, 0.56f);
            ((RectTransform)plusBtn.transform).sizeDelta = new Vector2(48f, 48f);
        }

        private static void BuildDisplayModeSelectorRow(
            Transform parent,
            string rowName,
            SecondaryUIIconCatalog catalog,
            Font font,
            out Image icon,
            out AccessibleButton prevBtn,
            out Text modeLabel,
            out AccessibleButton nextBtn)
        {
            var row = CreateImage(parent, rowName, null, RowStripTint);
            row.raycastTarget = false;
            row.rectTransform.sizeDelta = new Vector2(0f, 68f);

            var hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 12f;
            hlg.padding = new RectOffset(14, 14, 6, 6);
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            // Non-interactive visual category icon aligned with audio mute buttons above
            var iconHolder = new GameObject("IconHolder", typeof(RectTransform));
            iconHolder.transform.SetParent(row.transform, false);
            ((RectTransform)iconHolder.transform).sizeDelta = new Vector2(54f, 54f);
            icon = CreateImage(iconHolder.transform, "Icon", catalog.fullscreenSprite, Color.white);
            Stretch(icon.rectTransform, new Vector2(0.14f, 0.14f), new Vector2(0.86f, 0.86f), Vector2.zero, Vector2.zero);
            icon.preserveAspect = true;
            icon.raycastTarget = false;

            // Compact category label aligned with Música / Efeitos
            var categoryLabel = CreateText(row.transform, "CategoryLabel", "Tela", font, 21, FontStyle.Bold, InkDark, TextAnchor.MiddleLeft);
            categoryLabel.rectTransform.sizeDelta = new Vector2(96f, 44f);

            // Left horizontal arrow button (aligned with Minus buttons above)
            prevBtn = CreatePlateIconButton(
                row.transform, "PrevModeButton", catalog.squarePlateSprite, catalog.horizontalArrowSprite, catalog.keyboardFocusSprite, 0.56f, flipX: true);
            ((RectTransform)prevBtn.transform).sizeDelta = new Vector2(48f, 48f);

            // Explicit active mode display box (aligned with the 5 volume orbs above — neutral parchment, no checkmark)
            var valuePlate = CreateImage(row.transform, "ModeValuePlate", catalog.squarePlateSprite, new Color(0.98f, 0.95f, 0.89f, 0.96f));
            valuePlate.type = catalog.squarePlateSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            valuePlate.raycastTarget = false;
            valuePlate.rectTransform.sizeDelta = new Vector2(214f, 48f);

            modeLabel = CreateText(valuePlate.transform, "ModeLabel", "Tela cheia", font, 21, FontStyle.Bold, InkDark, TextAnchor.MiddleCenter);
            modeLabel.resizeTextForBestFit = true;
            modeLabel.resizeTextMinSize = 16;
            modeLabel.resizeTextMaxSize = 21;
            Stretch(modeLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(10f, 4f), new Vector2(-10f, -4f));

            // Right horizontal arrow button (aligned with Plus buttons above)
            nextBtn = CreatePlateIconButton(
                row.transform, "NextModeButton", catalog.squarePlateSprite, catalog.horizontalArrowSprite, catalog.keyboardFocusSprite, 0.56f, flipX: false);
            ((RectTransform)nextBtn.transform).sizeDelta = new Vector2(48f, 48f);
        }

        private static void BuildToggleRow(
            Transform parent,
            string rowName,
            string initialLabel,
            Sprite iconSprite,
            SecondaryUIIconCatalog catalog,
            Font font,
            out AccessibleButton button,
            out Image icon,
            out Text label,
            out Image stateBadge)
        {
            var go = new GameObject(rowName, typeof(RectTransform), typeof(Image), typeof(AccessibleButton));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(0f, 64f);

            var plate = go.GetComponent<Image>();
            plate.sprite = catalog.squarePlateSprite;
            plate.type = catalog.squarePlateSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            plate.color = new Color(0.98f, 0.95f, 0.89f, 1f);
            plate.raycastTarget = true;

            var focus = CreateImage(go.transform, "KeyboardFocus", catalog.keyboardFocusSprite, FocusGold);
            Stretch(focus.rectTransform, Vector2.zero, Vector2.one, new Vector2(-6f, -6f), new Vector2(6f, 6f));
            focus.type = Image.Type.Sliced;
            focus.raycastTarget = false;
            focus.enabled = false;

            var content = new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            content.transform.SetParent(go.transform, false);
            Stretch((RectTransform)content.transform, Vector2.zero, Vector2.one, new Vector2(18f, 8f), new Vector2(-18f, -8f));
            var hlg = content.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.spacing = 14f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            icon = CreateImage(content.transform, "Icon", iconSprite, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.sizeDelta = new Vector2(38f, 38f);

            label = CreateText(content.transform, "Label", initialLabel, font, 21, FontStyle.Bold, InkDark, TextAnchor.MiddleLeft);
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 16;
            label.resizeTextMaxSize = 21;
            label.rectTransform.sizeDelta = new Vector2(416f, 42f);

            stateBadge = CreateImage(content.transform, "StateBadge", catalog.orbEmptySprite, Color.white);
            stateBadge.preserveAspect = true;
            stateBadge.raycastTarget = false;
            stateBadge.rectTransform.sizeDelta = new Vector2(34f, 34f);

            button = go.GetComponent<AccessibleButton>();
            ConfigureAccessibleButton(button, plate, focus);
        }

        private static KingdomCompletionBanner BuildKingdomCompletionBannerPrefab(SecondaryUIIconCatalog catalog, Font font)
        {
            var root = new GameObject("KingdomCompletionBanner", typeof(RectTransform), typeof(KingdomCompletionBanner));
            Stretch((RectTransform)root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var bannerRoot = new GameObject("BannerRoot", typeof(RectTransform));
            bannerRoot.transform.SetParent(root.transform, false);
            var rt = (RectTransform)bannerRoot.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 24f);
            rt.sizeDelta = new Vector2(580f, 134f);

            var card = CreateImage(bannerRoot.transform, "BannerCard", catalog.parchmentPanelSprite, Color.white);
            card.type = catalog.parchmentPanelSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            card.raycastTarget = true;
            Stretch(card.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var emblem = CreateImage(card.transform, "Emblem", catalog.kingdomCelebrationEmblemSprite, Color.white);
            emblem.preserveAspect = true;
            emblem.raycastTarget = false;
            Stretch(emblem.rectTransform, new Vector2(0.06f, 0.22f), new Vector2(0.20f, 0.78f), Vector2.zero, Vector2.zero);

            var check = CreateImage(card.transform, "CheckmarkBadge", catalog.checkmarkSprite, Color.white);
            check.preserveAspect = true;
            check.raycastTarget = false;
            Stretch(check.rectTransform, new Vector2(0.16f, 0.19f), new Vector2(0.22f, 0.43f), Vector2.zero, Vector2.zero);

            var title = CreateText(card.transform, "TitleLabel", "Reino Completo!", font, 26, FontStyle.Bold, InkDark, TextAnchor.MiddleLeft);
            title.resizeTextForBestFit = true;
            title.resizeTextMinSize = 18;
            title.resizeTextMaxSize = 26;
            Stretch(title.rectTransform, new Vector2(0.24f, 0.47f), new Vector2(0.76f, 0.79f), Vector2.zero, Vector2.zero);

            var subtitle = CreateText(card.transform, "SubtitleLabel", "Explore sua vila", font, 18, FontStyle.Normal, InkMuted, TextAnchor.MiddleLeft);
            Stretch(subtitle.rectTransform, new Vector2(0.24f, 0.22f), new Vector2(0.76f, 0.49f), Vector2.zero, Vector2.zero);

            var continueBtn = CreatePlateIconButton(
                card.transform, "ContinueExploringButton", catalog.confirmPlateSprite, catalog.checkmarkSprite, catalog.keyboardFocusSprite, 0.56f);
            Stretch((RectTransform)continueBtn.transform, new Vector2(0.78f, 0.25f), new Vector2(0.93f, 0.75f), Vector2.zero, Vector2.zero);

            var banner = root.GetComponent<KingdomCompletionBanner>();
            banner.bannerRoot = bannerRoot;
            banner.emblemImage = emblem;
            banner.checkmarkImage = check;
            banner.titleLabel = title;
            banner.continueExploringButton = continueBtn;

            bannerRoot.SetActive(false);
            SetLayerRecursively(root, 5);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, BannerPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<KingdomCompletionBanner>();
        }

        private static void WireIntoMenuPrefab(SecondaryUIIconCatalog catalog)
        {
            var contents = PrefabUtility.LoadPrefabContents(MenuPrefabPath);
            try
            {
                var menuView = contents.GetComponent<MenuView>();
                if (menuView == null)
                    throw new InvalidOperationException("MenuView not found on Menu.prefab");

                // Remove any redundant upper-left gear from previous iteration
                var redundantGear = contents.transform.Find("MenuSettingsButton");
                if (redundantGear != null)
                    UnityEngine.Object.DestroyImmediate(redundantGear.gameObject);

                // Connect the existing text-based "Configurações" button in Menu.prefab
                Button existingSettingsBtn = null;
                var allButtons = contents.GetComponentsInChildren<Button>(true);
                for (int i = 0; i < allButtons.Length; i++)
                {
                    if (allButtons[i] != null && string.Equals(allButtons[i].name, "Configurações", StringComparison.Ordinal))
                    {
                        existingSettingsBtn = allButtons[i];
                        break;
                    }
                }
                if (existingSettingsBtn == null)
                    throw new InvalidOperationException("Existing 'Configurações' button not found on Menu.prefab");

                existingSettingsBtn.interactable = true;
                menuView.settingsButton = existingSettingsBtn;
                EditorUtility.SetDirty(existingSettingsBtn);
                EditorUtility.SetDirty(menuView);
                PrefabUtility.SaveAsPrefabAsset(contents, MenuPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void WireIntoGameUIPrefab(
            SecondaryUIIconCatalog catalog,
            SettingsView settingsPrefab,
            ActionConfirmationDialog confirmPrefab,
            KingdomCompletionBanner bannerPrefab)
        {
            var contents = PrefabUtility.LoadPrefabContents(GameUIPrefabPath);
            try
            {
                var gameUi = contents.GetComponent<GameUI>();
                if (gameUi == null)
                    throw new InvalidOperationException("GameUI not found on GameUI.prefab");

                Transform modalParent = gameUi.frame != null ? gameUi.frame : contents.transform;

                // Remove any previous instances cleanly (idempotent rebuild)
                var oldSettings = contents.GetComponentInChildren<SettingsView>(true);
                if (oldSettings != null)
                    UnityEngine.Object.DestroyImmediate(oldSettings.gameObject);

                var oldConfirm = contents.GetComponentInChildren<ActionConfirmationDialog>(true);
                if (oldConfirm != null)
                    UnityEngine.Object.DestroyImmediate(oldConfirm.gameObject);

                if (gameUi.village != null)
                {
                    var oldBanner = gameUi.village.GetComponentInChildren<KingdomCompletionBanner>(true);
                    if (oldBanner != null)
                        UnityEngine.Object.DestroyImmediate(oldBanner.gameObject);

                    var bannerInst = (GameObject)PrefabUtility.InstantiatePrefab(bannerPrefab.gameObject, gameUi.village.transform);
                    bannerInst.name = "KingdomCompletionBanner";
                    Stretch((RectTransform)bannerInst.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    // Place before construction dialog and Great Book so modals cover the banner cleanly
                    if (gameUi.village.constructionDialog != null)
                        bannerInst.transform.SetSiblingIndex(gameUi.village.constructionDialog.transform.GetSiblingIndex());
                    gameUi.village.completionBanner = bannerInst.GetComponent<KingdomCompletionBanner>();
                    if (gameUi.village.actionLabel != null)
                    {
                        gameUi.village.actionLabel.resizeTextForBestFit = true;
                        gameUi.village.actionLabel.resizeTextMinSize = 12;
                        gameUi.village.actionLabel.resizeTextMaxSize = 18;
                    }
                    EditorUtility.SetDirty(gameUi.village);
                }

                // SettingsDialog sits above both Menu and Village HUD
                var settingsInst = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab.gameObject, modalParent);
                settingsInst.name = "SettingsDialog";
                Stretch((RectTransform)settingsInst.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                settingsInst.transform.SetAsLastSibling();

                // ActionConfirmationDialog sits strictly on top of Settings, Menu, and Village HUD
                var confirmInst = (GameObject)PrefabUtility.InstantiatePrefab(confirmPrefab.gameObject, modalParent);
                confirmInst.name = "ActionConfirmationDialog";
                Stretch((RectTransform)confirmInst.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                confirmInst.transform.SetAsLastSibling();

                gameUi.settings = settingsInst.GetComponent<SettingsView>();
                gameUi.confirmation = confirmInst.GetComponent<ActionConfirmationDialog>();
                gameUi.secondaryIcons = catalog;

                EditorUtility.SetDirty(gameUi);
                PrefabUtility.SaveAsPrefabAsset(contents, GameUIPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static AccessibleButton CreatePlateIconButton(
            Transform parent,
            string name,
            Sprite plateSprite,
            Sprite iconSprite,
            Sprite focusSprite,
            float iconScale,
            bool flipX = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(AccessibleButton));
            go.transform.SetParent(parent, false);

            var plate = go.GetComponent<Image>();
            plate.sprite = plateSprite;
            plate.color = Color.white;
            plate.type = plateSprite != null && plateSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            plate.raycastTarget = true;

            var focus = CreateImage(go.transform, "KeyboardFocus", focusSprite, FocusGold);
            Stretch(focus.rectTransform, Vector2.zero, Vector2.one, new Vector2(-6f, -6f), new Vector2(6f, 6f));
            focus.type = Image.Type.Sliced;
            focus.raycastTarget = false;
            focus.enabled = false;

            var icon = CreateImage(go.transform, "Icon", iconSprite, Color.white);
            float pad = (1f - iconScale) * 0.5f;
            Stretch(icon.rectTransform, new Vector2(pad, pad), new Vector2(1f - pad, 1f - pad), Vector2.zero, Vector2.zero);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            if (flipX)
                icon.rectTransform.localScale = new Vector3(-1f, 1f, 1f);

            var btn = go.GetComponent<AccessibleButton>();
            ConfigureAccessibleButton(btn, plate, focus);
            return btn;
        }

        private static AccessibleButton CreateLabeledActionButton(
            Transform parent,
            string name,
            string text,
            Sprite plateSprite,
            Sprite iconSprite,
            Sprite focusSprite,
            Font font,
            Color textColor,
            bool withOutline)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(AccessibleButton));
            go.transform.SetParent(parent, false);

            var plate = go.GetComponent<Image>();
            plate.sprite = plateSprite;
            plate.color = Color.white;
            plate.type = plateSprite != null && plateSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            plate.raycastTarget = true;

            var focus = CreateImage(go.transform, "KeyboardFocus", focusSprite, FocusGold);
            Stretch(focus.rectTransform, Vector2.zero, Vector2.one, new Vector2(-6f, -6f), new Vector2(6f, 6f));
            focus.type = Image.Type.Sliced;
            focus.raycastTarget = false;
            focus.enabled = false;

            var row = new GameObject("Content", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            row.transform.SetParent(go.transform, false);
            Stretch((RectTransform)row.transform, Vector2.zero, Vector2.one, new Vector2(16f, 8f), new Vector2(-16f, -8f));
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 12f;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var icon = CreateImage(row.transform, "Icon", iconSprite, Color.white);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.sizeDelta = new Vector2(34f, 34f);

            var label = CreateText(row.transform, "Label", text, font, 22, FontStyle.Bold, textColor, TextAnchor.MiddleLeft);
            label.rectTransform.sizeDelta = new Vector2(200f, 38f);
            if (withOutline)
            {
                var shadow = label.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.14f, 0.06f, 0.03f, 0.85f);
                shadow.effectDistance = new Vector2(1.5f, -1.5f);
            }

            var btn = go.GetComponent<AccessibleButton>();
            ConfigureAccessibleButton(btn, plate, focus);
            return btn;
        }

        private static void ConfigureAccessibleButton(AccessibleButton btn, Graphic target, Image focus)
        {
            btn.targetGraphic = target;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.05f, 0.96f, 1f);
            colors.pressedColor = new Color(0.86f, 0.82f, 0.76f, 1f);
            colors.selectedColor = new Color(1.06f, 1.03f, 0.94f, 1f);
            colors.disabledColor = new Color(0.7f, 0.7f, 0.7f, 0.5f);
            colors.fadeDuration = 0f;
            btn.colors = colors;
            SetPrivateField(btn, "keyboardFocus", focus);
        }

        private static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private static Text CreateText(
            Transform parent,
            string name,
            string value,
            Font font,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var txt = go.GetComponent<Text>();
            txt.text = value;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.raycastTarget = false;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static void CenterFixed(RectTransform rt, Vector2 size, Vector2 pos)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        private static Sprite LoadSprite(string path, bool optional = false)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null && !optional)
                throw new InvalidOperationException($"Sprite not found at {path}");
            return sprite;
        }

        private static Font LoadDefaultUiFont()
        {
            var dlg = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/VillageConstructionDialog.prefab");
            if (dlg != null)
            {
                var txt = dlg.GetComponentInChildren<Text>(true);
                if (txt != null && txt.font != null)
                    return txt.font;
            }
            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursively(child.gameObject, layer);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field != null)
                field.SetValue(target, value);
        }
    }
}
