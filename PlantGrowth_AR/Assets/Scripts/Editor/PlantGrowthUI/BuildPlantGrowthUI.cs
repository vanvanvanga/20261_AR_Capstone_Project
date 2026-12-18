using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using PlantGrowth;
using PlantGrowth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using H = BuildEarthUIHelpers;
using Object = UnityEngine.Object;

/// <summary>
/// Master Phase 6 Earth/Botanical UI builder & QA auditor.
/// Builds PlantARHudCanvas.prefab + UI_HotspotPin.prefab, wires AR_BeanTracking.unity,
/// validates zero missing scripts/legacy texts/null refs, audits multi-resolution safe areas,
/// and exercises runtime coordinator, progression, gallery, and quiz reset logic.
/// </summary>
public static class BuildPlantGrowthUI
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextCatalogPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScaleConfigPath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundCatalogPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string PrefabsFolder = "Assets/Prefabs/UI/PlantGrowth";
    private const string HudPrefabPath = PrefabsFolder + "/PlantARHudCanvas.prefab";
    private const string HotspotPinPrefabPath = PrefabsFolder + "/UI_HotspotPin.prefab";
    private const string MarkerTexturePath = "Assets/Markers/mungbean_target.jpg";
    private const BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private readonly struct ScreenProfile
    {
        public readonly string Name;
        public readonly float Width;
        public readonly float Height;
        public readonly float NotchTopPx;
        public readonly float NavBottomPx;

        public ScreenProfile(string name, float width, float height, float notchTopPx, float navBottomPx)
        {
            Name = name;
            Width = width;
            Height = height;
            NotchTopPx = notchTopPx;
            NavBottomPx = navBottomPx;
        }
    }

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

    [MenuItem("PlantGrowth/UI/Phase 6 - Build Complete Earth UI & Wire Scene")]
    public static void BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before running BuildPlantGrowthUI.BuildAll.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing UITheme at {ThemePath}.");
        UITextCatalog textCatalog = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextCatalogPath)
            ?? throw new InvalidOperationException($"Missing UITextCatalog at {TextCatalogPath}.");
        UIScaleConfig scaleConfig = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScaleConfigPath)
            ?? throw new InvalidOperationException($"Missing UIScaleConfig at {ScaleConfigPath}.");
        UISoundCatalog soundCatalog = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundCatalogPath)
            ?? throw new InvalidOperationException($"Missing UISoundCatalog at {SoundCatalogPath}.");
        Texture2D markerTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerTexturePath)
            ?? throw new InvalidOperationException($"Missing marker texture at {MarkerTexturePath}.");

        GameObject pinPrefab = H.BuildEarthHotspotPinPrefab(theme, HotspotPinPrefabPath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        GameObject canvasObj = BuildHudCanvasGameObject(theme, textCatalog, scaleConfig, soundCatalog, markerTexture, pinPrefab);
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

        WireIntoScene(theme, textCatalog, scaleConfig, soundCatalog);
        VerifyAll();
        Debug.Log("[BuildPlantGrowthUI] Complete Earth/Botanical UI prefab and AR_BeanTracking scene integration succeeded.");
    }

    [MenuItem("PlantGrowth/UI/Phase 6 - Verify Complete Earth UI")]
    public static void VerifyAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run BuildPlantGrowthUI.VerifyAll in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();
        VerifyDataAssets();
        VerifyPinPrefab();

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        VerifySceneIntegrity(scene);
        VerifyMultiResolutionLayouts(scene);
        VerifyRuntimeBehavior();

        Debug.Log("[BuildPlantGrowthUI] PASS: Full Earth UI prefab, AR_BeanTracking scene, 0 missing scripts, 4 screen profiles, and runtime logic verified.");
    }

    private static GameObject BuildHudCanvasGameObject(
        UITheme theme,
        UITextCatalog textCatalog,
        UIScaleConfig scaleConfig,
        UISoundCatalog soundCatalog,
        Texture2D markerTexture,
        GameObject pinPrefab)
    {
        var canvasObj = new GameObject(
            "PlantARHudCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(ExperimentResultManager),
            typeof(PlayerProgressStore),
            typeof(AudioSource),
            typeof(UIAudioPlayer),
            typeof(PlantARHudCoordinator),
            typeof(PlantARViewportController));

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

        var coord = canvasObj.GetComponent<PlantARHudCoordinator>();
        var resultsManager = canvasObj.GetComponent<ExperimentResultManager>();
        var progressStore = canvasObj.GetComponent<PlayerProgressStore>();
        var audioPlayer = canvasObj.GetComponent<UIAudioPlayer>();
        var viewport = canvasObj.GetComponent<PlantARViewportController>();

        coord.Wire(theme, textCatalog, null, resultsManager, audioPlayer, progressStore);
        coord.SetScaleConfig(scaleConfig);
        audioPlayer.Wire(audioSource, soundCatalog);
        viewport.Wire(coord);

        GameObject safeObj = H.CreateChild("SafeArea", canvasObj.transform, typeof(RectTransform), typeof(SafeArea));
        H.StretchFull(safeObj.GetComponent<RectTransform>());
        var safeArea = safeObj.GetComponent<SafeArea>();
        safeArea.ReferenceOrientation = ScreenOrientation.Portrait;
        safeArea.Edges = SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Right |
                         SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left;
        Transform safe = safeObj.transform;

        H.ActiveScaleConfig = scaleConfig;
        H.ActiveTheme = theme;
        try
        {
            // 0. Hotspot Layer (world-projected AR pins behind HUD controls)
            BuildEarthUIScreens.BuildHotspotLayer(safe, coord, viewport, theme, pinPrefab, out _);

            // 1. Scan & Active AR HUD + FAB Modals
            BuildEarthUIScreens.BuildScanOverlay(safe, coord, theme);
            BuildEarthUIScreens.BuildActiveARHud(safe, coord, theme, out ActiveARHudView activeHud, out _, out _);
            BuildEarthUIScreens.BuildPartsSheet(safe, coord, theme);
            BuildEarthUIScreens.BuildConditionSheet(safe, coord, activeHud, theme, out _);

            // 2. Bottom Tab Bar + Tabbed Screens (Quiz & Progress)
            BottomTabBarView tabBar = BuildEarthUIScreens.BuildBottomTabBar(safe, coord, theme, out GameObject tabBarObj);
            QuizScreenView quizView = BuildEarthUIScreens.BuildQuizScreen(safe, coord, tabBar, theme);
            BuildEarthUIScreens.BuildProgressScreen(safe, coord, quizView, theme);

            // 3. Full-Screen Secondary Screens (Gallery, Comparison, Help)
            BuildEarthUIScreens.BuildGalleryScreen(safe, coord, theme, out GalleryView galleryView);
            BuildEarthUIScreens.BuildComparisonScreen(safe, coord, galleryView, theme);
            BuildEarthUIScreens.BuildHelpScreen(safe, coord, theme, markerTexture);

            // Put BottomTabBar in front of Quiz/Progress/AR, behind Gallery/Comparison/Help & global modals
            tabBarObj.transform.SetSiblingIndex(safe.Find("ProgressScreen").GetSiblingIndex() + 1);

            // 4. Global System & Modal Overlays (topmost)
            BuildEarthUIScreens.BuildSystemModalLayer(safe, coord, theme);
            BuildEarthUIScreens.BuildToastLayer(safe, coord, theme);
            BuildEarthUIScreens.BuildConfirmDialogLayer(safe, coord, theme);
            BuildEarthUIScreens.BuildCelebrationModalLayer(safe, coord, theme);
        }
        finally
        {
            H.ActiveScaleConfig = null;
            H.ActiveTheme = null;
        }

        return canvasObj;
    }

    private static void WireIntoScene(UITheme theme, UITextCatalog textCatalog, UIScaleConfig scaleConfig, UISoundCatalog soundCatalog)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();

        BeanImageTracker tracker = roots
            .SelectMany(r => r.GetComponentsInChildren<BeanImageTracker>(true))
            .Single();

        // Ensure 1 active EventSystem with InputSystemUIInputModule
        EventSystem[] eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        EventSystem activeEs = eventSystems.FirstOrDefault();
        if (activeEs == null)
        {
            var esObj = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            activeEs = esObj.GetComponent<EventSystem>();
        }
        else
        {
            activeEs.gameObject.SetActive(true);
            if (activeEs.GetComponent<InputSystemUIInputModule>() == null)
                activeEs.gameObject.AddComponent<InputSystemUIInputModule>();
            for (int i = 0; i < eventSystems.Length; i++)
            {
                if (eventSystems[i] != activeEs)
                    eventSystems[i].gameObject.SetActive(false);
            }
        }

        // Disable legacy UI canvas if present
        GameObject legacyCanvas = roots.FirstOrDefault(r => r.name == "GrowthUICanvas");
        if (legacyCanvas != null)
            legacyCanvas.SetActive(false);

        // Replace prior PlantARHudCanvas instances
        foreach (GameObject oldHud in roots.Where(r => r.GetComponent<PlantARHudCoordinator>() != null).ToArray())
            Object.DestroyImmediate(oldHud);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath)
            ?? throw new InvalidOperationException($"Missing prefab at {HudPrefabPath}.");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "PlantARHudCanvas";

        var coord = instance.GetComponent<PlantARHudCoordinator>();
        var resultsManager = instance.GetComponent<ExperimentResultManager>();
        var audioPlayer = instance.GetComponent<UIAudioPlayer>();
        var progressStore = instance.GetComponent<PlayerProgressStore>();

        var so = new SerializedObject(coord);
        so.FindProperty("theme").objectReferenceValue = theme;
        so.FindProperty("textCatalog").objectReferenceValue = textCatalog;
        so.FindProperty("scaleConfig").objectReferenceValue = scaleConfig;
        so.FindProperty("tracker").objectReferenceValue = tracker;
        so.FindProperty("resultsManager").objectReferenceValue = resultsManager;
        so.FindProperty("audioPlayer").objectReferenceValue = audioPlayer;
        so.FindProperty("progressStore").objectReferenceValue = progressStore;
        so.ApplyModifiedPropertiesWithoutUndo();

        if (audioPlayer != null)
        {
            var audioSo = new SerializedObject(audioPlayer);
            audioSo.FindProperty("audioSource").objectReferenceValue = instance.GetComponent<AudioSource>();
            audioSo.FindProperty("soundCatalog").objectReferenceValue = soundCatalog;
            audioSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorUtility.SetDirty(instance);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Failed to save AR_BeanTracking.unity.");
    }

    private static void VerifyDataAssets()
    {
        TextAsset quizJson = Resources.Load<TextAsset>("PlantQuiz")
            ?? throw new InvalidOperationException("Missing Resources/PlantQuiz.json.");
        QuizJsonCheck parsed = JsonUtility.FromJson<QuizJsonCheck>(quizJson.text);
        if (parsed == null || parsed.questions == null || parsed.questions.Length < 8)
            throw new InvalidOperationException("Resources/PlantQuiz.json must contain at least 8 valid questions.");

        for (int i = 0; i < parsed.questions.Length; i++)
        {
            QuestionCheck q = parsed.questions[i];
            if (string.IsNullOrEmpty(q.question) || q.options == null || q.options.Length != 4 || q.answer < 0 || q.answer >= 4)
                throw new InvalidOperationException($"Invalid quiz entry at index {i} in PlantQuiz.json.");
        }
    }

    private static void VerifyPinPrefab()
    {
        GameObject pinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HotspotPinPrefabPath)
            ?? throw new InvalidOperationException($"Missing prefab at {HotspotPinPrefabPath}.");
        var pin = pinPrefab.GetComponent<UIHotspotPin>()
            ?? throw new InvalidOperationException("UI_HotspotPin.prefab missing UIHotspotPin.");
        H.AssertNoNullSerializedFields(pin);

        var rect = pinPrefab.GetComponent<RectTransform>();
        if (rect == null || rect.sizeDelta.x < 96f || rect.sizeDelta.y < 96f)
            throw new InvalidOperationException("UI_HotspotPin.prefab hit box must be >= 96x96.");
    }

    private static void VerifySceneIntegrity(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing > 0)
                    throw new InvalidOperationException($"Missing script(s) ({missing}) on scene object '{t.name}'.");
            }
        }

        foreach (string rawPath in Directory.GetFiles(PrefabsFolder, "*.prefab"))
        {
            string assetPath = rawPath.Replace('\\', '/');
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath)
                ?? throw new InvalidOperationException($"Failed to load prefab {assetPath}.");
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing > 0)
                    throw new InvalidOperationException($"Missing script(s) ({missing}) on prefab '{assetPath}' node '{t.name}'.");
            }
            if (prefab.GetComponentsInChildren<Text>(true).Length > 0)
                throw new InvalidOperationException($"Prefab '{assetPath}' contains legacy UnityEngine.UI.Text.");
        }

        GameObject legacyCanvas = roots.FirstOrDefault(r => r.name == "GrowthUICanvas");
        if (legacyCanvas != null && legacyCanvas.activeSelf)
            throw new InvalidOperationException("Legacy GrowthUICanvas must be inactive.");

        GameObject hudRoot = roots.FirstOrDefault(r => r.GetComponent<PlantARHudCoordinator>() != null)
            ?? throw new InvalidOperationException("PlantARHudCanvas not found in AR_BeanTracking.unity.");
        if (!hudRoot.activeSelf)
            throw new InvalidOperationException("PlantARHudCanvas must be active.");

        EventSystem[] eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Exclude);
        if (eventSystems.Length != 1 || eventSystems[0].GetComponent<InputSystemUIInputModule>() == null)
            throw new InvalidOperationException($"Expected 1 active EventSystem with InputSystemUIInputModule, found {eventSystems.Length}.");

        var coord = hudRoot.GetComponent<PlantARHudCoordinator>();
        H.AssertNoNullSerializedFields(coord);
        Require(coord.ScaleConfig != null, "PlantARHudCoordinator.ScaleConfig missing.");
        H.AssertNoNullSerializedFields(hudRoot.GetComponent<UIAudioPlayer>());
        H.AssertNoNullSerializedFields(hudRoot.GetComponent<PlantARViewportController>());
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<PlantHotspotsView>(true));
        foreach (UIHotspotPin pin in hudRoot.GetComponentsInChildren<UIHotspotPin>(true))
            H.AssertNoNullSerializedFields(pin);

        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<EarthScanOverlayView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<SystemModalView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<BottomTabBarView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<ToastOverlayView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<ConfirmDialogView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<CelebrationModalView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<ActiveARHudView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<PartsSheetView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<EarthConditionSheetView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<GalleryView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<ComparisonScreenView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<QuizScreenView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<ProgressView>(true));
        H.AssertNoNullSerializedFields(hudRoot.GetComponentInChildren<HelpScreenView>(true));

        int scaledCount = hudRoot.GetComponentsInChildren<UIScaledElement>(true).Length;
        Require(scaledCount >= 40, $"Expected >= 40 UIScaledElement components wired across rebuilt views, found {scaledCount}.");
    }

    private static void VerifyMultiResolutionLayouts(Scene scene)
    {
        GameObject hudRoot = scene.GetRootGameObjects().FirstOrDefault(r => r.GetComponent<PlantARHudCoordinator>() != null)
            ?? throw new InvalidOperationException("PlantARHudCanvas missing.");

        var coord = hudRoot.GetComponent<PlantARHudCoordinator>()
            ?? throw new InvalidOperationException("PlantARHudCoordinator missing on PlantARHudCanvas.");
        UIScaleConfig scaleConfig = coord.ScaleConfig
            ?? throw new InvalidOperationException("UIScaleConfig missing on PlantARHudCoordinator.");
        UITheme theme = coord.Theme
            ?? throw new InvalidOperationException("UITheme missing on PlantARHudCoordinator.");

        var hudRect = (RectTransform)hudRoot.transform;
        var safeRect = hudRoot.transform.Find("SafeArea") as RectTransform
            ?? throw new InvalidOperationException("SafeArea missing.");
        var activeHud = safeRect.Find("ActiveARHud")?.gameObject;
        var topBar = safeRect.Find("ActiveARHud/TopBar") as RectTransform
            ?? throw new InvalidOperationException("ActiveARHud/TopBar missing.");
        var bottomStack = safeRect.Find("ActiveARHud/BottomHudStack") as RectTransform
            ?? throw new InvalidOperationException("ActiveARHud/BottomHudStack missing.");
        var tabBar = safeRect.Find("BottomTabBar") as RectTransform
            ?? throw new InvalidOperationException("BottomTabBar missing.");

        var screenNames = new[] { "GalleryScreen", "ComparisonScreen", "QuizScreen", "ProgressScreen", "HelpScreen" };
        var screenRects = new RectTransform[screenNames.Length];
        var prevScreenActive = new bool[screenNames.Length];
        for (int i = 0; i < screenNames.Length; i++)
        {
            Transform child = safeRect.Find(screenNames[i]);
            Require(child != null, $"Missing {screenNames[i]} under SafeArea.");
            screenRects[i] = (RectTransform)child;
            prevScreenActive[i] = child.gameObject.activeSelf;
        }

        UIScaledElement[] scaledElements = hudRoot.GetComponentsInChildren<UIScaledElement>(true);
        FieldInfo roleField = typeof(UIScaledElement).GetField("role", NonPublicInstance)
            ?? throw new InvalidOperationException("Missing UIScaledElement.role field.");

        float origBaseFontSize = scaleConfig.baseFontSize;
        Vector2 origHudSize = hudRect.sizeDelta;
        Vector2 origSafeMin = safeRect.offsetMin;
        Vector2 origSafeMax = safeRect.offsetMax;
        bool prevActiveHud = activeHud != null && activeHud.activeSelf;
        bool prevTabBar = tabBar.gameObject.activeSelf;

        float[] scalePresets = { 0.85f, 1.0f, 1.25f };
        var profiles = new[]
        {
            new ScreenProfile("1280x2772 (Ref)", 1280f, 2772f, 0f, 0f),
            new ScreenProfile("1280x2772 Notched + 3-Btn Nav", 1280f, 2772f, 110f, 132f),
            new ScreenProfile("1080x2340 Notched", 1080f, 2340f, 100f, 96f),
            new ScreenProfile("720x1280 (16:9)", 720f, 1280f, 0f, 0f)
        };

        try
        {
            if (activeHud != null)
                activeHud.SetActive(true);
            tabBar.gameObject.SetActive(true);

            foreach (float preset in scalePresets)
            {
                scaleConfig.baseFontSize = Mathf.Round(origBaseFontSize * preset);
                theme.ApplyScaleConfig(scaleConfig);
                for (int i = 0; i < scaledElements.Length; i++)
                    scaledElements[i].ApplyScale();

                // Assert >= 96 uPx touch-target floor on every interactive UIScaledElement
                for (int i = 0; i < scaledElements.Length; i++)
                {
                    UIScaledElement el = scaledElements[i];
                    var role = (UIScaleRole)roleField.GetValue(el);
                    if (role != UIScaleRole.StickerButton && role != UIScaleRole.FabButton && role != UIScaleRole.TabBar)
                        continue;

                    if (el.TryGetComponent(out LayoutElement le) && le != null)
                    {
                        Require(le.minHeight >= 95.5f,
                            $"[{preset:0.00}x] UIScaledElement '{el.name}' ({role}) dropped below 96 uPx minHeight ({le.minHeight:0.0}).");
                        if (role == UIScaleRole.FabButton)
                        {
                            Require(le.minWidth >= 95.5f,
                                $"[{preset:0.00}x] FabButton '{el.name}' dropped below 96 uPx minWidth ({le.minWidth:0.0}).");
                        }
                    }
                    else
                    {
                        var rt = (RectTransform)el.transform;
                        Require(rt.sizeDelta.y >= 95.5f,
                            $"[{preset:0.00}x] UIScaledElement '{el.name}' ({role}) dropped below 96 uPx height ({rt.sizeDelta.y:0.0}).");
                    }
                }

                foreach (ScreenProfile p in profiles)
                {
                    float scale = p.Width / 1280f;
                    float canvasW = 1280f;
                    float canvasH = p.Height / scale;
                    float topInset = p.NotchTopPx / scale;
                    float bottomInset = p.NavBottomPx / scale;
                    float safeH = canvasH - topInset - bottomInset;

                    hudRect.sizeDelta = new Vector2(canvasW, canvasH);
                    safeRect.offsetMin = new Vector2(0f, bottomInset);
                    safeRect.offsetMax = new Vector2(0f, -topInset);

                    LayoutRebuilder.ForceRebuildLayoutImmediate(hudRect);
                    LayoutRebuilder.ForceRebuildLayoutImmediate(bottomStack);

                    float topH = topBar.rect.height;
                    float topBottomY = safeH - 20f - topH;
                    float stackH = LayoutUtility.GetPreferredHeight(bottomStack);
                    float stackBottomY = bottomStack.anchoredPosition.y;
                    float stackTopY = stackBottomY + stackH;
                    float tabTopY = tabBar.rect.height > 1f ? tabBar.rect.height : tabBar.sizeDelta.y;

                    if (stackBottomY < tabTopY - 0.5f)
                        throw new InvalidOperationException($"[{preset:0.00}x | {p.Name}] BottomHudStack ({stackBottomY:0.0}) overlaps BottomTabBar ({tabTopY:0.0}).");
                    if (topBottomY <= stackTopY + 120f)
                        throw new InvalidOperationException($"[{preset:0.00}x | {p.Name}] Insufficient center AR viewport between TopBar ({topBottomY:0.0}) and BottomHudStack ({stackTopY:0.0}).");

                    for (int i = 0; i < screenRects.Length; i++)
                    {
                        RectTransform sr = screenRects[i];
                        sr.gameObject.SetActive(true);
                        LayoutRebuilder.ForceRebuildLayoutImmediate(sr);
                        Require(!float.IsNaN(sr.rect.width) && !float.IsNaN(sr.rect.height) &&
                                sr.rect.width >= canvasW - 2f && sr.rect.height >= safeH - 2f,
                            $"[{preset:0.00}x | {p.Name}] Screen '{screenNames[i]}' collapsed to {sr.rect.width:0.0}x{sr.rect.height:0.0} (expected ~{canvasW:0}x{safeH:0}).");
                        sr.gameObject.SetActive(false);
                    }

                    float clearPct = (topBottomY - stackTopY) / safeH * 100f;
                    Debug.Log($"[BuildPlantGrowthUI] Scale {preset:0.00}x | Profile '{p.Name}': safe={canvasW:0}x{safeH:0}, centerClear={clearPct:0.0}% ({stackTopY:0}..{topBottomY:0}).");
                }
            }
        }
        finally
        {
            scaleConfig.baseFontSize = origBaseFontSize;
            theme.ApplyScaleConfig(scaleConfig);
            for (int i = 0; i < scaledElements.Length; i++)
                scaledElements[i].ApplyScale();

            hudRect.sizeDelta = origHudSize;
            safeRect.offsetMin = origSafeMin;
            safeRect.offsetMax = origSafeMax;
            if (activeHud != null)
                activeHud.SetActive(prevActiveHud);
            tabBar.gameObject.SetActive(prevTabBar);
            for (int i = 0; i < screenRects.Length; i++)
                screenRects[i].gameObject.SetActive(prevScreenActive[i]);
        }
    }

    private static void VerifyRuntimeBehavior()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath)
            ?? throw new InvalidOperationException($"Missing {HudPrefabPath}.");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var audio = instance.GetComponent<UIAudioPlayer>();
            var progress = instance.GetComponent<PlayerProgressStore>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var toast = instance.GetComponentInChildren<ToastOverlayView>(true);
            var confirm = instance.GetComponentInChildren<ConfirmDialogView>(true);
            var celebration = instance.GetComponentInChildren<CelebrationModalView>(true);
            var scan = instance.GetComponentInChildren<EarthScanOverlayView>(true);
            var activeHud = instance.GetComponentInChildren<ActiveARHudView>(true);
            var parts = instance.GetComponentInChildren<PartsSheetView>(true);
            var conditions = instance.GetComponentInChildren<EarthConditionSheetView>(true);
            var gallery = instance.GetComponentInChildren<GalleryView>(true);
            var comparison = instance.GetComponentInChildren<ComparisonScreenView>(true);
            var quiz = instance.GetComponentInChildren<QuizScreenView>(true);
            var progView = instance.GetComponentInChildren<ProgressView>(true);
            var help = instance.GetComponentInChildren<HelpScreenView>(true);

            InvokeLifecycle(audio, "Awake");
            InvokeLifecycle(progress, "Awake");
            InvokeLifecycle(coord, "Awake");
            InvokeLifecycle(toast, "Awake");
            InvokeLifecycle(confirm, "Awake");
            InvokeLifecycle(celebration, "Awake");
            InvokeLifecycle(scan, "Awake");
            InvokeLifecycle(activeHud, "Awake");
            InvokeLifecycle(parts, "Awake");
            InvokeLifecycle(conditions, "Awake");
            InvokeLifecycle(gallery, "Awake");
            InvokeLifecycle(comparison, "Awake");
            InvokeLifecycle(quiz, "Awake");
            InvokeLifecycle(progView, "Awake");
            InvokeLifecycle(help, "Awake");

            InvokeLifecycle(coord, "OnEnable");
            InvokeLifecycle(tabBar, "OnEnable");
            InvokeLifecycle(toast, "OnEnable");
            InvokeLifecycle(confirm, "OnEnable");
            InvokeLifecycle(celebration, "OnEnable");
            InvokeLifecycle(scan, "OnEnable");
            InvokeLifecycle(activeHud, "OnEnable");
            InvokeLifecycle(parts, "OnEnable");
            InvokeLifecycle(conditions, "OnEnable");
            InvokeLifecycle(gallery, "OnEnable");
            InvokeLifecycle(comparison, "OnEnable");
            InvokeLifecycle(quiz, "OnEnable");
            InvokeLifecycle(progView, "OnEnable");
            InvokeLifecycle(help, "OnEnable");

            progress.ResetPillar(ProgressPillar.All, results);

            // 1. First-launch Quiz lock + Toast check
            string lastToast = null;
            coord.ToastRequested += msg => lastToast = msg;
            bool openedQuiz = coord.TryOpenQuizTab();
            Require(!openedQuiz, "Quiz tab must stay locked before 1 condition is collected.");
            Require(lastToast == coord.Text.toasts.saveOneToUnlockQuiz, $"Expected Quiz lock toast, got '{lastToast}'.");

            // 2. Speed cycle + Zoom clamp
            Require(Mathf.Approximately(coord.CurrentSnapshot.PlaybackSpeed, 1f), "Initial speed must be 1x.");
            coord.CycleSpeed();
            Require(Mathf.Approximately(coord.CurrentSnapshot.PlaybackSpeed, 2f), "CycleSpeed -> 2x.");
            coord.CycleSpeed();
            Require(Mathf.Approximately(coord.CurrentSnapshot.PlaybackSpeed, 0.5f), "CycleSpeed -> 0.5x.");
            coord.CycleSpeed();
            Require(Mathf.Approximately(coord.CurrentSnapshot.PlaybackSpeed, 1f), "CycleSpeed -> 1x.");

            coord.SetZoomScale(5f);
            Require(Mathf.Approximately(coord.ZoomScale, 3f), "Zoom must clamp at 3.0x.");
            coord.SetZoomScale(0.1f);
            Require(Mathf.Approximately(coord.ZoomScale, 1f), "Zoom must clamp at 1.0x.");

            // 3. 5-Part exploration queues celebration until FlushPendingPartsCelebration()
            CelebrationRequest receivedCel = null;
            coord.CelebrationRequested += req => receivedCel = req;
            foreach (string partId in new[] { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" })
                coord.ExplorePart(partId);
            Require(progress.ExploredPartCount == 5, $"Expected 5 explored parts, found {progress.ExploredPartCount}.");
            Require(receivedCel == null, "All-5-Parts celebration must wait until FlushPendingPartsCelebration.");
            coord.FlushPendingPartsCelebration();
            Require(receivedCel != null && receivedCel.Title == coord.Text.celebrations.allPartsTitle,
                "FlushPendingPartsCelebration must emit All 5 Parts Explored celebration.");

            // 4. Restoring 2 results unlocks Quiz; Gallery compare & DeleteSavedResult update state cleanly
            Guid id1 = Guid.NewGuid();
            Guid id2 = Guid.NewGuid();
            results.RestoreResults(new[]
            {
                ExperimentResult.FromSaved(id1, WaterCondition.AdequateWater, LightCondition.AdequateLight, 30f, 5, 1f, 4, "Sprout", 32f, 48f, 95f, Color.green, "Healthy"),
                ExperimentResult.FromSaved(id2, WaterCondition.NoWater, LightCondition.NoLight, 30f, 5, 0f, 0, "Dormant", 0f, 0f, null, null, "Dormant")
            });
            Require(coord.TryOpenQuizTab(), "Quiz tab must unlock after collecting >= 1 condition.");

            // 5. ScaleConfig proportional scaling across 0.85x, 1.0x, 1.25x presets + >= 96 uPx floor
            UITheme tempTheme = ScriptableObject.Instantiate(coord.Theme);
            UIScaleConfig tempScale = ScriptableObject.Instantiate(coord.ScaleConfig);
            try
            {
                float baseRef = tempScale.referenceBaseFontSize;
                tempScale.baseFontSize = Mathf.Round(baseRef * 0.85f);
                tempTheme.ApplyScaleConfig(tempScale);
                float bodySmall = tempTheme.bodySize;
                Require(tempTheme.minTouchTarget >= 96f && tempTheme.buttonHeightPx >= 96f && tempTheme.fabSizePx >= 96f,
                    "Touch targets must stay >= 96 uPx at 0.85x scale.");

                tempScale.baseFontSize = baseRef;
                tempTheme.ApplyScaleConfig(tempScale);
                float bodyMid = tempTheme.bodySize;
                Require(tempTheme.minTouchTarget >= 96f && tempTheme.buttonHeightPx >= 96f && tempTheme.fabSizePx >= 96f,
                    "Touch targets must stay >= 96 uPx at 1.0x scale.");

                tempScale.baseFontSize = Mathf.Round(baseRef * 1.25f);
                tempTheme.ApplyScaleConfig(tempScale);
                float bodyLarge = tempTheme.bodySize;
                Require(bodySmall < bodyMid && bodyMid < bodyLarge,
                    $"Expected monotonic bodySize scaling (0.85 < 1.0 < 1.25), got {bodySmall} / {bodyMid} / {bodyLarge}.");
                Require(tempTheme.minTouchTarget >= 96f && tempTheme.buttonHeightPx >= 96f && tempTheme.fabSizePx >= 96f,
                    "Touch targets must stay >= 96 uPx at 1.25x scale.");
            }
            finally
            {
                Object.DestroyImmediate(tempTheme);
                Object.DestroyImmediate(tempScale);
            }

            // 6. Exhaustive 15-cue UISoundCatalog override toggle & custom AudioClip resolution
            Require(audio.SoundCatalog != null, "UIAudioPlayer.SoundCatalog must be wired.");
            UISoundCatalog tempSounds = ScriptableObject.Instantiate(audio.SoundCatalog);
            AudioClip tempClip = AudioClip.Create("TestCustomCue", 256, 1, 44100, false);
            try
            {
                tempSounds.EnsureDefaultScales();
                foreach (UISoundCue cue in Enum.GetValues(typeof(UISoundCue)))
                {
                    tempSounds.useCustomAudioOverrides = true;
                    tempSounds.SetSlot(cue, new SoundCueSlot { customClip = null, volumeScale = 1f, pitchScale = 1f });
                    Require(!tempSounds.TryGetCustomClip(cue, out _, out _, out _),
                        $"Cue '{cue}' with null customClip must fall back to procedural PCM synthesis.");

                    tempSounds.SetSlot(cue, new SoundCueSlot { customClip = tempClip, volumeScale = 1.15f, pitchScale = 0.92f });
                    Require(tempSounds.TryGetCustomClip(cue, out AudioClip resolvedClip, out float vol, out float pitch)
                            && resolvedClip == tempClip && Mathf.Approximately(vol, 1.15f) && Mathf.Approximately(pitch, 0.92f),
                        $"Cue '{cue}' custom AudioClip override must return configured clip, volumeScale, and pitchScale.");

                    tempSounds.useCustomAudioOverrides = false;
                    Require(!tempSounds.TryGetCustomClip(cue, out _, out _, out _),
                        $"Cue '{cue}' must ignore custom overrides when useCustomAudioOverrides is false.");
                }
            }
            finally
            {
                Object.DestroyImmediate(tempClip);
                Object.DestroyImmediate(tempSounds);
            }

            // 7. UIAudioPlayer pre-synthesized PCM clips must all be non-null & non-silent (4-layer DSLR snap + chimes + ticks + fanfare)
            AssertNonSilentClip(GetPrivateField<AudioClip>(audio, "snapClip"), "snapClip (4-layer DSLR shutter)");
            AssertNonSilentClip(GetPrivateField<AudioClip>(audio, "correctClip"), "correctClip");
            AssertNonSilentClip(GetPrivateField<AudioClip>(audio, "wrongClip"), "wrongClip");
            AssertNonSilentClip(GetPrivateField<AudioClip>(audio, "starEmptyClip"), "starEmptyClip");
            AssertNonSilentClip(GetPrivateField<AudioClip>(audio, "tickLandingClip"), "tickLandingClip");
            AssertNonSilentClip(GetPrivateField<AudioClip>(audio, "outOfLivesClip"), "outOfLivesClip");
            AssertNonSilentClip(GetPrivateField<AudioClip>(audio, "celebrationClip"), "celebrationClip");

            var starEarned = GetPrivateField<AudioClip[]>(audio, "starEarnedClips");
            Require(starEarned != null && starEarned.Length == 3, "Expected 3 pre-synthesized starEarnedClips.");
            for (int i = 0; i < starEarned.Length; i++)
                AssertNonSilentClip(starEarned[i], $"starEarnedClips[{i}]");

            var tickClips = GetPrivateField<AudioClip[]>(audio, "tickClips");
            Require(tickClips != null && tickClips.Length == 8, "Expected 8 pre-synthesized tickClips.");
            for (int i = 0; i < tickClips.Length; i++)
                AssertNonSilentClip(tickClips[i], $"tickClips[{i}]");

            // 8. ComparisonScreenView full Water + Light takeaway labels & codes
            coord.SetActiveTab(AppTab.ARLab);
            coord.OpenSheet(HudSheet.Gallery);
            // GalleryView pre-selects slots 0 and 1 when >= 2 results exist; toggle both off/on to preserve [AA, NN] order
            InvokeLifecycle(gallery, "OnSlotShortClicked", 0);
            InvokeLifecycle(gallery, "OnSlotShortClicked", 1);
            InvokeLifecycle(gallery, "OnSlotShortClicked", 0);
            InvokeLifecycle(gallery, "OnSlotShortClicked", 1);
            InvokeLifecycle(gallery, "OnCompareClicked");
            Require(coord.CurrentSnapshot.ActiveSheet == HudSheet.Compare, "Gallery Compare CTA must open ComparisonScreen.");
            var cmpTakeaway = GetPrivateField<TMPro.TMP_Text>(comparison, "takeawayBodyLabel");
            var cmpCardA = GetPrivateField<ComparisonScreenView.ConditionCardRefs>(comparison, "cardA");
            var cmpCardB = GetPrivateField<ComparisonScreenView.ConditionCardRefs>(comparison, "cardB");
            Require(cmpCardA != null && cmpCardA.codeLabel.text == "AA", $"Expected cardA short code 'AA', got '{cmpCardA?.codeLabel?.text}'.");
            Require(cmpCardB != null && cmpCardB.codeLabel.text == "NN", $"Expected cardB short code 'NN', got '{cmpCardB?.codeLabel?.text}'.");
            Require(cmpTakeaway != null &&
                    cmpTakeaway.text.IndexOf("Adequate Water + Adequate Light", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    cmpTakeaway.text.IndexOf("No Water + No Light", StringComparison.OrdinalIgnoreCase) >= 0,
                $"Expected full Water+Light labels in Comparison takeaway, got '{cmpTakeaway?.text}'.");

            // DeleteSavedResult drops count from 2 -> 1
            Require(coord.DeleteSavedResult(id1), "DeleteSavedResult must remove saved entry.");
            Require(results.Results.Count == 1, $"Expected 1 remaining saved result, got {results.Results.Count}.");

            // 9. PartsSheetView & HelpScreenView dynamic accordion heights
            InvokeLifecycle(parts, "RefreshRows", coord.CurrentSnapshot);
            var partRows = GetPrivateField<PartsSheetView.PartRowRefs[]>(parts, "rows");
            Require(partRows != null && partRows.Length == 5 && partRows[0].descLayout != null && partRows[0].descLayout.preferredHeight > 20f,
                $"Expected PartsSheet row 0 expanded height > 20 uPx, got {partRows?[0]?.descLayout?.preferredHeight:0.0}.");

            coord.OpenSheet(HudSheet.Help);
            var helpSteps = GetPrivateField<HelpScreenView.HelpStepRefs[]>(help, "steps");
            Require(helpSteps != null && helpSteps.Length == 4 && helpSteps[0].bodyLayout != null && helpSteps[0].bodyLayout.preferredHeight > 100f,
                $"Expected HelpScreen step 0 expanded height > 100 uPx, got {helpSteps?[0]?.bodyLayout?.preferredHeight:0.0}.");
            coord.CloseSheet();

            // 10. QuizScreenView unified top bar + Review + Reset Quiz -> Confirm regression
            progress.ResetPillar(ProgressPillar.Quiz, results);
            coord.SetActiveTab(AppTab.ARLab);
            Require(coord.TryOpenQuizTab(), "Quiz must open when 1 condition remains.");
            var quizSharedTopBar = GetPrivateField<GameObject>(quiz, "sharedTopBar");
            var quizConfirmPanel = GetPrivateField<GameObject>(quiz, "confirmPanel");
            var quizReviewPanel = GetPrivateField<GameObject>(quiz, "reviewPanel");
            Require(quizSharedTopBar != null && quizSharedTopBar.activeSelf, "Quiz unified SharedTopBar must remain active.");
            Require(quizConfirmPanel != null && quizConfirmPanel.activeSelf, "First-time Quiz must display Confirm panel.");

            progress.RecordQuizCompletion(800, 8, 8, 22, 3, true);
            Require(progress.QuizConfirmedOnce && progress.QuizBestScore == 800, "RecordQuizCompletion must persist stats.");
            coord.SetActiveTab(AppTab.ARLab);
            Require(coord.TryOpenQuizTab(), "Quiz must reopen after completion.");
            Require(quizSharedTopBar.activeSelf && quizReviewPanel != null && quizReviewPanel.activeSelf,
                "Returning Quiz must keep SharedTopBar active and display Review panel.");

            coord.ResetProgressPillar(ProgressPillar.Quiz);
            Require(!progress.QuizConfirmedOnce && progress.QuizBestScore == 0, "ResetProgressPillar(Quiz) must reset Quiz state.");
            Require(quizConfirmPanel.activeSelf && !quizReviewPanel.activeSelf,
                "ResetProgressPillar(Quiz) while on Quiz tab must immediately return to First-Time Confirm panel.");

            // 11. ProgressView 100% full mastery -> Reset All returns 0%
            results.RestoreResults(new[]
            {
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 30f, 5, 1f, 4, "Sprout", 32f, 48f, 95f, Color.green, "Healthy"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 30f, 5, 0f, 0, "Dormant", 0f, 0f, null, null, "Dry"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 30f, 5, 0.2f, 1, "Stunted", 8f, 0f, null, null, "Waterlogged"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 30f, 5, 0.9f, 4, "Etiolated", 28f, 65f, 15f, Color.yellow, "Pale"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 30f, 5, 0f, 0, "Dormant", 0f, 0f, null, null, "Dormant"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 30f, 5, 0.15f, 1, "Stunted", 5f, 0f, null, null, "Dark wet")
            });
            int totalQ = quiz.TotalQuizQuestions;
            progress.SyncSavedResults(results.Results);
            progress.RecordQuizCompletion(totalQ * 100, totalQ, totalQ, 19, 3, true);
            coord.SetActiveTab(AppTab.Progress);
            var progPctLabel = GetPrivateField<TMPro.TMP_Text>(progView, "overallPercentLabel");
            Require(progPctLabel != null && progPctLabel.text == "100%",
                $"Expected ProgressView 100% under full mastery, got '{progPctLabel?.text}'.");

            progress.ResetPillar(ProgressPillar.All, results);
            Require(progPctLabel.text == "0%",
                $"Expected ProgressView 0% after Reset All, got '{progPctLabel.text}'.");
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    private static void InvokeLifecycle(object target, string methodName, params object[] args)
    {
        if (target == null)
            return;
        MethodInfo m = target.GetType().GetMethod(methodName, NonPublicInstance);
        m?.Invoke(target, args != null && args.Length > 0 ? args : null);
    }

    private static T GetPrivateField<T>(object target, string fieldName) where T : class
    {
        Require(target != null, $"Cannot read '{fieldName}' from null target.");
        FieldInfo f = target.GetType().GetField(fieldName, NonPublicInstance)
            ?? throw new InvalidOperationException($"Field '{fieldName}' not found on {target.GetType().Name}.");
        return f.GetValue(target) as T;
    }

    private static void AssertNonSilentClip(AudioClip clip, string label)
    {
        Require(clip != null, $"Missing AudioClip '{label}'.");
        Require(clip.samples > 0 && clip.channels > 0, $"Empty AudioClip '{label}' ({clip.samples} samples, {clip.channels} ch).");
        var samples = new float[clip.samples * clip.channels];
        Require(clip.GetData(samples, 0), $"AudioClip.GetData failed for '{label}'.");
        float maxAbs = 0f;
        for (int i = 0; i < samples.Length; i++)
        {
            float a = Mathf.Abs(samples[i]);
            if (a > maxAbs)
                maxAbs = a;
        }
        Require(maxAbs > 0.01f, $"AudioClip '{label}' appears silent (maxAbs={maxAbs:0.0000}).");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
