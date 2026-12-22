using System;

namespace PlantGrowth.UI
{
    public enum HudSheet
    {
        None,
        Conditions,
        Compare,
        Quiz,
        Help,
        Gallery,
        Parts,
        Progress,
        System
    }

    public enum AppTab
    {
        ARLab,
        Quiz,
        Progress
    }

    public enum QuizStage
    {
        Confirm,
        Review,
        Playing,
        OutOfLives,
        Summary
    }

    public enum SystemSubState
    {
        None,
        TrackingLost,
        PermissionRequest,
        PermissionDenied,
        Unsupported,
        AppExited
    }

    public enum PlaybackStatus
    {
        Ready,
        Playing,
        Paused,
        Completed
    }

    public readonly struct PlantARHudSnapshot : IEquatable<PlantARHudSnapshot>
    {
        public bool HasPlant { get; }
        public bool IsTracking { get; }
        public PlantGrowthController ActivePlant { get; }
        public int StageIndex { get; }
        public string StageTitle { get; }
        public string StageDescription { get; }
        public int SimulatedDay { get; }
        public float ObservationProgress { get; }
        public float GrowthProgress { get; }
        public int ElapsedSeconds { get; }
        public int DurationSeconds { get; }
        public PlaybackStatus Playback { get; }
        public float PlaybackSpeed { get; }
        public WaterCondition Water { get; }
        public LightCondition Light { get; }
        public int SavedResultCount { get; }
        public bool CurrentComboSaved { get; }
        public bool CanSaveCurrentResult { get; }
        public HudSheet ActiveSheet { get; }
        public AppTab ActiveTab { get; }
        public float ZoomScale { get; }
        public bool HotspotsVisible { get; }
        public int ExploredPartCount { get; }
        public SystemSubState SystemState { get; }
        public bool CanSeekTimeline { get; }

        /// <summary>True while the plant is turned away from its initial angle or the zoom differs from the default.</summary>
        public bool ViewChanged { get; }

        public bool HasGrowthToRestart =>
            ObservationProgress > 0.005f || Playback == PlaybackStatus.Paused || Playback == PlaybackStatus.Completed;
        public bool CanRestart => HasPlant && Playback != PlaybackStatus.Playing && (HasGrowthToRestart || ViewChanged);
        public bool CanOpenParts => HasPlant && Playback != PlaybackStatus.Playing;
        public bool CanOpenConditions => HasPlant && Playback != PlaybackStatus.Playing;
        public bool CanOpenGallery => SavedResultCount > 0 && Playback != PlaybackStatus.Playing;

        /// <summary>Matches UI_DESIGN_SPEC View 0: hidden on Scan, Compare, Help, or system-blocking states (Quiz: Playing hides via tab view).</summary>
        public bool ShowBottomTabBar =>
            (HasPlant || ActiveTab != AppTab.ARLab || ActiveSheet == HudSheet.Gallery) &&
            ActiveSheet != HudSheet.Compare &&
            ActiveSheet != HudSheet.Help &&
            SystemState != SystemSubState.PermissionRequest &&
            SystemState != SystemSubState.PermissionDenied &&
            SystemState != SystemSubState.Unsupported &&
            SystemState != SystemSubState.AppExited;

        /// <summary>TrackingLost uses an in-canvas non-blocking warning banner, never a full-screen blocking scrim.</summary>
        public bool ShowBlockingSystemScrim =>
            SystemState == SystemSubState.PermissionRequest ||
            SystemState == SystemSubState.PermissionDenied ||
            SystemState == SystemSubState.Unsupported ||
            SystemState == SystemSubState.AppExited;

        /// <summary>
        /// True on full-screen opaque screens that do not need the live AR camera feed
        /// (Gallery, Comparison, Quiz, Progress, Help, and System AppExited).
        /// Drives the full-bleed canvas backdrop behind SafeArea so the camera feed never peeks through top/bottom bars.
        /// </summary>
        public bool ShowOpaqueBackdrop =>
            SystemState == SystemSubState.AppExited ||
            (!ShowBlockingSystemScrim && (
                ActiveSheet == HudSheet.Help ||
                (ActiveTab == AppTab.ARLab && (ActiveSheet == HudSheet.Gallery || ActiveSheet == HudSheet.Compare)) ||
                (ActiveTab == AppTab.Quiz && ActiveSheet == HudSheet.None) ||
                (ActiveTab == AppTab.Progress && ActiveSheet == HudSheet.None)));

        public PlantARHudSnapshot(
            bool hasPlant,
            bool isTracking,
            PlantGrowthController activePlant,
            int stageIndex,
            string stageTitle,
            string stageDescription,
            int simulatedDay,
            float observationProgress,
            float growthProgress,
            int elapsedSeconds,
            int durationSeconds,
            PlaybackStatus playback,
            float playbackSpeed,
            WaterCondition water,
            LightCondition light,
            int savedResultCount,
            bool currentComboSaved,
            bool canSaveCurrentResult,
            HudSheet activeSheet)
            : this(
                hasPlant,
                isTracking,
                activePlant,
                stageIndex,
                stageTitle,
                stageDescription,
                simulatedDay,
                observationProgress,
                growthProgress,
                elapsedSeconds,
                durationSeconds,
                playback,
                playbackSpeed,
                water,
                light,
                savedResultCount,
                currentComboSaved,
                canSaveCurrentResult,
                activeSheet,
                AppTab.ARLab,
                1.5f,
                true,
                0,
                SystemSubState.None)
        {
        }

        public PlantARHudSnapshot(
            bool hasPlant,
            bool isTracking,
            PlantGrowthController activePlant,
            int stageIndex,
            string stageTitle,
            string stageDescription,
            int simulatedDay,
            float observationProgress,
            float growthProgress,
            int elapsedSeconds,
            int durationSeconds,
            PlaybackStatus playback,
            float playbackSpeed,
            WaterCondition water,
            LightCondition light,
            int savedResultCount,
            bool currentComboSaved,
            bool canSaveCurrentResult,
            HudSheet activeSheet,
            AppTab activeTab,
            float zoomScale,
            bool hotspotsVisible,
            int exploredPartCount,
            SystemSubState systemState,
            bool canSeekTimeline = false,
            bool viewChanged = false)
        {
            HasPlant = hasPlant;
            IsTracking = isTracking;
            ActivePlant = activePlant;
            StageIndex = stageIndex;
            StageTitle = stageTitle;
            StageDescription = stageDescription;
            SimulatedDay = simulatedDay;
            ObservationProgress = observationProgress;
            GrowthProgress = growthProgress;
            ElapsedSeconds = elapsedSeconds;
            DurationSeconds = durationSeconds;
            Playback = playback;
            PlaybackSpeed = playbackSpeed;
            Water = water;
            Light = light;
            SavedResultCount = savedResultCount;
            CurrentComboSaved = currentComboSaved;
            CanSaveCurrentResult = canSaveCurrentResult;
            ActiveSheet = activeSheet;
            ActiveTab = activeTab;
            ZoomScale = zoomScale;
            HotspotsVisible = hotspotsVisible;
            ExploredPartCount = exploredPartCount;
            SystemState = systemState;
            CanSeekTimeline = canSeekTimeline;
            ViewChanged = viewChanged;
        }

        public bool Equals(PlantARHudSnapshot other) =>
            HasPlant == other.HasPlant &&
            IsTracking == other.IsTracking &&
            ReferenceEquals(ActivePlant, other.ActivePlant) &&
            StageIndex == other.StageIndex &&
            StageTitle == other.StageTitle &&
            StageDescription == other.StageDescription &&
            SimulatedDay == other.SimulatedDay &&
            ObservationProgress.Equals(other.ObservationProgress) &&
            GrowthProgress.Equals(other.GrowthProgress) &&
            ElapsedSeconds == other.ElapsedSeconds &&
            DurationSeconds == other.DurationSeconds &&
            Playback == other.Playback &&
            PlaybackSpeed.Equals(other.PlaybackSpeed) &&
            Water == other.Water &&
            Light == other.Light &&
            SavedResultCount == other.SavedResultCount &&
            CurrentComboSaved == other.CurrentComboSaved &&
            CanSaveCurrentResult == other.CanSaveCurrentResult &&
            ActiveSheet == other.ActiveSheet &&
            ActiveTab == other.ActiveTab &&
            ZoomScale.Equals(other.ZoomScale) &&
            HotspotsVisible == other.HotspotsVisible &&
            ExploredPartCount == other.ExploredPartCount &&
            SystemState == other.SystemState &&
            CanSeekTimeline == other.CanSeekTimeline &&
            ViewChanged == other.ViewChanged;

        public override bool Equals(object obj) => obj is PlantARHudSnapshot other && Equals(other);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(HasPlant);
            hash.Add(IsTracking);
            hash.Add(ActivePlant);
            hash.Add(StageIndex);
            hash.Add(SimulatedDay);
            hash.Add(ObservationProgress);
            hash.Add(GrowthProgress);
            hash.Add(ElapsedSeconds);
            hash.Add(DurationSeconds);
            hash.Add(Playback);
            hash.Add(PlaybackSpeed);
            hash.Add(Water);
            hash.Add(Light);
            hash.Add(SavedResultCount);
            hash.Add(CurrentComboSaved);
            hash.Add(CanSaveCurrentResult);
            hash.Add(ActiveSheet);
            hash.Add(ActiveTab);
            hash.Add(ZoomScale);
            hash.Add(HotspotsVisible);
            hash.Add(ExploredPartCount);
            hash.Add(SystemState);
            hash.Add(CanSeekTimeline);
            hash.Add(ViewChanged);
            return hash.ToHashCode();
        }
    }
}
