using System;
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using H = BuildEarthUIHelpers;

/// <summary>
/// Modular screen builders (Part 1 of 2: Layers 0-6 — Hotspots, Scan, Active AR HUD, Parts, Conditions, Gallery, Comparison).
/// </summary>
internal static partial class BuildEarthUIScreens
{
    public static void BuildHotspotLayer(
        Transform safe,
        PlantARHudCoordinator coord,
        PlantARViewportController viewport,
        UITheme theme,
        GameObject pinPrefab,
        out RectTransform calloutCardRect)
    {
        GameObject layer = H.CreateChild("HotspotLayer", safe, typeof(RectTransform), typeof(PlantHotspotsView));
        H.StretchFull(layer.GetComponent<RectTransform>());

        GameObject pinsContainer = H.CreateChild("PinsContainer", layer.transform, typeof(RectTransform));
        H.StretchFull(pinsContainer.GetComponent<RectTransform>());

        var pins = new UIHotspotPin[5];
        for (int i = 0; i < 5; i++)
        {
            var pinObj = (GameObject)PrefabUtility.InstantiatePrefab(pinPrefab, pinsContainer.transform);
            pinObj.name = $"HotspotPin_{i}";
            pins[i] = pinObj.GetComponent<UIHotspotPin>();
        }

        // Left-anchored Ivory Callout Card beside pins
        GameObject callout = H.CreateStickerCard(
            "HotspotCalloutCard",
            layer.transform,
            theme,
            theme.ivory,
            theme.chestnut,
            theme.chestnut,
            out RectTransform calloutFace,
            out _);
        calloutCardRect = callout.GetComponent<RectTransform>();
        calloutCardRect.anchorMin = new Vector2(0f, 0.52f);
        calloutCardRect.anchorMax = new Vector2(0f, 0.52f);
        calloutCardRect.pivot = new Vector2(0f, 0.5f);
        calloutCardRect.anchoredPosition = new Vector2(28f, 0f);
        calloutCardRect.sizeDelta = new Vector2(680f, 320f);

        var cVlg = calloutFace.gameObject.AddComponent<VerticalLayoutGroup>();
        cVlg.padding = new RectOffset(28, 28, 24, 24);
        cVlg.spacing = 12f;
        cVlg.childControlWidth = true;
        cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true;
        cVlg.childForceExpandHeight = false;

        GameObject topRow = H.CreateChild("HeaderRow", calloutFace, typeof(HorizontalLayoutGroup));
        var topHlg = topRow.GetComponent<HorizontalLayoutGroup>();
        topHlg.spacing = 12f;
        topHlg.childAlignment = TextAnchor.MiddleLeft;
        topHlg.childControlWidth = true;
        topHlg.childControlHeight = true;
        topHlg.childForceExpandWidth = false;
        topHlg.childForceExpandHeight = false;

        GameObject dotObj = H.CreateChild("Dot", topRow.transform, typeof(Image), typeof(LayoutElement));
        var dotLe = dotObj.GetComponent<LayoutElement>();
        dotLe.minWidth = 22f;
        dotLe.minHeight = 22f;
        dotLe.preferredWidth = 22f;
        dotLe.preferredHeight = 22f;
        var dotImg = dotObj.GetComponent<Image>();
        dotImg.sprite = theme.circleSprite;
        dotImg.color = theme.moss;
        dotImg.raycastTarget = false;

        var titleTmp = H.CreateLabel("Title", topRow.transform, theme.fontBold, theme.headingSize, theme.chestnut, TextAlignmentOptions.Left, "Cotyledons");
        titleTmp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject badgeObj = H.CreateChild("ProgressBadge", topRow.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var badgeBg = badgeObj.GetComponent<Image>();
        badgeBg.sprite = theme.pillSprite;
        badgeBg.type = Image.Type.Sliced;
        badgeBg.color = theme.mossWash;
        badgeBg.raycastTarget = false;
        var badgeHlg = badgeObj.GetComponent<HorizontalLayoutGroup>();
        badgeHlg.padding = new RectOffset(16, 16, 6, 6);
        var badgeCsf = badgeObj.GetComponent<ContentSizeFitter>();
        badgeCsf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        badgeCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var badgeTmp = H.CreateLabel("Label", badgeObj.transform, theme.fontBold, theme.captionSize, theme.mossDark, TextAlignmentOptions.Center, "Parts (1/5)", false);

        UIButtonVisual closeBtn = H.CreateBorderlessIconButton("CloseBtn", topRow.transform, theme, theme.umber, theme.iconClose, 96f);
        var bodyTmp = H.CreateLabel("Body", calloutFace, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.TopLeft, string.Empty);

        // Hidden legacy compatibility stubs so PlantHotspotsView has zero null references
        GameObject stubRoot = H.CreateChild("LegacyStubs", layer.transform, typeof(RectTransform), typeof(CompactZoomPillView));
        stubRoot.SetActive(false);
        UIButtonVisual stubToggleBtn = H.CreateBorderlessIconButton("StubToggle", stubRoot.transform, theme, theme.slateBlue, theme.iconHotspot, 96f);
        var stubZoom = stubRoot.GetComponent<CompactZoomPillView>();

        callout.SetActive(false);
        var hotspots = layer.GetComponent<PlantHotspotsView>();
        hotspots.Wire(
            coord,
            viewport,
            stubZoom,
            pinsContainer,
            pins,
            stubRoot,
            stubToggleBtn,
            callout,
            dotImg,
            titleTmp,
            badgeTmp,
            bodyTmp,
            closeBtn,
            Array.Empty<RectTransform>());
    }

    public static void BuildScanOverlay(Transform safe, PlantARHudCoordinator coord, UITheme theme)
    {
        GameObject screen = H.CreateChild("ScanOverlay", safe, typeof(RectTransform));
        H.StretchFull(screen.GetComponent<RectTransform>());

        // Unbranded Chestnut 4-corner framing reticle
        GameObject reticleObj = H.CreateChild("FramingReticle", screen.transform, typeof(RectTransform), typeof(CanvasGroup));
        var reticleRect = reticleObj.GetComponent<RectTransform>();
        reticleRect.anchorMin = new Vector2(0.5f, 0.56f);
        reticleRect.anchorMax = new Vector2(0.5f, 0.56f);
        reticleRect.sizeDelta = new Vector2(720f, 720f);
        var reticleGroup = reticleObj.GetComponent<CanvasGroup>();

        CreateCornerBracket(reticleObj.transform, theme, new Vector2(0f, 1f), 1f, 1f);
        CreateCornerBracket(reticleObj.transform, theme, new Vector2(1f, 1f), -1f, 1f);
        CreateCornerBracket(reticleObj.transform, theme, new Vector2(0f, 0f), 1f, -1f);
        CreateCornerBracket(reticleObj.transform, theme, new Vector2(1f, 0f), -1f, -1f);

        // Top-right persistent Honey Help FAB (rounded square, Honey Tint fill, Honey Gold border/lip, Honey Dark icon)
        UIButtonVisual helpBtn = H.CreateRoundedFab("HelpBtn", screen.transform, theme, theme.honeyTint, theme.honeyGold, theme.honeyDark, theme.iconHelp, 108f);
        var helpRect = helpBtn.GetComponent<RectTransform>();
        helpRect.anchorMin = new Vector2(1f, 1f);
        helpRect.anchorMax = new Vector2(1f, 1f);
        helpRect.pivot = new Vector2(1f, 1f);
        helpRect.anchoredPosition = new Vector2(-28f, -24f);

        // Bottom Idle Ivory Prompt Card above BottomTabBar
        GameObject idleCard = H.CreateStickerCard("IdlePromptCard", screen.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform idleFace, out _);
        var idleRect = idleCard.GetComponent<RectTransform>();
        idleRect.anchorMin = new Vector2(0.5f, 0f);
        idleRect.anchorMax = new Vector2(0.5f, 0f);
        idleRect.pivot = new Vector2(0.5f, 0f);
        idleRect.anchoredPosition = new Vector2(0f, 184f);
        idleRect.sizeDelta = new Vector2(960f, 136f);
        H.AttachScaled(idleCard, UIScaleRole.BottomDockAboveTabBar, 4f);
        var idleTmp = H.CreateLabel("Label", idleFace, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Center, "Point camera at mung bean marker card");
        H.StretchFull(idleTmp.rectTransform, 28f, 12f, 28f, 12f);

        // Optional Sand Wash Detecting Pill
        GameObject detectPill = H.CreateStickerCard("DetectingPill", screen.transform, theme, theme.sandWash, theme.caramel, theme.caramel, out RectTransform detFace, out _);
        var detRect = detectPill.GetComponent<RectTransform>();
        detRect.anchorMin = new Vector2(0.5f, 0f);
        detRect.anchorMax = new Vector2(0.5f, 0f);
        detRect.pivot = new Vector2(0.5f, 0f);
        detRect.anchoredPosition = new Vector2(0f, 184f);
        detRect.sizeDelta = new Vector2(720f, 112f);
        H.AttachScaled(detectPill, UIScaleRole.BottomDockAboveTabBar, 4f);
        var detHlg = detFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        detHlg.padding = new RectOffset(28, 28, 12, 12);
        detHlg.spacing = 16f;
        detHlg.childAlignment = TextAnchor.MiddleCenter;
        detHlg.childControlWidth = true;
        detHlg.childControlHeight = true;
        detHlg.childForceExpandWidth = false;
        detHlg.childForceExpandHeight = false;

        GameObject pulseObj = H.CreateChild("PulseDot", detFace, typeof(Image), typeof(LayoutElement));
        var pulseLe = pulseObj.GetComponent<LayoutElement>();
        pulseLe.minWidth = 22f;
        pulseLe.minHeight = 22f;
        pulseLe.preferredWidth = 22f;
        pulseLe.preferredHeight = 22f;
        var pulseImg = pulseObj.GetComponent<Image>();
        pulseImg.sprite = theme.circleSprite;
        pulseImg.color = theme.moss;
        pulseImg.raycastTarget = false;
        var detTmp = H.CreateLabel("Label", detFace, theme.fontBold, theme.labelSize, theme.chestnut, TextAlignmentOptions.Center, "Detecting mung bean marker...");
        detectPill.SetActive(false);

        H.AddViewHost<EarthScanOverlayView>(screen).Wire(
            coord,
            screen,
            reticleGroup,
            idleCard,
            idleTmp,
            detectPill,
            pulseObj.GetComponent<RectTransform>(),
            detTmp,
            helpBtn);
    }

    public static void BuildActiveARHud(
        Transform safe,
        PlantARHudCoordinator coord,
        UITheme theme,
        out ActiveARHudView hudView,
        out RectTransform topBarRect,
        out RectTransform bottomStackRect)
    {
        GameObject root = H.CreateChild("ActiveARHud", safe, typeof(RectTransform));
        H.StretchFull(root.GetComponent<RectTransform>());
        hudView = H.AddViewHost<ActiveARHudView>(root);

        // 1. Top Bar (Status Pill Left + Help FAB Right)
        GameObject topBar = H.CreateChild("TopBar", root.transform, typeof(RectTransform));
        topBarRect = topBar.GetComponent<RectTransform>();
        topBarRect.anchorMin = new Vector2(0f, 1f);
        topBarRect.anchorMax = new Vector2(1f, 1f);
        topBarRect.pivot = new Vector2(0.5f, 1f);
        topBarRect.anchoredPosition = new Vector2(0f, -20f);
        topBarRect.sizeDelta = new Vector2(-56f, 104f);

        GameObject statusPill = H.CreateStickerCard("StatusPill", topBar.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform statusFace, out _);
        var stRect = statusPill.GetComponent<RectTransform>();
        stRect.anchorMin = new Vector2(0f, 0.5f);
        stRect.anchorMax = new Vector2(0f, 0.5f);
        stRect.pivot = new Vector2(0f, 0.5f);
        stRect.anchoredPosition = Vector2.zero;
        stRect.sizeDelta = new Vector2(460f, 88f);
        var stHlg = statusFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        stHlg.padding = new RectOffset(24, 24, 10, 10);
        stHlg.spacing = 14f;
        stHlg.childAlignment = TextAnchor.MiddleLeft;
        stHlg.childControlWidth = true;
        stHlg.childControlHeight = true;
        stHlg.childForceExpandWidth = false;
        stHlg.childForceExpandHeight = false;

        GameObject dotObj = H.CreateChild("StatusDot", statusFace, typeof(Image), typeof(LayoutElement));
        var dotLe = dotObj.GetComponent<LayoutElement>();
        dotLe.minWidth = 20f;
        dotLe.minHeight = 20f;
        dotLe.preferredWidth = 20f;
        dotLe.preferredHeight = 20f;
        var dotImg = dotObj.GetComponent<Image>();
        dotImg.sprite = theme.circleSprite;
        dotImg.color = theme.moss;
        dotImg.raycastTarget = false;
        var statusTmp = H.CreateLabel("StatusLabel", statusFace, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Marker detected", false);

        UIButtonVisual helpBtn = H.CreateRoundedFab("HelpBtn", topBar.transform, theme, theme.honeyTint, theme.honeyGold, theme.honeyDark, theme.iconHelp, 108f);
        var helpR = helpBtn.GetComponent<RectTransform>();
        helpR.anchorMin = new Vector2(1f, 0.5f);
        helpR.anchorMax = new Vector2(1f, 0.5f);
        helpR.pivot = new Vector2(1f, 0.5f);
        helpR.anchoredPosition = Vector2.zero;

        // 2. Right-Edge FAB Column (Parts, Zoom + Anchored Drawer, Conditions — rounded squares)
        GameObject fabCol = H.CreateChild("RightFabColumn", root.transform, typeof(RectTransform), typeof(VerticalLayoutGroup));
        var fabColRect = fabCol.GetComponent<RectTransform>();
        fabColRect.anchorMin = new Vector2(1f, 0.56f);
        fabColRect.anchorMax = new Vector2(1f, 0.56f);
        fabColRect.pivot = new Vector2(1f, 0.5f);
        fabColRect.anchoredPosition = new Vector2(-24f, 0f);
        fabColRect.sizeDelta = new Vector2(116f, 412f);
        var fabVlg = fabCol.GetComponent<VerticalLayoutGroup>();
        fabVlg.spacing = 24f;
        fabVlg.childAlignment = TextAnchor.MiddleCenter;
        fabVlg.childControlWidth = false;
        fabVlg.childControlHeight = false;

        UIButtonVisual partsFab = H.CreateRoundedFab("PartsFab", fabCol.transform, theme, theme.mossWash, theme.moss, theme.mossDark, theme.iconPartsStack, 108f, withBadge: true);
        partsFab.ConfigureColors(theme.mossWash, theme.mossDark, theme.moss, Color.white, theme.moss);
        UIAttentionRing partsRing = H.AttachAttentionRing(partsFab, theme, theme.moss, rounded: true);

        UIButtonVisual zoomFab = H.CreateRoundedFab("ZoomFab", fabCol.transform, theme, theme.slateBlueTint, theme.slateBlue, theme.slateBlueDark, theme.iconZoomPlus, 108f);
        zoomFab.ConfigureColors(theme.slateBlueTint, theme.slateBlueDark, theme.slateBlue, Color.white, theme.slateBlue);

        UIButtonVisual condFab = H.CreateRoundedFab("ConditionsFab", fabCol.transform, theme, theme.siennaTint, theme.sienna, theme.siennaDark, theme.iconSliders, 108f);
        condFab.ConfigureColors(theme.siennaTint, theme.siennaDark, theme.sienna, Color.white, theme.sienna);

        // Stationary-thumb Zoom drawer: centred on the Zoom FAB; ActiveARHudView shifts it every frame so the
        // slider handle (a 104 uPx FAB twin) stays exactly over the FAB regardless of zoomScale.
        GameObject zoomDrawer = H.CreateStickerCard("ZoomDrawer", fabCol.transform, theme, theme.ivory, theme.slateBlue, theme.slateBlue, out RectTransform zFace, out _);
        var zLayout = zoomDrawer.AddComponent<LayoutElement>();
        zLayout.ignoreLayout = true;
        var zRect = zoomDrawer.GetComponent<RectTransform>();
        zRect.anchorMin = new Vector2(0.5f, 0.5f);
        zRect.anchorMax = new Vector2(0.5f, 0.5f);
        zRect.pivot = new Vector2(0.5f, 0.5f);
        zRect.anchoredPosition = Vector2.zero;
        zRect.sizeDelta = new Vector2(148f, 530f);
        var zGroup = zoomDrawer.AddComponent<CanvasGroup>();

        var zVlg = zFace.gameObject.AddComponent<VerticalLayoutGroup>();
        zVlg.padding = new RectOffset(14, 14, 16, 16);
        zVlg.spacing = 8f;
        zVlg.childAlignment = TextAnchor.MiddleCenter;
        zVlg.childControlWidth = true;
        zVlg.childControlHeight = true;
        zVlg.childForceExpandWidth = true;
        zVlg.childForceExpandHeight = false;

        GameObject readoutPill = H.CreateChild("ReadoutPill", zFace, typeof(Image), typeof(HorizontalLayoutGroup));
        var rpImg = readoutPill.GetComponent<Image>();
        rpImg.sprite = theme.pillSprite;
        rpImg.type = Image.Type.Sliced;
        rpImg.color = theme.darkRoast;
        rpImg.raycastTarget = false;
        var rpHlg = readoutPill.GetComponent<HorizontalLayoutGroup>();
        rpHlg.padding = new RectOffset(12, 12, 6, 6);
        rpHlg.childAlignment = TextAnchor.MiddleCenter;
        GameObject rpBorder = H.CreateChild("Border", readoutPill.transform, typeof(Image), typeof(LayoutElement));
        rpBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        H.StretchFull(rpBorder.GetComponent<RectTransform>());
        var rpbImg = rpBorder.GetComponent<Image>();
        rpbImg.sprite = theme.cardOutlineSprite;
        rpbImg.type = Image.Type.Sliced;
        rpbImg.color = theme.caramel;
        rpbImg.raycastTarget = false;

        var zoomReadout = H.CreateLabel("Readout", readoutPill.transform, theme.fontBold, theme.captionSize, theme.ivory, TextAlignmentOptions.Center, "1.5×", false);
        var zoomMax = H.CreateLabel("MaxLabel", zFace, theme.fontSemiBold, 24f, theme.umber, TextAlignmentOptions.Center, "3.0×", false);
        Slider zoomSlider = H.CreateNotchedSlider("ZoomSlider", zFace, theme, vertical: true, 1f, 3f, false, 3, theme.slateBlue, out Image zThumbBg, out Image zThumbBorder, out Image zThumbIcon);
        // Handle = twin of the Zoom FAB (104 uPx, Slate-Blue face, white [zoom+] glyph) so it can sit exactly over it.
        var zHandle = zoomSlider.handleRect;
        zHandle.sizeDelta = new Vector2(104f, 104f);
        zThumbBg.color = theme.slateBlue;
        zThumbBorder.color = theme.slateBlueDark;
        zThumbIcon.color = Color.white;
        zThumbIcon.rectTransform.sizeDelta = new Vector2(44f, 44f);
        zoomSlider.GetComponent<LayoutElement>().flexibleHeight = 1f;
        var zoomMin = H.CreateLabel("MinLabel", zFace, theme.fontSemiBold, 24f, theme.umber, TextAlignmentOptions.Center, "1.0×", false);
        zoomDrawer.SetActive(false);

        // 3. Bottom HUD Stack (above BottomTabBar 148px)
        GameObject bottomStack = H.CreateChild("BottomHudStack", root.transform, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        bottomStackRect = bottomStack.GetComponent<RectTransform>();
        bottomStackRect.anchorMin = new Vector2(0f, 0f);
        bottomStackRect.anchorMax = new Vector2(1f, 0f);
        bottomStackRect.pivot = new Vector2(0.5f, 0f);
        bottomStackRect.anchoredPosition = new Vector2(0f, 148f);
        bottomStackRect.sizeDelta = new Vector2(-48f, 440f);
        H.AttachScaled(bottomStack, UIScaleRole.BottomDockAboveTabBar, 1f);
        var stackVlg = bottomStack.GetComponent<VerticalLayoutGroup>();
        stackVlg.spacing = 14f;
        stackVlg.childAlignment = TextAnchor.LowerCenter;
        stackVlg.childControlWidth = true;
        stackVlg.childControlHeight = true;
        stackVlg.childForceExpandWidth = true;
        stackVlg.childForceExpandHeight = false;
        bottomStack.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 3a. Narration Accordion Card (Expanded by Default)
        GameObject narCard = H.CreateStickerCard("NarrationCard", bottomStack.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform narFace, out _);
        var narVlg = narFace.gameObject.AddComponent<VerticalLayoutGroup>();
        narVlg.padding = new RectOffset(24, 24, 16, 16);
        narVlg.spacing = 10f;
        narVlg.childControlWidth = true;
        narVlg.childControlHeight = true;
        narVlg.childForceExpandWidth = true;
        narVlg.childForceExpandHeight = false;

        GameObject narHead = H.CreateChild("HeaderBtn", narFace, typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        narHead.GetComponent<Image>().color = Color.clear;
        H.ConfigureNoNavButton(narHead.GetComponent<Button>(), narHead.GetComponent<Image>());
        narHead.GetComponent<LayoutElement>().minHeight = 60f;
        var nhHlg = narHead.GetComponent<HorizontalLayoutGroup>();
        nhHlg.spacing = 14f;
        nhHlg.childAlignment = TextAnchor.MiddleLeft;
        nhHlg.childControlWidth = true;
        nhHlg.childControlHeight = true;
        nhHlg.childForceExpandWidth = false;
        nhHlg.childForceExpandHeight = false;

        var dayPillBg = H.CreateChild("DayPill", narHead.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var dpImg = dayPillBg.GetComponent<Image>();
        dpImg.sprite = theme.pillSprite;
        dpImg.type = Image.Type.Sliced;
        dpImg.color = theme.sandWash;
        dpImg.raycastTarget = false;
        dayPillBg.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(18, 18, 8, 8);
        dayPillBg.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        dayPillBg.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var narDayLabel = H.CreateLabel("DayLabel", dayPillBg.transform, theme.fontBold, theme.captionSize, theme.chestnut, TextAlignmentOptions.Center, "Day 0", false);

        var narWaterIcon = CreateSmallGlyph("WaterGlyph", narHead.transform, theme.iconWaterDrop, theme.slateBlue, 34f);
        var narLightIcon = CreateSmallGlyph("LightGlyph", narHead.transform, theme.iconSun, theme.honeyGold, 34f);
        var spacer = H.CreateChild("Spacer", narHead.transform, typeof(LayoutElement));
        spacer.GetComponent<LayoutElement>().flexibleWidth = 1f;
        var narChevron = CreateSmallGlyph("Chevron", narHead.transform, theme.iconChevronDown, theme.umber, 34f);

        GameObject narBody = H.CreateChild("Body", narFace, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        var narBodyLayout = narBody.GetComponent<LayoutElement>();
        narBodyLayout.preferredHeight = 148f;
        var narBodyGroup = narBody.GetComponent<CanvasGroup>();
        var nbVlg = narBody.GetComponent<VerticalLayoutGroup>();
        nbVlg.spacing = 6f;
        nbVlg.childControlWidth = true;
        nbVlg.childControlHeight = true;
        nbVlg.childForceExpandWidth = true;
        nbVlg.childForceExpandHeight = false;
        var narTitle = H.CreateLabel("StageTitle", narBody.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "Day 0 · Seed Hydration");
        var narDesc = H.CreateLabel("StageDesc", narBody.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, string.Empty);

        // 3b. Playback Bar
        GameObject playCard = H.CreateStickerCard("PlaybackBar", bottomStack.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform playFace, out _);
        var pHlg = playFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        pHlg.padding = new RectOffset(20, 20, 14, 14);
        pHlg.spacing = 16f;
        pHlg.childAlignment = TextAnchor.MiddleCenter;
        pHlg.childControlWidth = true;
        pHlg.childControlHeight = true;
        pHlg.childForceExpandWidth = false;
        pHlg.childForceExpandHeight = false;

        UIButtonVisual playBtn = H.CreateRoundedFab("PlayPauseBtn", playFace, theme, theme.chestnut, theme.walnut, Color.white, theme.iconPlay, 96f, borderColor: theme.chestnut);

        GameObject sliderWrap = H.CreateChild("TimelineWrap", playFace, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        sliderWrap.GetComponent<LayoutElement>().flexibleWidth = 1f;
        var swVlg = sliderWrap.GetComponent<VerticalLayoutGroup>();
        swVlg.spacing = 2f;
        swVlg.childControlWidth = true;
        swVlg.childControlHeight = true;
        swVlg.childForceExpandWidth = true;
        swVlg.childForceExpandHeight = false;

        Slider timelineSlider = H.CreateNotchedSlider("TimelineSlider", sliderWrap.transform, theme, vertical: false, 0f, 1f, false, 5, theme.chestnut, out _, out _, out _);
        timelineSlider.GetComponent<LayoutElement>().minHeight = 56f;
        timelineSlider.GetComponent<LayoutElement>().preferredHeight = 56f;

        GameObject notchLabels = H.CreateChild("DayNotches", sliderWrap.transform, typeof(HorizontalLayoutGroup));
        var nlHlg = notchLabels.GetComponent<HorizontalLayoutGroup>();
        nlHlg.padding = new RectOffset(24, 24, 0, 0);
        nlHlg.childControlWidth = true;
        nlHlg.childControlHeight = true;
        nlHlg.childForceExpandWidth = true;
        nlHlg.childForceExpandHeight = false;
        var dayUnitTmp = H.CreateLabel("DayUnit", notchLabels.transform, theme.fontSemiBold, 22f, theme.umber, TextAlignmentOptions.Left, "Day", false);
        for (int d = 0; d <= 4; d++)
            H.CreateLabel($"D{d}", notchLabels.transform, theme.fontBold, 22f, theme.umber, TextAlignmentOptions.Center, d.ToString(), false);

        UIButtonVisual speedBtn = H.CreateStickerButton("SpeedBtn", playFace, theme, theme.mossWash, theme.moss, theme.mossDark, "1×", null, 112f, 96f, borderColor: theme.moss);

        // 3c. Inline Save-Ready Prompt Banner
        GameObject saveReadyBanner = H.CreateChild("SaveReadyBanner", bottomStack.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        saveReadyBanner.GetComponent<LayoutElement>().minHeight = 64f;
        var srbBg = saveReadyBanner.GetComponent<Image>();
        srbBg.sprite = theme.pillSprite;
        srbBg.type = Image.Type.Sliced;
        srbBg.color = theme.sandWash;
        srbBg.raycastTarget = false;
        var srbHlg = saveReadyBanner.GetComponent<HorizontalLayoutGroup>();
        srbHlg.padding = new RectOffset(24, 24, 10, 10);
        srbHlg.spacing = 10f;
        srbHlg.childAlignment = TextAnchor.MiddleCenter;
        srbHlg.childControlWidth = true;
        srbHlg.childControlHeight = true;
        srbHlg.childForceExpandWidth = false;
        srbHlg.childForceExpandHeight = false;
        var readyPrefix = H.CreateLabel("Prefix", saveReadyBanner.transform, theme.fontBold, theme.captionSize, theme.chestnut, TextAlignmentOptions.Center, "New condition ready! Tap", false);
        CreateSmallGlyph("CamGlyph", saveReadyBanner.transform, theme.iconCamera, theme.chestnut, 32f);
        var readySuffix = H.CreateLabel("Suffix", saveReadyBanner.transform, theme.fontBold, theme.captionSize, theme.chestnut, TextAlignmentOptions.Center, "to collect.", false);
        saveReadyBanner.SetActive(false);

        // 3d. Save Bar (Far-left borderless Replay + centered Gallery / Camera Shutter / Hotspots Toggle)
        GameObject saveBar = H.CreateChild("SaveBar", bottomStack.transform, typeof(RectTransform), typeof(LayoutElement));
        saveBar.GetComponent<LayoutElement>().minHeight = 112f;
        saveBar.GetComponent<LayoutElement>().preferredHeight = 112f;

        UIButtonVisual replayBtn = H.CreateBorderlessIconButton("ReplayBtn", saveBar.transform, theme, theme.chestnut, theme.iconReplay, 96f);
        var repRect = replayBtn.GetComponent<RectTransform>();
        repRect.anchorMin = new Vector2(0f, 0.5f);
        repRect.anchorMax = new Vector2(0f, 0.5f);
        repRect.pivot = new Vector2(0f, 0.5f);
        repRect.anchoredPosition = new Vector2(8f, 0f);

        GameObject centerGroup = H.CreateChild("CenterActions", saveBar.transform, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var cgRect = centerGroup.GetComponent<RectTransform>();
        cgRect.anchorMin = new Vector2(0.5f, 0.5f);
        cgRect.anchorMax = new Vector2(0.5f, 0.5f);
        cgRect.pivot = new Vector2(0.5f, 0.5f);
        cgRect.sizeDelta = new Vector2(420f, 112f);
        var cgHlg = centerGroup.GetComponent<HorizontalLayoutGroup>();
        cgHlg.spacing = 40f;
        cgHlg.childAlignment = TextAnchor.MiddleCenter;
        cgHlg.childControlWidth = false;
        cgHlg.childControlHeight = false;

        UIButtonVisual galleryBtn = H.CreateBorderlessIconButton("GalleryBtn", centerGroup.transform, theme, theme.honeyDark, theme.iconGallery, 96f, withBadge: true);
        UIButtonVisual saveSnapBtn = H.CreateRoundFab("SaveSnapBtn", centerGroup.transform, theme, theme.chestnut, theme.walnut, Color.white, theme.iconCamera, 112f, withBadge: true);
        H.MakeFabRounded(saveSnapBtn, theme);   // 12px (44 uPx) rounded square, not a pure circle
        UIAttentionRing saveRing = H.AttachAttentionRing(saveSnapBtn, theme, theme.chestnut, rounded: true);
        UIButtonVisual hotspotsBtn = H.CreateBorderlessIconButton("HotspotsBtn", centerGroup.transform, theme, theme.slateBlue, theme.iconHotspot, 96f);

        // Snap Fly Ghost for Collect Animation: ivory frame + captured camera/UI thumbnail
        GameObject flyGhost = H.CreateChild("SnapFlyGhost", root.transform, typeof(Image), typeof(CanvasGroup));
        var fgRect = flyGhost.GetComponent<RectTransform>();
        fgRect.sizeDelta = new Vector2(240f, 240f);
        var fgImg = flyGhost.GetComponent<Image>();
        fgImg.sprite = theme.cardSprite;
        fgImg.type = Image.Type.Sliced;
        fgImg.color = theme.ivory;
        fgImg.raycastTarget = false;
        CreateSmallGlyph("GhostCam", flyGhost.transform, theme.iconCamera, theme.chestnut, 72f).rectTransform.anchoredPosition = Vector2.zero;
        var thumbObj = H.CreateChild("Thumbnail", flyGhost.transform, typeof(RawImage));
        H.StretchFull(thumbObj.GetComponent<RectTransform>(), 10f, 10f, 10f, 10f);
        var thumbRaw = thumbObj.GetComponent<RawImage>();
        thumbRaw.raycastTarget = false;
        thumbRaw.enabled = false;
        flyGhost.SetActive(false);

        // Warm Ivory full-screen flash (snapFlashOut 0.16s); always last sibling so it overlays the whole HUD.
        GameObject flash = H.CreateChild("SnapFlash", root.transform, typeof(Image));
        H.StretchFull(flash.GetComponent<RectTransform>());
        var flashImg = flash.GetComponent<Image>();
        Color flashColor = theme.ivory;
        flashColor.a = 0f;
        flashImg.color = flashColor;
        flashImg.raycastTarget = false;
        flash.SetActive(false);

        hudView.Wire(
            coord,
            null,
            root,
            dotImg,
            dotObj.GetComponent<RectTransform>(),
            statusTmp,
            helpBtn,
            partsFab,
            zoomFab,
            zoomDrawer,
            zRect,
            zGroup,
            zoomSlider,
            zoomReadout,
            zoomMax,
            zoomMin,
            condFab,
            narHead.GetComponent<Button>(),
            narDayLabel,
            narWaterIcon,
            narLightIcon,
            narChevron.rectTransform,
            narBodyLayout,
            narBodyGroup,
            narTitle,
            narDesc,
            playBtn,
            timelineSlider,
            dayUnitTmp,
            speedBtn,
            saveReadyBanner,
            readyPrefix,
            readySuffix,
            replayBtn,
            galleryBtn,
            saveSnapBtn,
            saveSnapBtn.GetComponent<RectTransform>(),
            hotspotsBtn,
            fgRect,
            flyGhost.GetComponent<CanvasGroup>(),
            thumbRaw,
            flashImg,
            partsRing,
            saveRing);
    }

    public static void BuildPartsSheet(Transform safe, PlantARHudCoordinator coord, UITheme theme)
    {
        GameObject sheetRoot = H.CreateChild("PartsSheetModal", safe, typeof(RectTransform));
        H.StretchFull(sheetRoot.GetComponent<RectTransform>());

        GameObject backdrop = H.CreateChild("Backdrop", sheetRoot.transform, typeof(Image), typeof(Button));
        H.StretchFull(backdrop.GetComponent<RectTransform>());
        backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
        H.ConfigureNoNavButton(backdrop.GetComponent<Button>(), backdrop.GetComponent<Image>());

        GameObject card = H.CreateStickerCard("SheetCard", sheetRoot.transform, theme, theme.ivory, theme.chestnut, theme.chestnut, out RectTransform faceRect, out _);
        var cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(1f, 0.60f);
        cardRect.anchorMax = new Vector2(1f, 0.60f);
        cardRect.pivot = new Vector2(1f, 0.5f);
        cardRect.anchoredPosition = new Vector2(-148f, 0f);
        cardRect.sizeDelta = new Vector2(820f, 920f);
        var cardGroup = card.AddComponent<CanvasGroup>();

        // Triangle connector pointing toward Parts FAB
        GameObject pointer = H.CreateChild("FabConnector", card.transform, typeof(Image), typeof(LayoutElement));
        pointer.GetComponent<LayoutElement>().ignoreLayout = true;
        var pRect = pointer.GetComponent<RectTransform>();
        pRect.anchorMin = new Vector2(1f, 0.72f);
        pRect.anchorMax = new Vector2(1f, 0.72f);
        pRect.pivot = new Vector2(0f, 0.5f);
        pRect.anchoredPosition = new Vector2(-2f, 0f);
        pRect.sizeDelta = new Vector2(28f, 36f);
        var pImg = pointer.GetComponent<Image>();
        pImg.sprite = theme.triangleRightSprite;
        pImg.color = theme.ivory;
        pImg.raycastTarget = false;

        var vlg = faceRect.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 24, 24);
        vlg.spacing = 14f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var titleTmp = H.CreateLabel("Title", faceRect, theme.fontDisplay, theme.headingSize, theme.chestnut, TextAlignmentOptions.Left, "Parts (0/5)", false);

        string[] ids = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
        var rows = new PartsSheetView.PartRowRefs[5];
        for (int i = 0; i < 5; i++)
        {
            GameObject rObj = H.CreateStickerCard($"PartRow_{ids[i]}", faceRect, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform rFace, out Image rBorder, 4f);
            var rVlg = rFace.gameObject.AddComponent<VerticalLayoutGroup>();
            rVlg.padding = new RectOffset(20, 20, 14, 14);
            rVlg.spacing = 8f;
            rVlg.childControlWidth = true;
            rVlg.childControlHeight = true;
            rVlg.childForceExpandWidth = true;
            rVlg.childForceExpandHeight = false;

            GameObject hdr = H.CreateChild("Header", rFace, typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            hdr.GetComponent<Image>().color = Color.clear;
            H.ConfigureNoNavButton(hdr.GetComponent<Button>(), hdr.GetComponent<Image>());
            hdr.GetComponent<LayoutElement>().minHeight = 64f;
            var hHlg = hdr.GetComponent<HorizontalLayoutGroup>();
            hHlg.spacing = 14f;
            hHlg.childAlignment = TextAnchor.MiddleLeft;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;
            hHlg.childForceExpandHeight = false;

            var glyph = CreateSmallGlyph("Glyph", hdr.transform, theme.iconLock, theme.mutedStone, 32f);
            var rTitle = H.CreateLabel("PartTitle", hdr.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "Undiscovered Part", false);
            rTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var chev = CreateSmallGlyph("Chevron", hdr.transform, theme.iconChevronDown, theme.umber, 28f);

            GameObject descObj = H.CreateChild("Description", rFace, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup));
            var descLe = descObj.GetComponent<LayoutElement>();
            descLe.preferredHeight = 0f;
            var descGroup = descObj.GetComponent<CanvasGroup>();
            var descTmp = H.CreateLabel("Text", descObj.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.TopLeft, string.Empty);
            H.StretchFull(descTmp.rectTransform);

            rows[i] = new PartsSheetView.PartRowRefs
            {
                partId = ids[i],
                root = rObj,
                background = rFace.GetComponent<Image>(),
                border = rBorder,
                indicatorIcon = glyph,
                titleLabel = rTitle,
                chevronRect = chev.rectTransform,
                headerButton = hdr.GetComponent<Button>(),
                descLayout = descLe,
                descGroup = descGroup,
                descLabel = descTmp,
                collapsedHeight = 0f,
                expandedHeight = 132f
            };
        }

        sheetRoot.SetActive(false);
        H.AddViewHost<PartsSheetView>(sheetRoot).Wire(coord, sheetRoot, backdrop.GetComponent<Button>(), cardRect, cardGroup, titleTmp, rows);
    }

    public static void BuildConditionSheet(
        Transform safe,
        PlantARHudCoordinator coord,
        ActiveARHudView activeHud,
        UITheme theme,
        out EarthConditionSheetView condView)
    {
        GameObject sheetRoot = H.CreateChild("ConditionSheetModal", safe, typeof(RectTransform));
        H.StretchFull(sheetRoot.GetComponent<RectTransform>());
        condView = H.AddViewHost<EarthConditionSheetView>(sheetRoot);

        GameObject backdrop = H.CreateChild("Backdrop", sheetRoot.transform, typeof(Image), typeof(Button));
        H.StretchFull(backdrop.GetComponent<RectTransform>());
        backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.01f);
        H.ConfigureNoNavButton(backdrop.GetComponent<Button>(), backdrop.GetComponent<Image>());

        GameObject card = H.CreateStickerCard("SheetCard", sheetRoot.transform, theme, theme.ivory, theme.chestnut, theme.chestnut, out RectTransform faceRect, out _);
        var cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(1f, 0.44f);
        cardRect.anchorMax = new Vector2(1f, 0.44f);
        cardRect.pivot = new Vector2(1f, 0.5f);
        cardRect.anchoredPosition = new Vector2(-148f, 0f);
        cardRect.sizeDelta = new Vector2(820f, 680f);
        var cardGroup = card.AddComponent<CanvasGroup>();

        GameObject pointer = H.CreateChild("FabConnector", card.transform, typeof(Image), typeof(LayoutElement));
        pointer.GetComponent<LayoutElement>().ignoreLayout = true;
        var pRect = pointer.GetComponent<RectTransform>();
        pRect.anchorMin = new Vector2(1f, 0.30f);
        pRect.anchorMax = new Vector2(1f, 0.30f);
        pRect.pivot = new Vector2(0f, 0.5f);
        pRect.anchoredPosition = new Vector2(-2f, 0f);
        pRect.sizeDelta = new Vector2(28f, 36f);
        var pImg = pointer.GetComponent<Image>();
        pImg.sprite = theme.triangleRightSprite;
        pImg.color = theme.ivory;
        pImg.raycastTarget = false;

        var vlg = faceRect.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 24, 24);
        vlg.spacing = 16f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        H.CreateLabel("Title", faceRect, theme.fontDisplay, theme.headingSize, theme.chestnut, TextAlignmentOptions.Left, "Conditions", false);
        var noticeTmp = H.CreateLabel("ResetNotice", faceRect, theme.fontSemiBold, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "Changing resets timeline to Day 0.");
        var waterStatus = H.CreateLabel("WaterStatus", faceRect, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "Water: Adequate");
        Slider waterSlider = H.CreateNotchedSlider("WaterSlider", faceRect, theme, vertical: false, 0f, 2f, true, 3, theme.slateBlue, out Image wBg, out Image wBorder, out Image wIcon);

        var lightStatus = H.CreateLabel("LightStatus", faceRect, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "Light: Adequate");
        Slider lightSlider = H.CreateNotchedSlider("LightSlider", faceRect, theme, vertical: false, 0f, 1f, true, 2, theme.honeyGold, out Image lBg, out Image lBorder, out Image lIcon);

        GameObject btnRow = H.CreateChild("ActionsRow", faceRect, typeof(HorizontalLayoutGroup));
        var bHlg = btnRow.GetComponent<HorizontalLayoutGroup>();
        bHlg.spacing = 18f;
        bHlg.childControlWidth = true;
        bHlg.childControlHeight = true;
        bHlg.childForceExpandWidth = true;
        bHlg.childForceExpandHeight = false;

        UIButtonVisual cancelBtn = H.CreateStickerButton("CancelBtn", btnRow.transform, theme, theme.ivory, theme.taupe, theme.moss, "Cancel", null, 96f, 96f, borderColor: theme.taupe);
        UIButtonVisual doneBtn = H.CreateStickerButton("DoneBtn", btnRow.transform, theme, theme.chestnut, theme.walnut, Color.white, "Done", null, 96f, 96f);

        sheetRoot.SetActive(false);
        condView.Wire(
            coord,
            sheetRoot,
            backdrop.GetComponent<Button>(),
            cardRect,
            cardGroup,
            noticeTmp,
            waterStatus,
            waterSlider,
            wBg,
            wBorder,
            wIcon,
            lightStatus,
            lightSlider,
            lBg,
            lBorder,
            lIcon,
            cancelBtn,
            doneBtn);

        if (activeHud != null)
        {
            var so = new SerializedObject(activeHud);
            so.FindProperty("conditionSheet").objectReferenceValue = condView;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    public static void BuildGalleryScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, out GalleryView galleryView)
    {
        GameObject root = H.CreateChild("GalleryScreen", safe, typeof(RectTransform), typeof(Image));
        H.StretchFull(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = theme.parchment;
        galleryView = H.AddViewHost<GalleryView>(root);

        var mainVlg = root.AddComponent<VerticalLayoutGroup>();
        mainVlg.padding = new RectOffset(28, 28, 24, 24);
        mainVlg.spacing = 20f;
        mainVlg.childControlWidth = true;
        mainVlg.childControlHeight = true;
        mainVlg.childForceExpandWidth = true;
        mainVlg.childForceExpandHeight = false;

        // Top Bar
        GameObject topBar = H.CreateChild("TopBar", root.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        topBar.GetComponent<LayoutElement>().minHeight = 96f;
        var tbHlg = topBar.GetComponent<HorizontalLayoutGroup>();
        tbHlg.spacing = 16f;
        tbHlg.childAlignment = TextAnchor.MiddleLeft;
        tbHlg.childControlWidth = true;
        tbHlg.childControlHeight = true;
        tbHlg.childForceExpandWidth = false;
        tbHlg.childForceExpandHeight = false;

        UIButtonVisual backBtn = H.CreateRoundedFab("BackBtn", topBar.transform, theme, theme.ivory, theme.taupe, theme.moss, theme.iconBack, 96f);
        var titleTmp = H.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Gallery", false);
        titleTmp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual editBtn = H.CreateStickerButton("EditBtn", topBar.transform, theme, theme.ivory, theme.taupe, theme.moss, "Edit...", null, 180f, 96f, borderColor: theme.taupe);
        H.CreateHeaderBottomDivider(topBar.transform, theme);

        // Compare Hint Row
        GameObject cmpBar = H.CreateChild("CompareRow", root.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        cmpBar.GetComponent<LayoutElement>().minHeight = 96f;
        var cbHlg = cmpBar.GetComponent<HorizontalLayoutGroup>();
        cbHlg.spacing = 16f;
        cbHlg.childAlignment = TextAnchor.MiddleLeft;
        cbHlg.childControlWidth = true;
        cbHlg.childControlHeight = true;
        cbHlg.childForceExpandWidth = false;
        cbHlg.childForceExpandHeight = false;

        var hintTmp = H.CreateLabel("Hint", cmpBar.transform, theme.fontSemiBold, theme.labelSize, theme.umber, TextAlignmentOptions.Left, "0/6 collected · Pick 2 to compare");
        hintTmp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual cmpBtn = H.CreateStickerButton("CompareBtn", cmpBar.transform, theme, theme.chestnut, theme.walnut, Color.white, "Compare", theme.iconCompare, 260f, 96f);

        // Delete Multi-Select Bar
        GameObject delBar = H.CreateChild("DeleteBar", root.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        delBar.GetComponent<LayoutElement>().minHeight = 96f;
        var dbHlg = delBar.GetComponent<HorizontalLayoutGroup>();
        dbHlg.spacing = 12f;
        dbHlg.childAlignment = TextAnchor.MiddleLeft;
        dbHlg.childControlWidth = true;
        dbHlg.childControlHeight = true;
        dbHlg.childForceExpandWidth = false;
        dbHlg.childForceExpandHeight = false;

        var delSelectedTmp = H.CreateLabel("SelectedCount", delBar.transform, theme.fontBold, theme.labelSize, theme.brickDark, TextAlignmentOptions.Left, "0 selected", false);
        delSelectedTmp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual cancelDelBtn = H.CreateStickerButton("CancelDeleteBtn", delBar.transform, theme, theme.ivory, theme.sandstoneLip, theme.espresso, "Cancel", null, 170f, 96f, borderColor: theme.sandstone);
        UIButtonVisual allNoneBtn = H.CreateStickerButton("AllNoneBtn", delBar.transform, theme, theme.sandWash, theme.caramel, theme.chestnut, "All", null, 130f, 96f);
        UIButtonVisual confirmDelBtn = H.CreateStickerButton("ConfirmDeleteBtn", delBar.transform, theme, theme.brickRed, theme.brickDark, Color.white, "Delete (0)", theme.iconTrash, 240f, 96f);
        delBar.SetActive(false);

        // 2x3 Grid Container
        GameObject gridObj = H.CreateChild("Grid", root.transform, typeof(GridLayoutGroup), typeof(LayoutElement));
        gridObj.GetComponent<LayoutElement>().flexibleHeight = 1f;
        var grid = gridObj.GetComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.cellSize = new Vector2(588f, 440f);
        grid.spacing = new Vector2(24f, 24f);
        grid.childAlignment = TextAnchor.UpperCenter;

        var slots = new GalleryView.GallerySlotRefs[GalleryView.SlotCount];
        for (int i = 0; i < GalleryView.SlotCount; i++)
        {
            GameObject slotCard = H.CreateStickerCard($"Slot_{i}", gridObj.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform sFace, out Image sBorder);
            var cg = slotCard.AddComponent<CanvasGroup>();
            var btn = slotCard.AddComponent<Button>();
            H.ConfigureNoNavButton(btn, sFace.GetComponent<Image>());
            var visual = slotCard.AddComponent<UIButtonVisual>();
            visual.Wire(btn, sFace.GetComponent<Image>(), sBorder, null, null, null, null, cg);
            visual.ConfigureColors(theme.ivory, theme.espresso, theme.sandWash, theme.chestnut, theme.sandstone);
            visual.WireSticker(sFace, slotCard.transform.Find("Lip").GetComponent<Image>(), UIButtonVisual.PressStyle.StickerLip, theme.sandstoneLip);
            var lp = slotCard.AddComponent<UILongPressTrigger>();

            GameObject pop = H.CreateChild("Populated", sFace, typeof(VerticalLayoutGroup));
            H.StretchFull(pop.GetComponent<RectTransform>(), 20f, 18f, 20f, 18f);
            var pVlg = pop.GetComponent<VerticalLayoutGroup>();
            pVlg.spacing = 10f;
            pVlg.childAlignment = TextAnchor.MiddleCenter;
            pVlg.childControlWidth = true;
            pVlg.childControlHeight = true;
            pVlg.childForceExpandWidth = false;
            pVlg.childForceExpandHeight = false;

            var leafHero = CreateSmallGlyph("LeafHero", pop.transform, theme.iconLeafHeroFilled, theme.moss, 88f);
            var shortCodeTmp = H.CreateLabel("ShortCode", pop.transform, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "AA", false);

            GameObject iconsRow = H.CreateChild("GlyphRow", pop.transform, typeof(HorizontalLayoutGroup));
            var irHlg = iconsRow.GetComponent<HorizontalLayoutGroup>();
            irHlg.spacing = 16f;
            irHlg.childAlignment = TextAnchor.MiddleCenter;
            var wGlyph = CreateSmallGlyph("Water", iconsRow.transform, theme.iconWaterDrop, theme.slateBlue, 36f);
            var lGlyph = CreateSmallGlyph("Light", iconsRow.transform, theme.iconSun, theme.honeyGold, 36f);
            var healthTmp = H.CreateLabel("Health", pop.transform, theme.fontSemiBold, theme.captionSize, theme.umber, TextAlignmentOptions.Center, "Thriving Sprout");

            GameObject badge = H.CreateChild("CheckBadge", sFace, typeof(Image));
            var br = badge.GetComponent<RectTransform>();
            br.anchorMin = new Vector2(1f, 1f);
            br.anchorMax = new Vector2(1f, 1f);
            br.pivot = new Vector2(1f, 1f);
            br.anchoredPosition = new Vector2(-14f, -14f);
            br.sizeDelta = new Vector2(44f, 44f);
            var bImg = badge.GetComponent<Image>();
            bImg.sprite = theme.iconCheckFilled;
            bImg.raycastTarget = false;
            badge.SetActive(false);

            GameObject locked = H.CreateChild("Locked", sFace, typeof(VerticalLayoutGroup));
            H.StretchFull(locked.GetComponent<RectTransform>(), 20f, 20f, 20f, 20f);
            var lVlg = locked.GetComponent<VerticalLayoutGroup>();
            lVlg.spacing = 12f;
            lVlg.childAlignment = TextAnchor.MiddleCenter;
            lVlg.childControlWidth = false;
            lVlg.childControlHeight = false;
            CreateSmallGlyph("LockIcon", locked.transform, theme.iconLock, theme.mutedStone, 56f);
            var lockedTmp = H.CreateLabel("LockedText", locked.transform, theme.fontSemiBold, theme.captionSize, theme.mutedStone, TextAlignmentOptions.Center, "Locked Slot", false);

            slots[i] = new GalleryView.GallerySlotRefs
            {
                root = slotCard,
                rect = slotCard.GetComponent<RectTransform>(),
                canvasGroup = cg,
                buttonVisual = visual,
                longPressTrigger = lp,
                background = sFace.GetComponent<Image>(),
                border = sBorder,
                populatedGroup = pop,
                leafHeroIcon = leafHero,
                shortCodeLabel = shortCodeTmp,
                waterIcon = wGlyph,
                lightIcon = lGlyph,
                healthLabel = healthTmp,
                selectionBadge = badge,
                lockedGroup = locked,
                lockedLabel = lockedTmp
            };
        }

        // Empty State Panel
        GameObject empty = H.CreateStickerCard("EmptyState", root.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform eFace, out _);
        empty.AddComponent<LayoutElement>().flexibleHeight = 1f;
        var eVlg = eFace.gameObject.AddComponent<VerticalLayoutGroup>();
        eVlg.padding = new RectOffset(48, 48, 64, 64);
        eVlg.spacing = 24f;
        eVlg.childAlignment = TextAnchor.MiddleCenter;
        eVlg.childControlWidth = true;
        eVlg.childControlHeight = true;
        eVlg.childForceExpandWidth = false;
        eVlg.childForceExpandHeight = false;
        CreateSmallGlyph("EmptyIcon", eFace, theme.iconGallery, theme.taupe, 108f);
        var eTitle = H.CreateLabel("EmptyTitle", eFace, theme.fontBold, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "No Conditions Collected Yet");
        var eBody = H.CreateLabel("EmptyBody", eFace, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, string.Empty);
        UIButtonVisual backArBtn = H.CreateStickerButton("BackToArBtn", eFace, theme, theme.chestnut, theme.walnut, Color.white, "Back to AR Lab", null, 340f, 108f);
        empty.SetActive(false);

        root.SetActive(false);
        galleryView.Wire(
            coord,
            root,
            backBtn,
            titleTmp,
            editBtn,
            cmpBar,
            hintTmp,
            cmpBtn,
            delBar,
            delSelectedTmp,
            cancelDelBtn,
            allNoneBtn,
            confirmDelBtn,
            gridObj,
            slots,
            empty,
            eTitle,
            eBody,
            backArBtn);
    }

    public static void BuildComparisonScreen(Transform safe, PlantARHudCoordinator coord, GalleryView gallery, UITheme theme)
    {
        GameObject root = H.CreateChild("ComparisonScreen", safe, typeof(RectTransform), typeof(Image));
        H.StretchFull(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = theme.parchment;

        var vlg = root.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(28, 28, 24, 24);
        vlg.spacing = 20f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        // Top Bar
        GameObject topBar = H.CreateChild("TopBar", root.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        topBar.GetComponent<LayoutElement>().minHeight = 96f;
        var tbHlg = topBar.GetComponent<HorizontalLayoutGroup>();
        tbHlg.spacing = 16f;
        tbHlg.childAlignment = TextAnchor.MiddleLeft;
        tbHlg.childControlWidth = true;
        tbHlg.childControlHeight = true;
        tbHlg.childForceExpandWidth = false;
        tbHlg.childForceExpandHeight = false;
        UIButtonVisual backBtn = H.CreateRoundedFab("BackBtn", topBar.transform, theme, theme.ivory, theme.taupe, theme.moss, theme.iconBack, 96f);
        var titleTmp = H.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Comparison", false);
        H.CreateHeaderBottomDivider(topBar.transform, theme);

        // Two Side-by-Side Condition Cards (Sienna vs SlateBlue)
        GameObject cardsRow = H.CreateChild("ConditionCardsRow", root.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        cardsRow.GetComponent<LayoutElement>().minHeight = 360f;
        var crHlg = cardsRow.GetComponent<HorizontalLayoutGroup>();
        crHlg.spacing = 20f;
        crHlg.childControlWidth = true;
        crHlg.childControlHeight = true;
        crHlg.childForceExpandWidth = true;
        crHlg.childForceExpandHeight = true;

        ComparisonScreenView.ConditionCardRefs cardA = CreateComparisonConditionCard("CardA", cardsRow.transform, theme, theme.sienna);
        ComparisonScreenView.ConditionCardRefs cardB = CreateComparisonConditionCard("CardB", cardsRow.transform, theme, theme.slateBlue);

        // Metrics Bar Chart Card
        GameObject metricsCard = H.CreateStickerCard("MetricsCard", root.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform mFace, out _);
        var metricsCg = metricsCard.AddComponent<CanvasGroup>();
        metricsCard.AddComponent<LayoutElement>().minHeight = 480f;
        var mVlg = mFace.gameObject.AddComponent<VerticalLayoutGroup>();
        mVlg.padding = new RectOffset(28, 28, 24, 24);
        mVlg.spacing = 16f;
        mVlg.childControlWidth = true;
        mVlg.childControlHeight = true;
        mVlg.childForceExpandWidth = true;
        mVlg.childForceExpandHeight = false;

        GameObject mHeader = H.CreateChild("MetricsHeader", mFace, typeof(HorizontalLayoutGroup));
        var mhHlg = mHeader.GetComponent<HorizontalLayoutGroup>();
        mhHlg.spacing = 16f;
        mhHlg.childAlignment = TextAnchor.MiddleLeft;
        mhHlg.childControlWidth = true;
        mhHlg.childControlHeight = true;
        mhHlg.childForceExpandWidth = false;
        mhHlg.childForceExpandHeight = false;
        var mTitle = H.CreateLabel("Title", mHeader.transform, theme.fontBold, theme.headingSize, theme.espresso, TextAlignmentOptions.Left, "Metrics Comparison", false);
        mTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var swatchA = CreateSmallGlyph("SwatchA", mHeader.transform, theme.circleSprite, theme.sienna, 24f);
        var legA = H.CreateLabel("LegA", mHeader.transform, theme.fontBold, theme.captionSize, theme.sienna, TextAlignmentOptions.Left, "AA", false);
        var swatchB = CreateSmallGlyph("SwatchB", mHeader.transform, theme.circleSprite, theme.slateBlue, 24f);
        var legB = H.CreateLabel("LegB", mHeader.transform, theme.fontBold, theme.captionSize, theme.slateBlue, TextAlignmentOptions.Left, "NN", false);

        GameObject barsRow = H.CreateChild("BarsRow", mFace, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        barsRow.GetComponent<LayoutElement>().minHeight = 320f;
        barsRow.GetComponent<LayoutElement>().flexibleHeight = 1f;
        var brHlg = barsRow.GetComponent<HorizontalLayoutGroup>();
        brHlg.spacing = 18f;
        brHlg.childAlignment = TextAnchor.LowerCenter;
        brHlg.childControlWidth = true;
        brHlg.childControlHeight = true;
        brHlg.childForceExpandWidth = true;
        brHlg.childForceExpandHeight = true;

        CreateComparisonGridLines(barsRow.transform, theme);

        var metricRows = new ComparisonScreenView.MetricRowRefs[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject col = H.CreateChild($"MetricCol_{i}", barsRow.transform, typeof(VerticalLayoutGroup));
            var cVlg = col.GetComponent<VerticalLayoutGroup>();
            cVlg.spacing = 10f;
            cVlg.childAlignment = TextAnchor.LowerCenter;
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = true;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;

            GameObject pair = H.CreateChild("Pair", col.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            pair.GetComponent<LayoutElement>().minHeight = 220f;
            var pHlg = pair.GetComponent<HorizontalLayoutGroup>();
            pHlg.spacing = 10f;
            pHlg.childAlignment = TextAnchor.LowerCenter;
            pHlg.childControlWidth = true;
            pHlg.childControlHeight = false;
            pHlg.childForceExpandWidth = false;
            pHlg.childForceExpandHeight = false;

            (RectTransform rA, TMP_Text vA) = CreateMetricBar(pair.transform, theme, theme.sienna);
            (RectTransform rB, TMP_Text vB) = CreateMetricBar(pair.transform, theme, theme.slateBlue);
            var mLbl = H.CreateLabel("MetricName", col.transform, theme.fontSemiBold, 24f, theme.umber, TextAlignmentOptions.Center, "Growth\n(%)");
            metricRows[i] = new ComparisonScreenView.MetricRowRefs { metricLabel = mLbl, barARect = rA, valueALabel = vA, barBRect = rB, valueBLabel = vB };
        }

        // Full-Box Tactile Takeaway Conclusion Spoiler Card (Moss Wash / Moss borders)
        GameObject takeCard = H.CreateStickerCard("TakeawayCard", root.transform, theme, theme.mossWash, theme.moss, theme.moss, out RectTransform tFace, out Image tBorder);
        var takeCg = takeCard.AddComponent<CanvasGroup>();
        takeCard.AddComponent<LayoutElement>().minHeight = 260f;
        var takeBtn = takeCard.AddComponent<Button>();
        H.ConfigureNoNavButton(takeBtn, tFace.GetComponent<Image>());
        var takeVisual = takeCard.AddComponent<UIButtonVisual>();
        takeVisual.Wire(takeBtn, tFace.GetComponent<Image>(), tBorder, null, null, null, null, takeCg);
        takeVisual.ConfigureColors(theme.mossWash, theme.espresso, theme.mossWash, theme.espresso, theme.moss);
        takeVisual.WireSticker(tFace, takeCard.transform.Find("Lip").GetComponent<Image>(), UIButtonVisual.PressStyle.StickerLip, theme.moss);

        var tVlg = tFace.gameObject.AddComponent<VerticalLayoutGroup>();
        tVlg.padding = new RectOffset(28, 28, 20, 20);
        tVlg.spacing = 12f;
        tVlg.childControlWidth = true;
        tVlg.childControlHeight = true;
        tVlg.childForceExpandWidth = true;
        tVlg.childForceExpandHeight = false;

        GameObject tHdr = H.CreateChild("Header", tFace, typeof(HorizontalLayoutGroup));
        tHdr.GetComponent<HorizontalLayoutGroup>().spacing = 12f;
        var tTitle = H.CreateLabel("Title", tHdr.transform, theme.fontBold, theme.labelSize, theme.mossDark, TextAlignmentOptions.Left, "Takeaway Conclusion", false);
        tTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var tEye = CreateSmallGlyph("Eye", tHdr.transform, theme.iconEye, theme.mossDark, 34f);

        GameObject coverObj = H.CreateChild("SpoilerCover", tFace, typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        coverObj.GetComponent<LayoutElement>().minHeight = 110f;
        var covBg = coverObj.GetComponent<Image>();
        covBg.sprite = theme.cardSprite;
        covBg.type = Image.Type.Sliced;
        covBg.color = theme.moss;
        covBg.raycastTarget = false;
        var tapRevealTmp = H.CreateLabel("TapToReveal", coverObj.transform, theme.fontBold, theme.labelSize, Color.white, TextAlignmentOptions.Center, "Tap to reveal takeaway");
        H.StretchFull(tapRevealTmp.rectTransform, 16f, 8f, 16f, 8f);

        GameObject revObj = H.CreateChild("RevealedBody", tFace, typeof(LayoutElement));
        revObj.GetComponent<LayoutElement>().minHeight = 110f;
        var takeBodyTmp = H.CreateLabel("Body", revObj.transform, theme.fontRegular, theme.bodySize, theme.espresso, TextAlignmentOptions.TopLeft, string.Empty);
        H.StretchFull(takeBodyTmp.rectTransform);
        revObj.SetActive(false);

        root.SetActive(false);
        H.AddViewHost<ComparisonScreenView>(root).Wire(
            coord,
            gallery,
            root,
            topBar.GetComponent<RectTransform>(),
            topBar.GetComponent<CanvasGroup>(),
            backBtn,
            titleTmp,
            cardA,
            cardB,
            metricsCard.GetComponent<RectTransform>(),
            metricsCg,
            mTitle,
            swatchA,
            legA,
            swatchB,
            legB,
            metricRows,
            takeCard.GetComponent<RectTransform>(),
            takeCg,
            takeVisual,
            tTitle,
            tEye,
            coverObj,
            tapRevealTmp,
            revObj,
            takeBodyTmp);
    }

    private static ComparisonScreenView.ConditionCardRefs CreateComparisonConditionCard(string name, Transform parent, UITheme theme, Color accentColor)
    {
        GameObject card = H.CreateStickerCard(name, parent, theme, theme.ivory, theme.sandstoneLip, accentColor, out RectTransform face, out Image border);
        var cg = card.AddComponent<CanvasGroup>();
        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(20, 20, 20, 20);
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        var leafHero = CreateSmallGlyph("LeafHero", face, theme.iconLeafHeroFilled, theme.moss, 140f);

        GameObject pill = H.CreateChild("CodePill", face, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var pBg = pill.GetComponent<Image>();
        pBg.sprite = theme.pillSprite;
        pBg.type = Image.Type.Sliced;
        pBg.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.14f);
        pBg.raycastTarget = false;
        pill.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(24, 24, 6, 6);
        pill.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        pill.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var codeTmp = H.CreateLabel("Code", pill.transform, theme.fontDisplay, theme.headingSize, accentColor, TextAlignmentOptions.Center, "AA", false);

        GameObject wRow = H.CreateChild("WaterRow", face, typeof(HorizontalLayoutGroup));
        wRow.GetComponent<HorizontalLayoutGroup>().spacing = 10f;
        wRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        var wIcon = CreateSmallGlyph("WaterIcon", wRow.transform, theme.iconWaterDrop, theme.slateBlue, 32f);
        var wText = H.CreateLabel("WaterText", wRow.transform, theme.fontSemiBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Adequate", false);

        GameObject lRow = H.CreateChild("LightRow", face, typeof(HorizontalLayoutGroup));
        lRow.GetComponent<HorizontalLayoutGroup>().spacing = 10f;
        lRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        var lIcon = CreateSmallGlyph("LightIcon", lRow.transform, theme.iconSun, theme.honeyGold, 32f);
        var lText = H.CreateLabel("LightText", lRow.transform, theme.fontSemiBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Adequate", false);

        return new ComparisonScreenView.ConditionCardRefs
        {
            rect = card.GetComponent<RectTransform>(),
            group = cg,
            border = border,
            leafHeroIcon = leafHero,
            codePillBg = pBg,
            codeLabel = codeTmp,
            waterIcon = wIcon,
            waterText = wText,
            lightIcon = lIcon,
            lightText = lText
        };
    }

    private static (RectTransform barRect, TMP_Text valLabel) CreateMetricBar(Transform parent, UITheme theme, Color color)
    {
        GameObject col = H.CreateChild("BarCol", parent, typeof(VerticalLayoutGroup));
        var vlg = col.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 4f;
        vlg.childAlignment = TextAnchor.LowerCenter;
        vlg.childControlWidth = false;
        vlg.childControlHeight = false;

        var valTmp = H.CreateLabel("Val", col.transform, theme.fontBold, 22f, color, TextAlignmentOptions.Center, "0", false);
        valTmp.rectTransform.sizeDelta = new Vector2(68f, 30f);

        GameObject bar = H.CreateChild("Bar", col.transform, typeof(Image));
        var barRect = bar.GetComponent<RectTransform>();
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.sizeDelta = new Vector2(44f, 160f);
        var barImg = bar.GetComponent<Image>();
        barImg.sprite = theme.pillSprite;
        barImg.type = Image.Type.Sliced;
        barImg.color = color;
        barImg.raycastTarget = false;

        return (barRect, valTmp);
    }

    private static void CreateComparisonGridLines(Transform barsRow, UITheme theme)
    {
        GameObject linesRoot = H.CreateChild("GridLines", barsRow, typeof(RectTransform), typeof(LayoutElement));
        linesRoot.GetComponent<LayoutElement>().ignoreLayout = true;
        linesRoot.transform.SetAsFirstSibling();
        H.StretchFull(linesRoot.GetComponent<RectTransform>());

        // Top & mid dashed reference lines + solid baseline behind the 4 metric bar columns
        CreateHorizontalDashedLine(linesRoot.transform, "GridTopDashed", 0.80f, theme.sandstone, 22);
        CreateHorizontalDashedLine(linesRoot.transform, "GridMidDashed", 0.50f, theme.sandstone, 22);

        GameObject baseLine = H.CreateChild("GridBaseline", linesRoot.transform, typeof(Image));
        var br = baseLine.GetComponent<RectTransform>();
        br.anchorMin = new Vector2(0f, 0.20f);
        br.anchorMax = new Vector2(1f, 0.20f);
        br.pivot = new Vector2(0.5f, 0.5f);
        br.sizeDelta = new Vector2(0f, 4f);
        var bImg = baseLine.GetComponent<Image>();
        bImg.color = theme.sandstone;
        bImg.raycastTarget = false;
    }

    private static void CreateHorizontalDashedLine(Transform parent, string name, float anchorY, Color color, int dashCount)
    {
        GameObject row = H.CreateChild(name, parent, typeof(HorizontalLayoutGroup));
        var rt = row.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, anchorY);
        rt.anchorMax = new Vector2(1f, anchorY);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(0f, 3f);
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 14f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        for (int i = 0; i < dashCount; i++)
        {
            GameObject dash = H.CreateChild($"Dash_{i}", row.transform, typeof(Image));
            var img = dash.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }
    }

    private static Image CreateSmallGlyph(string name, Transform parent, Sprite sprite, Color color, float size)
    {
        GameObject go = H.CreateChild(name, parent, typeof(Image), typeof(LayoutElement));
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(size, size);
        var le = go.GetComponent<LayoutElement>();
        le.minWidth = size;
        le.minHeight = size;
        le.preferredWidth = size;
        le.preferredHeight = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private static void CreateCornerBracket(Transform parent, UITheme theme, Vector2 anchor, float sx, float sy)
    {
        GameObject corner = H.CreateChild("Corner", parent, typeof(RectTransform));
        var r = corner.GetComponent<RectTransform>();
        r.anchorMin = anchor;
        r.anchorMax = anchor;
        r.pivot = anchor;
        r.anchoredPosition = Vector2.zero;
        r.sizeDelta = new Vector2(76f, 76f);

        GameObject h = H.CreateChild("H", corner.transform, typeof(Image));
        var hr = h.GetComponent<RectTransform>();
        hr.anchorMin = new Vector2(sx > 0 ? 0f : 1f, sy > 0 ? 0f : 1f);
        hr.anchorMax = hr.anchorMin;
        hr.pivot = hr.anchorMin;
        hr.sizeDelta = new Vector2(76f, 12f);
        h.GetComponent<Image>().sprite = theme.pillSprite;
        h.GetComponent<Image>().color = theme.chestnut;

        GameObject v = H.CreateChild("V", corner.transform, typeof(Image));
        var vr = v.GetComponent<RectTransform>();
        vr.anchorMin = hr.anchorMin;
        vr.anchorMax = hr.anchorMin;
        vr.pivot = hr.anchorMin;
        vr.sizeDelta = new Vector2(12f, 76f);
        v.GetComponent<Image>().sprite = theme.pillSprite;
        v.GetComponent<Image>().color = theme.chestnut;
    }
}
