using System;
using PlantGrowth.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using H = BuildEarthUIHelpers;

/// <summary>
/// Modular screen builders (Part 2 of 2: Layers 7-14 — Quiz, Progress, Help, BottomTabBar, SystemModal, Toast, ConfirmDialog, CelebrationModal).
/// </summary>
internal static partial class BuildEarthUIScreens
{
    public static BottomTabBarView BuildBottomTabBar(Transform safe, PlantARHudCoordinator coord, UITheme theme, out GameObject barObj)
    {
        barObj = H.CreateChild("BottomTabBar", safe, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(HorizontalLayoutGroup));
        var rect = barObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, 136f);
        H.AttachScaled(barObj, UIScaleRole.TabBar);

        var bg = barObj.GetComponent<Image>();
        bg.color = theme.ivory;
        bg.raycastTarget = true;

        var topLine = H.CreateChild("TopBorder", barObj.transform, typeof(Image), typeof(LayoutElement));
        topLine.GetComponent<LayoutElement>().ignoreLayout = true;
        var tlRect = topLine.GetComponent<RectTransform>();
        tlRect.anchorMin = new Vector2(0f, 1f);
        tlRect.anchorMax = new Vector2(1f, 1f);
        tlRect.pivot = new Vector2(0.5f, 1f);
        tlRect.sizeDelta = new Vector2(0f, 3f);
        var tlImg = topLine.GetComponent<Image>();
        tlImg.color = theme.sandstone;
        tlImg.raycastTarget = false;

        var hlg = barObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(28, 28, 16, 16);
        hlg.spacing = 18f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        UIButtonVisual arTab = CreateTabButton("TabAR", barObj.transform, theme, "AR Lab", theme.iconLeaf, out _);
        UIButtonVisual quizTab = CreateTabButton("TabQuiz", barObj.transform, theme, "Quiz", theme.iconQuiz, out GameObject lockIcon);
        UIButtonVisual progTab = CreateTabButton("TabProgress", barObj.transform, theme, "Progress", theme.iconTrophy, out _);

