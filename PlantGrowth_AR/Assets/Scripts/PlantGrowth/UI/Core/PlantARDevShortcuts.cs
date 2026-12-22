using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR || DEBUG
using UnityEngine.InputSystem;
#endif

namespace PlantGrowth.UI
{
    /// <summary>
    /// Play-Mode developer keyboard shortcuts (F1–F11) for jumping straight to slow-to-reach
    /// popups, celebrations, confirmation dialogs, and system states. Compiled out of Release builds.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlantARDevShortcuts : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private QuizScreenView quizView;
        [SerializeField] private ProgressScreenView progressView;

        public void Wire(PlantARHudCoordinator hudCoordinator, QuizScreenView quiz, ProgressScreenView progress)
        {
            coordinator = hudCoordinator;
            quizView = quiz;
            progressView = progress;
        }

#if UNITY_EDITOR || DEBUG
        private static readonly SystemSubState[] BlockingCycle =
        {
            SystemSubState.PermissionRequest,
            SystemSubState.PermissionDenied,
            SystemSubState.Unsupported,
            SystemSubState.AppExited,
            SystemSubState.None
        };

        private int systemCycleIndex;

        private void Awake()
        {
            if (coordinator == null)
                coordinator = GetComponent<PlantARHudCoordinator>() ?? FindAnyObjectByType<PlantARHudCoordinator>(FindObjectsInactive.Include);
            if (quizView == null)
                quizView = GetComponentInChildren<QuizScreenView>(true) ?? FindAnyObjectByType<QuizScreenView>(FindObjectsInactive.Include);
            if (progressView == null)
                progressView = GetComponentInChildren<ProgressScreenView>(true) ?? FindAnyObjectByType<ProgressScreenView>(FindObjectsInactive.Include);
        }

        private void Update()
        {
            if (!Application.isPlaying || coordinator == null || (!Application.isEditor && !Debug.isDebugBuild))
                return;

            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;

            bool shift = (kb.leftShiftKey != null && kb.leftShiftKey.isPressed) ||
                         (kb.rightShiftKey != null && kb.rightShiftKey.isPressed);

            if (kb.f1Key.wasPressedThisFrame)
                PrintHelp();
            else if (kb.f2Key.wasPressedThisFrame)
                quizView?.TriggerDebugPerfectQuizSummary();
            else if (kb.f3Key.wasPressedThisFrame)
                quizView?.TriggerDebugOutOfLives();
            else if (kb.f4Key.wasPressedThisFrame)
                quizView?.TriggerDebugExitConfirm();
            else if (kb.f5Key.wasPressedThisFrame)
                TriggerAllPartsCelebration();
            else if (kb.f6Key.wasPressedThisFrame)
                TriggerGalleryCompleteCelebration();
            else if (kb.f7Key.wasPressedThisFrame)
                CycleBlockingSystemState();
            else if (kb.f8Key.wasPressedThisFrame)
                ToggleTrackingLost();
            else if (kb.f9Key.wasPressedThisFrame)
                progressView?.TriggerDebugAllMilestonesAchieved();
            else if (kb.f10Key.wasPressedThisFrame)
            {
                if (shift) HardResetAllProgress();
                else OpenSampleConfirmDialog();
            }
            else if (kb.f11Key.wasPressedThisFrame)
                JumpActivePlantToDay5();
        }

        private void PrintHelp()
        {
            const string msg =
                "[Dev Shortcuts]\n" +
                "  F1: Help cheat-sheet\n" +
                "  F2: Quiz Perfect Summary -> 2.35s Mastery Celebration\n" +
                "  F3: Quiz Out-of-Lives sequence\n" +
                "  F4: Quiz Playing -> Exit Confirm Dialog\n" +
                "  F5: All 5 Parts Explored Celebration\n" +
                "  F6: Gallery Complete (6/6) Celebration\n" +
                "  F7: Cycle System Modals (PermReq -> Denied -> Unsupported -> AppExited -> None)\n" +
                "  F8: Toggle non-blocking TrackingLost banner\n" +
                "  F9: Progress 100% All Milestones Celebration\n" +
                "  F10: Open Sample ConfirmDialog  |  Shift+F10: Hard reset to 0%\n" +
                "  F11: Jump active AR plant to Day 5 (Save-ready)";
            Debug.Log(msg);
            coordinator.ShowToast("Dev hotkeys logged to Console (F1–F11)");
        }

        private void TriggerAllPartsCelebration()
        {
            if (coordinator.Progress != null)
            {
                string[] ids = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
                foreach (string id in ids)
                    coordinator.Progress.MarkPartExplored(id, out _, out _);
            }
            coordinator.TriggerCelebration(
                coordinator.Text.celebrations.allPartsTitle,
                coordinator.Text.celebrations.allPartsSubtitle,
                coordinator.Text.celebrations.awesomeBtn,
                coordinator.Theme != null ? coordinator.Theme.iconTrophyHero : null);
        }

        private void TriggerGalleryCompleteCelebration()
        {
            if (coordinator.ResultsManager != null)
            {
                UITheme theme = coordinator.Theme;
                Color32 moss = theme != null ? theme.moss : new Color32(74, 124, 56, 255);
                Color32 pale = theme != null ? theme.leafPale : new Color32(244, 232, 171, 255);
                coordinator.ResultsManager.RestoreResults(new List<ExperimentResult>
                {
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, moss, "Thriving sprout."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, pale, "Etiolated shoot."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed.")
                });
                coordinator.Progress?.SyncSavedResults(coordinator.ResultsManager.Results);
            }
            coordinator.TriggerGalleryCompleteCelebration();
        }

        private void CycleBlockingSystemState()
        {
            SystemSubState next = BlockingCycle[systemCycleIndex];
            systemCycleIndex = (systemCycleIndex + 1) % BlockingCycle.Length;
            coordinator.SetSystemState(next);
            Debug.Log($"[Dev Shortcuts] SystemState -> {next}");
        }

        private void ToggleTrackingLost()
        {
            SystemSubState next = coordinator.SystemState == SystemSubState.TrackingLost
                ? SystemSubState.None
                : SystemSubState.TrackingLost;
            coordinator.SetSystemState(next);
            coordinator.ShowToast($"TrackingLost: {(next == SystemSubState.TrackingLost ? "ON (non-blocking)" : "OFF")}");
        }

        private void OpenSampleConfirmDialog()
        {
            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            coordinator.RequestConfirmation(new ConfirmDialogRequest
            {
                Title = UITextCatalog.SafeFormat(d.resetPillarTitleFormat, d.resetAllLabel),
                Body = d.resetBody,
                ConfirmLabel = d.resetConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () => coordinator.ResetProgressPillar(ProgressPillar.All)
            });
        }

        private void HardResetAllProgress()
        {
            coordinator.ResetProgressPillar(ProgressPillar.All);
            coordinator.SetSystemState(SystemSubState.None);
            coordinator.ShowToast("[DEV] All progress reset to 0%");
        }

        private void JumpActivePlantToDay5()
        {
            PlantGrowthController plant = coordinator.CurrentSnapshot.ActivePlant;
            if (plant == null)
            {
                coordinator.ShowToast("[DEV] No active AR plant tracking yet");
                return;
            }
            plant.Pause();
            plant.SetObservationProgress(1f);
            coordinator.ShowToast("[DEV] Jumped plant to Day 5 (Save ready)");
        }
#endif
    }
}