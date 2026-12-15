using System;
using System.Collections.Generic;
using System.Linq;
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

/// <summary>Phase 2 editor tool that builds PlantARHudCanvas.prefab, wires it into AR_BeanTracking, and verifies layout/refs.</summary>
public static class BuildPhase2Hud
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string PrefabsFolder = "Assets/Prefabs/UI/PlantGrowth";
    private const string HudPrefabPath = PrefabsFolder + "/PlantARHudCanvas.prefab";
    private const string MarkerTexturePath = "Assets/Markers/mungbean_target.jpg";

    [MenuItem("PlantGrowth/UI/Phase 2 - Build AR HUD")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before building the Phase 2 HUD.");

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing UITheme at {ThemePath}. Run Phase 1 first.");
        if (!theme.HasAllRequiredAssets(out string missing))
            throw new InvalidOperationException($"UITheme missing asset: {missing}");

        Texture2D markerTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerTexturePath)
            ?? throw new InvalidOperationException($"Missing marker texture at {MarkerTexturePath}");

        GameObject canvasObj = BuildHudCanvasGameObject(theme, markerTexture);
        try
        {
            PrefabUtility.SaveAsPrefabAsset(canvasObj, HudPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(canvasObj);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        WireIntoScene();
        VerifyPhase2();
        Debug.Log("[BuildPhase2Hud] Phase 2 AR HUD prefab and AR_BeanTracking scene integration complete.");
    }

    [MenuItem("PlantGrowth/UI/Phase 2 - Verify Phase 2 HUD")]
    public static void VerifyPhase2()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run VerifyPhase2 in Edit Mode.");

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();

        GameObject legacyCanvas = roots.FirstOrDefault(r => r.name == "GrowthUICanvas");
        if (legacyCanvas != null && legacyCanvas.activeSelf)
            throw new InvalidOperationException("Legacy GrowthUICanvas must be inactive.");

        GameObject hudRoot = roots.FirstOrDefault(r => r.GetComponent<PlantARHudCoordinator>() != null)
            ?? throw new InvalidOperationException("PlantARHudCanvas with PlantARHudCoordinator not found in AR_BeanTracking.");
        if (!hudRoot.activeSelf)
            throw new InvalidOperationException("PlantARHudCanvas must be active.");

        EventSystem[] eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude);
        if (eventSystems.Length != 1 || eventSystems[0].GetComponent<InputSystemUIInputModule>() == null)
            throw new InvalidOperationException($"Expected exactly 1 active EventSystem with InputSystemUIInputModule, found {eventSystems.Length}.");

        Text[] legacyTexts = hudRoot.GetComponentsInChildren<Text>(true);
        if (legacyTexts.Length > 0)
            throw new InvalidOperationException($"Found {legacyTexts.Length} legacy UnityEngine.UI.Text component(s) in PlantARHudCanvas.");

        var coordinator = hudRoot.GetComponent<PlantARHudCoordinator>();
        if (coordinator.Theme == null || coordinator.Tracker == null || coordinator.ResultsManager == null)
            throw new InvalidOperationException("PlantARHudCoordinator has null Theme, Tracker, or ResultsManager.");

        AssertNoNullSerializedReferences(coordinator);

        var scan = hudRoot.GetComponentInChildren<ScanOverlayView>(true) ?? throw new InvalidOperationException("Missing ScanOverlayView.");
        var header = hudRoot.GetComponentInChildren<ARHudHeaderView>(true) ?? throw new InvalidOperationException("Missing ARHudHeaderView.");
        var dock = hudRoot.GetComponentInChildren<PlaybackDockView>(true) ?? throw new InvalidOperationException("Missing PlaybackDockView.");
        var conditions = hudRoot.GetComponentInChildren<ConditionSheetView>(true) ?? throw new InvalidOperationException("Missing ConditionSheetView.");
        var help = hudRoot.GetComponentInChildren<HelpSheetView>(true) ?? throw new InvalidOperationException("Missing HelpSheetView.");

        AssertNoNullSerializedReferences(scan);
        AssertNoNullSerializedReferences(header);
        AssertNoNullSerializedReferences(dock);
        AssertNoNullSerializedReferences(conditions);
        AssertNoNullSerializedReferences(help);

        var placeholderModal = hudRoot.GetComponentInChildren<Phase4ModalPlaceholderView>(true);
        if (placeholderModal != null)
        {
            AssertNoNullSerializedReferences(placeholderModal);
        }
        else
        {
            var compareModal = hudRoot.GetComponentInChildren<ComparisonModalView>(true)
                ?? throw new InvalidOperationException("Missing ComparisonModalView (and no Phase4ModalPlaceholderView).");
            var quizModal = hudRoot.GetComponentInChildren<QuizModalView>(true)
                ?? throw new InvalidOperationException("Missing QuizModalView (and no Phase4ModalPlaceholderView).");
            AssertNoNullSerializedReferences(compareModal);
            AssertNoNullSerializedReferences(quizModal);
        }

        UITheme theme = coordinator.Theme;
        foreach (UIButtonVisual visual in hudRoot.GetComponentsInChildren<UIButtonVisual>(true))
        {
            var rect = visual.GetComponent<RectTransform>();
            var layout = visual.GetComponent<LayoutElement>();
            float w = Mathf.Max(rect != null ? rect.sizeDelta.x : 0f, layout != null ? Mathf.Max(layout.minWidth, layout.preferredWidth) : 0f);
            float h = Mathf.Max(rect != null ? rect.sizeDelta.y : 0f, layout != null ? Mathf.Max(layout.minHeight, layout.preferredHeight) : 0f);
            bool flexibleWidth = layout != null && layout.flexibleWidth > 0f;
            if ((!flexibleWidth && w < theme.minTouchTarget) || h < theme.minTouchTarget)
                throw new InvalidOperationException($"Button '{visual.name}' touch target ({w}x{h}) is below {theme.minTouchTarget}.");
        }

        // Measure combined top + bottom chrome in 1080x1920 reference resolution.
        Transform safe = hudRoot.transform.Find("SafeArea");
        var topContent = safe.Find("ActiveHudTop/Content") as RectTransform;
        var dockContent = safe.Find("PlaybackDock/Content") as RectTransform;
        var lostBanner = topContent.Find("TrackingLostBanner")?.gameObject;

        bool prevTop = topContent.gameObject.activeSelf;
        bool prevDock = dockContent.gameObject.activeSelf;
        bool prevLost = lostBanner != null && lostBanner.activeSelf;

        try
        {
            topContent.gameObject.SetActive(true);
            dockContent.gameObject.SetActive(true);
            if (lostBanner != null)
                lostBanner.SetActive(false);

            var hudRect = (RectTransform)hudRoot.transform;
            hudRect.sizeDelta = new Vector2(1080f, 1920f);
            LayoutRebuilder.ForceRebuildLayoutImmediate(hudRect);
            LayoutRebuilder.ForceRebuildLayoutImmediate(topContent);
            LayoutRebuilder.ForceRebuildLayoutImmediate(dockContent);

            float topHeight = LayoutUtility.GetPreferredHeight(topContent);
            float dockHeight = LayoutUtility.GetPreferredHeight(dockContent);
            float combinedChrome = topHeight + 20f + dockHeight + 24f;
            float clearPct = (1f - combinedChrome / 1920f) * 100f;

            if (combinedChrome > 672f)
                throw new InvalidOperationException($"HUD chrome height ({combinedChrome:0.0}px) exceeds 35% of 1920px (top={topHeight:0.0}, dock={dockHeight:0.0}).");

            Debug.Log($"[VerifyPhase2] PASS: 6 views wired, 0 null serialized refs, 0 legacy Texts, chrome={combinedChrome:0.0}px ({clearPct:0.0}% clear viewport).");
        }
        finally
        {
            topContent.gameObject.SetActive(prevTop);
            dockContent.gameObject.SetActive(prevDock);
            if (lostBanner != null)
                lostBanner.SetActive(prevLost);
        }
    }

    private static void WireIntoScene()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        if (scene.isDirty)
            throw new InvalidOperationException("AR_BeanTracking had unsaved changes before Phase 2 integration.");

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing UITheme at {ThemePath}.");

        GameObject[] roots = scene.GetRootGameObjects();
        BeanImageTracker tracker = roots
            .SelectMany(r => r.GetComponentsInChildren<BeanImageTracker>(true))
            .Single();

        foreach (GameObject oldHud in roots.Where(r => r.GetComponent<PlantARHudCoordinator>() != null).ToArray())
            Object.DestroyImmediate(oldHud);

        GameObject legacyCanvas = roots.FirstOrDefault(r => r.name == "GrowthUICanvas");
        if (legacyCanvas != null)
            legacyCanvas.SetActive(false);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath)
            ?? throw new InvalidOperationException($"Missing prefab at {HudPrefabPath}");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "PlantARHudCanvas";

        var coordinator = instance.GetComponent<PlantARHudCoordinator>();
        var resultsManager = instance.GetComponent<ExperimentResultManager>();
        var serialized = new SerializedObject(coordinator);
        serialized.FindProperty("theme").objectReferenceValue = theme;
        serialized.FindProperty("tracker").objectReferenceValue = tracker;
        serialized.FindProperty("resultsManager").objectReferenceValue = resultsManager;
        serialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(instance);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Failed to save AR_BeanTracking.unity.");
    }

    private static GameObject BuildHudCanvasGameObject(UITheme theme, Texture2D markerTexture)
    {
        var canvasObj = new GameObject(
            "PlantARHudCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(ExperimentResultManager),
            typeof(PlantARHudCoordinator));

        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var coordinator = canvasObj.GetComponent<PlantARHudCoordinator>();
        var resultsManager = canvasObj.GetComponent<ExperimentResultManager>();
        coordinator.Wire(theme, null, resultsManager);

        GameObject safeObj = CreateChild("SafeArea", canvasObj.transform, typeof(RectTransform), typeof(SafeArea));
        StretchFull(safeObj.GetComponent<RectTransform>());
        var safeArea = safeObj.GetComponent<SafeArea>();
        safeArea.ReferenceOrientation = ScreenOrientation.Portrait;
        safeArea.Edges = SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Right |
                         SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left;

        BuildScanOverlay(safeObj.transform, coordinator, theme, markerTexture);
        BuildActiveHudTop(safeObj.transform, coordinator, theme);
        BuildPlaybackDock(safeObj.transform, coordinator, theme);
        BuildConditionSheet(safeObj.transform, coordinator, theme);
        BuildHelpSheet(safeObj.transform, coordinator, theme, markerTexture);
        BuildModalHost(safeObj.transform, coordinator, theme);

        return canvasObj;
    }

    // ------------------------------------------------------------------
    // 1. ScanOverlay
    // ------------------------------------------------------------------

    private static void BuildScanOverlay(Transform safe, PlantARHudCoordinator coordinator, UITheme theme, Texture2D markerTexture)
    {
        GameObject host = CreateHost("ScanOverlay", safe, typeof(ScanOverlayView));
        GameObject content = CreateChild("Content", host.transform, typeof(RectTransform));
        StretchFull(content.GetComponent<RectTransform>());

        // Top Bar
        GameObject topCard = InstantiatePrefab("UI_GlassCard", content.transform, "ScanHeader");
        var topRect = topCard.GetComponent<RectTransform>();
        topRect.anchorMin = new Vector2(0f, 1f);
        topRect.anchorMax = new Vector2(1f, 1f);
        topRect.pivot = new Vector2(0.5f, 1f);
        topRect.offsetMin = new Vector2(24f, -156f);
        topRect.offsetMax = new Vector2(-24f, -20f);

        Object.DestroyImmediate(topCard.GetComponent<VerticalLayoutGroup>());
        var hlg = topCard.AddComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(20, 20, 18, 18);
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject badge = CreateChild("LeafBadge", topCard.transform, typeof(Image), typeof(LayoutElement));
        var badgeLe = badge.GetComponent<LayoutElement>();
        badgeLe.minWidth = 72f;
        badgeLe.minHeight = 72f;
        badgeLe.preferredWidth = 72f;
        badgeLe.preferredHeight = 72f;
        var badgeImg = badge.GetComponent<Image>();
        badgeImg.sprite = theme.cardSprite;
        badgeImg.type = Image.Type.Sliced;
        badgeImg.color = theme.emeraldTint;
        badgeImg.raycastTarget = false;

        GameObject leafIcon = CreateChild("Icon", badge.transform, typeof(Image));
        var leafRect = leafIcon.GetComponent<RectTransform>();
        leafRect.anchorMin = new Vector2(0.5f, 0.5f);
        leafRect.anchorMax = new Vector2(0.5f, 0.5f);
        leafRect.sizeDelta = new Vector2(40f, 40f);
        var leafImg = leafIcon.GetComponent<Image>();
        leafImg.sprite = theme.iconLeaf;
        leafImg.color = theme.emeraldDark;
        leafImg.preserveAspect = true;
        leafImg.raycastTarget = false;

        GameObject titleCol = CreateChild("TitleColumn", topCard.transform, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        titleCol.GetComponent<LayoutElement>().flexibleWidth = 1f;
        var titleColLayout = titleCol.GetComponent<VerticalLayoutGroup>();
        titleColLayout.spacing = 2f;
        titleColLayout.childControlWidth = true;
        titleColLayout.childControlHeight = true;
        titleColLayout.childForceExpandWidth = true;
        titleColLayout.childForceExpandHeight = false;

        CreateTmpText("Title", titleCol.transform, "Plant Growth AR", theme.fontBold, 32f, theme.hudInk, TextAlignmentOptions.Left);
        CreateTmpText("Subtitle", titleCol.transform, "Mung Bean Lab", theme.fontRegular, 22f, theme.hudMuted, TextAlignmentOptions.Left);

        UIButtonVisual compareBtn = CreateIconBtn(topCard.transform, "CompareButton", theme.iconCompare, theme);
        UIButtonVisual quizBtn = CreateIconBtn(topCard.transform, "QuizButton", theme.iconQuiz, theme);
        UIButtonVisual helpBtn = CreateIconBtn(topCard.transform, "HelpButton", theme.iconHelp, theme);

        // Center Reticle
        GameObject reticle = CreateChild("ScanReticle", content.transform, typeof(RectTransform));
        var reticleRect = reticle.GetComponent<RectTransform>();
        reticleRect.anchorMin = new Vector2(0.5f, 0.5f);
        reticleRect.anchorMax = new Vector2(0.5f, 0.5f);
        reticleRect.sizeDelta = new Vector2(380f, 380f);
        reticleRect.anchoredPosition = new Vector2(0f, 20f);
        BuildReticleCorners(reticleRect, theme);

        // Bottom Scan Guide Card
        GameObject guideCard = InstantiatePrefab("UI_GlassCard", content.transform, "ScanGuideCard");
        var guideRect = guideCard.GetComponent<RectTransform>();
        guideRect.anchorMin = new Vector2(0f, 0f);
        guideRect.anchorMax = new Vector2(1f, 0f);
        guideRect.pivot = new Vector2(0.5f, 0f);
        guideRect.offsetMin = new Vector2(24f, 24f);
        guideRect.offsetMax = new Vector2(-24f, 204f);

        Object.DestroyImmediate(guideCard.GetComponent<VerticalLayoutGroup>());
        var guideHlg = guideCard.AddComponent<HorizontalLayoutGroup>();
        guideHlg.padding = new RectOffset(22, 24, 22, 22);
        guideHlg.spacing = 20f;
        guideHlg.childAlignment = TextAnchor.MiddleLeft;
        guideHlg.childControlWidth = true;
        guideHlg.childControlHeight = true;
        guideHlg.childForceExpandWidth = false;
        guideHlg.childForceExpandHeight = false;

        RawImage preview = CreateRoundedMarkerPreview(guideCard.transform, theme, markerTexture, 128f);

        GameObject guideTextCol = CreateChild("GuideTextColumn", guideCard.transform, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        guideTextCol.GetComponent<LayoutElement>().flexibleWidth = 1f;
        var guideVlg = guideTextCol.GetComponent<VerticalLayoutGroup>();
        guideVlg.spacing = 8f;
        guideVlg.childControlWidth = true;
        guideVlg.childControlHeight = true;
        guideVlg.childForceExpandWidth = true;
        guideVlg.childForceExpandHeight = false;

        GameObject statusRow = CreateChild("StatusRow", guideTextCol.transform, typeof(HorizontalLayoutGroup));
        var statusHlg = statusRow.GetComponent<HorizontalLayoutGroup>();
        statusHlg.spacing = 10f;
        statusHlg.childAlignment = TextAnchor.MiddleLeft;
        statusHlg.childControlWidth = true;
        statusHlg.childControlHeight = true;
        statusHlg.childForceExpandWidth = false;
        statusHlg.childForceExpandHeight = false;

        Image pulseDot = CreateDot(statusRow.transform, "PulseDot", 16f, theme.emerald, theme);
        TMP_Text statusTitle = CreateTmpText("StatusTitle", statusRow.transform, "Ready to Scan", theme.fontBold, theme.headingSize, theme.hudInk, TextAlignmentOptions.Left);
        TMP_Text statusSubtitle = CreateTmpText("StatusSubtitle", guideTextCol.transform,
            "Point your camera at the mung bean marker card to start.", theme.fontRegular, theme.labelSize, theme.hudMuted, TextAlignmentOptions.Left, wrap: true);

        host.GetComponent<ScanOverlayView>().Wire(
            coordinator, content, reticleRect, compareBtn, quizBtn, helpBtn, preview, pulseDot, statusTitle, statusSubtitle);
    }

    // ------------------------------------------------------------------
    // 2. ActiveHudTop
    // ------------------------------------------------------------------

    private static void BuildActiveHudTop(Transform safe, PlantARHudCoordinator coordinator, UITheme theme)
    {
        GameObject host = CreateHost("ActiveHudTop", safe, typeof(ARHudHeaderView));
        GameObject content = CreateChild("Content", host.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = new Vector2(24f, -20f);
        contentRect.offsetMax = new Vector2(-24f, -20f);

        var rootVlg = content.GetComponent<VerticalLayoutGroup>();
        rootVlg.spacing = 10f;
        rootVlg.childControlWidth = true;
        rootVlg.childControlHeight = true;
        rootVlg.childForceExpandWidth = true;
        rootVlg.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Compact frosted header bar
        GameObject headerBar = InstantiatePrefab("UI_GlassCard", content.transform, "HeaderBar");
        Object.DestroyImmediate(headerBar.GetComponent<VerticalLayoutGroup>());
        var headerHlg = headerBar.AddComponent<HorizontalLayoutGroup>();
        headerHlg.padding = new RectOffset(20, 16, 14, 14);
        headerHlg.spacing = 12f;
        headerHlg.childAlignment = TextAnchor.MiddleLeft;
        headerHlg.childControlWidth = true;
        headerHlg.childControlHeight = true;
        headerHlg.childForceExpandWidth = false;
        headerHlg.childForceExpandHeight = false;

        GameObject infoCol = CreateChild("StageInfo", headerBar.transform, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        infoCol.GetComponent<LayoutElement>().flexibleWidth = 1f;
        var infoVlg = infoCol.GetComponent<VerticalLayoutGroup>();
        infoVlg.spacing = 4f;
        infoVlg.childControlWidth = true;
        infoVlg.childControlHeight = true;
        infoVlg.childForceExpandWidth = true;
        infoVlg.childForceExpandHeight = false;

        GameObject titleRow = CreateChild("TitleRow", infoCol.transform, typeof(HorizontalLayoutGroup));
        var titleHlg = titleRow.GetComponent<HorizontalLayoutGroup>();
        titleHlg.spacing = 10f;
        titleHlg.childAlignment = TextAnchor.MiddleLeft;
        titleHlg.childControlWidth = true;
        titleHlg.childControlHeight = true;
        titleHlg.childForceExpandWidth = false;
        titleHlg.childForceExpandHeight = false;

        Image trackingDot = CreateDot(titleRow.transform, "TrackingDot", 16f, theme.emerald, theme);
        TMP_Text stageTitle = CreateTmpText("StageTitle", titleRow.transform, "Seed Hydration", theme.fontBold, 30f, theme.hudInk, TextAlignmentOptions.Left);
        stageTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject dayBadge = InstantiatePrefab("UI_BadgePill", titleRow.transform, "DayBadge");
        TMP_Text dayLabel = dayBadge.transform.Find("Label").GetComponent<TMP_Text>();
        dayLabel.text = "Day 0";

        TMP_Text stageSubtitle = CreateTmpText("StageSubtitle", infoCol.transform,
            "The seed absorbs water and begins to swell.", theme.fontRegular, 21f, theme.hudMuted, TextAlignmentOptions.Left, wrap: true);

        UIButtonVisual compareBtn = CreateIconBtn(headerBar.transform, "CompareButton", theme.iconCompare, theme);
        UIButtonVisual quizBtn = CreateIconBtn(headerBar.transform, "QuizButton", theme.iconQuiz, theme);
        UIButtonVisual helpBtn = CreateIconBtn(headerBar.transform, "HelpButton", theme.iconHelp, theme);

        // Slim Condition Summary Pill
        GameObject pillObj = CreateChild("ConditionSummaryPill", content.transform, typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        var pillLe = pillObj.GetComponent<LayoutElement>();
        pillLe.minHeight = 62f;
        pillLe.preferredHeight = 62f;

        var pillBg = pillObj.GetComponent<Image>();
        pillBg.sprite = theme.pillSprite;
        pillBg.type = Image.Type.Sliced;
        pillBg.color = theme.hudSurfaceElevated;

        var pillBtn = pillObj.GetComponent<Button>();
        ConfigureSimpleButton(pillBtn, pillBg);

        var pillHlg = pillObj.GetComponent<HorizontalLayoutGroup>();
        pillHlg.padding = new RectOffset(20, 20, 10, 10);
        pillHlg.spacing = 10f;
        pillHlg.childAlignment = TextAnchor.MiddleLeft;
        pillHlg.childControlWidth = true;
        pillHlg.childControlHeight = true;
        pillHlg.childForceExpandWidth = false;
        pillHlg.childForceExpandHeight = false;

        Image waterIcon = CreateIcon(pillObj.transform, "WaterIcon", theme.iconWaterDrop, 26f, theme.waterAccent);
        TMP_Text waterLabel = CreateTmpText("WaterLabel", pillObj.transform, "Adequate Water", theme.fontSemiBold, 22f, theme.hudInk, TextAlignmentOptions.Left);
        CreateTmpText("Sep", pillObj.transform, "·", theme.fontSemiBold, 22f, theme.hudMuted, TextAlignmentOptions.Center);
        Image lightIcon = CreateIcon(pillObj.transform, "LightIcon", theme.iconSun, 26f, theme.lightAccent);
        TMP_Text lightLabel = CreateTmpText("LightLabel", pillObj.transform, "Adequate Light", theme.fontSemiBold, 22f, theme.hudInk, TextAlignmentOptions.Left);

        GameObject spacer = CreateChild("Spacer", pillObj.transform, typeof(LayoutElement));
        spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;

        CreateTmpText("EditHint", pillObj.transform, "Edit", theme.fontSemiBold, 22f, theme.emerald, TextAlignmentOptions.Right);
        Image chevronImg = CreateIcon(pillObj.transform, "Chevron", theme.iconChevronDown, 22f, theme.hudMuted);

        // Tracking Lost Banner (shown only on tracking loss)
        GameObject lostBanner = CreateChild("TrackingLostBanner", content.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        var lostLe = lostBanner.GetComponent<LayoutElement>();
        lostLe.minHeight = 60f;
        lostLe.preferredHeight = 60f;
        var lostBg = lostBanner.GetComponent<Image>();
        lostBg.sprite = theme.cardSprite;
        lostBg.type = Image.Type.Sliced;
        lostBg.color = theme.warningTint;
        lostBg.raycastTarget = false;

        var lostHlg = lostBanner.GetComponent<HorizontalLayoutGroup>();
        lostHlg.padding = new RectOffset(18, 18, 10, 10);
        lostHlg.spacing = 10f;
        lostHlg.childAlignment = TextAnchor.MiddleLeft;
        lostHlg.childControlWidth = true;
        lostHlg.childControlHeight = true;
        lostHlg.childForceExpandWidth = false;
        lostHlg.childForceExpandHeight = false;

        CreateIcon(lostBanner.transform, "WarningIcon", theme.iconWarning, 28f, theme.lightDark);
        TMP_Text lostLabel = CreateTmpText("LostLabel", lostBanner.transform,
            "Marker lost — point back at the mung bean card to resume.", theme.fontSemiBold, 22f, theme.lightDark, TextAlignmentOptions.Left, wrap: true);
        lostLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        lostBanner.SetActive(false);
        content.SetActive(false);

        host.GetComponent<ARHudHeaderView>().Wire(
            coordinator, content, trackingDot, stageTitle, stageSubtitle, dayLabel,
            compareBtn, quizBtn, helpBtn, pillBtn, waterIcon, waterLabel, lightIcon, lightLabel,
            chevronImg.rectTransform, lostBanner, lostLabel);
    }

    // ------------------------------------------------------------------
    // 3. PlaybackDock
    // ------------------------------------------------------------------

    private static void BuildPlaybackDock(Transform safe, PlantARHudCoordinator coordinator, UITheme theme)
    {
        GameObject host = CreateHost("PlaybackDock", safe, typeof(PlaybackDockView));
        GameObject content = CreateChild("Content", host.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var contentRect = content.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 0f);
        contentRect.anchorMax = new Vector2(1f, 0f);
        contentRect.pivot = new Vector2(0.5f, 0f);
        contentRect.offsetMin = new Vector2(24f, 24f);
        contentRect.offsetMax = new Vector2(-24f, 24f);

        var rootVlg = content.GetComponent<VerticalLayoutGroup>();
        rootVlg.spacing = 10f;
        rootVlg.childControlWidth = true;
        rootVlg.childControlHeight = true;
        rootVlg.childForceExpandWidth = true;
        rootVlg.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Floating Toast Banner (ignoreLayout so it hovers above dock without eating viewport height budget)
        GameObject toastObj = CreateChild("ToastBanner", content.transform, typeof(CanvasGroup), typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        toastObj.GetComponent<LayoutElement>().ignoreLayout = true;
        var toastRect = toastObj.GetComponent<RectTransform>();
        toastRect.anchorMin = new Vector2(0.08f, 1f);
        toastRect.anchorMax = new Vector2(0.92f, 1f);
        toastRect.pivot = new Vector2(0.5f, 0f);
        toastRect.anchoredPosition = new Vector2(0f, 14f);
        toastRect.sizeDelta = new Vector2(0f, 56f);

        var toastBg = toastObj.GetComponent<Image>();
        toastBg.sprite = theme.pillSprite;
        toastBg.type = Image.Type.Sliced;
        toastBg.color = theme.emeraldDark;
        toastBg.raycastTarget = false;

        var toastHlg = toastObj.GetComponent<HorizontalLayoutGroup>();
        toastHlg.padding = new RectOffset(24, 24, 10, 10);
        toastHlg.childAlignment = TextAnchor.MiddleCenter;
        toastHlg.childControlWidth = true;
        toastHlg.childControlHeight = true;

        TMP_Text toastText = CreateTmpText("ToastLabel", toastObj.transform, "Saved", theme.fontSemiBold, 23f, Color.white, TextAlignmentOptions.Center);
        var toastGroup = toastObj.GetComponent<CanvasGroup>();
        toastGroup.alpha = 0f;
        toastObj.SetActive(false);

        // Frosted Dock Card
        GameObject dockCard = InstantiatePrefab("UI_GlassCard", content.transform, "DockCard");
        var dockVlg = dockCard.GetComponent<VerticalLayoutGroup>();
        dockVlg.padding = new RectOffset(24, 24, 16, 18);
        dockVlg.spacing = 10f;

        // Status row
        GameObject statusRow = CreateChild("StatusRow", dockCard.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        statusRow.GetComponent<LayoutElement>().preferredHeight = 32f;
        var statusHlg = statusRow.GetComponent<HorizontalLayoutGroup>();
        statusHlg.childControlWidth = true;
        statusHlg.childControlHeight = true;
        statusHlg.childForceExpandWidth = false;
        statusHlg.childForceExpandHeight = false;

        TMP_Text bioLabel = CreateTmpText("BiologyStatusLabel", statusRow.transform, "Day 0  ·  Growth 0%", theme.fontSemiBold, 24f, theme.hudInk, TextAlignmentOptions.Left);
        bioLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        TMP_Text timerLabel = CreateTmpText("TimerLabel", statusRow.transform, "0:00 / 0:30", theme.fontRegular, 22f, theme.hudMuted, TextAlignmentOptions.Right);

        // Stage-marked Timeline Scrubber
        GameObject scrubberObj = CreateChild("TimelineScrubber", dockCard.transform, typeof(Image), typeof(Slider), typeof(LayoutElement));
        var scrubberLe = scrubberObj.GetComponent<LayoutElement>();
        scrubberLe.minHeight = 72f;
        scrubberLe.preferredHeight = 72f;

        var hitImg = scrubberObj.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;

        GameObject barObj = InstantiatePrefab("UI_MaskedProgressBar", scrubberObj.transform, "ProgressBar");
        var barRect = barObj.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 0.5f);
        barRect.anchorMax = new Vector2(1f, 0.5f);
        barRect.pivot = new Vector2(0.5f, 0.5f);
        barRect.offsetMin = new Vector2(22f, 2f);
        barRect.offsetMax = new Vector2(-22f, 18f);
        var maskedBar = barObj.GetComponent<UIMaskedFillBar>();
        maskedBar.SetColors(theme.hudTrack, theme.emerald);
        maskedBar.SetProgress(0f);

        // Stage dividers at Day/Time thresholds (5s, 10s, 20s out of 30s)
        GameObject ticksRoot = CreateChild("StageTicks", scrubberObj.transform, typeof(RectTransform));
        var ticksRect = ticksRoot.GetComponent<RectTransform>();
        ticksRect.anchorMin = new Vector2(0f, 0.5f);
        ticksRect.anchorMax = new Vector2(1f, 0.5f);
        ticksRect.offsetMin = new Vector2(22f, -2f);
        ticksRect.offsetMax = new Vector2(-22f, 22f);

        float[] tickPositions = { 5f / 30f, 10f / 30f, 20f / 30f };
        for (int i = 0; i < tickPositions.Length; i++)
        {
            GameObject tick = CreateChild($"Tick{i + 1}", ticksRoot.transform, typeof(Image));
            var tr = tick.GetComponent<RectTransform>();
            tr.anchorMin = new Vector2(tickPositions[i], 0.5f);
            tr.anchorMax = new Vector2(tickPositions[i], 0.5f);
            tr.sizeDelta = new Vector2(3f, 24f);
            var ti = tick.GetComponent<Image>();
            ti.color = new Color32(255, 255, 255, 110);
            ti.raycastTarget = false;
        }

        // Micro stage labels along bottom of scrubber
        GameObject labelsRoot = CreateChild("StageLabels", scrubberObj.transform, typeof(RectTransform));
        var labelsRect = labelsRoot.GetComponent<RectTransform>();
        labelsRect.anchorMin = new Vector2(0f, 0f);
        labelsRect.anchorMax = new Vector2(1f, 0.5f);
        labelsRect.offsetMin = new Vector2(22f, 0f);
        labelsRect.offsetMax = new Vector2(-22f, -2f);

        var stageBounds = new (string name, float minX, float maxX)[]
        {
            ("Seed", 0f, 5f / 30f),
            ("Radicle", 5f / 30f, 10f / 30f),
            ("Root", 10f / 30f, 20f / 30f),
            ("Sprout", 20f / 30f, 1f)
        };
        foreach (var (sName, minX, maxX) in stageBounds)
        {
            TMP_Text sLbl = CreateTmpText($"Stage_{sName}", labelsRoot.transform, sName, theme.fontRegular, 17f, theme.hudMuted, TextAlignmentOptions.Center);
            var sr = sLbl.rectTransform;
            sr.anchorMin = new Vector2(minX, 0f);
            sr.anchorMax = new Vector2(maxX, 1f);
            sr.offsetMin = Vector2.zero;
            sr.offsetMax = Vector2.zero;
        }

        // Slider handle area (no fillRect so UIMaskedFillBar handles fill without pinching)
        GameObject handleArea = CreateChild("HandleArea", scrubberObj.transform, typeof(RectTransform));
        var haRect = handleArea.GetComponent<RectTransform>();
        haRect.anchorMin = new Vector2(0f, 0.5f);
        haRect.anchorMax = new Vector2(1f, 0.5f);
        haRect.offsetMin = new Vector2(22f, -12f);
        haRect.offsetMax = new Vector2(-22f, 32f);

        GameObject thumb = CreateChild("Thumb", handleArea.transform, typeof(Image));
        var thumbRect = thumb.GetComponent<RectTransform>();
        thumbRect.anchorMin = Vector2.zero;
        thumbRect.anchorMax = Vector2.up;
        thumbRect.offsetMin = new Vector2(-22f, 0f);
        thumbRect.offsetMax = new Vector2(22f, 0f);
        var thumbImg = thumb.GetComponent<Image>();
        thumbImg.sprite = theme.circleSprite;
        thumbImg.color = Color.white;

        GameObject thumbCore = CreateChild("Core", thumb.transform, typeof(Image));
        var coreRect = thumbCore.GetComponent<RectTransform>();
        coreRect.anchorMin = new Vector2(0.5f, 0.5f);
        coreRect.anchorMax = new Vector2(0.5f, 0.5f);
        coreRect.sizeDelta = new Vector2(20f, 20f);
        var coreImg = thumbCore.GetComponent<Image>();
        coreImg.sprite = theme.circleSprite;
        coreImg.color = theme.emerald;
        coreImg.raycastTarget = false;

        var slider = scrubberObj.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.fillRect = null;
        slider.handleRect = thumbRect;
        slider.targetGraphic = thumbImg;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };

        // Controls Row (96px touch targets)
        GameObject controlsRow = CreateChild("ControlsRow", dockCard.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        controlsRow.GetComponent<LayoutElement>().preferredHeight = theme.minTouchTarget;
        var ctrlHlg = controlsRow.GetComponent<HorizontalLayoutGroup>();
        ctrlHlg.spacing = 12f;
        ctrlHlg.childAlignment = TextAnchor.MiddleCenter;
        ctrlHlg.childControlWidth = true;
        ctrlHlg.childControlHeight = true;
        ctrlHlg.childForceExpandWidth = false;
        ctrlHlg.childForceExpandHeight = false;

        UIButtonVisual speedBtn = CreateActionPill(controlsRow.transform, "SpeedButton", "1×", null,
            theme.hudSurfaceElevated, theme.hudInk, theme.hudSurfaceElevated, theme.hudInk, theme, width: 120f);
        UIButtonVisual resetBtn = CreateIconBtn(controlsRow.transform, "ResetButton", theme.iconReset, theme);
        UIButtonVisual playBtn = CreateActionPill(controlsRow.transform, "PrimaryPlayButton", "Play", theme.iconPlay,
            theme.emerald, Color.white, theme.emeraldDark, Color.white, theme, flexible: true);
        UIButtonVisual saveBtn = CreateActionPill(controlsRow.transform, "SaveButton", "Save", theme.iconSave,
            theme.hudSurfaceElevated, theme.hudInk, theme.emeraldTint, theme.emeraldDark, theme, width: 184f);

        content.SetActive(false);

        host.GetComponent<PlaybackDockView>().Wire(
            coordinator, content, bioLabel, timerLabel, slider, maskedBar,
            speedBtn, resetBtn, playBtn, saveBtn, toastGroup, toastText);
    }

    // ------------------------------------------------------------------
    // 4. ConditionSheet
    // ------------------------------------------------------------------

    private static void BuildConditionSheet(Transform safe, PlantARHudCoordinator coordinator, UITheme theme)
    {
        GameObject host = CreateHost("ConditionSheet", safe, typeof(ConditionSheetView));
        GameObject content = CreateChild("Content", host.transform, typeof(CanvasGroup));
        StretchFull(content.GetComponent<RectTransform>());
        var canvasGroup = content.GetComponent<CanvasGroup>();

        Button backdrop = CreateBackdrop(content.transform, theme.modalBackdrop);

        GameObject sheetCard = InstantiatePrefab("UI_GlassCard", content.transform, "SheetCard");
        var cardRect = sheetCard.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0f, 0f);
        cardRect.anchorMax = new Vector2(1f, 0f);
        cardRect.pivot = new Vector2(0.5f, 0f);
        cardRect.offsetMin = new Vector2(16f, 0f);
        cardRect.offsetMax = new Vector2(-16f, 760f);
        sheetCard.GetComponent<Image>().color = theme.hudSurfaceElevated;
        var fitter = sheetCard.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var vlg = sheetCard.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 24, 28);
        vlg.spacing = 14f;

        // Sheet header
        GameObject headerRow = CreateChild("HeaderRow", sheetCard.transform, typeof(HorizontalLayoutGroup));
        var hlg = headerRow.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        TMP_Text title = CreateTmpText("SheetTitle", headerRow.transform, "Experiment Conditions", theme.fontBold, theme.headingSize, theme.hudInk, TextAlignmentOptions.Left);
        title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual closeBtn = CreateIconBtn(headerRow.transform, "CloseButton", theme.iconClose, theme);

        // Water section
        CreateTmpText("WaterHeading", sheetCard.transform, "Water Level", theme.fontSemiBold, theme.bodySize, theme.waterAccent, TextAlignmentOptions.Left);
        GameObject waterRow = CreateChild("WaterRow", sheetCard.transform, typeof(HorizontalLayoutGroup));
        var waterHlg = waterRow.GetComponent<HorizontalLayoutGroup>();
        waterHlg.spacing = 10f;
        waterHlg.childControlWidth = true;
        waterHlg.childControlHeight = true;
        waterHlg.childForceExpandWidth = true;
        waterHlg.childForceExpandHeight = false;

        UIButtonVisual noWater = CreateChip(waterRow.transform, "NoWaterChip", "No Water", theme.iconWaterOff,
            theme.hudSurface, theme.hudInk, theme.waterTint, theme.waterDark);
        UIButtonVisual adequateWater = CreateChip(waterRow.transform, "AdequateWaterChip", "Adequate", theme.iconWaterDrop,
            theme.hudSurface, theme.hudInk, theme.waterTint, theme.waterDark);
        UIButtonVisual excessWater = CreateChip(waterRow.transform, "ExcessWaterChip", "Excess", theme.iconWaterExcess,
            theme.hudSurface, theme.hudInk, theme.waterTint, theme.waterDark);
        TMP_Text waterDesc = CreateTmpText("WaterDescription", sheetCard.transform,
            "Adequate water: supports full hydration and normal germination.", theme.fontRegular, theme.labelSize, theme.hudMuted, TextAlignmentOptions.Left, wrap: true);

        // Light section
        CreateTmpText("LightHeading", sheetCard.transform, "Light Level", theme.fontSemiBold, theme.bodySize, theme.lightAccent, TextAlignmentOptions.Left);
        GameObject lightRow = CreateChild("LightRow", sheetCard.transform, typeof(HorizontalLayoutGroup));
        var lightHlg = lightRow.GetComponent<HorizontalLayoutGroup>();
        lightHlg.spacing = 10f;
        lightHlg.childControlWidth = true;
        lightHlg.childControlHeight = true;
        lightHlg.childForceExpandWidth = true;
        lightHlg.childForceExpandHeight = false;

        UIButtonVisual noLight = CreateChip(lightRow.transform, "NoLightChip", "No Light", theme.iconMoon,
            theme.hudSurface, theme.hudInk, theme.lightTint, theme.lightDark);
        UIButtonVisual adequateLight = CreateChip(lightRow.transform, "AdequateLightChip", "Adequate Light", theme.iconSun,
            theme.hudSurface, theme.hudInk, theme.lightTint, theme.lightDark);
        TMP_Text lightDesc = CreateTmpText("LightDescription", sheetCard.transform,
            "Adequate light: promotes chlorophyll greening and healthy cotyledons.", theme.fontRegular, theme.labelSize, theme.hudMuted, TextAlignmentOptions.Left, wrap: true);

        CreateTmpText("ResetHint", sheetCard.transform,
            "Changing conditions resets the timeline to Day 0.", theme.fontRegular, theme.captionSize, theme.hudMuted, TextAlignmentOptions.Center);

        UIButtonVisual doneBtn = CreateActionPill(sheetCard.transform, "DoneButton", "Done", theme.iconCheck,
            theme.emerald, Color.white, theme.emeraldDark, Color.white, theme, flexible: true);

        content.SetActive(false);

        host.GetComponent<ConditionSheetView>().Wire(
            coordinator, content, canvasGroup, cardRect, backdrop, closeBtn, doneBtn,
            noWater, adequateWater, excessWater, waterDesc, noLight, adequateLight, lightDesc);
    }

    // ------------------------------------------------------------------
    // 5. HelpSheet
    // ------------------------------------------------------------------

    private static void BuildHelpSheet(Transform safe, PlantARHudCoordinator coordinator, UITheme theme, Texture2D markerTexture)
    {
        GameObject host = CreateHost("HelpSheet", safe, typeof(HelpSheetView));
        GameObject content = CreateChild("Content", host.transform, typeof(RectTransform));
        StretchFull(content.GetComponent<RectTransform>());

        Button backdrop = CreateBackdrop(content.transform, theme.modalBackdrop);

        GameObject card = InstantiatePrefab("UI_LightCard", content.transform, "HelpCard");
        var cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0f, 0.5f);
        cardRect.anchorMax = new Vector2(1f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.offsetMin = new Vector2(36f, -450f);
        cardRect.offsetMax = new Vector2(-36f, 450f);
        var fitter = card.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 24, 28);
        vlg.spacing = 16f;

        GameObject headerRow = CreateChild("HeaderRow", card.transform, typeof(HorizontalLayoutGroup));
        var hlg = headerRow.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        TMP_Text title = CreateTmpText("HelpTitle", headerRow.transform, "Mung Bean AR Guide", theme.fontBold, theme.headingSize, theme.modalInk, TextAlignmentOptions.Left);
        title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual closeBtn = CreateIconBtn(headerRow.transform, "CloseButton", theme.iconClose, theme);
        closeBtn.ConfigureColors(theme.modalSurfaceSubtle, theme.modalInk, theme.emerald, Color.white, theme.modalBorder);

        // Marker preview row
        GameObject scanRow = CreateChild("MarkerRow", card.transform, typeof(HorizontalLayoutGroup));
        var scanHlg = scanRow.GetComponent<HorizontalLayoutGroup>();
        scanHlg.spacing = 18f;
        scanHlg.childAlignment = TextAnchor.MiddleLeft;
        scanHlg.childControlWidth = true;
        scanHlg.childControlHeight = true;
        scanHlg.childForceExpandWidth = false;
        scanHlg.childForceExpandHeight = false;

        RawImage preview = CreateRoundedMarkerPreview(scanRow.transform, theme, markerTexture, 112f);
        TMP_Text scanDesc = CreateTmpText("ScanHelp", scanRow.transform,
            "1. Point your camera at the mung bean marker card to spawn the 3D seedling.", theme.fontRegular, theme.labelSize, theme.modalInk, TextAlignmentOptions.Left, wrap: true);
        scanDesc.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        CreateHelpTipRow(card.transform, theme.iconRotateGesture, theme.emerald,
            "2. Drag with 1 finger to rotate and tilt the seedling.", theme);
        CreateHelpTipRow(card.transform, theme.iconPinchGesture, theme.waterAccent,
            "3. Pinch with 2 fingers (or use Zoom) to inspect roots and shoots.", theme);
        CreateHelpTipRow(card.transform, theme.iconCompare, theme.lightDark,
            "4. Test Water & Light conditions, run to Day 5, Save, and Compare results.", theme);

        UIButtonVisual gotItBtn = CreateActionPill(card.transform, "GotItButton", "Got It", theme.iconCheck,
            theme.emerald, Color.white, theme.emeraldDark, Color.white, theme, flexible: true);

        content.SetActive(false);

        host.GetComponent<HelpSheetView>().Wire(coordinator, content, backdrop, closeBtn, gotItBtn, preview);
    }

    // ------------------------------------------------------------------
    // 6. ModalHost Placeholder (replaced by Compare & Quiz in Phase 4)
    // ------------------------------------------------------------------

    private static void BuildModalHost(Transform safe, PlantARHudCoordinator coordinator, UITheme theme)
    {
        GameObject host = CreateHost("ModalHost", safe, typeof(Phase4ModalPlaceholderView));
        GameObject content = CreateChild("Content", host.transform, typeof(RectTransform));
        StretchFull(content.GetComponent<RectTransform>());

        Button backdrop = CreateBackdrop(content.transform, theme.modalBackdrop);

        GameObject card = InstantiatePrefab("UI_LightCard", content.transform, "PlaceholderCard");
        var cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0f, 0.5f);
        cardRect.anchorMax = new Vector2(1f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.offsetMin = new Vector2(44f, -260f);
        cardRect.offsetMax = new Vector2(-44f, 260f);
        var fitter = card.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var vlg = card.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(32, 32, 32, 32);
        vlg.spacing = 18f;
        vlg.childAlignment = TextAnchor.MiddleCenter;

        Image badgeIcon = CreateIcon(card.transform, "BadgeIcon", theme.iconCompare, 64f, theme.emerald);
        TMP_Text title = CreateTmpText("Title", card.transform, "Compare Results", theme.fontBold, theme.headingSize, theme.modalInk, TextAlignmentOptions.Center);
        TMP_Text body = CreateTmpText("Body", card.transform, "Coming in Phase 4.", theme.fontRegular, theme.bodySize, theme.modalMuted, TextAlignmentOptions.Center, wrap: true);
        UIButtonVisual closeBtn = CreateActionPill(card.transform, "CloseButton", "Close", theme.iconClose,
            theme.emerald, Color.white, theme.emeraldDark, Color.white, theme, flexible: true);

        content.SetActive(false);

        host.GetComponent<Phase4ModalPlaceholderView>().Wire(coordinator, content, backdrop, closeBtn, badgeIcon, title, body);
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private static GameObject CreateHost(string name, Transform parent, params Type[] components)
    {
        var list = new List<Type> { typeof(RectTransform) };
        list.AddRange(components);
        var go = new GameObject(name, list.ToArray());
        go.transform.SetParent(parent, false);
        StretchFull(go.GetComponent<RectTransform>());
        return go;
    }

    private static GameObject CreateChild(string name, Transform parent, params Type[] components)
    {
        var list = new List<Type>(components.Length + 1);
        if (!components.Contains(typeof(RectTransform)))
            list.Add(typeof(RectTransform));
        list.AddRange(components);
        var go = new GameObject(name, list.ToArray());
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static GameObject InstantiatePrefab(string prefabName, Transform parent, string instanceName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{prefabName}.prefab")
            ?? throw new InvalidOperationException($"Missing prefab {prefabName}");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = instanceName;
        return instance;
    }

    private static UIButtonVisual CreateIconBtn(Transform parent, string name, Sprite icon, UITheme theme)
    {
        GameObject go = InstantiatePrefab("UI_IconButton", parent, name);
        var visual = go.GetComponent<UIButtonVisual>();
        visual.SetIcon(icon);
        visual.ConfigureColors(theme.hudSurfaceElevated, theme.hudInk, theme.emerald, Color.white, theme.hudBorder);
        visual.SetSelected(false);
        return visual;
    }

    private static UIButtonVisual CreateActionPill(Transform parent, string name, string label, Sprite icon,
        Color normalBg, Color normalFg, Color selectedBg, Color selectedFg, UITheme theme,
        float width = 0f, bool flexible = false)
    {
        GameObject go = InstantiatePrefab("UI_ActionPillButton", parent, name);
        var le = go.GetComponent<LayoutElement>();
        if (width > 0f)
        {
            le.minWidth = width;
            le.preferredWidth = width;
        }
        if (flexible)
            le.flexibleWidth = 1f;

        var visual = go.GetComponent<UIButtonVisual>();
        visual.SetLabel(label);
        visual.SetIcon(icon);
        visual.ConfigureColors(normalBg, normalFg, selectedBg, selectedFg);
        visual.SetSelected(false);
        return visual;
    }

    private static UIButtonVisual CreateChip(Transform parent, string name, string label, Sprite icon,
        Color normalBg, Color normalFg, Color selectedBg, Color selectedFg)
    {
        GameObject go = InstantiatePrefab("UI_OptionChip", parent, name);
        var visual = go.GetComponent<UIButtonVisual>();
        visual.SetLabel(label);
        visual.SetIcon(icon);
        visual.ConfigureColors(normalBg, normalFg, selectedBg, selectedFg);
        visual.SetSelected(false);
        return visual;
    }

    private static TMP_Text CreateTmpText(string name, Transform parent, string text, TMP_FontAsset font,
        float size, Color color, TextAlignmentOptions alignment, bool wrap = false)
    {
        GameObject go = CreateChild(name, parent, typeof(TextMeshProUGUI));
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.text = text;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Ellipsis;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static Image CreateDot(Transform parent, string name, float size, Color color, UITheme theme)
    {
        GameObject go = CreateChild(name, parent, typeof(Image), typeof(LayoutElement));
        var le = go.GetComponent<LayoutElement>();
        le.minWidth = size;
        le.minHeight = size;
        le.preferredWidth = size;
        le.preferredHeight = size;
        var img = go.GetComponent<Image>();
        img.sprite = theme.circleSprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static Image CreateIcon(Transform parent, string name, Sprite sprite, float size, Color color)
    {
        GameObject go = CreateChild(name, parent, typeof(Image), typeof(LayoutElement));
        var le = go.GetComponent<LayoutElement>();
        le.minWidth = size;
        le.minHeight = size;
        le.preferredWidth = size;
        le.preferredHeight = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    private static RawImage CreateRoundedMarkerPreview(Transform parent, UITheme theme, Texture2D markerTexture, float size)
    {
        GameObject frame = CreateChild("MarkerPreviewFrame", parent, typeof(Image), typeof(Mask), typeof(LayoutElement));
        var le = frame.GetComponent<LayoutElement>();
        le.minWidth = size;
        le.minHeight = size;
        le.preferredWidth = size;
        le.preferredHeight = size;

        var frameImg = frame.GetComponent<Image>();
        frameImg.sprite = theme.cardSprite;
        frameImg.type = Image.Type.Sliced;
        frameImg.color = Color.white;
        frameImg.raycastTarget = false;
        frame.GetComponent<Mask>().showMaskGraphic = true;

        GameObject rawObj = CreateChild("MarkerRawImage", frame.transform, typeof(RawImage));
        StretchFull(rawObj.GetComponent<RectTransform>());
        var raw = rawObj.GetComponent<RawImage>();
        raw.texture = markerTexture;
        raw.raycastTarget = false;
        return raw;
    }

    private static void CreateHelpTipRow(Transform parent, Sprite icon, Color iconColor, string text, UITheme theme)
    {
        GameObject row = CreateChild("TipRow", parent, typeof(HorizontalLayoutGroup));
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 16f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        CreateIcon(row.transform, "Icon", icon, 36f, iconColor);
        TMP_Text label = CreateTmpText("Text", row.transform, text, theme.fontRegular, theme.labelSize, theme.modalInk, TextAlignmentOptions.Left, wrap: true);
        label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
    }

    private static Button CreateBackdrop(Transform parent, Color color)
    {
        GameObject go = CreateChild("Backdrop", parent, typeof(Image), typeof(Button));
        StretchFull(go.GetComponent<RectTransform>());
        var img = go.GetComponent<Image>();
        img.color = color;
        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        return btn;
    }

    private static void BuildReticleCorners(RectTransform reticle, UITheme theme)
    {
        foreach (Vector2 corner in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
        {
            int sx = corner.x == 0f ? 1 : -1;
            int sy = corner.y == 0f ? 1 : -1;
            AddCornerBar(reticle, corner, Mathf.Min(0f, sx * 78f), Mathf.Min(0f, sy * 12f), Mathf.Max(0f, sx * 78f), Mathf.Max(0f, sy * 12f), theme);
            AddCornerBar(reticle, corner, Mathf.Min(0f, sx * 12f), Mathf.Min(0f, sy * 78f), Mathf.Max(0f, sx * 12f), Mathf.Max(0f, sy * 78f), theme);
        }
    }

    private static void AddCornerBar(RectTransform parent, Vector2 anchor, float left, float bottom, float right, float top, UITheme theme)
    {
        GameObject bar = CreateChild("CornerBar", parent, typeof(Image), typeof(Outline));
        var rect = bar.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(right, top);

        var img = bar.GetComponent<Image>();
        img.sprite = theme.pillSprite;
        img.type = Image.Type.Sliced;
        img.color = new Color32(238, 252, 242, 235);
        img.raycastTarget = false;

        var outline = bar.GetComponent<Outline>();
        outline.effectColor = new Color32(16, 28, 22, 180);
        outline.effectDistance = new Vector2(2f, -2f);
    }

    private static void ConfigureSimpleButton(Button button, Graphic target)
    {
        button.targetGraphic = target;
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.95f, 0.98f, 0.95f, 1f);
        colors.pressedColor = new Color(0.84f, 0.90f, 0.86f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private static void AssertNoNullSerializedReferences(Object target)
    {
        var so = new SerializedObject(target);
        SerializedProperty prop = so.GetIterator();
        bool enterChildren = true;
        while (prop.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null)
                throw new InvalidOperationException($"Null serialized reference '{prop.name}' on {target.GetType().Name} ({target.name}).");
        }
    }
}
