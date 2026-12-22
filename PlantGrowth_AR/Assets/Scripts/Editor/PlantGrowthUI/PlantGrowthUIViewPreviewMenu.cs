using System;
using System.Collections.Generic;
using System.Reflection;
using PlantGrowth;
using PlantGrowth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Edit-Mode screen preview switcher (PlantGrowth -> UI -> Preview View -> ...).
/// Always run "00 - Reset Startup (ScanOverlay)" before saving AR_BeanTracking.unity.
/// </summary>
public static class PlantGrowthUIViewPreviewMenu
{
    private const string MenuRoot = "PlantGrowth/UI/Preview View/";

    [MenuItem(MenuRoot + "00 - Reset Startup (ScanOverlay)", priority = 0)]
    public static void PreviewStartup() => RunPreview(canvas => ResetCanvasToStartup(canvas));

    [MenuItem(MenuRoot + "01 - Scan (Detecting)", priority = 10)]
    public static void PreviewScanDetecting() => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        canvas.GetComponentInChildren<ScanOverlayView>(true)?.SetDetectingState(true);
    });

    [MenuItem(MenuRoot + "06 - Gallery (Filled)", priority = 20)]
    public static void PreviewGallery() => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        SeedSampleResults(coord, count: 3);
        ResetCanvasToStartup(canvas);
        coord.OpenSheet(HudSheet.Gallery);
    });

    [MenuItem(MenuRoot + "07 - Comparison", priority = 21)]
    public static void PreviewComparison() => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        SeedSampleResults(coord, count: 2);
        ResetCanvasToStartup(canvas);
        var res = coord.ResultsManager.Results;
        coord.OpenComparison(res[0].Id, res[1].Id);
    });

    [MenuItem(MenuRoot + "08 - Quiz Confirm", priority = 30)]
    public static void PreviewQuizConfirm() => PreviewQuizStage(QuizStage.Confirm);

    [MenuItem(MenuRoot + "09 - Quiz Review", priority = 31)]
    public static void PreviewQuizReview() => PreviewQuizStage(QuizStage.Review);

    [MenuItem(MenuRoot + "10 - Quiz Playing", priority = 32)]
    public static void PreviewQuizPlaying() => PreviewQuizStage(QuizStage.Playing, answerCorrectly: false);

    [MenuItem(MenuRoot + "10b - Quiz Feedback (Correct)", priority = 33)]
    public static void PreviewQuizFeedback() => PreviewQuizStage(QuizStage.Playing, answerCorrectly: true);

    [MenuItem(MenuRoot + "11 - Quiz Out of Lives", priority = 34)]
    public static void PreviewQuizOutOfLives() => PreviewQuizStage(QuizStage.OutOfLives);

    [MenuItem(MenuRoot + "12 - Quiz Summary", priority = 35)]
    public static void PreviewQuizSummary() => PreviewQuizStage(QuizStage.Summary);

    [MenuItem(MenuRoot + "13 - Progress (0%)", priority = 40)]
    public static void PreviewProgress0() => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        coord.Progress?.ResetPillar(ProgressPillar.All, coord.ResultsManager);
        ResetCanvasToStartup(canvas);
        coord.SetActiveTab(AppTab.Progress);
        canvas.GetComponentInChildren<ProgressScreenView>(true)?.RefreshView(animate: false);
    });

    [MenuItem(MenuRoot + "13b - Progress (100%)", priority = 41)]
    public static void PreviewProgress100() => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        SeedSampleResults(coord, count: 6);
        string[] parts = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
        foreach (string id in parts) coord.Progress?.MarkPartExplored(id, out _, out _);
        int totalQ = QuizScreenView.GetTotalQuestionCount();
        coord.Progress?.RecordQuizCompletion(2270, totalQ, totalQ, 18, 3, true);
        ResetCanvasToStartup(canvas);
        coord.SetActiveTab(AppTab.Progress);
        canvas.GetComponentInChildren<ProgressScreenView>(true)?.RefreshView(animate: false);
    });

    [MenuItem(MenuRoot + "14 - Help Guide", priority = 50)]
    public static void PreviewHelp() => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        canvas.GetComponent<PlantARHudCoordinator>().OpenSheet(HudSheet.Help);
    });

    [MenuItem(MenuRoot + "15a - System Permission Request", priority = 60)]
    public static void PreviewPermRequest() => PreviewSystem(SystemSubState.PermissionRequest);

    [MenuItem(MenuRoot + "15b - System Permission Denied", priority = 61)]
    public static void PreviewPermDenied() => PreviewSystem(SystemSubState.PermissionDenied);

    [MenuItem(MenuRoot + "15c - System AR Unsupported", priority = 62)]
    public static void PreviewUnsupported() => PreviewSystem(SystemSubState.Unsupported);

    [MenuItem(MenuRoot + "15d - System App Exited", priority = 63)]
    public static void PreviewAppExited() => PreviewSystem(SystemSubState.AppExited);

    [MenuItem(MenuRoot + "16a - Confirm Dialog", priority = 70)]
    public static void PreviewConfirmDialog() => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        canvas.GetComponentInChildren<ConfirmDialogView>(true)?.Show(new ConfirmDialogRequest
        {
            Title = coord.Text.quiz.exitTitle,
            Body = coord.Text.quiz.exitBody,
            ConfirmLabel = coord.Text.quiz.exitConfirm,
            CancelLabel = coord.Text.dialogs.cancel,
            IsDestructive = true
        });
    });

    [MenuItem(MenuRoot + "16b - Celebration Modal", priority = 71)]
    public static void PreviewCelebrationModal() => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        canvas.GetComponentInChildren<CelebrationModalView>(true)?.Show(new CelebrationRequest
        {
            Title = coord.Text.celebrations.quizMasteryTitle,
            Subtitle = UITextCatalog.SafeFormat(
                coord.Text.celebrations.quizMasterySubtitleFormat,
                QuizScreenView.GetTotalQuestionCount(),
                QuizScreenView.GetTotalQuestionCount(),
                "18s"),
            ButtonLabel = coord.Text.celebrations.awesomeBtn,
            BadgeIcon = coord.Theme != null ? coord.Theme.iconTrophyHero : null
        });
    });

    public static void ResetCanvasToStartup(GameObject canvasObj)
    {
        if (canvasObj == null) return;
        var coord = canvasObj.GetComponent<PlantARHudCoordinator>();
        if (coord == null) return;

        // Ensure all view listeners are wired cleanly in Edit Mode without entering Play Mode
        Invoke(coord, "Awake");
        Invoke(coord, "OnEnable");
        foreach (MonoBehaviour mb in canvasObj.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null || mb == coord) continue;
            string ns = mb.GetType().Namespace ?? string.Empty;
            if (ns == "PlantGrowth.UI" && mb.GetType().Name.EndsWith("View"))
                Invoke(mb, "OnEnable");
        }

        canvasObj.GetComponentInChildren<ConfirmDialogView>(true)?.HideImmediate();
        canvasObj.GetComponentInChildren<CelebrationModalView>(true)?.HideImmediate();
        canvasObj.GetComponentInChildren<ToastOverlayView>(true)?.HideImmediate();
        canvasObj.GetComponentInChildren<ScanOverlayView>(true)?.SetDetectingState(false);

        coord.SetSystemState(SystemSubState.None);
        coord.CloseSheet();
        coord.SetActiveTab(AppTab.ARLab);

        var scanRoot = canvasObj.transform.Find("SafeArea/Screen_ScanOverlay/VisualRoot")?.gameObject
                    ?? canvasObj.transform.Find("SafeArea/Screen_ScanOverlay")?.gameObject;
        if (scanRoot != null) scanRoot.SetActive(true);
    }

    private static void PreviewQuizStage(QuizStage stage, bool answerCorrectly = false) => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        SeedSampleResults(coord, count: 1);
        ResetCanvasToStartup(canvas);
        coord.SetActiveTab(AppTab.Quiz);
        canvas.GetComponentInChildren<QuizScreenView>(true)?.EnterStageForVerification(stage, answerCorrectly);
    });

    private static void PreviewSystem(SystemSubState state) => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        coord.SetSystemState(state);
        canvas.GetComponentInChildren<SystemModalLayerView>(true)?.ShowStateForPreview(state);
    });

    private static void SeedSampleResults(PlantARHudCoordinator coord, int count)
    {
        if (coord?.ResultsManager == null) return;
        UITheme theme = coord.Theme;
        Color32 moss = theme != null ? theme.moss : new Color32(74, 124, 56, 255);
        Color32 pale = theme != null ? theme.leafPale : new Color32(244, 232, 171, 255);
        var all = new List<ExperimentResult>
        {
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, moss, "Thriving sprout."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, pale, "Etiolated shoot."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed.")
        };
        coord.ResultsManager.RestoreResults(all.GetRange(0, Mathf.Clamp(count, 0, all.Count)));
    }

    private static void RunPreview(Action<GameObject> action)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Preview View] Switch to Edit Mode before using the preview switcher.");
            return;
        }

        PlantARHudCoordinator coord = Object.FindAnyObjectByType<PlantARHudCoordinator>(FindObjectsInactive.Include);
        if (coord == null)
        {
            Debug.LogError("[Preview View] No PlantARHudCanvas found in the open scene. Open AR_BeanTracking.unity first.");
            return;
        }

        action(coord.gameObject);
        Canvas.ForceUpdateCanvases();
        EditorSceneManager.MarkSceneDirty(coord.gameObject.scene);
        SceneView.RepaintAll();
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }
}