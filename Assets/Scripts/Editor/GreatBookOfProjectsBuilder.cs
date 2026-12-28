using System;
using System.IO;
using System.Linq;
using MeuPequenoReino;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MeuPequenoReino.Editor
{
    /// <summary>
    /// Authorial asset importer and reusable prefab builder for GLP-01 (Great Book of Projects).
    /// Configures texture import metadata, creates GreatBookIllustrationCatalog.asset,
    /// builds GreatBookCatalogItem.prefab and GreatBookOfProjects.prefab, and wires VillageHUD in GameUI.prefab.
    /// </summary>
    public static class GreatBookOfProjectsBuilder
    {
        private const string ArtRoot = "Assets/Art/Converted/UI/GreatBook";
        private const string HudArtRoot = "Assets/Art/Converted/UI/VillageHUD";
        private const string TrialArtRoot = "Assets/Art/Converted/UI/TrialUI";
        private const string MenuArtRoot = "Assets/Art/Converted/UI/ExperimentalMenu";

        private const string CatalogAssetPath = "Assets/Data/GreatBookIllustrationCatalog.asset";
        private const string ItemPrefabPath = "Assets/Prefabs/UI/GreatBookCatalogItem.prefab";
        private const string BookPrefabPath = "Assets/Prefabs/UI/GreatBookOfProjects.prefab";
        private const string GameUIPrefabPath = "Assets/Prefabs/UI/GameUI.prefab";

        [MenuItem("Meu Pequeno Reino/GLP-01 — Construir Grande Livro de Projetos")]
        public static void BuildAll()
        {
            ConfigureTextureImporters();
            var catalog = BuildOrUpdateCatalog();
            var itemPrefab = BuildCatalogItemPrefab(catalog);
            var bookPrefab = BuildBookPrefab(catalog, itemPrefab);
            WireIntoGameUIPrefab(bookPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[GLP-01] Great Book of Projects assets, catalog, prefabs and GameUI wiring completed.");
        }

        private static void ConfigureTextureImporters()
        {
            AssetDatabase.Refresh();

            ConfigureSprite($"{ArtRoot}/GreatBookSpread.png", FilterMode.Point, 2048, TextureImporterCompression.Uncompressed);

            string[] names = { "Casa", "Observatorio", "Museu", "Ferraria", "Ponte", "Moinho" };
            foreach (var name in names)
            {
                ConfigureSprite($"{ArtRoot}/BookIllust_{name}_Color.png", FilterMode.Bilinear, 512, TextureImporterCompression.CompressedHQ);
                ConfigureSprite($"{ArtRoot}/BookIllust_{name}_Ink.png", FilterMode.Bilinear, 512, TextureImporterCompression.CompressedHQ);
                ConfigureSprite($"{ArtRoot}/BookIllust_{name}_Silhouette.png", FilterMode.Bilinear, 512, TextureImporterCompression.CompressedHQ);
            }
        }

        private static void ConfigureSprite(string path, FilterMode filterMode, int maxSize, TextureImporterCompression compression)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
                throw new InvalidOperationException($"Missing texture asset at {path}");

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (importer.filterMode != filterMode) { importer.filterMode = filterMode; dirty = true; }
            if (importer.maxTextureSize != maxSize) { importer.maxTextureSize = maxSize; dirty = true; }
            if (importer.textureCompression != compression) { importer.textureCompression = compression; dirty = true; }
            if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }

            if (dirty)
                importer.SaveAndReimport();
        }

        private static GreatBookIllustrationCatalog BuildOrUpdateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<GreatBookIllustrationCatalog>(CatalogAssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<GreatBookIllustrationCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogAssetPath);
            }

            catalog.initialHouse = new GreatBookIllustrationCatalog.IllustrationSet
            {
                displayName = "Primeira Casa",
                colorIllustration = LoadSprite($"{ArtRoot}/BookIllust_Casa_Color.png"),
                inkIllustration = LoadSprite($"{ArtRoot}/BookIllust_Casa_Ink.png"),
                silhouetteIllustration = LoadSprite($"{ArtRoot}/BookIllust_Casa_Silhouette.png")
            };

            var map = new (string buildingAsset, string artKey)[]
            {
                ("Assets/Data/Buildings/Observatorio.asset", "Observatorio"),
                ("Assets/Data/Buildings/Museu.asset", "Museu"),
                ("Assets/Data/Buildings/Ferraria.asset", "Ferraria"),
                ("Assets/Data/Buildings/Ponte.asset", "Ponte"),
                ("Assets/Data/Buildings/Moinho.asset", "Moinho")
            };

            catalog.buildings = map.Select(pair => new GreatBookIllustrationCatalog.BuildingIllustrationEntry
            {
                building = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(pair.buildingAsset),
                colorIllustration = LoadSprite($"{ArtRoot}/BookIllust_{pair.artKey}_Color.png"),
                inkIllustration = LoadSprite($"{ArtRoot}/BookIllust_{pair.artKey}_Ink.png"),
                silhouetteIllustration = LoadSprite($"{ArtRoot}/BookIllust_{pair.artKey}_Silhouette.png")
            }).ToArray();

            catalog.bookSpreadSprite = LoadSprite($"{ArtRoot}/GreatBookSpread.png");
            catalog.checkmarkSprite = LoadSprite($"{HudArtRoot}/IconCheckmark.png");
            catalog.padlockSprite = LoadSprite($"{HudArtRoot}/IconPadlock.png");
            catalog.dependencyArrowSprite = LoadSprite($"{HudArtRoot}/IconDependencyArrow.png");
            catalog.progressEmptySprite = LoadSprite($"{TrialArtRoot}/TrialProgressEmpty.png");
            catalog.progressFilledSprite = LoadSprite($"{TrialArtRoot}/TrialProgressFilled.png");
            catalog.closeCrossSprite = LoadSprite($"{HudArtRoot}/IconCancelCross.png");
            catalog.confirmPlateSprite = LoadSprite($"{HudArtRoot}/ButtonConfirmPlate.png");
            catalog.cancelPlateSprite = LoadSprite($"{HudArtRoot}/HudSquareButtonNormal.png");
            catalog.resumeIconSprite = LoadSprite($"{HudArtRoot}/IconReturnToTrial.png");
            catalog.observatoryIconSprite = LoadSprite($"{TrialArtRoot}/IconTutorialAdvanceArrow.png");
            catalog.keyboardFocusSprite = LoadSprite($"{MenuArtRoot}/KeyboardFocus.png");
            catalog.pageArrowSprite = LoadSprite($"{TrialArtRoot}/IconTutorialAdvanceArrow.png");

            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        private static GreatBookCatalogItemView BuildCatalogItemPrefab(GreatBookIllustrationCatalog catalog)
        {
            var root = new GameObject("GreatBookCatalogItem", typeof(RectTransform), typeof(Image), typeof(AccessibleButton), typeof(GreatBookCatalogItemView));
            var rootRect = (RectTransform)root.transform;
            rootRect.sizeDelta = new Vector2(220f, 180f);

            // Base transparent hit target with subtle warm-ink hover tint
            var baseImg = root.GetComponent<Image>();
            baseImg.color = new Color(0.76f, 0.64f, 0.44f, 0.08f);
            baseImg.raycastTarget = true;

            // Selected parchment backing
            var selBg = CreateImage(root.transform, "SelectedBackdrop", null, new Color(0.84f, 0.72f, 0.47f, 0.44f));
            Stretch(selBg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            selBg.raycastTarget = false;
            selBg.enabled = false;

            // Subtle parchment-ink outline frame for available/selected state
            var availFrame = CreateImage(root.transform, "AvailableBorder", catalog.keyboardFocusSprite, new Color(0.55f, 0.39f, 0.21f, 0.45f));
            Stretch(availFrame.rectTransform, Vector2.zero, Vector2.one, new Vector2(2f, 2f), new Vector2(-2f, -2f));
            availFrame.type = Image.Type.Sliced;
            availFrame.raycastTarget = false;

            // High-contrast golden keyboard focus frame
            var focusFrame = CreateImage(root.transform, "KeyboardFocus", catalog.keyboardFocusSprite, new Color32(255, 224, 138, 255));
            Stretch(focusFrame.rectTransform, Vector2.zero, Vector2.one, new Vector2(-4f, -4f), new Vector2(4f, 4f));
            focusFrame.type = Image.Type.Sliced;
            focusFrame.raycastTarget = false;
            focusFrame.enabled = false;

            // Illustration container (dominant element in tile)
            var illustRoot = new GameObject("Illustration", typeof(RectTransform));
            illustRoot.transform.SetParent(root.transform, false);
            Stretch((RectTransform)illustRoot.transform, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.94f), Vector2.zero, Vector2.zero);

            var sil = CreateImage(illustRoot.transform, "Silhouette", null, Color.black);
            Stretch(sil.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            sil.preserveAspect = true;
            sil.raycastTarget = false;

            var ink = CreateImage(illustRoot.transform, "Ink", null, Color.white);
            Stretch(ink.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            ink.preserveAspect = true;
            ink.raycastTarget = false;

            var col = CreateImage(illustRoot.transform, "Color", null, Color.white);
            Stretch(col.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            col.preserveAspect = true;
            col.raycastTarget = false;

            // Corner state badges (shape-redundant, no text clutter)
            var check = CreateImage(root.transform, "CheckmarkBadge", catalog.checkmarkSprite, Color.white);
            Stretch(check.rectTransform, new Vector2(0.73f, 0.08f), new Vector2(0.94f, 0.34f), Vector2.zero, Vector2.zero);
            check.preserveAspect = true;
            check.raycastTarget = false;

            var padlock = CreateImage(root.transform, "PadlockBadge", catalog.padlockSprite, Color.white);
            Stretch(padlock.rectTransform, new Vector2(0.73f, 0.08f), new Vector2(0.94f, 0.36f), Vector2.zero, Vector2.zero);
            padlock.preserveAspect = true;
            padlock.raycastTarget = false;

            // Mini visual progress orbs strip for IN_PROGRESS
            var progGo = new GameObject("ProgressStrip", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            progGo.transform.SetParent(root.transform, false);
            Stretch((RectTransform)progGo.transform, new Vector2(0.14f, 0.03f), new Vector2(0.86f, 0.17f), Vector2.zero, Vector2.zero);
            var hlg = progGo.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.spacing = 4f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            var dots = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var dot = CreateImage(progGo.transform, $"Orb_{i}", catalog.progressEmptySprite, Color.white);
                dot.preserveAspect = true;
                dot.raycastTarget = false;
                var le = dot.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 18f;
                le.preferredHeight = 18f;
                dots[i] = dot;
            }

            var btn = root.GetComponent<AccessibleButton>();
            btn.targetGraphic = baseImg;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = btn.colors;
            colors.normalColor = new Color(0.76f, 0.64f, 0.44f, 0.06f);
            colors.highlightedColor = new Color(0.86f, 0.74f, 0.49f, 0.34f);
            colors.pressedColor = new Color(0.75f, 0.61f, 0.36f, 0.48f);
            colors.selectedColor = new Color(0.84f, 0.72f, 0.47f, 0.38f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
            SetPrivateField(btn, "keyboardFocus", focusFrame);

            var item = root.GetComponent<GreatBookCatalogItemView>();
            item.button = btn;
            item.selectedBackdrop = selBg;
            item.availableBorder = availFrame;
            item.silhouetteImage = sil;
            item.inkImage = ink;
            item.colorImage = col;
            item.checkmarkBadge = check;
            item.padlockBadge = padlock;
            item.progressStripRoot = progGo;
            item.miniProgressDots = dots;
            SetLayerRecursively(root, 5);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, ItemPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<GreatBookCatalogItemView>();
        }

        private static GreatBookView BuildBookPrefab(GreatBookIllustrationCatalog catalog, GreatBookCatalogItemView itemPrefab)
        {
            Font uiFont = LoadDefaultUiFont();

            var root = new GameObject("GreatBookOfProjects", typeof(RectTransform), typeof(GreatBookView));
            Stretch((RectTransform)root.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            // Dimmed modal overlay root (toggled active/inactive by Open/Close)
            var modal = new GameObject("ModalRoot", typeof(RectTransform), typeof(Image));
            modal.transform.SetParent(root.transform, false);
            Stretch((RectTransform)modal.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dimmer = modal.GetComponent<Image>();
            dimmer.color = new Color(0.06f, 0.04f, 0.03f, 0.66f);
            dimmer.raycastTarget = true;

            // Safe viewport padding so book fits cleanly below top HUD bar at 1024x768, 1280x720, and 1600x900
            var safeArea = new GameObject("SafeViewport", typeof(RectTransform));
            safeArea.transform.SetParent(modal.transform, false);
            Stretch((RectTransform)safeArea.transform, new Vector2(0.04f, 0.035f), new Vector2(0.96f, 0.885f), Vector2.zero, Vector2.zero);

            // Aspect-locked open medieval book spread
            var bookGo = new GameObject("BookSpread", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
            bookGo.transform.SetParent(safeArea.transform, false);
            Stretch((RectTransform)bookGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var bookImg = bookGo.GetComponent<Image>();
            bookImg.sprite = catalog.bookSpreadSprite;
            bookImg.color = Color.white;
            bookImg.preserveAspect = true;
            bookImg.raycastTarget = true;

            var fitter = bookGo.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            float spreadAspect = catalog.bookSpreadSprite != null && catalog.bookSpreadSprite.rect.height > 1f
                ? catalog.bookSpreadSprite.rect.width / catalog.bookSpreadSprite.rect.height
                : 1.65f;
            fitter.aspectRatio = spreadAspect;

            // ================= LEFT PAGE — PROJECT CATALOG =================
            var leftPage = new GameObject("LeftPageCatalog", typeof(RectTransform));
            leftPage.transform.SetParent(bookGo.transform, false);
            Stretch((RectTransform)leftPage.transform, new Vector2(0.070f, 0.115f), new Vector2(0.475f, 0.905f), Vector2.zero, Vector2.zero);

            // 2 columns x 3 rows grid with clean breathing space (proportional anchors -> crisp at 1024x768..1600x900!)
            var slots = new GreatBookCatalogItemView[GreatBookView.ItemsPerPage];
            const int cols = 2;
            const int rows = 3;
            float cellW = 1f / cols;
            float cellH = 1f / rows;
            float padX = 0.025f;
            float padY = 0.022f;

            for (int i = 0; i < GreatBookView.ItemsPerPage; i++)
            {
                int r = i / cols;
                int c = i % cols;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(itemPrefab.gameObject, leftPage.transform);
                inst.name = $"CatalogSlot_{i}";
                var rt = (RectTransform)inst.transform;
                float xMin = c * cellW + padX;
                float xMax = (c + 1) * cellW - padX;
                float yMax = 1f - r * cellH - padY;
                float yMin = 1f - (r + 1) * cellH + padY;
                Stretch(rt, new Vector2(xMin, yMin), new Vector2(xMax, yMax), Vector2.zero, Vector2.zero);
                slots[i] = inst.GetComponent<GreatBookCatalogItemView>();
            }

            // Optional pagination buttons (hidden when <= 6 projects; future-proof!)
            var prevBtn = CreateIconButton(bookGo.transform, "PreviousPageButton", catalog.confirmPlateSprite, catalog.pageArrowSprite, catalog.keyboardFocusSprite, flipX: true);
            Stretch((RectTransform)prevBtn.transform, new Vector2(0.10f, 0.055f), new Vector2(0.16f, 0.110f), Vector2.zero, Vector2.zero);
            prevBtn.gameObject.SetActive(false);

            var nextBtn = CreateIconButton(bookGo.transform, "NextPageButton", catalog.confirmPlateSprite, catalog.pageArrowSprite, catalog.keyboardFocusSprite, flipX: false);
            Stretch((RectTransform)nextBtn.transform, new Vector2(0.38f, 0.055f), new Vector2(0.44f, 0.110f), Vector2.zero, Vector2.zero);
            nextBtn.gameObject.SetActive(false);

            // ================= RIGHT PAGE — SELECTED PROJECT =================
            var rightPage = new GameObject("RightPageDetail", typeof(RectTransform));
            rightPage.transform.SetParent(bookGo.transform, false);
            Stretch((RectTransform)rightPage.transform, new Vector2(0.525f, 0.100f), new Vector2(0.930f, 0.905f), Vector2.zero, Vector2.zero);

            // Simple Portuguese title at top of right page
            var titleGo = new GameObject("ProjectTitle", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(rightPage.transform, false);
            Stretch((RectTransform)titleGo.transform, new Vector2(0.05f, 0.855f), new Vector2(0.95f, 0.965f), Vector2.zero, Vector2.zero);
            var titleText = titleGo.GetComponent<Text>();
            titleText.font = uiFont;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = new Color32(62, 41, 22, 255);
            titleText.resizeTextForBestFit = true;
            titleText.resizeTextMinSize = 20;
            titleText.resizeTextMaxSize = 38;
            titleText.raycastTarget = false;
            titleText.text = "Observatório";

            // Subtle sepia hairline rule under title (minimalist manuscript divider)
            var rule = CreateImage(rightPage.transform, "TitleRule", null, new Color32(138, 106, 68, 120));
            Stretch(rule.rectTransform, new Vector2(0.22f, 0.844f), new Vector2(0.78f, 0.848f), Vector2.zero, Vector2.zero);
            rule.raycastTarget = false;

            // Dominant architectural illustration area
            var detailIllust = new GameObject("DetailIllustration", typeof(RectTransform));
            detailIllust.transform.SetParent(rightPage.transform, false);
            Stretch((RectTransform)detailIllust.transform, new Vector2(0.08f, 0.285f), new Vector2(0.92f, 0.825f), Vector2.zero, Vector2.zero);

            var dSil = CreateImage(detailIllust.transform, "Silhouette", null, Color.black);
            Stretch(dSil.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dSil.preserveAspect = true;
            dSil.raycastTarget = false;

            var dInk = CreateImage(detailIllust.transform, "Ink", null, Color.white);
            Stretch(dInk.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dInk.preserveAspect = true;
            dInk.raycastTarget = false;

            var dCol = CreateImage(detailIllust.transform, "Color", null, Color.white);
            Stretch(dCol.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            dCol.preserveAspect = true;
            dCol.raycastTarget = false;

            // Discrete checkmark badge for COMPLETED (top-right of illustration frame)
            var dCheck = CreateImage(detailIllust.transform, "CompletedCheckmark", catalog.checkmarkSprite, Color.white);
            Stretch(dCheck.rectTransform, new Vector2(0.78f, 0.78f), new Vector2(0.97f, 0.97f), Vector2.zero, Vector2.zero);
            dCheck.preserveAspect = true;
            dCheck.raycastTarget = false;

            // Recognizable padlock badge for LOCKED (centered lower-right on silhouette)
            var dLock = CreateImage(detailIllust.transform, "LockedPadlock", catalog.padlockSprite, Color.white);
            Stretch(dLock.rectTransform, new Vector2(0.39f, 0.35f), new Vector2(0.61f, 0.65f), Vector2.zero, Vector2.zero);
            dLock.preserveAspect = true;
            dLock.raycastTarget = false;

            // Visual progress orbs row (IN_PROGRESS)
            var progRow = new GameObject("ProgressOrbsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            progRow.transform.SetParent(rightPage.transform, false);
            Stretch((RectTransform)progRow.transform, new Vector2(0.14f, 0.175f), new Vector2(0.86f, 0.265f), Vector2.zero, Vector2.zero);
            var phlg = progRow.GetComponent<HorizontalLayoutGroup>();
            phlg.childAlignment = TextAnchor.MiddleCenter;
            phlg.spacing = 12f;
            phlg.childControlWidth = true;
            phlg.childControlHeight = true;
            phlg.childForceExpandWidth = false;
            phlg.childForceExpandHeight = true;

            var orbs = new Image[5];
            for (int i = 0; i < 5; i++)
            {
                var orb = CreateImage(progRow.transform, $"ProgressOrb_{i}", catalog.progressEmptySprite, Color.white);
                orb.preserveAspect = true;
                orb.raycastTarget = false;
                var le = orb.gameObject.AddComponent<LayoutElement>();
                le.preferredWidth = 42f;
                le.preferredHeight = 42f;
                orbs[i] = orb;
            }

            // Visual dependency strip (LOCKED): [Prereq state-aware] -> [Arrow] -> [Target silhouette]
            var depRoot = new GameObject("DependencyStrip", typeof(RectTransform));
            depRoot.transform.SetParent(rightPage.transform, false);
            Stretch((RectTransform)depRoot.transform, new Vector2(0.08f, 0.045f), new Vector2(0.92f, 0.260f), Vector2.zero, Vector2.zero);

            var depBg = CreateImage(depRoot.transform, "DependencyParchmentTint", null, new Color(0.74f, 0.61f, 0.40f, 0.20f));
            Stretch(depBg.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            depBg.raycastTarget = false;

            var prereqSlot = new GameObject("PrerequisitePreview", typeof(RectTransform));
            prereqSlot.transform.SetParent(depRoot.transform, false);
            Stretch((RectTransform)prereqSlot.transform, new Vector2(0.06f, 0.08f), new Vector2(0.38f, 0.92f), Vector2.zero, Vector2.zero);

            var pSil = CreateImage(prereqSlot.transform, "PrereqSilhouette", null, Color.black);
            Stretch(pSil.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pSil.preserveAspect = true; pSil.raycastTarget = false;

            var pInk = CreateImage(prereqSlot.transform, "PrereqInk", null, Color.white);
            Stretch(pInk.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pInk.preserveAspect = true; pInk.raycastTarget = false;

            var pCol = CreateImage(prereqSlot.transform, "PrereqColor", null, Color.white);
            Stretch(pCol.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            pCol.preserveAspect = true; pCol.raycastTarget = false;

            var pCheck = CreateImage(prereqSlot.transform, "PrereqCheck", catalog.checkmarkSprite, Color.white);
            Stretch(pCheck.rectTransform, new Vector2(0.72f, 0.04f), new Vector2(0.98f, 0.36f), Vector2.zero, Vector2.zero);
            pCheck.preserveAspect = true; pCheck.raycastTarget = false;

            var pLock = CreateImage(prereqSlot.transform, "PrereqLock", catalog.padlockSprite, Color.white);
            Stretch(pLock.rectTransform, new Vector2(0.72f, 0.04f), new Vector2(0.98f, 0.36f), Vector2.zero, Vector2.zero);
            pLock.preserveAspect = true; pLock.raycastTarget = false;

            var depArrow = CreateImage(depRoot.transform, "DependencyArrow", catalog.dependencyArrowSprite, Color.white);
            Stretch(depArrow.rectTransform, new Vector2(0.41f, 0.28f), new Vector2(0.59f, 0.72f), Vector2.zero, Vector2.zero);
            depArrow.preserveAspect = true;
            depArrow.raycastTarget = false;

            var targetDepSil = CreateImage(depRoot.transform, "TargetSilhouette", null, Color.black);
            Stretch(targetDepSil.rectTransform, new Vector2(0.62f, 0.08f), new Vector2(0.94f, 0.92f), Vector2.zero, Vector2.zero);
            targetDepSil.preserveAspect = true;
            targetDepSil.raycastTarget = false;

            // Contextual Primary Action Button (AVAILABLE -> Start, IN_PROGRESS -> Resume, Completed Observatory -> Open)
            var actionBtn = CreateIconButton(rightPage.transform, "PrimaryActionButton", catalog.confirmPlateSprite, catalog.checkmarkSprite, catalog.keyboardFocusSprite, flipX: false, iconScale: 0.62f);
            Stretch((RectTransform)actionBtn.transform, new Vector2(0.28f, 0.035f), new Vector2(0.72f, 0.165f), Vector2.zero, Vector2.zero);
            var actionIcon = actionBtn.transform.Find("Icon").GetComponent<Image>();

            // Close Button anchored cleanly at top-right corner of the book cover (exact 1:1 square relative to spread aspect, zero AspectRatioFitter NaN!)
            var closeBtn = CreateIconButton(bookGo.transform, "CloseBookButton", catalog.cancelPlateSprite, catalog.closeCrossSprite, catalog.keyboardFocusSprite, flipX: false, iconScale: 0.56f);
            float closeW = 0.066f;
            float closeH = closeW * spreadAspect;
            Stretch((RectTransform)closeBtn.transform, new Vector2(0.992f - closeW, 0.994f - closeH), new Vector2(0.992f, 0.994f), Vector2.zero, Vector2.zero);

            // Wire GreatBookView references
            var view = root.GetComponent<GreatBookView>();
            view.catalog = catalog;
            view.modalRoot = modal;
            view.bookSpreadImage = bookImg;
            view.closeButton = closeBtn;
            view.catalogSlots = slots;
            view.previousPageButton = prevBtn;
            view.nextPageButton = nextBtn;
            view.projectTitleLabel = titleText;
            view.detailSilhouetteImage = dSil;
            view.detailInkImage = dInk;
            view.detailColorImage = dCol;
            view.detailCheckmarkBadge = dCheck;
            view.detailPadlockBadge = dLock;
            view.progressRowRoot = progRow;
            view.progressOrbs = orbs;
            view.dependencyStripRoot = depRoot;
            view.prereqSilhouetteImage = pSil;
            view.prereqInkImage = pInk;
            view.prereqColorImage = pCol;
            view.prereqCheckBadge = pCheck;
            view.prereqPadlockBadge = pLock;
            view.dependencyArrowImage = depArrow;
            view.targetDepSilhouetteImage = targetDepSil;
            view.primaryActionButton = actionBtn;
            view.primaryActionPlate = actionBtn.GetComponent<Image>();
            view.primaryActionIcon = actionIcon;

            modal.SetActive(false);
            SetLayerRecursively(root, 5);

            var saved = PrefabUtility.SaveAsPrefabAsset(root, BookPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return saved.GetComponent<GreatBookView>();
        }

        private static void WireIntoGameUIPrefab(GreatBookView bookPrefab)
        {
            var contents = PrefabUtility.LoadPrefabContents(GameUIPrefabPath);
            try
            {
                var villageHud = contents.GetComponentInChildren<VillageHUD>(true);
                if (villageHud == null)
                    throw new InvalidOperationException("VillageHUD not found in GameUI.prefab.");

                var existing = villageHud.GetComponentInChildren<GreatBookView>(true);
                if (existing != null)
                    UnityEngine.Object.DestroyImmediate(existing.gameObject);

                var inst = (GameObject)PrefabUtility.InstantiatePrefab(bookPrefab.gameObject, villageHud.transform);
                inst.name = "GreatBookOfProjects";
                Stretch((RectTransform)inst.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                inst.transform.SetAsLastSibling();

                villageHud.greatBookView = inst.GetComponent<GreatBookView>();
                EditorUtility.SetDirty(villageHud);

                PrefabUtility.SaveAsPrefabAsset(contents, GameUIPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static AccessibleButton CreateIconButton(
            Transform parent,
            string name,
            Sprite plateSprite,
            Sprite iconSprite,
            Sprite focusSprite,
            bool flipX,
            float iconScale = 0.66f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(AccessibleButton));
            go.transform.SetParent(parent, false);

            var plate = go.GetComponent<Image>();
            plate.sprite = plateSprite;
            plate.color = Color.white;
            plate.preserveAspect = false;
            plate.type = plateSprite != null && plateSprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            plate.raycastTarget = true;

            var focus = CreateImage(go.transform, "KeyboardFocus", focusSprite, new Color32(255, 226, 138, 255));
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
            btn.targetGraphic = plate;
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
            return btn;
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

        private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
                throw new InvalidOperationException($"Sprite not found at {path}");
            return sprite;
        }

        private static Font LoadDefaultUiFont()
        {
            // Reuse exact font used by VillageConstructionDialog for visual consistency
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
