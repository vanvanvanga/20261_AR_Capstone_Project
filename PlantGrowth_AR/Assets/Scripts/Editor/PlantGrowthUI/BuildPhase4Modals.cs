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

/// <summary>Phase 4 editor tool that builds UI_ComparisonModal and UI_QuizModal, mounts them in PlantARHudCanvas, and verifies all refs.</summary>
public static class BuildPhase4Modals
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string PrefabsFolder = "Assets/Prefabs/UI/PlantGrowth";
    private const string HudPrefabPath = PrefabsFolder + "/PlantARHudCanvas.prefab";
    private const string ComparePrefabPath = PrefabsFolder + "/UI_ComparisonModal.prefab";
    private const string QuizPrefabPath = PrefabsFolder + "/UI_QuizModal.prefab";

    [Serializable]
    private class QuizJsonCheck
    {
        public QuestionCheck[] questions;
    }

    [Serializable]
    private class QuestionCheck
    {
        public string question;
        public string[] options;
        public int answer;
        public string explanation;
    }

    [MenuItem("PlantGrowth/UI/Phase 4 - Build Comparison & Quiz Modals")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before building Phase 4 modals.");

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing UITheme at {ThemePath}.");
        if (!theme.HasAllRequiredAssets(out string missing))
            throw new InvalidOperationException($"UITheme is missing required asset: {missing}");

        BuildComparisonModalPrefab(theme);
        BuildQuizModalPrefab(theme);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        MountIntoHudPrefab();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Failed to save AR_BeanTracking.unity after Phase 4 modal integration.");

        VerifyPhase4();
        Debug.Log("[BuildPhase4Modals] Phase 4 Comparison and Quiz modals built and verified.");
    }

    [MenuItem("PlantGrowth/UI/Phase 4 - Verify Phase 4")]
    public static void VerifyPhase4()
    {
        BuildPhase3ViewportTools.VerifyPhase3();

        // Verify PlantQuiz.json data contract (FR-18)
        TextAsset quizJson = Resources.Load<TextAsset>("PlantQuiz")
            ?? throw new InvalidOperationException("Missing Resources/PlantQuiz.json.");
        QuizJsonCheck parsed = JsonUtility.FromJson<QuizJsonCheck>(quizJson.text);
        if (parsed == null || parsed.questions == null || parsed.questions.Length < 8)
            throw new InvalidOperationException("Resources/PlantQuiz.json must contain at least 8 valid questions.");
        for (int i = 0; i < parsed.questions.Length; i++)
        {
            QuestionCheck q = parsed.questions[i];
            if (string.IsNullOrEmpty(q.question) || q.options == null || q.options.Length != 4 || q.answer < 0 || q.answer >= 4)
                throw new InvalidOperationException($"Invalid question entry at index {i} in PlantQuiz.json.");
        }

        VerifyModalPrefab<ComparisonModalView>(ComparePrefabPath);
        VerifyModalPrefab<QuizModalView>(QuizPrefabPath);

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject hudRoot = scene.GetRootGameObjects().FirstOrDefault(r => r.GetComponent<PlantARHudCoordinator>() != null)
            ?? throw new InvalidOperationException("PlantARHudCanvas not found in AR_BeanTracking.unity.");

        if (hudRoot.GetComponentInChildren<Phase4ModalPlaceholderView>(true) != null)
            throw new InvalidOperationException("Phase4ModalPlaceholderView should be replaced by Phase 4 modals.");

        var compare = hudRoot.GetComponentInChildren<ComparisonModalView>(true)
            ?? throw new InvalidOperationException("ComparisonModalView missing from PlantARHudCanvas.");
        var quiz = hudRoot.GetComponentInChildren<QuizModalView>(true)
            ?? throw new InvalidOperationException("QuizModalView missing from PlantARHudCanvas.");

        if (!compare.IsFullyWired(out string missingCompare))
            throw new InvalidOperationException($"ComparisonModalView missing wired reference: {missingCompare}");
        if (!quiz.IsFullyWired(out string missingQuiz))
            throw new InvalidOperationException($"QuizModalView missing wired reference: {missingQuiz}");

        Debug.Log($"[VerifyPhase4] PASS: UI_ComparisonModal, UI_QuizModal, and {parsed.questions.Length} quiz questions verified.");
    }

    private static void VerifyModalPrefab<T>(string path) where T : Component
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path)
            ?? throw new InvalidOperationException($"Missing prefab at {path}");
        if (prefab.GetComponent<T>() == null)
            throw new InvalidOperationException($"Prefab {path} is missing {typeof(T).Name}.");
        if (prefab.GetComponentsInChildren<Text>(true).Length > 0)
            throw new InvalidOperationException($"Prefab {path} contains legacy UnityEngine.UI.Text.");
    }

    private static void MountIntoHudPrefab()
    {
        GameObject hudRoot = PrefabUtility.LoadPrefabContents(HudPrefabPath);
        try
        {
            var coordinator = hudRoot.GetComponent<PlantARHudCoordinator>()
                ?? throw new InvalidOperationException("PlantARHudCanvas.prefab missing PlantARHudCoordinator.");

            Transform modalHost = hudRoot.transform.Find("SafeArea/ModalHost")
                ?? throw new InvalidOperationException("PlantARHudCanvas.prefab missing SafeArea/ModalHost.");

            var placeholder = modalHost.GetComponent<Phase4ModalPlaceholderView>();
            if (placeholder != null)
                Object.DestroyImmediate(placeholder);

            for (int i = modalHost.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(modalHost.GetChild(i).gameObject);

            GameObject compareObj = InstantiatePrefabByPath(ComparePrefabPath, modalHost, "ComparisonModal");
            var compareSo = new SerializedObject(compareObj.GetComponent<ComparisonModalView>());
            compareSo.FindProperty("coordinator").objectReferenceValue = coordinator;
            compareSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject quizObj = InstantiatePrefabByPath(QuizPrefabPath, modalHost, "QuizModal");
            var quizSo = new SerializedObject(quizObj.GetComponent<QuizModalView>());
            quizSo.FindProperty("coordinator").objectReferenceValue = coordinator;
            quizSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(hudRoot, HudPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hudRoot);
        }
    }

    // ------------------------------------------------------------------
    // 1. UI_ComparisonModal.prefab
    // ------------------------------------------------------------------

    private static void BuildComparisonModalPrefab(UITheme theme)
    {
        var root = new GameObject("UI_ComparisonModal", typeof(RectTransform), typeof(ComparisonModalView));
        try
        {
            StretchFull(root.GetComponent<RectTransform>());
            GameObject content = CreateChild("Content", root.transform, typeof(Image));
            StretchFull(content.GetComponent<RectTransform>());
            var bg = content.GetComponent<Image>();
            bg.color = theme.modalCanvas;

            // Header (top 0..140)
            GameObject header = CreateChild("Header", content.transform, typeof(HorizontalLayoutGroup));
            var headerRect = header.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.offsetMin = new Vector2(0f, -140f);
            headerRect.offsetMax = Vector2.zero;

            var headerHlg = header.GetComponent<HorizontalLayoutGroup>();
            headerHlg.padding = new RectOffset(28, 24, 20, 16);
            headerHlg.spacing = 12f;
            headerHlg.childAlignment = TextAnchor.MiddleLeft;
            headerHlg.childControlWidth = true;
            headerHlg.childControlHeight = true;
            headerHlg.childForceExpandWidth = false;
            headerHlg.childForceExpandHeight = false;

            GameObject titleCol = CreateChild("TitleColumn", header.transform, typeof(VerticalLayoutGroup), typeof(LayoutElement));
            titleCol.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var titleVlg = titleCol.GetComponent<VerticalLayoutGroup>();
            titleVlg.spacing = 4f;
            titleVlg.childControlWidth = true;
            titleVlg.childControlHeight = true;
            titleVlg.childForceExpandWidth = true;
            titleVlg.childForceExpandHeight = false;

            CreateTmpText("Title", titleCol.transform, "Compare Results", theme.fontBold, 38f, theme.modalInk, TextAlignmentOptions.Left);
            TMP_Text savedCountBadge = CreateTmpText("SavedBadge", titleCol.transform, "0/6 saved", theme.fontSemiBold, 22f, theme.modalMuted, TextAlignmentOptions.Left);

            UIButtonVisual clearBtn = CreateActionPill(header.transform, "ClearButton", "Clear", null,
                theme.dangerTint, theme.danger, theme.danger, Color.white, theme, width: 136f);
            UIButtonVisual closeBtn = CreateIconBtn(header.transform, "CloseButton", theme.iconClose, theme);
            closeBtn.ConfigureColors(theme.modalSurface, theme.modalInk, theme.emerald, Color.white, theme.modalBorder);

            // ScrollRect Body
            var (scroll, scrollContent) = CreateVerticalScroll(content.transform, "BodyScroll", 68f, 140f, 28, 28, 12, 28, 18f);

            // Empty State Card
            GameObject emptyCard = InstantiatePrefab("UI_LightCard", scrollContent, "EmptyStateCard");
            emptyCard.GetComponent<VerticalLayoutGroup>().spacing = 16f;
            TMP_Text emptyTitle = CreateTmpText("EmptyTitle", emptyCard.transform, "No Saved Experiments Yet", theme.fontBold, 32f, theme.modalInk, TextAlignmentOptions.Left, wrap: true);
            TMP_Text emptyBody = CreateTmpText("EmptyBody", emptyCard.transform, "Save two completed runs to compare.", theme.fontRegular, 25f, theme.modalMuted, TextAlignmentOptions.Left, wrap: true);
            UIButtonVisual emptyBackBtn = CreateActionPill(emptyCard.transform, "EmptyBackButton", "Back to AR Lab", theme.iconLeaf,
                theme.emerald, Color.white, theme.emeraldDark, Color.white, theme, flexible: true);

            // Comparison Content
            GameObject compContent = CreateChild("ComparisonContent", scrollContent, typeof(VerticalLayoutGroup));
            var compVlg = compContent.GetComponent<VerticalLayoutGroup>();
            compVlg.spacing = 18f;
            compVlg.childControlWidth = true;
            compVlg.childControlHeight = true;
            compVlg.childForceExpandWidth = true;
            compVlg.childForceExpandHeight = false;

            // Selector Row
            GameObject selectorRow = CreateChild("SelectorRow", compContent.transform, typeof(HorizontalLayoutGroup));
            var selHlg = selectorRow.GetComponent<HorizontalLayoutGroup>();
            selHlg.spacing = 12f;
            selHlg.childControlWidth = true;
            selHlg.childControlHeight = true;
            selHlg.childForceExpandWidth = true;
            selHlg.childForceExpandHeight = false;

            var (selABtn, selALabel) = CreateSelectorChip(selectorRow.transform, "SelectorA", "A", theme.emeraldTint, theme.emeraldDark, theme);
            var (selBBtn, selBLabel) = CreateSelectorChip(selectorRow.transform, "SelectorB", "B", theme.compareTealTint, theme.compareTeal, theme);

            // Summary Row
            GameObject summaryRow = CreateChild("SummaryRow", compContent.transform, typeof(HorizontalLayoutGroup));
            var sumHlg = summaryRow.GetComponent<HorizontalLayoutGroup>();
            sumHlg.spacing = 12f;
            sumHlg.childControlWidth = true;
            sumHlg.childControlHeight = true;
            sumHlg.childForceExpandWidth = true;
            sumHlg.childForceExpandHeight = false;

            var (sumALabel, swatchA, colorALabel) = CreateSummaryCard(summaryRow.transform, "SummaryCardA", "Experiment A", theme.emeraldTint, theme.emeraldDark, theme);
            var (sumBLabel, swatchB, colorBLabel) = CreateSummaryCard(summaryRow.transform, "SummaryCardB", "Experiment B", theme.compareTealTint, theme.compareTeal, theme);

            // Metrics Card
            GameObject metricsCard = InstantiatePrefab("UI_LightCard", compContent.transform, "MetricsCard");
            metricsCard.GetComponent<VerticalLayoutGroup>().spacing = 20f;
            string[] metricTitles = { "Growth Progress", "Primary Root Length", "Hypocotyl Length", "Cotyledon Opening" };
            var metricRows = new ComparisonModalView.MetricRowRefs[4];
            for (int i = 0; i < 4; i++)
                metricRows[i] = CreateMetricBlock(metricsCard.transform, $"Metric_{i + 1}", metricTitles[i], theme);

            // Conclusion Card
            GameObject conclusionCard = InstantiatePrefab("UI_LightCard", compContent.transform, "ConclusionCard");
            conclusionCard.GetComponent<Image>().color = theme.emeraldTint;
            conclusionCard.transform.Find("Border").GetComponent<Image>().color = theme.emerald;
            CreateTmpText("ConclusionHeading", conclusionCard.transform, "What the Results Show", theme.fontBold, 28f, theme.emeraldDark, TextAlignmentOptions.Left);
            TMP_Text conclusionLabel = CreateTmpText("ConclusionLabel", conclusionCard.transform, "Summary", theme.fontRegular, 24f, theme.modalInk, TextAlignmentOptions.Left, wrap: true);

            // Footer Disclaimer
            GameObject footer = CreateChild("Footer", content.transform, typeof(RectTransform));
            var footerRect = footer.GetComponent<RectTransform>();
            footerRect.anchorMin = new Vector2(0f, 0f);
            footerRect.anchorMax = new Vector2(1f, 0f);
            footerRect.offsetMin = new Vector2(28f, 10f);
            footerRect.offsetMax = new Vector2(-28f, 62f);
            TMP_Text disc = CreateTmpText("Disclaimer", footer.transform,
                "Results are educational simulation outputs, not experimental measurements.", theme.fontRegular, 20f, theme.modalMuted, TextAlignmentOptions.Center, wrap: true);
            StretchFull(disc.rectTransform);

            // Picker Sheet Overlay
            GameObject pickerOverlay = CreateChild("PickerOverlay", content.transform, typeof(RectTransform));
            StretchFull(pickerOverlay.GetComponent<RectTransform>());
            Button pickerBackdrop = CreateBackdrop(pickerOverlay.transform, theme.modalBackdrop);

            GameObject pickerCard = InstantiatePrefab("UI_LightCard", pickerOverlay.transform, "PickerCard");
            var pickerRect = pickerCard.GetComponent<RectTransform>();
            pickerRect.anchorMin = new Vector2(0f, 0f);
            pickerRect.anchorMax = new Vector2(1f, 0f);
            pickerRect.pivot = new Vector2(0.5f, 0f);
            pickerRect.offsetMin = new Vector2(20f, 20f);
            pickerRect.offsetMax = new Vector2(-20f, 700f);
            pickerCard.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GameObject pickerHeader = CreateChild("PickerHeader", pickerCard.transform, typeof(HorizontalLayoutGroup));
            var phHlg = pickerHeader.GetComponent<HorizontalLayoutGroup>();
            phHlg.spacing = 12f;
            phHlg.childAlignment = TextAnchor.MiddleLeft;
            phHlg.childControlWidth = true;
            phHlg.childControlHeight = true;
            phHlg.childForceExpandWidth = false;
            phHlg.childForceExpandHeight = false;

            TMP_Text pickerTitle = CreateTmpText("PickerTitle", pickerHeader.transform, "Choose Experiment", theme.fontBold, 30f, theme.modalInk, TextAlignmentOptions.Left);
            pickerTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            UIButtonVisual pickerClose = CreateIconBtn(pickerHeader.transform, "PickerCloseButton", theme.iconClose, theme);
            pickerClose.ConfigureColors(theme.modalSurfaceSubtle, theme.modalInk, theme.emerald, Color.white, theme.modalBorder);

            GameObject pickerList = CreateChild("PickerList", pickerCard.transform, typeof(VerticalLayoutGroup));
            var plVlg = pickerList.GetComponent<VerticalLayoutGroup>();
            plVlg.spacing = 10f;
            plVlg.childControlWidth = true;
            plVlg.childControlHeight = true;
            plVlg.childForceExpandWidth = true;
            plVlg.childForceExpandHeight = false;

            GameObject pickerRowObj = InstantiatePrefab("UI_OptionChip", pickerList.transform, "PickerRowTemplate");
            pickerRowObj.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            var pickerTemplate = pickerRowObj.GetComponent<UIButtonVisual>();
            pickerTemplate.Label.alignment = TextAlignmentOptions.Left;
            pickerRowObj.SetActive(false);
            pickerOverlay.SetActive(false);

            // Clear Confirmation Overlay
            var (clearOverlay, clearBackdrop, cancelClear, confirmClear) = BuildConfirmOverlay(
                content.transform,
                "ClearConfirmOverlay",
                "Clear all saved results?",
                "This removes all experiment snapshots saved during this session.",
                "Cancel",
                "Clear All",
                theme);

            content.SetActive(false);

            root.GetComponent<ComparisonModalView>().Wire(
                null, content, scroll, savedCountBadge, closeBtn, clearBtn,
                emptyCard, emptyTitle, emptyBody, emptyBackBtn,
                compContent, selABtn, selALabel, selBBtn, selBLabel,
                sumALabel, swatchA, colorALabel, sumBLabel, swatchB, colorBLabel,
                metricRows, conclusionLabel,
                pickerOverlay, pickerBackdrop, pickerTitle, pickerList.transform, pickerTemplate, pickerClose,
                clearOverlay, clearBackdrop, cancelClear, confirmClear);

            PrefabUtility.SaveAsPrefabAsset(root, ComparePrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ------------------------------------------------------------------
    // 2. UI_QuizModal.prefab
    // ------------------------------------------------------------------

    private static void BuildQuizModalPrefab(UITheme theme)
    {
        var root = new GameObject("UI_QuizModal", typeof(RectTransform), typeof(QuizModalView));
        try
        {
            StretchFull(root.GetComponent<RectTransform>());
            GameObject content = CreateChild("Content", root.transform, typeof(Image));
            StretchFull(content.GetComponent<RectTransform>());
            content.GetComponent<Image>().color = theme.modalCanvas;

            // Header (top 0..176)
            GameObject header = CreateChild("Header", content.transform, typeof(VerticalLayoutGroup));
            var headerRect = header.GetComponent<RectTransform>();
            headerRect.anchorMin = new Vector2(0f, 1f);
            headerRect.anchorMax = new Vector2(1f, 1f);
            headerRect.pivot = new Vector2(0.5f, 1f);
            headerRect.offsetMin = new Vector2(0f, -176f);
            headerRect.offsetMax = Vector2.zero;

            var headerVlg = header.GetComponent<VerticalLayoutGroup>();
            headerVlg.padding = new RectOffset(28, 24, 20, 10);
            headerVlg.spacing = 12f;
            headerVlg.childControlWidth = true;
            headerVlg.childControlHeight = true;
            headerVlg.childForceExpandWidth = true;
            headerVlg.childForceExpandHeight = false;

            GameObject topRow = CreateChild("TopRow", header.transform, typeof(HorizontalLayoutGroup));
            var topHlg = topRow.GetComponent<HorizontalLayoutGroup>();
            topHlg.spacing = 12f;
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;
            topHlg.childForceExpandHeight = false;

            GameObject titleCol = CreateChild("TitleCol", topRow.transform, typeof(VerticalLayoutGroup), typeof(LayoutElement));
            titleCol.GetComponent<LayoutElement>().flexibleWidth = 1f;
            var tcVlg = titleCol.GetComponent<VerticalLayoutGroup>();
            tcVlg.spacing = 4f;
            tcVlg.childControlWidth = true;
            tcVlg.childControlHeight = true;
            tcVlg.childForceExpandWidth = true;
            tcVlg.childForceExpandHeight = false;

            TMP_Text titleLabel = CreateTmpText("QuizTitle", titleCol.transform, "Mung Bean Germination Quiz", theme.fontBold, 34f, theme.modalInk, TextAlignmentOptions.Left);

            GameObject metaRow = CreateChild("MetaRow", titleCol.transform, typeof(HorizontalLayoutGroup));
            var metaHlg = metaRow.GetComponent<HorizontalLayoutGroup>();
            metaHlg.spacing = 16f;
            metaHlg.childAlignment = TextAnchor.MiddleLeft;
            metaHlg.childControlWidth = true;
            metaHlg.childControlHeight = true;
            metaHlg.childForceExpandWidth = false;
            metaHlg.childForceExpandHeight = false;

            TMP_Text progressText = CreateTmpText("ProgressText", metaRow.transform, "Question 1 of 10", theme.fontSemiBold, 23f, theme.modalMuted, TextAlignmentOptions.Left);
            TMP_Text scoreBadge = CreateTmpText("ScoreBadge", metaRow.transform, "Score 0", theme.fontBold, 23f, theme.quizAccent, TextAlignmentOptions.Left);

            UIButtonVisual closeBtn = CreateIconBtn(topRow.transform, "CloseButton", theme.iconClose, theme);
            closeBtn.ConfigureColors(theme.modalSurface, theme.modalInk, theme.emerald, Color.white, theme.modalBorder);

            // Segmented Progress Bar
            GameObject segmentsRoot = CreateChild("ProgressSegments", header.transform, typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            segmentsRoot.GetComponent<LayoutElement>().preferredHeight = 14f;
            var segHlg = segmentsRoot.GetComponent<HorizontalLayoutGroup>();
            segHlg.spacing = 6f;
            segHlg.childControlWidth = true;
            segHlg.childControlHeight = true;
            segHlg.childForceExpandWidth = true;
            segHlg.childForceExpandHeight = true;

            GameObject segObj = CreateChild("SegmentTemplate", segmentsRoot.transform, typeof(Image), typeof(LayoutElement));
            segObj.GetComponent<LayoutElement>().minHeight = 12f;
            var segImg = segObj.GetComponent<Image>();
            segImg.sprite = theme.barTrackSprite;
            segImg.type = Image.Type.Sliced;
            segImg.color = theme.modalBorder;
            segImg.raycastTarget = false;
            segObj.SetActive(false);

            // ScrollRect Body
            var (scroll, scrollContent) = CreateVerticalScroll(content.transform, "ContentScroll", 24f, 176f, 28, 28, 12, 32, 16f);

            // Question View
            GameObject questionView = CreateChild("QuestionView", scrollContent, typeof(VerticalLayoutGroup));
            var qVlg = questionView.GetComponent<VerticalLayoutGroup>();
            qVlg.spacing = 14f;
            qVlg.childControlWidth = true;
            qVlg.childControlHeight = true;
            qVlg.childForceExpandWidth = true;
            qVlg.childForceExpandHeight = false;

            GameObject qCard = InstantiatePrefab("UI_LightCard", questionView.transform, "QuestionCard");
            TMP_Text questionLabel = CreateTmpText("QuestionLabel", qCard.transform, "Question text", theme.fontBold, 30f, theme.modalInk, TextAlignmentOptions.Left, wrap: true);

            var optionRefs = new QuizModalView.QuizOptionRefs[4];
            for (int i = 0; i < 4; i++)
                optionRefs[i] = CreateQuizOptionCard(questionView.transform, $"Option_{i + 1}", theme);

            // Feedback Card
            GameObject fbCard = InstantiatePrefab("UI_LightCard", questionView.transform, "FeedbackCard");
            var fbBg = fbCard.GetComponent<Image>();
            fbBg.color = theme.emeraldTint;
            fbCard.GetComponent<VerticalLayoutGroup>().spacing = 8f;

            GameObject fbHeader = CreateChild("FeedbackHeader", fbCard.transform, typeof(HorizontalLayoutGroup));
            var fbhHlg = fbHeader.GetComponent<HorizontalLayoutGroup>();
            fbhHlg.spacing = 10f;
            fbhHlg.childAlignment = TextAnchor.MiddleLeft;
            fbhHlg.childControlWidth = true;
            fbhHlg.childControlHeight = true;
            fbhHlg.childForceExpandWidth = false;
            fbhHlg.childForceExpandHeight = false;

            Image fbIcon = CreateIcon(fbHeader.transform, "FeedbackIcon", theme.iconCheck, 32f, theme.emeraldDark);
            TMP_Text fbHeading = CreateTmpText("FeedbackHeading", fbHeader.transform, "Correct!", theme.fontBold, 26f, theme.emeraldDark, TextAlignmentOptions.Left);
            TMP_Text fbBody = CreateTmpText("FeedbackBody", fbCard.transform, "Explanation", theme.fontRegular, 24f, theme.modalInk, TextAlignmentOptions.Left, wrap: true);
            fbCard.SetActive(false);

            UIButtonVisual nextBtn = CreateActionPill(questionView.transform, "NextButton", "Next Question", null,
                theme.quizAccent, Color.white, theme.quizDark, Color.white, theme, flexible: true);

            // Summary View
            GameObject summaryView = CreateChild("SummaryView", scrollContent, typeof(VerticalLayoutGroup));
            var sumVlg = summaryView.GetComponent<VerticalLayoutGroup>();
            sumVlg.spacing = 16f;
            sumVlg.childControlWidth = true;
            sumVlg.childControlHeight = true;
            sumVlg.childForceExpandWidth = true;
            sumVlg.childForceExpandHeight = false;

            GameObject heroCard = InstantiatePrefab("UI_LightCard", summaryView.transform, "ScoreHeroCard");
            heroCard.GetComponent<Image>().color = theme.quizTint;
            heroCard.transform.Find("Border").GetComponent<Image>().color = theme.quizAccent;
            heroCard.GetComponent<VerticalLayoutGroup>().spacing = 8f;
            TMP_Text sumScore = CreateTmpText("ScoreLabel", heroCard.transform, "10 / 10", theme.fontBold, 54f, theme.quizDark, TextAlignmentOptions.Center);
            TMP_Text sumAccuracy = CreateTmpText("AccuracyLabel", heroCard.transform, "100% Accuracy", theme.fontBold, 26f, theme.quizAccent, TextAlignmentOptions.Center);
            TMP_Text sumMessage = CreateTmpText("MessageLabel", heroCard.transform, "Summary message", theme.fontRegular, 24f, theme.modalInk, TextAlignmentOptions.Center, wrap: true);

            GameObject perfectBanner = InstantiatePrefab("UI_LightCard", summaryView.transform, "PerfectBanner");
            perfectBanner.GetComponent<Image>().color = theme.emeraldTint;
            perfectBanner.transform.Find("Border").GetComponent<Image>().color = theme.emerald;
            CreateTmpText("PerfectText", perfectBanner.transform,
                "Perfect Score! You mastered every mung bean germination concept.", theme.fontSemiBold, 25f, theme.emeraldDark, TextAlignmentOptions.Center, wrap: true);
            perfectBanner.SetActive(false);

            GameObject reviewList = CreateChild("ReviewList", summaryView.transform, typeof(VerticalLayoutGroup));
            var rlVlg = reviewList.GetComponent<VerticalLayoutGroup>();
            rlVlg.spacing = 12f;
            rlVlg.childControlWidth = true;
            rlVlg.childControlHeight = true;
            rlVlg.childForceExpandWidth = true;
            rlVlg.childForceExpandHeight = false;

            GameObject reviewTemplate = InstantiatePrefab("UI_LightCard", reviewList.transform, "ReviewCardTemplate");
            reviewTemplate.GetComponent<VerticalLayoutGroup>().spacing = 8f;
            CreateTmpText("QuestionText", reviewTemplate.transform, "Question", theme.fontBold, 24f, theme.modalInk, TextAlignmentOptions.Left, wrap: true);
            CreateTmpText("YourAnswerText", reviewTemplate.transform, "Your answer", theme.fontSemiBold, 22f, theme.danger, TextAlignmentOptions.Left, wrap: true);
            CreateTmpText("CorrectAnswerText", reviewTemplate.transform, "Correct answer", theme.fontSemiBold, 22f, theme.emeraldDark, TextAlignmentOptions.Left, wrap: true);
            CreateTmpText("ExplanationText", reviewTemplate.transform, "Explanation", theme.fontRegular, 22f, theme.modalMuted, TextAlignmentOptions.Left, wrap: true);
            reviewTemplate.SetActive(false);

            GameObject summaryActions = CreateChild("SummaryActions", summaryView.transform, typeof(HorizontalLayoutGroup));
            var saHlg = summaryActions.GetComponent<HorizontalLayoutGroup>();
            saHlg.spacing = 12f;
            saHlg.childControlWidth = true;
            saHlg.childControlHeight = true;
            saHlg.childForceExpandWidth = true;
            saHlg.childForceExpandHeight = false;

            UIButtonVisual retryBtn = CreateActionPill(summaryActions.transform, "RetryButton", "Try Again", theme.iconReplay,
                theme.quizAccent, Color.white, theme.quizDark, Color.white, theme, flexible: true);
            UIButtonVisual backBtn = CreateActionPill(summaryActions.transform, "BackToARButton", "Back to AR", theme.iconLeaf,
                theme.emerald, Color.white, theme.emeraldDark, Color.white, theme, flexible: true);

            summaryView.SetActive(false);

            // Exit Confirmation Overlay
            var (exitOverlay, exitBackdrop, keepGoing, confirmExit) = BuildConfirmOverlay(
                content.transform,
                "ExitConfirmOverlay",
                "Leave quiz?",
                "Your current quiz progress will be reset.",
                "Keep Going",
                "Exit Quiz",
                theme);

            content.SetActive(false);

            root.GetComponent<QuizModalView>().Wire(
                null, content, titleLabel, progressText, scoreBadge, closeBtn,
                segmentsRoot.transform, segImg, scroll, questionView, questionLabel, optionRefs,
                fbCard, fbBg, fbIcon, fbHeading, fbBody, nextBtn,
                summaryView, sumScore, sumAccuracy, sumMessage, perfectBanner, reviewList.transform, reviewTemplate,
                retryBtn, backBtn, exitOverlay, exitBackdrop, keepGoing, confirmExit);

            PrefabUtility.SaveAsPrefabAsset(root, QuizPrefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private static (Button button, TMP_Text label) CreateSelectorChip(Transform parent, string name, string tag, Color tagBg, Color tagFg, UITheme theme)
    {
        GameObject chip = CreateChild(name, parent, typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        var le = chip.GetComponent<LayoutElement>();
        le.minHeight = theme.minTouchTarget;
        le.preferredHeight = theme.minTouchTarget;
        le.flexibleWidth = 1f;

        var bg = chip.GetComponent<Image>();
        bg.sprite = theme.cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = theme.modalSurface;

        var btn = chip.GetComponent<Button>();
        ConfigureSimpleButton(btn, bg);

        var hlg = chip.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(14, 14, 12, 12);
        hlg.spacing = 10f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject tagPill = CreateChild("Tag", chip.transform, typeof(Image), typeof(LayoutElement));
        var tagLe = tagPill.GetComponent<LayoutElement>();
        tagLe.minWidth = 42f;
        tagLe.minHeight = 42f;
        tagLe.preferredWidth = 42f;
        tagLe.preferredHeight = 42f;
        var tagImg = tagPill.GetComponent<Image>();
        tagImg.sprite = theme.circleSprite;
        tagImg.color = tagBg;
        tagImg.raycastTarget = false;

        TMP_Text tagTxt = CreateTmpText("TagTxt", tagPill.transform, tag, theme.fontBold, 22f, tagFg, TextAlignmentOptions.Center);
        StretchFull(tagTxt.rectTransform);

        TMP_Text label = CreateTmpText("Value", chip.transform, "Select", theme.fontSemiBold, 22f, theme.modalInk, TextAlignmentOptions.Left);
        label.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        CreateIcon(chip.transform, "Chevron", theme.iconChevronDown, 20f, theme.modalMuted);
        return (btn, label);
    }

    private static (TMP_Text summary, Image swatch, TMP_Text colorLabel) CreateSummaryCard(Transform parent, string name,
        string badgeTitle, Color badgeBg, Color badgeFg, UITheme theme)
    {
        GameObject card = InstantiatePrefab("UI_LightCard", parent, name);
        card.AddComponent<LayoutElement>().flexibleWidth = 1f;
        card.GetComponent<VerticalLayoutGroup>().spacing = 10f;

        GameObject pill = InstantiatePrefab("UI_BadgePill", card.transform, "SlotBadge");
        pill.GetComponent<Image>().color = badgeBg;
        pill.transform.Find("Dot").GetComponent<Image>().color = badgeFg;
        TMP_Text pillLbl = pill.transform.Find("Label").GetComponent<TMP_Text>();
        pillLbl.text = badgeTitle;
        pillLbl.color = badgeFg;

        TMP_Text summary = CreateTmpText("SummaryText", card.transform, "Summary", theme.fontRegular, 22f, theme.modalInk, TextAlignmentOptions.Left, wrap: true);

        GameObject colorRow = CreateChild("LeafColorRow", card.transform, typeof(HorizontalLayoutGroup));
        var crHlg = colorRow.GetComponent<HorizontalLayoutGroup>();
        crHlg.spacing = 10f;
        crHlg.childAlignment = TextAnchor.MiddleLeft;
        crHlg.childControlWidth = true;
        crHlg.childControlHeight = true;
        crHlg.childForceExpandWidth = false;
        crHlg.childForceExpandHeight = false;

        Image swatch = CreateIcon(colorRow.transform, "LeafSwatch", theme.circleSprite, 24f, theme.emerald);
        TMP_Text colorLabel = CreateTmpText("LeafColorLabel", colorRow.transform, "Leaf: Green", theme.fontSemiBold, 21f, theme.modalMuted, TextAlignmentOptions.Left, wrap: true);
        colorLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        return (summary, swatch, colorLabel);
    }

    private static ComparisonModalView.MetricRowRefs CreateMetricBlock(Transform parent, string name, string title, UITheme theme)
    {
        GameObject block = CreateChild(name, parent, typeof(VerticalLayoutGroup));
        var bVlg = block.GetComponent<VerticalLayoutGroup>();
        bVlg.spacing = 8f;
        bVlg.childControlWidth = true;
        bVlg.childControlHeight = true;
        bVlg.childForceExpandWidth = true;
        bVlg.childForceExpandHeight = false;

        GameObject headerRow = CreateChild("HeaderRow", block.transform, typeof(HorizontalLayoutGroup));
        var hHlg = headerRow.GetComponent<HorizontalLayoutGroup>();
        hHlg.spacing = 10f;
        hHlg.childAlignment = TextAnchor.MiddleLeft;
        hHlg.childControlWidth = true;
        hHlg.childControlHeight = true;
        hHlg.childForceExpandWidth = false;
        hHlg.childForceExpandHeight = false;

        TMP_Text titleTxt = CreateTmpText("MetricTitle", headerRow.transform, title, theme.fontBold, 26f, theme.modalInk, TextAlignmentOptions.Left);
        titleTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject deltaPill = CreateChild("DeltaPill", headerRow.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var dpImg = deltaPill.GetComponent<Image>();
        dpImg.sprite = theme.pillSprite;
        dpImg.type = Image.Type.Sliced;
        dpImg.color = theme.modalSurfaceSubtle;
        dpImg.raycastTarget = false;
        var dpHlg = deltaPill.GetComponent<HorizontalLayoutGroup>();
        dpHlg.padding = new RectOffset(14, 14, 4, 4);
        deltaPill.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        TMP_Text deltaLabel = CreateTmpText("DeltaLabel", deltaPill.transform, "Same", theme.fontSemiBold, 20f, theme.modalMuted, TextAlignmentOptions.Center);

        GameObject barsRow = CreateChild("BarsRow", block.transform, typeof(HorizontalLayoutGroup));
        var brHlg = barsRow.GetComponent<HorizontalLayoutGroup>();
        brHlg.spacing = 16f;
        brHlg.childControlWidth = true;
        brHlg.childControlHeight = true;
        brHlg.childForceExpandWidth = true;
        brHlg.childForceExpandHeight = false;

        var (valA, barA) = CreateBarColumn(barsRow.transform, "SeriesA", "A", theme.emeraldTint, theme.emerald, theme);
        var (valB, barB) = CreateBarColumn(barsRow.transform, "SeriesB", "B", theme.compareTealTint, theme.compareTeal, theme);

        return new ComparisonModalView.MetricRowRefs
        {
            valueA = valA,
            valueB = valB,
            deltaLabel = deltaLabel,
            barA = barA,
            barB = barB
        };
    }

    private static (TMP_Text valueLabel, UIMaskedFillBar bar) CreateBarColumn(Transform parent, string name, string key,
        Color trackColor, Color fillColor, UITheme theme)
    {
        GameObject col = CreateChild(name, parent, typeof(VerticalLayoutGroup));
        var vlg = col.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 6f;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        GameObject row = CreateChild("ValueRow", col.transform, typeof(HorizontalLayoutGroup));
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        CreateTmpText("Key", row.transform, key, theme.fontBold, 22f, fillColor, TextAlignmentOptions.Left);
        TMP_Text val = CreateTmpText("Value", row.transform, "0", theme.fontSemiBold, 22f, theme.modalInk, TextAlignmentOptions.Right);
        val.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject barObj = InstantiatePrefab("UI_MaskedProgressBar", col.transform, "Bar");
        var bar = barObj.GetComponent<UIMaskedFillBar>();
        bar.SetColors(trackColor, fillColor);
        bar.SetProgress(0.5f);

        return (val, bar);
    }

    private static QuizModalView.QuizOptionRefs CreateQuizOptionCard(Transform parent, string name, UITheme theme)
    {
        GameObject card = CreateChild(name, parent, typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        var le = card.GetComponent<LayoutElement>();
        le.minHeight = 104f;
        le.flexibleWidth = 1f;

        var bg = card.GetComponent<Image>();
        bg.sprite = theme.cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = theme.modalSurface;

        var btn = card.GetComponent<Button>();
        ConfigureSimpleButton(btn, bg);

        GameObject borderObj = CreateChild("Border", card.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(borderObj.GetComponent<RectTransform>());
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = theme.modalBorder;
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;

        var hlg = card.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(18, 20, 16, 16);
        hlg.spacing = 14f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject badge = CreateChild("Badge", card.transform, typeof(Image), typeof(LayoutElement));
        var badgeLe = badge.GetComponent<LayoutElement>();
        badgeLe.minWidth = 52f;
        badgeLe.minHeight = 52f;
        badgeLe.preferredWidth = 52f;
        badgeLe.preferredHeight = 52f;
        var badgeBg = badge.GetComponent<Image>();
        badgeBg.sprite = theme.circleSprite;
        badgeBg.color = theme.modalSurfaceSubtle;
        badgeBg.raycastTarget = false;

        TMP_Text badgeLetter = CreateTmpText("Letter", badge.transform, "A", theme.fontBold, 24f, theme.modalInk, TextAlignmentOptions.Center);
        StretchFull(badgeLetter.rectTransform);

        GameObject badgeIconObj = CreateChild("BadgeIcon", badge.transform, typeof(Image));
        var iconRect = badgeIconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(28f, 28f);
        var badgeIcon = badgeIconObj.GetComponent<Image>();
        badgeIcon.sprite = theme.iconCheck;
        badgeIcon.color = Color.white;
        badgeIcon.preserveAspect = true;
        badgeIcon.raycastTarget = false;
        badgeIconObj.SetActive(false);

        TMP_Text optLabel = CreateTmpText("OptionLabel", card.transform, "Option text", theme.fontSemiBold, 25f, theme.modalInk, TextAlignmentOptions.Left, wrap: true);
        optLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        return new QuizModalView.QuizOptionRefs
        {
            button = btn,
            background = bg,
            border = borderImg,
            badgeBg = badgeBg,
            badgeLetter = badgeLetter,
            badgeIcon = badgeIcon,
            optionLabel = optLabel
        };
    }

    private static (GameObject overlay, Button backdrop, UIButtonVisual cancelBtn, UIButtonVisual confirmBtn) BuildConfirmOverlay(
        Transform parent, string name, string title, string message, string cancelLabel, string confirmLabel, UITheme theme)
    {
        GameObject overlay = CreateChild(name, parent, typeof(RectTransform));
        StretchFull(overlay.GetComponent<RectTransform>());
        Button backdrop = CreateBackdrop(overlay.transform, theme.modalBackdrop);

        GameObject card = InstantiatePrefab("UI_LightCard", overlay.transform, "DialogCard");
        var rect = card.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(44f, -220f);
        rect.offsetMax = new Vector2(-44f, 220f);
        card.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        card.GetComponent<VerticalLayoutGroup>().spacing = 16f;

        CreateTmpText("Title", card.transform, title, theme.fontBold, 34f, theme.modalInk, TextAlignmentOptions.Left);
        CreateTmpText("Message", card.transform, message, theme.fontRegular, 25f, theme.modalMuted, TextAlignmentOptions.Left, wrap: true);

        GameObject row = CreateChild("ButtonsRow", card.transform, typeof(HorizontalLayoutGroup));
        var hlg = row.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = false;

        UIButtonVisual cancelBtn = CreateActionPill(row.transform, "CancelButton", cancelLabel, null,
            theme.modalSurfaceSubtle, theme.modalInk, theme.modalBorder, theme.modalInk, theme, flexible: true);
        UIButtonVisual confirmBtn = CreateActionPill(row.transform, "ConfirmButton", confirmLabel, null,
            theme.danger, Color.white, theme.danger, Color.white, theme, flexible: true);

        overlay.SetActive(false);
        return (overlay, backdrop, cancelBtn, confirmBtn);
    }

    private static (ScrollRect scroll, Transform content) CreateVerticalScroll(Transform parent, string name,
        float bottomInset, float topInset, int padLeft, int padRight, int padTop, int padBottom, float spacing)
    {
        GameObject scrollObj = CreateChild(name, parent, typeof(ScrollRect));
        var sr = scrollObj.GetComponent<RectTransform>();
        sr.anchorMin = Vector2.zero;
        sr.anchorMax = Vector2.one;
        sr.offsetMin = new Vector2(0f, bottomInset);
        sr.offsetMax = new Vector2(0f, -topInset);

        GameObject viewport = CreateChild("Viewport", scrollObj.transform, typeof(Image), typeof(RectMask2D));
        StretchFull(viewport.GetComponent<RectTransform>());
        var vpImg = viewport.GetComponent<Image>();
        vpImg.color = Color.clear;
        vpImg.canvasRenderer.cullTransparentMesh = false;

        GameObject contentObj = CreateChild("ScrollContent", viewport.transform, typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        var vlg = contentObj.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(padLeft, padRight, padTop, padBottom);
        vlg.spacing = spacing;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        contentObj.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollObj.GetComponent<ScrollRect>();
        scroll.viewport = viewport.GetComponent<RectTransform>();
        scroll.content = contentRect;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 48f;

        return (scroll, contentObj.transform);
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

    private static GameObject InstantiatePrefab(string prefabName, Transform parent, string instanceName) =>
        InstantiatePrefabByPath($"{PrefabsFolder}/{prefabName}.prefab", parent, instanceName);

    private static GameObject InstantiatePrefabByPath(string path, Transform parent, string instanceName)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path)
            ?? throw new InvalidOperationException($"Missing prefab {path}");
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

    private static Button CreateBackdrop(Transform parent, Color color)
    {
        GameObject go = CreateChild("Backdrop", parent, typeof(Image), typeof(Button));
        StretchFull(go.GetComponent<RectTransform>());
        go.GetComponent<Image>().color = color;
        var btn = go.GetComponent<Button>();
        btn.transition = Selectable.Transition.None;
        btn.navigation = new Navigation { mode = Navigation.Mode.None };
        return btn;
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
}
