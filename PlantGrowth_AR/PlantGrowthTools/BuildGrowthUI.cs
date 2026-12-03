using System;
using System.Linq;
using PlantGrowth;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor authoring command. No runtime model or tracking content is created here.
public static class BuildGrowthUI
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string UiFolder = "Assets/UI/PlantGrowth";
    private const string ActionsPath = "Assets/InputSystem_Actions.inputactions";

    private static readonly Color32 Surface = new(248, 251, 244, 255);
    private static readonly Color32 Pale = new(233, 241, 230, 255);
    private static readonly Color32 Selected = new(213, 236, 205, 255);
    private static readonly Color32 Ink = new(27, 52, 38, 255);
    private static readonly Color32 Muted = new(67, 91, 73, 255);
    private static readonly Color32 Accent = new(29, 86, 59, 255);
    private static readonly Color32 Bright = new(83, 153, 101, 255);
    private static readonly Color32 Track = new(220, 231, 217, 255);

    private static Font font;
    private static Sprite rounded;

    public static object Build()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open AR_BeanTracking in Edit Mode.");

        GameObject[] roots = scene.GetRootGameObjects();
        var existing = roots.Select(root => root.GetComponent<GrowthUIController>()).FirstOrDefault(x => x != null);
        if (scene.isDirty)
            throw new InvalidOperationException("The scene already contains unsaved changes. Save them before creating the UI.");
        if (existing != null)
            return RefineExisting(scene, existing.transform);

        var tracker = roots.SelectMany(root => root.GetComponentsInChildren<BeanImageTracker>(true)).Single();
        var existingEventSystem = roots.SelectMany(root => root.GetComponentsInChildren<EventSystem>(true)).SingleOrDefault();
        if (existingEventSystem != null && existingEventSystem.GetComponent<InputSystemUIInputModule>() == null)
            throw new InvalidOperationException("The existing EventSystem needs the Input System module.");

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        EnsureFolder("Assets", "UI");
        EnsureFolder("Assets/UI", "PlantGrowth");
        rounded = SpriteAsset("RoundedSurface", 128, new Vector4(44, 44, 44, 44), RoundAlpha);
        Sprite mark = SpriteAsset("LeafMark", 96, Vector4.zero, LeafAlpha);

        var canvasObject = new GameObject("GrowthUICanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(GrowthUIController));
        SceneManager.MoveGameObjectToScene(canvasObject, scene);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform safe = Full(canvasObject.transform, "SafeArea");
        var safeArea = safe.gameObject.AddComponent<UnityEngine.UI.SafeArea>();
        safeArea.ReferenceOrientation = ScreenOrientation.Portrait;
        safeArea.Edges = UnityEngine.UI.SafeArea.SafeAreaMode.Top | UnityEngine.UI.SafeArea.SafeAreaMode.Right |
            UnityEngine.UI.SafeArea.SafeAreaMode.Bottom | UnityEngine.UI.SafeArea.SafeAreaMode.Left;

        RectTransform scan = Full(safe, "ScanPanel");
        BuildHeader(scan, mark);
        BuildReticle(scan);
        RectTransform prompt = Bottom(scan, "ScanPrompt", 32, 200, 32, 32);
        Card(prompt);
        Paint(Place(prompt, "SearchIndicator", 0, 1, 0, 1, 36, -67, 62, -41), Bright);
        var searchStatus = Label(Top(prompt, "SearchStatus", 26, 58, 84, 34), "Searching for marker...", 42, Ink, FontStyle.Bold);
        Label(Top(prompt, "ScanInstruction", 92, 82, 36, 36), "Point your camera at the mung bean marker.", 37, Muted, wrap: true);

        RectTransform growth = Top(safe, "GrowthPanel", 32, 300, 32, 32);
        Card(growth);
        Label(Top(growth, "Context", 26, 53, 36, 300), "Mung Bean · Simulated Days", 35, Muted, FontStyle.Bold);
        RectTransform statusChip = Place(growth, "TrackingBadge", 1, 1, 1, 1, -284, -82, -36, -26);
        Paint(statusChip, Pale, multiplier: 1.45f);
        var growthStatus = Label(Full(statusChip, "GrowthStatus"), "Marker tracked", 31, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        var stageTitle = Label(Top(growth, "StageTitle", 95, 75, 36, 185), "Stage 1 – Seed Hydration", 48, Ink, FontStyle.Bold);
        RectTransform dayChip = Place(growth, "DayBadge", 1, 1, 1, 1, -173, -157, -36, -99);
        Paint(dayChip, Selected, multiplier: 1.45f);
        var dayLabel = Label(Full(dayChip, "DayLabel"), "Day 0", 32, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        var stageDescription = Label(Top(growth, "StageDescription", 176, 95, 36, 36),
            "The seed absorbs water and begins to swell.", 37, Muted, wrap: true);

        RectTransform controls = Bottom(safe, "ControlsPanel", 32, 430, 32, 32);
        Card(controls);
        var elapsed = Label(Top(controls, "ElapsedLabel", 20, 57, 42, 215), "0:00", 43, Ink, FontStyle.Bold);
        var duration = Label(Top(controls, "DurationLabel", 20, 57, 215, 42), "0:30", 43, Muted, FontStyle.Normal, TextAnchor.MiddleRight);
        var timeSlider = TimelineSlider(Top(controls, "TimeSlider", 69, 90, 39, 39));
        var playPause = MakeButton(Row(controls, "PlayPauseButton", 0, 0.42f, 169, 128, 36, 9), "Pause", Accent, Color.white, out var playPauseLabel);
        var reset = MakeButton(Row(controls, "ResetButton", 0.42f, 0.71f, 169, 128, 9, 9), "Reset", Pale, Ink, out _);
        var replay = MakeButton(Row(controls, "ReplayButton", 0.71f, 1, 169, 128, 9, 36), "Replay", Pale, Ink, out _);
        Label(Row(controls, "SpeedLabel", 0, 0.28f, 316, 86, 43, 8), "Speed", 35, Muted, FontStyle.Bold);
        var speedHalf = MakeButton(Row(controls, "SpeedHalfButton", 0.28f, 0.52f, 316, 86, 7, 7), "0.5x", Pale, Ink, out _, 34);
        var speedNormal = MakeButton(Row(controls, "SpeedNormalButton", 0.52f, 0.76f, 316, 86, 7, 7), "1x", Selected, Accent, out _, 34);
        var speedDouble = MakeButton(Row(controls, "SpeedDoubleButton", 0.76f, 1, 316, 86, 7, 36), "2x", Pale, Ink, out _, 34);

        var controller = canvasObject.GetComponent<GrowthUIController>();
        Bind(controller,
            ("tracker", tracker), ("scanPanel", scan.gameObject), ("growthPanel", growth.gameObject), ("controlsPanel", controls.gameObject),
            ("searchStatus", searchStatus), ("growthStatus", growthStatus), ("stageTitle", stageTitle), ("dayLabel", dayLabel),
            ("stageDescription", stageDescription), ("elapsedLabel", elapsed), ("durationLabel", duration), ("playPauseLabel", playPauseLabel),
            ("timeSlider", timeSlider), ("playPauseButton", playPause), ("resetButton", reset), ("replayButton", replay),
            ("speedHalfButton", speedHalf), ("speedNormalButton", speedNormal), ("speedDoubleButton", speedDouble));
        var water = BuildWaterPanel(growth);
        BindWaterPanel(water, controller);
        BuildLightPanel(growth, water, controller);
        growth.gameObject.SetActive(false);
        controls.gameObject.SetActive(false);

        if (existingEventSystem == null)
            BuildEventSystem(scene);

        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the growth UI scene.");
        return new { scene = ScenePath, canvas = canvasObject.name, safeArea = safe.name, referenceResolution = "1080 × 1920", alreadyPresent = false };
    }

    public static object AddWaterExperiment()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open AR_BeanTracking in Edit Mode.");
        var controller = scene.GetRootGameObjects().Select(root => root.GetComponent<GrowthUIController>()).Single(x => x != null);
        var growth = controller.transform.Find("SafeArea/GrowthPanel") as RectTransform;
        if (growth == null)
            throw new InvalidOperationException("The Phase 04 growth panel is unavailable.");

        var settings = new SerializedObject(controller);
        var buttonBinding = settings.FindProperty("noWaterButton") ??
            throw new InvalidOperationException("Compile the water-specific UI fields before laying out the panel.");
        Transform water = growth.Find("WaterExperiment");
        if (water != null && buttonBinding.objectReferenceValue != null)
            return new { scene = ScenePath, panel = "WaterExperiment", alreadyPresent = true };
        if (scene.isDirty && water == null)
            throw new InvalidOperationException("Save existing scene edits before adding the water experiment.");

        font = growth.Find("StageDescription").GetComponent<Text>().font;
        rounded = growth.GetComponent<Image>().sprite;
        BindWaterPanel(water ?? BuildWaterPanel(growth), controller);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the water experiment panel.");
        return new { scene = ScenePath, panel = "WaterExperiment", alreadyPresent = false };
    }

    public static object AddLightExperiment()
    {
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        if (!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open AR_BeanTracking in Edit Mode.");
        if (scene.isDirty)
            throw new InvalidOperationException("Save existing scene edits before adding the light experiment.");

        var controller = scene.GetRootGameObjects().Select(root => root.GetComponent<GrowthUIController>()).Single(x => x != null);
        var growth = controller.transform.Find("SafeArea/GrowthPanel") as RectTransform;
        var water = growth?.Find("WaterExperiment") as RectTransform;
        if (water == null)
            throw new InvalidOperationException("The Phase 05 experiment panel is missing.");

        font = growth.Find("StageDescription").GetComponent<Text>().font;
        rounded = growth.GetComponent<Image>().sprite;
        BuildLightPanel(growth, water, controller);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the light experiment panel.");
        return new { scene = ScenePath, panel = "Experiment Conditions", growthCardHeight = growth.rect.height };
    }

    private static RectTransform BuildWaterPanel(RectTransform growth)
    {
        growth.offsetMin = new Vector2(growth.offsetMin.x, growth.offsetMax.y - 630);
        RectTransform water = Top(growth, "WaterExperiment", 282, 325, 26, 26);
        Paint(water, new Color32(237, 244, 234, 255));
        Label(Top(water, "WaterExperimentTitle", 11, 49, 24, 274), "Water Experiment", 41, Ink, FontStyle.Bold);
        RectTransform conditionBadge = Place(water, "WaterConditionBadge", 1, 1, 1, 1, -255, -59, -24, -14);
        Paint(conditionBadge, Selected, multiplier: 1.5f);
        Label(Full(conditionBadge, "WaterConditionLabel", 10, 10),
            "Adequate Water", 31, Accent, FontStyle.Bold, TextAnchor.MiddleCenter);
        Label(Top(water, "WaterConditionTitle", 68, 33, 25, 270), "Water Condition", 31, Muted, FontStyle.Bold);
        Label(Top(water, "GrowthProgressLabel", 68, 33, 295, 25),
            "Growth Progress · 0%", 31, Accent, FontStyle.Bold, TextAnchor.MiddleRight);

        Color inactive = new Color32(248, 251, 244, 255);
        MakeButton(Row(water, "NoWaterButton", 0, 1f / 3, 109, 72, 24, 6), "No Water", inactive, Ink, out _, 33);
        MakeButton(Row(water, "AdequateWaterButton", 1f / 3, 2f / 3, 109, 72, 6, 6), "Adequate Water", Selected, Accent, out _, 33);
        MakeButton(Row(water, "ExcessWaterButton", 2f / 3, 1, 109, 72, 6, 24), "Excess Water", inactive, Ink, out _, 33);
        Label(Top(water, "WaterDescription", 188, 64, 25, 25),
            "With adequate water, the seed can germinate and grow.", 33, Muted, wrap: true);
        Text result = Label(Top(water, "WaterResultLabel", 255, 60, 25, 25), "", 32, Accent, FontStyle.Bold, wrap: true);
        result.gameObject.SetActive(false);

        return water;
    }

    private static void BindWaterPanel(Transform water, GrowthUIController controller)
    {
        Bind(controller,
            ("noWaterButton", water.Find("NoWaterButton").GetComponent<Button>()),
            ("adequateWaterButton", water.Find("AdequateWaterButton").GetComponent<Button>()),
            ("excessWaterButton", water.Find("ExcessWaterButton").GetComponent<Button>()),
            ("waterDescription", water.Find("WaterDescription").GetComponent<Text>()),
            ("growthProgressLabel", water.Find("GrowthProgressLabel").GetComponent<Text>()),
            ("waterResultLabel", water.Find("WaterResultLabel").GetComponent<Text>()),
            ("waterConditionLabel", water.Find("WaterConditionBadge/WaterConditionLabel").GetComponent<Text>()));
    }

    private static void BuildLightPanel(RectTransform growth, RectTransform water, GrowthUIController controller)
    {
        ApplyRow(growth.Find("Context"), 0, 1, 20, 46, 36, 300);
        ApplyRow(growth.Find("StageTitle"), 0, 1, 67, 65, 36, 185);
        var dayBadge = (RectTransform)growth.Find("DayBadge");
        dayBadge.offsetMin = new Vector2(-173, -128);
        dayBadge.offsetMax = new Vector2(-36, -70);
        ApplyRow(growth.Find("StageDescription"), 0, 1, 133, 73, 36, 36);
        ApplyRow(water, 0, 1, 215, 392, 26, 26);

        var title = water.Find("WaterExperimentTitle").GetComponent<Text>();
        title.text = "Experiment Conditions";
        title.fontSize = title.resizeTextMaxSize = 36;
        ApplyRow(title.transform, 0, 1, 9, 44, 25, 285);
        ApplyRow(water.Find("GrowthProgressLabel"), 0, 1, 9, 44, 450, 25);
        // The selected button supplies the water selection status without a second label in the same card.
        water.Find("WaterConditionBadge").gameObject.SetActive(false);

        var waterTitle = water.Find("WaterConditionTitle").GetComponent<Text>();
        waterTitle.text = "Water";
        ApplyRow(waterTitle.transform, 0, 0.135f, 58, 72, 25, 0);
        PlaceCondition(water.Find("NoWaterButton"), 0.135f, 0.414f, 58, 4, 6);
        PlaceCondition(water.Find("AdequateWaterButton"), 0.414f, 0.707f, 58, 6, 6);
        PlaceCondition(water.Find("ExcessWaterButton"), 0.707f, 1, 58, 6, 25);
        ApplyRow(water.Find("WaterDescription"), 0, 1, 134, 62, 25, 25);

        if (water.Find("LightConditionTitle") == null)
        {
            Label(Row(water, "LightConditionTitle", 0, 0.135f, 201, 72, 25, 0), "Light", 31, Muted, FontStyle.Bold);
            MakeButton(Row(water, "NoLightButton", 0.135f, 0.55f, 201, 72, 4, 6), "No Light", Pale, Ink, out _, 33);
            MakeButton(Row(water, "AdequateLightButton", 0.55f, 1, 201, 72, 6, 25), "Adequate Light", Selected, Accent, out _, 33);
            Label(Top(water, "LightDescription", 278, 62, 25, 25),
                "Light promotes greening and normal seedling development.", 33, Muted, wrap: true);
        }

        ApplyRow(water.Find("WaterResultLabel"), 0, 1, 344, 40, 25, 25);
        Bind(controller,
            ("noLightButton", water.Find("NoLightButton").GetComponent<Button>()),
            ("adequateLightButton", water.Find("AdequateLightButton").GetComponent<Button>()),
            ("lightDescription", water.Find("LightDescription").GetComponent<Text>()));
    }

    private static void PlaceCondition(Transform button, float start, float end, float top, float left, float right)
    {
        ApplyRow(button, start, end, top, 72, left, right);
        var text = button.Find("Label").GetComponent<Text>();
        text.fontSize = text.resizeTextMaxSize = 30;
    }

    private static void ApplyRow(Transform child, float start, float end, float top, float height, float left, float right)
    {
        var rect = (RectTransform)child;
        rect.anchorMin = new Vector2(start, 1f);
        rect.anchorMax = new Vector2(end, 1f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private static void BuildHeader(RectTransform scan, Sprite mark)
    {
        RectTransform header = Top(scan, "ScanHeader", 32, 173, 32, 32);
        Card(header);
        RectTransform badge = Place(header, "LeafBadge", 0, 1, 0, 1, 32, -140, 141, -31);
        Paint(badge, Selected, multiplier: 1.3f);
        Image glyph = Full(badge, "LeafMark", 20, 20, 20, 20).gameObject.AddComponent<Image>();
        glyph.sprite = mark;
        glyph.color = Accent;
        glyph.preserveAspect = true;
        glyph.raycastTarget = false;
        Label(Top(header, "Title", 23, 75, 174, 32), "Plant Growth AR", 63, Ink, FontStyle.Bold);
        Label(Top(header, "Subtitle", 103, 48, 174, 32), "Mung Bean Germination", 36, Muted);
    }

    private static void BuildReticle(RectTransform scan)
    {
        RectTransform reticle = Place(scan, "MarkerScanFrame", 0.5f, 0.5f, 0.5f, 0.5f, -220, -192, 220, 248);
        foreach (Vector2 corner in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
        {
            int signX = corner.x == 0 ? 1 : -1;
            int signY = corner.y == 0 ? 1 : -1;
            RectTransform horizontal = Place(reticle, "CornerHorizontal", corner.x, corner.y, corner.x, corner.y,
                Mathf.Min(0, signX * 96), Mathf.Min(0, signY * 15), Mathf.Max(0, signX * 96), Mathf.Max(0, signY * 15));
            RectTransform vertical = Place(reticle, "CornerVertical", corner.x, corner.y, corner.x, corner.y,
                Mathf.Min(0, signX * 15), Mathf.Min(0, signY * 96), Mathf.Max(0, signX * 15), Mathf.Max(0, signY * 96));
            ReticleStroke(horizontal);
            ReticleStroke(vertical);
        }
    }

    private static void ReticleStroke(RectTransform transform)
    {
        var stroke = transform.gameObject.AddComponent<Image>();
        stroke.color = new Color32(236, 255, 239, 255);
        stroke.raycastTarget = false;
        var outline = transform.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color32(30, 69, 44, 200);
        outline.effectDistance = new Vector2(3, -3);
    }

    private static Slider TimelineSlider(RectTransform rect)
    {
        var hitTarget = rect.gameObject.AddComponent<Image>();
        hitTarget.color = Color.clear;
        hitTarget.canvasRenderer.cullTransparentMesh = false;
        RectTransform background = Place(rect, "Track", 0, 0.5f, 1, 0.5f, 25, -8, -25, 8);
        Paint(background, Track);
        RectTransform fillArea = Place(rect, "FillArea", 0, 0.5f, 1, 0.5f, 25, -8, -25, 8);
        RectTransform fill = Full(fillArea, "Fill");
        Paint(fill, Bright);
        RectTransform travel = Place(rect, "HandleArea", 0, 0.5f, 1, 0.5f, 25, -24, -25, 24);
        RectTransform thumb = Place(travel, "Thumb", 0, 0, 0, 1, -24, 0, 24, 0);
        Image thumbImage = Paint(thumb, Accent);
        Paint(Full(thumb, "ThumbCenter", 11, 11, 11, 11), Surface);
        var slider = rect.gameObject.AddComponent<Slider>();
        slider.minValue = 0;
        slider.maxValue = 1;
        slider.wholeNumbers = false;
        slider.fillRect = fill;
        slider.handleRect = thumb;
        slider.targetGraphic = thumbImage;
        SetupSelectable(slider);
        return slider;
    }

    private static object RefineExisting(Scene scene, Transform canvas)
    {
        canvas.Find("SafeArea/GrowthPanel/Context").GetComponent<Text>().text = "Mung Bean · Simulated Days";
        var area = (RectTransform)canvas.Find("SafeArea/ControlsPanel/TimeSlider/HandleArea");
        area.anchorMin = new Vector2(0, 0.5f);
        area.anchorMax = new Vector2(1, 0.5f);
        area.offsetMin = new Vector2(25, -24);
        area.offsetMax = new Vector2(-25, 24);
        var thumb = (RectTransform)area.Find("Thumb");
        thumb.anchorMin = Vector2.zero;
        thumb.anchorMax = Vector2.up;
        thumb.offsetMin = new Vector2(-24, 0);
        thumb.offsetMax = new Vector2(24, 0);
        foreach (var stroke in canvas.Find("SafeArea/ScanPanel/MarkerScanFrame").GetComponentsInChildren<Image>(true))
        {
            stroke.sprite = null;
            stroke.type = Image.Type.Simple;
        }
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the refined Growth UI.");
        return new { scene = ScenePath, canvas = canvas.name, alreadyPresent = true };
    }

    private static Button MakeButton(RectTransform rect, string text, Color color, Color foreground, out Text label, int fontSize = 41)
    {
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = Paint(rect, color, true, multiplier: 1.4f);
        SetupSelectable(button);
        label = Label(Full(rect, "Label", 12, 12, 0, 0), text, fontSize, foreground, FontStyle.Bold, TextAnchor.MiddleCenter);
        return button;
    }

    private static void SetupSelectable(Selectable selectable)
    {
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.91f, 0.98f, 0.90f);
        colors.selectedColor = new Color(0.83f, 0.94f, 0.84f);
        colors.pressedColor = new Color(0.72f, 0.87f, 0.76f);
        colors.disabledColor = new Color(0.73f, 0.78f, 0.73f, 0.74f);
        colors.fadeDuration = 0.12f;
        selectable.colors = colors;
    }

    private static void Card(RectTransform rect)
    {
        Paint(rect, Surface);
        var shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color32(12, 29, 18, 74);
        shadow.effectDistance = new Vector2(0, -8);
    }

    private static Image Paint(RectTransform rect, Color color, bool raycast = false, float multiplier = 1f)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = rounded;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = multiplier;
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static Text Label(RectTransform rect, string value, int size, Color color, FontStyle style = FontStyle.Normal,
        TextAnchor alignment = TextAnchor.MiddleLeft, bool wrap = false)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.text = value;
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = alignment;
        text.color = color;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = wrap ? 28 : 26;
        text.resizeTextMaxSize = size;
        return text;
    }

    private static RectTransform Full(Transform parent, string name, float left = 0, float right = 0, float top = 0, float bottom = 0) =>
        Place(parent, name, 0, 0, 1, 1, left, bottom, -right, -top);

    private static RectTransform Top(Transform parent, string name, float top, float height, float left, float right) =>
        Row(parent, name, 0, 1, top, height, left, right);

    private static RectTransform Row(Transform parent, string name, float start, float end, float top, float height, float left, float right) =>
        Place(parent, name, start, 1, end, 1, left, -top - height, -right, -top);

    private static RectTransform Bottom(Transform parent, string name, float bottom, float height, float left, float right) =>
        Place(parent, name, 0, 0, 1, 0, left, bottom, -right, bottom + height);

    private static RectTransform Place(Transform parent, string name, float xMin, float yMin, float xMax, float yMax,
        float left, float bottom, float right, float top)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(xMin, yMin);
        rect.anchorMax = new Vector2(xMax, yMax);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(right, top);
        return rect;
    }

    private static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static Sprite SpriteAsset(string name, int size, Vector4 border, Func<float, float, float> alpha)
    {
        string path = $"{UiFolder}/{name}.asset";
        Sprite existing = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        if (existing != null)
            return existing;

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = name, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha((x + 0.5f) / size, (y + 0.5f) / size)));
        texture.SetPixels32(pixels);
        texture.Apply(false);
        var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, border);
        sprite.name = name;
        AssetDatabase.StartAssetEditing();
        try
        {
            AssetDatabase.CreateAsset(texture, path);
            AssetDatabase.AddObjectToAsset(sprite, path);
            AssetDatabase.SaveAssetIfDirty(texture);
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single();
    }

    public static object VerifySprites()
    {
        return new[] { "RoundedSurface", "LeafMark" }.Select(name =>
        {
            string path = $"{UiFolder}/{name}.asset";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single();
            return new { name, textureWidth = sprite.texture.width, textureHeight = sprite.texture.height };
        }).ToArray();
    }

    private static float RoundAlpha(float x, float y)
    {
        const float radius = 0.32f;
        var q = new Vector2(Mathf.Max(Mathf.Abs(x - 0.5f) - (0.5f - radius), 0), Mathf.Max(Mathf.Abs(y - 0.5f) - (0.5f - radius), 0));
        return Mathf.Clamp01((radius - q.magnitude) * 128f + 0.5f);
    }

    private static float LeafAlpha(float x, float y)
    {
        float leafLeft = LeafBlade(new Vector2(x - 0.32f, y - 0.52f), new Vector2(-0.61f, 0.79f), 0.28f, 0.13f);
        float leafRight = LeafBlade(new Vector2(x - 0.65f, y - 0.65f), new Vector2(0.67f, 0.74f), 0.37f, 0.155f);
        float stemX = 0.49f + (y - 0.22f) * 0.09f;
        float stem = Mathf.Clamp01((0.025f - Mathf.Abs(x - stemX)) * 96f + 0.5f) *
            Mathf.Clamp01(Mathf.Min(y - 0.11f, 0.51f - y) * 96f + 0.5f);
        return Mathf.Max(stem, Mathf.Max(leafLeft, leafRight));
    }

    private static float LeafBlade(Vector2 pos, Vector2 lengthAxis, float length, float width)
    {
        float along = Vector2.Dot(pos, lengthAxis) / length;
        float across = Vector2.Dot(pos, Vector2.Perpendicular(lengthAxis)) / width;
        float lens = 1f - Mathf.Abs(along) * 1.08f;
        float leaf = Mathf.Clamp01((lens - Mathf.Abs(across) * 0.64f) * 12f + 0.5f);
        float vein = Mathf.Clamp01((0.075f - Mathf.Abs(across - along * 0.12f)) * 13f) *
            Mathf.Clamp01((0.75f - Mathf.Abs(along)) * 12f);
        return leaf * (1f - vein);
    }

    private static void BuildEventSystem(Scene scene)
    {
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
        var references = AssetDatabase.LoadAllAssetsAtPath(ActionsPath).OfType<InputActionReference>().ToArray();
        InputActionReference Ref(string name) => references.FirstOrDefault(r => r.action?.actionMap?.name == "UI" && r.action.name == name)
            ?? throw new InvalidOperationException($"Could not find the existing UI/{name} input action.");

        var eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        SceneManager.MoveGameObjectToScene(eventObject, scene);
        var module = eventObject.GetComponent<InputSystemUIInputModule>();
        module.actionsAsset = actions;
        module.point = Ref("Point");
        module.leftClick = Ref("Click");
        module.rightClick = Ref("RightClick");
        module.middleClick = Ref("MiddleClick");
        module.scrollWheel = Ref("ScrollWheel");
        module.move = Ref("Navigate");
        module.submit = Ref("Submit");
        module.cancel = Ref("Cancel");
        module.trackedDevicePosition = Ref("TrackedDevicePosition");
        module.trackedDeviceOrientation = Ref("TrackedDeviceOrientation");
    }

    private static void Bind(GrowthUIController controller, params (string name, UnityEngine.Object value)[] refs)
    {
        var serialized = new SerializedObject(controller);
        foreach (var binding in refs)
        {
            var field = serialized.FindProperty(binding.name) ?? throw new InvalidOperationException($"Missing UI field {binding.name}.");
            field.objectReferenceValue = binding.value;
        }
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
