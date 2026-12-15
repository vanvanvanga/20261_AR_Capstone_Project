using System;
using System.IO;
using System.Linq;
using System.Reflection;
using PlantGrowth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Phase 5 QA audit verifying regressions, zero missing scripts, multi-resolution/notched layouts, and runtime modal logic.</summary>
public static class VerifyPhase5UI
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string PrefabsFolder = "Assets/Prefabs/UI/PlantGrowth";
    private const string HudPrefabPath = PrefabsFolder + "/PlantARHudCanvas.prefab";
    private const BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private readonly struct ScreenProfile
    {
        public readonly string Name;
        public readonly float Width;
        public readonly float Height;
        public readonly float NotchTopPx;
        public readonly float NotchBottomPx;

        public ScreenProfile(string name, float width, float height, float notchTopPx, float notchBottomPx)
        {
            Name = name;
            Width = width;
            Height = height;
            NotchTopPx = notchTopPx;
            NotchBottomPx = notchBottomPx;
        }
    }

    [MenuItem("PlantGrowth/UI/Phase 5 - Run Full UI QA Audit")]
    public static void RunFullAudit()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run VerifyPhase5UI in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();
        BuildPhase4Modals.VerifyPhase4();

        VerifyZeroMissingScriptsAndLegacyTexts();
        VerifyMultiResolutionLayouts();
        VerifyRuntimeCoordinatorAndModals();

        Debug.Log("[VerifyPhase5UI] PASS: Foundation, Phases 2-4, 0 missing scripts, 4 screen profiles, and runtime modal logic verified.");
    }

    private static void VerifyZeroMissingScriptsAndLegacyTexts()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing > 0)
                    throw new InvalidOperationException($"Missing script(s) ({missing}) on scene GameObject '{t.name}'.");
            }
        }

        string[] prefabPaths = Directory.GetFiles(PrefabsFolder, "*.prefab");
        if (prefabPaths.Length < 10)
            throw new InvalidOperationException($"Expected at least 10 UI prefabs in {PrefabsFolder}, found {prefabPaths.Length}.");

        foreach (string rawPath in prefabPaths)
        {
            string assetPath = rawPath.Replace('\\', '/');
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath)
                ?? throw new InvalidOperationException($"Failed to load prefab {assetPath}");

            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing > 0)
                    throw new InvalidOperationException($"Missing script(s) ({missing}) on prefab '{assetPath}' node '{t.name}'.");
            }

            if (prefab.GetComponentsInChildren<Text>(true).Length > 0)
                throw new InvalidOperationException($"Prefab '{assetPath}' contains legacy UnityEngine.UI.Text.");
        }
    }

    private static void VerifyMultiResolutionLayouts()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject hudRoot = scene.GetRootGameObjects().FirstOrDefault(r => r.GetComponent<PlantARHudCoordinator>() != null)
            ?? throw new InvalidOperationException("PlantARHudCanvas not found in AR_BeanTracking.unity.");

        var hudRect = (RectTransform)hudRoot.transform;
        var safeRect = hudRoot.transform.Find("SafeArea") as RectTransform
            ?? throw new InvalidOperationException("Missing SafeArea");

        var topContent = safeRect.Find("ActiveHudTop/Content") as RectTransform;
        var dockContent = safeRect.Find("PlaybackDock/Content") as RectTransform;
        var lostBanner = topContent.Find("TrackingLostBanner")?.gameObject;
        var toolsRow = safeRect.Find("ViewportToolsBar/ToolsRow") as RectTransform;
        var calloutCard = safeRect.Find("HotspotLayer/HotspotCalloutCard") as RectTransform;

        Vector2 origHudSize = hudRect.sizeDelta;
        Vector2 origSafeMin = safeRect.offsetMin;
        Vector2 origSafeMax = safeRect.offsetMax;
        bool prevTop = topContent.gameObject.activeSelf;
        bool prevDock = dockContent.gameObject.activeSelf;
        bool prevLost = lostBanner != null && lostBanner.activeSelf;
        bool prevTools = toolsRow.gameObject.activeSelf;
        bool prevCallout = calloutCard.gameObject.activeSelf;

        var profiles = new[]
        {
            new ScreenProfile("720x1280 (16:9)", 720f, 1280f, 0f, 0f),
            new ScreenProfile("1080x1920 (9:16)", 1080f, 1920f, 0f, 0f),
            new ScreenProfile("1080x2340 (19.5:9)", 1080f, 2340f, 0f, 0f),
            new ScreenProfile("1080x2340 Notched", 1080f, 2340f, 110f, 72f)
        };

        try
        {
            topContent.gameObject.SetActive(true);
            dockContent.gameObject.SetActive(true);
            if (lostBanner != null)
                lostBanner.SetActive(false);
            toolsRow.gameObject.SetActive(true);
            calloutCard.gameObject.SetActive(true);

            foreach (ScreenProfile p in profiles)
            {
                float logW = Mathf.Log(p.Width / 1080f, 2f);
                float logH = Mathf.Log(p.Height / 1920f, 2f);
                float scale = Mathf.Pow(2f, Mathf.Lerp(logW, logH, 0.5f));
                float canvasW = p.Width / scale;
                float canvasH = p.Height / scale;
                float topInset = p.NotchTopPx / scale;
                float bottomInset = p.NotchBottomPx / scale;
                float safeHeight = canvasH - topInset - bottomInset;

                hudRect.sizeDelta = new Vector2(canvasW, canvasH);
                safeRect.offsetMin = new Vector2(0f, bottomInset);
                safeRect.offsetMax = new Vector2(0f, -topInset);

                LayoutRebuilder.ForceRebuildLayoutImmediate(hudRect);
                LayoutRebuilder.ForceRebuildLayoutImmediate(topContent);
                LayoutRebuilder.ForceRebuildLayoutImmediate(dockContent);
                LayoutRebuilder.ForceRebuildLayoutImmediate(calloutCard);

                float topH = LayoutUtility.GetPreferredHeight(topContent);
                float dockH = LayoutUtility.GetPreferredHeight(dockContent);
                float calloutH = LayoutUtility.GetPreferredHeight(calloutCard);

                float chrome = topH + 20f + dockH + 24f;
                float chromeRatio = chrome / safeHeight;
                float clearPct = (1f - chromeRatio) * 100f;

                float topBottomY = safeHeight - 20f - topH;
                float dockTopY = 24f + dockH;
                float toolsBottomY = toolsRow.offsetMin.y;
                float toolsTopY = toolsRow.offsetMax.y;
                float calloutBottomY = calloutCard.offsetMin.y;
                float calloutTopY = calloutBottomY + calloutH;

                if (chromeRatio > 0.35f)
                    throw new InvalidOperationException($"[{p.Name}] Chrome {chrome:0.0}px exceeds 35% of safeHeight {safeHeight:0.0}px ({clearPct:0.0}% clear).");
                if (topBottomY <= dockTopY)
                    throw new InvalidOperationException($"[{p.Name}] ActiveHudTop overlaps PlaybackDock ({topBottomY:0.0} <= {dockTopY:0.0}).");
                if (toolsBottomY < dockTopY - 0.5f)
                    throw new InvalidOperationException($"[{p.Name}] ViewportToolsBar ({toolsBottomY:0.0}) overlaps PlaybackDock ({dockTopY:0.0}).");
                if (calloutBottomY < toolsTopY - 0.5f)
                    throw new InvalidOperationException($"[{p.Name}] HotspotCalloutCard ({calloutBottomY:0.0}) overlaps ViewportToolsBar ({toolsTopY:0.0}).");
                if (topBottomY <= calloutTopY)
                    throw new InvalidOperationException($"[{p.Name}] HotspotCalloutCard ({calloutTopY:0.0}) overlaps ActiveHudTop ({topBottomY:0.0}).");

                Debug.Log($"[VerifyPhase5UI] Profile '{p.Name}': safe={canvasW:0}x{safeHeight:0}, chrome={chrome:0.0}px, clear={clearPct:0.0}%, dockTop={dockTopY:0.0}, tools={toolsBottomY:0}..{toolsTopY:0}, calloutTop={calloutTopY:0.0}");
            }
        }
        finally
        {
            hudRect.sizeDelta = origHudSize;
            safeRect.offsetMin = origSafeMin;
            safeRect.offsetMax = origSafeMax;
            topContent.gameObject.SetActive(prevTop);
            dockContent.gameObject.SetActive(prevDock);
            if (lostBanner != null)
                lostBanner.SetActive(prevLost);
            toolsRow.gameObject.SetActive(prevTools);
            calloutCard.gameObject.SetActive(prevCallout);
        }
    }

    private static void VerifyRuntimeCoordinatorAndModals()
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath)
            ?? throw new InvalidOperationException($"Missing prefab at {HudPrefabPath}");

        GameObject tempCanvas = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
        try
        {
            var coordinator = tempCanvas.GetComponent<PlantARHudCoordinator>();
            var help = tempCanvas.GetComponentInChildren<HelpSheetView>(true);
            var compare = tempCanvas.GetComponentInChildren<ComparisonModalView>(true);
            var quiz = tempCanvas.GetComponentInChildren<QuizModalView>(true);

            // Explicitly run Awake + OnEnable in EditMode on relevant components.
            InvokeLifecycle(coordinator, "Awake");
            InvokeLifecycle(quiz, "Awake");
            InvokeLifecycle(coordinator, "OnEnable");
            InvokeLifecycle(help, "OnEnable");
            InvokeLifecycle(compare, "OnEnable");
            InvokeLifecycle(quiz, "OnEnable");

            // 1. Speed cycle & initial snapshot
            Require(!coordinator.CurrentSnapshot.HasPlant, "Initial snapshot should have HasPlant == false.");
            Require(Mathf.Approximately(coordinator.CurrentSnapshot.PlaybackSpeed, 1f), "Initial speed must be 1x.");
            coordinator.CycleSpeed();
            Require(Mathf.Approximately(coordinator.CurrentSnapshot.PlaybackSpeed, 2f), "First CycleSpeed must switch to 2x.");
            coordinator.CycleSpeed();
            Require(Mathf.Approximately(coordinator.CurrentSnapshot.PlaybackSpeed, 0.5f), "Second CycleSpeed must switch to 0.5x.");
            coordinator.CycleSpeed();
            Require(Mathf.Approximately(coordinator.CurrentSnapshot.PlaybackSpeed, 1f), "Third CycleSpeed must return to 1x.");

            // 2. Mutual exclusion across sheets
            GameObject helpRoot = GetField<GameObject>(help, "root");
            GameObject compareRoot = GetField<GameObject>(compare, "root");
            GameObject quizRoot = GetField<GameObject>(quiz, "root");

            coordinator.OpenSheet(HudSheet.Help);
            Require(helpRoot.activeSelf && !compareRoot.activeSelf && !quizRoot.activeSelf, "Help sheet should be exclusively active.");

            // 3. Comparison empty state
            coordinator.OpenSheet(HudSheet.Compare);
            Require(!helpRoot.activeSelf && compareRoot.activeSelf && !quizRoot.activeSelf, "Compare modal should be exclusively active.");
            Require(GetField<GameObject>(compare, "emptyStateCard").activeSelf, "Compare empty state should show with 0 saved results.");
            Require(!GetField<GameObject>(compare, "comparisonContent").activeSelf, "Compare content should hide with 0 saved results.");
            Require(!GetField<UIButtonVisual>(compare, "clearButton").Button.interactable, "Clear button must be disabled when 0 results saved.");

            // 4. Quiz modal lifecycle, disabled Next button alpha, NFR-11 icon feedback, exit confirmation
            coordinator.OpenSheet(HudSheet.Quiz);
            Require(!helpRoot.activeSelf && !compareRoot.activeSelf && quizRoot.activeSelf, "Quiz modal should be exclusively active.");
            Require(GetField<GameObject>(quiz, "questionViewRoot").activeSelf, "Quiz question view should be active.");
            Require(!GetField<GameObject>(quiz, "summaryViewRoot").activeSelf, "Quiz summary view should be hidden initially.");

            var nextBtn = GetField<UIButtonVisual>(quiz, "nextButton");
            Require(!nextBtn.Button.interactable && nextBtn.CanvasGroup.alpha < 0.5f,
                $"Quiz Next button must be non-interactable and visually dimmed (<0.5 alpha) before answering (alpha={nextBtn.CanvasGroup.alpha}).");

            var segRoot = GetField<Transform>(quiz, "progressSegmentsRoot");
            int activeSegs = 0;
            for (int i = 0; i < segRoot.childCount; i++)
            {
                if (segRoot.GetChild(i).gameObject.activeSelf)
                    activeSegs++;
            }
            Require(activeSegs == 10, $"Expected 10 active quiz progress segments, found {activeSegs}.");

            var options = GetField<QuizModalView.QuizOptionRefs[]>(quiz, "options");
            options[0].button.onClick.Invoke();

            Require(GetField<GameObject>(quiz, "feedbackCard").activeSelf, "Feedback card must appear after answering.");
            Require(nextBtn.Button.interactable && nextBtn.CanvasGroup.alpha >= 0.99f,
                "Quiz Next button must enable and restore full alpha after answering.");

            bool anyIconShown = options.Any(o => o != null && o.badgeIcon != null && o.badgeIcon.gameObject.activeSelf);
            Require(anyIconShown, "At least one quiz option must show a check/close icon (NFR-11 non-color-only feedback).");

            var closeQuizBtn = GetField<UIButtonVisual>(quiz, "closeButton");
            closeQuizBtn.Button.onClick.Invoke();
            GameObject exitOverlay = GetField<GameObject>(quiz, "exitConfirmOverlay");
            Require(exitOverlay.activeSelf, "Mid-quiz close must open exit confirmation overlay.");

            var confirmExitBtn = GetField<UIButtonVisual>(quiz, "confirmExitButton");
            confirmExitBtn.Button.onClick.Invoke();
            Require(coordinator.CurrentSnapshot.ActiveSheet == HudSheet.None && !quizRoot.activeSelf,
                "Confirming quiz exit must close modal and reset ActiveSheet to None.");
        }
        finally
        {
            Object.DestroyImmediate(tempCanvas);
        }
    }

    private static void InvokeLifecycle(object target, string methodName)
    {
        if (target == null)
            return;
        MethodInfo method = target.GetType().GetMethod(methodName, NonPublicInstance);
        method?.Invoke(target, null);
    }

    private static T GetField<T>(object target, string fieldName) where T : class
    {
        FieldInfo field = target.GetType().GetField(fieldName, NonPublicInstance)
            ?? throw new InvalidOperationException($"Missing field '{fieldName}' on {target.GetType().Name}.");
        return field.GetValue(target) as T
            ?? throw new InvalidOperationException($"Field '{fieldName}' on {target.GetType().Name} was null.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