        var tabBar = H.AddViewHost<BottomTabBarView>(barObj);
        tabBar.Wire(coord, barObj, barObj.GetComponent<CanvasGroup>(), arTab, quizTab, lockIcon, progTab);
        return tabBar;
    }

    private static UIButtonVisual CreateTabButton(string name, Transform parent, UITheme theme, string text, Sprite icon, out GameObject lockObj)
    {
        var root = H.CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<LayoutElement>().minHeight = theme.minTouchTarget;

        var bg = root.GetComponent<Image>();
        bg.sprite = theme.pillSprite;
        bg.type = Image.Type.Sliced;
        bg.color = Color.clear;

        var face = H.CreateChild("Face", root.transform, typeof(HorizontalLayoutGroup));
        var faceRect = face.GetComponent<RectTransform>();
        H.StretchFull(faceRect);
        var fHlg = face.GetComponent<HorizontalLayoutGroup>();
        fHlg.spacing = 12f;
        fHlg.childAlignment = TextAnchor.MiddleCenter;
        fHlg.childControlWidth = true;
        fHlg.childControlHeight = true;
        fHlg.childForceExpandWidth = false;
        fHlg.childForceExpandHeight = false;

        var iconImg = CreateSmallGlyph("Icon", face.transform, icon, theme.umber, 36f);
        var label = H.CreateLabel("Label", face.transform, theme.fontBold, theme.captionSize, theme.umber, TextAlignmentOptions.Center, text, false);

        lockObj = H.CreateChild("LockBadge", face.transform, typeof(Image), typeof(LayoutElement));
        var lLe = lockObj.GetComponent<LayoutElement>();
        lLe.minWidth = 26f;
        lLe.minHeight = 26f;
        lLe.preferredWidth = 26f;
        lLe.preferredHeight = 26f;
        var lImg = lockObj.GetComponent<Image>();
        lImg.sprite = theme.iconLock;
        lImg.preserveAspect = true;
        lImg.color = theme.mutedStone;
        lImg.raycastTarget = false;
        lockObj.SetActive(false);

        root.GetComponent<HorizontalLayoutGroup>().enabled = false;
        var btn = root.GetComponent<Button>();
        H.ConfigureNoNavButton(btn, bg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(btn, bg, null, iconImg, label, null, null, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(Color.clear, theme.umber, theme.sandWash, theme.chestnut, Color.clear);
        visual.WireSticker(faceRect, null, UIButtonVisual.PressStyle.BorderlessTap, null);
        return visual;
    }

    public static QuizScreenView BuildQuizScreen(Transform safe, PlantARHudCoordinator coord, BottomTabBarView tabBar, UITheme theme)
    {
        GameObject root = H.CreateChild("QuizScreen", safe, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        H.StretchFull(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = theme.parchment;
        var quizView = H.AddViewHost<QuizScreenView>(root);

        var mainVlg = root.GetComponent<VerticalLayoutGroup>();
        mainVlg.padding = new RectOffset(0, 0, 0, 148);
        mainVlg.childControlWidth = true;
        mainVlg.childControlHeight = true;
        mainVlg.childForceExpandWidth = true;
        mainVlg.childForceExpandHeight = false;

        // Shared Top Bar (Unified "Mung Bean Quiz" header across all 5 states)
        GameObject sharedTop = H.CreateChild("SharedTopBar", root.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        sharedTop.GetComponent<LayoutElement>().minHeight = 112f;
        var stHlg = sharedTop.GetComponent<HorizontalLayoutGroup>();
        stHlg.padding = new RectOffset(36, 36, 20, 14);
        stHlg.childAlignment = TextAnchor.MiddleLeft;
        var sharedTitle = H.CreateLabel("Title", sharedTop.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Mung Bean Quiz", false);

        GameObject divider = H.CreateChild("BottomDivider", sharedTop.transform, typeof(Image), typeof(LayoutElement));
        divider.GetComponent<LayoutElement>().ignoreLayout = true;
        var divRect = divider.GetComponent<RectTransform>();
        divRect.anchorMin = new Vector2(0f, 0f);
        divRect.anchorMax = new Vector2(1f, 0f);
        divRect.pivot = new Vector2(0.5f, 0f);
        divRect.anchoredPosition = Vector2.zero;
        divRect.sizeDelta = new Vector2(0f, 4f);
        var divImg = divider.GetComponent<Image>();
        divImg.color = theme.sandstone;
        divImg.raycastTarget = false;

        GameObject stageHost = H.CreateChild("StageHost", root.transform, typeof(RectTransform), typeof(LayoutElement));
        stageHost.GetComponent<LayoutElement>().flexibleHeight = 1f;

        // --- 1. Confirm Panel ---
        GameObject cfmPanel = H.CreateChild("ConfirmPanel", stageHost.transform, typeof(RectTransform), typeof(VerticalLayoutGroup));
        H.StretchFull(cfmPanel.GetComponent<RectTransform>(), 48f, 36f, 48f, 36f);
        var cVlg = cfmPanel.GetComponent<VerticalLayoutGroup>();
        cVlg.spacing = 24f;
        cVlg.childAlignment = TextAnchor.MiddleCenter;
        cVlg.childControlWidth = true;
        cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = false;
        cVlg.childForceExpandHeight = false;

        var cfmHero = CreateSmallGlyph("QuizHero", cfmPanel.transform, theme.iconQuizHero, Color.white, 176f);
        var cfmHeroCg = cfmHero.gameObject.AddComponent<CanvasGroup>();
        var cfmTitle = H.CreateLabel("Title", cfmPanel.transform, theme.fontDisplay, theme.displaySize, theme.espresso, TextAlignmentOptions.Center, "Ready for the Quiz?");
        var cfmSub = H.CreateLabel("Subtitle", cfmPanel.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Test what you observed in your mung bean experiments.");

        GameObject chipsRow = H.CreateChild("ChipsRow", cfmPanel.transform, typeof(HorizontalLayoutGroup));
        chipsRow.GetComponent<HorizontalLayoutGroup>().spacing = 16f;
        chipsRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        TMP_Text cfmLives = CreateInfoChip("LivesChip", chipsRow.transform, theme, theme.brickTint, theme.brickDark, "3 Lives");
        TMP_Text cfmQs = CreateInfoChip("QsChip", chipsRow.transform, theme, theme.sandWash, theme.chestnut, "8 Qs");
        TMP_Text cfmTimed = CreateInfoChip("TimedChip", chipsRow.transform, theme, theme.mossWash, theme.mossDark, "Timed");

        UIButtonVisual startBtn = H.CreateStickerButton("StartQuizBtn", cfmPanel.transform, theme, theme.chestnut, theme.walnut, Color.white, "Start Quiz", null, 520f, 112f);
        UIButtonVisual notNowBtn = H.CreateStickerButton("NotNowBtn", cfmPanel.transform, theme, theme.ivory, theme.taupe, theme.moss, "Not Now", null, 520f, 100f, borderColor: theme.taupe);

        var cfmStagger = new[] { cfmTitle.rectTransform, cfmSub.rectTransform, chipsRow.GetComponent<RectTransform>(), startBtn.GetComponent<RectTransform>(), notNowBtn.GetComponent<RectTransform>() };

        // --- 2. Review Panel ---
        GameObject revPanel = H.CreateChild("ReviewPanel", stageHost.transform, typeof(RectTransform), typeof(VerticalLayoutGroup));
        H.StretchFull(revPanel.GetComponent<RectTransform>(), 48f, 36f, 48f, 36f);
        var rVlg = revPanel.GetComponent<VerticalLayoutGroup>();
        rVlg.spacing = 24f;
        rVlg.childAlignment = TextAnchor.MiddleCenter;
        rVlg.childControlWidth = true;
        rVlg.childControlHeight = true;
        rVlg.childForceExpandWidth = false;
        rVlg.childForceExpandHeight = false;

        var revHero = CreateSmallGlyph("TrophyHero", revPanel.transform, theme.iconTrophyHero, Color.white, 176f);
        var revHeroCg = revHero.gameObject.AddComponent<CanvasGroup>();
        var revTitle = H.CreateLabel("Title", revPanel.transform, theme.fontDisplay, theme.displaySize, theme.espresso, TextAlignmentOptions.Center, "Welcome Back!");
        var revSub = H.CreateLabel("Subtitle", revPanel.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Review your recent attempt.");

        GameObject revCardsRow = H.CreateChild("AttemptCards", revPanel.transform, typeof(HorizontalLayoutGroup));
        revCardsRow.GetComponent<HorizontalLayoutGroup>().spacing = 20f;
        revCardsRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        (TMP_Text lastHead, TMP_Text lastScore, TMP_Text lastMeta) = CreateScoreStatCard("LastAttempt", revCardsRow.transform, theme, theme.ivory, theme.sandstone, theme.chestnut, "Last Attempt");
        (TMP_Text bestHead, TMP_Text bestScore, TMP_Text bestMeta) = CreateScoreStatCard("BestScore", revCardsRow.transform, theme, theme.sandWash, theme.chestnut, theme.walnut, "Best Score");

        UIButtonVisual revRetryBtn = H.CreateStickerButton("TryAgainBtn", revPanel.transform, theme, theme.chestnut, theme.walnut, Color.white, "Try Again", null, 520f, 112f);
        UIButtonVisual revBackBtn = H.CreateStickerButton("BackToArBtn", revPanel.transform, theme, theme.ivory, theme.taupe, theme.moss, "Back to AR", null, 520f, 100f, borderColor: theme.taupe);
        revPanel.SetActive(false);

        var revStagger = new[] { revTitle.rectTransform, revSub.rectTransform, revCardsRow.GetComponent<RectTransform>(), revRetryBtn.GetComponent<RectTransform>(), revBackBtn.GetComponent<RectTransform>() };

        // --- 3. Active Playing Panel ---
        GameObject playPanel = H.CreateChild("PlayingPanel", stageHost.transform, typeof(RectTransform), typeof(VerticalLayoutGroup));
        H.StretchFull(playPanel.GetComponent<RectTransform>(), 60f, 24f, 60f, 20f);
        var pVlg = playPanel.GetComponent<VerticalLayoutGroup>();
        pVlg.spacing = 28f;
        pVlg.childControlWidth = true;
        pVlg.childControlHeight = true;
        pVlg.childForceExpandWidth = true;
        pVlg.childForceExpandHeight = false;

        GameObject playTop = H.CreateChild("PlayingHeader", playPanel.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        playTop.GetComponent<LayoutElement>().minHeight = 96f;
        var ptHlg = playTop.GetComponent<HorizontalLayoutGroup>();
        ptHlg.spacing = 18f;
        ptHlg.childAlignment = TextAnchor.MiddleCenter;
        ptHlg.childControlWidth = true;
        ptHlg.childControlHeight = true;
        ptHlg.childForceExpandWidth = false;
        ptHlg.childForceExpandHeight = false;

        UIButtonVisual exitBtn = H.CreateBorderlessIconButton("ExitBtn", playTop.transform, theme, theme.espresso, theme.iconBack, 96f);
        UIMaskedFillBar progBar = H.CreateMaskedBar("QuizProgressBar", playTop.transform, theme, theme.sandstone, theme.chestnut, 28f, theme.caramel);
        var qCounter = H.CreateLabel("Counter", playTop.transform, theme.fontBold, theme.captionSize, theme.umber, TextAlignmentOptions.Center, "1/8", false);

        GameObject heartsRow = H.CreateChild("Hearts", playTop.transform, typeof(HorizontalLayoutGroup));
        heartsRow.GetComponent<HorizontalLayoutGroup>().spacing = 8f;
        var hearts = new Image[3];
        for (int i = 0; i < 3; i++)
            hearts[i] = CreateSmallGlyph($"Heart_{i}", heartsRow.transform, theme.iconHeartFull, theme.brickRed, 36f);

        // Question Mask Reveal Container
        GameObject qMask = H.CreateChild("QuestionMask", playPanel.transform, typeof(RectMask2D), typeof(LayoutElement));
        qMask.GetComponent<LayoutElement>().minHeight = 240f;
        GameObject qInner = H.CreateChild("QuestionTextWrap", qMask.transform, typeof(RectTransform), typeof(CanvasGroup));
        H.StretchFull(qInner.GetComponent<RectTransform>());
        var qText = H.CreateLabel("QuestionLabel", qInner.transform, theme.fontDisplay, theme.displaySize, theme.espresso, TextAlignmentOptions.Left, "Question?");
        H.StretchFull(qText.rectTransform);

        // 2x2 Answer Grid (no A/B/C/D tags)
        GameObject gridObj = H.CreateChild("AnswersGrid", playPanel.transform, typeof(GridLayoutGroup), typeof(LayoutElement));
        gridObj.GetComponent<LayoutElement>().flexibleHeight = 1f;
        var grid = gridObj.GetComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.cellSize = new Vector2(560f, 240f);
        grid.spacing = new Vector2(20f, 20f);
        grid.childAlignment = TextAnchor.UpperCenter;

        var tiles = new QuizScreenView.AnswerTileRefs[4];
        for (int i = 0; i < 4; i++)
        {
            UIButtonVisual tileBtn = H.CreateStickerButton($"Option_{i}", gridObj.transform, theme, theme.ivory, theme.sandstoneLip, theme.espresso, "Option", null, 240f, 220f, borderColor: theme.sandstone);
            tileBtn.Label.textWrappingMode = TextWrappingModes.Normal;
            tileBtn.Label.fontSize = theme.bodySize;
            H.StretchFull(tileBtn.Label.rectTransform, 18f, 14f, 18f, 14f);
            tiles[i] = new QuizScreenView.AnswerTileRefs
            {
                rect = tileBtn.GetComponent<RectTransform>(),
                group = tileBtn.CanvasGroup,
                buttonVisual = tileBtn,
                border = tileBtn.Border,
                lip = tileBtn.LipImage,
                label = tileBtn.Label
            };
        }
        playPanel.SetActive(false);

        // Bottom Feedback Drawer
        GameObject fbDrawer = H.CreateChild("FeedbackDrawer", root.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var fbLayout = fbDrawer.AddComponent<LayoutElement>();
        fbLayout.ignoreLayout = true;
        var fbRect = fbDrawer.GetComponent<RectTransform>();
        fbRect.anchorMin = new Vector2(0f, 0f);
        fbRect.anchorMax = new Vector2(1f, 0f);
        fbRect.pivot = new Vector2(0.5f, 0f);
        fbRect.anchoredPosition = Vector2.zero;
        fbRect.sizeDelta = new Vector2(0f, 440f);
        var fbGroup = fbDrawer.GetComponent<CanvasGroup>();
        var fbBg = fbDrawer.GetComponent<Image>();
        fbBg.color = theme.mossWash;

        var fbBorderObj = H.CreateChild("TopBorder", fbDrawer.transform, typeof(Image));
        var fbbRect = fbBorderObj.GetComponent<RectTransform>();
        fbbRect.anchorMin = new Vector2(0f, 1f);
        fbbRect.anchorMax = new Vector2(1f, 1f);
        fbbRect.pivot = new Vector2(0.5f, 1f);
        fbbRect.sizeDelta = new Vector2(0f, 6f);
        var fbBorder = fbBorderObj.GetComponent<Image>();
        fbBorder.color = theme.moss;

        var fbVlg = fbDrawer.AddComponent<VerticalLayoutGroup>();
        fbVlg.padding = new RectOffset(48, 48, 28, 32);
        fbVlg.spacing = 16f;
        fbVlg.childControlWidth = true;
        fbVlg.childControlHeight = true;
        fbVlg.childForceExpandWidth = true;
        fbVlg.childForceExpandHeight = false;

        GameObject fbTitleRow = H.CreateChild("TitleRow", fbDrawer.transform, typeof(HorizontalLayoutGroup));
        var fbtHlg = fbTitleRow.GetComponent<HorizontalLayoutGroup>();
        fbtHlg.spacing = 14f;
        fbtHlg.childAlignment = TextAnchor.MiddleLeft;
        fbtHlg.childControlWidth = true;
        fbtHlg.childControlHeight = true;
        fbtHlg.childForceExpandWidth = false;
        fbtHlg.childForceExpandHeight = false;
        var fbIcon = CreateSmallGlyph("StatusIcon", fbTitleRow.transform, theme.iconCheckFilled, Color.white, 48f);
        var fbTitle = H.CreateLabel("Title", fbTitleRow.transform, theme.fontDisplay, theme.headingSize, theme.mossDark, TextAlignmentOptions.Left, "Correct!", false);
        var fbHeart = CreateSmallGlyph("MinusHeart", fbTitleRow.transform, theme.iconHeartFull, theme.brickRed, 36f);
        fbHeart.gameObject.SetActive(false);

        var fbBody = H.CreateLabel("Explanation", fbDrawer.transform, theme.fontRegular, theme.bodySize, theme.espresso, TextAlignmentOptions.TopLeft, string.Empty);
        fbBody.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;
        UIButtonVisual fbContBtn = H.CreateStickerButton("ContinueBtn", fbDrawer.transform, theme, theme.moss, theme.mossDark, Color.white, "Continue", null, 320f, 108f);
        fbDrawer.SetActive(false);

        // --- 4. Out of Lives Panel ---
        GameObject oolPanel = H.CreateChild("OutOfLivesPanel", stageHost.transform, typeof(RectTransform), typeof(VerticalLayoutGroup));
        H.StretchFull(oolPanel.GetComponent<RectTransform>(), 48f, 36f, 48f, 36f);
        var oVlg = oolPanel.GetComponent<VerticalLayoutGroup>();
        oVlg.spacing = 24f;
        oVlg.childAlignment = TextAnchor.MiddleCenter;
        oVlg.childControlWidth = true;
        oVlg.childControlHeight = true;
        oVlg.childForceExpandWidth = false;
        oVlg.childForceExpandHeight = false;

        GameObject oolHeartsRow = H.CreateChild("BrokenHeartsArch", oolPanel.transform, typeof(HorizontalLayoutGroup));
        oolHeartsRow.GetComponent<HorizontalLayoutGroup>().spacing = 20f;
        oolHeartsRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        var oolRects = new RectTransform[3];
        var oolGroups = new CanvasGroup[3];
        for (int i = 0; i < 3; i++)
        {
            float sz = i == 1 ? 220f : 184f;
            var hImg = CreateSmallGlyph($"BrokenHeart_{i}", oolHeartsRow.transform, theme.iconHeartBroken, Color.white, sz);
            oolRects[i] = hImg.rectTransform;
            oolGroups[i] = hImg.gameObject.AddComponent<CanvasGroup>();
        }
        var oolTitle = H.CreateLabel("Title", oolPanel.transform, theme.fontDisplay, theme.displaySize, theme.brickDark, TextAlignmentOptions.Center, "Out of Lives");
        var oolBody = H.CreateLabel("Body", oolPanel.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "You reached question 1 of 8.");
        UIButtonVisual oolRetry = H.CreateStickerButton("TryAgainBtn", oolPanel.transform, theme, theme.chestnut, theme.walnut, Color.white, "Try Again", null, 520f, 112f);
        UIButtonVisual oolBack = H.CreateStickerButton("BackBtn", oolPanel.transform, theme, theme.ivory, theme.taupe, theme.moss, "Back to AR", null, 520f, 100f, borderColor: theme.taupe);
        oolPanel.SetActive(false);

        var oolStagger = new[] { oolTitle.rectTransform, oolBody.rectTransform, oolRetry.GetComponent<RectTransform>(), oolBack.GetComponent<RectTransform>() };

        // --- 5. Summary Panel ---
        GameObject sumPanel = H.CreateChild("SummaryPanel", stageHost.transform, typeof(RectTransform), typeof(VerticalLayoutGroup));
        H.StretchFull(sumPanel.GetComponent<RectTransform>(), 48f, 36f, 48f, 28f);
        var sVlg = sumPanel.GetComponent<VerticalLayoutGroup>();
        sVlg.spacing = 22f;
        sVlg.childAlignment = TextAnchor.MiddleCenter;
        sVlg.childControlWidth = true;
        sVlg.childControlHeight = true;
        sVlg.childForceExpandWidth = false;
        sVlg.childForceExpandHeight = false;

        GameObject starsRow = H.CreateChild("StarsArch", sumPanel.transform, typeof(HorizontalLayoutGroup));
        starsRow.GetComponent<HorizontalLayoutGroup>().spacing = 20f;
        starsRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerCenter;
        var sumStarImgs = new Image[3];
        var sumStarRects = new RectTransform[3];
        var sumStarGroups = new CanvasGroup[3];
        for (int i = 0; i < 3; i++)
        {
            float sz = i == 1 ? 220f : 184f;
            var sImg = CreateSmallGlyph($"Star_{i}", starsRow.transform, theme.iconStarEarned, Color.white, sz);
            sumStarImgs[i] = sImg;
            sumStarRects[i] = sImg.rectTransform;
            sumStarGroups[i] = sImg.gameObject.AddComponent<CanvasGroup>();
        }

        var sumScore = H.CreateLabel("ScoreBig", sumPanel.transform, theme.fontDisplay, theme.displayScoreSize, theme.walnut, TextAlignmentOptions.Center, "800", false);
        GameObject sumMetaRow = H.CreateChild("MetaRow", sumPanel.transform, typeof(HorizontalLayoutGroup));
        sumMetaRow.GetComponent<HorizontalLayoutGroup>().spacing = 28f;
        sumMetaRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        var sumAcc = H.CreateLabel("Accuracy", sumMetaRow.transform, theme.fontBold, theme.headingSize, theme.mossDark, TextAlignmentOptions.Center, "8/8", false);
        var sumTime = H.CreateLabel("Time", sumMetaRow.transform, theme.fontBold, theme.headingSize, theme.umber, TextAlignmentOptions.Center, "24s", false);

        GameObject bestBox = H.CreateStickerCard("BestScoreCard", sumPanel.transform, theme, theme.ivory, theme.chestnut, theme.chestnut, out RectTransform bFace, out _);
        bestBox.GetComponent<RectTransform>().sizeDelta = new Vector2(520f, 150f);
        var bestCg = bestBox.AddComponent<CanvasGroup>();
        var bVlg = bFace.gameObject.AddComponent<VerticalLayoutGroup>();
        bVlg.padding = new RectOffset(24, 24, 16, 16);
        bVlg.spacing = 4f;
        bVlg.childAlignment = TextAnchor.MiddleCenter;
        var sumBestHead = H.CreateLabel("Heading", bFace, theme.fontBold, theme.captionSize, theme.chestnut, TextAlignmentOptions.Center, "Best Score", false);
        var sumBestVal = H.CreateLabel("Value", bFace, theme.fontDisplay, theme.titleSize, theme.mossDark, TextAlignmentOptions.Center, "800", false);

        GameObject sumActions = H.CreateChild("SummaryActions", sumPanel.transform, typeof(VerticalLayoutGroup), typeof(CanvasGroup));
        sumActions.GetComponent<VerticalLayoutGroup>().spacing = 14f;
        sumActions.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
        UIButtonVisual sumRetry = H.CreateStickerButton("TryAgainBtn", sumActions.transform, theme, theme.chestnut, theme.walnut, Color.white, "Try Again", null, 520f, 112f);
        UIButtonVisual sumBack = H.CreateStickerButton("BackToArBtn", sumActions.transform, theme, theme.ivory, theme.taupe, theme.moss, "Back to AR", null, 520f, 100f, borderColor: theme.taupe);
        sumPanel.SetActive(false);

        root.SetActive(false);
        quizView.Wire(
            coord,
            tabBar,
            root,
            sharedTop,
            sharedTitle,
            cfmPanel,
            cfmHero.rectTransform,
            cfmHeroCg,
            cfmStagger,
            cfmTitle,
            cfmSub,
            cfmLives,
            cfmQs,
            cfmTimed,
            startBtn,
            notNowBtn,
            revPanel,
            revHero.rectTransform,
            revHeroCg,
            revStagger,
            revTitle,
            revSub,
            lastHead,
            lastScore,
            lastMeta,
            bestHead,
            bestScore,
            bestMeta,
            revRetryBtn,
            revBackBtn,
            playPanel,
            exitBtn,
            progBar,
            qCounter,
            hearts,
            qInner.GetComponent<RectTransform>(),
            qInner.GetComponent<CanvasGroup>(),
            qText,
            tiles,
            fbDrawer,
            fbRect,
            fbGroup,
            fbBg,
            fbBorder,
            fbIcon,
            fbTitle,
            fbHeart,
            fbBody,
            fbContBtn,
            oolPanel,
            oolRects,
            oolGroups,
            oolStagger,
            oolTitle,
            oolBody,
            oolRetry,
            oolBack,
            sumPanel,
            sumStarImgs,
            sumStarRects,
            sumStarGroups,
            sumScore,
            sumAcc,
            sumTime,
            bestBox.GetComponent<RectTransform>(),
            bestCg,
            sumBestVal,
            sumBestHead,
            sumActions.GetComponent<RectTransform>(),
            sumActions.GetComponent<CanvasGroup>(),
            sumRetry,
            sumBack);
        return quizView;
    }

    public static void BuildProgressScreen(Transform safe, PlantARHudCoordinator coord, QuizScreenView quizView, UITheme theme)
    {
        GameObject root = H.CreateChild("ProgressScreen", safe, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        H.StretchFull(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = theme.parchment;

        var mainVlg = root.GetComponent<VerticalLayoutGroup>();
        mainVlg.padding = new RectOffset(36, 36, 20, 152);
        mainVlg.spacing = 20f;
        mainVlg.childControlWidth = true;
        mainVlg.childControlHeight = true;
        mainVlg.childForceExpandWidth = true;
        mainVlg.childForceExpandHeight = false;

        GameObject topBar = H.CreateChild("TopBar", root.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        topBar.GetComponent<LayoutElement>().minHeight = 96f;
        var tbHlg = topBar.GetComponent<HorizontalLayoutGroup>();
        tbHlg.spacing = 16f;
        tbHlg.childAlignment = TextAnchor.MiddleLeft;
        tbHlg.childControlWidth = true;
        tbHlg.childControlHeight = true;
        tbHlg.childForceExpandWidth = false;
        tbHlg.childForceExpandHeight = false;
        var titleTmp = H.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Overall Progress", false);
        titleTmp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual celebBtn = H.CreateStickerButton("CelebrateBtn", topBar.transform, theme, theme.ivory, theme.taupe, theme.moss, "Celebrate", theme.iconSparkles, 240f, 96f, borderColor: theme.taupe);
        H.CreateHeaderBottomDivider(topBar.transform, theme);

        // Hero Liquid Trophy Card
        GameObject heroCard = H.CreateStickerCard("HeroTrophyCard", root.transform, theme, theme.sandWash, theme.chestnut, theme.chestnut, out RectTransform heroFace, out _);
        heroCard.AddComponent<LayoutElement>().minHeight = 290f;
        var hHlg = heroFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        hHlg.padding = new RectOffset(32, 32, 24, 24);
        hHlg.spacing = 28f;
        hHlg.childAlignment = TextAnchor.MiddleLeft;
        hHlg.childControlWidth = true;
        hHlg.childControlHeight = true;
        hHlg.childForceExpandWidth = false;
        hHlg.childForceExpandHeight = false;

        GameObject trophyBox = H.CreateChild("LiquidTrophy", heroFace, typeof(RectTransform), typeof(LayoutElement));
        var tLe = trophyBox.GetComponent<LayoutElement>();
        tLe.minWidth = 188f;
        tLe.minHeight = 188f;
        tLe.preferredWidth = 188f;
        tLe.preferredHeight = 188f;

        var trophyOutline = H.CreateChild("TrophyEmpty", trophyBox.transform, typeof(Image));
        H.StretchFull(trophyOutline.GetComponent<RectTransform>());
        var toImg = trophyOutline.GetComponent<Image>();
        toImg.sprite = theme.iconTrophy;
        toImg.preserveAspect = true;
        toImg.color = theme.taupe;
        toImg.raycastTarget = false;

        // Vessel mask (Icon_TrophyLiquidMask) clipping two counter-scrolling wave layers + liquid body.
        var trophyLiquid = H.CreateChild("TrophyLiquidFill", trophyBox.transform, typeof(Image), typeof(Mask));
        H.StretchFull(trophyLiquid.GetComponent<RectTransform>());
        var tlImg = trophyLiquid.GetComponent<Image>();
        tlImg.sprite = theme.iconTrophyLiquidMask;
        tlImg.preserveAspect = true;
        tlImg.color = Color.white;
        tlImg.raycastTarget = false;
        trophyLiquid.GetComponent<Mask>().showMaskGraphic = false;

        var liquidSurfaceGo = H.CreateChild("LiquidSurface", trophyLiquid.transform, typeof(RectTransform));
        var liquidSurfaceRt = liquidSurfaceGo.GetComponent<RectTransform>();
        liquidSurfaceRt.anchorMin = new Vector2(0f, 0f);
        liquidSurfaceRt.anchorMax = new Vector2(1f, 0f);
        liquidSurfaceRt.pivot = new Vector2(0.5f, 0f);
        liquidSurfaceRt.sizeDelta = new Vector2(0f, 210f);
        liquidSurfaceRt.anchoredPosition = new Vector2(0f, -210f);

        var liquidBody = H.CreateChild("LiquidBody", liquidSurfaceGo.transform, typeof(Image));
        var lbRt = liquidBody.GetComponent<RectTransform>();
        lbRt.anchorMin = Vector2.zero;
        lbRt.anchorMax = Vector2.one;
        lbRt.offsetMin = Vector2.zero;
        lbRt.offsetMax = new Vector2(0f, -16f);
        liquidBody.GetComponent<Image>().color = theme.starGold;
        liquidBody.GetComponent<Image>().raycastTarget = false;

        RawImage MakeWave(string name, Color tint)
        {
            var go = H.CreateChild(name, liquidSurfaceGo.transform, typeof(RawImage));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, 22f);
            rt.anchoredPosition = Vector2.zero;
            var raw = go.GetComponent<RawImage>();
            raw.color = tint;
            raw.raycastTarget = false;
            return raw;
        }
        Color backGold = theme.starGold;
        backGold.a = 0.55f;
        RawImage backWaveRaw = MakeWave("BackWave", backGold);
        RawImage frontWaveRaw = MakeWave("FrontWave", theme.starGold);
        liquidBody.transform.SetAsFirstSibling();

        GameObject heroTexts = H.CreateChild("HeroTexts", heroFace, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        heroTexts.GetComponent<LayoutElement>().flexibleWidth = 1f;
        heroTexts.GetComponent<VerticalLayoutGroup>().spacing = 6f;
        var pctTmp = H.CreateLabel("Percent", heroTexts.transform, theme.fontDisplay, theme.displayScoreSize, theme.chestnut, TextAlignmentOptions.Left, "0%", false);
        var ovTmp = H.CreateLabel("OverallTitle", heroTexts.transform, theme.fontBold, theme.headingSize, theme.espresso, TextAlignmentOptions.Left, "Overall Completion", false);
        var milTmp = H.CreateLabel("Milestones", heroTexts.transform, theme.fontSemiBold, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "0/3 milestones completed");

        ProgressView.PillarCardRefs condPillar = CreatePillarCard("ConditionsPillar", root.transform, theme, theme.chestnut, "Conditions Collected", "Reset conditions");
        ProgressView.PillarCardRefs partPillar = CreatePillarCard("PartsPillar", root.transform, theme, theme.moss, "Plant Parts Explored", "Reset parts");
        ProgressView.PillarCardRefs quizPillar = CreatePillarCard("QuizPillar", root.transform, theme, theme.honeyGold, "Quiz Mastery", "Reset quiz");

        UIButtonVisual resetAllBtn = H.CreateStickerButton("ResetAllBtn", root.transform, theme, theme.brickRed, theme.brickDark, Color.white, "Reset All Progress", theme.iconTrash, 360f, 104f);

        root.SetActive(false);
        H.AddViewHost<ProgressView>(root).Wire(
            coord,
            quizView,
            root,
            titleTmp,
            celebBtn,
            trophyBox.GetComponent<RectTransform>(),
            liquidSurfaceRt,
            frontWaveRaw,
            backWaveRaw,
            pctTmp,
            ovTmp,
            milTmp,
            condPillar,
            partPillar,
            quizPillar,
            resetAllBtn);
    }

    public static void BuildHelpScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, Texture2D markerTexture)
    {
        GameObject root = H.CreateChild("HelpScreen", safe, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        H.StretchFull(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = theme.parchment;

        var mainVlg = root.GetComponent<VerticalLayoutGroup>();
        mainVlg.padding = new RectOffset(28, 28, 20, 28);
        mainVlg.spacing = 18f;
        mainVlg.childControlWidth = true;
        mainVlg.childControlHeight = true;
        mainVlg.childForceExpandWidth = true;
        mainVlg.childForceExpandHeight = false;

        GameObject topBar = H.CreateChild("TopBar", root.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        topBar.GetComponent<LayoutElement>().minHeight = 96f;
        var tbHlg = topBar.GetComponent<HorizontalLayoutGroup>();
        tbHlg.spacing = 14f;
        tbHlg.childAlignment = TextAnchor.MiddleLeft;
        tbHlg.childControlWidth = true;
        tbHlg.childControlHeight = true;
        tbHlg.childForceExpandWidth = false;
        tbHlg.childForceExpandHeight = false;
        UIButtonVisual backBtn = H.CreateRoundedFab("BackBtn", topBar.transform, theme, theme.ivory, theme.taupe, theme.moss, theme.iconBack, 96f);
        var titleTmp = H.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "AR Guide & Help", false);
        H.CreateHeaderBottomDivider(topBar.transform, theme);

        // Scrollable Body
        GameObject scrollObj = H.CreateChild("Scroll", root.transform, typeof(ScrollRect), typeof(RectMask2D), typeof(LayoutElement));
        scrollObj.GetComponent<LayoutElement>().flexibleHeight = 1f;
        var content = H.CreateChild("Content", scrollObj.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var cRect = content.GetComponent<RectTransform>();
        cRect.anchorMin = new Vector2(0f, 1f);
        cRect.anchorMax = new Vector2(1f, 1f);
        cRect.pivot = new Vector2(0.5f, 1f);
        cRect.sizeDelta = new Vector2(0f, 1800f);
        var cVlg = content.GetComponent<VerticalLayoutGroup>();
        cVlg.spacing = 16f;
        cVlg.childControlWidth = true;
        cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true;
        cVlg.childForceExpandHeight = false;
        content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollObj.GetComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.content = cRect;

        // Reference Marker Card
        GameObject mCard = H.CreateStickerCard("MarkerCard", content.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform mFace, out _);
        var mHlg = mFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        mHlg.padding = new RectOffset(24, 24, 20, 20);
        mHlg.spacing = 20f;
        mHlg.childAlignment = TextAnchor.MiddleLeft;
        mHlg.childControlWidth = true;
        mHlg.childControlHeight = true;
        mHlg.childForceExpandWidth = false;
        mHlg.childForceExpandHeight = false;
        var rawObj = H.CreateChild("MarkerPreview", mFace, typeof(RawImage), typeof(LayoutElement));
        var rawLe = rawObj.GetComponent<LayoutElement>();
        rawLe.minWidth = 148f;
        rawLe.minHeight = 148f;
        rawLe.preferredWidth = 148f;
        rawLe.preferredHeight = 148f;
        var rawImg = rawObj.GetComponent<RawImage>();
        rawImg.texture = markerTexture;
        var mTexts = H.CreateChild("Texts", mFace, typeof(VerticalLayoutGroup), typeof(LayoutElement));
        mTexts.GetComponent<LayoutElement>().flexibleWidth = 1f;
        mTexts.GetComponent<VerticalLayoutGroup>().spacing = 6f;
        var mTitle = H.CreateLabel("Title", mTexts.transform, theme.fontBold, theme.headingSize, theme.espresso, TextAlignmentOptions.Left, "Reference Marker Card");
        var mSub = H.CreateLabel("Sub", mTexts.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "Keep flat & well lit for instant tracking.");

        // 4 Accordion Step Cards with 16:9 Image Placeholder Frame
        var steps = new HelpScreenView.HelpStepRefs[HelpScreenView.StepCount];
        for (int i = 0; i < HelpScreenView.StepCount; i++)
        {
            GameObject sCard = H.CreateStickerCard($"HelpStep_{i}", content.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform sFace, out _);
            var sVlg = sFace.gameObject.AddComponent<VerticalLayoutGroup>();
            sVlg.padding = new RectOffset(24, 24, 16, 16);
            sVlg.spacing = 12f;
            sVlg.childControlWidth = true;
            sVlg.childControlHeight = true;
            sVlg.childForceExpandWidth = true;
            sVlg.childForceExpandHeight = false;

            GameObject hdr = H.CreateChild("Header", sFace, typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            hdr.GetComponent<Image>().color = Color.clear;
            H.ConfigureNoNavButton(hdr.GetComponent<Button>(), hdr.GetComponent<Image>());
            hdr.GetComponent<LayoutElement>().minHeight = 72f;
            var hHlg = hdr.GetComponent<HorizontalLayoutGroup>();
            hHlg.spacing = 12f;
            hHlg.childAlignment = TextAnchor.MiddleLeft;
            hHlg.childControlWidth = true;
            hHlg.childControlHeight = true;
            hHlg.childForceExpandWidth = false;
            hHlg.childForceExpandHeight = false;
            var sTitle = H.CreateLabel("Title", hdr.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, $"Step {i + 1}");
            sTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var chev = CreateSmallGlyph("Chevron", hdr.transform, theme.iconChevronDown, theme.umber, 30f);

            GameObject body = H.CreateChild("Body", sFace, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var bLe = body.GetComponent<LayoutElement>();
            bLe.preferredHeight = 0f;
            var bGroup = body.GetComponent<CanvasGroup>();
            var bVlg = body.GetComponent<VerticalLayoutGroup>();
            bVlg.spacing = 14f;
            bVlg.childControlWidth = true;
            bVlg.childControlHeight = true;
            bVlg.childForceExpandWidth = true;
            bVlg.childForceExpandHeight = false;

            var bText = H.CreateLabel("BodyText", body.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.TopLeft, string.Empty);

            GameObject ph = H.CreateChild("Placeholder16x9", body.transform, typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            ph.GetComponent<LayoutElement>().minHeight = 320f;
            ph.GetComponent<LayoutElement>().preferredHeight = 320f;
            var phImg = ph.GetComponent<Image>();
            phImg.sprite = theme.cardDashedSprite;
            phImg.type = Image.Type.Sliced;
            phImg.color = theme.sandWash;
            var phVlg = ph.GetComponent<VerticalLayoutGroup>();
            phVlg.padding = new RectOffset(20, 20, 20, 20);
            phVlg.spacing = 8f;
            phVlg.childAlignment = TextAnchor.MiddleCenter;
            phVlg.childControlWidth = true;
            phVlg.childControlHeight = true;
            phVlg.childForceExpandWidth = false;
            phVlg.childForceExpandHeight = false;
            CreateSmallGlyph("GalleryIcon", ph.transform, theme.iconGallery, theme.taupe, 52f);
            var imgTitle = H.CreateLabel("ImageTitle", ph.transform, theme.fontBold, theme.captionSize, theme.chestnut, TextAlignmentOptions.Center, "Guide Preview");
            var imgCap = H.CreateLabel("Caption", ph.transform, theme.fontRegular, 24f, theme.mutedStone, TextAlignmentOptions.Center, "Image Placeholder (16:9)");

            steps[i] = new HelpScreenView.HelpStepRefs
            {
                headerButton = hdr.GetComponent<Button>(),
                titleLabel = sTitle,
                chevronRect = chev.rectTransform,
                bodyLayout = bLe,
                bodyGroup = bGroup,
                bodyLabel = bText,
                imageTitleLabel = imgTitle,
                placeholderCaptionLabel = imgCap,
                collapsedHeight = 0f,
                expandedHeight = 440f
            };
        }

        root.SetActive(false);
        H.AddViewHost<HelpScreenView>(root).Wire(coord, root, backBtn, titleTmp, rawImg, mTitle, mSub, steps);
    }

    public static void BuildSystemModalLayer(Transform safe, PlantARHudCoordinator coord, UITheme theme)
    {
        GameObject root = H.CreateChild("SystemModalLayer", safe, typeof(RectTransform), typeof(Image));
        H.StretchFull(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = theme.modalScrim;

        // Tracking Lost Banner
        GameObject lostBanner = H.CreateStickerCard("TrackingLostBanner", root.transform, theme, theme.honeyTint, theme.honeyGold, theme.honeyGold, out RectTransform lbFace, out _);
        var lbRect = lostBanner.GetComponent<RectTransform>();
        lbRect.anchorMin = new Vector2(0.5f, 0.56f);
        lbRect.anchorMax = new Vector2(0.5f, 0.56f);
        lbRect.sizeDelta = new Vector2(760f, 128f);
        var lbHlg = lbFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        lbHlg.padding = new RectOffset(28, 28, 16, 16);
        lbHlg.spacing = 16f;
        lbHlg.childAlignment = TextAnchor.MiddleCenter;
        CreateSmallGlyph("WarnIcon", lbFace, theme.iconWarning, theme.honeyDark, 44f);
        var lostTmp = H.CreateLabel("Label", lbFace, theme.fontBold, theme.labelSize, theme.honeyDark, TextAlignmentOptions.Center, "Marker lost");
        lostBanner.SetActive(false);

        (GameObject permRoot, TMP_Text permT, TMP_Text permB, UIButtonVisual allowB, UIButtonVisual dontB, _) =
            CreateSystemDialogCard("PermissionCard", root.transform, theme, "Allow", "Don't Allow");
        (GameObject denRoot, TMP_Text denT, TMP_Text denB, UIButtonVisual denRetryB, UIButtonVisual denUndB, _) =
            CreateSystemDialogCard("DeniedCard", root.transform, theme, "Allow", "I understand", secondaryIsDanger: true);
        (GameObject unsRoot, TMP_Text unsT, TMP_Text unsB, UIButtonVisual unsUndB, _, GameObject unsSecond) =
            CreateSystemDialogCard("UnsupportedCard", root.transform, theme, "I understand", null, primaryIsDanger: true);
        if (unsSecond != null)
            unsSecond.SetActive(false);

        // Dark Roast App Exited Screen
        GameObject exited = H.CreateChild("AppExitedScreen", root.transform, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        H.StretchFull(exited.GetComponent<RectTransform>());
        exited.GetComponent<Image>().color = theme.darkRoast;
        var exVlg = exited.GetComponent<VerticalLayoutGroup>();
        exVlg.padding = new RectOffset(64, 64, 64, 64);
        exVlg.spacing = 24f;
        exVlg.childAlignment = TextAnchor.MiddleCenter;
        exVlg.childControlWidth = true;
        exVlg.childControlHeight = true;
        exVlg.childForceExpandWidth = false;
        exVlg.childForceExpandHeight = false;
        var exTitle = H.CreateLabel("Title", exited.transform, theme.fontDisplay, theme.displaySize, theme.ivory, TextAlignmentOptions.Center, "App Closed");
        var exBody = H.CreateLabel("Body", exited.transform, theme.fontRegular, theme.bodySize, theme.sandWash, TextAlignmentOptions.Center, string.Empty);
        UIButtonVisual reopenBtn = H.CreateStickerButton("ReopenBtn", exited.transform, theme, theme.chestnut, theme.walnut, Color.white, "Reopen", null, 340f, 108f);
        exited.SetActive(false);

        root.SetActive(false);
        H.AddViewHost<SystemModalView>(root).Wire(
            coord,
            root,
            lostBanner,
            lostTmp,
            permRoot,
            permT,
            permB,
            allowB,
            dontB,
            denRoot,
            denT,
            denB,
            denUndB,
            denRetryB,
            unsRoot,
            unsT,
            unsB,
            unsUndB,
            exited,
            exTitle,
            exBody,
            reopenBtn);
    }

    public static void BuildToastLayer(Transform safe, PlantARHudCoordinator coord, UITheme theme)
    {
        GameObject root = H.CreateChild("ToastLayer", safe, typeof(RectTransform), typeof(ToastOverlayView));
        H.StretchFull(root.GetComponent<RectTransform>());

        GameObject pill = H.CreateChild("ToastPill", root.transform, typeof(Image), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var pRect = pill.GetComponent<RectTransform>();
        pRect.anchorMin = new Vector2(0.5f, 1f);
        pRect.anchorMax = new Vector2(0.5f, 1f);
        pRect.pivot = new Vector2(0.5f, 1f);
        pRect.anchoredPosition = new Vector2(0f, -140f);
        var bg = pill.GetComponent<Image>();
        bg.sprite = theme.cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = theme.darkRoast;
        bg.raycastTarget = false;

        GameObject bObj = H.CreateChild("Border", pill.transform, typeof(Image), typeof(LayoutElement));
        H.StretchFull(bObj.GetComponent<RectTransform>());
        var bImg = bObj.GetComponent<Image>();
        bImg.sprite = theme.cardOutlineSprite;
        bImg.type = Image.Type.Sliced;
        bImg.color = theme.darkRoast;
        bImg.raycastTarget = false;
        bObj.GetComponent<LayoutElement>().ignoreLayout = true;

        var hlg = pill.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(36, 36, 18, 18);
        pill.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        pill.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        var label = H.CreateLabel("Message", pill.transform, theme.fontBold, theme.captionSize, theme.ivory, TextAlignmentOptions.Center, "Saved!", false);
        pill.SetActive(false);

        root.GetComponent<ToastOverlayView>().Wire(coord, pill, pRect, pill.GetComponent<CanvasGroup>(), bg, bImg, label);
    }

    public static void BuildConfirmDialogLayer(Transform safe, PlantARHudCoordinator coord, UITheme theme)
    {
        GameObject root = H.CreateChild("ConfirmDialogLayer", safe, typeof(RectTransform), typeof(Image));
        H.StretchFull(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = theme.modalScrim;

        GameObject backdrop = H.CreateChild("Backdrop", root.transform, typeof(Image), typeof(Button));
        H.StretchFull(backdrop.GetComponent<RectTransform>());
        backdrop.GetComponent<Image>().color = Color.clear;
        H.ConfigureNoNavButton(backdrop.GetComponent<Button>(), backdrop.GetComponent<Image>());

        GameObject card = H.CreateStickerCard("DialogCard", root.transform, theme, theme.ivory, theme.taupe, theme.taupe, out RectTransform face, out _);
        var cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(880f, 460f);
        var cardCg = card.AddComponent<CanvasGroup>();

        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(36, 36, 36, 36);
        vlg.spacing = 24f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var title = H.CreateLabel("Title", face, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "Confirm?");
        var body = H.CreateLabel("Body", face, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, string.Empty);

        GameObject btnRow = H.CreateChild("Buttons", face, typeof(HorizontalLayoutGroup));
        var bHlg = btnRow.GetComponent<HorizontalLayoutGroup>();
        bHlg.spacing = 18f;
        bHlg.childForceExpandWidth = true;
        UIButtonVisual cancelBtn = H.CreateStickerButton("CancelBtn", btnRow.transform, theme, theme.ivory, theme.taupe, theme.moss, "Cancel", null, 180f, 104f, borderColor: theme.taupe);
        UIButtonVisual confirmBtn = H.CreateStickerButton("ConfirmBtn", btnRow.transform, theme, theme.brickRed, theme.brickDark, Color.white, "Confirm", null, 180f, 104f);

        root.SetActive(false);
        H.AddViewHost<ConfirmDialogView>(root).Wire(coord, root, backdrop.GetComponent<Button>(), cardRect, cardCg, title, body, cancelBtn, confirmBtn);
    }

    public static void BuildCelebrationModalLayer(Transform safe, PlantARHudCoordinator coord, UITheme theme)
    {
        GameObject root = H.CreateChild("CelebrationModalLayer", safe, typeof(RectTransform), typeof(Image));
        H.StretchFull(root.GetComponent<RectTransform>());
        root.GetComponent<Image>().color = theme.modalScrim;

        GameObject backdrop = H.CreateChild("Backdrop", root.transform, typeof(Image), typeof(Button));
        H.StretchFull(backdrop.GetComponent<RectTransform>());
        backdrop.GetComponent<Image>().color = Color.clear;
        H.ConfigureNoNavButton(backdrop.GetComponent<Button>(), backdrop.GetComponent<Image>());

        GameObject card = H.CreateStickerCard("CelebrationCard", root.transform, theme, theme.ivory, theme.chestnut, theme.chestnut, out RectTransform face, out _);
        var cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(900f, 760f);
        var cardCg = card.AddComponent<CanvasGroup>();

        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(40, 40, 44, 40);
        vlg.spacing = 24f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = false;
        vlg.childForceExpandHeight = false;

        GameObject stage = H.CreateChild("FxStage", face, typeof(RectTransform), typeof(LayoutElement));
        var sLe = stage.GetComponent<LayoutElement>();
        sLe.minWidth = 340f;
        sLe.minHeight = 280f;
        sLe.preferredWidth = 340f;
        sLe.preferredHeight = 280f;

        GameObject rays = H.CreateChild("Rays", stage.transform, typeof(Image));
        var raysRect = rays.GetComponent<RectTransform>();
        raysRect.sizeDelta = new Vector2(280f, 280f);
        var raysImg = rays.GetComponent<Image>();
        raysImg.sprite = theme.iconSparkles;
        raysImg.color = new Color(1f, 0.85f, 0.35f, 0.30f);
        raysImg.raycastTarget = false;

        GameObject ring = H.CreateChild("PulseRing", stage.transform, typeof(Image), typeof(CanvasGroup));
        var ringRect = ring.GetComponent<RectTransform>();
        ringRect.sizeDelta = new Vector2(200f, 200f);
        var ringImg = ring.GetComponent<Image>();
        ringImg.sprite = theme.circleRingSprite;
        ringImg.color = theme.starGold;
        ringImg.raycastTarget = false;
        var ringCg = ring.GetComponent<CanvasGroup>();

        var sparkles = new RectTransform[4];
        Vector2[] spPos = { new(-120f, 90f), new(124f, 82f), new(-110f, -84f), new(118f, -76f) };
        for (int i = 0; i < 4; i++)
        {
            var sp = CreateSmallGlyph($"Sparkle_{i}", stage.transform, theme.iconSparkles, theme.starGold, 40f);
            sp.rectTransform.anchoredPosition = spPos[i];
            sparkles[i] = sp.rectTransform;
        }

        Color[] confettiColors = { theme.moss, theme.chestnut, theme.starGold, theme.slateBlue, theme.sienna, theme.honeyGold };
        var confetti = new RectTransform[12];
        for (int i = 0; i < 12; i++)
        {
            GameObject c = H.CreateChild($"Confetti_{i}", stage.transform, typeof(Image));
            var cRect = c.GetComponent<RectTransform>();
            cRect.sizeDelta = new Vector2(18f, 26f);
            var cImg = c.GetComponent<Image>();
            cImg.sprite = theme.pillSprite;
            cImg.color = confettiColors[i % confettiColors.Length];
            cImg.raycastTarget = false;
            confetti[i] = cRect;
        }

        GameObject med = H.CreateChild("Medallion", stage.transform, typeof(Image), typeof(CanvasGroup));
        var medRect = med.GetComponent<RectTransform>();
        medRect.sizeDelta = new Vector2(208f, 208f);
        var medImg = med.GetComponent<Image>();
        medImg.sprite = theme.circleSprite;
        medImg.color = theme.honeyTint;
        medImg.raycastTarget = false;
        GameObject medRing = H.CreateChild("MedallionRing", med.transform, typeof(Image));
        H.StretchFull(medRing.GetComponent<RectTransform>());
        var mrImg = medRing.GetComponent<Image>();
        mrImg.sprite = theme.circleRingSprite;
        mrImg.color = theme.honeyGold;
        mrImg.raycastTarget = false;
        var badgeImg = CreateSmallGlyph("BadgeIcon", med.transform, theme.iconTrophyHero, Color.white, 132f);

        var title = H.CreateLabel("Title", face, theme.fontDisplay, theme.displaySize, theme.chestnut, TextAlignmentOptions.Center, "Milestone Unlocked!");
        var sub = H.CreateLabel("Subtitle", face, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, string.Empty);
        UIButtonVisual awesomeBtn = H.CreateStickerButton("AwesomeBtn", face, theme, theme.chestnut, theme.walnut, Color.white, "Awesome!", null, 440f, 112f);

        root.SetActive(false);
        H.AddViewHost<CelebrationModalView>(root).Wire(
            coord,
            root,
            backdrop.GetComponent<Button>(),
            cardRect,
            cardCg,
            raysRect,
            ringRect,
            ringCg,
            medRect,
            med.GetComponent<CanvasGroup>(),
            badgeImg,
            sparkles,
            confetti,
            title,
            sub,
            awesomeBtn);
    }

    private static TMP_Text CreateInfoChip(string name, Transform parent, UITheme theme, Color bg, Color fg, string text)
    {
        GameObject chip = H.CreateChild(name, parent, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var img = chip.GetComponent<Image>();
        img.sprite = theme.pillSprite;
        img.type = Image.Type.Sliced;
        img.color = bg;
        img.raycastTarget = false;
        chip.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(24, 24, 12, 12);
        chip.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        chip.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return H.CreateLabel("Label", chip.transform, theme.fontBold, theme.captionSize, fg, TextAlignmentOptions.Center, text, false);
    }

    private static (TMP_Text heading, TMP_Text score, TMP_Text meta) CreateScoreStatCard(
        string name,
        Transform parent,
        UITheme theme,
        Color bg,
        Color border,
        Color scoreColor,
        string headingText)
    {
        GameObject card = H.CreateStickerCard(name, parent, theme, bg, theme.sandstoneLip, border, out RectTransform face, out _);
        card.AddComponent<LayoutElement>().minHeight = 220f;
        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(20, 20, 20, 20);
        vlg.spacing = 8f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        var hTmp = H.CreateLabel("Heading", face, theme.fontBold, theme.captionSize, theme.umber, TextAlignmentOptions.Center, headingText, false);
        var sTmp = H.CreateLabel("Score", face, theme.fontDisplay, theme.titleSize, scoreColor, TextAlignmentOptions.Center, "0", false);
        var mTmp = H.CreateLabel("Meta", face, theme.fontSemiBold, theme.captionSize, theme.umber, TextAlignmentOptions.Center, "0/8", false);
        return (hTmp, sTmp, mTmp);
    }

    private static ProgressView.PillarCardRefs CreatePillarCard(
        string name,
        Transform parent,
        UITheme theme,
        Color fillColor,
        string titleText,
        string resetText)
    {
        GameObject card = H.CreateStickerCard(name, parent, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform face, out _);
        card.AddComponent<LayoutElement>().minHeight = 160f;
        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(24, 24, 18, 18);
        vlg.spacing = 12f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GameObject topRow = H.CreateChild("TopRow", face, typeof(HorizontalLayoutGroup));
        var tHlg = topRow.GetComponent<HorizontalLayoutGroup>();
        tHlg.spacing = 12f;
        tHlg.childAlignment = TextAnchor.MiddleLeft;
        tHlg.childControlWidth = true;
        tHlg.childControlHeight = true;
        tHlg.childForceExpandWidth = false;
        tHlg.childForceExpandHeight = false;

        var title = H.CreateLabel("Title", topRow.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, titleText, false);
        title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var check = CreateSmallGlyph("Check", topRow.transform, theme.iconCheckFilled, Color.white, 34f);
        check.gameObject.SetActive(false);
        var ratio = H.CreateLabel("Ratio", topRow.transform, theme.fontBold, theme.labelSize, fillColor, TextAlignmentOptions.Right, "0 / 6", false);

        GameObject botRow = H.CreateChild("BottomRow", face, typeof(HorizontalLayoutGroup));
        var bHlg = botRow.GetComponent<HorizontalLayoutGroup>();
        bHlg.spacing = 16f;
        bHlg.childAlignment = TextAnchor.MiddleCenter;
        bHlg.childControlWidth = true;
        bHlg.childControlHeight = true;
        bHlg.childForceExpandWidth = false;
        bHlg.childForceExpandHeight = false;

        UIMaskedFillBar bar = H.CreateMaskedBar("Bar", botRow.transform, theme, theme.sandstone, fillColor, 26f);
        UIButtonVisual resetBtn = H.CreateStickerButton("ResetBtn", botRow.transform, theme, theme.sandWash, theme.caramel, theme.chestnut, resetText, null, 240f, 96f);

        return new ProgressView.PillarCardRefs
        {
            titleLabel = title,
            ratioLabel = ratio,
            fillBar = bar,
            completedCheck = check.gameObject,
            resetButton = resetBtn
        };
    }

    private static (GameObject card, TMP_Text title, TMP_Text body, UIButtonVisual primary, UIButtonVisual secondary, GameObject secObj)
        CreateSystemDialogCard(
            string name,
            Transform parent,
            UITheme theme,
            string primaryText,
            string secondaryText,
            bool primaryIsDanger = false,
            bool secondaryIsDanger = false)
    {
        GameObject card = H.CreateStickerCard(name, parent, theme, theme.ivory, theme.taupe, theme.taupe, out RectTransform face, out _);
        var rect = card.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(900f, 520f);

        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(36, 36, 36, 36);
        vlg.spacing = 24f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        var title = H.CreateLabel("Title", face, theme.fontDisplay, theme.headingSize, theme.chestnut, TextAlignmentOptions.Center, name);
        var body = H.CreateLabel("Body", face, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, string.Empty);

        GameObject btnRow = H.CreateChild("Buttons", face, typeof(HorizontalLayoutGroup));
        btnRow.GetComponent<HorizontalLayoutGroup>().spacing = 18f;
        btnRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
        Color pFace = primaryIsDanger ? theme.brickRed : theme.chestnut;
        Color pLip = primaryIsDanger ? theme.brickDark : theme.walnut;
        UIButtonVisual pBtn = H.CreateStickerButton("PrimaryBtn", btnRow.transform, theme, pFace, pLip, Color.white, primaryText, null, 200f, 108f);

        Color sFace = secondaryIsDanger ? theme.brickRed : theme.ivory;
        Color sLip = secondaryIsDanger ? theme.brickDark : theme.taupe;
        Color sInk = secondaryIsDanger ? Color.white : theme.moss;
        Color sBorder = secondaryIsDanger ? theme.brickRed : theme.taupe;
        UIButtonVisual sBtn = H.CreateStickerButton("SecondaryBtn", btnRow.transform, theme, sFace, sLip, sInk, secondaryText ?? "Cancel", null, 200f, 108f, borderColor: sBorder);

        card.SetActive(false);
        return (card, title, body, pBtn, sBtn, sBtn.gameObject);
    }
}
