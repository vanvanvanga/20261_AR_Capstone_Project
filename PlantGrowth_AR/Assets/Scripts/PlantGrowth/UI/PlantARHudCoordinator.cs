using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>Single source of truth coordinating simulation state, experiment results, and modal sheets for the AR HUD.</summary>
    [DisallowMultipleComponent]
    public sealed class PlantARHudCoordinator : MonoBehaviour
    {
        private static readonly string[] StageTitles =
        {
            "Seed Hydration",
            "Radicle Emergence",
            "Root Development",
            "Sprout Formation"
        };

        private static readonly string[] StageDescriptions =
        {
            "The seed absorbs water and begins to swell.",
            "The embryonic root emerges from the seed coat.",
            "The primary root elongates and lateral roots begin to develop.",
            "The hypocotyl elongates and the cotyledons begin to open."
        };

        [SerializeField] private UITheme theme;
        [SerializeField] private BeanImageTracker tracker;
        [SerializeField] private ExperimentResultManager resultsManager;

        private PlantGrowthController activePlant;
        private bool isTracking;
        private float preferredSpeed = 1f;
        private HudSheet activeSheet = HudSheet.None;
        private PlantARHudSnapshot currentSnapshot;
        private bool hasBroadcast;

        public UITheme Theme => theme;
        public BeanImageTracker Tracker => tracker;
        public ExperimentResultManager ResultsManager => resultsManager;
        public PlantARHudSnapshot CurrentSnapshot => currentSnapshot;

        public event Action<PlantARHudSnapshot> StateChanged;

        private bool CanControl => activePlant != null && isTracking;

        private void Awake()
        {
            if (tracker == null)
                tracker = FindAnyObjectByType<BeanImageTracker>(FindObjectsInactive.Include);
            if (resultsManager == null)
                resultsManager = GetComponent<ExperimentResultManager>() ?? FindAnyObjectByType<ExperimentResultManager>(FindObjectsInactive.Include);
        }

        private void OnEnable()
        {
            if (tracker != null)
            {
                tracker.GrowthSelectionChanged += OnGrowthSelectionChanged;
                OnGrowthSelectionChanged(tracker.SelectedGrowth, tracker.SelectedGrowthIsTracking);
            }
            if (resultsManager != null)
                resultsManager.ResultsChanged += OnResultsChanged;

            BroadcastIfChanged(force: true);
        }

        private void OnDisable()
        {
            if (tracker != null)
                tracker.GrowthSelectionChanged -= OnGrowthSelectionChanged;
            if (resultsManager != null)
                resultsManager.ResultsChanged -= OnResultsChanged;
            activePlant = null;
            isTracking = false;
        }

        private void Update() => BroadcastIfChanged();

        public void Wire(UITheme uiTheme, BeanImageTracker imageTracker, ExperimentResultManager manager)
        {
            theme = uiTheme;
            tracker = imageTracker;
            resultsManager = manager;
        }

        public void TogglePlayPauseOrReplay()
        {
            if (!CanControl)
                return;

            if (activePlant.HasCompletedObservation)
                activePlant.Replay();
            else if (activePlant.IsPlaying)
                activePlant.Pause();
            else
                activePlant.Play();

            BroadcastIfChanged();
        }

        public void ResetExperiment()
        {
            if (!CanControl)
                return;

            activePlant.ResetGrowth();
            BroadcastIfChanged();
        }

        public void ReplayExperiment()
        {
            if (!CanControl)
                return;

            activePlant.Replay();
            BroadcastIfChanged();
        }

        public void SetSpeed(float speed)
        {
            if (!Mathf.Approximately(speed, 0.5f) && !Mathf.Approximately(speed, 1f) && !Mathf.Approximately(speed, 2f))
                return;

            preferredSpeed = speed;
            if (activePlant != null)
                activePlant.SetPlaybackSpeed(speed);

            BroadcastIfChanged();
        }

        public void CycleSpeed()
        {
            float next = preferredSpeed < 0.75f ? 1f : preferredSpeed < 1.5f ? 2f : 0.5f;
            SetSpeed(next);
        }

        public void BeginScrub()
        {
            if (!CanControl)
                return;

            activePlant.Pause();
            BroadcastIfChanged();
        }

        public void ScrubTo(float normalized)
        {
            if (!CanControl)
                return;

            activePlant.Pause();
            activePlant.SetObservationProgress(Mathf.Clamp01(normalized));
            BroadcastIfChanged();
        }

        public void SetWaterCondition(WaterCondition condition)
        {
            if (!CanControl)
                return;

            activePlant.SetWaterCondition(condition);
            BroadcastIfChanged();
        }

        public void SetLightCondition(LightCondition condition)
        {
            if (!CanControl)
                return;

            activePlant.SetLightCondition(condition);
            BroadcastIfChanged();
        }

        public bool TrySaveCurrentResult(out ExperimentResult saved)
        {
            saved = null;
            if (!CanControl || resultsManager == null)
                return false;

            bool ok = resultsManager.TrySave(activePlant, out saved);
            BroadcastIfChanged();
            return ok;
        }

        public void OpenSheet(HudSheet sheet)
        {
            if ((sheet == HudSheet.Compare || sheet == HudSheet.Quiz) && activePlant != null)
                activePlant.Pause();

            activeSheet = sheet;
            BroadcastIfChanged();
        }

        public void CloseSheet()
        {
            if (activeSheet == HudSheet.None)
                return;

            activeSheet = HudSheet.None;
            BroadcastIfChanged();
        }

        public void ToggleSheet(HudSheet sheet)
        {
            if (activeSheet == sheet)
                CloseSheet();
            else
                OpenSheet(sheet);
        }

        private void OnGrowthSelectionChanged(PlantGrowthController controller, bool tracking)
        {
            if (controller != null && controller != activePlant)
                controller.SetPlaybackSpeed(preferredSpeed);

            activePlant = controller;
            isTracking = tracking && activePlant != null;
            if (activePlant == null && activeSheet == HudSheet.Conditions)
                activeSheet = HudSheet.None;

            BroadcastIfChanged();
        }

        private void OnResultsChanged() => BroadcastIfChanged();

        private void BroadcastIfChanged(bool force = false)
        {
            PlantARHudSnapshot next = BuildSnapshot();
            if (!force && hasBroadcast && next.Equals(currentSnapshot))
                return;

            currentSnapshot = next;
            hasBroadcast = true;
            StateChanged?.Invoke(next);
        }

        private PlantARHudSnapshot BuildSnapshot()
        {
            bool hasPlant = activePlant != null;
            int savedCount = resultsManager != null ? resultsManager.Results.Count : 0;

            if (!hasPlant)
            {
                return new PlantARHudSnapshot(
                    hasPlant: false,
                    isTracking: false,
                    activePlant: null,
                    stageIndex: 1,
                    stageTitle: StageTitles[0],
                    stageDescription: StageDescriptions[0],
                    simulatedDay: 0,
                    observationProgress: 0f,
                    growthProgress: 0f,
                    elapsedSeconds: 0,
                    durationSeconds: Mathf.CeilToInt(GrowthTimeline.Duration),
                    PlaybackStatus.Ready,
                    preferredSpeed,
                    WaterCondition.AdequateWater,
                    LightCondition.AdequateLight,
                    savedCount,
                    currentComboSaved: false,
                    canSaveCurrentResult: false,
                    activeSheet);
            }

            float obsProgress = activePlant.ObservationProgress;
            int stage = activePlant.Condition == WaterCondition.NoWater
                ? 0
                : Mathf.Clamp(activePlant.CurrentStage, 1, StageTitles.Length);
            string title = stage == 0 ? "Seed at Rest" : StageTitles[stage - 1];
            string desc = stage == 0
                ? "The seed remains unchanged during observation."
                : StageDescriptions[stage - 1];

            int day = Mathf.Clamp(Mathf.FloorToInt(obsProgress * 5f + 0.00001f), 0, 5);
            int duration = Mathf.CeilToInt(activePlant.ObservationDurationSeconds);
            int elapsed = activePlant.HasCompletedObservation
                ? duration
                : Mathf.FloorToInt(activePlant.CurrentObservationTime + 0.0001f);

            PlaybackStatus playback = activePlant.HasCompletedObservation
                ? PlaybackStatus.Completed
                : activePlant.IsPlaying
                    ? PlaybackStatus.Playing
                    : activePlant.CurrentObservationTime <= 0.0001f
                        ? PlaybackStatus.Ready
                        : PlaybackStatus.Paused;

            bool comboSaved = IsComboSaved(activePlant.Condition, activePlant.Light);
            bool canSave = isTracking && activePlant.HasCompletedObservation && activeSheet != HudSheet.Compare;

            return new PlantARHudSnapshot(
                hasPlant: true,
                isTracking,
                activePlant,
                stage,
                title,
                desc,
                day,
                obsProgress,
                activePlant.CurrentProgress,
                elapsed,
                duration,
                playback,
                preferredSpeed,
                activePlant.Condition,
                activePlant.Light,
                savedCount,
                comboSaved,
                canSave,
                activeSheet);
        }

        private bool IsComboSaved(WaterCondition water, LightCondition light)
        {
            if (resultsManager == null)
                return false;

            IReadOnlyList<ExperimentResult> results = resultsManager.Results;
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].Water == water && results[i].Light == light)
                    return true;
            }
            return false;
        }
    }
}
