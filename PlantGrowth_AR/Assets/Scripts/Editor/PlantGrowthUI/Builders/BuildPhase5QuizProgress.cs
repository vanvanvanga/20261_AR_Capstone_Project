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
/// Builds modular Phase 5 prefabs (Screen_Quiz, Screen_Progress), reassembles PlantARHudCanvas.prefab
/// in strict 12-layer SafeArea z-order preserving all Phase 2–4 bindings, re-wires AR_BeanTracking.unity,
/// and runs the automated 8-capture Phase 5 Verification Gate.
/// </summary>
public static class BuildPhase5QuizProgress
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 5 - Build and Verify Gate")]
    public static void BuildAndVerifyPhase5()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 5 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");

        // Require all 10 existing Phase 2–4 modular prefabs.
        GameObject scanPrefab = RequirePrefab(ScreensFolder + "/Screen_ScanOverlay.prefab");
        GameObject hotspotPrefab = RequirePrefab(ScreensFolder + "/Screen_HotspotLayer.prefab");
        GameObject activePrefab = RequirePrefab(ScreensFolder + "/Screen_ActiveARHud.prefab");
        GameObject partsPrefab = RequirePrefab(ScreensFolder + "/Screen_PartsSheet.prefab");
        GameObject condPrefab = RequirePrefab(ScreensFolder + "/Screen_ConditionsSheet.prefab");
        GameObject galleryPrefab = RequirePrefab(ScreensFolder + "/Screen_Gallery.prefab");
        GameObject tabPrefab = RequirePrefab(ScreensFolder + "/Widget_BottomTabBar.prefab");
        GameObject comparePrefab = RequirePrefab(ScreensFolder + "/Screen_Comparison.prefab");
        GameObject helpPrefab = RequirePrefab(ScreensFolder + "/Screen_Help.prefab");
        GameObject toastPrefab = RequirePrefab(ScreensFolder + "/Widget_ToastOverlay.prefab");

        theme.ApplyScaleConfig(scale);

        // 1. Author standalone Phase 5 modular prefabs inside a clean temporary stage canvas.
        GameObject tempCanvas = CreateRootCanvasShell("TempPhase5Stage", theme, text, scale, sounds,
            out Transform safe, out PlantARHudCoordinator coord, out _, out _, out _);
        try
        {
            GameObject quizPrefab = SaveModulePrefab(BuildQuizScreen(safe, coord, theme, scale), ScreensFolder + "/Screen_Quiz.prefab");
            GameObject progressPrefab = SaveModulePrefab(BuildProgressScreen(safe, coord, theme, scale), ScreensFolder + "/Screen_Progress.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Reassemble PlantARHudCanvas.prefab in exact 12-layer z-order inside SafeArea:
            // ScanOverlay -> HotspotLayer -> ActiveARHud -> PartsSheet -> ConditionsSheet -> Gallery
            // -> Quiz -> Progress -> BottomTabBar -> Comparison -> Help -> ToastOverlay
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds,
                out Transform hudSafe, out PlantARHudCoordinator hudCoord, out UIAudioPlayer hudAudio,
                out OutsideTapDismissController hudDismiss, out PlantARViewportController hudViewport);
            try
            {
                WireRootHudFromModules(
                    hudSafe,
                    scanPrefab, hotspotPrefab, activePrefab, partsPrefab, condPrefab,
                    galleryPrefab, quizPrefab, progressPrefab, tabPrefab, comparePrefab, helpPrefab, toastPrefab,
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

        // 4. Execute full Phase 5 Verification Gate (8 PNG captures + containment + raycast + interactive assertions).
        VerifyPhase5Instance(theme);
    }

    private static GameObject RequirePrefab(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(path)
        ?? throw new InvalidOperationException($"Missing required prefab at {path}. Run Phase 2–4 Gates first.");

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

    private static GameObject BuildQuizScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Quiz", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<QuizScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;

        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(0, 0, 20, 0);
        vVlg.spacing = 0f;
        vVlg.childControlWidth = true;
        vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true;
        vVlg.childForceExpandHeight = false;

        // Unified "Mung Bean Quiz" Parchment header across all 5 states.
        HorizontalLayoutGroup topBar = UIKitBuilder.CreateHRow("QuizTopBar", visual.transform, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(44, 44, 16, 22));
        topBar.gameObject.AddComponent<LayoutElement>().minHeight = 160f;
        UIKitBuilder.CreateHeaderDivider(topBar.transform, theme);
        TMP_Text headerTitle = UIKitBuilder.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Mung Bean Quiz", false, scale, theme);
        headerTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject bodyArea = UIKitBuilder.CreateChild("StageHost", visual.transform, typeof(RectTransform), typeof(LayoutElement));
        bodyArea.GetComponent<LayoutElement>().flexibleHeight = 1f;

        float tabClearance = Mathf.Max(Mathf.Round(theme.tabBarHeightPx), 196f) + 20f;

        GameObject confirmRoot = CreateStageRoot("Stage_Confirm", bodyArea.transform, 74f, tabClearance);
        GameObject cCard = UIKitBuilder.CreateStickerCard("ConfirmCard", confirmRoot.transform, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform cFace, out _, 14f);
        cCard.AddComponent<LayoutElement>().flexibleHeight = 0f;
        var cVlg = cFace.gameObject.AddComponent<VerticalLayoutGroup>();
        // Compensates for ~15 uPx transparent top margin baked into Icon_QuizHero so visible top & bottom gaps match.
        cVlg.padding = new RectOffset(56, 56, 56, 70);
        cVlg.spacing = 36f;
        cVlg.childAlignment = TextAnchor.MiddleCenter;
        cVlg.childControlWidth = true; cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true; cVlg.childForceExpandHeight = false;

        // Unboxed 176×176 iconQuizHero (Color.white — baked multi-color!)
        GameObject cHeroWrap = CreateCenteredBox("HeroIconWrap", cFace, 176f, 176f, out CanvasGroup cHeroGrp);
        Image cHeroImg = UIKitBuilder.CreateIconGlyph("HeroIcon", cHeroWrap.transform, theme.iconQuizHero, Color.white, 176f);
        cHeroImg.rectTransform.anchorMin = cHeroImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        cHeroImg.rectTransform.anchoredPosition = Vector2.zero;

        GameObject cCopy = UIKitBuilder.CreateVCol("Copy", cFace, 14f, TextAnchor.MiddleCenter).gameObject;
        var cCopyGrp = cCopy.AddComponent<CanvasGroup>();
        TMP_Text cTitle = UIKitBuilder.CreateLabel("Title", cCopy.transform, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Center, "Ready for the Quiz?", true, scale, theme);
        TMP_Text cSub = UIKitBuilder.CreateLabel("Subtitle", cCopy.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Test what you observed in your mung bean experiments.", true, scale, theme);

        HorizontalLayoutGroup chipsRow = UIKitBuilder.CreateHRow("ChipsRow", cFace, 18f, TextAnchor.MiddleCenter);
        var chipRects = new RectTransform[3];
        var chipGroups = new CanvasGroup[3];
        var chipLabels = new TMP_Text[3];
        BuildInfoChip(chipsRow.transform, "ChipLives", theme.iconHeartFull, theme.brickTint, theme.brickRed, theme.brickDark, "3 Lives", theme, scale, out chipRects[0], out chipGroups[0], out chipLabels[0]);
        BuildInfoChip(chipsRow.transform, "ChipQs", theme.iconQuiz, theme.mossWash, theme.moss, theme.mossDark, $"{QuizScreenView.GetTotalQuestionCount()} Qs", theme, scale, out chipRects[1], out chipGroups[1], out chipLabels[1]);
        BuildInfoChip(chipsRow.transform, "ChipTimed", theme.iconClock, theme.sandWash, theme.chestnut, theme.walnut, "Timed", theme, scale, out chipRects[2], out chipGroups[2], out chipLabels[2]);

        // Centered auto-sized column: shrinks to the wider button (START QUIZ) and matches NOT NOW to the exact same width.
        HorizontalLayoutGroup cBtnsCenterRow = UIKitBuilder.CreateHRow("ButtonsCenterRow", cFace, 0f, TextAnchor.MiddleCenter, controlW: true, controlH: true, expandW: false, expandH: false);
        VerticalLayoutGroup cBtns = UIKitBuilder.CreateVCol("Buttons", cBtnsCenterRow.transform, 24f, TextAnchor.MiddleCenter, expandW: true);
        cBtns.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;

        GameObject startWrap = CreateButtonWrap("StartWrap", cBtns.transform, out CanvasGroup startGrp);
        UIButtonVisual startBtn = UIKitBuilder.CreateStickerButton("StartQuizBtn", startWrap.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "START QUIZ", theme.iconPlay, 240f, 152f, theme.chestnut);
        var startHlg = startBtn.FaceRect.GetComponent<HorizontalLayoutGroup>();
        startHlg.padding = new RectOffset(48, 48, 8, 8);
        startHlg.spacing = 18f;
        if (startBtn.Icon != null)
        {
            float playIconPx = Mathf.Round(theme.labelSize * 1.06f);
            var iconLe = startBtn.Icon.GetComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = playIconPx;
            iconLe.minHeight = iconLe.preferredHeight = playIconPx;
        }
        startBtn.Label.fontStyle = FontStyles.UpperCase;
        startBtn.SetAutoFitWidth(true, 240f);

        GameObject notNowWrap = CreateButtonWrap("NotNowWrap", cBtns.transform, out CanvasGroup notNowGrp);
        UIButtonVisual notNowBtn = UIKitBuilder.CreateStickerButton("NotNowBtn", notNowWrap.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "NOT NOW", theme.iconBack, 240f, 152f, theme.taupe);
        var notNowHlg = notNowBtn.FaceRect.GetComponent<HorizontalLayoutGroup>();
        notNowHlg.padding = new RectOffset(48, 48, 8, 8);
        notNowHlg.spacing = 18f;
        if (notNowBtn.Icon != null)
        {
            float backIconPx = Mathf.Round(theme.labelSize * 1.22f);
            var iconLe = notNowBtn.Icon.GetComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = backIconPx;
            iconLe.minHeight = iconLe.preferredHeight = backIconPx;
        }
        notNowBtn.Label.fontStyle = FontStyles.UpperCase;
        notNowBtn.SetAutoFitWidth(true, 240f);

        // ============================================================
        // STAGE 2 — REVIEW (View 9)
        // ============================================================
        GameObject reviewRoot = CreateStageRoot("Stage_Review", bodyArea.transform, 74f, tabClearance);
        GameObject rCard = UIKitBuilder.CreateStickerCard("ReviewCard", reviewRoot.transform, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform rFace, out _, 14f);
        rCard.AddComponent<LayoutElement>().flexibleHeight = 0f;
        var rVlg = rFace.gameObject.AddComponent<VerticalLayoutGroup>();
        rVlg.padding = new RectOffset(48, 48, 44, 56);
        rVlg.spacing = 32f;
        rVlg.childAlignment = TextAnchor.MiddleCenter;
        rVlg.childControlWidth = true; rVlg.childControlHeight = true;
        rVlg.childForceExpandWidth = true; rVlg.childForceExpandHeight = false;

        GameObject rHeroWrap = CreateCenteredBox("TrophyHeroWrap", rFace, 176f, 176f, out CanvasGroup rHeroGrp);
        Image rHeroImg = UIKitBuilder.CreateIconGlyph("TrophyHeroIcon", rHeroWrap.transform, theme.iconTrophyHero, Color.white, 176f);
        rHeroImg.rectTransform.anchorMin = rHeroImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rHeroImg.rectTransform.anchoredPosition = Vector2.zero;

        GameObject rCopy = UIKitBuilder.CreateVCol("Copy", rFace, 12f, TextAnchor.MiddleCenter).gameObject;
        var rCopyGrp = rCopy.AddComponent<CanvasGroup>();
        TMP_Text rTitle = UIKitBuilder.CreateLabel("Title", rCopy.transform, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Center, "Welcome Back!", true, scale, theme);
        TMP_Text rSub = UIKitBuilder.CreateLabel("Subtitle", rCopy.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Review your recent attempt. Want to beat your best score?", true, scale, theme);

        HorizontalLayoutGroup statsRow = UIKitBuilder.CreateHRow("StatsRow", rFace, 32f, TextAnchor.MiddleCenter, expandW: true, expandH: true);
        statsRow.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0f;

        // Last Attempt Card (Ivory)
        GameObject lastCard = UIKitBuilder.CreateStickerCard("LastAttemptCard", statsRow.transform, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform lastFace, out _, 10f);
        var lastGrp = lastCard.AddComponent<CanvasGroup>();
        var lastLe = lastCard.AddComponent<LayoutElement>();
        lastLe.minWidth = 0f;
        lastLe.preferredWidth = 0f;
        lastLe.flexibleWidth = 1f;
        lastLe.flexibleHeight = 0f;
        lastCard.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var lastVlg = lastFace.gameObject.AddComponent<VerticalLayoutGroup>();
        lastVlg.padding = new RectOffset(28, 28, 32, 32); lastVlg.spacing = 14f; lastVlg.childAlignment = TextAnchor.MiddleCenter;
        lastVlg.childControlWidth = true; lastVlg.childControlHeight = true; lastVlg.childForceExpandWidth = true; lastVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup lastHdrRow = UIKitBuilder.CreateHRow("Header", lastFace, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Sparkles", lastHdrRow.transform, theme.iconSparkles, theme.chestnut, 40f);
        TMP_Text lastHdr = UIKitBuilder.CreateLabel("Label", lastHdrRow.transform, theme.fontBold, theme.captionSize, theme.umber, TextAlignmentOptions.Center, "Last Attempt", false, scale, theme);
        TMP_Text lastScoreLbl = UIKitBuilder.CreateLabel("Score", lastFace, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Center, "0", false, scale, theme);
        HorizontalLayoutGroup lastMeta = UIKitBuilder.CreateHRow("Meta", lastFace, 24f, TextAnchor.MiddleCenter);
        HorizontalLayoutGroup lAccRow = UIKitBuilder.CreateHRow("Acc", lastMeta.transform, 8f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Check", lAccRow.transform, theme.iconCheck, theme.moss, 34f);
        TMP_Text lastAcc = UIKitBuilder.CreateLabel("Val", lAccRow.transform, theme.fontBold, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "0/10", false, scale, theme);
        HorizontalLayoutGroup lTimeRow = UIKitBuilder.CreateHRow("Time", lastMeta.transform, 8f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Clock", lTimeRow.transform, theme.iconClock, theme.umber, 34f);
        TMP_Text lastTime = UIKitBuilder.CreateLabel("Val", lTimeRow.transform, theme.fontBold, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "0s", false, scale, theme);

        // Best Score Card (Sand Wash / Chestnut)
        GameObject bestCard = UIKitBuilder.CreateStickerCard("BestScoreCard", statsRow.transform, theme, theme.sandWash, theme.chestnut, theme.chestnut, out RectTransform bestFace, out _, 10f);
        var bestGrp = bestCard.AddComponent<CanvasGroup>();
        var bestLe = bestCard.AddComponent<LayoutElement>();
        bestLe.minWidth = 0f;
        bestLe.preferredWidth = 0f;
        bestLe.flexibleWidth = 1f;
        bestLe.flexibleHeight = 0f;
        bestCard.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var bestVlg = bestFace.gameObject.AddComponent<VerticalLayoutGroup>();
        bestVlg.padding = new RectOffset(28, 28, 32, 32); bestVlg.spacing = 14f; bestVlg.childAlignment = TextAnchor.MiddleCenter;
        bestVlg.childControlWidth = true; bestVlg.childControlHeight = true; bestVlg.childForceExpandWidth = true; bestVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup bestHdrRow = UIKitBuilder.CreateHRow("Header", bestFace, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Trophy", bestHdrRow.transform, theme.iconTrophy, theme.walnut, 40f);
        TMP_Text bestHdr = UIKitBuilder.CreateLabel("Label", bestHdrRow.transform, theme.fontBold, theme.captionSize, theme.walnut, TextAlignmentOptions.Center, "Best Score", false, scale, theme);
        TMP_Text bestVal = UIKitBuilder.CreateLabel("Score", bestFace, theme.fontDisplay, theme.titleSize, theme.walnut, TextAlignmentOptions.Center, "0", false, scale, theme);
        TMP_Text bestSub = UIKitBuilder.CreateLabel("Sub", bestFace, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Center, "Personal Best", false, scale, theme);

        HorizontalLayoutGroup rBtns = UIKitBuilder.CreateHRow("Buttons", rFace, 28f, TextAnchor.MiddleCenter, expandW: true);
        GameObject rTryWrap = CreateButtonWrap("TryAgainWrap", rBtns.transform, out CanvasGroup rTryGrp);
        rTryWrap.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual rTryBtn = UIKitBuilder.CreateStickerButton("TryAgainBtn", rTryWrap.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "TRY AGAIN", theme.iconReset, 220f, 162f, theme.chestnut);
        GameObject rBackWrap = CreateButtonWrap("BackWrap", rBtns.transform, out CanvasGroup rBackGrp);
        rBackWrap.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual rBackBtn = UIKitBuilder.CreateStickerButton("BackToArBtn", rBackWrap.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "BACK TO AR", theme.iconLeaf, 220f, 162f, theme.taupe);

        // ============================================================
        // STAGE 3 — PLAYING (View 10, BottomTabBar hidden!)
        // ============================================================
        GameObject playingRoot = UIKitBuilder.CreateChild("Stage_Playing", bodyArea.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(playingRoot.GetComponent<RectTransform>());
        var pVlg = playingRoot.AddComponent<VerticalLayoutGroup>();
        pVlg.padding = new RectOffset(0, 0, 12, 0);
        pVlg.spacing = 12f;
        pVlg.childControlWidth = true; pVlg.childControlHeight = true;
        pVlg.childForceExpandWidth = true; pVlg.childForceExpandHeight = false;

        // Top Playing Bar: Back + Chunky Chestnut Progress Bar + 3 Hearts (74 uPx side margins)
        HorizontalLayoutGroup pBar = UIKitBuilder.CreateHRow("PlayingTopBar", playingRoot.transform, 32f, TextAnchor.MiddleCenter, padding: new RectOffset(74, 74, 16, 12));
        pBar.gameObject.AddComponent<LayoutElement>().minHeight = 132f;
        UIButtonVisual exitBtn = UIKitBuilder.CreateRoundedFab("ExitBtn", pBar.transform, theme, scale, theme.ivory, theme.taupe, theme.umber, theme.iconBack, 118f);
        UIMaskedFillBar quizBar = UIKitBuilder.CreateMaskedFillBar("QuizProgressBar", pBar.transform, theme, 52f, theme.sandstone, theme.chestnut, theme.caramel, 14f);

        HorizontalLayoutGroup heartsRow = UIKitBuilder.CreateHRow("HeartsRow", pBar.transform, 10f, TextAnchor.MiddleRight);
        var lifeHearts = new Image[QuizScreenView.MaxLives];
        for (int i = 0; i < QuizScreenView.MaxLives; i++)
            lifeHearts[i] = UIKitBuilder.CreateIconGlyph($"Heart_{i}", heartsRow.transform, theme.iconHeartFull, theme.brickRed, 56f);

        // Scrollable Question + 2×2 Sticker Option Tiles (Bottom padding clears FeedbackDrawer when answered)
        ScrollRect playingScroll = UIKitBuilder.CreateScrollArea("PlayingScroll", playingRoot.transform, 48f, out RectTransform pContent);
        pContent.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(74, 74, 72, 540);
        pContent.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

        // Mask-reveal question container
        GameObject qMask = UIKitBuilder.CreateChild("QuestionMask", pContent, typeof(RectTransform), typeof(RectMask2D), typeof(VerticalLayoutGroup));
        var qmVlg = qMask.GetComponent<VerticalLayoutGroup>();
        qmVlg.childControlWidth = true; qmVlg.childControlHeight = true;
        qmVlg.childForceExpandWidth = true; qmVlg.childForceExpandHeight = false;

        GameObject qContent = UIKitBuilder.CreateChild("QuestionContent", qMask.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        var qContentVlg = qContent.GetComponent<VerticalLayoutGroup>();
        qContentVlg.childControlWidth = true; qContentVlg.childControlHeight = true;
        qContentVlg.childForceExpandWidth = true; qContentVlg.childForceExpandHeight = false;
        TMP_Text qLabel = UIKitBuilder.CreateLabel("QuestionLabel", qContent.transform, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Left, "Question prompt loads from PlantQuiz.json", true, scale, theme);

        // 2×2 Grid (2 HRows × 2 equal-width columns, no A/B/C/D labels!)
        VerticalLayoutGroup tilesGrid = UIKitBuilder.CreateVCol("OptionsGrid", pContent, 44f);
        var tiles = new QuizScreenView.OptionTileRefs[4];
        for (int r = 0; r < 2; r++)
        {
            HorizontalLayoutGroup tRow = UIKitBuilder.CreateHRow($"Row_{r}", tilesGrid.transform, 44f, TextAnchor.UpperCenter, expandW: true, expandH: true);
            for (int c = 0; c < 2; c++)
            {
                int idx = r * 2 + c;
                tiles[idx] = BuildQuizOptionTile(tRow.transform, idx, theme, scale);
            }
        }

        // Slide-up Bottom Feedback Drawer
        var drawer = BuildFeedbackDrawer(playingRoot.transform, theme, scale);

        // ============================================================
        // STAGE 4 — OUT OF LIVES (View 11)
        // ============================================================
        GameObject outRoot = CreateStageRoot("Stage_OutOfLives", bodyArea.transform, 74f, tabClearance);
        GameObject oCard = UIKitBuilder.CreateStickerCard("OutOfLivesCard", outRoot.transform, theme, theme.ivory, theme.brickDark, theme.brickDark, out RectTransform oFace, out _, 14f);
        oCard.AddComponent<LayoutElement>().flexibleHeight = 0f;
        var oVlg = oFace.gameObject.AddComponent<VerticalLayoutGroup>();

        // Compensates for ~38 uPx transparent top margin baked into Icon_HeartBroken so visual top & bottom padding match.
        oVlg.padding = new RectOffset(56, 56, 40, 70);
        oVlg.spacing = 36f; oVlg.childAlignment = TextAnchor.MiddleCenter;
        oVlg.childControlWidth = true; oVlg.childControlHeight = true;
        oVlg.childForceExpandWidth = true; oVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup crackedRow = UIKitBuilder.CreateHRow("CrackedHeartsRow", oFace, 24f, TextAnchor.LowerCenter);
        var crackedHearts = new QuizScreenView.HeroBadgeSlotRefs[QuizScreenView.MaxLives];
        float[] heartSizes = { 192f, 228f, 192f };
        for (int i = 0; i < QuizScreenView.MaxLives; i++)
            crackedHearts[i] = BuildArchedHeroBadge(crackedRow.transform, $"CrackedHeart_{i}", theme.iconHeartBroken, heartSizes[i], i == 1 ? 18f : 0f);

        GameObject oCopy = UIKitBuilder.CreateVCol("Copy", oFace, 14f, TextAnchor.MiddleCenter).gameObject;
        var oCopyGrp = oCopy.AddComponent<CanvasGroup>();
        TMP_Text oTitle = UIKitBuilder.CreateLabel("Title", oCopy.transform, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Center, "Out of Lives", true, scale, theme);
        TMP_Text oBody = UIKitBuilder.CreateLabel("Body", oCopy.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "You reached question 3 of 10. Review your notes and try again!", true, scale, theme);

        HorizontalLayoutGroup oBtns = UIKitBuilder.CreateHRow("Buttons", oFace, 28f, TextAnchor.MiddleCenter, expandW: true);
        GameObject oTryWrap = CreateButtonWrap("TryAgainWrap", oBtns.transform, out CanvasGroup oTryGrp);
        oTryWrap.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual oTryBtn = UIKitBuilder.CreateStickerButton("TryAgainBtn", oTryWrap.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "TRY AGAIN", theme.iconReset, 220f, 144f, theme.chestnut);
        GameObject oBackWrap = CreateButtonWrap("BackWrap", oBtns.transform, out CanvasGroup oBackGrp);
        oBackWrap.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual oBackBtn = UIKitBuilder.CreateStickerButton("BackToArBtn", oBackWrap.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "BACK TO AR", theme.iconLeaf, 220f, 144f, theme.taupe);

        // ============================================================
        // STAGE 5 — SUMMARY (View 12)
        // ============================================================
        GameObject sumRoot = CreateStageRoot("Stage_Summary", bodyArea.transform, 74f, tabClearance);
        VerticalLayoutGroup sumCol = UIKitBuilder.CreateVCol("SummaryCol", sumRoot.transform, 32f, TextAnchor.MiddleCenter);
        sumCol.gameObject.AddComponent<LayoutElement>().flexibleHeight = 0f;

        GameObject sHeroCard = UIKitBuilder.CreateStickerCard("SummaryHeroCard", sumCol.transform, theme, theme.sandWash, theme.chestnut, theme.chestnut, out RectTransform sFace, out _, 14f);
        sHeroCard.AddComponent<LayoutElement>().flexibleHeight = 0f;
        var sVlg = sFace.gameObject.AddComponent<VerticalLayoutGroup>();
        sVlg.padding = new RectOffset(48, 48, 52, 56);
        sVlg.spacing = 24f; sVlg.childAlignment = TextAnchor.MiddleCenter;
        sVlg.childControlWidth = true; sVlg.childControlHeight = true;
        sVlg.childForceExpandWidth = true; sVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup starsRow = UIKitBuilder.CreateHRow("StarsRow", sFace, 24f, TextAnchor.LowerCenter);
        var sumStars = new QuizScreenView.HeroBadgeSlotRefs[QuizScreenView.MaxLives];
        for (int i = 0; i < QuizScreenView.MaxLives; i++)
            sumStars[i] = BuildArchedHeroBadge(starsRow.transform, $"Star_{i}", theme.iconStarEarned, heartSizes[i], i == 1 ? 18f : 0f);

        GameObject sReveal = UIKitBuilder.CreateVCol("ScoreReveal", sFace, 18f, TextAnchor.MiddleCenter).gameObject;
        var sRevealGrp = sReveal.AddComponent<CanvasGroup>();
        TMP_Text sScore = UIKitBuilder.CreateLabel("ScoreLabel", sReveal.transform, theme.fontDisplay, theme.displayScoreSize, theme.walnut, TextAlignmentOptions.Center, "1070", false, scale, theme);

        HorizontalLayoutGroup sMeta = UIKitBuilder.CreateHRow("MetaRow", sReveal.transform, 42f, TextAnchor.MiddleCenter);
        HorizontalLayoutGroup smAcc = UIKitBuilder.CreateHRow("Acc", sMeta.transform, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Check", smAcc.transform, theme.iconCheck, theme.mossDark, 42f);
        TMP_Text sAcc = UIKitBuilder.CreateLabel("Val", smAcc.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "10/10", false, scale, theme);
        HorizontalLayoutGroup smTime = UIKitBuilder.CreateHRow("Time", sMeta.transform, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Clock", smTime.transform, theme.iconClock, theme.umber, 42f);
        TMP_Text sTime = UIKitBuilder.CreateLabel("Val", smTime.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "24s", false, scale, theme);
        HorizontalLayoutGroup smLives = UIKitBuilder.CreateHRow("Lives", sMeta.transform, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Heart", smLives.transform, theme.iconHeartFull, theme.brickRed, 42f);
        TMP_Text sLives = UIKitBuilder.CreateLabel("Val", smLives.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "3 left", false, scale, theme);

        GameObject sBestCard = UIKitBuilder.CreateStickerCard("SummaryBestCard", sumCol.transform, theme, theme.ivory, theme.sandstone, theme.sandstone, out RectTransform sbFace, out _, 12f);
        sBestCard.AddComponent<LayoutElement>().flexibleHeight = 0f;
        var sBestGrp = sBestCard.AddComponent<CanvasGroup>();
        var sbVlg = sbFace.gameObject.AddComponent<VerticalLayoutGroup>();
        sbVlg.padding = new RectOffset(40, 40, 32, 32); sbVlg.spacing = 8f; sbVlg.childAlignment = TextAnchor.MiddleCenter;
        sbVlg.childControlWidth = true; sbVlg.childControlHeight = true; sbVlg.childForceExpandWidth = true; sbVlg.childForceExpandHeight = false;
        HorizontalLayoutGroup sbHdr = UIKitBuilder.CreateHRow("Header", sbFace, 12f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Trophy", sbHdr.transform, theme.iconTrophy, theme.honeyGold, 42f);
        TMP_Text sBestHdr = UIKitBuilder.CreateLabel("Label", sbHdr.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Best Score", false, scale, theme);
        TMP_Text sBestVal = UIKitBuilder.CreateLabel("Value", sbFace, theme.fontDisplay, theme.titleSize, theme.moss, TextAlignmentOptions.Center, "1070", false, scale, theme);

        HorizontalLayoutGroup sActions = UIKitBuilder.CreateHRow("SummaryActions", sumCol.transform, 28f, TextAnchor.MiddleCenter, expandW: true);
        var sActionsGrp = sActions.gameObject.AddComponent<CanvasGroup>();
        UIButtonVisual sTryBtn = UIKitBuilder.CreateStickerButton("TryAgainBtn", sActions.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "TRY AGAIN", theme.iconReset, 220f, 148f, theme.chestnut);
        sTryBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual sBackBtn = UIKitBuilder.CreateStickerButton("BackToArBtn", sActions.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "BACK TO AR", theme.iconLeaf, 220f, 148f, theme.taupe);
        sBackBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;

        // Wire all stages cleanly.
        reviewRoot.SetActive(false);
        playingRoot.SetActive(false);
        outRoot.SetActive(false);
        sumRoot.SetActive(false);
        visual.SetActive(false);

        view.WireCore(coord, null, visual, headerTitle);
        view.WireConfirmStage(confirmRoot, cHeroWrap.GetComponent<RectTransform>(), cHeroGrp,
            cCopy.GetComponent<RectTransform>(), cCopyGrp, cTitle, cSub, chipRects, chipGroups, chipLabels,
            startBtn, startWrap.GetComponent<RectTransform>(), startGrp,
            notNowBtn, notNowWrap.GetComponent<RectTransform>(), notNowGrp);
        view.WireReviewStage(reviewRoot, rHeroWrap.GetComponent<RectTransform>(), rHeroGrp,
            rCopy.GetComponent<RectTransform>(), rCopyGrp, rTitle, rSub,
            lastCard.GetComponent<RectTransform>(), lastGrp, lastHdr, lastScoreLbl, lastAcc, lastTime,
            bestCard.GetComponent<RectTransform>(), bestGrp, bestHdr, bestVal, bestSub,
            rTryBtn, rTryWrap.GetComponent<RectTransform>(), rTryGrp,
            rBackBtn, rBackWrap.GetComponent<RectTransform>(), rBackGrp);
        view.WirePlayingStage(playingRoot, playingScroll, pContent, exitBtn, quizBar, lifeHearts,
            qContent.GetComponent<RectTransform>(), qContent.GetComponent<CanvasGroup>(), qLabel, tiles, drawer);
        view.WireOutOfLivesStage(outRoot, crackedHearts, oCopy.GetComponent<RectTransform>(), oCopyGrp, oTitle, oBody,
            oTryBtn, oTryWrap.GetComponent<RectTransform>(), oTryGrp,
            oBackBtn, oBackWrap.GetComponent<RectTransform>(), oBackGrp);
        view.WireSummaryStage(sumRoot, sumStars, sReveal.GetComponent<RectTransform>(), sRevealGrp,
            sScore, sAcc, sTime, sLives,
            sBestCard.GetComponent<RectTransform>(), sBestGrp, sBestHdr, sBestVal,
            sActions.GetComponent<RectTransform>(), sActionsGrp, sTryBtn, sBackBtn);
        return host;
    }

    private static GameObject BuildProgressScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Progress", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ProgressScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;

        float bottomPad = Mathf.Max(Mathf.Round(theme.tabBarHeightPx), 196f) + 20f;
        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(44, 44, 28, Mathf.RoundToInt(bottomPad));
        vVlg.spacing = 28f;
        vVlg.childControlWidth = true; vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true; vVlg.childForceExpandHeight = false;

        // Top Bar: "Overall Progress" (no visible Celebrate button; Celebration triggers at 100% / F9 in Play Mode)
        HorizontalLayoutGroup topBar = UIKitBuilder.CreateHRow("ProgressTopBar", visual.transform, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 22));
        topBar.gameObject.AddComponent<LayoutElement>().minHeight = 160f;
        UIKitBuilder.CreateHeaderDivider(topBar.transform, theme);
        TMP_Text titleLbl = UIKitBuilder.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Overall Progress", false, scale, theme);
        titleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        // Scrollable Body
        ScrollRect bodyScroll = UIKitBuilder.CreateScrollArea("ProgressScroll", visual.transform, 32f, out RectTransform content);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 8, 36);

        // Sand Wash Hero Liquid Trophy Card
        GameObject heroCard = UIKitBuilder.CreateStickerCard("HeroTrophyCard", content, theme, theme.sandWash, theme.walnut, theme.chestnut, out RectTransform hFace, out _, 12f);
        var hHlg = hFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        hHlg.padding = new RectOffset(44, 44, 40, 40);
        hHlg.spacing = 40f;
        hHlg.childAlignment = TextAnchor.MiddleLeft;
        hHlg.childControlWidth = true; hHlg.childControlHeight = true;
        hHlg.childForceExpandWidth = false; hHlg.childForceExpandHeight = false;

        UILiquidTrophy trophy = BuildLiquidTrophyWidget(hFace, theme, 272f);

        VerticalLayoutGroup heroCopy = UIKitBuilder.CreateVCol("HeroCopy", hFace, 8f, TextAnchor.MiddleLeft);
        heroCopy.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        TMP_Text overallLbl = UIKitBuilder.CreateLabel("OverallLabel", heroCopy.transform, theme.fontBold, theme.captionSize, theme.walnut, TextAlignmentOptions.Left, "OVERALL COMPLETION", false, scale, theme);
        TMP_Text overallPctLbl = UIKitBuilder.CreateLabel("PercentLabel", heroCopy.transform, theme.fontDisplay, theme.displaySize, theme.chestnut, TextAlignmentOptions.Left, "0%", false, scale, theme);
        TMP_Text overallSubLbl = UIKitBuilder.CreateLabel("SubLabel", heroCopy.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "0/3 milestones completed", true, scale, theme);

        // 3 Mastery Pillar Cards
        var pillars = new ProgressScreenView.PillarRefs[ProgressScreenView.PillarCount];
        pillars[0] = BuildPillarCard(content, "Pillar_Conditions", ProgressPillar.Conditions, "conditions", "Conditions Collected", "Reset conditions", theme.iconGallery, theme.sandWash, theme.chestnut, theme.walnut, theme, scale);
        pillars[1] = BuildPillarCard(content, "Pillar_Parts", ProgressPillar.Parts, "parts", "Plant Parts Explored", "Reset parts", theme.iconHotspot, theme.mossWash, theme.moss, theme.mossDark, theme, scale);
        pillars[2] = BuildPillarCard(content, "Pillar_Quiz", ProgressPillar.Quiz, "quiz", "Quiz Mastery", "Reset quiz", theme.iconTrophy, theme.honeyTint, theme.honeyGold, theme.honeyDark, theme, scale);

        // Content-fitted centered Reset All Progress button
        HorizontalLayoutGroup resetAllRow = UIKitBuilder.CreateHRow(
            "ResetAllRow", content, 0f, TextAnchor.MiddleCenter,
            controlW: true, controlH: true, expandW: false, expandH: false,
            padding: new RectOffset(0, 0, 12, 0));
        UIButtonVisual resetAllBtn = UIKitBuilder.CreateStickerButton(
            "ResetAllProgressBtn", resetAllRow.transform, theme, scale,
            theme.brickRed, theme.brickDark, Color.white, "RESET ALL PROGRESS", theme.iconTrash, 360f, 148f, theme.brickRed);
        var raHlg = resetAllBtn.FaceRect.GetComponent<HorizontalLayoutGroup>();
        raHlg.padding = new RectOffset(48, 48, 8, 8);
        raHlg.spacing = 18f;
        resetAllBtn.Label.fontStyle = FontStyles.UpperCase;
        resetAllBtn.SetAutoFitWidth(true, 360f);

        visual.SetActive(false);
        view.WireCore(coord, visual, bodyScroll, titleLbl);
        view.WireHero(trophy, overallLbl, overallPctLbl, overallSubLbl);
        view.WirePillars(pillars, resetAllBtn);
        return host;
    }

    private static UILiquidTrophy BuildLiquidTrophyWidget(Transform parent, UITheme theme, float sizePx)
    {
        GameObject root = UIKitBuilder.CreateChild("LiquidTrophy", parent, typeof(RectTransform), typeof(LayoutElement), typeof(UILiquidTrophy));
        var le = root.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = sizePx;
        le.minHeight = le.preferredHeight = sizePx;

        // 1. Cup background & Mask matching exact SVG vessel path (Icon_TrophyLiquidMask)
        GameObject maskObj = UIKitBuilder.CreateChild("VesselMask", root.transform, typeof(Image), typeof(Mask));
        UIKitBuilder.StretchFull(maskObj.GetComponent<RectTransform>());
        var maskImg = maskObj.GetComponent<Image>();
        maskImg.sprite = theme.iconTrophyLiquidMask;
        maskImg.preserveAspect = true;
        maskImg.color = new Color32(243, 236, 226, 255); // #F3ECE2 cup interior
        maskImg.raycastTarget = false;
        maskObj.GetComponent<Mask>().showMaskGraphic = true;

        // 2. Vertically rising liquid holder (tall enough to cover vessel at full 100%)
        GameObject riseObj = UIKitBuilder.CreateChild("LiquidRise", maskObj.transform, typeof(RectTransform));
        var riseRect = riseObj.GetComponent<RectTransform>();
        riseRect.anchorMin = new Vector2(0f, 1f);
        riseRect.anchorMax = new Vector2(1f, 1f);
        riseRect.pivot = new Vector2(0.5f, 1f);
        riseRect.sizeDelta = new Vector2(0f, sizePx * 1.15f);
        riseRect.anchoredPosition = new Vector2(0f, -sizePx * 0.82f);

        GameObject backObj = UIKitBuilder.CreateChild("WaveBack", riseObj.transform, typeof(RawImage));
        UIKitBuilder.StretchFull(backObj.GetComponent<RectTransform>(), 0f, 0f, 0f, -4f);
        var backRaw = backObj.GetComponent<RawImage>();
        backRaw.raycastTarget = false;

        GameObject frontObj = UIKitBuilder.CreateChild("WaveFront", riseObj.transform, typeof(RawImage));
        UIKitBuilder.StretchFull(frontObj.GetComponent<RectTransform>());
        var frontRaw = frontObj.GetComponent<RawImage>();
        frontRaw.raycastTarget = false;

        // 3. Anti-aliased procedural handles + outline + specular streak overlay
        GameObject overlayObj = UIKitBuilder.CreateChild("FrameOverlay", root.transform, typeof(RawImage));
        UIKitBuilder.StretchFull(overlayObj.GetComponent<RectTransform>());
        var overlayRaw = overlayObj.GetComponent<RawImage>();
        overlayRaw.raycastTarget = false;

        var widget = root.GetComponent<UILiquidTrophy>();
        widget.Wire(maskImg, riseRect, backRaw, frontRaw, overlayRaw, sizePx);
        return widget;
    }

    private static ProgressScreenView.PillarRefs BuildPillarCard(
        Transform parent, string name, ProgressPillar pillar, string resetId,
        string defaultTitle, string defaultResetLabel, Sprite iconSprite,
        Color tintColor, Color accentColor, Color inkColor, UITheme theme, UIScaleConfig scale)
    {
        GameObject card = UIKitBuilder.CreateStickerCard(name, parent, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform face, out _, 10f);
        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(40, 40, 34, 34);
        vlg.spacing = 24f;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

        HorizontalLayoutGroup topRow = UIKitBuilder.CreateHRow("TopRow", face, 22f, TextAnchor.MiddleLeft);
        GameObject badgeObj = UIKitBuilder.CreateChild("IconBadge", topRow.transform, typeof(Image), typeof(LayoutElement));
        var bLe = badgeObj.GetComponent<LayoutElement>();
        bLe.minWidth = bLe.preferredWidth = 118f;
        bLe.minHeight = bLe.preferredHeight = 118f;
        var bBg = badgeObj.GetComponent<Image>();
        bBg.sprite = theme.cardSprite; bBg.type = Image.Type.Sliced; bBg.color = tintColor; bBg.raycastTarget = false;

        GameObject bBorder = UIKitBuilder.CreateChild("Border", badgeObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(bBorder.GetComponent<RectTransform>());
        var bBorderImg = bBorder.GetComponent<Image>();
        bBorderImg.sprite = theme.cardOutlineSprite; bBorderImg.type = Image.Type.Sliced; bBorderImg.color = accentColor; bBorderImg.raycastTarget = false;

        Image iconImg = UIKitBuilder.CreateIconGlyph("Icon", badgeObj.transform, iconSprite, inkColor, 58f);
        iconImg.rectTransform.anchorMin = iconImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        iconImg.rectTransform.anchoredPosition = Vector2.zero;

        TMP_Text titleLbl = UIKitBuilder.CreateLabel("Title", topRow.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, defaultTitle, true, scale, theme);
        titleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject chkObj = UIKitBuilder.CreateChild("CompleteCheck", topRow.transform, typeof(Image), typeof(LayoutElement));
        var cLe = chkObj.GetComponent<LayoutElement>();
        cLe.minWidth = cLe.preferredWidth = 58f;
        cLe.minHeight = cLe.preferredHeight = 58f;
        var chkBg = chkObj.GetComponent<Image>();
        chkBg.sprite = theme.circleSprite; chkBg.preserveAspect = true; chkBg.color = theme.moss; chkBg.raycastTarget = false;
        Image chkGlyph = UIKitBuilder.CreateIconGlyph("Check", chkObj.transform, theme.iconCheck, Color.white, 34f);
        chkGlyph.rectTransform.anchorMin = chkGlyph.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        chkGlyph.rectTransform.anchoredPosition = Vector2.zero;
        chkObj.SetActive(false);

        TMP_Text ratioLbl = UIKitBuilder.CreateLabel("Ratio", topRow.transform, theme.fontBold, theme.labelSize, inkColor, TextAlignmentOptions.Right, "0 / 6", false, scale, theme);

        UIMaskedFillBar bar = UIKitBuilder.CreateMaskedFillBar("FillBar", face, theme, 44f, theme.sandstone, accentColor);

        HorizontalLayoutGroup resetRow = UIKitBuilder.CreateHRow("ResetRow", face, 0f, TextAnchor.MiddleRight);
        GameObject resetObj = UIKitBuilder.CreateChild("ResetLink", resetRow.transform, typeof(Image), typeof(Button), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(UIButtonVisual));
        var rHit = resetObj.GetComponent<Image>();
        rHit.color = Color.clear; rHit.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(resetObj.GetComponent<Button>(), rHit);
        var rLe = resetObj.GetComponent<LayoutElement>();
        rLe.minHeight = 96f;
        var rHlg = resetObj.GetComponent<HorizontalLayoutGroup>();
        rHlg.padding = new RectOffset(20, 4, 8, 8);
        rHlg.spacing = 12f;
        rHlg.childAlignment = TextAnchor.MiddleRight;
        rHlg.childControlWidth = true; rHlg.childControlHeight = true;
        rHlg.childForceExpandWidth = false; rHlg.childForceExpandHeight = false;
        Image rIcon = UIKitBuilder.CreateIconGlyph("Icon", resetObj.transform, theme.iconReset, theme.brickDark, 38f);
        TMP_Text rLbl = UIKitBuilder.CreateLabel("Label", resetObj.transform, theme.fontBold, theme.captionSize, theme.brickDark, TextAlignmentOptions.Right, defaultResetLabel, false, scale, theme);
        var rVis = resetObj.GetComponent<UIButtonVisual>();
        rVis.Wire(resetObj.GetComponent<Button>(), null, null, rIcon, rLbl, null, null, resetObj.GetComponent<CanvasGroup>());
        rVis.ConfigureColors(Color.clear, theme.brickDark, Color.clear, theme.brickDark, Color.clear);
        rVis.ConfigureDisabledColors(Color.clear, theme.disabledInk);
        rVis.WireSticker(null, null, UIButtonVisual.PressStyle.BorderlessTap, null);

        return new ProgressScreenView.PillarRefs
        {
            pillar = pillar,
            resetId = resetId,
            iconBadgeBg = bBg,
            iconBadgeBorder = bBorderImg,
            iconGlyph = iconImg,
            titleLabel = titleLbl,
            completeCheckBadge = chkObj,
            ratioLabel = ratioLbl,
            fillBar = bar,
            resetButton = rVis
        };
    }

    private static QuizScreenView.OptionTileRefs BuildQuizOptionTile(Transform parent, int index, UITheme theme, UIScaleConfig scale)
    {
        GameObject wrap = UIKitBuilder.CreateChild($"OptionWrap_{index}", parent, typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var wLe = wrap.GetComponent<LayoutElement>();
        wLe.minHeight = wLe.preferredHeight = 338f;
        wLe.flexibleWidth = 1f;
        var wVlg = wrap.GetComponent<VerticalLayoutGroup>();
        wVlg.childControlWidth = true; wVlg.childControlHeight = true;
        wVlg.childForceExpandWidth = true; wVlg.childForceExpandHeight = true;

        const float lipPx = 14f;
        GameObject btnObj = UIKitBuilder.CreateChild($"OptionTile_{index}", wrap.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(UIButtonVisual));
        var hit = btnObj.GetComponent<Image>();
        hit.color = Color.clear; hit.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(btnObj.GetComponent<Button>(), hit);

        GameObject lipObj = UIKitBuilder.CreateChild("Lip", btnObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite; lipImg.type = Image.Type.Sliced; lipImg.color = theme.sandstone; lipImg.raycastTarget = false;

        GameObject faceObj = UIKitBuilder.CreateChild("Face", btnObj.transform, typeof(RectTransform));
        var faceRect = faceObj.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(faceRect, 0f, lipPx, 0f, 0f);

        GameObject fillObj = UIKitBuilder.CreateChild("Fill", faceObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(fillObj.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
        var fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = theme.cardSprite; fillImg.type = Image.Type.Sliced; fillImg.color = theme.ivory; fillImg.raycastTarget = false;

        GameObject borderObj = UIKitBuilder.CreateChild("Border", faceObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(borderObj.GetComponent<RectTransform>());
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite; borderImg.type = Image.Type.Sliced; borderImg.color = theme.sandstone; borderImg.raycastTarget = false;

        TMP_Text label = UIKitBuilder.CreateLabel("Label", faceObj.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Center, $"Option {index + 1}", true, scale, theme);
        UIKitBuilder.StretchFull(label.rectTransform, 36f, 28f, 36f, 28f);

        var vis = btnObj.GetComponent<UIButtonVisual>();
        vis.Wire(btnObj.GetComponent<Button>(), fillImg, borderImg, null, label, null, null, btnObj.GetComponent<CanvasGroup>());
        vis.ConfigureColors(theme.ivory, theme.espresso, theme.ivory, theme.espresso, theme.sandstone, theme.sandstone);
        vis.ConfigureDisabledColors(theme.ivory, theme.espresso);
        vis.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, theme.sandstone);

        return new QuizScreenView.OptionTileRefs
        {
            revealWrap = wrap.GetComponent<RectTransform>(),
            revealGroup = wrap.GetComponent<CanvasGroup>(),
            buttonVisual = vis,
            fillImage = fillImg,
            borderImage = borderImg,
            lipImage = lipImg,
            label = label
        };
    }

    private static QuizScreenView.FeedbackDrawerRefs BuildFeedbackDrawer(Transform parent, UITheme theme, UIScaleConfig scale)
    {
        GameObject drawer = UIKitBuilder.CreateChild(
            "FeedbackDrawer", parent,
            typeof(RectTransform), typeof(RectMask2D), typeof(CanvasGroup),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement));
        drawer.GetComponent<LayoutElement>().ignoreLayout = true;

        var rect = drawer.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;

        var csf = drawer.GetComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Top-rounded, bottom-flat borderless background (bottom -48 uPx is clipped cleanly by RectMask2D).
        GameObject bgObj = UIKitBuilder.CreateChild("Background", drawer.transform, typeof(Image), typeof(LayoutElement));
        bgObj.transform.SetAsFirstSibling();
        bgObj.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(bgObj.GetComponent<RectTransform>(), 0f, -48f, 0f, 0f);
        var bg = bgObj.GetComponent<Image>();
        bg.sprite = theme.cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = theme.mossWash;
        bg.raycastTarget = true;

        var vlg = drawer.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(74, 74, 48, 64);
        vlg.spacing = 28f;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

        HorizontalLayoutGroup hdr = UIKitBuilder.CreateHRow("Header", drawer.transform, 20f, TextAnchor.MiddleLeft);
        hdr.gameObject.AddComponent<LayoutElement>().minHeight = 80f;
        Image icon = UIKitBuilder.CreateIconGlyph("StatusIcon", hdr.transform, theme.iconCheckFilled, Color.white, 80f);
        TMP_Text title = UIKitBuilder.CreateLabel("Title", hdr.transform, theme.fontDisplay, theme.headingSize, theme.mossDark, TextAlignmentOptions.Left, "Correct!", false, scale, theme);
        Image inlineHeart = UIKitBuilder.CreateIconGlyph("InlineHeart", hdr.transform, theme.iconHeartFull, theme.brickDark, 48f);
        inlineHeart.gameObject.SetActive(false);

        TMP_Text explanation = UIKitBuilder.CreateLabel("Explanation", drawer.transform, theme.fontRegular, theme.bodySize, theme.espresso, TextAlignmentOptions.Left, "Explanation copy appears here.", true, scale, theme);

        UIButtonVisual nextBtn = UIKitBuilder.CreateStickerButton("FeedbackNextBtn", drawer.transform, theme, scale, theme.moss, theme.mossDark, Color.white, "CONTINUE", null, 360f, 148f, theme.moss);
        nextBtn.Label.fontStyle = FontStyles.UpperCase;

        drawer.SetActive(false);
        return new QuizScreenView.FeedbackDrawerRefs
        {
            root = drawer,
            rect = rect,
            group = drawer.GetComponent<CanvasGroup>(),
            background = bg,
            topBorder = null,
            icon = icon,
            titleLabel = title,
            inlineHeartIcon = inlineHeart,
            explanationLabel = explanation,
            nextButton = nextBtn
        };
    }
    private static QuizScreenView.HeroBadgeSlotRefs BuildArchedHeroBadge(Transform parent, string name, Sprite bakedSprite, float sizePx, float liftYPx)
    {
        GameObject holder = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(LayoutElement));
        var hLe = holder.GetComponent<LayoutElement>();
        hLe.minWidth = hLe.preferredWidth = sizePx;
        hLe.minHeight = hLe.preferredHeight = sizePx + liftYPx;

        GameObject inner = UIKitBuilder.CreateChild("Graphic", holder.transform, typeof(Image), typeof(CanvasGroup));
        var rect = inner.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(sizePx, sizePx);
        rect.anchoredPosition = new Vector2(0f, sizePx * 0.5f + liftYPx);

        // Baked multi-color star/heart sprite: keep Color.white!
        var img = inner.GetComponent<Image>();
        img.sprite = bakedSprite;
        img.preserveAspect = true;
        img.color = Color.white;
        img.raycastTarget = false;

        return new QuizScreenView.HeroBadgeSlotRefs
        {
            rect = rect,
            group = inner.GetComponent<CanvasGroup>(),
            image = img
        };
    }

    private static void BuildInfoChip(
        Transform parent, string name, Sprite iconSprite, Color bg, Color border, Color ink,
        string text, UITheme theme, UIScaleConfig scale,
        out RectTransform rect, out CanvasGroup group, out TMP_Text label)
    {
        GameObject chip = UIKitBuilder.CreateChild(name, parent, typeof(Image), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        rect = chip.GetComponent<RectTransform>();
        group = chip.GetComponent<CanvasGroup>();
        var bgImg = chip.GetComponent<Image>();
        bgImg.sprite = theme.cardSprite; bgImg.type = Image.Type.Sliced; bgImg.color = bg; bgImg.raycastTarget = false;

        GameObject bObj = UIKitBuilder.CreateChild("Border", chip.transform, typeof(Image), typeof(LayoutElement));
        bObj.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(bObj.GetComponent<RectTransform>());
        var bImg = bObj.GetComponent<Image>();
        bImg.sprite = theme.cardOutlineSprite; bImg.type = Image.Type.Sliced; bImg.color = border; bImg.raycastTarget = false;

        var hlg = chip.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(28, 28, 16, 16);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true; hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

        UIKitBuilder.CreateIconGlyph("Icon", chip.transform, iconSprite, ink, 40f);
        label = UIKitBuilder.CreateLabel("Label", chip.transform, theme.fontBold, theme.captionSize, ink, TextAlignmentOptions.Center, text, false, scale, theme);
    }

    private static GameObject CreateStageRoot(string name, Transform parent, float sidePad, float bottomPad)
    {
        GameObject go = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(VerticalLayoutGroup));
        UIKitBuilder.StretchFull(go.GetComponent<RectTransform>());
        var vlg = go.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(Mathf.RoundToInt(sidePad), Mathf.RoundToInt(sidePad), 32, Mathf.RoundToInt(bottomPad));
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        return go;
    }

    private static GameObject CreateCenteredBox(string name, Transform parent, float w, float h, out CanvasGroup group)
    {
        GameObject wrap = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(LayoutElement));
        var le = wrap.GetComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = h;
        GameObject box = UIKitBuilder.CreateChild("Box", wrap.transform, typeof(RectTransform), typeof(CanvasGroup));
        var r = box.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(w, h);
        group = box.GetComponent<CanvasGroup>();
        return box;
    }

    private static GameObject CreateButtonWrap(string name, Transform parent, out CanvasGroup group)
    {
        GameObject wrap = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        group = wrap.GetComponent<CanvasGroup>();
        var vlg = wrap.GetComponent<VerticalLayoutGroup>();
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        return wrap;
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
        GameObject quizPrefab, GameObject progressPrefab, GameObject tabPrefab,
        GameObject comparePrefab, GameObject helpPrefab, GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio,
        OutsideTapDismissController dismiss, PlantARViewportController viewport)
    {
        // Exact 12-layer SafeArea sibling z-order:
        // BottomTabBar sits above Gallery/Quiz/Progress and below Comparison/Help/ToastOverlay.
        GameObject scan = (GameObject)PrefabUtility.InstantiatePrefab(scanPrefab, safe);
        GameObject hotspot = (GameObject)PrefabUtility.InstantiatePrefab(hotspotPrefab, safe);
        GameObject active = (GameObject)PrefabUtility.InstantiatePrefab(activePrefab, safe);
        GameObject parts = (GameObject)PrefabUtility.InstantiatePrefab(partsPrefab, safe);
        GameObject cond = (GameObject)PrefabUtility.InstantiatePrefab(condPrefab, safe);
        GameObject gallery = (GameObject)PrefabUtility.InstantiatePrefab(galleryPrefab, safe);
        GameObject quiz = (GameObject)PrefabUtility.InstantiatePrefab(quizPrefab, safe);
        GameObject progress = (GameObject)PrefabUtility.InstantiatePrefab(progressPrefab, safe);
        GameObject tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, safe);
        GameObject compare = (GameObject)PrefabUtility.InstantiatePrefab(comparePrefab, safe);
        GameObject help = (GameObject)PrefabUtility.InstantiatePrefab(helpPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        var partsFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/PartsFab") as RectTransform;
        var condFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/ConditionsFab") as RectTransform;
        var tabBarView = tab.GetComponent<BottomTabBarView>();

        BindField(scan.GetComponent<ScanOverlayView>(), "coordinator", coord);
        BindField(tabBarView, "coordinator", coord);
        BindField(help.GetComponent<HelpScreenView>(), "coordinator", coord);
        BindField(toast.GetComponent<ToastOverlayView>(), "coordinator", coord);

        hotspot.GetComponent<HotspotLayerView>().BindRuntimeServices(coord, viewport, dismiss);
        active.GetComponent<ActiveARHudView>().BindRuntimeCoordinator(coord);
        active.GetComponent<ZoomSliderDrawerView>().BindRuntimeServices(coord, dismiss);
        parts.GetComponent<PartsSheetView>().BindRuntimeServices(coord, dismiss, partsFabRect);
        cond.GetComponent<ConditionsSheetView>().BindRuntimeServices(coord, dismiss, condFabRect);
        gallery.GetComponent<GalleryScreenView>().BindRuntimeCoordinator(coord);
        compare.GetComponent<ComparisonScreenView>().BindRuntimeCoordinator(coord);
        quiz.GetComponent<QuizScreenView>().BindRuntimeServices(coord, tabBarView);
        progress.GetComponent<ProgressScreenView>().BindRuntimeCoordinator(coord);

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

    private static void VerifyPhase5Instance(UITheme theme)
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);

        try
        {
            var canvas = instance.GetComponent<Canvas>();
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var store = instance.GetComponent<PlayerProgressStore>();
            var quiz = instance.GetComponentInChildren<QuizScreenView>(true);
            var progress = instance.GetComponentInChildren<ProgressScreenView>(true);
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

            Invoke(store, "Awake");
            Invoke(coord, "Awake");
            Invoke(quiz, "Awake");
            Invoke(progress, "Awake");
            Invoke(toast, "Awake");

            Invoke(coord, "OnEnable");
            Invoke(quiz, "OnEnable");
            Invoke(progress, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(toast, "OnEnable");

            var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject
                ?? throw new InvalidOperationException("BottomTabBar missing TabBarRoot.");

            // Seed 1 result so Quiz tab is unlocked.
            results.RestoreResults(new List<ExperimentResult>
            {
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, new Color32(74, 124, 56, 255), "Healthy.")
            });

            // ---- Check 1: Quiz Confirm (BottomTabBar visible) ----
            coord.SetActiveTab(AppTab.Quiz);
            quiz.EnterStageForVerification(QuizStage.Confirm);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Quiz:Confirm.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.StartButton, quiz.NotNowButton);
            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_confirm.png", theme.parchment);

            // ---- Check 2: Quiz Review (BottomTabBar visible) ----
            store.RecordQuizCompletion(980, 9, QuizScreenView.GetTotalQuestionCount(), 28, 2, false);
            quiz.EnterStageForVerification(QuizStage.Review);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Quiz:Review.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.ReviewTryAgainButton, quiz.ReviewBackButton);
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_review.png", theme.parchment);

            // ---- Check 3: Quiz Playing (BottomTabBar MUST hide!) ----
            quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: false);
            if (tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar MUST be hidden on Quiz:Playing.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.ExitButton, quiz.OptionButtons[0], quiz.OptionButtons[1], quiz.OptionButtons[2], quiz.OptionButtons[3]);

            // Assert Exit raises destructive ConfirmDialogRequest
            ConfirmDialogRequest exitReq = null;
            Action<ConfirmDialogRequest> exitHandler = r => exitReq = r;
            coord.ConfirmRequested += exitHandler;
            try
            {
                quiz.ExitButton.onClick.Invoke();
                if (exitReq == null || !exitReq.IsDestructive)
                    throw new InvalidOperationException("[Phase5] Quiz Exit button must raise destructive ConfirmDialogRequest.");
            }
            finally { coord.ConfirmRequested -= exitHandler; }
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_playing.png", theme.parchment);

            // ---- Check 4: Quiz Feedback Drawer (Correct + tiles HardDisabled!) ----
            quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: true);
            if (!quiz.IsAnswered)
                throw new InvalidOperationException("[Phase5] Quiz should be in answered state.");
            foreach (Button ob in quiz.OptionButtons)
            {
                if (ob.interactable)
                    throw new InvalidOperationException("[Phase5] Answered Quiz option tiles must be HardDisabled.");
            }
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.FeedbackNextButton);
            string p4 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_feedback_correct.png", theme.parchment);

            // ---- Check 5: Quiz Out of Lives (BottomTabBar visible) ----
            quiz.EnterStageForVerification(QuizStage.OutOfLives);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Quiz:OutOfLives.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.OutOfLivesTryAgainButton, quiz.OutOfLivesBackButton);
            string p5 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_out_of_lives.png", theme.parchment);

            // ---- Check 6: Quiz Summary (BottomTabBar visible) ----
            quiz.EnterStageForVerification(QuizStage.Summary);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Quiz:Summary.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.SummaryTryAgainButton, quiz.SummaryBackButton);
            string p6 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_summary.png", theme.parchment);

            // ---- Check 7: Progress 0% (Reset buttons SoftLocked, no Celebrate button) ----
            store.ResetPillar(ProgressPillar.All, results);
            coord.SetActiveTab(AppTab.Progress);
            progress.RefreshView(animate: false);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Progress.");
            if (progress.ResetAllButton.GetComponent<UIButtonVisual>().CurrentState != UIButtonVisual.InteractionState.SoftLocked)
                throw new InvalidOperationException("[Phase5] Reset All Progress must be SoftLocked at 0%.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, progress.ResetAllButton);
            string p7 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_progress_0pct.png", theme.parchment);

            // ---- Check 8: Progress 100% (All mastered -> auto-fires CelebrationRequested!) ----
            results.RestoreResults(new List<ExperimentResult>
            {
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout", 35f, 56f, 100f, theme.moss, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1f, 4, "Sprout", 35f, 73f, 40f, theme.leafPale, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.6f, 2, "Radicle", 18f, 0f, null, null, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 10f, 5, 0.6f, 2, "Radicle", 18f, 0f, null, null, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0f, 0, "Dormant", 0f, 0f, null, null, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 10f, 5, 0f, 0, "Dormant", 0f, 0f, null, null, "ok")
            });
            string[] partIds = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
            foreach (string id in partIds) store.MarkPartExplored(id, out _, out _);
            int totalQ = QuizScreenView.GetTotalQuestionCount();
            store.RecordQuizCompletion(2270, totalQ, totalQ, 18, 3, true);

            CelebrationRequest celReq = null;
            Action<CelebrationRequest> celHandler = r => celReq = r;
            coord.CelebrationRequested += celHandler;
            try
            {
                progress.RefreshView(animate: false);
                if (celReq == null)
                    throw new InvalidOperationException("[Phase5] Reaching 100% milestones must automatically raise CelebrationRequested.");
            }
            finally { coord.CelebrationRequested -= celHandler; }

            if (progress.OverallPercent != 100 || !progress.HeroSubtitleText.Contains("All milestones mastered"))
                throw new InvalidOperationException($"[Phase5] Expected 100% mastered Progress, got {progress.OverallPercent}% ('{progress.HeroSubtitleText}').");
            string p8 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_progress_100pct.png", theme.parchment);

            Debug.Log($"[Phase5 Gate] PASS — 8 Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}\n  - {p4}\n  - {p5}\n  - {p6}\n  - {p7}\n  - {p8}");
            EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p1));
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