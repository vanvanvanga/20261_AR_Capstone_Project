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

        Vector2 origHudSize = hudRect.sizeDelta;
        Vector2 origSafeMin = safeRect.offsetMin;
        Vector2 origSafeMax = safeRect.offsetMax;
        bool prevActiveHud = activeHud != null && activeHud.activeSelf;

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
                float tabTopY = tabBar.sizeDelta.y;

                if (stackBottomY < tabTopY - 0.5f)
                    throw new InvalidOperationException($"[{p.Name}] BottomHudStack ({stackBottomY:0.0}) overlaps BottomTabBar ({tabTopY:0.0}).");
                if (topBottomY <= stackTopY + 120f)
                    throw new InvalidOperationException($"[{p.Name}] Insufficient center AR viewport between TopBar ({topBottomY:0.0}) and BottomHudStack ({stackTopY:0.0}).");

                float clearPct = (topBottomY - stackTopY) / safeH * 100f;
                Debug.Log($"[BuildPlantGrowthUI] Profile '{p.Name}': safe={canvasW:0}x{safeH:0}, centerClear={clearPct:0.0}% ({stackTopY:0}..{topBottomY:0}).");
            }
        }
        finally
        {
            hudRect.sizeDelta = origHudSize;
            safeRect.offsetMin = origSafeMin;
            safeRect.offsetMax = origSafeMax;
            if (activeHud != null)
                activeHud.SetActive(prevActiveHud);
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
            var quiz = instance.GetComponentInChildren<QuizScreenView>(true);
            var progView = instance.GetComponentInChildren<ProgressView>(true);
            var gallery = instance.GetComponentInChildren<GalleryView>(true);

            InvokeLifecycle(audio, "Awake");
            InvokeLifecycle(progress, "Awake");
            InvokeLifecycle(coord, "Awake");
            InvokeLifecycle(toast, "Awake");
            InvokeLifecycle(confirm, "Awake");
            InvokeLifecycle(celebration, "Awake");
            InvokeLifecycle(quiz, "Awake");
            InvokeLifecycle(progView, "Awake");
            InvokeLifecycle(gallery, "Awake");

            InvokeLifecycle(coord, "OnEnable");
            InvokeLifecycle(tabBar, "OnEnable");
            InvokeLifecycle(toast, "OnEnable");
            InvokeLifecycle(confirm, "OnEnable");
            InvokeLifecycle(celebration, "OnEnable");
            InvokeLifecycle(quiz, "OnEnable");
            InvokeLifecycle(progView, "OnEnable");
            InvokeLifecycle(gallery, "OnEnable");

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

            // 4. Restoring 2 results unlocks Quiz; DeleteSavedResult drops count to 1
            Guid id1 = Guid.NewGuid();
            Guid id2 = Guid.NewGuid();
            results.RestoreResults(new[]
            {
                ExperimentResult.FromSaved(id1, WaterCondition.AdequateWater, LightCondition.AdequateLight, 30f, 5, 1f, 4, "Sprout", 32f, 48f, 95f, Color.green, "Healthy"),
                ExperimentResult.FromSaved(id2, WaterCondition.NoWater, LightCondition.NoLight, 30f, 5, 0f, 0, "Dormant", 0f, 0f, null, null, "Dormant")
            });
            Require(coord.TryOpenQuizTab(), "Quiz tab must unlock after collecting >= 1 condition.");
            Require(coord.DeleteSavedResult(id1), "DeleteSavedResult must remove saved entry.");
            Require(results.Results.Count == 1, $"Expected 1 remaining saved result, got {results.Results.Count}.");

            // 5. Reset Quiz pillar returns QuizConfirmedOnce to false
            progress.RecordQuizCompletion(800, 8, 8, 22, 3, true);
            Require(progress.QuizConfirmedOnce && progress.QuizBestScore == 800, "RecordQuizCompletion must persist stats.");
            coord.ResetProgressPillar(ProgressPillar.Quiz);
            Require(!progress.QuizConfirmedOnce && progress.QuizBestScore == 0, "ResetProgressPillar(Quiz) must reset Quiz state.");

            // 6. ScaleConfig proportional scaling across 0.85x, 1.0x, 1.25x presets + >= 96 uPx floor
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

            // 7. UISoundCatalog override toggle & custom AudioClip resolution
            Require(audio.SoundCatalog != null, "UIAudioPlayer.SoundCatalog must be wired.");
            UISoundCatalog tempSounds = ScriptableObject.Instantiate(audio.SoundCatalog);
            AudioClip tempClip = AudioClip.Create("TestCustomSnap", 256, 1, 44100, false);
            try
            {
                tempSounds.EnsureDefaultScales();
                tempSounds.cameraSnap.customClip = null;
                Require(!tempSounds.TryGetCustomClip(UISoundCue.CameraSnap, out _, out _, out _),
                    "Null customClip must fall back to procedural PCM synthesis.");

                tempSounds.cameraSnap.customClip = tempClip;
                tempSounds.cameraSnap.volumeScale = 1.25f;
                tempSounds.cameraSnap.pitchScale = 0.9f;
                tempSounds.useCustomAudioOverrides = true;
                Require(tempSounds.TryGetCustomClip(UISoundCue.CameraSnap, out AudioClip resolvedClip, out float vol, out float pitch)
                        && resolvedClip == tempClip && Mathf.Approximately(vol, 1.25f) && Mathf.Approximately(pitch, 0.9f),
                    "Custom AudioClip override must return configured clip, volumeScale, and pitchScale.");

                tempSounds.useCustomAudioOverrides = false;
                Require(!tempSounds.TryGetCustomClip(UISoundCue.CameraSnap, out _, out _, out _),
                    "Disabling useCustomAudioOverrides must disable custom clip resolution.");
            }
            finally
            {
                Object.DestroyImmediate(tempClip);
                Object.DestroyImmediate(tempSounds);
            }

            progress.ResetPillar(ProgressPillar.All, results);
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    private static void InvokeLifecycle(object target, string methodName)
    {
        if (target == null)
            return;
        MethodInfo m = target.GetType().GetMethod(methodName, NonPublicInstance);
        m?.Invoke(target, null);
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
