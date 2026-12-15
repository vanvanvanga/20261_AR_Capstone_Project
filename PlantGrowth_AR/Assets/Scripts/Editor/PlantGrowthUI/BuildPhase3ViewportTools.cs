using System;
using System.Collections.Generic;
using System.Linq;
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Phase 3 editor tool that builds UI_HotspotPin.prefab, adds viewport tools to PlantARHudCanvas.prefab, and verifies integration.</summary>
public static class BuildPhase3ViewportTools
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string PrefabsFolder = "Assets/Prefabs/UI/PlantGrowth";
    private const string HudPrefabPath = PrefabsFolder + "/PlantARHudCanvas.prefab";
    private const string HotspotPinPrefabPath = PrefabsFolder + "/UI_HotspotPin.prefab";

    [MenuItem("PlantGrowth/UI/Phase 3 - Build Hotspots, Zoom & Gestures")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before building Phase 3 viewport tools.");

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing UITheme at {ThemePath}.");
        if (!theme.HasAllRequiredAssets(out string missing))
            throw new InvalidOperationException($"UITheme is missing required asset: {missing}");

        BuildHotspotPinPrefab(theme);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        UpdateHudPrefab(theme);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Failed to save AR_BeanTracking.unity after Phase 3 prefab update.");

        VerifyPhase3();
        Debug.Log("[BuildPhase3ViewportTools] Phase 3 hotspots, compact zoom pill, and gesture onboarding built successfully.");
    }

    [MenuItem("PlantGrowth/UI/Phase 3 - Verify Phase 3")]
    public static void VerifyPhase3()
    {
        BuildPhase2Hud.VerifyPhase2();

        GameObject pinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HotspotPinPrefabPath)
            ?? throw new InvalidOperationException($"Missing prefab at {HotspotPinPrefabPath}");
        if (pinPrefab.GetComponent<UIHotspotPin>() == null)
            throw new InvalidOperationException("UI_HotspotPin.prefab is missing UIHotspotPin.");
        if (pinPrefab.GetComponentsInChildren<Text>(true).Length > 0)
            throw new InvalidOperationException("UI_HotspotPin.prefab contains legacy UnityEngine.UI.Text.");
        RectTransform pinRect = pinPrefab.GetComponent<RectTransform>();
        if (pinRect == null || pinRect.sizeDelta.x < 96f || pinRect.sizeDelta.y < 96f)
            throw new InvalidOperationException("UI_HotspotPin.prefab hit target must be at least 96x96.");

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject hudRoot = scene.GetRootGameObjects().FirstOrDefault(r => r.GetComponent<PlantARHudCoordinator>() != null)
            ?? throw new InvalidOperationException("PlantARHudCanvas not found in AR_BeanTracking.unity.");

        var viewport = hudRoot.GetComponent<PlantARViewportController>()
            ?? throw new InvalidOperationException("PlantARViewportController missing on PlantARHudCanvas.");
        var hotspots = hudRoot.GetComponentInChildren<PlantHotspotsView>(true)
            ?? throw new InvalidOperationException("PlantHotspotsView missing on PlantARHudCanvas.");
        var zoomPill = hudRoot.GetComponentInChildren<CompactZoomPillView>(true)
            ?? throw new InvalidOperationException("CompactZoomPillView missing on PlantARHudCanvas.");
        var gestureHint = hudRoot.GetComponentInChildren<GestureHintView>(true)
            ?? throw new InvalidOperationException("GestureHintView missing on PlantARHudCanvas.");

        AssertNoNullSerializedReferences(viewport);
        AssertNoNullSerializedReferences(hotspots);
        AssertNoNullSerializedReferences(zoomPill);
        AssertNoNullSerializedReferences(gestureHint);

        UIHotspotPin[] pins = hudRoot.GetComponentsInChildren<UIHotspotPin>(true);
        if (pins.Length != 5)
            throw new InvalidOperationException($"Expected 5 hotspot pins in PlantARHudCanvas, found {pins.Length}.");
        foreach (UIHotspotPin pin in pins)
            AssertNoNullSerializedReferences(pin);

        Transform safe = hudRoot.transform.Find("SafeArea");
        Transform hotspotLayer = safe != null ? safe.Find("HotspotLayer") : null;
        if (hotspotLayer == null || hotspotLayer.GetSiblingIndex() != 0)
            throw new InvalidOperationException("HotspotLayer must be at sibling index 0 inside SafeArea.");

        Debug.Log("[VerifyPhase3] PASS: UI_HotspotPin, PlantARViewportController, CompactZoomPillView, PlantHotspotsView (5 pins), and GestureHintView verified.");
    }

    private static void BuildHotspotPinPrefab(UITheme theme)
    {
        var root = new GameObject("UI_HotspotPin", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIHotspotPin));
        try
        {
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(theme.minTouchTarget, theme.minTouchTarget);

            var hit = root.GetComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = false;

            var btn = root.GetComponent<Button>();
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            // Pulse halo
            GameObject haloObj = CreateChild("PulseHalo", root.transform, typeof(Image));
            var haloRect = haloObj.GetComponent<RectTransform>();
            haloRect.anchorMin = new Vector2(0.5f, 0.5f);
            haloRect.anchorMax = new Vector2(0.5f, 0.5f);
            haloRect.sizeDelta = new Vector2(56f, 56f);
            var haloImg = haloObj.GetComponent<Image>();
            haloImg.sprite = theme.circleRingSprite;
            haloImg.color = new Color(1f, 1f, 1f, 0.45f);
            haloImg.raycastTarget = false;

            // Marker circle
            GameObject markerObj = CreateChild("Marker", root.transform, typeof(Image), typeof(Shadow));
            var markerRect = markerObj.GetComponent<RectTransform>();
            markerRect.anchorMin = new Vector2(0.5f, 0.5f);
            markerRect.anchorMax = new Vector2(0.5f, 0.5f);
            markerRect.sizeDelta = new Vector2(38f, 38f);
            var markerImg = markerObj.GetComponent<Image>();
            markerImg.sprite = theme.circleSprite;
            markerImg.color = Color.white;
            markerImg.raycastTarget = false;
            var shadow = markerObj.GetComponent<Shadow>();
            shadow.effectColor = new Color32(12, 29, 18, 110);
            shadow.effectDistance = new Vector2(0f, -3f);

            GameObject fillObj = CreateChild("Fill", markerObj.transform, typeof(Image));
            var fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0.5f, 0.5f);
            fillRect.anchorMax = new Vector2(0.5f, 0.5f);
            fillRect.sizeDelta = new Vector2(26f, 26f);
            var fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = theme.circleSprite;
            fillImg.color = theme.emerald;
            fillImg.raycastTarget = false;

            // Discovered check badge
            GameObject badgeObj = CreateChild("DiscoveredBadge", markerObj.transform, typeof(Image));
            var badgeRect = badgeObj.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(1f, 1f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.pivot = new Vector2(0.5f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(-2f, -2f);
            badgeRect.sizeDelta = new Vector2(20f, 20f);
            var badgeBg = badgeObj.GetComponent<Image>();
            badgeBg.sprite = theme.circleSprite;
            badgeBg.color = theme.emerald;
            badgeBg.raycastTarget = false;

            GameObject checkObj = CreateChild("Check", badgeObj.transform, typeof(Image));
            var checkRect = checkObj.GetComponent<RectTransform>();
            checkRect.anchorMin = new Vector2(0.5f, 0.5f);
            checkRect.anchorMax = new Vector2(0.5f, 0.5f);
            checkRect.sizeDelta = new Vector2(12f, 12f);
            var checkImg = checkObj.GetComponent<Image>();
            checkImg.sprite = theme.iconCheck;
            checkImg.color = Color.white;
            checkImg.preserveAspect = true;
            checkImg.raycastTarget = false;
            badgeObj.SetActive(false);

            // Floating name tag
            GameObject tagObj = CreateChild("NameTag", root.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            var tagRect = tagObj.GetComponent<RectTransform>();
            tagRect.anchorMin = new Vector2(0.5f, 0.5f);
            tagRect.anchorMax = new Vector2(0.5f, 0.5f);
            tagRect.pivot = new Vector2(0f, 0.5f);
            tagRect.anchoredPosition = new Vector2(36f, 0f);
            tagRect.sizeDelta = new Vector2(160f, 48f);

            var tagBg = tagObj.GetComponent<Image>();
            tagBg.sprite = theme.pillSprite;
            tagBg.type = Image.Type.Sliced;
            tagBg.color = theme.hudSurfaceElevated;
            tagBg.raycastTarget = false;

            var tagHlg = tagObj.GetComponent<HorizontalLayoutGroup>();
            tagHlg.padding = new RectOffset(18, 18, 8, 8);
            tagHlg.childAlignment = TextAnchor.MiddleCenter;
            tagHlg.childControlWidth = true;
            tagHlg.childControlHeight = true;
            tagHlg.childForceExpandWidth = false;
            tagHlg.childForceExpandHeight = false;

            var fitter = tagObj.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            TMP_Text tagLabel = CreateTmpText("Label", tagObj.transform, "Part", theme.fontSemiBold, 22f, theme.hudInk, TextAlignmentOptions.Center);
            tagObj.SetActive(false);

            root.GetComponent<UIHotspotPin>().Wire(
                rootRect, btn, haloRect, haloImg, markerRect, fillImg, badgeObj, tagRect, tagLabel);

            PrefabUtility.SaveAsPrefabAsset(root, HotspotPinPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void UpdateHudPrefab(UITheme theme)
    {
        GameObject hudRoot = PrefabUtility.LoadPrefabContents(HudPrefabPath);
        try
        {
            var coordinator = hudRoot.GetComponent<PlantARHudCoordinator>()
                ?? throw new InvalidOperationException("PlantARHudCanvas.prefab is missing PlantARHudCoordinator.");

            var viewport = hudRoot.GetComponent<PlantARViewportController>()
                ?? hudRoot.AddComponent<PlantARViewportController>();
            viewport.Wire(coordinator);

            Transform safe = hudRoot.transform.Find("SafeArea")
                ?? throw new InvalidOperationException("PlantARHudCanvas.prefab is missing SafeArea.");

            RemoveChildIfExists(safe, "HotspotLayer");
            RemoveChildIfExists(safe, "ViewportToolsBar");
            RemoveChildIfExists(safe, "GestureHint");

            var activeHudContent = safe.Find("ActiveHudTop/Content") as RectTransform
                ?? throw new InvalidOperationException("Missing ActiveHudTop/Content");
            var dockContent = safe.Find("PlaybackDock/Content") as RectTransform
                ?? throw new InvalidOperationException("Missing PlaybackDock/Content");

            // 1. HotspotLayer at sibling index 0 (behind all HUD chrome & sheets)
            GameObject hotspotLayer = CreateHost("HotspotLayer", safe, typeof(PlantHotspotsView));
            hotspotLayer.transform.SetSiblingIndex(0);

            GameObject pinsRoot = CreateChild("PinsRoot", hotspotLayer.transform, typeof(RectTransform));
            StretchFull(pinsRoot.GetComponent<RectTransform>());
            string[] partNames = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
            var pins = new UIHotspotPin[partNames.Length];
            for (int i = 0; i < partNames.Length; i++)
            {
                GameObject pinObj = InstantiatePrefab("UI_HotspotPin", pinsRoot.transform, $"Pin_{partNames[i]}");
                pins[i] = pinObj.GetComponent<UIHotspotPin>();
            }
            pinsRoot.SetActive(false);

            // Hotspot Callout Card (anchored above ViewportToolsBar)
            GameObject calloutCard = InstantiatePrefab("UI_GlassCard", hotspotLayer.transform, "HotspotCalloutCard");
            var calloutRect = calloutCard.GetComponent<RectTransform>();
            calloutRect.anchorMin = new Vector2(0f, 0f);
            calloutRect.anchorMax = new Vector2(1f, 0f);
            calloutRect.pivot = new Vector2(0.5f, 0f);
            calloutRect.offsetMin = new Vector2(24f, 446f);
            calloutRect.offsetMax = new Vector2(-24f, 646f);
            calloutCard.GetComponent<Image>().color = theme.hudSurfaceElevated;
            var calloutFitter = calloutCard.AddComponent<ContentSizeFitter>();
            calloutFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var calloutVlg = calloutCard.GetComponent<VerticalLayoutGroup>();
            calloutVlg.padding = new RectOffset(24, 24, 18, 22);
            calloutVlg.spacing = 10f;

            GameObject calloutHeader = CreateChild("HeaderRow", calloutCard.transform, typeof(HorizontalLayoutGroup));
            var chHlg = calloutHeader.GetComponent<HorizontalLayoutGroup>();
            chHlg.spacing = 12f;
            chHlg.childAlignment = TextAnchor.MiddleLeft;
            chHlg.childControlWidth = true;
            chHlg.childControlHeight = true;
            chHlg.childForceExpandWidth = false;
            chHlg.childForceExpandHeight = false;

            Image calloutDot = CreateDot(calloutHeader.transform, "PartDot", 20f, theme.emerald, theme);
            TMP_Text calloutTitle = CreateTmpText("PartTitle", calloutHeader.transform, "Seed coat", theme.fontBold, 28f, theme.hudInk, TextAlignmentOptions.Left);
            calloutTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            TMP_Text calloutProgress = CreateTmpText("ProgressBadge", calloutHeader.transform, "Explored 1/5", theme.fontSemiBold, 21f, theme.emerald, TextAlignmentOptions.Right);
            UIButtonVisual calloutClose = CreateIconBtn(calloutHeader.transform, "CloseButton", theme.iconClose, theme);
            TMP_Text calloutBody = CreateTmpText("PartDescription", calloutCard.transform,
                "Description", theme.fontRegular, 23f, theme.hudMuted, TextAlignmentOptions.Left, wrap: true);
            calloutCard.SetActive(false);

            // 2. ViewportToolsBar (placed right before PlaybackDock; no Image on bar itself)
            GameObject toolsBar = CreateHost("ViewportToolsBar", safe, typeof(CompactZoomPillView));
            int dockIndex = safe.Find("PlaybackDock").GetSiblingIndex();
            toolsBar.transform.SetSiblingIndex(dockIndex);

            GameObject toggleBarRoot = CreateChild("ToolsRow", toolsBar.transform, typeof(RectTransform));
            var tbRect = toggleBarRoot.GetComponent<RectTransform>();
            tbRect.anchorMin = new Vector2(0f, 0f);
            tbRect.anchorMax = new Vector2(1f, 0f);
            tbRect.pivot = new Vector2(0.5f, 0f);
            tbRect.offsetMin = new Vector2(24f, 336f);
            tbRect.offsetMax = new Vector2(-24f, 432f);

            UIButtonVisual partsToggleBtn = CreateActionPill(toggleBarRoot.transform, "PartsToggleButton", "Parts 0/5", theme.iconHotspot,
                theme.hudSurfaceElevated, theme.hudInk, theme.emeraldTint, theme.emeraldDark, theme, width: 214f);
            var ptRect = partsToggleBtn.GetComponent<RectTransform>();
            ptRect.anchorMin = new Vector2(0f, 0f);
            ptRect.anchorMax = new Vector2(0f, 0f);
            ptRect.pivot = new Vector2(0f, 0f);
            ptRect.anchoredPosition = Vector2.zero;
            ptRect.sizeDelta = new Vector2(214f, theme.minTouchTarget);

            UIButtonVisual zoomToggleBtn = CreateActionPill(toggleBarRoot.transform, "ZoomTogglePill", "2.0×", theme.iconZoom,
                theme.hudSurfaceElevated, theme.hudInk, theme.emerald, Color.white, theme, width: 158f);
            var ztRect = zoomToggleBtn.GetComponent<RectTransform>();
            ztRect.anchorMin = new Vector2(1f, 0f);
            ztRect.anchorMax = new Vector2(1f, 0f);
            ztRect.pivot = new Vector2(1f, 0f);
            ztRect.anchoredPosition = Vector2.zero;
            ztRect.sizeDelta = new Vector2(158f, theme.minTouchTarget);

            // Expanded Zoom Tray above ZoomTogglePill
            GameObject zoomTray = InstantiatePrefab("UI_GlassCard", toggleBarRoot.transform, "ZoomExpandedTray");
            var trayRect = zoomTray.GetComponent<RectTransform>();
            trayRect.anchorMin = new Vector2(1f, 1f);
            trayRect.anchorMax = new Vector2(1f, 1f);
            trayRect.pivot = new Vector2(1f, 0f);
            trayRect.anchoredPosition = new Vector2(0f, 12f);
            trayRect.sizeDelta = new Vector2(590f, 120f);
            zoomTray.GetComponent<Image>().color = theme.hudSurfaceElevated;

            Object.DestroyImmediate(zoomTray.GetComponent<VerticalLayoutGroup>());
            var trayHlg = zoomTray.AddComponent<HorizontalLayoutGroup>();
            trayHlg.padding = new RectOffset(14, 14, 12, 12);
            trayHlg.spacing = 10f;
            trayHlg.childAlignment = TextAnchor.MiddleCenter;
            trayHlg.childControlWidth = true;
            trayHlg.childControlHeight = true;
            trayHlg.childForceExpandWidth = false;
            trayHlg.childForceExpandHeight = false;

            var trayFitter = zoomTray.AddComponent<ContentSizeFitter>();
            trayFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            trayFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            UIButtonVisual zoomOutBtn = CreateActionPill(zoomTray.transform, "ZoomOutButton", "−", null,
                theme.hudSurface, theme.hudInk, theme.emerald, Color.white, theme, width: 96f);
            zoomOutBtn.Label.fontSize = 36f;

            Slider zoomSlider = CreateZoomSlider(zoomTray.transform, theme);

            UIButtonVisual zoomInBtn = CreateActionPill(zoomTray.transform, "ZoomInButton", "+", null,
                theme.hudSurface, theme.hudInk, theme.emerald, Color.white, theme, width: 96f);
            zoomInBtn.Label.fontSize = 36f;

            UIButtonVisual resetViewBtn = CreateIconBtn(zoomTray.transform, "ResetViewButton", theme.iconReset, theme);

            zoomTray.SetActive(false);
            toggleBarRoot.SetActive(false);

            toolsBar.GetComponent<CompactZoomPillView>().Wire(
                coordinator, viewport, toggleBarRoot, zoomToggleBtn, zoomTray, zoomOutBtn, zoomSlider, zoomInBtn, resetViewBtn);

            var hotspotsView = hotspotLayer.GetComponent<PlantHotspotsView>();
            hotspotsView.Wire(
                coordinator,
                viewport,
                toolsBar.GetComponent<CompactZoomPillView>(),
                pinsRoot,
                pins,
                toggleBarRoot,
                partsToggleBtn,
                calloutCard,
                calloutDot,
                calloutTitle,
                calloutProgress,
                calloutBody,
                calloutClose,
                new[] { activeHudContent, dockContent, calloutRect, trayRect });

            // 3. GestureHint (placed before ConditionSheet so sheets cover it)
            GameObject hintHost = CreateHost("GestureHint", safe, typeof(GestureHintView));
            int condIndex = safe.Find("ConditionSheet").GetSiblingIndex();
            hintHost.transform.SetSiblingIndex(condIndex);

            GameObject hintContent = CreateChild("Content", hintHost.transform, typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            var hintRect = hintContent.GetComponent<RectTransform>();
            hintRect.anchorMin = new Vector2(0.5f, 1f);
            hintRect.anchorMax = new Vector2(0.5f, 1f);
            hintRect.pivot = new Vector2(0.5f, 1f);
            hintRect.anchoredPosition = new Vector2(0f, -238f);
            hintRect.sizeDelta = new Vector2(680f, 60f);

            var hintBg = hintContent.GetComponent<Image>();
            hintBg.sprite = theme.pillSprite;
            hintBg.type = Image.Type.Sliced;
            hintBg.color = theme.hudSurfaceElevated;

            var hintBtn = hintContent.GetComponent<Button>();
            hintBtn.transition = Selectable.Transition.None;
            hintBtn.navigation = new Navigation { mode = Navigation.Mode.None };

            var hintHlg = hintContent.GetComponent<HorizontalLayoutGroup>();
            hintHlg.padding = new RectOffset(22, 22, 12, 12);
            hintHlg.spacing = 10f;
            hintHlg.childAlignment = TextAnchor.MiddleCenter;
            hintHlg.childControlWidth = true;
            hintHlg.childControlHeight = true;
            hintHlg.childForceExpandWidth = false;
            hintHlg.childForceExpandHeight = false;

            var hintFitter = hintContent.GetComponent<ContentSizeFitter>();
            hintFitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            hintFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            CreateIcon(hintContent.transform, "RotateIcon", theme.iconRotateGesture, 26f, theme.emerald);
            CreateIcon(hintContent.transform, "PinchIcon", theme.iconPinchGesture, 26f, theme.waterAccent);
            CreateTmpText("HintText", hintContent.transform, "Drag to rotate · Pinch to zoom · Tap pins", theme.fontSemiBold, 21f, theme.hudInk, TextAlignmentOptions.Center);
            CreateIcon(hintContent.transform, "DismissIcon", theme.iconClose, 20f, theme.hudMuted);

            var hintGroup = hintContent.GetComponent<CanvasGroup>();
            hintGroup.alpha = 0f;
            hintContent.SetActive(false);

            hintHost.GetComponent<GestureHintView>().Wire(
                coordinator, viewport, hotspotsView, hintContent, hintGroup, hintBtn);

            PrefabUtility.SaveAsPrefabAsset(hudRoot, HudPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hudRoot);
        }
    }

    private static Slider CreateZoomSlider(Transform parent, UITheme theme)
    {
        GameObject sliderObj = CreateChild("ZoomSlider", parent, typeof(Image), typeof(Slider), typeof(LayoutElement));
        var le = sliderObj.GetComponent<LayoutElement>();
        le.minWidth = 220f;
        le.preferredWidth = 220f;
        le.minHeight = 64f;
        le.preferredHeight = 64f;

        var hit = sliderObj.GetComponent<Image>();
        hit.color = Color.clear;
        hit.canvasRenderer.cullTransparentMesh = false;

        GameObject trackObj = CreateChild("Track", sliderObj.transform, typeof(Image), typeof(Mask));
        var trackRect = trackObj.GetComponent<RectTransform>();
        trackRect.anchorMin = new Vector2(0f, 0.5f);
        trackRect.anchorMax = new Vector2(1f, 0.5f);
        trackRect.offsetMin = new Vector2(18f, -7f);
        trackRect.offsetMax = new Vector2(-18f, 7f);
        var trackImg = trackObj.GetComponent<Image>();
        trackImg.sprite = theme.barTrackSprite;
        trackImg.type = Image.Type.Sliced;
        trackImg.color = theme.hudTrack;
        trackImg.raycastTarget = false;
        trackObj.GetComponent<Mask>().showMaskGraphic = true;

        GameObject fillObj = CreateChild("Fill", trackObj.transform, typeof(Image));
        var fillRect = fillObj.GetComponent<RectTransform>();
        StretchFull(fillRect);
        var fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = theme.barFillSprite;
        fillImg.type = Image.Type.Simple;
        fillImg.color = theme.emerald;
        fillImg.raycastTarget = false;

        GameObject handleArea = CreateChild("HandleArea", sliderObj.transform, typeof(RectTransform));
        var haRect = handleArea.GetComponent<RectTransform>();
        haRect.anchorMin = new Vector2(0f, 0.5f);
        haRect.anchorMax = new Vector2(1f, 0.5f);
        haRect.offsetMin = new Vector2(18f, -19f);
        haRect.offsetMax = new Vector2(-18f, 19f);

        GameObject thumb = CreateChild("Thumb", handleArea.transform, typeof(Image));
        var thumbRect = thumb.GetComponent<RectTransform>();
        thumbRect.anchorMin = Vector2.zero;
        thumbRect.anchorMax = Vector2.up;
        thumbRect.offsetMin = new Vector2(-19f, 0f);
        thumbRect.offsetMax = new Vector2(19f, 0f);
        var thumbImg = thumb.GetComponent<Image>();
        thumbImg.sprite = theme.circleSprite;
        thumbImg.color = Color.white;

        GameObject core = CreateChild("Core", thumb.transform, typeof(Image));
        var coreRect = core.GetComponent<RectTransform>();
        coreRect.anchorMin = new Vector2(0.5f, 0.5f);
        coreRect.anchorMax = new Vector2(0.5f, 0.5f);
        coreRect.sizeDelta = new Vector2(18f, 18f);
        var coreImg = core.GetComponent<Image>();
        coreImg.sprite = theme.circleSprite;
        coreImg.color = theme.emerald;
        coreImg.raycastTarget = false;

        var slider = sliderObj.GetComponent<Slider>();
        slider.minValue = PlantARViewportController.MinZoom;
        slider.maxValue = PlantARViewportController.MaxZoom;
        slider.wholeNumbers = false;
        slider.fillRect = fillRect;
        slider.handleRect = thumbRect;
        slider.targetGraphic = thumbImg;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.SetValueWithoutNotify(PlantARViewportController.DefaultZoom);
        return slider;
    }

    private static void RemoveChildIfExists(Transform parent, string childName)
    {
        Transform existing = parent.Find(childName);
        if (existing != null)
            Object.DestroyImmediate(existing.gameObject);
    }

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

            if (prop.isArray && prop.propertyType != SerializedPropertyType.String)
            {
                for (int i = 0; i < prop.arraySize; i++)
                {
                    SerializedProperty elem = prop.GetArrayElementAtIndex(i);
                    if (elem.propertyType == SerializedPropertyType.ObjectReference && elem.objectReferenceValue == null)
                        throw new InvalidOperationException($"Null array element '{prop.name}[{i}]' on {target.GetType().Name} ({target.name}).");
                }
            }
        }
    }
}
