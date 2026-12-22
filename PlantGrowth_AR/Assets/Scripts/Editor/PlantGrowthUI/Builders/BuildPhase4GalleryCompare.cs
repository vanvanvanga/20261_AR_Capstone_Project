using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PlantGrowth;
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Builds modular Phase 4 prefabs (Screen_Gallery, Screen_Comparison), reassembles PlantARHudCanvas.prefab
/// in strict 10-layer SafeArea z-order preserving all Phase 2 & 3 bindings, re-wires AR_BeanTracking.unity,
/// and runs the automated 5-capture Phase 4 Verification Gate.
/// </summary>
public static class BuildPhase4GalleryCompare
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 4 - Build and Verify Gate")]
    public static void BuildAndVerifyPhase4()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 4 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");

        // Ensure all Phase 2 & Phase 3 modular prefabs exist.
        GameObject scanPrefab = RequirePrefab(ScreensFolder + "/Screen_ScanOverlay.prefab");
        GameObject hotspotPrefab = RequirePrefab(ScreensFolder + "/Screen_HotspotLayer.prefab");
        GameObject activePrefab = RequirePrefab(ScreensFolder + "/Screen_ActiveARHud.prefab");
        GameObject partsPrefab = RequirePrefab(ScreensFolder + "/Screen_PartsSheet.prefab");
        GameObject condPrefab = RequirePrefab(ScreensFolder + "/Screen_ConditionsSheet.prefab");
        GameObject tabPrefab = RequirePrefab(ScreensFolder + "/Widget_BottomTabBar.prefab");
        GameObject helpPrefab = RequirePrefab(ScreensFolder + "/Screen_Help.prefab");
        GameObject toastPrefab = RequirePrefab(ScreensFolder + "/Widget_ToastOverlay.prefab");

        theme.ApplyScaleConfig(scale);

        // 1. Author standalone Phase 4 modular prefabs inside a clean temporary Stage Canvas.
        GameObject tempCanvas = CreateRootCanvasShell("TempPhase4Stage", theme, text, scale, sounds,
            out Transform safe, out PlantARHudCoordinator coord, out _, out _, out _);
        try
        {
            GameObject galleryPrefab = SaveModulePrefab(BuildGalleryScreen(safe, coord, theme, scale), ScreensFolder + "/Screen_Gallery.prefab");
            GameObject comparePrefab = SaveModulePrefab(BuildComparisonScreen(safe, coord, theme, scale), ScreensFolder + "/Screen_Comparison.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Reassemble PlantARHudCanvas.prefab in exact 10-layer z-order inside SafeArea:
            // ScanOverlay -> HotspotLayer -> ActiveARHud -> PartsSheet -> ConditionsSheet -> Gallery -> BottomTabBar -> Comparison -> Help -> ToastOverlay
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds,
                out Transform hudSafe, out PlantARHudCoordinator hudCoord, out UIAudioPlayer hudAudio,
                out OutsideTapDismissController hudDismiss, out PlantARViewportController hudViewport);
            try
            {
                WireRootHudFromModules(
                    hudSafe,
                    scanPrefab, hotspotPrefab, activePrefab, partsPrefab, condPrefab,
                    galleryPrefab, tabPrefab, comparePrefab, helpPrefab, toastPrefab,
                    hudCoord, hudAudio, hudDismiss, hudViewport);
                PrefabUtility.SaveAsPrefabAsset(hudCanvas, RootCanvasPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(hudCanvas);
            }
        }
        finally
        {
            Object.DestroyImmediate(tempCanvas);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 3. Re-wire AR_BeanTracking.unity cleanly (startup state: ScanOverlay only).
        WireIntoScene(theme, text, scale, sounds);

        // 4. Execute full Phase 4 Verification Gate (5 PNG captures + containment + raycast + interactive flows).
        VerifyPhase4Instance(theme);
    }

    private static GameObject RequirePrefab(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(path)
        ?? throw new InvalidOperationException($"Missing required prefab at {path}. Run Phase 2 & 3 Gates first.");

    private static GameObject CreateRootCanvasShell(
        string name, UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds,
        out Transform safeTransform, out PlantARHudCoordinator coord, out UIAudioPlayer audioPlayer,
        out OutsideTapDismissController dismiss, out PlantARViewportController viewport)
    {
        var canvasObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(ExperimentResultManager),
            typeof(PlayerProgressStore),
            typeof(AudioSource),
            typeof(UIAudioPlayer),
            typeof(PlantARHudCoordinator),
            typeof(PlantARViewportController),
            typeof(OutsideTapDismissController));

        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 2772f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        var audioSource = canvasObj.GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        coord = canvasObj.GetComponent<PlantARHudCoordinator>();
        var results = canvasObj.GetComponent<ExperimentResultManager>();
        var progress = canvasObj.GetComponent<PlayerProgressStore>();
        audioPlayer = canvasObj.GetComponent<UIAudioPlayer>();
        viewport = canvasObj.GetComponent<PlantARViewportController>();
        dismiss = canvasObj.GetComponent<OutsideTapDismissController>();

        coord.Wire(theme, text, null, results, audioPlayer, progress);
        coord.SetScaleConfig(scale);
        audioPlayer.Wire(audioSource, sounds);
        viewport.Wire(coord);

        GameObject backdropObj = UIKitBuilder.CreateChild("FullScreenBackdrop", canvasObj.transform, typeof(RectTransform), typeof(Image));
        UIKitBuilder.StretchFull(backdropObj.GetComponent<RectTransform>());
        var backdropImg = backdropObj.GetComponent<Image>();
        backdropImg.color = theme.parchment;
        backdropImg.raycastTarget = false;
        backdropObj.SetActive(false);
        coord.SetFullScreenBackdrop(backdropImg);

        GameObject safeObj = UIKitBuilder.CreateChild("SafeArea", canvasObj.transform, typeof(RectTransform), typeof(SafeArea));
        UIKitBuilder.StretchFull(safeObj.GetComponent<RectTransform>());
        var safeArea = safeObj.GetComponent<SafeArea>();
        safeArea.ReferenceOrientation = ScreenOrientation.Portrait;
        safeArea.Edges = SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Right | SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left;
        safeTransform = safeObj.transform;
        return canvasObj;
    }

    private static GameObject BuildGalleryScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Gallery", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<GalleryScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;

        // Reserve bottom clearance for Widget_BottomTabBar (stays visible on Gallery).
        float bottomPad = Mathf.Max(Mathf.Round(theme.tabBarHeightPx), 196f) + 20f;
        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(44, 44, 28, Mathf.RoundToInt(bottomPad));
        vVlg.spacing = 28f;
        vVlg.childControlWidth = true;
        vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true;
        vVlg.childForceExpandHeight = false;

        // ---- 1. Dual-Mode Top Bar ----
        GameObject headerWrap = UIKitBuilder.CreateChild("GalleryTopBar", visual.transform, typeof(RectTransform), typeof(LayoutElement));
        var hLe = headerWrap.GetComponent<LayoutElement>();
        hLe.minHeight = hLe.preferredHeight = 160f;

        // Normal Mode Row
        HorizontalLayoutGroup normalRow = UIKitBuilder.CreateHRow("NormalTopBar", headerWrap.transform, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 22));
        UIKitBuilder.StretchFull(normalRow.GetComponent<RectTransform>());
        UIKitBuilder.CreateHeaderDivider(normalRow.transform, theme);
        UIButtonVisual backBtn = UIKitBuilder.CreateRoundedFab("BackBtn", normalRow.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, theme.iconBack, 118f);
        TMP_Text titleLbl = UIKitBuilder.CreateLabel("Title", normalRow.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Gallery", false, scale, theme);
        titleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual editBtn = UIKitBuilder.CreateStickerButton("EditBtn", normalRow.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "Manage", theme.iconBroom, 128f, 118f, theme.taupe);
        var editHlg = editBtn.FaceRect.GetComponent<HorizontalLayoutGroup>();
        editHlg.padding = new RectOffset(32, 32, 8, 8);
        editHlg.spacing = 18f;
        if (editBtn.Icon != null)
        {
            var iconLe = editBtn.Icon.GetComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = 58f;
            iconLe.minHeight = iconLe.preferredHeight = 58f;
        }
        editBtn.SetAutoFitWidth(true, 128f);

        // Delete Mode Row (Cancel icon on left, centered title, matching 118 uPx spacer on right)
        HorizontalLayoutGroup deleteRow = UIKitBuilder.CreateHRow("DeleteTopBar", headerWrap.transform, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 22));
        UIKitBuilder.StretchFull(deleteRow.GetComponent<RectTransform>());
        UIButtonVisual cancelDelBtn = UIKitBuilder.CreateRoundedFab("CancelDeleteBtn", deleteRow.transform, theme, scale, theme.ivory, theme.taupe, theme.espresso, theme.iconClose, 118f);
        TMP_Text delTitleLbl = UIKitBuilder.CreateLabel("DeleteTitle", deleteRow.transform, theme.fontDisplay, theme.headingSize, theme.brickRed, TextAlignmentOptions.Center, "Delete Conditions", false, scale, theme);
        delTitleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        GameObject rightBalance = UIKitBuilder.CreateChild("RightBalanceSpacer", deleteRow.transform, typeof(RectTransform), typeof(LayoutElement));
        var rbLe = rightBalance.GetComponent<LayoutElement>();
        rbLe.minWidth = rbLe.preferredWidth = 118f;
        rbLe.minHeight = rbLe.preferredHeight = 118f;
        deleteRow.gameObject.SetActive(false);

        // ---- 2. Scrollable Body ----
        ScrollRect bodyScroll = UIKitBuilder.CreateScrollArea("GalleryScroll", visual.transform, 32f, out RectTransform content);
        bodyScroll.GetComponent<RectTransform>().sizeDelta = new Vector2(1192f, 2200f);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 8, 32);

        // 2a. Empty State Card (dashed border)
        GameObject emptyCard = UIKitBuilder.CreateChild("GalleryEmptyStateCard", content, typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var ecBg = emptyCard.GetComponent<Image>();
        ecBg.sprite = theme.cardSprite;
        ecBg.type = Image.Type.Sliced;
        ecBg.color = theme.ivory;
        ecBg.raycastTarget = false;

        GameObject ecDash = UIKitBuilder.CreateChild("DashedBorder", emptyCard.transform, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
        ecDash.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(ecDash.GetComponent<RectTransform>());
        ecDash.GetComponent<UIDashedRoundedBorder>().Configure(theme.taupe, 44f, 8f, 22f, 16f);

        var ecVlg = emptyCard.GetComponent<VerticalLayoutGroup>();
        ecVlg.padding = new RectOffset(64, 64, 72, 72);
        ecVlg.spacing = 32f;
        ecVlg.childAlignment = TextAnchor.MiddleCenter;
        ecVlg.childControlWidth = true; ecVlg.childControlHeight = true;
        ecVlg.childForceExpandWidth = true; ecVlg.childForceExpandHeight = false;

        TMP_Text emptyTitle = UIKitBuilder.CreateLabel("EmptyTitle", emptyCard.transform, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "No Conditions Collected Yet", true, scale, theme);
        TMP_Text emptyBody = UIKitBuilder.CreateLabel("EmptyBody", emptyCard.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Finish growing a mung bean in AR and tap the camera Save button to collect your first condition.", true, scale, theme);
        UIButtonVisual emptyCta = UIKitBuilder.CreateStickerButton("BackToArBtn", emptyCard.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "Back to AR Lab", null, 360f, 148f, theme.chestnut);
        emptyCta.Label.fontStyle = FontStyles.UpperCase;

        // 2b. Filled Content (Hint/Compare Row + 3×2 Grid)
        VerticalLayoutGroup filledCol = UIKitBuilder.CreateVCol("FilledContent", content, 36f);
        HorizontalLayoutGroup hintRow = UIKitBuilder.CreateHRow("GalleryHintAndCompareRow", filledCol.transform, 24f, TextAnchor.MiddleCenter);
        var hintGroup = hintRow.gameObject.AddComponent<CanvasGroup>();
        hintRow.gameObject.AddComponent<LayoutElement>().minHeight = 132f;

        TMP_Text hintLbl = UIKitBuilder.CreateLabel("HintLabel", hintRow.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "0/6 collected · Pick 2 to compare", true, scale, theme);
        hintLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual compareBtn = UIKitBuilder.CreateStickerButton("CompareBtn", hintRow.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "Compare", theme.iconCompare, 128f, 128f, theme.chestnut);
        var cmpHlg = compareBtn.FaceRect.GetComponent<HorizontalLayoutGroup>();
        cmpHlg.padding = new RectOffset(36, 36, 8, 8);
        cmpHlg.spacing = 24f;
        if (compareBtn.Icon != null)
        {
            var iconLe = compareBtn.Icon.GetComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = 46f;
            iconLe.minHeight = iconLe.preferredHeight = 46f;
        }
        compareBtn.SetAutoFitWidth(true, 128f);
        UIButtonVisual allBtn = UIKitBuilder.CreateStickerButton("SelectAllBtn", hintRow.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "Select all", theme.iconSelectAll, 128f, 128f, theme.taupe);
        var allHlg = allBtn.FaceRect.GetComponent<HorizontalLayoutGroup>();
        allHlg.padding = new RectOffset(36, 36, 8, 8);
        allHlg.spacing = 20f;
        if (allBtn.Icon != null)
        {
            var iconLe = allBtn.Icon.GetComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = 46f;
            iconLe.minHeight = iconLe.preferredHeight = 46f;
        }
        allBtn.SetAutoFitWidth(true, 128f);
        allBtn.gameObject.SetActive(false);

        // 3 HorizontalLayoutGroup rows × 2 equal-width columns = responsive 2×3 grid
        var slots = new GalleryScreenView.SlotRefs[GalleryScreenView.SlotCount];
        for (int rowIdx = 0; rowIdx < 3; rowIdx++)
        {
            HorizontalLayoutGroup gridRow = UIKitBuilder.CreateHRow($"GridRow_{rowIdx}", filledCol.transform, 44f, TextAnchor.UpperCenter, expandW: true, expandH: true);
            for (int colIdx = 0; colIdx < 2; colIdx++)
            {
                int slotIdx = rowIdx * 2 + colIdx;
                var combo = GalleryScreenView.CanonicalCombos[slotIdx];
                slots[slotIdx] = BuildGallerySlot(gridRow.transform, slotIdx, combo.water, combo.light, combo.code, theme, scale);
            }
        }

        // ---- 3. Delete Mode Bottom Bar (replaces BottomTabBar footprint with full-width delete CTA) ----
        GameObject deleteBottomBar = UIKitBuilder.CreateChild("DeleteBottomBar", visual.transform, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        deleteBottomBar.GetComponent<LayoutElement>().ignoreLayout = true;
        var dbRect = deleteBottomBar.GetComponent<RectTransform>();
        dbRect.anchorMin = new Vector2(0f, 0f);
        dbRect.anchorMax = new Vector2(1f, 0f);
        dbRect.pivot = new Vector2(0.5f, 0f);
        dbRect.anchoredPosition = Vector2.zero;
        dbRect.sizeDelta = new Vector2(0f, Mathf.Max(theme.tabBarHeightPx, 196f));
        deleteBottomBar.GetComponent<Image>().color = theme.ivory;

        GameObject dbTopBorder = UIKitBuilder.CreateChild("TopBorder", deleteBottomBar.transform, typeof(Image), typeof(LayoutElement));
        dbTopBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        var dbtRect = dbTopBorder.GetComponent<RectTransform>();
        dbtRect.anchorMin = new Vector2(0f, 1f);
        dbtRect.anchorMax = new Vector2(1f, 1f);
        dbtRect.pivot = new Vector2(0.5f, 1f);
        dbtRect.sizeDelta = new Vector2(0f, 6f);
        dbTopBorder.GetComponent<Image>().color = theme.sandstone;
        dbTopBorder.GetComponent<Image>().raycastTarget = false;

        var dbHlg = deleteBottomBar.GetComponent<HorizontalLayoutGroup>();
        dbHlg.padding = new RectOffset(44, 44, 24, 24);
        dbHlg.childAlignment = TextAnchor.MiddleCenter;
        dbHlg.childControlWidth = true;
        dbHlg.childControlHeight = true;
        dbHlg.childForceExpandWidth = true;
        dbHlg.childForceExpandHeight = false;

        UIButtonVisual delConfirmBtn = UIKitBuilder.CreateStickerButton("DeleteConfirmBtn", deleteBottomBar.transform, theme, scale, theme.brickRed, theme.brickDark, Color.white, "DELETE 0 OBSERVATIONS", theme.iconTrash, 96f, 148f, theme.brickRed);
        delConfirmBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        var delHlg = delConfirmBtn.FaceRect.GetComponent<HorizontalLayoutGroup>();
        delHlg.padding = new RectOffset(32, 32, 8, 8);
        delHlg.spacing = 22f;
        if (delConfirmBtn.Icon != null)
        {
            var iconLe = delConfirmBtn.Icon.GetComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = 46f;
            iconLe.minHeight = iconLe.preferredHeight = 46f;
        }
        if (delConfirmBtn.Label != null)
        {
            delConfirmBtn.Label.fontStyle = FontStyles.UpperCase;
            delConfirmBtn.Label.characterSpacing = 3.5f;
        }
        deleteBottomBar.SetActive(false);

        visual.SetActive(false);
        view.WireCore(coord, visual, bodyScroll);
        view.WireTopBar(normalRow.gameObject, backBtn, titleLbl, editBtn,
            deleteRow.gameObject, cancelDelBtn, delTitleLbl, allBtn, delConfirmBtn);
        view.WireDeleteBottomBar(deleteBottomBar);
        view.WireBody(emptyCard, emptyCard.GetComponent<CanvasGroup>(), emptyTitle, emptyBody, emptyCta,
            filledCol.gameObject, hintRow.GetComponent<RectTransform>(), hintGroup, hintLbl, compareBtn, slots);
        return host;
    }
    private static GalleryScreenView.SlotRefs BuildGallerySlot(
        Transform rowParent, int index, WaterCondition water, LightCondition light, string code,
        UITheme theme, UIScaleConfig scale)
    {
        GameObject holder = UIKitBuilder.CreateChild($"Slot_{index}_{code}", rowParent, typeof(RectTransform), typeof(CanvasGroup), typeof(LayoutElement));
        var hLe = holder.GetComponent<LayoutElement>();
        hLe.minHeight = hLe.preferredHeight = 348f;
        hLe.flexibleWidth = 1f;

        // ---- Saved Card (no VLG on root so StretchFull(faceRect, 0, lip, 0, 0) gives crisp StickerLip press dip!) ----
        const float lipPx = 12f;
        GameObject savedObj = UIKitBuilder.CreateChild("SavedCard", holder.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(UIButtonVisual), typeof(UILongPressTrigger));
        UIKitBuilder.StretchFull(savedObj.GetComponent<RectTransform>());
        var hitImg = savedObj.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(savedObj.GetComponent<Button>(), hitImg);

        GameObject lipObj = UIKitBuilder.CreateChild("Lip", savedObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite;
        lipImg.type = Image.Type.Sliced;
        lipImg.color = theme.sandstone;
        lipImg.raycastTarget = false;

        GameObject faceObj = UIKitBuilder.CreateChild("Face", savedObj.transform, typeof(RectTransform));
        var faceRect = faceObj.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(faceRect, 0f, lipPx, 0f, 0f);

        GameObject fillObj = UIKitBuilder.CreateChild("Fill", faceObj.transform, typeof(Image), typeof(LayoutElement));
        fillObj.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(fillObj.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
        var fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = theme.cardSprite;
        fillImg.type = Image.Type.Sliced;
        fillImg.color = theme.ivory;
        fillImg.raycastTarget = false;

        GameObject borderObj = UIKitBuilder.CreateChild("Border", faceObj.transform, typeof(Image), typeof(LayoutElement));
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(borderObj.GetComponent<RectTransform>());
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = theme.sandstone;
        borderImg.raycastTarget = false;

        var fVlg = faceObj.AddComponent<VerticalLayoutGroup>();
        fVlg.padding = new RectOffset(36, 36, 32, 32);
        fVlg.spacing = 20f;
        fVlg.childAlignment = TextAnchor.MiddleLeft;
        fVlg.childControlWidth = true; fVlg.childControlHeight = true;
        fVlg.childForceExpandWidth = true; fVlg.childForceExpandHeight = false;

        // Top row: Leaf badge + ShortCode + selection check circle
        HorizontalLayoutGroup topRow = UIKitBuilder.CreateHRow("TopRow", faceObj.transform, 18f, TextAnchor.MiddleLeft);
        GameObject leafBgObj = UIKitBuilder.CreateChild("LeafBadge", topRow.transform, typeof(Image), typeof(LayoutElement));
        var lbLe = leafBgObj.GetComponent<LayoutElement>();
        lbLe.minWidth = lbLe.preferredWidth = 102f;
        lbLe.minHeight = lbLe.preferredHeight = 102f;
        var leafBgImg = leafBgObj.GetComponent<Image>();
        leafBgImg.sprite = theme.cardSprite;
        leafBgImg.type = Image.Type.Sliced;
        leafBgImg.color = theme.moss;
        leafBgImg.raycastTarget = false;

        Image leafIcon = UIKitBuilder.CreateIconGlyph("LeafIcon", leafBgObj.transform, theme.iconLeaf, Color.white, 54f);
        leafIcon.rectTransform.anchorMin = leafIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        leafIcon.rectTransform.anchoredPosition = Vector2.zero;

        TMP_Text codeLbl = UIKitBuilder.CreateLabel("CodeLabel", topRow.transform, theme.fontBold, theme.headingSize, theme.espresso, TextAlignmentOptions.Left, code, false, scale, theme);
        codeLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject chkObj = UIKitBuilder.CreateChild("CheckCircle", topRow.transform, typeof(Image), typeof(LayoutElement));
        var chkLe = chkObj.GetComponent<LayoutElement>();
        chkLe.minWidth = chkLe.preferredWidth = 74f;
        chkLe.minHeight = chkLe.preferredHeight = 74f;
        var chkBgImg = chkObj.GetComponent<Image>();
        chkBgImg.sprite = theme.circleSprite;
        chkBgImg.preserveAspect = true;
        chkBgImg.color = theme.chestnut;
        chkBgImg.raycastTarget = false;

        Image chkIcon = UIKitBuilder.CreateIconGlyph("CheckIcon", chkObj.transform, theme.iconCheck, Color.white, 40f);
        chkIcon.rectTransform.anchorMin = chkIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        chkIcon.rectTransform.anchoredPosition = Vector2.zero;
        chkObj.SetActive(false);

        // Middle row: inline Water + Light glyph pill
        HorizontalLayoutGroup pillWrap = UIKitBuilder.CreateHRow("GlyphPillWrap", faceObj.transform, 0f, TextAnchor.MiddleLeft);
        GameObject glyphPill = UIKitBuilder.CreateChild("GlyphPill", pillWrap.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        var gpBg = glyphPill.GetComponent<Image>();
        gpBg.sprite = theme.cardSprite; gpBg.type = Image.Type.Sliced; gpBg.color = theme.ivory; gpBg.raycastTarget = false;
        GameObject gpBorder = UIKitBuilder.CreateChild("Border", glyphPill.transform, typeof(Image), typeof(LayoutElement));
        gpBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(gpBorder.GetComponent<RectTransform>());
        var gpbImg = gpBorder.GetComponent<Image>();
        gpbImg.sprite = theme.cardOutlineSprite; gpbImg.type = Image.Type.Sliced; gpbImg.color = theme.sandstone; gpbImg.raycastTarget = false;

        var gpHlg = glyphPill.GetComponent<HorizontalLayoutGroup>();
        gpHlg.padding = new RectOffset(24, 24, 14, 14);
        gpHlg.spacing = 22f;
        gpHlg.childAlignment = TextAnchor.MiddleCenter;
        gpHlg.childControlWidth = true; gpHlg.childControlHeight = true;
        gpHlg.childForceExpandWidth = false; gpHlg.childForceExpandHeight = false;

        Image wGlyph = UIKitBuilder.CreateIconGlyph("WaterGlyph", glyphPill.transform, theme.iconWaterDrop, theme.slateBlue, 48f);
        Image lGlyph = UIKitBuilder.CreateIconGlyph("LightGlyph", glyphPill.transform, theme.iconSun, theme.honeyGold, 48f);

        // Bottom health label
        TMP_Text healthLbl = UIKitBuilder.CreateLabel("HealthLabel", faceObj.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "Thriving Sprout", true, scale, theme);

        // Wire UIButtonVisual with null icon/label so it never overwrites the multi-color child icons & labels.
        var savedVis = savedObj.GetComponent<UIButtonVisual>();
        savedVis.Wire(savedObj.GetComponent<Button>(), null, null, null, null, null, null, savedObj.GetComponent<CanvasGroup>());
        savedVis.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, null);

        // ---- Locked Dashed Slot ----
        GameObject lockedObj = UIKitBuilder.CreateChild("LockedSlot", holder.transform, typeof(Image), typeof(VerticalLayoutGroup));
        UIKitBuilder.StretchFull(lockedObj.GetComponent<RectTransform>());
        var lkBg = lockedObj.GetComponent<Image>();
        lkBg.sprite = theme.cardSprite; lkBg.type = Image.Type.Sliced; lkBg.color = Color.clear; lkBg.raycastTarget = false;

        GameObject lkDash = UIKitBuilder.CreateChild("DashedBorder", lockedObj.transform, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
        lkDash.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(lkDash.GetComponent<RectTransform>());
        lkDash.GetComponent<UIDashedRoundedBorder>().Configure(theme.taupe, 44f, 8f, 22f, 16f);

        var lkVlg = lockedObj.GetComponent<VerticalLayoutGroup>();
        lkVlg.padding = new RectOffset(28, 28, 28, 28);
        lkVlg.spacing = 16f;
        lkVlg.childAlignment = TextAnchor.MiddleCenter;
        lkVlg.childControlWidth = true; lkVlg.childControlHeight = true;
        lkVlg.childForceExpandWidth = false; lkVlg.childForceExpandHeight = false;

        UIKitBuilder.CreateIconGlyph("LockIcon", lockedObj.transform, theme.iconLock, theme.mutedStone, 54f);
        TMP_Text lockedLbl = UIKitBuilder.CreateLabel("LockedLabel", lockedObj.transform, theme.fontBold, theme.captionSize, theme.mutedStone, TextAlignmentOptions.Center, "Locked Slot", false, scale, theme);

        savedObj.SetActive(false);

        return new GalleryScreenView.SlotRefs
        {
            water = water,
            light = light,
            shortCode = code,
            slotRect = holder.GetComponent<RectTransform>(),
            slotGroup = holder.GetComponent<CanvasGroup>(),
            savedCard = savedObj,
            savedButton = savedVis,
            longPress = savedObj.GetComponent<UILongPressTrigger>(),
            savedFill = fillImg,
            savedBorder = borderImg,
            savedLip = lipImg,
            leafBadgeBg = leafBgImg,
            leafBadgeIcon = leafIcon,
            codeLabel = codeLbl,
            checkCircle = chkObj,
            checkCircleBg = chkBgImg,
            checkCircleIcon = chkIcon,
            waterGlyph = wGlyph,
            lightGlyph = lGlyph,
            healthLabel = healthLbl,
            lockedCard = lockedObj,
            lockedLabel = lockedLbl
        };
    }

    private static GameObject BuildComparisonScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Comparison", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ComparisonScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;

        // BottomTabBar is automatically hidden on HudSheet.Compare.
        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(44, 44, 28, 36);
        vVlg.spacing = 28f;
        vVlg.childControlWidth = true;
        vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true;
        vVlg.childForceExpandHeight = false;

        // ---- 1. Top Bar ----
        HorizontalLayoutGroup topBar = UIKitBuilder.CreateHRow("CompareTopBar", visual.transform, 28f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 22));
        topBar.gameObject.AddComponent<LayoutElement>().minHeight = 160f;
        UIButtonVisual backBtn = UIKitBuilder.CreateRoundedFab("BackBtn", topBar.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, theme.iconBack, 118f);
        UIKitBuilder.CreateHeaderDivider(topBar.transform, theme);
        TMP_Text titleLbl = UIKitBuilder.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Comparison", false, scale, theme);
        titleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        // ---- 2. Scrollable Body ----
        ScrollRect bodyScroll = UIKitBuilder.CreateScrollArea("CompareScroll", visual.transform, 36f, out RectTransform content);
        bodyScroll.GetComponent<RectTransform>().sizeDelta = new Vector2(1192f, 2360f);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 8, 36);

        // 2a. Condition Summary Cards A (Sienna) vs B (Slate-Blue)
        HorizontalLayoutGroup cardsRow = UIKitBuilder.CreateHRow("ConditionCardsRow", content, 36f, TextAnchor.UpperCenter, expandW: true, expandH: true);
        var cardA = BuildConditionSummaryCard("ConditionCardA", cardsRow.transform, "AA", theme.sienna, theme.siennaTint, theme, scale);
        var cardB = BuildConditionSummaryCard("ConditionCardB", cardsRow.transform, "AN", theme.slateBlue, theme.slateBlueTint, theme, scale);

        // 2b. MetricsComparisonCard (legend + behind-bar dashed gridlines + 4 rising bar pairs)
        GameObject chartCard = UIKitBuilder.CreateStickerCard("MetricsComparisonCard", content, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform chFace, out _, 12f);
        var chartGroup = chartCard.AddComponent<CanvasGroup>();
        var chVlg = chFace.gameObject.AddComponent<VerticalLayoutGroup>();
        chVlg.padding = new RectOffset(44, 44, 40, 40);
        chVlg.spacing = 28f;
        chVlg.childControlWidth = true; chVlg.childControlHeight = true;
        chVlg.childForceExpandWidth = true; chVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup chHdr = UIKitBuilder.CreateHRow("Header", chFace, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 0, 22));
        chHdr.gameObject.AddComponent<LayoutElement>().minHeight = 68f;
        UIKitBuilder.CreateHeaderDivider(chHdr.transform, theme);
        TMP_Text metricsTitle = UIKitBuilder.CreateLabel("MetricsTitle", chHdr.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "Metrics Comparison", false, scale, theme);
        metricsTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        HorizontalLayoutGroup legRow = UIKitBuilder.CreateHRow("Legend", chHdr.transform, 36f, TextAnchor.MiddleRight);
        BuildLegendItem(legRow.transform, "LegendA", "AA", theme.sienna, theme, scale, out Image swA, out TMP_Text legCodeA);
        BuildLegendItem(legRow.transform, "LegendB", "AN", theme.slateBlue, theme, scale, out Image swB, out TMP_Text legCodeB);

        // Plot Area (412 uPx) with behind-bar dashed top/mid rules & solid baseline
        GameObject plotWrap = UIKitBuilder.CreateVCol("PlotWrap", chFace, 16f).gameObject;
        GameObject plotArea = UIKitBuilder.CreateChild("PlotArea", plotWrap.transform, typeof(RectTransform), typeof(LayoutElement));
        var pLe = plotArea.GetComponent<LayoutElement>();
        pLe.minHeight = pLe.preferredHeight = 412f;

        GameObject baseline = UIKitBuilder.CreateChild("Baseline", plotArea.transform, typeof(Image));
        var blRect = baseline.GetComponent<RectTransform>();
        blRect.anchorMin = new Vector2(0f, 0f); blRect.anchorMax = new Vector2(1f, 0f); blRect.pivot = new Vector2(0.5f, 0f);
        blRect.anchoredPosition = Vector2.zero; blRect.sizeDelta = new Vector2(0f, 6f);
        baseline.GetComponent<Image>().color = theme.sandstone;
        baseline.GetComponent<Image>().raycastTarget = false;

        HorizontalLayoutGroup barsLayer = UIKitBuilder.CreateHRow("BarsLayer", plotArea.transform, 20f, TextAnchor.LowerCenter, expandW: true, expandH: true);
        UIKitBuilder.StretchFull(barsLayer.GetComponent<RectTransform>());
        HorizontalLayoutGroup labelsRow = UIKitBuilder.CreateHRow("MetricLabelsRow", plotWrap.transform, 20f, TextAnchor.UpperCenter, expandW: true, expandH: false);

        var metricRefs = new ComparisonScreenView.MetricBarRefs[ComparisonScreenView.MetricCount];
        string[] defNames = { "Growth", "Root", "Stem", "Open" };
        string[] defUnits = { "(%)", "(mm)", "(mm)", "(%)" };
        for (int i = 0; i < ComparisonScreenView.MetricCount; i++)
        {
            HorizontalLayoutGroup pairCol = UIKitBuilder.CreateHRow($"Pair_{defNames[i]}", barsLayer.transform, 14f, TextAnchor.LowerCenter, controlW: false, controlH: false, expandW: false, expandH: true);
            BuildSingleBar(pairCol.transform, "BarA", theme.sienna, theme, scale, out RectTransform bARect, out Image bAImg, out TMP_Text vALbl, out CanvasGroup vAGrp);
            BuildSingleBar(pairCol.transform, "BarB", theme.slateBlue, theme, scale, out RectTransform bBRect, out Image bBImg, out TMP_Text vBLbl, out CanvasGroup vBGrp);

            VerticalLayoutGroup lblCol = UIKitBuilder.CreateVCol($"Lbl_{defNames[i]}", labelsRow.transform, 4f, TextAnchor.UpperCenter, expandW: true);
            TMP_Text nLbl = UIKitBuilder.CreateLabel("Name", lblCol.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Center, defNames[i], false, scale, theme);
            TMP_Text uLbl = UIKitBuilder.CreateLabel("Unit", lblCol.transform, theme.fontRegular, theme.microSize, theme.umber, TextAlignmentOptions.Center, defUnits[i], false, scale, theme);

            metricRefs[i] = new ComparisonScreenView.MetricBarRefs
            {
                barARect = bARect,
                barAImage = bAImg,
                valALabel = vALbl,
                valAGroup = vAGrp,
                barBRect = bBRect,
                barBImage = bBImg,
                valBLabel = vBLbl,
                valBGroup = vBGrp,
                metricNameLabel = nLbl,
                metricUnitLabel = uLbl
            };
        }

        // 2c. Full-Box Tactile TakeawaySpoilerCard (outer reveal wrapper separated from tactile button!)
        GameObject revealWrap = UIKitBuilder.CreateChild("TakeawayRevealWrap", content, typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        var rwVlg = revealWrap.GetComponent<VerticalLayoutGroup>();
        rwVlg.childControlWidth = true; rwVlg.childControlHeight = true;
        rwVlg.childForceExpandWidth = true; rwVlg.childForceExpandHeight = false;

        GameObject spoilerBtnObj = UIKitBuilder.CreateChild("TakeawaySpoilerCard", revealWrap.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(UIButtonVisual));
        var spHit = spoilerBtnObj.GetComponent<Image>();
        spHit.color = Color.clear;
        spHit.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(spoilerBtnObj.GetComponent<Button>(), spHit);

        var spVlg = spoilerBtnObj.AddComponent<VerticalLayoutGroup>();
        spVlg.padding = new RectOffset(0, 0, 0, 14);
        spVlg.childControlWidth = true; spVlg.childControlHeight = true;
        spVlg.childForceExpandWidth = true; spVlg.childForceExpandHeight = true;

        GameObject spLip = UIKitBuilder.CreateChild("Lip", spoilerBtnObj.transform, typeof(Image), typeof(LayoutElement));
        spLip.GetComponent<LayoutElement>().ignoreLayout = true;
        // Inset top by 14 uPx and sides by 1 uPx so the bottom lip never bleeds behind top/side dashes.
        UIKitBuilder.StretchFull(spLip.GetComponent<RectTransform>(), 1f, 0f, 1f, 14f);
        var spLipImg = spLip.GetComponent<Image>();
        spLipImg.sprite = theme.cardSprite; spLipImg.type = Image.Type.Sliced; spLipImg.color = theme.moss; spLipImg.raycastTarget = false;

        GameObject spFace = UIKitBuilder.CreateChild("Face", spoilerBtnObj.transform, typeof(RectTransform), typeof(VerticalLayoutGroup));
        GameObject spFill = UIKitBuilder.CreateChild("Fill", spFace.transform, typeof(Image), typeof(LayoutElement));
        spFill.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(spFill.GetComponent<RectTransform>());
        var spFillImg = spFill.GetComponent<Image>();
        spFillImg.sprite = theme.cardSprite; spFillImg.type = Image.Type.Sliced; spFillImg.color = theme.mossWash; spFillImg.raycastTarget = false;

        GameObject spDashed = UIKitBuilder.CreateChild("DashedBorder", spFace.transform, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
        spDashed.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(spDashed.GetComponent<RectTransform>());
        spDashed.GetComponent<UIDashedRoundedBorder>().Configure(theme.moss, 44f, 8f, 22f, 16f);

        GameObject spSolid = UIKitBuilder.CreateChild("SolidBorder", spFace.transform, typeof(Image), typeof(LayoutElement));
        spSolid.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(spSolid.GetComponent<RectTransform>());
        var spSolidImg = spSolid.GetComponent<Image>();
        spSolidImg.sprite = theme.cardOutlineSprite; spSolidImg.type = Image.Type.Sliced; spSolidImg.color = theme.moss; spSolidImg.raycastTarget = false;
        spSolid.SetActive(false);

        var spContentVlg = spFace.GetComponent<VerticalLayoutGroup>();
        spContentVlg.padding = new RectOffset(44, 44, 36, 36);
        spContentVlg.spacing = 22f;
        spContentVlg.childControlWidth = true; spContentVlg.childControlHeight = true;
        spContentVlg.childForceExpandWidth = true; spContentVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup spHdr = UIKitBuilder.CreateHRow("Header", spFace.transform, 16f, TextAnchor.MiddleLeft);
        TMP_Text spTitle = UIKitBuilder.CreateLabel("Title", spHdr.transform, theme.fontBold, theme.labelSize, theme.mossDark, TextAlignmentOptions.Left, "Takeaway Conclusion", false, scale, theme);
        spTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        HorizontalLayoutGroup hideRow = UIKitBuilder.CreateHRow("HideIndicator", spHdr.transform, 12f, TextAnchor.MiddleRight);
        UIKitBuilder.CreateIconGlyph("EyeOff", hideRow.transform, theme.iconEyeOff, theme.mossDark, 44f);
        TMP_Text hideLbl = UIKitBuilder.CreateLabel("HideLabel", hideRow.transform, theme.fontBold, theme.captionSize, theme.mossDark, TextAlignmentOptions.Right, "Hide", false, scale, theme);
        hideRow.gameObject.SetActive(false);

        // Hidden spoiler overlay
        GameObject hiddenRoot = UIKitBuilder.CreateChild("SpoilerHidden", spFace.transform, typeof(RectTransform), typeof(LayoutElement));
        hiddenRoot.GetComponent<LayoutElement>().minHeight = 148f;
        // TMP_Text blurPreview = UIKitBuilder.CreateLabel("BlurPreview", hiddenRoot.transform, theme.fontRegular, theme.captionSize, new Color(0.23f, 0.16f, 0.12f, 0.20f), TextAlignmentOptions.Center, "Comparing AA against AN highlights how water triggers germination while light drives chlorophyll greening.", true, scale, theme);
        // UIKitBuilder.StretchFull(blurPreview.rectTransform, 16f, 8f, 16f, 8f);

        GameObject ctaPill = UIKitBuilder.CreateChild("RevealCtaPill", hiddenRoot.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var cpRect = ctaPill.GetComponent<RectTransform>();
        cpRect.anchorMin = cpRect.anchorMax = new Vector2(0.5f, 0.5f);
        var cpBg = ctaPill.GetComponent<Image>();
        cpBg.sprite = theme.cardSprite; cpBg.type = Image.Type.Sliced; cpBg.color = theme.moss; cpBg.raycastTarget = false;
        var cpHlg = ctaPill.GetComponent<HorizontalLayoutGroup>();
        cpHlg.padding = new RectOffset(40, 40, 22, 22);
        cpHlg.spacing = 16f;
        cpHlg.childAlignment = TextAnchor.MiddleCenter;
        cpHlg.childControlWidth = true; cpHlg.childControlHeight = true;
        cpHlg.childForceExpandWidth = false; cpHlg.childForceExpandHeight = false;
        var cpFit = ctaPill.AddComponent<ContentSizeFitter>();
        cpFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        cpFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        UIKitBuilder.CreateIconGlyph("Eye", ctaPill.transform, theme.iconEye, Color.white, 48f);
        TMP_Text ctaLbl = UIKitBuilder.CreateLabel("Label", ctaPill.transform, theme.fontBold, theme.captionSize, Color.white, TextAlignmentOptions.Center, "Tap to reveal takeaway", false, scale, theme);
        ctaLbl.gameObject.AddComponent<LayoutElement>();

        // Revealed takeaway body
        VerticalLayoutGroup revealedWrap = UIKitBuilder.CreateVCol("SpoilerRevealed", spFace.transform, 0f);
        TMP_Text revBody = UIKitBuilder.CreateLabel("Body", revealedWrap.transform, theme.fontRegular, theme.bodySize, theme.espresso, TextAlignmentOptions.TopLeft, "Takeaway body...", true, scale, theme);
        revealedWrap.gameObject.SetActive(false);

        // Pass null faceRect so VLG-driven dynamic height never fights press translation.
        var spVis = spoilerBtnObj.GetComponent<UIButtonVisual>();
        spVis.Wire(spoilerBtnObj.GetComponent<Button>(), null, null, null, null, null, null, spoilerBtnObj.GetComponent<CanvasGroup>());
        spVis.WireSticker(null, spLipImg, UIButtonVisual.PressStyle.BorderlessTap, null);

        visual.SetActive(false);
        view.WireCore(coord, visual, bodyScroll, backBtn, titleLbl);
        view.WireCardsAndChart(cardA, cardB, chartCard.GetComponent<RectTransform>(), chartGroup, metricsTitle, swA, legCodeA, swB, legCodeB, metricRefs);
        view.WireTakeaway(revealWrap.GetComponent<RectTransform>(), revealWrap.GetComponent<CanvasGroup>(),
            spVis, spDashed, spSolid, spTitle, hideRow.gameObject, hideLbl,
            hiddenRoot, null, ctaLbl, revealedWrap.gameObject, revBody);
        return host;
    }

    private static ComparisonScreenView.ConditionCardRefs BuildConditionSummaryCard(
        string name, Transform parent, string defaultCode, Color accent, Color tint, UITheme theme, UIScaleConfig scale)
    {
        GameObject card = UIKitBuilder.CreateStickerCard(name, parent, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform face, out _, 12f);
        card.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var grp = card.AddComponent<CanvasGroup>();

        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(36, 36, 32, 32);
        vlg.spacing = 22f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

        // Centered 148x148 filled leaf hero
        HorizontalLayoutGroup heroRow = UIKitBuilder.CreateHRow("LeafHeroWrap", face, 0f, TextAnchor.MiddleCenter);
        Image hero = UIKitBuilder.CreateIconGlyph("LeafHero", heroRow.transform, theme.iconLeafHeroFilled, theme.moss, 148f);

        // Centered bold code pill
        HorizontalLayoutGroup pillWrap = UIKitBuilder.CreateHRow("CodePillWrap", face, 0f, TextAnchor.MiddleCenter);
        GameObject pill = UIKitBuilder.CreateChild("CodePill", pillWrap.transform, typeof(Image), typeof(HorizontalLayoutGroup));
        var pBg = pill.GetComponent<Image>();
        pBg.sprite = theme.cardSprite; pBg.type = Image.Type.Sliced; pBg.color = tint; pBg.raycastTarget = false;
        GameObject pBord = UIKitBuilder.CreateChild("Border", pill.transform, typeof(Image), typeof(LayoutElement));
        pBord.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(pBord.GetComponent<RectTransform>());
        var pbImg = pBord.GetComponent<Image>();
        pbImg.sprite = theme.cardOutlineSprite; pbImg.type = Image.Type.Sliced; pbImg.color = accent; pbImg.raycastTarget = false;
        var pHlg = pill.GetComponent<HorizontalLayoutGroup>();
        pHlg.padding = new RectOffset(44, 44, 12, 12);
        pHlg.childAlignment = TextAnchor.MiddleCenter;
        pHlg.childControlWidth = true; pHlg.childControlHeight = true;
        pHlg.childForceExpandWidth = false; pHlg.childForceExpandHeight = false;
        TMP_Text codeLbl = UIKitBuilder.CreateLabel("Code", pill.transform, theme.fontDisplay, theme.labelSize, accent, TextAlignmentOptions.Center, defaultCode, false, scale, theme);

        // Water & Light summary rows
        VerticalLayoutGroup rows = UIKitBuilder.CreateVCol("ConditionRows", face, 14f);
        HorizontalLayoutGroup wRow = UIKitBuilder.CreateHRow("WaterRow", rows.transform, 18f, TextAnchor.MiddleLeft);
        Image wIcon = UIKitBuilder.CreateIconGlyph("Icon", wRow.transform, theme.iconWaterDrop, theme.slateBlue, 48f);
        TMP_Text wTxt = UIKitBuilder.CreateLabel("Text", wRow.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Adequate", false, scale, theme);
        wTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        HorizontalLayoutGroup lRow = UIKitBuilder.CreateHRow("LightRow", rows.transform, 18f, TextAnchor.MiddleLeft);
        Image lIcon = UIKitBuilder.CreateIconGlyph("Icon", lRow.transform, theme.iconSun, theme.honeyGold, 48f);
        TMP_Text lTxt = UIKitBuilder.CreateLabel("Text", lRow.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Adequate", false, scale, theme);
        lTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        return new ComparisonScreenView.ConditionCardRefs
        {
            cardRect = card.GetComponent<RectTransform>(),
            cardGroup = grp,
            leafHero = hero,
            pillBg = pBg,
            pillBorder = pbImg,
            codeLabel = codeLbl,
            waterIcon = wIcon,
            waterText = wTxt,
            lightIcon = lIcon,
            lightText = lTxt
        };
    }

    private static void BuildLegendItem(
        Transform parent, string name, string code, Color color, UITheme theme, UIScaleConfig scale,
        out Image swatch, out TMP_Text codeLabel)
    {
        HorizontalLayoutGroup item = UIKitBuilder.CreateHRow(name, parent, 12f, TextAnchor.MiddleLeft);
        GameObject swObj = UIKitBuilder.CreateChild("Swatch", item.transform, typeof(Image), typeof(LayoutElement));
        var le = swObj.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = 44f;
        le.minHeight = le.preferredHeight = 44f;
        swatch = swObj.GetComponent<Image>();
        swatch.sprite = theme.cardSprite;
        swatch.type = Image.Type.Sliced;
        swatch.pixelsPerUnitMultiplier = 2.6f;
        swatch.color = color;
        swatch.raycastTarget = false;

        codeLabel = UIKitBuilder.CreateLabel("Code", item.transform, theme.fontBold, theme.captionSize, color, TextAlignmentOptions.Left, code, false, scale, theme);
    }

    private static void BuildSingleBar(
        Transform parent, string name, Color color, UITheme theme, UIScaleConfig scale,
        out RectTransform barRect, out Image barImg, out TMP_Text valLabel, out CanvasGroup valGroup)
    {
        VerticalLayoutGroup col = UIKitBuilder.CreateVCol(name, parent, 12f, TextAnchor.LowerCenter, controlW: false, controlH: false, expandW: false, expandH: false);
        col.GetComponent<RectTransform>().sizeDelta = new Vector2(80f, 380f);

        TMP_Text val = UIKitBuilder.CreateLabel("Val", col.transform, theme.fontBold, theme.microSize, color, TextAlignmentOptions.Center, "0", false, scale, theme);
        val.rectTransform.sizeDelta = new Vector2(84f, 44f);
        valGroup = val.gameObject.AddComponent<CanvasGroup>();
        valLabel = val;

        GameObject barObj = UIKitBuilder.CreateChild("Bar", col.transform, typeof(RectTransform), typeof(RectMask2D));
        barRect = barObj.GetComponent<RectTransform>();
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.sizeDelta = new Vector2(58f, 180f);

        GameObject fillObj = UIKitBuilder.CreateChild("Fill", barObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(fillObj.GetComponent<RectTransform>(), 0f, -28f, 0f, 0f);
        barImg = fillObj.GetComponent<Image>();
        barImg.sprite = theme.cardSprite;
        barImg.type = Image.Type.Sliced;
        barImg.pixelsPerUnitMultiplier = 1.6f;
        barImg.color = color;
        barImg.raycastTarget = false;
    }

    private static GameObject SaveModulePrefab(GameObject obj, string assetPath)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, assetPath);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    private static void WireRootHudFromModules(
        Transform safe,
        GameObject scanPrefab, GameObject hotspotPrefab, GameObject activePrefab,
        GameObject partsPrefab, GameObject condPrefab, GameObject galleryPrefab,
        GameObject tabPrefab, GameObject comparePrefab, GameObject helpPrefab, GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio,
        OutsideTapDismissController dismiss, PlantARViewportController viewport)
    {
        // Exact 10-layer SafeArea sibling z-order:
        // BottomTabBar sits above Gallery (visible) and below Comparison/Help (hidden on those sheets).
        GameObject scan = (GameObject)PrefabUtility.InstantiatePrefab(scanPrefab, safe);
        GameObject hotspot = (GameObject)PrefabUtility.InstantiatePrefab(hotspotPrefab, safe);
        GameObject active = (GameObject)PrefabUtility.InstantiatePrefab(activePrefab, safe);
        GameObject parts = (GameObject)PrefabUtility.InstantiatePrefab(partsPrefab, safe);
        GameObject cond = (GameObject)PrefabUtility.InstantiatePrefab(condPrefab, safe);
        GameObject gallery = (GameObject)PrefabUtility.InstantiatePrefab(galleryPrefab, safe);
        GameObject tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, safe);
        GameObject compare = (GameObject)PrefabUtility.InstantiatePrefab(comparePrefab, safe);
        GameObject help = (GameObject)PrefabUtility.InstantiatePrefab(helpPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        var partsFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/PartsFab") as RectTransform;
        var condFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/ConditionsFab") as RectTransform;

        BindField(scan.GetComponent<ScanOverlayView>(), "coordinator", coord);
        BindField(tab.GetComponent<BottomTabBarView>(), "coordinator", coord);
        BindField(help.GetComponent<HelpScreenView>(), "coordinator", coord);
        BindField(toast.GetComponent<ToastOverlayView>(), "coordinator", coord);

        hotspot.GetComponent<HotspotLayerView>().BindRuntimeServices(coord, viewport, dismiss);
        active.GetComponent<ActiveARHudView>().BindRuntimeCoordinator(coord);
        active.GetComponent<ZoomSliderDrawerView>().BindRuntimeServices(coord, dismiss);
        parts.GetComponent<PartsSheetView>().BindRuntimeServices(coord, dismiss, partsFabRect);
        cond.GetComponent<ConditionsSheetView>().BindRuntimeServices(coord, dismiss, condFabRect);
        gallery.GetComponent<GalleryScreenView>().BindRuntimeCoordinator(coord);
        compare.GetComponent<ComparisonScreenView>().BindRuntimeCoordinator(coord);

        foreach (UIAccordionItem acc in help.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
        foreach (UIAccordionItem acc in active.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
        foreach (UIAccordionItem acc in parts.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
    }

    private static void BindField(Object target, string propertyName, Object value)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireIntoScene(UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        BeanImageTracker tracker = roots.SelectMany(r => r.GetComponentsInChildren<BeanImageTracker>(true)).Single();

        if (Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Length == 0)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        foreach (GameObject oldHud in roots.Where(r => r.GetComponent<PlantARHudCoordinator>() != null).ToArray())
            Object.DestroyImmediate(oldHud);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "PlantARHudCanvas";

        var coord = instance.GetComponent<PlantARHudCoordinator>();
        var results = instance.GetComponent<ExperimentResultManager>();
        var progress = instance.GetComponent<PlayerProgressStore>();
        var audio = instance.GetComponent<UIAudioPlayer>();
        coord.Wire(theme, text, tracker, results, audio, progress);
        coord.SetScaleConfig(scale);
        audio.Wire(instance.GetComponent<AudioSource>(), sounds);

        EditorUtility.SetDirty(instance);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void VerifyPhase4Instance(UITheme theme)
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);

        try
        {
            var canvas = instance.GetComponent<Canvas>();
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var progress = instance.GetComponent<PlayerProgressStore>();
            var gallery = instance.GetComponentInChildren<GalleryScreenView>(true);
            var compare = instance.GetComponentInChildren<ComparisonScreenView>(true);
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

            Invoke(progress, "Awake");
            Invoke(coord, "Awake");
            Invoke(gallery, "Awake");
            Invoke(compare, "Awake");
            Invoke(toast, "Awake");

            Invoke(coord, "OnEnable");
            Invoke(gallery, "OnEnable");
            Invoke(compare, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(toast, "OnEnable");

            var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject
                ?? throw new InvalidOperationException("BottomTabBar missing TabBarRoot.");

            // ---- Check 1: Empty Gallery (0/6) + SoftLocked Manage... ----
            results.Clear();
            coord.OpenSheet(HudSheet.Gallery);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase4] BottomTabBar must remain visible on Gallery.");
            var editVis = gallery.EditButton.GetComponent<UIButtonVisual>();
            if (editVis.CurrentState != UIButtonVisual.InteractionState.SoftLocked)
                throw new InvalidOperationException("[Phase4] Manage... button must be SoftLocked when 0 conditions exist.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, gallery.BackButton, gallery.EmptyBackButton, gallery.EditButton);
            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_gallery_empty.png", theme.parchment);

            // ---- Check 2: Filled Gallery (4/6 saved, 2 selected for Compare) ----
            var mockResults = BuildMockResults();
            results.RestoreResults(mockResults);
            gallery.GetSlot(0).longPress.enabled = true;
            // Toggle slots 0 (AA) and 1 (AN) via short click handler simulation
            var shortClickMethod = typeof(GalleryScreenView).GetMethod("OnSlotShortClicked", BindingFlags.Instance | BindingFlags.NonPublic);
            shortClickMethod?.Invoke(gallery, new object[] { 0 });
            shortClickMethod?.Invoke(gallery, new object[] { 1 });

            var compareVis = gallery.CompareButton.GetComponent<UIButtonVisual>();
            if (compareVis.CurrentState != UIButtonVisual.InteractionState.Enabled)
                throw new InvalidOperationException("[Phase4] Compare button must be Enabled once 2 cards are selected.");

            var contentRect = gallery.transform.Find("VisualRoot/GalleryScroll/Viewport/Content") as RectTransform;
            UIValidationHarness.AssertChildrenInsideContainer(contentRect, gallery.GetSlot(0).slotRect, gallery.GetSlot(1).slotRect);
            UIValidationHarness.AssertButtonsRaycastable(canvas, gallery.BackButton, gallery.EditButton, gallery.CompareButton);
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_gallery_selected2.png", theme.parchment);

            // Verify 550ms long-press fires ConfirmRequested for single delete
            ConfirmDialogRequest capturedSingle = null;
            Action<ConfirmDialogRequest> singleHandler = req => capturedSingle = req;
            coord.ConfirmRequested += singleHandler;
            try
            {
                gallery.TriggerLongPressForTest(0);
                if (capturedSingle == null || !capturedSingle.IsDestructive || capturedSingle.Title != coord.Text.dialogs.deleteSingleTitle)
                    throw new InvalidOperationException("[Phase4] Long-press must raise destructive single-delete ConfirmDialogRequest.");
            }
            finally
            {
                coord.ConfirmRequested -= singleHandler;
            }

            // ---- Check 3: Gallery Multi-Select Delete Mode ----
            gallery.EditButton.onClick.Invoke();
            shortClickMethod?.Invoke(gallery, new object[] { 0 });
            shortClickMethod?.Invoke(gallery, new object[] { 2 });
            UIValidationHarness.AssertButtonsRaycastable(canvas, gallery.CancelDeleteButton, gallery.SelectAllButton, gallery.DeleteConfirmButton);
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_gallery_delete_mode.png", theme.parchment);

            ConfirmDialogRequest capturedMulti = null;
            Action<ConfirmDialogRequest> multiHandler = req => capturedMulti = req;
            coord.ConfirmRequested += multiHandler;
            try
            {
                gallery.DeleteConfirmButton.onClick.Invoke();
                if (capturedMulti == null || !capturedMulti.IsDestructive || !capturedMulti.Title.Contains("2"))
                    throw new InvalidOperationException("[Phase4] Multi-delete must raise destructive ConfirmDialogRequest referencing 2 items.");
            }
            finally
            {
                coord.ConfirmRequested -= multiHandler;
            }

            gallery.CancelDeleteButton.onClick.Invoke();

            // ---- Check 4: Comparison Screen — Hidden Spoiler (BottomTabBar MUST hide!) ----
            coord.OpenComparison(mockResults[0].Id, mockResults[1].Id);
            if (tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase4] BottomTabBar must be hidden on Comparison.");
            if (compare.IsTakeawayRevealed)
                throw new InvalidOperationException("[Phase4] Comparison takeaway spoiler must start hidden.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, compare.BackButton, compare.TakeawayButton);
            string p4 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_comparison_hidden.png", theme.parchment);

            // ---- Check 5: Comparison Screen — Revealed Takeaway (full Water + Light names!) ----
            compare.TakeawayButton.onClick.Invoke();
            if (!compare.IsTakeawayRevealed ||
                !compare.RevealedBodyText.Contains("Adequate Water + Adequate Light") ||
                !compare.RevealedBodyText.Contains("Adequate Water + No Light"))
            {
                throw new InvalidOperationException($"[Phase4] Revealed takeaway must interpolate full Water + Light names. Got: '{compare.RevealedBodyText}'");
            }
            string p5 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_comparison_revealed.png", theme.parchment);

            Debug.Log($"[Phase4 Gate] PASS — 5 Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}\n  - {p4}\n  - {p5}");
            EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p1));
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    private static List<ExperimentResult> BuildMockResults()
    {
        return new List<ExperimentResult>
        {
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, new Color32(74, 124, 56, 255), "Healthy sprout."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, new Color32(244, 232, 171, 255), "Etiolated shoot."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.5f, 2, "Radicle Emergence", 18.0f, 0f, null, null, "Stunted root."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0.0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed.")
        };
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }
}