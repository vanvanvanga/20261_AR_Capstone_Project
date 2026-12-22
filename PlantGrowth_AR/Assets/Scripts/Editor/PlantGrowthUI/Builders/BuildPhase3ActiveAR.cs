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
/// Builds modular Phase 3 prefabs (UI_HotspotPin, HotspotLayer, ActiveARHud, PartsSheet, ConditionsSheet),
/// reassembles PlantARHudCanvas.prefab with Phase 2 + Phase 3 prefabs in strict z-order, wires AR_BeanTracking.unity,
/// and runs the automated 8-capture Phase 3 Verification Gate.
/// </summary>
public static class BuildPhase3ActiveAR
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string BeanAnchorPath = "Assets/Prefabs/BeanAnchor.prefab";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 3 - Build and Verify Gate")]
    public static void BuildAndVerifyPhase3()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 3 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");

        // Ensure Phase 2 modular prefabs exist before assembling the combined root canvas.
        GameObject scanPrefab = RequirePrefab(ScreensFolder + "/Screen_ScanOverlay.prefab");
        GameObject tabPrefab = RequirePrefab(ScreensFolder + "/Widget_BottomTabBar.prefab");
        GameObject helpPrefab = RequirePrefab(ScreensFolder + "/Screen_Help.prefab");
        GameObject toastPrefab = RequirePrefab(ScreensFolder + "/Widget_ToastOverlay.prefab");

        theme.ApplyScaleConfig(scale);

        // 1. Author standalone Phase 3 modular prefabs inside a clean temporary Stage Canvas.
        GameObject tempCanvas = CreateRootCanvasShell("TempPhase3Stage", theme, text, scale, sounds,
            out Transform safe, out PlantARHudCoordinator coord, out UIAudioPlayer audio,
            out OutsideTapDismissController dismiss, out PlantARViewportController viewport);
        try
        {
            GameObject pinPrefab = SaveModulePrefab(BuildHotspotPinPrefab(safe, theme, scale), ScreensFolder + "/UI_HotspotPin.prefab");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject hotspotPrefab = SaveModulePrefab(BuildHotspotLayer(safe, coord, viewport, dismiss, pinPrefab, theme, scale), ScreensFolder + "/Screen_HotspotLayer.prefab");
            GameObject activePrefab = SaveModulePrefab(BuildActiveARHud(safe, coord, dismiss, audio, theme, scale), ScreensFolder + "/Screen_ActiveARHud.prefab");
            GameObject partsPrefab = SaveModulePrefab(BuildPartsSheet(safe, coord, dismiss, audio, theme, scale), ScreensFolder + "/Screen_PartsSheet.prefab");
            GameObject condPrefab = SaveModulePrefab(BuildConditionsSheet(safe, coord, dismiss, theme, scale), ScreensFolder + "/Screen_ConditionsSheet.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Reassemble PlantARHudCanvas.prefab in exact z-order inside SafeArea:
            // ScanOverlay -> HotspotLayer -> ActiveARHud -> PartsSheet -> ConditionsSheet -> BottomTabBar -> Help -> Toast
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds,
                out Transform hudSafe, out PlantARHudCoordinator hudCoord, out UIAudioPlayer hudAudio,
                out OutsideTapDismissController hudDismiss, out PlantARViewportController hudViewport);
            try
            {
                WireRootHudFromModules(
                    hudSafe,
                    scanPrefab, hotspotPrefab, activePrefab, partsPrefab, condPrefab, tabPrefab, helpPrefab, toastPrefab,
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

        // 4. Execute full Phase 3 Verification Gate (8 PNG captures + containment + raycast + state tests).
        VerifyPhase3Instance(theme);
    }

    private static GameObject RequirePrefab(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(path)
        ?? throw new InvalidOperationException($"Missing required Phase 2 prefab at {path}. Run Phase 2 Gate first.");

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

    private static GameObject BuildHotspotPinPrefab(Transform parent, UITheme theme, UIScaleConfig scale)
    {
        GameObject root = UIKitBuilder.CreateChild("UI_HotspotPin", parent, typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIHotspotPin));
        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(102f, 102f); // >= 96 uPx touch target

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(root.GetComponent<Button>(), hitImg);

        GameObject ringObj = UIKitBuilder.CreateChild("OuterRing", root.transform, typeof(Image));
        var rRect = ringObj.GetComponent<RectTransform>();
        rRect.anchorMin = rRect.anchorMax = new Vector2(0.5f, 0.5f);
        rRect.sizeDelta = new Vector2(62f, 62f);
        var ringImg = ringObj.GetComponent<Image>();
        ringImg.sprite = theme.circleRingSprite;
        ringImg.preserveAspect = true;
        ringImg.color = theme.espresso;
        ringImg.raycastTarget = false;

        GameObject whiteHalo = UIKitBuilder.CreateChild("WhiteHalo", ringObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(whiteHalo.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);
        var haloImg = whiteHalo.GetComponent<Image>();
        haloImg.sprite = theme.circleSprite;
        haloImg.preserveAspect = true;
        haloImg.color = Color.white;
        haloImg.raycastTarget = false;

        GameObject dotObj = UIKitBuilder.CreateChild("InnerDot", ringObj.transform, typeof(Image));
        var dRect = dotObj.GetComponent<RectTransform>();
        dRect.anchorMin = dRect.anchorMax = new Vector2(0.5f, 0.5f);
        dRect.sizeDelta = new Vector2(36f, 36f);
        var dotImg = dotObj.GetComponent<Image>();
        dotImg.sprite = theme.circleSprite;
        dotImg.preserveAspect = true;
        dotImg.color = theme.chestnut;
        dotImg.raycastTarget = false;

        GameObject tag = UIKitBuilder.CreateChild("NameTag", root.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var tagRect = tag.GetComponent<RectTransform>();
        tagRect.anchorMin = tagRect.anchorMax = new Vector2(0.5f, 1f);
        tagRect.pivot = new Vector2(0.5f, 0f);
        tagRect.anchoredPosition = new Vector2(0f, 12f);
        var tagBg = tag.GetComponent<Image>();
        tagBg.sprite = theme.cardSprite;
        tagBg.type = Image.Type.Sliced;
        tagBg.color = theme.espresso;
        tagBg.raycastTarget = false;

        var tagHlg = tag.GetComponent<HorizontalLayoutGroup>();
        tagHlg.padding = new RectOffset(24, 24, 10, 10);
        tagHlg.childAlignment = TextAnchor.MiddleCenter;
        tagHlg.childControlWidth = true;
        tagHlg.childControlHeight = true;
        tagHlg.childForceExpandWidth = false;
        tagHlg.childForceExpandHeight = false;

        var tagFit = tag.GetComponent<ContentSizeFitter>();
        tagFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        tagFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_Text tagLabel = UIKitBuilder.CreateLabel("Label", tag.transform, theme.fontBold, theme.microSize, theme.ivory, TextAlignmentOptions.Center, "Part", false, scale, theme);
        tagLabel.gameObject.AddComponent<LayoutElement>();
        tag.SetActive(false);

        root.GetComponent<UIHotspotPin>().Wire("SeedCoat", theme.chestnut, root.GetComponent<Button>(), ringImg, dotImg, tag, tagLabel);
        return root;
    }

    private static GameObject BuildHotspotLayer(
    Transform safe, PlantARHudCoordinator coord, PlantARViewportController viewport,
    OutsideTapDismissController dismiss, GameObject pinPrefab, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_HotspotLayer", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<HotspotLayerView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());

        // Pins stage keeps 404 uPx bottom clearance matching Seedling3DStage.
        GameObject pinsStage = UIKitBuilder.CreateChild("PinsStage", visual.transform, typeof(RectTransform));
        var stageRect = pinsStage.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(stageRect, 48f, 460f, 48f, 200f);

        var pinInstances = new UIHotspotPin[HotspotLayerView.PartIds.Length];
        for (int i = 0; i < HotspotLayerView.PartIds.Length; i++)
        {
            GameObject pinObj = (GameObject)PrefabUtility.InstantiatePrefab(pinPrefab, pinsStage.transform);
            string partId = HotspotLayerView.PartIds[i];
            pinObj.name = $"Pin_{partId}";
            var pin = pinObj.GetComponent<UIHotspotPin>();
            pin.Wire(
                partId,
                HotspotLayerView.PartColors[i],
                pin.Button,
                pinObj.transform.Find("OuterRing")?.GetComponent<Image>(),
                pinObj.transform.Find("OuterRing/InnerDot")?.GetComponent<Image>(),
                pinObj.transform.Find("NameTag")?.gameObject,
                pinObj.transform.Find("NameTag/Label")?.GetComponent<TMP_Text>());
            pinInstances[i] = pin;
        }

        // Left-anchored PinCalloutCard (706 uPx wide, Ivory + Chestnut border/lip)
        GameObject callout = UIKitBuilder.CreateStickerCard("PinCalloutCard", visual.transform, theme, theme.ivory, theme.walnut, theme.chestnut, out RectTransform cFace, out _, 12f);
        var cGroup = callout.AddComponent<CanvasGroup>();
        var cRect = callout.GetComponent<RectTransform>();
        cRect.anchorMin = cRect.anchorMax = new Vector2(0f, 0.5f);
        cRect.pivot = new Vector2(0f, 0.5f);
        cRect.anchoredPosition = new Vector2(44f, 60f);
        cRect.sizeDelta = new Vector2(706f, 0f);
        callout.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var cVlg = cFace.gameObject.AddComponent<VerticalLayoutGroup>();
        cVlg.padding = new RectOffset(36, 36, 36, 36);
        cVlg.spacing = 16f;
        cVlg.childControlWidth = true;
        cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true;
        cVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup cHdr = UIKitBuilder.CreateHRow("Header", cFace, 12f, TextAnchor.MiddleLeft);
        var cTitle = UIKitBuilder.CreateLabel("Title", cHdr.transform, theme.fontBold, theme.labelSize, theme.chestnut, TextAlignmentOptions.Left, "Plant Part", true, scale, theme);
        cTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        GameObject closeSpacer = UIKitBuilder.CreateChild("CloseSpacer", cHdr.transform, typeof(RectTransform), typeof(LayoutElement));
        var csLe = closeSpacer.GetComponent<LayoutElement>();
        csLe.minWidth = csLe.preferredWidth = 64f;
        csLe.minHeight = csLe.preferredHeight = 0f;

        var cBody = UIKitBuilder.CreateLabel("Body", cFace, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.TopLeft, "Part description", true, scale, theme);
        cBody.gameObject.AddComponent<LayoutElement>().minHeight = 64f;

        // Place CloseBtn as an ignoreLayout overlay so its 96x96 touch target never inflates Header's top padding.
        UIButtonVisual closeVis = UIKitBuilder.CreateBorderlessIconButton("CloseBtn", cFace, theme, theme.iconClose, theme.umber, 96f, 44f);
        closeVis.GetComponent<LayoutElement>().ignoreLayout = true;
        var closeRect = closeVis.GetComponent<RectTransform>();
        closeRect.anchorMin = closeRect.anchorMax = new Vector2(1f, 1f);
        closeRect.pivot = new Vector2(1f, 1f);
        closeRect.anchoredPosition = new Vector2(-10f, -14f);

        callout.SetActive(false);
        visual.SetActive(false);

        view.Wire(coord, viewport, dismiss, visual, stageRect, pinInstances, callout, cRect, cGroup, cTitle, cBody, closeVis.Button);
        return host;
    }

    private static GameObject BuildActiveARHud(
        Transform safe, PlantARHudCoordinator coord, OutsideTapDismissController dismiss,
        UIAudioPlayer audio, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_ActiveARHud", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var hudView = host.AddComponent<ActiveARHudView>();
        var zoomView = host.AddComponent<ZoomSliderDrawerView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());

        float uiScale = scale.LayoutScaleFactor;

        // ---- 1. Top Bar (Status Pill + Honey Help FAB) ----
        GameObject statusCard = UIKitBuilder.CreateStickerCard("ArTopStatusPill", visual.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstoneLip, out RectTransform sFace, out _, 10f);
        foreach (Image img in statusCard.GetComponentsInChildren<Image>(true)) img.raycastTarget = false;
        var sRect = statusCard.GetComponent<RectTransform>();
        sRect.anchorMin = sRect.anchorMax = sRect.pivot = new Vector2(0f, 1f);
        sRect.anchoredPosition = new Vector2(36f, -36f);
        sRect.sizeDelta = new Vector2(0f, Mathf.Round(100f * Mathf.Clamp(uiScale, 1f, 1.35f)));
        var sFit = statusCard.AddComponent<ContentSizeFitter>();
        sFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        sFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var sHlg = sFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        sHlg.padding = new RectOffset(32, 36, 18, 18);
        sHlg.spacing = 18f;
        sHlg.childAlignment = TextAnchor.MiddleLeft;
        sHlg.childControlWidth = true;
        sHlg.childControlHeight = true;
        sHlg.childForceExpandWidth = false;
        sHlg.childForceExpandHeight = false;

        Image statusDot = UIKitBuilder.CreateIconGlyph("Dot", sFace, theme.circleSprite, theme.moss, Mathf.Round(32f * Mathf.Clamp(uiScale, 1f, 1.3f)));
        TMP_Text statusLabel = UIKitBuilder.CreateLabel("StatusLabel", sFace, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Marker detected", false, scale, theme);
        statusLabel.gameObject.AddComponent<LayoutElement>();

        UIButtonVisual helpBtn = UIKitBuilder.CreateRoundedFab("HelpBtn", visual.transform, theme, scale, theme.honeyTint, theme.honeyGold, theme.honeyDark, theme.iconHelp, 132f);
        var hRect = helpBtn.GetComponent<RectTransform>();
        hRect.anchorMin = hRect.anchorMax = hRect.pivot = new Vector2(1f, 1f);
        hRect.anchoredPosition = new Vector2(-36f, -36f);

        // ---- 2. Non-Blocking TrackingLostReticleBanner (raycastTarget = false on EVERY graphic!) ----
        GameObject lostBanner = UIKitBuilder.CreateChild("TrackingLostReticleBanner", visual.transform, typeof(RectTransform));
        var lbRect = lostBanner.GetComponent<RectTransform>();
        lbRect.anchorMin = lbRect.anchorMax = new Vector2(0.5f, 0.56f);
        lbRect.sizeDelta = new Vector2(560f, 560f);
        UIKitBuilder.CreateCornerBracket(lostBanner.transform, theme, new Vector2(0f, 1f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(lostBanner.transform, theme, new Vector2(1f, 1f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(lostBanner.transform, theme, new Vector2(0f, 0f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(lostBanner.transform, theme, new Vector2(1f, 0f), 102f, 14f);

        GameObject lostCard = UIKitBuilder.CreateStickerCard("WarningCard", lostBanner.transform, theme, theme.honeyTint, theme.honeyGold, theme.honeyGold, out RectTransform lFace, out _, 10f);
        foreach (Image img in lostCard.GetComponentsInChildren<Image>(true)) img.raycastTarget = false;
        var lcRect = lostCard.GetComponent<RectTransform>();
        lcRect.anchorMin = lcRect.anchorMax = new Vector2(0.5f, 0.5f);
        lcRect.sizeDelta = new Vector2(840f, 0f);
        var lcFit = lostCard.AddComponent<ContentSizeFitter>();
        lcFit.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        lcFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var lcRow = lFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        lcRow.padding = new RectOffset(36, 40, 24, 24);
        lcRow.spacing = 18f;
        lcRow.childAlignment = TextAnchor.MiddleCenter;
        lcRow.childControlWidth = true;
        lcRow.childControlHeight = true;
        lcRow.childForceExpandWidth = false;
        lcRow.childForceExpandHeight = false;

        UIKitBuilder.CreateIconGlyph("WarnIcon", lFace, theme.iconWarning, theme.honeyDark, 52f);
        TMP_Text lostLabel = UIKitBuilder.CreateLabel("Label", lFace, theme.fontBold, theme.captionSize, theme.honeyDark, TextAlignmentOptions.Center, "Marker lost — align card to resume", true, scale, theme);
        lostLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        lostBanner.SetActive(false);

        // ---- 3. Right FAB Column (Parts, Zoom + In-Place Drawer, Conditions) ----
        GameObject fabCol = UIKitBuilder.CreateChild("FabColumnAnchor", visual.transform, typeof(RectTransform));
        var fcRect = fabCol.GetComponent<RectTransform>();
        fcRect.anchorMin = fcRect.anchorMax = new Vector2(1f, 0.52f);
        fcRect.pivot = new Vector2(1f, 0.5f);
        fcRect.anchoredPosition = new Vector2(-36f, 0f);
        fcRect.sizeDelta = new Vector2(148f, 148f);

        UIButtonVisual partsFab = UIKitBuilder.CreateRoundedFab("PartsFab", fabCol.transform, theme, scale, theme.mossWash, theme.moss, theme.mossDark, theme.iconPartsStack, 148f, theme.moss);
        var partsRect = partsFab.GetComponent<RectTransform>();
        partsRect.anchorMin = partsRect.anchorMax = partsRect.pivot = new Vector2(0.5f, 0.5f);
        partsRect.anchoredPosition = new Vector2(0f, ZoomSliderDrawerView.FabRestOffsetY);
        UIKitBuilder.AttachBadgePill(partsFab, theme, scale, theme.moss, Color.white, -18f, -4f);
        UIAttentionRing partsRing = UIKitBuilder.AttachAttentionRing(partsFab, theme, theme.chestnut);

        UIButtonVisual zoomFab = UIKitBuilder.CreateRoundedFab("ZoomFab", fabCol.transform, theme, scale, theme.slateBlueTint, theme.slateBlue, theme.slateBlueDark, theme.iconZoomPlus, 148f, theme.slateBlue);
        var zfRect = zoomFab.GetComponent<RectTransform>();
        zfRect.anchorMin = zfRect.anchorMax = zfRect.pivot = new Vector2(0.5f, 0.5f);
        zfRect.anchoredPosition = Vector2.zero;

        UIButtonVisual condFab = UIKitBuilder.CreateRoundedFab("ConditionsFab", fabCol.transform, theme, scale, theme.siennaTint, theme.sienna, theme.siennaDark, theme.iconSliders, 148f, theme.sienna);
        var condRect = condFab.GetComponent<RectTransform>();
        condRect.anchorMin = condRect.anchorMax = condRect.pivot = new Vector2(0.5f, 0.5f);
        condRect.anchoredPosition = new Vector2(0f, -ZoomSliderDrawerView.FabRestOffsetY);

        // Stationary-Thumb Zoom Inline Drawer (162x530 uPx)
        GameObject zoomDrawerObj = UIKitBuilder.CreateStickerCard("ZoomInplaceTrack", fabCol.transform, theme, theme.ivory, theme.slateBlue, theme.slateBlue, out RectTransform zFace, out _, 12f);
        var zHit = zoomDrawerObj.AddComponent<Image>();
        zHit.color = Color.clear;
        zHit.canvasRenderer.cullTransparentMesh = false;
        var zGroup = zoomDrawerObj.AddComponent<CanvasGroup>();
        var zRect = zoomDrawerObj.GetComponent<RectTransform>();
        zRect.anchorMin = zRect.anchorMax = new Vector2(0.5f, 0.5f);
        zRect.pivot = new Vector2(0.5f, 0.5f);
        zRect.sizeDelta = new Vector2(162f, ZoomSliderDrawerView.TrackHeight);
        zRect.anchoredPosition = Vector2.zero;

        TMP_Text zMax = UIKitBuilder.CreateLabel("MaxLabel", zFace, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Center, "3.0×", false, scale, theme);
        var zMaxRt = zMax.rectTransform;
        zMaxRt.anchorMin = new Vector2(0f, 1f); zMaxRt.anchorMax = new Vector2(1f, 1f); zMaxRt.pivot = new Vector2(0.5f, 1f);
        zMaxRt.anchoredPosition = new Vector2(0f, -14f); zMaxRt.sizeDelta = new Vector2(0f, 44f);

        TMP_Text zMin = UIKitBuilder.CreateLabel("MinLabel", zFace, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Center, "1.0×", false, scale, theme);
        var zMinRt = zMin.rectTransform;
        zMinRt.anchorMin = new Vector2(0f, 0f); zMinRt.anchorMax = new Vector2(1f, 0f); zMinRt.pivot = new Vector2(0.5f, 0f);
        zMinRt.anchoredPosition = new Vector2(0f, 14f); zMinRt.sizeDelta = new Vector2(0f, 44f);

        GameObject zRailObj = UIKitBuilder.CreateChild("VerticalRail", zFace, typeof(Image));
        var zrRect = zRailObj.GetComponent<RectTransform>();
        zrRect.anchorMin = zrRect.anchorMax = new Vector2(0.5f, 0.5f);
        zrRect.sizeDelta = new Vector2(30f, ZoomSliderDrawerView.RailHeight);
        var zrImg = zRailObj.GetComponent<Image>();
        zrImg.sprite = theme.pillSprite;
        zrImg.type = Image.Type.Sliced;
        zrImg.pixelsPerUnitMultiplier = 4.2f; // 63px pill border / 4.2 = 15uPx -> true semicircular ends on 30uPx bar
        zrImg.color = theme.sandstone;
        zrImg.raycastTarget = false;

        GameObject zFillObj = UIKitBuilder.CreateChild("Fill", zRailObj.transform, typeof(Image));
        var zfFillRect = zFillObj.GetComponent<RectTransform>();
        zfFillRect.anchorMin = Vector2.zero; zfFillRect.anchorMax = new Vector2(1f, 0.25f);
        zfFillRect.offsetMin = zfFillRect.offsetMax = Vector2.zero;
        var zfFillImg = zFillObj.GetComponent<Image>();
        zfFillImg.sprite = theme.pillSprite;
        zfFillImg.type = Image.Type.Sliced;
        zfFillImg.pixelsPerUnitMultiplier = 4.2f;
        zfFillImg.color = theme.slateBlue;
        zfFillImg.raycastTarget = false;

        GameObject zThumbObj = UIKitBuilder.CreateChild("ZoomStationaryThumb", zFace, typeof(Image));
        var zThumbRect = zThumbObj.GetComponent<RectTransform>();
        zThumbRect.anchorMin = zThumbRect.anchorMax = new Vector2(0.5f, 0.5f);
        zThumbRect.sizeDelta = new Vector2(148f, 148f);
        var ztImg = zThumbObj.GetComponent<Image>();
        ztImg.sprite = theme.cardSprite; ztImg.type = Image.Type.Sliced; ztImg.color = theme.slateBlue; ztImg.raycastTarget = false;

        GameObject zThumbBorder = UIKitBuilder.CreateChild("Border", zThumbObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(zThumbBorder.GetComponent<RectTransform>());
        var ztbImg = zThumbBorder.GetComponent<Image>();
        ztbImg.sprite = theme.cardOutlineSprite; ztbImg.type = Image.Type.Sliced; ztbImg.color = theme.slateBlueDark; ztbImg.raycastTarget = false;

        Image zThumbIcon = UIKitBuilder.CreateIconGlyph("Icon", zThumbObj.transform, theme.iconZoom, Color.white, 58f);
        zThumbIcon.rectTransform.anchorMin = zThumbIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        // Dark Roast live readout badge beside thumb
        GameObject zBadge = UIKitBuilder.CreateChild("ZoomReadoutBadge", zThumbObj.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var zbRect = zBadge.GetComponent<RectTransform>();
        zbRect.anchorMin = zbRect.anchorMax = new Vector2(0f, 0.5f);
        zbRect.pivot = new Vector2(1f, 0.5f);
        zbRect.anchoredPosition = new Vector2(-28f, 0f);
        var zbBg = zBadge.GetComponent<Image>();
        zbBg.sprite = theme.cardSprite; zbBg.type = Image.Type.Sliced; zbBg.color = theme.darkRoast; zbBg.raycastTarget = false;

        GameObject zbBorder = UIKitBuilder.CreateChild("Border", zBadge.transform, typeof(Image), typeof(LayoutElement));
        zbBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(zbBorder.GetComponent<RectTransform>());
        var zbbImg = zbBorder.GetComponent<Image>();
        zbbImg.sprite = theme.cardOutlineSprite; zbbImg.type = Image.Type.Sliced; zbbImg.color = theme.caramel; zbbImg.raycastTarget = false;

        var zbHlg = zBadge.GetComponent<HorizontalLayoutGroup>();
        zbHlg.padding = new RectOffset(28, 28, 10, 10);
        zbHlg.childAlignment = TextAnchor.MiddleCenter;
        zbHlg.childControlWidth = true; zbHlg.childControlHeight = true;
        zbHlg.childForceExpandWidth = false; zbHlg.childForceExpandHeight = false;
        var zbFit = zBadge.GetComponent<ContentSizeFitter>();
        zbFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        zbFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_Text zReadout = UIKitBuilder.CreateLabel("Value", zBadge.transform, theme.fontBold, theme.captionSize, theme.ivory, TextAlignmentOptions.Center, "1.5×", false, scale, theme);
        zReadout.gameObject.AddComponent<LayoutElement>();
        zoomDrawerObj.SetActive(false);

        zoomView.Wire(coord, dismiss, zoomFab, zoomDrawerObj, zRect, zGroup, zrRect, zfFillRect, zThumbRect, zReadout, zMax, zMin, partsRect, condRect);

        // ---- 4. Bottom Dock Above Tab Bar ----
        GameObject dock = UIKitBuilder.CreateChild("BottomDockAboveTabBar", visual.transform, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var dockRect = dock.GetComponent<RectTransform>();
        dockRect.anchorMin = new Vector2(0f, 0f);
        dockRect.anchorMax = new Vector2(1f, 0f);
        dockRect.pivot = new Vector2(0.5f, 0f);
        dockRect.offsetMin = new Vector2(36f, 164f);
        dockRect.offsetMax = new Vector2(-36f, 164f);
        UIKitBuilder.AttachScaled(dock, scale, UIScaleRole.BottomDockAboveTabBar);
        var dockVlg = dock.GetComponent<VerticalLayoutGroup>();
        dockVlg.spacing = 18f;
        dockVlg.childControlWidth = true; dockVlg.childControlHeight = true;
        dockVlg.childForceExpandWidth = true; dockVlg.childForceExpandHeight = false;
        dock.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 4a. Default-expanded NarrationAccordionCard
        GameObject narCard = UIKitBuilder.CreateStickerCard("NarrationAccordionCard", dock.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstoneLip, out RectTransform nFace, out _, 10f);
        var narAcc = narCard.AddComponent<UIAccordionItem>();
        var nVlg = nFace.gameObject.AddComponent<VerticalLayoutGroup>();
        nVlg.padding = new RectOffset(32, 32, 18, 18);
        nVlg.spacing = 10f;
        nVlg.childControlWidth = true; nVlg.childControlHeight = true;
        nVlg.childForceExpandWidth = true; nVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup nHdr = UIKitBuilder.CreateHRow("Header", nFace, 16f, TextAnchor.MiddleLeft);
        nHdr.gameObject.AddComponent<LayoutElement>().minHeight = Mathf.Round(76f * Mathf.Clamp(uiScale, 1f, 1.4f));
        var nhHit = nHdr.gameObject.AddComponent<Image>();
        nhHit.color = Color.clear; nhHit.canvasRenderer.cullTransparentMesh = false;
        var nhBtn = nHdr.gameObject.AddComponent<Button>();
        UIKitBuilder.ConfigureNoNavButton(nhBtn, nhHit);

        Image narWater = UIKitBuilder.CreateIconGlyph("WaterGlyph", nHdr.transform, theme.iconWaterDrop, theme.slateBlue, 48f);
        Image narLight = UIKitBuilder.CreateIconGlyph("LightGlyph", nHdr.transform, theme.iconSun, theme.honeyGold, 48f);
        TMP_Text narTitle = UIKitBuilder.CreateLabel("Title", nHdr.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "Day 0 · Seed Hydration", false, scale, theme);
        narTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        Image narChev = UIKitBuilder.CreateIconGlyph("Chevron", nHdr.transform, theme.iconChevronDown, theme.umber, 40f);

        GameObject narBody = UIKitBuilder.CreateChild("Body", nFace, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        var nbLe = narBody.GetComponent<LayoutElement>();
        var nbGroup = narBody.GetComponent<CanvasGroup>();
        var nbVlg = narBody.GetComponent<VerticalLayoutGroup>();
        nbVlg.padding = new RectOffset(0, 0, 2, 6);
        nbVlg.childControlWidth = true; nbVlg.childControlHeight = true;
        nbVlg.childForceExpandWidth = true; nbVlg.childForceExpandHeight = false;
        TMP_Text narBodyText = UIKitBuilder.CreateLabel("BodyText", narBody.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.TopLeft, "The seed absorbs water, swells, and softens its protective seed coat.", true, scale, theme);
        narAcc.Wire(nhBtn, narChev.rectTransform, nbLe, nbGroup, audio, startExpanded: true, widthFallback: 1120f);

        // 4b. Unified PlaybackAndSaveCard (PlaybackRow + SaveReadyPrompt + SaveBar ALL strictly inside Face!)
        GameObject pbCard = UIKitBuilder.CreateStickerCard("PlaybackAndSaveCard", dock.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstoneLip, out RectTransform pbFace, out _, 10f);
        var pbGroup = pbCard.AddComponent<CanvasGroup>();
        var pbVlg = pbFace.gameObject.AddComponent<VerticalLayoutGroup>();
        pbVlg.padding = new RectOffset(32, 32, 22, 20);
        pbVlg.spacing = 18f;
        pbVlg.childControlWidth = true; pbVlg.childControlHeight = true;
        pbVlg.childForceExpandWidth = true; pbVlg.childForceExpandHeight = false;

        float btnScale = Mathf.Clamp(uiScale, 1f, 1.25f);
        float playBtnSize = Mathf.Round(108f * btnScale);
        float speedBtnWidth = Mathf.Round(132f * uiScale);
        float speedBtnHeight = Mathf.Round(102f * btnScale);

        // Row 1: PlaybackBlock (PlaybackRow + aligned DayNotchesRow underneath)
        VerticalLayoutGroup pbBlock = UIKitBuilder.CreateVCol("PlaybackBlock", pbFace, 8f);
        HorizontalLayoutGroup pbRow = UIKitBuilder.CreateHRow("PlaybackRow", pbBlock.transform, 22f, TextAnchor.MiddleCenter);
        pbRow.gameObject.AddComponent<LayoutElement>().minHeight = playBtnSize;

        UIButtonVisual playBtn = UIKitBuilder.CreateRoundedFab("PlayPauseBtn", pbRow.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, theme.iconPlay, playBtnSize, theme.chestnut);

        GameObject sliderObj = UIKitBuilder.CreateChild("TimelineScrubber", pbRow.transform, typeof(RectTransform), typeof(Image), typeof(Slider), typeof(LayoutElement));
        var slLe = sliderObj.GetComponent<LayoutElement>();
        slLe.flexibleWidth = 1f;
        slLe.minHeight = slLe.preferredHeight = 64f;
        var slHit = sliderObj.GetComponent<Image>();
        slHit.color = Color.clear;
        slHit.canvasRenderer.cullTransparentMesh = false;

        const float knobDiameter = 44f;
        const float knobRadius = knobDiameter * 0.5f;

        GameObject trackBg = UIKitBuilder.CreateChild("Track", sliderObj.transform, typeof(Image));
        var tbRect = trackBg.GetComponent<RectTransform>();
        tbRect.anchorMin = new Vector2(0f, 0.5f);
        tbRect.anchorMax = new Vector2(1f, 0.5f);
        tbRect.offsetMin = new Vector2(knobRadius, -10f);
        tbRect.offsetMax = new Vector2(-knobRadius, 10f);
        var trackImg = trackBg.GetComponent<Image>();
        trackImg.sprite = theme.barTrackSprite;
        trackImg.type = Image.Type.Sliced;
        trackImg.color = theme.sandstone;
        trackImg.raycastTarget = false;

        // Crisp vertical notch markers at exact Day 0..4 positions on the track
        for (int d = 0; d <= 4; d++)
        {
            float t = d / 4f;
            GameObject notch = UIKitBuilder.CreateChild($"BarNotch_{d}", trackBg.transform, typeof(Image));
            var nr = notch.GetComponent<RectTransform>();
            nr.anchorMin = nr.anchorMax = new Vector2(t, 0.5f);
            nr.pivot = new Vector2(0.5f, 0.5f);
            nr.anchoredPosition = Vector2.zero;
            nr.sizeDelta = new Vector2(6f, 28f);
            var nImg = notch.GetComponent<Image>();
            nImg.color = theme.taupe;
            nImg.raycastTarget = false;
        }

        GameObject fillArea = UIKitBuilder.CreateChild("Fill Area", sliderObj.transform, typeof(RectTransform));
        var faRect = fillArea.GetComponent<RectTransform>();
        faRect.anchorMin = new Vector2(0f, 0.5f);
        faRect.anchorMax = new Vector2(1f, 0.5f);
        faRect.offsetMin = new Vector2(knobRadius, -10f);
        faRect.offsetMax = new Vector2(-knobRadius, 10f);
        GameObject fillGo = UIKitBuilder.CreateChild("Fill", fillArea.transform, typeof(Image));
        var fRect = fillGo.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(fRect);
        var fImg = fillGo.GetComponent<Image>();
        fImg.sprite = theme.barFillSprite;
        fImg.type = Image.Type.Sliced;
        fImg.color = theme.chestnut;
        fImg.raycastTarget = false;

        // Fixed-height Handle Slide Area + sizeDelta.y = 0 guarantees a true 44x44 circle (never stretched vertically)
        GameObject handleArea = UIKitBuilder.CreateChild("Handle Slide Area", sliderObj.transform, typeof(RectTransform));
        var haRect = handleArea.GetComponent<RectTransform>();
        haRect.anchorMin = new Vector2(0f, 0.5f);
        haRect.anchorMax = new Vector2(1f, 0.5f);
        haRect.offsetMin = new Vector2(knobRadius, -knobRadius);
        haRect.offsetMax = new Vector2(-knobRadius, knobRadius);
        GameObject handleGo = UIKitBuilder.CreateChild("Handle", handleArea.transform, typeof(Image));
        var hdRect = handleGo.GetComponent<RectTransform>();
        hdRect.sizeDelta = new Vector2(knobDiameter, 0f);
        var hdImg = handleGo.GetComponent<Image>();
        hdImg.sprite = theme.circleSprite;
        hdImg.preserveAspect = true;
        hdImg.color = theme.chestnut;

        var slider = sliderObj.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 0f;
        slider.fillRect = fRect;
        slider.handleRect = hdRect;
        slider.targetGraphic = hdImg;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };

        UIButtonVisual speedBtn = UIKitBuilder.CreateStickerButton("SpeedBtn", pbRow.transform, theme, scale, theme.mossWash, theme.moss, theme.mossDark, "1×", null, speedBtnWidth, speedBtnHeight, theme.moss);

        // DayNotchesRow: "Day" aligns cleanly beneath PlayPauseBtn; 0..4 sit directly beneath the 5 track notches
        HorizontalLayoutGroup notchRow = UIKitBuilder.CreateHRow("DayNotches", pbBlock.transform, 22f, TextAnchor.MiddleCenter);
        float notchRowH = Mathf.Round(48f * uiScale);
        notchRow.gameObject.AddComponent<LayoutElement>().minHeight = notchRowH;

        TMP_Text dayLbl = UIKitBuilder.CreateLabel("DayWord", notchRow.transform, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Center, "Day", false, scale, theme);
        var dayLe = dayLbl.gameObject.AddComponent<LayoutElement>();
        dayLe.minWidth = dayLe.preferredWidth = playBtnSize;
        dayLe.flexibleWidth = 0f;

        GameObject ticksTrack = UIKitBuilder.CreateChild("TicksTrack", notchRow.transform, typeof(RectTransform), typeof(LayoutElement));
        var ttLe = ticksTrack.GetComponent<LayoutElement>();
        ttLe.flexibleWidth = 1f;
        ttLe.minHeight = ttLe.preferredHeight = notchRowH;

        GameObject ticksInset = UIKitBuilder.CreateChild("TicksInset", ticksTrack.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(ticksInset.GetComponent<RectTransform>(), knobRadius, 0f, knobRadius, 0f);
        for (int d = 0; d <= 4; d++)
        {
            float t = d / 4f;
            GameObject tickItem = UIKitBuilder.CreateChild($"Tick_{d}", ticksInset.transform, typeof(RectTransform));
            var tiRect = tickItem.GetComponent<RectTransform>();
            tiRect.anchorMin = tiRect.anchorMax = new Vector2(t, 0.5f);
            tiRect.pivot = new Vector2(0.5f, 0.5f);
            tiRect.anchoredPosition = Vector2.zero;
            tiRect.sizeDelta = new Vector2(64f, notchRowH);

            TMP_Text numLbl = UIKitBuilder.CreateLabel("Num", tickItem.transform, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Center, d.ToString(), false, scale, theme);
            UIKitBuilder.StretchFull(numLbl.rectTransform);
        }

        // Right spacer matching SpeedBtn width so TicksTrack matches TimelineScrubber width 1:1
        GameObject rightSpacer = UIKitBuilder.CreateChild("RightSpacer", notchRow.transform, typeof(RectTransform), typeof(LayoutElement));
        var rsLe = rightSpacer.GetComponent<LayoutElement>();
        rsLe.minWidth = rsLe.preferredWidth = speedBtnWidth;
        rsLe.flexibleWidth = 0f;

        // Row 2: Conditional SaveReadyPrompt
        HorizontalLayoutGroup promptRow = UIKitBuilder.CreateHRow("SaveReadyPrompt", pbFace, 10f, TextAnchor.MiddleCenter);
        promptRow.gameObject.AddComponent<LayoutElement>().minHeight = Mathf.Round(52f * uiScale);
        TMP_Text promptPre = UIKitBuilder.CreateLabel("Prefix", promptRow.transform, theme.fontBold, theme.captionSize, theme.chestnut, TextAlignmentOptions.Right, "New condition ready! Tap", false, scale, theme);
        UIKitBuilder.CreateIconGlyph("CamIcon", promptRow.transform, theme.iconCamera, theme.chestnut, Mathf.Round(42f * Mathf.Clamp(uiScale, 1f, 1.3f)));
        TMP_Text promptSuf = UIKitBuilder.CreateLabel("Suffix", promptRow.transform, theme.fontBold, theme.captionSize, theme.chestnut, TextAlignmentOptions.Left, "to collect.", false, scale, theme);
        promptRow.gameObject.SetActive(false);

        // Row 3: SaveBar (sized dynamically for button scale so SaveShutter never overflows PlaybackAndSaveCard)
        float shutterSize = Mathf.Round(162f * btnScale);
        float saveBarH = Mathf.Max(166f, shutterSize + 12f);
        GameObject saveBar = UIKitBuilder.CreateChild("SaveBar", pbFace, typeof(RectTransform), typeof(LayoutElement));
        var sbLe = saveBar.GetComponent<LayoutElement>();
        sbLe.minHeight = sbLe.preferredHeight = saveBarH;

        UIButtonVisual replayBtn = UIKitBuilder.CreateBorderlessIconButton("ReplayBtn", saveBar.transform, theme, theme.iconReset, theme.chestnut, 118f, 68f);
        var rpRect = replayBtn.GetComponent<RectTransform>();
        rpRect.anchorMin = rpRect.anchorMax = new Vector2(0f, 0.5f);
        rpRect.pivot = new Vector2(0f, 0.5f);
        rpRect.anchoredPosition = Vector2.zero;

        HorizontalLayoutGroup centerActions = UIKitBuilder.CreateHRow("CenterActions", saveBar.transform, 44f, TextAnchor.MiddleCenter);
        var caRect = centerActions.GetComponent<RectTransform>();
        caRect.anchorMin = caRect.anchorMax = new Vector2(0.5f, 0.5f);
        caRect.pivot = new Vector2(0.5f, 0.5f);
        var caFit = centerActions.gameObject.AddComponent<ContentSizeFitter>();
        caFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        caFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        UIButtonVisual galleryBtn = UIKitBuilder.CreateBorderlessIconButton("GalleryBtn", centerActions.transform, theme, theme.iconGallery, theme.honeyDark, 148f, 76f);
        UIKitBuilder.AttachBadgePill(galleryBtn, theme, scale, theme.moss, Color.white, -26f, -26f);

        UIButtonVisual saveShutter = UIKitBuilder.CreateRoundedFab("SaveShutterBtn", centerActions.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, theme.iconCamera, shutterSize, theme.chestnut);
        UIKitBuilder.AttachBadgePill(saveShutter, theme, scale, theme.moss, Color.white, -18f, -4f);
        UIAttentionRing saveRing = UIKitBuilder.AttachAttentionRing(saveShutter, theme, theme.chestnut);

        UIButtonVisual toggleHotspots = UIKitBuilder.CreateBorderlessIconButton("ToggleHotspotsBtn", centerActions.transform, theme, theme.iconHotspot, theme.slateBlue, 148f, 76f);

        // ---- 5. Snap-to-Gallery FX Overlays ----
        GameObject flashObj = UIKitBuilder.CreateChild("SnapFlashOverlay", visual.transform, typeof(Image));
        UIKitBuilder.StretchFull(flashObj.GetComponent<RectTransform>());
        var flashImg = flashObj.GetComponent<Image>();
        flashImg.color = new Color(1f, 0.99f, 0.97f, 0f);
        flashImg.raycastTarget = false;
        flashObj.SetActive(false);

        GameObject flyObj = UIKitBuilder.CreateChild("SnapFlyCard", visual.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var flyRect = flyObj.GetComponent<RectTransform>();
        flyRect.anchorMin = flyRect.anchorMax = new Vector2(0.5f, 0.5f);
        flyRect.sizeDelta = new Vector2(680f, 920f);
        var flyFrame = flyObj.GetComponent<Image>();
        flyFrame.sprite = theme.cardSprite; flyFrame.type = Image.Type.Sliced; flyFrame.color = theme.ivory; flyFrame.raycastTarget = false;
        GameObject flyRawGo = UIKitBuilder.CreateChild("Snapshot", flyObj.transform, typeof(RawImage));
        UIKitBuilder.StretchFull(flyRawGo.GetComponent<RectTransform>(), 16f, 16f, 16f, 16f);
        var flyRaw = flyRawGo.GetComponent<RawImage>();
        flyRaw.raycastTarget = false;
        flyObj.SetActive(false);

        visual.SetActive(false);

        hudView.WireCore(coord, visual, zoomView, statusDot, statusLabel, helpBtn, lostBanner, lostLabel);
        hudView.WireFabs(partsFab, partsRing, condFab);
        hudView.WireBottomDock(narAcc, narWater, narLight, narTitle, narBodyText, pbGroup, playBtn, slider, speedBtn,
            promptRow.gameObject, promptPre, promptSuf, replayBtn, galleryBtn, saveShutter, saveRing, toggleHotspots);
        hudView.WireSnapFx(flashImg, flyRect, flyObj.GetComponent<CanvasGroup>(), flyRaw);
        hudView.WireDynamicLayout(fcRect, dockRect, hRect);
        return host;
    }

    private static GameObject BuildPartsSheet(
    Transform safe, PlantARHudCoordinator coord, OutsideTapDismissController dismiss,
    UIAudioPlayer audio, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_PartsSheet", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<PartsSheetView>();

        // Right-anchored card ONLY — NO full-screen backdrop button (outside clicks pass through).
        GameObject card = UIKitBuilder.CreateStickerCard("PartsModalCard", host.transform, theme, theme.ivory, theme.chestnut, theme.chestnut, out RectTransform face, out _, 14f);
        var cGroup = card.AddComponent<CanvasGroup>();
        var cRect = card.GetComponent<RectTransform>();
        cRect.anchorMin = cRect.anchorMax = new Vector2(1f, 0.52f);
        cRect.pivot = new Vector2(1f, 0.5f);
        cRect.anchoredPosition = new Vector2(-220f, 0f);
        cRect.sizeDelta = new Vector2(860f, 840f);

        GameObject pointer = UIKitBuilder.CreateRightPointerTriangle("PartsTriangleConnector", card.transform, theme, theme.ivory, theme.chestnut,
            new Vector2(1f, 0f), new Vector2(0f, 92f), 40f);

        var cVlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        cVlg.padding = new RectOffset(44, 44, 40, 44);
        cVlg.spacing = 22f;
        cVlg.childControlWidth = true; cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true; cVlg.childForceExpandHeight = false;

        TMP_Text hdrTitle = UIKitBuilder.CreateLabel("Title", face, theme.fontDisplay, theme.headingSize, theme.chestnut, TextAlignmentOptions.Left, "Parts (0/5)", false, scale, theme);
        UIKitBuilder.CreateScrollArea("PartsScroll", face, 18f, out RectTransform content);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 6, 10);

        const float rowPpu = 1.5f;      // 44 / 1.5 = 29.3 uPx radius, 8 / 1.5 = 5.33 uPx border
        const float rowRadius = 29f;
        const float rowStroke = 5.5f;
        const float rowMinHeight = 104f;

        var rows = new PartsSheetView.PartRowRefs[HotspotLayerView.PartIds.Length];
        for (int i = 0; i < HotspotLayerView.PartIds.Length; i++)
        {
            string partId = HotspotLayerView.PartIds[i];
            Color dotCol = HotspotLayerView.PartColors[i];

            // Discovered accordion row (exact same radius, stroke, height & padding as undiscovered)
            GameObject dCard = UIKitBuilder.CreateStickerCard($"PartDiscovered_{partId}", content, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform dFace, out Image dBorder, 0f);
            dBorder.pixelsPerUnitMultiplier = rowPpu;
            var dFill = dFace.Find("Fill")?.GetComponent<Image>();
            if (dFill != null) dFill.pixelsPerUnitMultiplier = rowPpu;

            var acc = dCard.AddComponent<UIAccordionItem>();
            var dVlg = dFace.gameObject.AddComponent<VerticalLayoutGroup>();
            dVlg.padding = new RectOffset(28, 28, 18, 18);
            dVlg.spacing = 12f;
            dVlg.childControlWidth = true; dVlg.childControlHeight = true;
            dVlg.childForceExpandWidth = true; dVlg.childForceExpandHeight = false;

            HorizontalLayoutGroup dHdr = UIKitBuilder.CreateHRow("Header", dFace, 16f, TextAnchor.MiddleLeft);
            dHdr.gameObject.AddComponent<LayoutElement>().minHeight = rowMinHeight - 36f;
            var dhHit = dHdr.gameObject.AddComponent<Image>();
            dhHit.color = Color.clear; dhHit.canvasRenderer.cullTransparentMesh = false;
            var dhBtn = dHdr.gameObject.AddComponent<Button>();
            UIKitBuilder.ConfigureNoNavButton(dhBtn, dhHit);

            UIKitBuilder.CreateIconGlyph("Dot", dHdr.transform, theme.circleSprite, dotCol, 34f);
            TMP_Text pTitle = UIKitBuilder.CreateLabel("Title", dHdr.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, partId, false, scale, theme);
            pTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Image chev = UIKitBuilder.CreateIconGlyph("Chevron", dHdr.transform, theme.iconChevronDown, theme.umber, 36f);

            GameObject body = UIKitBuilder.CreateChild("Body", dFace, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var bLe = body.GetComponent<LayoutElement>();
            var bGrp = body.GetComponent<CanvasGroup>();
            var bVlg = body.GetComponent<VerticalLayoutGroup>();
            bVlg.padding = new RectOffset(50, 0, 2, 6);
            bVlg.childControlWidth = true; bVlg.childControlHeight = true;
            bVlg.childForceExpandWidth = true; bVlg.childForceExpandHeight = false;
            TMP_Text pBody = UIKitBuilder.CreateLabel("BodyText", body.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.TopLeft, "Description", true, scale, theme);
            acc.Wire(dhBtn, chev.rectTransform, bLe, bGrp, audio, startExpanded: false, widthFallback: 640f);

            // Undiscovered dashed placeholder row (matching radius, stroke, inset, height & padding)
            GameObject uCard = UIKitBuilder.CreateChild($"PartUndiscovered_{partId}", content, typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            var uLe = uCard.GetComponent<LayoutElement>();
            uLe.minHeight = uLe.preferredHeight = rowMinHeight;
            var uBg = uCard.GetComponent<Image>();
            uBg.sprite = theme.cardSprite;
            uBg.type = Image.Type.Sliced;
            uBg.pixelsPerUnitMultiplier = rowPpu;
            uBg.color = theme.ivory;
            uBg.raycastTarget = false;

            GameObject uDash = UIKitBuilder.CreateChild("DashedBorder", uCard.transform, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
            uDash.GetComponent<LayoutElement>().ignoreLayout = true;
            UIKitBuilder.StretchFull(uDash.GetComponent<RectTransform>(), 1f, 1f, 1f, 1f);
            uDash.GetComponent<UIDashedRoundedBorder>().Configure(theme.taupe, rowRadius, rowStroke, 20f, 12f);

            var uHlg = uCard.GetComponent<HorizontalLayoutGroup>();
            uHlg.padding = new RectOffset(28, 28, 18, 18);
            uHlg.childAlignment = TextAnchor.MiddleLeft;
            uHlg.childControlWidth = true; uHlg.childControlHeight = true;
            uHlg.childForceExpandWidth = true; uHlg.childForceExpandHeight = false;
            TMP_Text uLabel = UIKitBuilder.CreateLabel("Label", uCard.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "Undiscovered Part", false, scale, theme);

            dCard.SetActive(false);

            rows[i] = new PartsSheetView.PartRowRefs
            {
                partId = partId,
                discoveredCard = dCard,
                accordion = acc,
                titleLabel = pTitle,
                bodyLabel = pBody,
                undiscoveredCard = uCard,
                undiscoveredLabel = uLabel
            };
        }

        card.SetActive(false);
        view.Wire(coord, dismiss, null, card, cRect, cGroup, hdrTitle, rows);
        view.SetPointerTriangle(pointer.GetComponent<RectTransform>());
        return host;
    }

    private static GameObject BuildConditionsSheet(
        Transform safe, PlantARHudCoordinator coord, OutsideTapDismissController dismiss,
        UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_ConditionsSheet", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ConditionsSheetView>();

        // Right-anchored card ONLY — NO full-screen backdrop button (outside clicks auto-commit & pass through).
        GameObject card = UIKitBuilder.CreateStickerCard("ConditionsModalCard", host.transform, theme, theme.ivory, theme.chestnut, theme.chestnut, out RectTransform face, out _, 14f);
        var cGroup = card.AddComponent<CanvasGroup>();
        var cRect = card.GetComponent<RectTransform>();
        cRect.anchorMin = cRect.anchorMax = new Vector2(1f, 0.52f);
        cRect.pivot = new Vector2(1f, 0.5f);
        cRect.anchoredPosition = new Vector2(-220f, 0f);
        cRect.sizeDelta = new Vector2(860f, 0f);
        card.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject pointer = UIKitBuilder.CreateRightPointerTriangle("ConditionsTriangleConnector", card.transform, theme, theme.ivory, theme.chestnut,
    new Vector2(1f, 0f), new Vector2(0f, 92f), 40f);

        var cVlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        cVlg.padding = new RectOffset(48, 48, 42, 46);
        cVlg.spacing = 28f;
        cVlg.childControlWidth = true; cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true; cVlg.childForceExpandHeight = false;

        VerticalLayoutGroup hdrCol = UIKitBuilder.CreateVCol("Header", face, 8f);
        TMP_Text title = UIKitBuilder.CreateLabel("Title", hdrCol.transform, theme.fontDisplay, theme.headingSize, theme.chestnut, TextAlignmentOptions.Left, "Conditions", false, scale, theme);
        TMP_Text notice = UIKitBuilder.CreateLabel("Notice", hdrCol.transform, theme.fontRegular, theme.microSize, theme.umber, TextAlignmentOptions.Left, "Changing conditions resets the timeline to Day 0", true, scale, theme);

        // Water Notched Slider (0..2)
        VerticalLayoutGroup wCol = UIKitBuilder.CreateVCol("WaterBlock", face, 12f);
        TMP_Text waterLabel = UIKitBuilder.CreateLabel("WaterLabel", wCol.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Water: Adequate", false, scale, theme);
        UIDiscreteNotchSlider waterSlider = CreateNotchedSlider("WaterSlider", wCol.transform, theme, 3, theme.slateBlue,
            new[] { theme.iconWaterOff, theme.iconWaterDrop, theme.iconWaterExcess },
            new Color[] { theme.umber, theme.slateBlue, theme.slateBlueDark });

        // Light Notched Slider (0..1)
        VerticalLayoutGroup lCol = UIKitBuilder.CreateVCol("LightBlock", face, 12f);
        TMP_Text lightLabel = UIKitBuilder.CreateLabel("LightLabel", lCol.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Light: Adequate", false, scale, theme);
        UIDiscreteNotchSlider lightSlider = CreateNotchedSlider("LightSlider", lCol.transform, theme, 2, theme.honeyGold,
            new[] { theme.iconMoon, theme.iconSun },
            new Color[] { theme.umber, theme.honeyGold });

        // Equal-width Cancel + Done actions
        HorizontalLayoutGroup btnRow = UIKitBuilder.CreateHRow("ActionsRow", face, 24f, TextAnchor.MiddleCenter, expandW: true);
        UIButtonVisual cancelBtn = UIKitBuilder.CreateStickerButton("CancelBtn", btnRow.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "Cancel", null, 96f, 114f, theme.taupe);
        UIButtonVisual doneBtn = UIKitBuilder.CreateStickerButton("DoneBtn", btnRow.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "Done", null, 96f, 114f, theme.chestnut);

        card.SetActive(false);
        view.Wire(coord, dismiss, null, card, cRect, cGroup, title, notice, waterLabel, waterSlider, lightLabel, lightSlider, cancelBtn, doneBtn);
        view.SetPointerTriangle(pointer.GetComponent<RectTransform>());
        return host;
    }

    private static UIDiscreteNotchSlider CreateNotchedSlider(
        string name, Transform parent, UITheme theme, int steps, Color fillColor,
        Sprite[] stepIcons, Color[] stepColors)
    {
        GameObject root = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(UIDiscreteNotchSlider));
        var le = root.GetComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = 104f;
        var hit = root.GetComponent<Image>();
        hit.color = Color.clear;
        hit.canvasRenderer.cullTransparentMesh = false;

        GameObject rail = UIKitBuilder.CreateChild("Rail", root.transform, typeof(Image));
        var railRect = rail.GetComponent<RectTransform>();
        railRect.anchorMin = new Vector2(0f, 0.5f);
        railRect.anchorMax = new Vector2(1f, 0.5f);
        railRect.offsetMin = new Vector2(51f, -12f);
        railRect.offsetMax = new Vector2(-51f, 12f);
        var railImg = rail.GetComponent<Image>();
        railImg.sprite = theme.barTrackSprite; // Straight horizontal bar (no tapered pill ends)
        railImg.type = Image.Type.Sliced;
        railImg.color = theme.sandstone;
        railImg.raycastTarget = false;

        GameObject fill = UIKitBuilder.CreateChild("Fill", rail.transform, typeof(Image));
        var fillRect = fill.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(fillRect);
        var fillImg = fill.GetComponent<Image>();
        fillImg.sprite = theme.barFillSprite; // Straight horizontal fill bar
        fillImg.type = Image.Type.Sliced;
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;

        for (int i = 0; i < steps; i++)
        {
            float t = steps <= 1 ? 0f : i / (float)(steps - 1);
            GameObject notch = UIKitBuilder.CreateChild($"Notch_{i}", rail.transform, typeof(Image));
            var nr = notch.GetComponent<RectTransform>();
            nr.anchorMin = nr.anchorMax = new Vector2(t, 0.5f);
            nr.sizeDelta = new Vector2(16f, 42f);
            var nImg = notch.GetComponent<Image>();
            nImg.sprite = theme.cardSprite;       // Crisp rounded-rectangle notch (instead of oval pillSprite)
            nImg.type = Image.Type.Sliced;
            nImg.pixelsPerUnitMultiplier = 6f;
            nImg.color = theme.taupe;
            nImg.raycastTarget = false;
        }

        GameObject thumb = UIKitBuilder.CreateChild("Thumb", rail.transform, typeof(Image));
        var tRect = thumb.GetComponent<RectTransform>();
        tRect.anchorMin = tRect.anchorMax = new Vector2(0.5f, 0.5f);
        tRect.sizeDelta = new Vector2(102f, 102f);
        var tBg = thumb.GetComponent<Image>();
        tBg.sprite = theme.cardSprite; tBg.type = Image.Type.Sliced; tBg.color = theme.ivory; tBg.raycastTarget = false;

        GameObject tBorder = UIKitBuilder.CreateChild("Border", thumb.transform, typeof(Image));
        UIKitBuilder.StretchFull(tBorder.GetComponent<RectTransform>());
        var tbImg = tBorder.GetComponent<Image>();
        tbImg.sprite = theme.cardOutlineSprite; tbImg.type = Image.Type.Sliced; tbImg.color = theme.espresso; tbImg.raycastTarget = false;

        Image icon = UIKitBuilder.CreateIconGlyph("Icon", thumb.transform, stepIcons[Mathf.Min(1, stepIcons.Length - 1)], stepColors[Mathf.Min(1, stepColors.Length - 1)], 52f);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        var slider = root.GetComponent<UIDiscreteNotchSlider>();
        slider.Wire(railRect, fillRect, fillImg, tRect, icon, steps);
        slider.ConfigureVisuals(fillColor, stepIcons, stepColors);
        return slider;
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
        GameObject partsPrefab, GameObject condPrefab, GameObject tabPrefab,
        GameObject helpPrefab, GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio,
        OutsideTapDismissController dismiss, PlantARViewportController viewport)
    {
        GameObject scan = (GameObject)PrefabUtility.InstantiatePrefab(scanPrefab, safe);
        GameObject hotspot = (GameObject)PrefabUtility.InstantiatePrefab(hotspotPrefab, safe);
        GameObject active = (GameObject)PrefabUtility.InstantiatePrefab(activePrefab, safe);
        GameObject parts = (GameObject)PrefabUtility.InstantiatePrefab(partsPrefab, safe);
        GameObject cond = (GameObject)PrefabUtility.InstantiatePrefab(condPrefab, safe);
        GameObject tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, safe);
        GameObject help = (GameObject)PrefabUtility.InstantiatePrefab(helpPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        var partsFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/PartsFab") as RectTransform;
        var condFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/ConditionsFab") as RectTransform;

        BindField(scan.GetComponent<ScanOverlayView>(), "coordinator", coord);
        BindField(tab.GetComponent<BottomTabBarView>(), "coordinator", coord);
        BindField(help.GetComponent<HelpScreenView>(), "coordinator", coord);
        BindField(toast.GetComponent<ToastOverlayView>(), "coordinator", coord);

        var hotspotView = hotspot.GetComponent<HotspotLayerView>();
        hotspotView.BindRuntimeServices(coord, viewport, dismiss);

        var activeView = active.GetComponent<ActiveARHudView>();
        activeView.BindRuntimeCoordinator(coord);

        var zoomView = active.GetComponent<ZoomSliderDrawerView>();
        zoomView.BindRuntimeServices(coord, dismiss);

        var partsView = parts.GetComponent<PartsSheetView>();
        partsView.BindRuntimeServices(coord, dismiss, partsFabRect);

        var condView = cond.GetComponent<ConditionsSheetView>();
        condView.BindRuntimeServices(coord, dismiss, condFabRect);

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

    private static void VerifyPhase3Instance(UITheme theme)
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject beanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BeanAnchorPath)
            ?? throw new InvalidOperationException($"Missing {BeanAnchorPath}");

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
        GameObject mockBean = (GameObject)PrefabUtility.InstantiatePrefab(beanPrefab);

        try
        {
            var canvas = instance.GetComponent<Canvas>();
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var progress = instance.GetComponent<PlayerProgressStore>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var scan = instance.GetComponentInChildren<ScanOverlayView>(true);
            var hotspot = instance.GetComponentInChildren<HotspotLayerView>(true);
            var active = instance.GetComponentInChildren<ActiveARHudView>(true);
            var zoom = instance.GetComponentInChildren<ZoomSliderDrawerView>(true);
            var parts = instance.GetComponentInChildren<PartsSheetView>(true);
            var cond = instance.GetComponentInChildren<ConditionsSheetView>(true);
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

            var mockPlant = mockBean.GetComponent<PlantGrowthController>()
                ?? throw new InvalidOperationException("BeanAnchor.prefab missing PlantGrowthController.");
            var timeline = mockBean.GetComponentInChildren<GrowthTimeline>(true)
                ?? throw new InvalidOperationException("BeanAnchor.prefab missing GrowthTimeline.");

            Invoke(timeline, "Awake");
            Invoke(mockPlant, "Start");
            mockPlant.SetTrackingAvailable(true);
            mockPlant.SetObservationProgress(0.42f); // Day 2

            Invoke(progress, "Awake");
            Invoke(coord, "Awake");
            Invoke(hotspot, "Awake");
            Invoke(active, "Awake");
            Invoke(zoom, "Awake");
            Invoke(parts, "Awake");
            Invoke(cond, "Awake");
            Invoke(toast, "Awake");

            Invoke(coord, "OnEnable");
            Invoke(scan, "OnEnable");
            Invoke(hotspot, "OnEnable");
            Invoke(active, "OnEnable");
            Invoke(zoom, "OnEnable");
            Invoke(parts, "OnEnable");
            Invoke(cond, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(toast, "OnEnable");

            progress.ResetPillar(ProgressPillar.All, results);

            // Simulate marker locked onto mockBean
            typeof(PlantARHudCoordinator)
                .GetMethod("OnGrowthSelectionChanged", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(coord, new object[] { mockPlant, true });

            var scanVisual = scan.transform.Find("VisualRoot")?.gameObject;
            var activeVisual = active.transform.Find("VisualRoot")?.gameObject
                ?? throw new InvalidOperationException("ActiveARHud missing VisualRoot.");
            var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject
                ?? throw new InvalidOperationException("BottomTabBar missing TabBarRoot.");

            if (scanVisual != null && scanVisual.activeSelf)
                throw new InvalidOperationException("[Phase3] ScanOverlay must hide once Active AR plant is selected.");
            if (!activeVisual.activeSelf || !tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase3] ActiveARHud and BottomTabBar must be visible on Active AR.");

            var helpBtn = activeVisual.transform.Find("HelpBtn")?.GetComponent<Button>();
            var partsFab = activeVisual.transform.Find("FabColumnAnchor/PartsFab")?.GetComponent<Button>();
            var zoomFab = activeVisual.transform.Find("FabColumnAnchor/ZoomFab")?.GetComponent<Button>();
            var condFab = activeVisual.transform.Find("FabColumnAnchor/ConditionsFab")?.GetComponent<Button>();

            var pbFace = (RectTransform)activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard/Face");
            var pbRow = (RectTransform)pbFace.Find("PlaybackBlock/PlaybackRow");
            var savePrompt = (RectTransform)pbFace.Find("SaveReadyPrompt");
            var saveBar = (RectTransform)pbFace.Find("SaveBar");

            var playBtn = pbRow.Find("PlayPauseBtn")?.GetComponent<Button>();
            var speedBtn = pbRow.Find("SpeedBtn")?.GetComponent<Button>();
            var replayBtn = saveBar.Find("ReplayBtn")?.GetComponent<Button>();
            var galleryBtn = saveBar.Find("CenterActions/GalleryBtn")?.GetComponent<Button>();
            var saveShutterBtn = saveBar.Find("CenterActions/SaveShutterBtn")?.GetComponent<Button>();
            var toggleHotspotsBtn = saveBar.Find("CenterActions/ToggleHotspotsBtn")?.GetComponent<Button>();

            var narAcc = activeVisual.transform.Find("BottomDockAboveTabBar/NarrationAccordionCard")?.GetComponent<UIAccordionItem>();
            if (narAcc == null || !narAcc.IsExpanded)
                throw new InvalidOperationException("[Phase3] NarrationAccordionCard must start expanded by default.");

            // Check 1: Active AR Default + Containment (SaveBar STRICTLY inside PlaybackAndSaveCard/Face) + Raycast
            UIValidationHarness.AssertChildrenInsideContainer(pbFace, pbRow, saveBar);
            UIValidationHarness.AssertChildrenInsideContainer(pbFace,
                (RectTransform)replayBtn.transform,
                (RectTransform)galleryBtn.transform,
                (RectTransform)saveShutterBtn.transform,
                (RectTransform)toggleHotspotsBtn.transform);
            UIValidationHarness.AssertButtonsRaycastable(canvas,
                helpBtn, partsFab, zoomFab, condFab,
                playBtn, speedBtn, replayBtn, galleryBtn, saveShutterBtn, toggleHotspotsBtn);

            galleryBtn.onClick.Invoke();
            if (!toast.IsShowing || toast.CurrentMessage != coord.Text.toasts.saveOneFirst)
                throw new InvalidOperationException($"[Phase3] SoftLocked Gallery tap expected '{coord.Text.toasts.saveOneFirst}', got '{toast.CurrentMessage}'.");
            toast.HideImmediate();

            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_active_default.png", theme.darkRoast);

            // Check 2: Collapsed Narration
            narAcc.SetExpanded(false, playAudio: false, animate: false);
            var narTitle = activeVisual.transform.Find("BottomDockAboveTabBar/NarrationAccordionCard/Face/Header/Title")?.GetComponent<TMP_Text>();
            if (narTitle == null || narTitle.text != "Day 2")
                throw new InvalidOperationException($"[Phase3] Collapsed narration title expected 'Day 2', got '{narTitle?.text}'.");
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_active_collapsed.png", theme.darkRoast);
            narAcc.SetExpanded(true, playAudio: false, animate: false);

            // Check 3: Day 5 Save-Ready
            mockPlant.SetObservationProgress(1f);
            BroadcastNow(coord);
            if (!savePrompt.gameObject.activeSelf)
                throw new InvalidOperationException("[Phase3] SaveReadyPrompt must appear at Day 5 unsaved.");
            UIValidationHarness.AssertChildrenInsideContainer(pbFace, savePrompt, saveBar);
            var saveVisual = saveShutterBtn.GetComponent<UIButtonVisual>();
            if (saveVisual.CurrentState != UIButtonVisual.InteractionState.Enabled)
                throw new InvalidOperationException("[Phase3] SaveShutterBtn must be Enabled at Day 5 unsaved.");
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_active_saveready.png", theme.darkRoast);

            // Check 4: TrackingLost Non-Blocking (HelpBtn + BottomTabBar MUST stay raycastable!)
            coord.SetSystemState(SystemSubState.TrackingLost);
            var lostBanner = activeVisual.transform.Find("TrackingLostReticleBanner");
            if (lostBanner == null || !lostBanner.gameObject.activeSelf)
                throw new InvalidOperationException("[Phase3] TrackingLostReticleBanner must be visible during TrackingLost.");
            foreach (Graphic g in lostBanner.GetComponentsInChildren<Graphic>(true))
            {
                if (g.raycastTarget)
                    throw new InvalidOperationException($"[Phase3] TrackingLost graphic '{g.name}' must have raycastTarget = false.");
            }
            var pbGroup = activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard")?.GetComponent<CanvasGroup>();
            if (pbGroup == null || Mathf.Abs(pbGroup.alpha - 0.40f) > 0.02f)
                throw new InvalidOperationException($"[Phase3] PlaybackAndSaveCard alpha expected 0.40 during TrackingLost, got {pbGroup?.alpha}.");

            var tabAr = tabBarRoot.transform.Find("TabAR")?.GetComponent<Button>();
            var tabProg = tabBarRoot.transform.Find("TabProgress")?.GetComponent<Button>();
            UIValidationHarness.AssertButtonsRaycastable(canvas, helpBtn, tabAr, tabProg);
            string p4 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_active_trackinglost.png", theme.darkRoast);
            coord.SetSystemState(SystemSubState.None);

            // Check 5: Parts Popover (2/5 discovered + sibling HUD pass-through!)
            coord.ExplorePart("SeedCoat");
            coord.ExplorePart("Root");
            toast.HideImmediate();
            coord.OpenSheet(HudSheet.Parts);
            UIValidationHarness.AssertButtonsRaycastable(canvas, helpBtn, playBtn, toggleHotspotsBtn);
            var partsTitle = parts.transform.Find("PartsModalCard/Face/Title")?.GetComponent<TMP_Text>();
            if (partsTitle == null || partsTitle.text != "Parts (2/5)")
                throw new InvalidOperationException($"[Phase3] Parts title expected 'Parts (2/5)', got '{partsTitle?.text}'.");
            parts.SetPartExpandedForPreview("SeedCoat", true);
            string p5 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_parts_popover.png", theme.darkRoast);
            parts.SetPartExpandedForPreview("SeedCoat", false);
            string p55 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_parts_popover_summarized.png", theme.darkRoast);
            coord.CloseSheet();

            // Check 6: Zoom Stationary-Thumb Drawer (1.8x)
            zoom.SetZoomImmediate(1.8f);
            zoom.OpenDrawer(animate: false);
            if (!zoom.IsOpen || zoom.ReadoutLabel.text != "1.8×")
                throw new InvalidOperationException($"[Phase3] Zoom readout expected '1.8×', got '{zoom.ReadoutLabel?.text}'.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, helpBtn, playBtn);
            string p6 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_zoom_drawer.png", theme.darkRoast);
            zoom.CloseDrawer(animate: false);

            // Check 7: Conditions Popover (draft sliders don't touch playback until Done; Cancel discards)
            float preOpenProgress = mockPlant.ObservationProgress;
            coord.OpenSheet(HudSheet.Conditions);
            cond.SetSlidersForTest(2, 0); // ExcessWater, NoLight (draft only)
            if (mockPlant.Condition != WaterCondition.AdequateWater || mockPlant.Light != LightCondition.AdequateLight)
                throw new InvalidOperationException("[Phase3] Conditions sliders must not mutate PlantGrowthController before Done.");
            if (Mathf.Abs(mockPlant.ObservationProgress - preOpenProgress) > 0.01f)
                throw new InvalidOperationException("[Phase3] Conditions sliders must not reset playback bar before Done.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, cond.CancelButton, cond.DoneButton, toggleHotspotsBtn);
            string p7 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_conditions_popover.png", theme.darkRoast);
            cond.CancelButton.onClick.Invoke();
            if (mockPlant.Condition != WaterCondition.AdequateWater || mockPlant.Light != LightCondition.AdequateLight ||
                Mathf.Abs(mockPlant.ObservationProgress - preOpenProgress) > 0.01f)
                throw new InvalidOperationException("[Phase3] Conditions Cancel must leave conditions and playback untouched.");

            // Verify Done commits pending values & resets timeline to Day 0, then restore Adequate for Check 8.
            coord.OpenSheet(HudSheet.Conditions);
            cond.SetSlidersForTest(2, 0);
            cond.DoneButton.onClick.Invoke();
            if (mockPlant.Condition != WaterCondition.ExcessWater || mockPlant.Light != LightCondition.NoLight)
                throw new InvalidOperationException("[Phase3] Conditions Done must commit pending Water & Light to PlantGrowthController.");
            if (mockPlant.ObservationProgress > 0.01f)
                throw new InvalidOperationException("[Phase3] Conditions Done with changed values must reset playback bar to Day 0.");
            coord.SetWaterCondition(WaterCondition.AdequateWater);
            coord.SetLightCondition(LightCondition.AdequateLight);

            // Check 8: Hotspot Callout + Delayed 5/5 Celebration
            mockPlant.SetObservationProgress(1f);
            BroadcastNow(coord);
            coord.ExplorePart("LateralRoots");
            coord.ExplorePart("Hypocotyl");
            toast.HideImmediate();

            CelebrationRequest firedCelebration = null;
            Action<CelebrationRequest> handler = req => firedCelebration = req;
            coord.CelebrationRequested += handler;
            try
            {
                hotspot.SelectPinForPreview("Cotyledons");
                toast.HideImmediate();
                if (firedCelebration != null)
                    throw new InvalidOperationException("[Phase3] 5/5 Celebration must wait until the last Hotspot callout closes.");
                if (hotspot.CalloutCard == null || !hotspot.CalloutCard.activeSelf)
                    throw new InvalidOperationException("[Phase3] PinCalloutCard did not open for Cotyledons.");
                UIValidationHarness.AssertButtonsRaycastable(canvas, hotspot.CalloutCloseButton);
                string p8 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_hotspot_callout.png", theme.darkRoast);

                hotspot.CalloutCloseButton.onClick.Invoke();
                if (firedCelebration == null || firedCelebration.Title != coord.Text.celebrations.allPartsTitle)
                    throw new InvalidOperationException("[Phase3] Closing 5th pin callout must fire All 5 Parts Celebration.");

                Debug.Log($"[Phase3 Gate] PASS — 8 Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}\n  - {p4}\n  - {p5}\n  - {p6}\n  - {p7}\n  - {p8}");
                EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p1));
            }
            finally
            {
                coord.CelebrationRequested -= handler;
            }
        }
        finally
        {
            Object.DestroyImmediate(mockBean);
            Object.DestroyImmediate(instance);
        }
    }

    private static void BroadcastNow(PlantARHudCoordinator coord)
    {
        typeof(PlantARHudCoordinator)
            .GetMethod("BroadcastIfChanged", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.Invoke(coord, new object[] { true });
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }
}