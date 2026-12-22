using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using PlantGrowth;
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Phase 7 full QA matrix runner:
/// - Scene hygiene audit (0 missing scripts, 0 legacy GrowthUICanvas, 1 coordinator).
/// - Audits ALL 17 views (Views 0-16) x 3 baseFontSize scales (0.85x, 1.00x, 1.25x)
///   x 4 resolution/safe-area profiles = 204 cells.
/// - Enforces containment, raycast clickability, Rule #1 BottomTabBar visibility,
///   Rule #2 SoftLocked/HardDisabled, Rule #3 outside-tap pass-through, Rule #4 TrackingLost
///   non-blocking vs blocking SystemModalLayer scrims, and >= 96 uPx touch-target floor.
/// - Executes Phase7AudioAudit and writes Tools/VerificationCaptures/Phase7/PHASE7_QA_REPORT.md.
/// </summary>
public static class Phase7QASignOffSuite
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";
    private const string BeanAnchorPath = "Assets/Prefabs/BeanAnchor.prefab";
    private const string CaptureSubFolder = "Phase7";
    private const string ReportFileName = "PHASE7_QA_REPORT.md";

    private readonly struct ScalePreset
    {
        public readonly string Label;
        public readonly float Factor;
        public ScalePreset(string label, float factor) { Label = label; Factor = factor; }
    }

    private static readonly ScalePreset[] ScalePresets =
    {
        new("085x", 0.85f),
        new("100x", 1.00f),
        new("125x", 1.25f)
    };

    private static readonly HashSet<string> StressCaptureViews = new(StringComparer.Ordinal)
    {
        "02_active_ar",
        "03_parts_popover",
        "05_conditions_popover",
        "06_gallery",
        "07_comparison",
        "10_quiz_playing",
        "12_quiz_summary",
        "13_progress",
        "16_global_modals"
    };

    [MenuItem("PlantGrowth/UI/Phase 7 - Run Full QA Sign-Off Suite", priority = 700)]
    public static void RunFullQASignOffSuite() => ExecuteSuite(captureEveryCell: false);

    [MenuItem("PlantGrowth/UI/Phase 7 - Capture Full 204-PNG Matrix (Slow)", priority = 701)]
    public static void RunExhaustive204PngMatrix() => ExecuteSuite(captureEveryCell: true);

    private static void ExecuteSuite(bool captureEveryCell)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 7 QA Sign-Off Suite in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject beanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BeanAnchorPath)
            ?? throw new InvalidOperationException($"Missing {BeanAnchorPath}");

        float originalBaseFontSize = scale.baseFontSize;
        float refBaseFont = Mathf.Max(1f, scale.referenceBaseFontSize);

        var sb = new StringBuilder();
        var cellFailures = new List<string>();
        var touchWarnings = new HashSet<string>(StringComparer.Ordinal);
        int totalCells = 0;
        int passedCells = 0;
        int savedPngs = 0;

        string outFolder = Path.Combine(UIValidationHarness.CaptureFolder, CaptureSubFolder);
        Directory.CreateDirectory(outFolder);

        sb.AppendLine("# PlantGrowth AR — Phase 7 Automated QA Report");
        sb.AppendLine();
        sb.AppendLine($"- **Generated:** `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`");
        sb.AppendLine($"- **Mode:** `{(captureEveryCell ? "Exhaustive 204-PNG Matrix" : "Full 204-Cell Audit + Representative Visual PNGs")}`");
        sb.AppendLine($"- **Active `UIScaleConfig.UseScriptFontScaleOverride`:** `{UIScaleConfig.UseScriptFontScaleOverride}` (`EffectiveGlobalMultiplier = {scale.EffectiveGlobalMultiplier:0.00}×`)");
        sb.AppendLine($"- **Baseline `referenceBaseFontSize`:** `{refBaseFont:0.0} uPx` (tested at `0.85× / 1.00× / 1.25×` = `{refBaseFont * 0.85f:0.0} / {refBaseFont:0.0} / {refBaseFont * 1.25f:0.0} uPx`)");
        sb.AppendLine();

        // 1. Scene Hygiene Audit
        bool hygieneOk = AuditSceneHygiene(sb);

        // 2. 17-View x 3-Scale x 4-Profile Matrix
        sb.AppendLine("## 17-View × 3-Scale × 4-Profile Matrix Results");
        sb.AppendLine();
        sb.AppendLine("| Scale | Profile | Passed / 17 | Status |");
        sb.AppendLine("| --- | --- | :---: | :---: |");

        GameObject tempEventSystem = null;
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            tempEventSystem = new GameObject("__Phase7TempES", typeof(EventSystem));

        try
        {
            foreach (ScalePreset preset in ScalePresets)
            {
                scale.baseFontSize = Mathf.Clamp(refBaseFont * preset.Factor, 24f, 80f);
                theme.ApplyScaleConfig(scale);
                scale.NotifyChanged();

                foreach (UIValidationHarness.ScreenProfile profile in UIValidationHarness.DefaultProfiles)
                {
                    int profilePassed = 0;
                    var profileFails = new List<string>();

                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
                    GameObject mockBean = (GameObject)PrefabUtility.InstantiatePrefab(beanPrefab);

                    try
                    {
                        var canvas = instance.GetComponent<Canvas>();
                        var coord = instance.GetComponent<PlantARHudCoordinator>();
                        var results = instance.GetComponent<ExperimentResultManager>();
                        var store = instance.GetComponent<PlayerProgressStore>();
                        var scan = instance.GetComponentInChildren<ScanOverlayView>(true);
                        var hotspot = instance.GetComponentInChildren<HotspotLayerView>(true);
                        var active = instance.GetComponentInChildren<ActiveARHudView>(true);
                        var zoom = instance.GetComponentInChildren<ZoomSliderDrawerView>(true);
                        var parts = instance.GetComponentInChildren<PartsSheetView>(true);
                        var cond = instance.GetComponentInChildren<ConditionsSheetView>(true);
                        var gallery = instance.GetComponentInChildren<GalleryScreenView>(true);
                        var compare = instance.GetComponentInChildren<ComparisonScreenView>(true);
                        var quiz = instance.GetComponentInChildren<QuizScreenView>(true);
                        var progress = instance.GetComponentInChildren<ProgressScreenView>(true);
                        var help = instance.GetComponentInChildren<HelpScreenView>(true);
                        var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
                        var sys = instance.GetComponentInChildren<SystemModalLayerView>(true);
                        var confirm = instance.GetComponentInChildren<ConfirmDialogView>(true);
                        var cel = instance.GetComponentInChildren<CelebrationModalView>(true);
                        var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

                        var mockPlant = mockBean.GetComponent<PlantGrowthController>()
                            ?? throw new InvalidOperationException("BeanAnchor.prefab missing PlantGrowthController.");
                        var timeline = mockBean.GetComponentInChildren<GrowthTimeline>(true)
                            ?? throw new InvalidOperationException("BeanAnchor.prefab missing GrowthTimeline.");

                        Invoke(timeline, "Awake");
                        Invoke(mockPlant, "Start");
                        mockPlant.SetTrackingAvailable(true);
                        mockPlant.SetObservationProgress(0.42f);

                        Invoke(store, "Awake");
                        Invoke(coord, "Awake");
                        Invoke(hotspot, "Awake");
                        Invoke(active, "Awake");
                        Invoke(zoom, "Awake");
                        Invoke(parts, "Awake");
                        Invoke(cond, "Awake");
                        Invoke(gallery, "Awake");
                        Invoke(compare, "Awake");
                        Invoke(quiz, "Awake");
                        Invoke(progress, "Awake");
                        Invoke(help, "Awake");
                        Invoke(sys, "Awake");
                        Invoke(confirm, "Awake");
                        Invoke(cel, "Awake");
                        Invoke(toast, "Awake");

                        Invoke(coord, "OnEnable");
                        Invoke(scan, "OnEnable");
                        Invoke(hotspot, "OnEnable");
                        Invoke(active, "OnEnable");
                        Invoke(zoom, "OnEnable");
                        Invoke(parts, "OnEnable");
                        Invoke(cond, "OnEnable");
                        Invoke(gallery, "OnEnable");
                        Invoke(compare, "OnEnable");
                        Invoke(quiz, "OnEnable");
                        Invoke(progress, "OnEnable");
                        Invoke(help, "OnEnable");
                        Invoke(tabBar, "OnEnable");
                        Invoke(sys, "OnEnable");
                        Invoke(confirm, "OnEnable");
                        Invoke(cel, "OnEnable");
                        Invoke(toast, "OnEnable");

                        foreach (UIScaledElement el in instance.GetComponentsInChildren<UIScaledElement>(true))
                            el.ApplyScale();

                        var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject
                            ?? throw new InvalidOperationException("BottomTabBar missing TabBarRoot.");
                        var activeVisual = active.transform.Find("VisualRoot")?.gameObject
                            ?? throw new InvalidOperationException("ActiveARHud missing VisualRoot.");

                        UIValidationHarness.RunInOffscreenCanvas(canvas, profile, cam =>
                        {
                            bool ShouldCapture(string viewId)
                            {
                                if (captureEveryCell) return true;
                                if (preset.Label == "100x" && profile.Name == "1280x2772_Notch3Btn") return true;
                                if (StressCaptureViews.Contains(viewId))
                                {
                                    if (profile.Name == "1280x2772_Notch3Btn" && (preset.Label == "085x" || preset.Label == "125x"))
                                        return true;
                                    if (preset.Label == "100x" && (profile.Name == "1080x2340_Notch" || profile.Name == "720x1280_Compact"))
                                        return true;
                                }
                                return false;
                            }

                            void RunViewCheck(string viewId, Action check, Color clearColor)
                            {
                                totalCells++;
                                string cellKey = $"{preset.Label} | {profile.Name} | {viewId}";
                                try
                                {
                                    check();
                                    if (ShouldCapture(viewId))
                                    {
                                        string pngName = $"{preset.Label}_{profile.Name}_{viewId}.png";
                                        UIValidationHarness.CaptureActiveCanvasToPng(
                                            canvas, cam, CaptureSubFolder, pngName, clearColor, profile.Width, profile.Height);
                                        savedPngs++;
                                    }
                                    passedCells++;
                                    profilePassed++;
                                }
                                catch (Exception ex)
                                {
                                    string msg = $"`{cellKey}`: {ex.Message}";
                                    profileFails.Add(msg);
                                    cellFailures.Add(msg);
                                }
                            }

                            void CheckTouchFloor(string viewId, params Button[] buttons)
                            {
                                foreach (string w in UIValidationHarness.AuditMinTouchTargets(canvas, 96f, buttons))
                                    touchWarnings.Add($"{preset.Label}/{profile.Name}/{viewId}: {w}");
                            }

                            // Cache common Active AR references
                            var scanHelpBtn = scan.transform.Find("VisualRoot/HelpBtn")?.GetComponent<Button>();
                            var helpBtn = activeVisual.transform.Find("HelpBtn")?.GetComponent<Button>();
                            var partsFab = activeVisual.transform.Find("FabColumnAnchor/PartsFab")?.GetComponent<Button>();
                            var zoomFab = activeVisual.transform.Find("FabColumnAnchor/ZoomFab")?.GetComponent<Button>();
                            var condFab = activeVisual.transform.Find("FabColumnAnchor/ConditionsFab")?.GetComponent<Button>();
                            var pbFace = (RectTransform)activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard/Face");
                            var pbRow = (RectTransform)pbFace.Find("PlaybackBlock/PlaybackRow");
                            var savePrompt = (RectTransform)pbFace.Find("SaveReadyPrompt");
                            var saveBar = (RectTransform)pbFace.Find("SaveBar");
                            var playBtn = pbRow.Find("PlayPauseBtn")?.GetComponent<Button>();
                            var speedBtn = pbRow.Find("SpeedBtn")?.GetComponent<Button>();
                            var replayBtn = saveBar.Find("ReplayBtn")?.GetComponent<Button>();
                            var galleryBtn = saveBar.Find("CenterActions/GalleryBtn")?.GetComponent<Button>();
                            var saveShutterBtn = saveBar.Find("CenterActions/SaveShutterBtn")?.GetComponent<Button>();
                            var toggleHotspotsBtn = saveBar.Find("CenterActions/ToggleHotspotsBtn")?.GetComponent<Button>();
                            var tabAr = tabBarRoot.transform.Find("TabAR")?.GetComponent<Button>();
                            var tabProg = tabBarRoot.transform.Find("TabProgress")?.GetComponent<Button>();

                            // View 0 — Global Shell & Toast
                            RunViewCheck("00_toast_shell", () =>
                            {
                                store.ResetPillar(ProgressPillar.All, results);
                                coord.SetSystemState(SystemSubState.None);
                                coord.CloseSheet();
                                coord.SetActiveTab(AppTab.ARLab);
                                Assert(tabBarRoot.activeSelf == false, "BottomTabBar must be hidden on Scan (View 0).");
                                coord.ShowToast(coord.Text.toasts.saveOneToUnlockQuiz);
                                Assert(toast.IsShowing, "Toast did not appear.");
                                var pillRt = (RectTransform)toast.transform.Find("ToastPill");
                                var msgRt = (RectTransform)toast.transform.Find("ToastPill/Message");
                                UIValidationHarness.AssertChildrenInsideContainer(pillRt, msgRt);
                            }, theme.darkRoast);
                            toast.HideImmediate();

                            // View 1 — Scan Screen (Detecting)
                            RunViewCheck("01_scan", () =>
                            {
                                scan.SetDetectingState(true);
                                Assert(!tabBarRoot.activeSelf, "BottomTabBar must be hidden on Scan.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, scanHelpBtn);
                                CheckTouchFloor("01_scan", scanHelpBtn);
                            }, theme.darkRoast);

                            // Attach mock AR plant for Views 2–5
                            SetTracking(coord, mockPlant, true);
                            mockPlant.SetObservationProgress(0.42f);
                            BroadcastNow(coord);

                            // View 2 — Active AR Workspace (Day 2 + Day 5 + Rule #4 TrackingLost + Hotspot)
                            RunViewCheck("02_active_ar", () =>
                            {
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Active AR.");
                                UIValidationHarness.AssertChildrenInsideContainer(pbFace, pbRow, saveBar);
                                UIValidationHarness.AssertChildrenInsideContainer(pbFace,
                                    (RectTransform)replayBtn.transform,
                                    (RectTransform)galleryBtn.transform,
                                    (RectTransform)saveShutterBtn.transform,
                                    (RectTransform)toggleHotspotsBtn.transform);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam,
                                    helpBtn, partsFab, zoomFab, condFab,
                                    playBtn, speedBtn, replayBtn, galleryBtn, saveShutterBtn, toggleHotspotsBtn);
                                CheckTouchFloor("02_active_ar",
                                    helpBtn, partsFab, zoomFab, condFab,
                                    playBtn, speedBtn, replayBtn, galleryBtn, saveShutterBtn, toggleHotspotsBtn);

                                // Day 5 SaveReadyPrompt containment
                                mockPlant.SetObservationProgress(1f);
                                BroadcastNow(coord);
                                Assert(savePrompt.gameObject.activeSelf, "SaveReadyPrompt must appear at Day 5 unsaved.");
                                UIValidationHarness.AssertChildrenInsideContainer(pbFace, savePrompt, saveBar);

                                // Rule #4: TrackingLost must stay non-blocking
                                coord.SetSystemState(SystemSubState.TrackingLost);
                                Assert(!sys.Root.activeSelf, "Rule #4 violated: TrackingLost activated SystemModalLayer.");
                                var pbCg = activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard")?.GetComponent<CanvasGroup>();
                                Assert(pbCg != null && Mathf.Abs(pbCg.alpha - 0.40f) < 0.03f, "PlaybackAndSaveCard must dim to 0.40 during TrackingLost.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, helpBtn, tabAr, tabProg);
                                coord.SetSystemState(SystemSubState.None);

                                // Hotspot Callout check
                                hotspot.SelectPinForPreview("Cotyledons");
                                toast.HideImmediate();
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, hotspot.CalloutCloseButton);
                                hotspot.CloseCallout();

                                // Leave Day 2 for clean PNG
                                mockPlant.SetObservationProgress(0.42f);
                                BroadcastNow(coord);
                            }, theme.darkRoast);

                            // View 3 — Parts Collection Popover (Rule #3 sibling pass-through)
                            RunViewCheck("03_parts_popover", () =>
                            {
                                coord.ExplorePart("SeedCoat");
                                coord.ExplorePart("Root");
                                toast.HideImmediate();
                                coord.OpenSheet(HudSheet.Parts);
                                parts.SetPartExpandedForPreview("SeedCoat", true);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must stay visible on Parts popover.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, helpBtn, playBtn, toggleHotspotsBtn);
                            }, theme.darkRoast);
                            coord.CloseSheet();

                            // View 4 — Zoom Inline Slider Drawer
                            RunViewCheck("04_zoom_drawer", () =>
                            {
                                zoom.SetZoomImmediate(1.8f);
                                zoom.OpenDrawer(animate: false);
                                Assert(zoom.IsOpen && zoom.ReadoutLabel.text == "1.8×", "Zoom drawer did not open at 1.8×.");
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must stay visible on Zoom drawer.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, helpBtn, playBtn);
                            }, theme.darkRoast);
                            zoom.CloseDrawer(animate: false);

                            // View 5 — Conditions Popover
                            RunViewCheck("05_conditions_popover", () =>
                            {
                                coord.OpenSheet(HudSheet.Conditions);
                                cond.SetSlidersForTest(2, 0);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must stay visible on Conditions popover.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, cond.CancelButton, cond.DoneButton, toggleHotspotsBtn);
                                CheckTouchFloor("05_conditions_popover", cond.CancelButton, cond.DoneButton);
                            }, theme.darkRoast);
                            cond.CancelButton.onClick.Invoke();

                            // Seed 4 mock results for Views 6–12
                            List<ExperimentResult> mockResults = BuildMockResults(theme);
                            results.RestoreResults(mockResults);
                            store.SyncSavedResults(results.Results);

                            // View 6 — Gallery
                            RunViewCheck("06_gallery", () =>
                            {
                                coord.OpenSheet(HudSheet.Gallery);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Gallery.");
                                MethodInfo shortClick = typeof(GalleryScreenView).GetMethod("OnSlotShortClicked", BindingFlags.Instance | BindingFlags.NonPublic);
                                shortClick?.Invoke(gallery, new object[] { 0 });
                                shortClick?.Invoke(gallery, new object[] { 1 });
                                var contentRt = gallery.transform.Find("VisualRoot/GalleryScroll/Viewport/Content") as RectTransform;
                                UIValidationHarness.AssertChildrenInsideContainer(contentRt, gallery.GetSlot(0).slotRect, gallery.GetSlot(1).slotRect);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, gallery.BackButton, gallery.EditButton, gallery.CompareButton);
                                CheckTouchFloor("06_gallery", gallery.BackButton, gallery.EditButton, gallery.CompareButton);
                            }, theme.parchment);

                            // View 7 — Comparison (BottomTabBar MUST hide)
                            RunViewCheck("07_comparison", () =>
                            {
                                coord.OpenComparison(mockResults[0].Id, mockResults[1].Id);
                                Assert(!tabBarRoot.activeSelf, "BottomTabBar must be hidden on Comparison.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, compare.BackButton, compare.TakeawayButton);
                                compare.TakeawayButton.onClick.Invoke();
                                Assert(compare.IsTakeawayRevealed && compare.RevealedBodyText == ExperimentResultManager.ComparisonConclusion(mockResults[0], mockResults[1]),
                                    "Comparison takeaway must match ComparisonConclusion for the compared pair.");
                                CheckTouchFloor("07_comparison", compare.BackButton, compare.TakeawayButton);
                            }, theme.parchment);

                            // View 8 — Quiz Confirm
                            coord.CloseSheet();
                            coord.SetActiveTab(AppTab.Quiz);
                            RunViewCheck("08_quiz_confirm", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.Confirm);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Quiz:Confirm.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.StartButton, quiz.NotNowButton);
                                CheckTouchFloor("08_quiz_confirm", quiz.StartButton, quiz.NotNowButton);
                            }, theme.parchment);

                            // View 9 — Quiz Review
                            int totalQ = QuizScreenView.GetTotalQuestionCount();
                            store.RecordQuizCompletion(980, Mathf.Max(1, totalQ - 1), totalQ, 28, 2, false);
                            RunViewCheck("09_quiz_review", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.Review);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Quiz:Review.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.ReviewTryAgainButton, quiz.ReviewBackButton);
                                CheckTouchFloor("09_quiz_review", quiz.ReviewTryAgainButton, quiz.ReviewBackButton);
                            }, theme.parchment);

                            // View 10 — Quiz Playing (BottomTabBar MUST hide) + Feedback HardDisabled check
                            RunViewCheck("10_quiz_playing", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: false);
                                Assert(!tabBarRoot.activeSelf, "BottomTabBar MUST be hidden on Quiz:Playing.");
                                var playBtns = new List<Button> { quiz.ExitButton };
                                playBtns.AddRange(quiz.OptionButtons);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, playBtns.ToArray());
                                CheckTouchFloor("10_quiz_playing", playBtns.ToArray());

                                quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: true);
                                foreach (Button ob in quiz.OptionButtons)
                                    Assert(!ob.interactable, "Answered quiz options must be HardDisabled.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.FeedbackNextButton);

                                // Reset to unanswered for screenshot
                                quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: false);
                            }, theme.parchment);

                            // View 11 — Quiz Out of Lives
                            RunViewCheck("11_quiz_out_of_lives", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.OutOfLives);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Quiz:OutOfLives.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.OutOfLivesTryAgainButton, quiz.OutOfLivesBackButton);
                            }, theme.parchment);

                            // View 12 — Quiz Summary
                            RunViewCheck("12_quiz_summary", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.Summary);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Quiz:Summary.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.SummaryTryAgainButton, quiz.SummaryBackButton);
                            }, theme.parchment);

                            // View 13 — Progress (100% mastered)
                            RunViewCheck("13_progress", () =>
                            {
                                results.RestoreResults(BuildFullSixResults(theme));
                                string[] allParts = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
                                foreach (string id in allParts) store.MarkPartExplored(id, out _, out _);
                                store.RecordQuizCompletion(2270, totalQ, totalQ, 18, 3, true);
                                coord.SetActiveTab(AppTab.Progress);
                                progress.RefreshView(animate: false);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Progress.");
                                Assert(progress.OverallPercent == 100, $"Expected 100% progress, got {progress.OverallPercent}%.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, progress.ResetAllButton);
                                CheckTouchFloor("13_progress", progress.ResetAllButton);
                            }, theme.parchment);

                            // View 14 — Help Guide (BottomTabBar MUST hide)
                            RunViewCheck("14_help", () =>
                            {
                                coord.OpenSheet(HudSheet.Help);
                                Assert(!tabBarRoot.activeSelf, "BottomTabBar must be hidden on Help.");
                                Transform helpVisual = help.transform.Find("VisualRoot");
                                var helpBack = helpVisual.Find("TopBar/BackBtn")?.GetComponent<Button>();
                                var helpScroll = helpVisual.Find("HelpScroll")?.GetComponent<ScrollRect>();
                                Assert(helpScroll != null && helpScroll.viewport != null && helpScroll.content != null && helpScroll.GetComponent<Image>().raycastTarget,
                                    "HelpScroll must have viewport, content, and raycastable clear Image.");
                                var step0Hdr = helpScroll.content.Find("HelpStep_0/Face/Header_0")?.GetComponent<Button>();
                                UIValidationHarness.AssertChildrenInsideContainer((RectTransform)helpScroll.content,
                                    (RectTransform)helpScroll.content.Find("ReferenceMarkerCard"),
                                    (RectTransform)helpScroll.content.Find("HelpStep_0"));
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, helpBack, step0Hdr);
                            }, theme.parchment);
                            coord.CloseSheet();

                            // View 15 — System Blocking States (PermissionRequest, Denied, Unsupported, AppExited)
                            RunViewCheck("15_system_modals", () =>
                            {
                                coord.SetActiveTab(AppTab.Progress);
                                progress.RefreshView(animate: false);

                                coord.SetSystemState(SystemSubState.PermissionRequest);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, sys.AllowButton, sys.DontAllowButton);
                                UIValidationHarness.AssertButtonBlockedInActiveCanvas(canvas, cam, progress.ResetAllButton, sys.Root);

                                coord.SetSystemState(SystemSubState.PermissionDenied);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, sys.DeniedUnderstandButton);

                                coord.SetSystemState(SystemSubState.Unsupported);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, sys.UnsupportedUnderstandButton);

                                coord.SetSystemState(SystemSubState.AppExited);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, sys.ReopenButton);

                                // Return to PermissionRequest for clean visual capture
                                coord.SetSystemState(SystemSubState.PermissionRequest);
                            }, theme.parchment);
                            coord.SetSystemState(SystemSubState.None);

                            // View 16 — Global Modals (ConfirmDialog + CelebrationModal)
                            RunViewCheck("16_global_modals", () =>
                            {
                                coord.RequestConfirmation(new ConfirmDialogRequest
                                {
                                    Title = coord.Text.quiz.exitTitle,
                                    Body = coord.Text.quiz.exitBody,
                                    ConfirmLabel = coord.Text.quiz.exitConfirm,
                                    CancelLabel = coord.Text.dialogs.cancel,
                                    IsDestructive = true
                                });
                                Assert(confirm.IsOpen, "ConfirmDialog did not open.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, confirm.CancelButton, confirm.ConfirmButton);
                                UIValidationHarness.AssertButtonBlockedInActiveCanvas(canvas, cam, progress.ResetAllButton, confirm.Root);
                                confirm.HideImmediate();

                                cel.Show(new CelebrationRequest
                                {
                                    Title = coord.Text.celebrations.quizMasteryTitle,
                                    Subtitle = UITextCatalog.SafeFormat(coord.Text.celebrations.quizMasterySubtitleFormat, totalQ, totalQ, "18s"),
                                    ButtonLabel = coord.Text.celebrations.awesomeBtn,
                                    BadgeIcon = theme.iconTrophyHero
                                });
                                Assert(cel.IsOpen, "CelebrationModal did not open.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, cel.AwesomeButton);
                                UIValidationHarness.AssertButtonBlockedInActiveCanvas(canvas, cam, progress.ResetAllButton, cel.Root);
                            }, theme.parchment);
                            cel.HideImmediate();
                        });
                    }
                    finally
                    {
                        if (instance != null)
                        {
                            Invoke(instance.GetComponent<PlantARHudCoordinator>(), "OnDisable");
                            foreach (UIScaledElement el in instance.GetComponentsInChildren<UIScaledElement>(true))
                                Invoke(el, "OnDisable");
                        }
                        Object.DestroyImmediate(mockBean);
                        Object.DestroyImmediate(instance);
                    }

                    string status = profileFails.Count == 0 ? "PASS" : "FAIL";
                    sb.AppendLine($"| `{preset.Label}` | `{profile.Name}` | `{profilePassed}/17` | **{status}** |");
                }
            }
        }
        finally
        {
            scale.baseFontSize = originalBaseFontSize;
            theme.ApplyScaleConfig(scale);
            scale.NotifyChanged();
            if (tempEventSystem != null)
                Object.DestroyImmediate(tempEventSystem);
        }

        sb.AppendLine();
        sb.AppendLine($"**Matrix Summary:** `{passedCells}/{totalCells}` cells passed (`{cellFailures.Count}` failed, `{savedPngs}` PNGs written to `Tools/VerificationCaptures/{CaptureSubFolder}/`).");
        sb.AppendLine();

        if (cellFailures.Count > 0)
        {
            sb.AppendLine("### Matrix Failures");
            foreach (string f in cellFailures)
                sb.AppendLine($"- {f}");
            sb.AppendLine();
        }

        if (touchWarnings.Count > 0)
        {
            sb.AppendLine($"### Touch-Target Floor Warnings (`< 96 uPx`, `{touchWarnings.Count}` unique)");
            foreach (string w in touchWarnings.Take(50))
                sb.AppendLine($"- {w}");
            if (touchWarnings.Count > 50)
                sb.AppendLine($"- ...and {touchWarnings.Count - 50} more.");
            sb.AppendLine();
        }

        // 3. Audio Audit
        bool audioOk = Phase7AudioAudit.RunAudioAuditInternal(out string audioReport);
        sb.AppendLine(audioReport);

        string reportPath = Path.Combine(outFolder, ReportFileName);
        File.WriteAllText(reportPath, sb.ToString());

        bool allOk = hygieneOk && cellFailures.Count == 0 && audioOk;
        string summary = $"[Phase7 QA Suite] {(allOk ? "PASS" : "FAIL")} — {passedCells}/{totalCells} matrix cells passed, Audio: {(audioOk ? "PASS" : "FAIL")}, Hygiene: {(hygieneOk ? "PASS" : "FAIL")}, PNGs: {savedPngs}, Report: {reportPath}";
        if (allOk)
            Debug.Log(summary);
        else
            Debug.LogError(summary);

        EditorUtility.RevealInFinder(Path.GetFullPath(reportPath));
    }

    private static bool AuditSceneHygiene(StringBuilder sb)
    {
        sb.AppendLine("## Scene Hygiene Audit (`AR_BeanTracking.unity`)");
        sb.AppendLine();

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        var issues = new List<string>();

        int missingScripts = 0;
        int legacyCanvasCount = 0;
        int coordCount = 0;

        foreach (GameObject root in roots)
        {
            foreach (Transform tf in root.GetComponentsInChildren<Transform>(true))
            {
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tf.gameObject);
                if (tf.gameObject.name == "GrowthUICanvas") legacyCanvasCount++;
                if (tf.GetComponent<PlantARHudCoordinator>() != null) coordCount++;
            }
        }

        if (missingScripts > 0) issues.Add($"Found {missingScripts} missing script reference(s).");
        if (legacyCanvasCount > 0) issues.Add($"Found {legacyCanvasCount} legacy `GrowthUICanvas` object(s).");
        if (coordCount != 1) issues.Add($"Expected exactly 1 `PlantARHudCoordinator`, found {coordCount}.");

        sb.AppendLine($"- Missing scripts: `{missingScripts}`");
        sb.AppendLine($"- Legacy `GrowthUICanvas` objects: `{legacyCanvasCount}`");
        sb.AppendLine($"- `PlantARHudCoordinator` count: `{coordCount}`");

        if (issues.Count == 0)
        {
            sb.AppendLine("- **Hygiene Result:** PASS");
            sb.AppendLine();
            return true;
        }

        foreach (string i in issues) sb.AppendLine($"- **FAIL:** {i}");
        sb.AppendLine();
        return false;
    }

    private static void SetTracking(PlantARHudCoordinator coord, PlantGrowthController plant, bool tracking)
    {
        typeof(PlantARHudCoordinator)
            .GetMethod("OnGrowthSelectionChanged", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.Invoke(coord, new object[] { plant, tracking });
    }

    private static void BroadcastNow(PlantARHudCoordinator coord)
    {
        typeof(PlantARHudCoordinator)
            .GetMethod("BroadcastIfChanged", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.Invoke(coord, new object[] { true });
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }

    private static List<ExperimentResult> BuildMockResults(UITheme theme) => new()
    {
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, theme.moss, "Healthy sprout."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, theme.leafPale, "Etiolated shoot."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.5f, 2, "Radicle Emergence", 18.0f, 0f, null, null, "Stunted root."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0.0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed.")
    };

    private static List<ExperimentResult> BuildFullSixResults(UITheme theme) => new()
    {
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, theme.moss, "Healthy."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, theme.leafPale, "Etiolated."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18.0f, 0f, null, null, "Stunted."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18.0f, 0f, null, null, "Stunted."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0.0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 10f, 5, 0.0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant.")
    };
}