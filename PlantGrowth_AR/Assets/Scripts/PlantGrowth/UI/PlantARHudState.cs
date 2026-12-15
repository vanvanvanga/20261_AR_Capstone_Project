using System;

namespace PlantGrowth.UI
{
    public enum HudSheet
    {
        None,
        Conditions,
        Compare,
        Quiz,
        Help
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
            ActiveSheet == other.ActiveSheet;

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
            return hash.ToHashCode();
        }
    }
}
