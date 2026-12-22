using System;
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
/// Builds modular Phase 2 prefabs (BottomTabBar, ToastOverlay, ScanOverlay, HelpScreen),
/// assembles PlantARHudCanvas.prefab, wires AR_BeanTracking.unity, and runs the Phase 2 Verification Gate.
/// </summary>
public static class BuildPhase2ShellAndScreens
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string MarkerPath = "Assets/Markers/mungbean_target.jpg";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 2 - Build and Verify Gate")]
    public static void BuildAndVerifyPhase2()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 2 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");
        Texture2D markerTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerPath)
            ?? throw new InvalidOperationException($"Missing {MarkerPath}");

        System.IO.Directory.CreateDirectory(ScreensFolder);
        theme.ApplyScaleConfig(scale);

        // 1. Author standalone modular prefabs inside a clean temporary Stage Canvas
        GameObject tempCanvas = CreateRootCanvasShell("TempStage", theme, text, scale, sounds, out Transform safe, out PlantARHudCoordinator coord, out UIAudioPlayer audio);
        try
        {
            GameObject scanPrefab = SaveModulePrefab(BuildScanOverlay(safe, coord, theme, scale), ScreensFolder + "/Screen_ScanOverlay.prefab");
            GameObject helpPrefab = SaveModulePrefab(BuildHelpScreen(safe, coord, theme, scale, audio, markerTex), ScreensFolder + "/Screen_Help.prefab");
            GameObject tabPrefab = SaveModulePrefab(BuildBottomTabBar(safe, coord, theme, scale), ScreensFolder + "/Widget_BottomTabBar.prefab");
            GameObject toastPrefab = SaveModulePrefab(BuildToastOverlay(safe, coord, theme, scale), ScreensFolder + "/Widget_ToastOverlay.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Assemble PlantARHudCanvas.prefab from nested modular prefabs (Scan -> BottomTabBar -> Help -> Toast)
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds, out Transform hudSafe, out _, out _);
            try
            {
                WireRootHudFromModules(hudSafe, hudCanvas, scanPrefab, tabPrefab, helpPrefab, toastPrefab, coord: hudCanvas.GetComponent<PlantARHudCoordinator>(), audio: hudCanvas.GetComponent<UIAudioPlayer>());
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

        // 3. Wire into AR_BeanTracking.unity cleanly (startup state: ScanOverlay only)
        WireIntoScene(theme, text, scale, sounds);

        // 4. Verify containment, raycasts, SoftLocked Quiz toast, and capture 3 PNG screenshots
        VerifyPhase2Instance(theme);
    }

    private static GameObject CreateRootCanvasShell(
        string name, UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds,
        out Transform safeTransform, out PlantARHudCoordinator coord, out UIAudioPlayer audioPlayer)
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
        var viewport = canvasObj.GetComponent<PlantARViewportController>();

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

    private static GameObject BuildScanOverlay(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_ScanOverlay", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ScanOverlayView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());

        // 530x530 centered Chestnut framing reticle (144 uPx = 12em @ 1280w -> 530 uPx per spec)
        GameObject reticle = UIKitBuilder.CreateChild("FramingReticle", visual.transform, typeof(RectTransform), typeof(CanvasGroup));
        var retRect = reticle.GetComponent<RectTransform>();
        retRect.anchorMin = retRect.anchorMax = new Vector2(0.5f, 0.56f);
        retRect.sizeDelta = new Vector2(530f, 530f);

        UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(0f, 1f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(1f, 1f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(0f, 0f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(1f, 0f), 102f, 14f);

        // Centered dashed MarkerGhostCard (354x354 uPx)
        GameObject ghost = UIKitBuilder.CreateStickerCard("MarkerGhostCard", reticle.transform, theme, theme.ivory, theme.taupe, Color.clear, out RectTransform gFace, out Image gBorder, 0f);
        gBorder.gameObject.SetActive(false);
        GameObject gDashObj = UIKitBuilder.CreateChild("DashedBorder", gFace, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
        gDashObj.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(gDashObj.GetComponent<RectTransform>());
        gDashObj.GetComponent<UIDashedRoundedBorder>().Configure(theme.taupe, 44f, 8f, 22f, 16f);
        var gRect = ghost.GetComponent<RectTransform>();
        gRect.anchorMin = gRect.anchorMax = new Vector2(0.5f, 0.5f);
        gRect.sizeDelta = new Vector2(354f, 354f);
        var gVlg = UIKitBuilder.CreateVCol("Inner", gFace, 16f, TextAnchor.MiddleCenter, expandW: false, padding: new RectOffset(24, 24, 24, 24));
        UIKitBuilder.StretchFull(gVlg.GetComponent<RectTransform>());
        UIKitBuilder.CreateIconGlyph("Leaf", gVlg.transform, theme.iconLeaf, theme.moss, 96f);
        UIKitBuilder.CreateLabel("MarkerText", gVlg.transform, theme.fontBold, theme.bodySize, theme.espresso, TextAlignmentOptions.Center, "Marker", false, scale, theme);

        // Top-right Honey Help FAB (132x132 uPx)
        UIButtonVisual helpBtn = UIKitBuilder.CreateRoundedFab("HelpBtn", visual.transform, theme, scale, theme.honeyTint, theme.honeyGold, theme.honeyDark, theme.iconHelp, 132f);
        var hRect = helpBtn.GetComponent<RectTransform>();
        hRect.anchorMin = hRect.anchorMax = hRect.pivot = new Vector2(1f, 1f);
        hRect.anchoredPosition = new Vector2(-36f, -36f);

        // Bottom Idle Prompt Card (BottomTabBar is hidden on Scan; grows vertically to fit any font scale)
        GameObject idleCard = UIKitBuilder.CreateStickerCard("IdlePromptCard", visual.transform, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform iFace, out _, 11f);
        var iRect = idleCard.GetComponent<RectTransform>();
        iRect.anchorMin = iRect.anchorMax = new Vector2(0.5f, 0f);
        iRect.pivot = new Vector2(0.5f, 0f);
        iRect.anchoredPosition = new Vector2(0f, 96f);
        iRect.sizeDelta = new Vector2(1080f, 0f);
        var iFit = idleCard.AddComponent<ContentSizeFitter>();
        iFit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        iFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var iVlg = iFace.gameObject.AddComponent<VerticalLayoutGroup>();
        iVlg.padding = new RectOffset(40, 40, 26, 26);
        iVlg.childAlignment = TextAnchor.MiddleCenter;
        iVlg.childControlWidth = true;
        iVlg.childControlHeight = true;
        iVlg.childForceExpandWidth = true;
        iVlg.childForceExpandHeight = false;

        var idleTmp = UIKitBuilder.CreateLabel("Label", iFace, theme.fontBold, theme.labelSize, theme.umber, TextAlignmentOptions.Center, "Point camera at mung bean marker card", true, scale, theme);

        // Sand Wash Detecting Pill (swaps with IdlePromptCard; auto-grows width & height to fit scaled text)
        GameObject detPill = UIKitBuilder.CreateStickerCard("DetectingPill", visual.transform, theme, theme.sandWash, theme.chestnut, theme.chestnut, out RectTransform dFace, out _, 8f);
        var dRect = detPill.GetComponent<RectTransform>();
        dRect.anchorMin = dRect.anchorMax = new Vector2(0.5f, 0f);
        dRect.pivot = new Vector2(0.5f, 0f);
        dRect.anchoredPosition = new Vector2(0f, 96f);
        dRect.sizeDelta = Vector2.zero;
        var dFit = detPill.AddComponent<ContentSizeFitter>();
        dFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        dFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var dRow = dFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        dRow.padding = new RectOffset(36, 40, 22, 22);
        dRow.spacing = 18f;
        dRow.childAlignment = TextAnchor.MiddleCenter;
        dRow.childControlWidth = true;
        dRow.childControlHeight = true;
        dRow.childForceExpandWidth = false;
        dRow.childForceExpandHeight = false;

        Image dotImg = UIKitBuilder.CreateIconGlyph("PulseDot", dFace, theme.circleSprite, theme.chestnut, 32f);
        var detTmp = UIKitBuilder.CreateLabel("Label", dFace, theme.fontBold, theme.labelSize, theme.walnut, TextAlignmentOptions.Center, "Detecting mung bean marker...", false, scale, theme);
        detTmp.gameObject.AddComponent<LayoutElement>();
        detPill.SetActive(false);

        view.Wire(coord, visual, reticle.GetComponent<CanvasGroup>(), idleCard, idleTmp, detPill, dotImg.rectTransform, detTmp, helpBtn);
        return host;
    }

    private static GameObject BuildHelpScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale, UIAudioPlayer audio, Texture2D markerTex)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Help", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var helpView = host.AddComponent<HelpScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;
        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(44, 44, 28, 32);
        vVlg.spacing = 24f;
        vVlg.childControlWidth = true;
        vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true;
        vVlg.childForceExpandHeight = false;

        // Top Bar (Back w-8 h-8 = 118 uPx, title 16px = headingSize/titleSize Chestnut)
        HorizontalLayoutGroup topBar = UIKitBuilder.CreateHRow("TopBar", visual.transform, 28f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 22));
        topBar.gameObject.AddComponent<LayoutElement>().minHeight = 148f;
        UIButtonVisual backBtn = UIKitBuilder.CreateRoundedFab("BackBtn", topBar.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, theme.iconBack, 118f);
        UIKitBuilder.CreateHeaderDivider(topBar.transform, theme);
        var titleTmp = UIKitBuilder.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "AR Guide & Help", false, scale, theme);
        titleTmp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        // Scrollable Body
        UIKitBuilder.CreateScrollArea("HelpScroll", visual.transform, 28f, out RectTransform content);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 8, 32);

        // Reference Marker Card — HorizontalLayoutGroup directly on mFace so card auto-grows cleanly
        UIKitBuilder.CreateStickerCard("ReferenceMarkerCard", content, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform mFace, out _);
        var mRow = mFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        mRow.padding = new RectOffset(40, 40, 32, 32);
        mRow.spacing = 32f;
        mRow.childAlignment = TextAnchor.MiddleLeft;
        mRow.childControlWidth = true;
        mRow.childControlHeight = true;
        mRow.childForceExpandWidth = false;
        mRow.childForceExpandHeight = false;

        // Option 2: Real mungbean_target.jpg clipped inside a 176x176 rounded Moss Wash (#E5F2DC) + 8 uPx Moss (#4A7C38) frame
        GameObject markerFrame = UIKitBuilder.CreateChild("MarkerFrame", mFace, typeof(Image), typeof(LayoutElement));
        var mfLe = markerFrame.GetComponent<LayoutElement>();
        mfLe.minWidth = mfLe.preferredWidth = 176f;
        mfLe.minHeight = mfLe.preferredHeight = 176f;
        mfLe.flexibleWidth = mfLe.flexibleHeight = 0f;
        var mfBg = markerFrame.GetComponent<Image>();
        mfBg.sprite = theme.cardSprite;
        mfBg.type = Image.Type.Sliced;
        mfBg.color = theme.mossWash;
        mfBg.raycastTarget = false;

        GameObject photoMask = UIKitBuilder.CreateChild("PhotoMask", markerFrame.transform, typeof(Image), typeof(Mask));
        UIKitBuilder.StretchFull(photoMask.GetComponent<RectTransform>(), 6f, 6f, 6f, 6f);
        var maskImg = photoMask.GetComponent<Image>();
        maskImg.sprite = theme.cardSprite;
        maskImg.type = Image.Type.Sliced;
        maskImg.color = Color.white;
        maskImg.raycastTarget = false;
        photoMask.GetComponent<Mask>().showMaskGraphic = false;

        GameObject rawObj = UIKitBuilder.CreateChild("MarkerPreview", photoMask.transform, typeof(RawImage));
        UIKitBuilder.StretchFull(rawObj.GetComponent<RectTransform>());
        var rawImg = rawObj.GetComponent<RawImage>();
        rawImg.texture = markerTex;
        rawImg.raycastTarget = false;

        GameObject markerBorder = UIKitBuilder.CreateChild("GreenBorder", markerFrame.transform, typeof(Image));
        UIKitBuilder.StretchFull(markerBorder.GetComponent<RectTransform>());
        var mbImg = markerBorder.GetComponent<Image>();
        mbImg.sprite = theme.cardOutlineSprite;
        mbImg.type = Image.Type.Sliced;
        mbImg.color = theme.moss;
        mbImg.raycastTarget = false;

        VerticalLayoutGroup mTextCol = UIKitBuilder.CreateVCol("Texts", mFace, 8f);
        var mTextLe = mTextCol.gameObject.AddComponent<LayoutElement>();
        mTextLe.flexibleWidth = 1f;
        var mTitle = UIKitBuilder.CreateLabel("Title", mTextCol.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "Reference Marker Card", true, scale, theme);
        var mSub = UIKitBuilder.CreateLabel("Subtitle", mTextCol.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Left, "Keep flat & well lit for instant tracking.", true, scale, theme);

        // 4 Independent Help Accordion Steps (icons match HTML preview: camera, hotspot, sliders, compare)
        Sprite[] stepIcons = { theme.iconCamera, theme.iconHotspot, theme.iconSliders, theme.iconCompare };
        var steps = new HelpScreenView.HelpStepRefs[HelpScreenView.StepCount];
        for (int i = 0; i < HelpScreenView.StepCount; i++)
        {
            GameObject card = UIKitBuilder.CreateStickerCard($"HelpStep_{i}", content, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform sFace, out _);
            card.AddComponent<UIAccordionItem>();
            var sVlg = sFace.gameObject.AddComponent<VerticalLayoutGroup>();
            sVlg.padding = new RectOffset(44, 44, 34, 34);
            sVlg.spacing = 16f;
            sVlg.childControlWidth = true;
            sVlg.childControlHeight = true;
            sVlg.childForceExpandWidth = true;
            sVlg.childForceExpandHeight = false;

            HorizontalLayoutGroup hdr = UIKitBuilder.CreateHRow($"Header_{i}", sFace, 24f, TextAnchor.MiddleLeft);
            hdr.gameObject.AddComponent<LayoutElement>().minHeight = 96f;
            var hdrHit = hdr.gameObject.AddComponent<Image>();
            hdrHit.color = Color.clear;
            hdrHit.canvasRenderer.cullTransparentMesh = false;
            var hdrBtn = hdr.gameObject.AddComponent<Button>();
            UIKitBuilder.ConfigureNoNavButton(hdrBtn, hdrHit);

            // 88x88 uPx rounded Sand Wash badge (flexibleWidth/Height = 0 so it never stretches!)
            GameObject badge = UIKitBuilder.CreateStickerCard("StepBadge", hdr.transform, theme, theme.sandWash, theme.chestnut, theme.chestnut, out RectTransform bFace, out _, 0f);
            var bLe = badge.AddComponent<LayoutElement>();
            bLe.minWidth = bLe.preferredWidth = 88f;
            bLe.minHeight = bLe.preferredHeight = 88f;
            bLe.flexibleWidth = 0f;
            bLe.flexibleHeight = 0f;
            var bIcon = UIKitBuilder.CreateIconGlyph("Icon", bFace, stepIcons[i], theme.walnut, 46f);
            bIcon.rectTransform.anchorMin = bIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bIcon.rectTransform.anchoredPosition = Vector2.zero;

            var sTitle = UIKitBuilder.CreateLabel("Title", hdr.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, $"Step {i + 1}", true, scale, theme);
            sTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Image chev = UIKitBuilder.CreateIconGlyph("Chevron", hdr.transform, theme.iconChevronDown, theme.umber, 44f);

            // Body has NO left indent so Placeholder16x9 spans the full card width
            GameObject body = UIKitBuilder.CreateChild("Body", sFace, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var bLe2 = body.GetComponent<LayoutElement>();
            var bGroup = body.GetComponent<CanvasGroup>();
            var bVlg = body.GetComponent<VerticalLayoutGroup>();
            bVlg.padding = new RectOffset(0, 0, 14, 10);
            bVlg.spacing = 24f;
            bVlg.childControlWidth = true;
            bVlg.childControlHeight = true;
            bVlg.childForceExpandWidth = true;
            bVlg.childForceExpandHeight = false;

            // Only the description paragraph gets pl-8 (112 uPx = 88 badge + 24 gap)
            VerticalLayoutGroup textWrap = UIKitBuilder.CreateVCol("BodyTextWrap", body.transform, 0f, padding: new RectOffset(112, 0, 0, 0));
            var bText = UIKitBuilder.CreateLabel("BodyText", textWrap.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.TopLeft, "Step description...", true, scale, theme);

            // Full-width 16:9 Placeholder with #F3ECE2 rounded fill + uniform procedural dashed border
            GameObject ph = UIKitBuilder.CreateChild("Placeholder16x9", body.transform, typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            var phLe = ph.GetComponent<LayoutElement>();
            phLe.minHeight = phLe.preferredHeight = 412f;
            var phBg = ph.GetComponent<Image>();
            phBg.sprite = theme.cardSprite;
            phBg.type = Image.Type.Sliced;
            phBg.color = theme.modalSurfaceSubtle; // #F3ECE2
            phBg.raycastTarget = false;

            GameObject phDash = UIKitBuilder.CreateChild("DashedBorder", ph.transform, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
            phDash.GetComponent<LayoutElement>().ignoreLayout = true;
            UIKitBuilder.StretchFull(phDash.GetComponent<RectTransform>());
            phDash.GetComponent<UIDashedRoundedBorder>().Configure(theme.taupe, 44f, 8f, 22f, 16f);

            var phVlg = ph.GetComponent<VerticalLayoutGroup>();
            phVlg.padding = new RectOffset(32, 32, 24, 24);
            phVlg.spacing = 12f;
            phVlg.childAlignment = TextAnchor.MiddleCenter;
            phVlg.childControlWidth = true;
            phVlg.childControlHeight = true;
            phVlg.childForceExpandWidth = false;
            phVlg.childForceExpandHeight = false;
            UIKitBuilder.CreateIconGlyph("GalleryIcon", ph.transform, theme.iconGallery, theme.chestnut, 72f);
            var imgTitle = UIKitBuilder.CreateLabel("ImageTitle", ph.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Center, "Guide Preview", true, scale, theme);
            var imgCap = UIKitBuilder.CreateLabel("Caption", ph.transform, theme.fontRegular, theme.captionSize, theme.mutedStone, TextAlignmentOptions.Center, "Image Placeholder (16:9)", true, scale, theme);

            var acc = card.GetComponent<UIAccordionItem>();
            acc.Wire(hdrBtn, chev.rectTransform, bLe2, bGroup, audio, startExpanded: i == 0, widthFallback: 1120f);

            steps[i] = new HelpScreenView.HelpStepRefs
            {
                accordion = acc,
                titleLabel = sTitle,
                bodyLabel = bText,
                imageTitleLabel = imgTitle,
                placeholderCaptionLabel = imgCap
            };
        }

        visual.SetActive(false);
        helpView.Wire(coord, visual, backBtn, titleTmp, rawImg, mTitle, mSub, steps);
        return host;
    }

    private static GameObject BuildBottomTabBar(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Widget_BottomTabBar", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<BottomTabBarView>();

        GameObject bar = UIKitBuilder.CreateChild("TabBarRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
        var barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(1f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.anchoredPosition = Vector2.zero;
        barRect.sizeDelta = new Vector2(0f, theme.tabBarHeightPx);
        UIKitBuilder.AttachScaled(bar, scale, UIScaleRole.TabBar);
        bar.GetComponent<Image>().color = theme.ivory;

        GameObject topBorder = UIKitBuilder.CreateChild("TopBorder", bar.transform, typeof(Image), typeof(LayoutElement));
        topBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        var tbRect = topBorder.GetComponent<RectTransform>();
        tbRect.anchorMin = new Vector2(0f, 1f);
        tbRect.anchorMax = new Vector2(1f, 1f);
        tbRect.pivot = new Vector2(0.5f, 1f);
        tbRect.sizeDelta = new Vector2(0f, 6f);
        topBorder.GetComponent<Image>().color = theme.sandstone;
        topBorder.GetComponent<Image>().raycastTarget = false;

        var hlg = bar.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(28, 28, 20, 20); hlg.spacing = 22f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        UIButtonVisual arTab = CreateTabItem("TabAR", bar.transform, theme, scale, "AR Lab", theme.iconLeaf, out _);
        UIButtonVisual quizTab = CreateTabItem("TabQuiz", bar.transform, theme, scale, "Quiz", theme.iconQuiz, out GameObject lockIcon);
        UIButtonVisual progTab = CreateTabItem("TabProgress", bar.transform, theme, scale, "Progress", theme.iconTrophy, out _);

        bar.SetActive(false);
        view.Wire(coord, bar, arTab, quizTab, lockIcon, progTab);
        return host;
    }

    private static UIButtonVisual CreateTabItem(
        string name, Transform parent, UITheme theme, UIScaleConfig scale,
        string label, Sprite iconSprite, out GameObject lockObj)
    {
        GameObject root = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<LayoutElement>().minHeight = theme.minTouchTarget;
        var bg = root.GetComponent<Image>();
        bg.sprite = theme.cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = Color.clear;

        GameObject border = UIKitBuilder.CreateChild("Border", root.transform, typeof(Image));
        UIKitBuilder.StretchFull(border.GetComponent<RectTransform>());
        var bImg = border.GetComponent<Image>();
        bImg.sprite = theme.cardOutlineSprite;
        bImg.type = Image.Type.Sliced;
        bImg.color = Color.clear;
        bImg.raycastTarget = false;

        VerticalLayoutGroup faceVlg = UIKitBuilder.CreateVCol("Face", root.transform, 6f, TextAnchor.MiddleCenter, expandW: false, padding: new RectOffset(8, 8, 8, 8));
        UIKitBuilder.StretchFull(faceVlg.GetComponent<RectTransform>());

        HorizontalLayoutGroup icons = UIKitBuilder.CreateHRow("Icons", faceVlg.transform, 6f, TextAnchor.MiddleCenter);
        float iconPx = Mathf.Round(48f * Mathf.Clamp(scale.LayoutScaleFactor, 1f, 1.35f));
        Image iconImg = UIKitBuilder.CreateIconGlyph("Icon", icons.transform, iconSprite, theme.umber, iconPx);
        Image lockImg = UIKitBuilder.CreateIconGlyph("Lock", icons.transform, theme.iconLock, theme.mutedStone, Mathf.Round(32f * Mathf.Clamp(scale.LayoutScaleFactor, 1f, 1.35f)));
        lockObj = lockImg.gameObject;
        lockObj.SetActive(false);

        TMP_Text tmp = UIKitBuilder.CreateLabel("Label", faceVlg.transform, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Center, label.ToUpperInvariant(), false, scale, theme);
        tmp.fontStyle = FontStyles.UpperCase;
        tmp.characterSpacing = 5.3f;

        Button btn = root.GetComponent<Button>();
        UIKitBuilder.ConfigureNoNavButton(btn, bg);
        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(btn, bg, bImg, iconImg, tmp, null, null, root.GetComponent<CanvasGroup>());
        visual.WireSticker(faceVlg.GetComponent<RectTransform>(), null, UIButtonVisual.PressStyle.BorderlessTap, null);
        return visual;
    }

    private static GameObject BuildToastOverlay(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Widget_ToastOverlay", safe, typeof(RectTransform), typeof(ToastOverlayView));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());

        GameObject pill = UIKitBuilder.CreateChild("ToastPill", host.transform, typeof(Image), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var pRect = pill.GetComponent<RectTransform>();
        pRect.anchorMin = pRect.anchorMax = pRect.pivot = new Vector2(0.5f, 1f);
        pRect.anchoredPosition = new Vector2(0f, -140f);
        var bg = pill.GetComponent<Image>();
        bg.sprite = theme.cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = theme.darkRoast;
        bg.raycastTarget = false;

        GameObject border = UIKitBuilder.CreateChild("Border", pill.transform, typeof(Image), typeof(LayoutElement));
        border.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(border.GetComponent<RectTransform>());
        var bImg = border.GetComponent<Image>();
        bImg.sprite = theme.cardOutlineSprite;
        bImg.type = Image.Type.Sliced;
        bImg.color = theme.darkRoast;
        bImg.raycastTarget = false;

        pill.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(36, 36, 18, 18);
        pill.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        pill.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var toastHlg = pill.GetComponent<HorizontalLayoutGroup>();
        toastHlg.padding = new RectOffset(44, 44, 22, 22);
        toastHlg.childAlignment = TextAnchor.MiddleCenter;
        toastHlg.childControlWidth = true;
        toastHlg.childControlHeight = true;
        toastHlg.childForceExpandWidth = false;
        toastHlg.childForceExpandHeight = false;

        var fitter = pill.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_Text label = UIKitBuilder.CreateLabel("Message", pill.transform, theme.fontBold, theme.captionSize, theme.ivory, TextAlignmentOptions.Center, "Toast", false, scale, theme);
        label.gameObject.AddComponent<LayoutElement>();
        pill.SetActive(false);

        host.GetComponent<ToastOverlayView>().Wire(coord, pill, pRect, pill.GetComponent<CanvasGroup>(), bg, bImg, label);
        return host;
    }

    private static GameObject SaveModulePrefab(GameObject obj, string assetPath)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, assetPath);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    private static void WireRootHudFromModules(
        Transform safe, GameObject canvasObj,
        GameObject scanPrefab, GameObject tabPrefab, GameObject helpPrefab, GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio)
    {
        GameObject scan = (GameObject)PrefabUtility.InstantiatePrefab(scanPrefab, safe);
        GameObject tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, safe);
        GameObject help = (GameObject)PrefabUtility.InstantiatePrefab(helpPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        BindCoordinator(scan.GetComponent<ScanOverlayView>(), coord);
        BindCoordinator(tab.GetComponent<BottomTabBarView>(), coord);
        BindCoordinator(help.GetComponent<HelpScreenView>(), coord);
        BindCoordinator(toast.GetComponent<ToastOverlayView>(), coord);

        foreach (UIAccordionItem acc in help.GetComponentsInChildren<UIAccordionItem>(true))
        {
            var accSo = new SerializedObject(acc);
            accSo.FindProperty("audioPlayer").objectReferenceValue = audio;
            accSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void BindCoordinator(Object target, PlantARHudCoordinator coord)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty("coordinator");
        if (prop != null)
        {
            prop.objectReferenceValue = coord;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireIntoScene(UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        BeanImageTracker tracker = roots.SelectMany(r => r.GetComponentsInChildren<BeanImageTracker>(true)).Single();

        EventSystem[] eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        if (eventSystems.Length == 0)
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

    private static void VerifyPhase2Instance(UITheme theme)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            var canvas = instance.GetComponent<Canvas>();
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var progress = instance.GetComponent<PlayerProgressStore>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var scan = instance.GetComponentInChildren<ScanOverlayView>(true);
            var help = instance.GetComponentInChildren<HelpScreenView>(true);
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

            Invoke(progress, "Awake");
            Invoke(coord, "Awake");
            Invoke(help, "Awake");
            Invoke(toast, "Awake");
            Invoke(coord, "OnEnable");
            Invoke(scan, "OnEnable");
            Invoke(help, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(toast, "OnEnable");
            progress.ResetPillar(ProgressPillar.All, results);

            // 1. Scan Idle state: BottomTabBar must stay hidden, HelpBtn raycastable
            var scanHelpBtn = scan.transform.Find("VisualRoot/HelpBtn")?.GetComponent<Button>()
                ?? throw new InvalidOperationException("ScanOverlay missing VisualRoot/HelpBtn.");
            var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject;
            if (tabBarRoot != null && tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase2] BottomTabBar must remain hidden on ScanOverlay.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, scanHelpBtn);
            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase2_scan_idle.png", theme.darkRoast);

            // 2. Scan Detecting state capture
            scan.SetDetectingState(true);
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase2_scan_detecting.png", theme.darkRoast);

            // 3. SoftLocked Quiz tab toast check (tabBar uses SoftLocked so click still emits lock toast)
            var quizBtn = tabBar.transform.Find("TabBarRoot/TabQuiz")?.GetComponent<UIButtonVisual>();
            if (quizBtn == null || quizBtn.CurrentState != UIButtonVisual.InteractionState.SoftLocked)
                throw new InvalidOperationException("[Phase2] Quiz tab must be SoftLocked when 0 conditions are saved.");

            quizBtn.Button.onClick.Invoke();

            if (!toast.IsShowing || toast.CurrentMessage != coord.Text.toasts.saveOneToUnlockQuiz)
                throw new InvalidOperationException($"[Phase2] Locked Quiz tap expected toast '{coord.Text.toasts.saveOneToUnlockQuiz}', got '{toast.CurrentMessage}'.");

            var toastPillRect = (RectTransform)toast.transform.Find("ToastPill");
            var toastLabelRect = (RectTransform)toast.transform.Find("ToastPill/Message");
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(toastPillRect);
            UIValidationHarness.AssertChildrenInsideContainer(toastPillRect, toastLabelRect);
            string pToast = UIValidationHarness.CaptureCanvasToPng(canvas, "phase2_toast_check.png", theme.darkRoast);

            toast.HideImmediate();

            // 4. Help Screen open, ScrollRect/Viewport, Accordion heights, Containment & Raycast
            coord.OpenSheet(HudSheet.Help);
            GameObject helpVisual = help.transform.Find("VisualRoot")?.gameObject
                ?? throw new InvalidOperationException("HelpScreen missing VisualRoot.");
            var helpBack = helpVisual.transform.Find("TopBar/BackBtn")?.GetComponent<Button>()
                ?? throw new InvalidOperationException("HelpScreen missing BackBtn.");
            var helpScroll = helpVisual.transform.Find("HelpScroll")?.GetComponent<ScrollRect>()
                ?? throw new InvalidOperationException("HelpScreen missing HelpScroll.");
            if (helpScroll.viewport == null || helpScroll.content == null || !helpScroll.GetComponent<Image>().raycastTarget)
                throw new InvalidOperationException("[Phase2] HelpScroll must have valid viewport, content, and raycastable clear Image.");

            var firstAccordion = help.GetComponentInChildren<UIAccordionItem>(true);
            if (firstAccordion == null || !firstAccordion.IsExpanded)
                throw new InvalidOperationException("[Phase2] Help Step 0 accordion must start expanded.");

            var step0Hdr = helpScroll.content.Find("HelpStep_0/Face/Header_0")?.GetComponent<Button>();
            UIValidationHarness.AssertChildrenInsideContainer((RectTransform)helpScroll.content,
                (RectTransform)helpScroll.content.Find("ReferenceMarkerCard"),
                (RectTransform)helpScroll.content.Find("HelpStep_0"));
            UIValidationHarness.AssertButtonsRaycastable(canvas, helpBack, step0Hdr);
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase2_help_screen.png", theme.parchment);

            // 5. Closing Help must cleanly restore ScanOverlay (host never self-deactivates)
            helpBack.onClick.Invoke();
            GameObject scanVisual = scan.transform.Find("VisualRoot")?.gameObject;
            if (scanVisual == null || !scanVisual.activeSelf || helpVisual.activeSelf)
                throw new InvalidOperationException("[Phase2] Closing HelpScreen must cleanly restore ScanOverlay/VisualRoot.");

            Debug.Log($"[Phase2 Gate] PASS — Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}");
            EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p3));
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }
}