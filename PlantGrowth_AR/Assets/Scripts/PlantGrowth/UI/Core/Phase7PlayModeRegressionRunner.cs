#if UNITY_EDITOR || DEBUG
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PlantGrowth.UI
{
    /// <summary>
    /// End-to-end live Play Mode regression suite (R1–R9).
    /// Backs up and restores plantgrowth_progress.json in finally so user save data stays intact.
    /// Completely compiled out of Release builds.
    /// </summary>
    public sealed class Phase7PlayModeRegressionRunner : MonoBehaviour
    {
        public const string EditorPrefAutoRunKey = "PlantGrowth_RunPhase7Regressions";
        private const string ProgressFileName = "plantgrowth_progress.json";
        private const string ReportPath = "Tools/VerificationCaptures/Phase7/PHASE7_PLAYMODE_REPORT.md";

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoLaunchIfRequested()
        {
            if (!EditorPrefs.GetBool(EditorPrefAutoRunKey, false))
                return;

            EditorPrefs.DeleteKey(EditorPrefAutoRunKey);
            Launch();
        }
#endif

        public static void Launch()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
                return;
            if (FindAnyObjectByType<Phase7PlayModeRegressionRunner>() != null)
                return;
            var go = new GameObject("__Phase7RegressionRunner");
            DontDestroyOnLoad(go);
            go.AddComponent<Phase7PlayModeRegressionRunner>();
        }

        private IEnumerator Start()
        {
            // Give scene Awake/Start 2 frames to settle.
            yield return null;
            yield return null;

            string savePath = Path.Combine(Application.persistentDataPath, ProgressFileName);
            bool hadSaveBackup = File.Exists(savePath);
            string backupContent = hadSaveBackup ? File.ReadAllText(savePath) : null;

            var sb = new StringBuilder();
            var failures = new List<string>();
            int passed = 0;

            sb.AppendLine("# PlantGrowth AR — Phase 7 Play Mode Regression Report");
            sb.AppendLine();
            sb.AppendLine($"- **Executed:** `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`");
            sb.AppendLine();
            sb.AppendLine("| ID | Regression | Status | Details |");
            sb.AppendLine("| --- | --- | :---: | --- |");

            GameObject mockBean = null;
            PlantARHudCoordinator coord = FindAnyObjectByType<PlantARHudCoordinator>(FindObjectsInactive.Include);

            try
            {
                if (coord == null)
                    throw new InvalidOperationException("No PlantARHudCoordinator found in active Play Mode scene.");

                ExperimentResultManager results = coord.ResultsManager;
                PlayerProgressStore store = coord.Progress;
                var scan = coord.GetComponentInChildren<ScanOverlayView>(true);
                var active = coord.GetComponentInChildren<ActiveARHudView>(true);
                var hotspot = coord.GetComponentInChildren<HotspotLayerView>(true);
                var cond = coord.GetComponentInChildren<ConditionsSheetView>(true);
                var gallery = coord.GetComponentInChildren<GalleryScreenView>(true);
                var compare = coord.GetComponentInChildren<ComparisonScreenView>(true);
                var quiz = coord.GetComponentInChildren<QuizScreenView>(true);
                var progress = coord.GetComponentInChildren<ProgressScreenView>(true);
                var tabBar = coord.GetComponentInChildren<BottomTabBarView>(true);
                var sys = coord.GetComponentInChildren<SystemModalLayerView>(true);
                var confirm = coord.GetComponentInChildren<ConfirmDialogView>(true);
                var cel = coord.GetComponentInChildren<CelebrationModalView>(true);
                var toast = coord.GetComponentInChildren<ToastOverlayView>(true);

                GameObject tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject;
                GameObject scanVisual = scan.transform.Find("VisualRoot")?.gameObject;
                GameObject activeVisual = active.transform.Find("VisualRoot")?.gameObject;

                // Helper to record each regression cleanly
                void Record(string id, string title, bool ok, string detail)
                {
                    sb.AppendLine($"| `{id}` | {title} | **{(ok ? "PASS" : "FAIL")}** | {detail} |");
                    if (ok) passed++;
                    else failures.Add($"`{id}` ({title}): {detail}");
                }

                // R1 — Clean Startup State
                try
                {
                    bool legacyExists = GameObject.Find("GrowthUICanvas") != null;
                    bool ok = !legacyExists &&
                              scanVisual != null && scanVisual.activeSelf &&
                              (activeVisual == null || !activeVisual.activeSelf) &&
                              (tabBarRoot == null || !tabBarRoot.activeSelf) &&
                              !sys.Root.activeSelf && !confirm.Root.activeSelf && !cel.Root.activeSelf;
                    Record("R1", "Startup hygiene (ScanOverlay only, 0 modals, 0 legacy)", ok, ok ? "Clean startup confirmed." : "Unexpected active layer or GrowthUICanvas found.");
                }
                catch (Exception ex) { Record("R1", "Startup hygiene", false, ex.Message); }

                // Reset state cleanly for R2–R9
                store.ResetPillar(ProgressPillar.All, results);
                yield return null;

                // R2 — Rule #2 SoftLocked Toast Feedback
                try
                {
                    var quizTabBtn = tabBarRoot.transform.Find("TabQuiz")?.GetComponent<UIButtonVisual>();
                    quizTabBtn.Button.onClick.Invoke();
                    bool okQuizToast = toast.IsShowing && toast.CurrentMessage == coord.Text.toasts.saveOneToUnlockQuiz;
                    toast.HideImmediate();
                    Record("R2", "Rule #2 SoftLocked Quiz tap emits toast", okQuizToast, okQuizToast ? toast.CurrentMessage : $"Got '{toast.CurrentMessage}'");
                }
                catch (Exception ex) { Record("R2", "Rule #2 SoftLocked toast", false, ex.Message); }

                // Spawn temporary BeanAnchor for R3–R5
                PlantGrowthController mockPlant = null;
#if UNITY_EDITOR
                GameObject beanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BeanAnchor.prefab");
                if (beanPrefab != null)
                {
                    mockBean = Instantiate(beanPrefab);
                    mockPlant = mockBean.GetComponent<PlantGrowthController>();
                    mockPlant.SetTrackingAvailable(true);
                    mockPlant.SetObservationProgress(0.42f);
                    InvokeTracking(coord, mockPlant, true);
                }
#endif
                yield return null;

                // R3 — Playback, Speed Cycle, Playing SoftLocks & Conditions Draft Cancel/Done
                if (mockPlant != null)
                {
                    IEnumerator RunR3()
                    {
                        var partsFabVis = activeVisual.transform.Find("FabColumnAnchor/PartsFab")?.GetComponent<UIButtonVisual>();
                        var condFabVis = activeVisual.transform.Find("FabColumnAnchor/ConditionsFab")?.GetComponent<UIButtonVisual>();

                        coord.SetSpeed(1f);
                        coord.CycleSpeed();
                        bool speedOk = Mathf.Approximately(coord.CurrentSnapshot.PlaybackSpeed, 2f);

                        coord.TogglePlayPauseOrReplay(); // Playing
                        yield return null;
                        bool lockedWhilePlaying = partsFabVis.CurrentState == UIButtonVisual.InteractionState.SoftLocked &&
                                                  condFabVis.CurrentState == UIButtonVisual.InteractionState.SoftLocked;

                        coord.TogglePlayPauseOrReplay(); // Pause
                        yield return null;

                        float preProgress = mockPlant.ObservationProgress;
                        coord.OpenSheet(HudSheet.Conditions);
                        cond.SetSlidersForTest(2, 0);
                        bool draftIsolated = mockPlant.Condition == WaterCondition.AdequateWater &&
                                             mockPlant.Light == LightCondition.AdequateLight &&
                                             Mathf.Abs(mockPlant.ObservationProgress - preProgress) < 0.01f;
                        cond.CancelButton.onClick.Invoke();

                        coord.OpenSheet(HudSheet.Conditions);
                        cond.SetSlidersForTest(2, 0);
                        cond.DoneButton.onClick.Invoke();
                        bool doneCommitted = mockPlant.Condition == WaterCondition.ExcessWater &&
                                             mockPlant.Light == LightCondition.NoLight &&
                                             mockPlant.ObservationProgress < 0.02f;

                        // Restore Adequate for R4
                        coord.SetWaterCondition(WaterCondition.AdequateWater);
                        coord.SetLightCondition(LightCondition.AdequateLight);

                        bool ok = speedOk && lockedWhilePlaying && draftIsolated && doneCommitted;
                        Record("R3", "Playback speed, FAB SoftLock, Conditions Cancel/Done", ok,
                            $"speed={speedOk}, locked={lockedWhilePlaying}, draft={draftIsolated}, done={doneCommitted}");
                    }
                    yield return RunSafe("R3", "Playback & Conditions", RunR3(), Record);
                }
                else
                {
                    Record("R3", "Playback & Conditions", false, "Could not load Assets/Prefabs/BeanAnchor.prefab.");
                }

                // R4 — Day 5 Save Shutter & Live Snap-to-Gallery Choreography
                if (mockPlant != null)
                {
                    IEnumerator RunR4()
                    {
                        mockPlant.SetObservationProgress(1f);
                        yield return null;
                        var saveBtn = activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard/Face/SaveBar/CenterActions/SaveShutterBtn")?.GetComponent<Button>();
                        saveBtn.onClick.Invoke();

                        float waitElapsed = 0f;
                        while (active.IsSnapInFlight && waitElapsed < 3.5f)
                        {
                            waitElapsed += Time.unscaledDeltaTime;
                            yield return null;
                        }
                        yield return null;

                        bool ok = !active.IsSnapInFlight && results.Results.Count == 1;
                        Record("R4", "Day 5 Snap-to-Gallery fly-in saves result", ok,
                            $"inFlight={active.IsSnapInFlight}, saved={results.Results.Count}, waited={waitElapsed:0.00}s");
                    }
                    yield return RunSafe("R4", "Day 5 Snap-to-Gallery fly-in saves result", RunR4(), Record);
                }

                // R5 — 5/5 Hotspots Delayed Celebration Until Callout Closes
                IEnumerator RunR5()
                {
                    coord.ExplorePart("SeedCoat");
                    coord.ExplorePart("Root");
                    coord.ExplorePart("LateralRoots");
                    coord.ExplorePart("Hypocotyl");
                    toast.HideImmediate();
                    hotspot.SelectPinForPreview("Cotyledons");
                    yield return null;
                    bool heldWhileOpen = !cel.IsOpen;
                    hotspot.CalloutCloseButton.onClick.Invoke();
                    yield return null;
                    bool firedOnClose = cel.IsOpen && cel.CurrentTitle == coord.Text.celebrations.allPartsTitle;
                    cel.HideImmediate();
                    bool ok = heldWhileOpen && firedOnClose;
                    Record("R5", "5/5 Hotspots delays celebration until callout close", ok, $"held={heldWhileOpen}, fired={firedOnClose}");
                }
                yield return RunSafe("R5", "Hotspot delayed celebration", RunR5(), Record);

                // R6 — Gallery Selection, Compare Takeaway & Long-Press Single Delete
                IEnumerator RunR6()
                {
                    UITheme t = coord.Theme;
                    results.RestoreResults(new List<ExperimentResult>
                    {
                        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, t.moss, "Healthy."),
                        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, t.leafPale, "Etiolated.")
                    });
                    store.SyncSavedResults(results.Results);
                    coord.OpenSheet(HudSheet.Gallery);
                    yield return null;
                    bool tabOnGallery = tabBarRoot.activeSelf;

                    coord.OpenComparison(results.Results[0].Id, results.Results[1].Id);
                    yield return null;
                    bool tabHiddenOnCompare = !tabBarRoot.activeSelf;
                    compare.TakeawayButton.onClick.Invoke();
                    bool fullNames = compare.RevealedBodyText.Contains("Adequate Water + Adequate Light") &&
                                     compare.RevealedBodyText.Contains("Adequate Water + No Light");

                    coord.OpenSheet(HudSheet.Gallery);
                    yield return null;
                    gallery.TriggerLongPressForTest(0);
                    bool deleteConfirmOpen = confirm.IsOpen;
                    confirm.CancelButton.onClick.Invoke();

                    bool ok = tabOnGallery && tabHiddenOnCompare && fullNames && deleteConfirmOpen;
                    Record("R6", "Gallery, Compare full labels & long-press confirm", ok,
                        $"tabGal={tabOnGallery}, tabCmpHidden={tabHiddenOnCompare}, fullNames={fullNames}, delDlg={deleteConfirmOpen}");
                }
                yield return RunSafe("R6", "Gallery & Compare", RunR6(), Record);

                // R7 — Quiz Exit Confirm, HardDisabled Feedback, 2.35s Cancellation & Live Mastery Celebration
                IEnumerator RunR7()
                {
                    quiz.TriggerDebugExitConfirm();
                    yield return null;
                    bool exitDlg = confirm.IsOpen && !tabBarRoot.activeSelf;
                    confirm.CancelButton.onClick.Invoke();
                    yield return null;

                    int correctIdx = quiz.CurrentQuestionCorrectIndex;
                    quiz.OptionButtons[correctIdx].onClick.Invoke();
                    yield return null;
                    bool feedbackOk = quiz.IsAnswered && !quiz.OptionButtons[0].interactable;

                    // Test 2.35s timer cancellation when leaving Summary early
                    quiz.TriggerDebugPerfectQuizSummary();
                    yield return new WaitForSecondsRealtime(0.40f);
                    coord.SetActiveTab(AppTab.ARLab);
                    yield return new WaitForSecondsRealtime(2.30f);
                    bool cancelledCleanly = !cel.IsOpen;

                    // Test live 2.35s mastery celebration when staying on Summary
                    quiz.TriggerDebugPerfectQuizSummary();
                    yield return new WaitForSecondsRealtime(2.70f);
                    bool firedAt235 = cel.IsOpen && cel.CurrentTitle == coord.Text.celebrations.quizMasteryTitle;
                    cel.HideImmediate();

                    bool ok = exitDlg && feedbackOk && cancelledCleanly && firedAt235;
                    Record("R7", "Quiz confirm, HardDisabled & 2.35s timer cancel/fire", ok,
                        $"exitDlg={exitDlg}, hardDisabled={feedbackOk}, cancelled={cancelledCleanly}, mastery235={firedAt235}");
                }
                yield return RunSafe("R7", "Quiz confirm, HardDisabled & 2.35s timer cancel/fire", RunR7(), Record);

                // R8 — Progress 100%, Disk Persistence & Reset All Confirm
                IEnumerator RunR8()
                {
                    progress.TriggerDebugAllMilestonesAchieved();
                    yield return null;
                    bool pct100 = progress.OverallPercent == 100;
                    cel.HideImmediate();
                    bool jsonExists = File.Exists(savePath) && new FileInfo(savePath).Length > 10;

                    progress.ResetAllButton.onClick.Invoke();
                    yield return null;
                    bool confirmOpen = confirm.IsOpen;
                    confirm.ConfirmButton.onClick.Invoke();
                    yield return null;
                    bool resetClean = progress.OverallPercent == 0 && results.Results.Count == 0 && store.ExploredPartCount == 0;

                    bool ok = pct100 && jsonExists && confirmOpen && resetClean;
                    Record("R8", "Progress 100%, JSON persistence & Reset All confirm", ok,
                        $"pct100={pct100}, json={jsonExists}, dlg={confirmOpen}, reset={resetClean}");
                }
                yield return RunSafe("R8", "Progress & persistence", RunR8(), Record);

                // R9 — Rule #4 TrackingLost Non-Blocking & Blocking System State Cycle
                IEnumerator RunR9()
                {
                    coord.SetSystemState(SystemSubState.TrackingLost);
                    yield return null;
                    bool lostNonBlocking = !sys.Root.activeSelf;

                    coord.SetSystemState(SystemSubState.PermissionRequest);
                    yield return null;
                    bool reqBlocks = sys.Root.activeSelf;

                    sys.DontAllowButton.onClick.Invoke();
                    yield return null;
                    bool deniedOk = coord.SystemState == SystemSubState.PermissionDenied && sys.Root.activeSelf;

                    coord.SetSystemState(SystemSubState.Unsupported);
                    yield return null;
                    sys.UnsupportedUnderstandButton.onClick.Invoke();
                    yield return null;
                    bool exitedOk = coord.SystemState == SystemSubState.AppExited && sys.Root.activeSelf;

                    sys.ReopenButton.onClick.Invoke();
                    yield return null;
                    bool reopenOk = coord.SystemState == SystemSubState.None && !sys.Root.activeSelf;

                    bool ok = lostNonBlocking && reqBlocks && deniedOk && exitedOk && reopenOk;
                    Record("R9", "Rule #4 TrackingLost & SystemModal cycle", ok,
                        $"lostNonBlk={lostNonBlocking}, req={reqBlocks}, denied={deniedOk}, exited={exitedOk}, reopen={reopenOk}");
                }
                yield return RunSafe("R9", "System modal cycle", RunR9(), Record);
            }
            finally
            {
                if (mockBean != null) Destroy(mockBean);
                if (coord != null)
                {
                    InvokeTracking(coord, null, false);
                    coord.SetSystemState(SystemSubState.None);
                    coord.CloseSheet();
                    coord.SetActiveTab(AppTab.ARLab);
                }

                // Restore original user save file
                if (hadSaveBackup)
                    File.WriteAllText(savePath, backupContent);
                else if (File.Exists(savePath))
                    File.Delete(savePath);

                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
                sb.AppendLine();
                sb.AppendLine($"**Summary:** `{passed}/9` regressions passed (`{failures.Count}` failed).");
                if (failures.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("### Failures");
                    foreach (string f in failures) sb.AppendLine($"- {f}");
                }
                File.WriteAllText(ReportPath, sb.ToString());

                if (failures.Count == 0)
                    Debug.Log($"[Phase7 PlayMode Regressions] PASS ({passed}/9) — Report: {ReportPath}");
                else
                    Debug.LogError($"[Phase7 PlayMode Regressions] FAIL ({passed}/9 passed, {failures.Count} failed) — Report: {ReportPath}");

                Destroy(gameObject);
            }
        }

        private static IEnumerator RunSafe(
            string id,
            string title,
            IEnumerator routine,
            Action<string, string, bool, string> record)
        {
            while (true)
            {
                bool hasNext = false;
                object current = null;
                Exception caught = null;
                try
                {
                    hasNext = routine.MoveNext();
                    if (hasNext)
                        current = routine.Current;
                }
                catch (Exception ex)
                {
                    caught = ex;
                }

                if (caught != null)
                {
                    record(id, title, false, caught.Message);
                    yield break;
                }
                if (!hasNext)
                    yield break;

                yield return current;
            }
        }

        private static void InvokeTracking(PlantARHudCoordinator coord, PlantGrowthController plant, bool tracking)
        {
            typeof(PlantARHudCoordinator)
                .GetMethod("OnGrowthSelectionChanged", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(coord, new object[] { plant, tracking });
        }
    }
}
#endif