using System;
using System.Linq;
using PlantGrowth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Extends the saved Phase 06 Canvas without rebuilding the AR scene or its event system.
public static class BuildExperimentComparison
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string RoundedPath = "Assets/UI/PlantGrowth/RoundedSurface.asset";
    private const string NameA = "Experiment A";
    private const string NameB = "Experiment B";
    private const string ClearMessage = "This clears all results saved in this session.";
    private const float ResultTagRight = 215;

    private static readonly Color32 Surface = new(248, 251, 244, 255);
    private static readonly Color32 Background = new(233, 242, 230, 255);
    private static readonly Color32 Pale = new(224, 236, 221, 255);
    private static readonly Color32 Ink = new(27, 52, 38, 255);
    private static readonly Color32 Muted = new(67, 91, 73, 255);
    private static readonly Color32 Accent = new(29, 86, 59, 255);
    private static readonly Color32 GreenTrack = new(204, 225, 203, 255);
    private static readonly Color32 GreenFill = new(48, 115, 72, 255);
    private static readonly Color32 TealTrack = new(204, 229, 230, 255);
    private static readonly Color32 TealFill = new(36, 108, 114, 255);
    private static readonly Color32 Rust = new(130, 52, 45, 255);

    private static Font font;
    private static Sprite rounded;

    public static object Build()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty)
            throw new InvalidOperationException("Open a saved AR_BeanTracking scene in Edit Mode.");

        GameObject[] roots = scene.GetRootGameObjects();
        GameObject canvas = roots.Single(root => root.GetComponent<GrowthUIController>() != null);
        var tracker = roots.SelectMany(root => root.GetComponentsInChildren<BeanImageTracker>(true)).Single();
        if (canvas.GetComponent<ExperimentComparisonUI>() != null)
            return new { scene = ScenePath, alreadyPresent = true };

        var safe = RequireRect(canvas.transform, "SafeArea");
        var growth = RequireRect(safe, "GrowthPanel");
        var controls = RequireRect(safe, "ControlsPanel");
        var scan = RequireRect(safe, "ScanPanel");
        var scanPrompt = RequireRect(scan, "ScanPrompt");
        font = growth.Find("StageDescription").GetComponent<Text>().font;
        rounded = AssetDatabase.LoadAllAssetsAtPath(RoundedPath).OfType<Sprite>().Single();

        var manager = canvas.AddComponent<ExperimentResultManager>();
        var comparison = canvas.AddComponent<ExperimentComparisonUI>();
        var references = new SerializedObject(comparison);
        Assign(references, "tracker", tracker);
        Assign(references, "resultsManager", manager);

        // The commands stay accessible during scanning and do not share the tracking panels' visibility.
        MoveUp(controls, 126);
        MoveUp(scanPrompt, 126);
        RectTransform actions = Rect(safe, "ExperimentActions", 0, 0, 1, 0, 32, 32, -32, 146);
        SurfaceImage(actions, Surface);
        var save = Control(Row(actions, "SaveResultButton", 0, 0.5f, 12, 62, 20, 7), "Save Result", Pale, Ink, 32);
        var compare = Control(Row(actions, "CompareButton", 0.5f, 1, 12, 62, 7, 20), "Compare Results", Accent, Color.white, 32);
        save.interactable = false;
        var savedFeedback = Label(Row(actions, "SaveStatusLabel", 0, 1, 77, 32, 20, 20), "", 27, Muted, TextAnchor.MiddleCenter);
        Assign(references, "saveResultButton", save);
        Assign(references, "compareButton", compare);
        Assign(references, "saveStatusLabel", savedFeedback);
        SerializedProperty backgroundGroups = references.FindProperty("backgroundGroups");
        if (backgroundGroups != null)
        {
            var groups = new[] { growth, controls, scan, actions };
            backgroundGroups.arraySize = groups.Length;
            for (int i = 0; i < groups.Length; i++)
                backgroundGroups.GetArrayElementAtIndex(i).objectReferenceValue = GetGroup(groups[i]);
        }

        RectTransform modal = Fill(canvas.transform, "ExperimentComparisonPanel");
        SurfaceImage(modal, Background, roundedCorners: false, interceptRaycasts: true);
        RectTransform modalSafe = Fill(modal, "SafeArea");
        var modalSafeArea = modalSafe.gameObject.AddComponent<SafeArea>();
        modalSafeArea.ReferenceOrientation = ScreenOrientation.Portrait;
        modalSafeArea.Edges = SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Right |
            SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left;
        Assign(references, "comparisonPanel", modal.gameObject);

        Label(Row(modalSafe, "ComparisonTitle", 0, 1, 33, 89, 36, 220), "Compare Results", 57, Ink, bold: true);
        Button close = Control(Rect(modalSafe, "BackButton", 1, 1, 1, 1, -202, -111, -34, -41), "Back", Surface, Ink, 33);
        Assign(references, "closeButton", close);

        ScrollRect scroll = BuildScroll(Rect(modalSafe, "ComparisonScroll", 0, 0, 1, 1, 32, 144, -32, -142), 1386);
        var scrollProperty = references.FindProperty("comparisonScroll");
        if (scrollProperty != null)
            scrollProperty.objectReferenceValue = scroll;
        RectTransform body = scroll.content;

        Text status = Label(Row(body, "ComparisonStatus", 0, 1, 4, 69, 8, 263), "Save at least two results to compare.", 32, Muted);
        Button clear = Control(Rect(body, "ClearResultsButton", 1, 1, 1, 1, -243, -67, -5, -4), "Clear Results", Surface, Rust, 30);
        Assign(references, "statusLabel", status);
        Assign(references, "clearButton", clear);
        Dropdown selectorA = CreateDropdown(Row(body, "ResultASelector", 0f, 0.5f, 88, 96, 4, 9), GreenTrack, GreenFill);
        Dropdown selectorB = CreateDropdown(Row(body, "ResultBSelector", 0.5f, 1f, 88, 96, 9, 4), TealTrack, TealFill);
        Assign(references, "selectorA", selectorA);
        Assign(references, "selectorB", selectorB);

        RectTransform details = Row(body, "ComparisonDetails", 0f, 1f, 204, 1174, 0, 0);
        Assign(references, "comparisonDetails", details.gameObject);
        Text summaryA = Summary(Row(details, "ResultASummary", 0f, 0.5f, 0, 247, 4, 9), NameA, GreenTrack, GreenFill);
        Text summaryB = Summary(Row(details, "ResultBSummary", 0.5f, 1f, 0, 247, 9, 4), NameB, TealTrack, TealFill);
        Assign(references, "summaryA", summaryA);
        Assign(references, "summaryB", summaryB);

        RectTransform metrics = Row(details, "Metrics", 0, 1, 269, 585, 4, 4);
        SurfaceImage(metrics, Surface);
        string[] metricTitles = { "Growth Progress", "Primary Root Length", "Hypocotyl Length", "Cotyledon Opening" };
        SerializedProperty rows = references.FindProperty("bars");
        rows.arraySize = metricTitles.Length;
        for (int i = 0; i < metricTitles.Length; i++)
        {
            RectTransform metric = Row(metrics, $"Metric{i + 1}", 0, 1, 13 + i * 143, 130, 25, 25);
            Label(Row(metric, "MetricTitle", 0, 1, 0, 45, 0, 0), metricTitles[i], 36, Ink, bold: true);
            var a = CreateBar(metric, "A", 0f, 0.5f, 0, 13, GreenTrack, GreenFill);
            var b = CreateBar(metric, "B", 0.5f, 1f, 13, 0, TealTrack, TealFill);
            SerializedProperty row = rows.GetArrayElementAtIndex(i);
            row.FindPropertyRelative("valueA").objectReferenceValue = a.value;
            row.FindPropertyRelative("valueB").objectReferenceValue = b.value;
            row.FindPropertyRelative("fillA").objectReferenceValue = a.fill;
            row.FindPropertyRelative("fillB").objectReferenceValue = b.fill;
        }

        RectTransform learning = Row(details, "EducationConclusion", 0, 1, 875, 277, 4, 4);
        SurfaceImage(learning, GreenTrack);
        Label(Row(learning, "ConclusionTitle", 0, 1, 20, 53, 28, 28), "What the results show", 39, Ink, bold: true);
        var conclusion = Label(Row(learning, "ConclusionLabel", 0, 1, 81, 178, 28, 28), "", 33, Ink, TextAnchor.UpperLeft);
        Assign(references, "conclusionLabel", conclusion);

        RectTransform footer = Rect(modalSafe, "SimulationNotice", 0, 0, 1, 0, 36, 22, -36, 126);
        Label(Fill(footer, "Disclaimer"), "Results are educational simulation outputs, not experimental measurements.",
            29, Muted, TextAnchor.MiddleCenter);

        BuildConfirmation(modal, references);
        references.ApplyModifiedPropertiesWithoutUndo();
        modal.gameObject.SetActive(false);
        details.gameObject.SetActive(false);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the comparison UI.");
        return new { scene = ScenePath, canvas = canvas.name, actions = actions.name, comparison = modal.name, metrics = metricTitles, alreadyPresent = false };
    }

    public static object RefineExisting()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty)
            throw new InvalidOperationException("Open a saved AR_BeanTracking scene in Edit Mode.");

        GameObject canvas = scene.GetRootGameObjects().Single(root => root.GetComponent<ExperimentComparisonUI>() != null);
        RectTransform modal = RequireRect(canvas.transform, "ExperimentComparisonPanel");
        RectTransform details = RequireRect(modal, "SafeArea/ComparisonScroll/Viewport/Content/ComparisonDetails");
        RectTransform tagA = RequireRect(details, "ResultASummary/ResultTag");
        RectTransform tagB = RequireRect(details, "ResultBSummary/ResultTag");
        Text labelA = RequireRect(tagA, "TagLabel").GetComponent<Text>();
        Text labelB = RequireRect(tagB, "TagLabel").GetComponent<Text>();
        Text confirmation = RequireRect(modal, "ClearConfirmationPanel/ConfirmationDialog/ConfirmationMessage").GetComponent<Text>();
        if (labelA == null || labelB == null || confirmation == null)
            throw new InvalidOperationException("The existing comparison text fields are unavailable.");

        labelA.text = NameA;
        labelB.text = NameB;
        tagA.offsetMax = new Vector2(ResultTagRight, tagA.offsetMax.y);
        tagB.offsetMax = new Vector2(ResultTagRight, tagB.offsetMax.y);
        confirmation.text = ClearMessage;
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the comparison labels.");
        return new { scene = ScenePath, labelA = labelA.text, labelB = labelB.text, confirmation = confirmation.text };
    }

    private static void BuildConfirmation(RectTransform modal, SerializedObject references)
    {
        RectTransform overlay = Fill(modal, "ClearConfirmationPanel");
        SurfaceImage(overlay, new Color32(16, 36, 23, 177), roundedCorners: false, interceptRaycasts: true);
        RectTransform dialog = Rect(overlay, "ConfirmationDialog", 0, 0.5f, 1, 0.5f, 54, -205, -54, 205);
        SurfaceImage(dialog, Surface, interceptRaycasts: true);
        Label(Row(dialog, "ConfirmationTitle", 0, 1, 36, 74, 41, 41), "Clear all results?", 50, Ink, bold: true);
        Label(Row(dialog, "ConfirmationMessage", 0, 1, 124, 115, 41, 41),
            ClearMessage, 35, Muted);
        Button cancel = Control(Row(dialog, "CancelClearButton", 0, 0.5f, 287, 78, 41, 10), "Cancel", Pale, Ink, 32);
        Button confirm = Control(Row(dialog, "ConfirmClearButton", 0.5f, 1, 287, 78, 10, 41), "Clear Results", Rust, Color.white, 32);
        Assign(references, "clearConfirmationPanel", overlay.gameObject);
        Assign(references, "confirmClearButton", confirm);
        Assign(references, "cancelClearButton", cancel);
        overlay.gameObject.SetActive(false);
    }

    private static Text Summary(RectTransform card, string title, Color tint, Color valueColor)
    {
        SurfaceImage(card, Surface);
        RectTransform chip = Rect(card, "ResultTag", 0, 1, 0, 1, 20, -64, ResultTagRight, -18);
        SurfaceImage(chip, tint, multiplier: 1.6f);
        Label(Fill(chip, "TagLabel"), title, 28, valueColor, TextAnchor.MiddleCenter, bold: true);
        return Label(Row(card, "Summary", 0, 1, 76, 155, 24, 24), "", 30, Ink, TextAnchor.UpperLeft);
    }

    private static (Text value, Image fill) CreateBar(RectTransform metric, string side, float start, float end,
        int left, int right, Color trackColor, Color fillColor)
    {
        RectTransform column = Row(metric, $"Series{side}", start, end, 49, 68, left, right);
        Label(Rect(column, "SeriesKey", 0, 1, 0, 1, 0, -39, 43, 0), side, 30, fillColor, bold: true);
        Text value = Label(Row(column, "Value", 0, 1, 0, 39, 48, 0), "—", 31, Ink, TextAnchor.MiddleRight, bold: true);
        RectTransform track = Rect(column, "Track", 0, 0, 1, 0, 0, 1, 0, 22);
        SurfaceImage(track, trackColor, roundedCorners: false);
        var fill = Fill(track, "Fill").gameObject.AddComponent<Image>();
        fill.sprite = rounded;
        fill.color = fillColor;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        fill.raycastTarget = false;
        return (value, fill);
    }

    private static Dropdown CreateDropdown(RectTransform host, Color tint, Color emphasis)
    {
        Image target = SurfaceImage(host, tint, interceptRaycasts: true);
        Text caption = Label(Fill(host, "Caption", 22, 11, 17, 63), "Select a result", 32, Ink, bold: true);
        Label(Rect(host, "Chevron", 1, 0, 1, 1, -54, 10, -12, -10), "▾", 38, emphasis, TextAnchor.MiddleCenter, bold: true);

        RectTransform template = Rect(host, "Template", 0, 0, 1, 0, 0, -329, 0, -7);
        template.pivot = new Vector2(0.5f, 1f);
        template.offsetMin = new Vector2(0, -329);
        template.offsetMax = new Vector2(0, -7);
        SurfaceImage(template, Surface, interceptRaycasts: true);
        var dropScroll = BuildScroll(template, 102);
        RectTransform item = Row(dropScroll.content, "Item", 0, 1, 0, 102, 0, 0);
        Image row = SurfaceImage(item, Surface, roundedCorners: false, interceptRaycasts: true);
        var toggle = item.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = row;
        toggle.graphic = SurfaceImage(Rect(item, "Check", 0, 0.5f, 0, 0.5f, 14, -8, 30, 8), emphasis);
        Text text = Label(Fill(item, "ItemLabel", 40, 9, 10, 14), "Select a result", 29, Ink);
        StyleSelectable(toggle);

        var dropdown = host.gameObject.AddComponent<Dropdown>();
        dropdown.targetGraphic = target;
        dropdown.template = template;
        dropdown.captionText = caption;
        dropdown.itemText = text;
        dropdown.options.Add(new Dropdown.OptionData("Select a result"));
        dropdown.RefreshShownValue();
        StyleSelectable(dropdown);
        template.gameObject.SetActive(false);
        return dropdown;
    }

    private static ScrollRect BuildScroll(RectTransform holder, float height)
    {
        var viewport = Fill(holder, "Viewport");
        Image hit = SurfaceImage(viewport, Color.clear, roundedCorners: false, interceptRaycasts: true);
        hit.canvasRenderer.cullTransparentMesh = false;
        viewport.gameObject.AddComponent<RectMask2D>();
        var content = Row(viewport, "Content", 0, 1, 0, height, 0, 0);
        content.pivot = new Vector2(0.5f, 1f);
        content.offsetMin = new Vector2(0, -height);
        content.offsetMax = Vector2.zero;
        var scroll = holder.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 49f;
        return scroll;
    }

    private static void MoveUp(RectTransform rect, float height)
    {
        var offset = new Vector2(0f, height);
        rect.offsetMin += offset;
        rect.offsetMax += offset;
    }

    private static CanvasGroup GetGroup(RectTransform rect) =>
        rect.GetComponent<CanvasGroup>() ?? rect.gameObject.AddComponent<CanvasGroup>();

    private static RectTransform RequireRect(Transform parent, string path) =>
        parent.Find(path) as RectTransform ?? throw new InvalidOperationException($"Missing Phase 06 UI at {path}.");

    private static void Assign(SerializedObject references, string fieldName, Object value)
    {
        SerializedProperty field = references.FindProperty(fieldName) ??
            throw new InvalidOperationException($"The comparison controller does not expose {fieldName}.");
        field.objectReferenceValue = value;
    }

    private static Button Control(RectTransform rect, string caption, Color background, Color foreground, int fontSize)
    {
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = SurfaceImage(rect, background, interceptRaycasts: true, multiplier: 1.55f);
        StyleSelectable(button);
        Label(Fill(rect, "Label", 10, 0, 0, 10), caption, fontSize, foreground, TextAnchor.MiddleCenter, bold: true);
        return button;
    }

    private static void StyleSelectable(Selectable control)
    {
        var colors = ColorBlock.defaultColorBlock;
        colors.highlightedColor = new Color(0.9f, 0.98f, 0.92f);
        colors.pressedColor = new Color(0.77f, 0.88f, 0.79f);
        colors.selectedColor = new Color(0.83f, 0.94f, 0.85f);
        colors.disabledColor = new Color(0.67f, 0.72f, 0.68f, 0.62f);
        colors.fadeDuration = 0.12f;
        control.colors = colors;
    }

    private static Image SurfaceImage(RectTransform rect, Color color, bool roundedCorners = true,
        bool interceptRaycasts = false, float multiplier = 1f)
    {
        var image = rect.gameObject.AddComponent<Image>();
        if (roundedCorners)
        {
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = multiplier;
        }
        image.color = color;
        image.raycastTarget = interceptRaycasts;
        return image;
    }

    private static Text Label(RectTransform rect, string text, int size, Color color,
        TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        label.fontSize = size;
        label.alignment = align;
        label.text = text;
        label.color = color;
        label.raycastTarget = false;
        label.supportRichText = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Truncate;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 23;
        label.resizeTextMaxSize = size;
        return label;
    }

    private static RectTransform Fill(Transform parent, string name, int left = 0, int bottom = 0, int top = 0, int right = 0) =>
        Rect(parent, name, 0, 0, 1, 1, left, bottom, -right, -top);

    private static RectTransform Row(Transform parent, string name, float leftAnchor, float rightAnchor, float top, float height, float left, float right) =>
        Rect(parent, name, leftAnchor, 1, rightAnchor, 1, left, -top - height, -right, -top);

    private static RectTransform Rect(Transform parent, string name, float minX, float minY, float maxX, float maxY,
        float left, float bottom, float right, float top)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(minX, minY);
        rect.anchorMax = new Vector2(maxX, maxY);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(right, top);
        return rect;
    }
}
