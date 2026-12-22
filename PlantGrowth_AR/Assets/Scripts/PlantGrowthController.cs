using System;
using PlantGrowth;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlantGrowthController : MonoBehaviour
{
    private const float MinExcessFactor = 0.01f;
    private const float MaxExcessFactor = 0.99f;
    private const float DefaultExcessRate = 0.5f;
    private const float DefaultExcessLimit = 0.6f;
    private const float MinHypocotylMultiplier = 0.25f;
    private const float MaxHypocotylMultiplier = 2f;
    private const float DarkHypocotylDefault = 1.3f;
    private const float DarkOpeningDefault = 0.4f;

    [SerializeField] private GrowthTimeline timeline = null;
    [SerializeField, Min(0.01f)] private float durationSeconds = GrowthTimeline.Duration;
    [SerializeField, Range(MinExcessFactor, MaxExcessFactor)] private float excessWaterGrowthRate = DefaultExcessRate;
    [SerializeField, Range(MinExcessFactor, MaxExcessFactor)] private float excessWaterGrowthLimit = DefaultExcessLimit;

    [Header("No Light")]
    [SerializeField, Range(MinHypocotylMultiplier, MaxHypocotylMultiplier)] private float noLightHypocotylLengthMultiplier = DarkHypocotylDefault;
    [SerializeField, Range(0f, 1f)] private float noLightCotyledonOpeningMultiplier = DarkOpeningDefault;
    [SerializeField, ColorUsage(false)] private Color noLightCotyledonColor = new Color32(244, 232, 171, 255);

    [Header("Adequate Light")]
    [SerializeField, Range(MinHypocotylMultiplier, MaxHypocotylMultiplier)] private float adequateLightHypocotylLengthMultiplier = 1f;
    [SerializeField, Range(0f, 1f)] private float adequateLightCotyledonOpeningMultiplier = 1f;
    [SerializeField, ColorUsage(false)] private Color adequateLightCotyledonColor = new Color32(133, 166, 75, 255);

    private bool initialized;
    private bool trackingAvailable;
    // Nhan marker xong thi dung o Day 0 de chon dieu kien, cho nguoi dung bam Play.
    private bool playRequested = false;

    public float DurationSeconds => float.IsFinite(durationSeconds) ? Mathf.Max(0.01f, durationSeconds) : GrowthTimeline.Duration;
    public float PlaybackSpeed { get; private set; } = 1f;
    public float CurrentProgress { get; private set; }
    public WaterCondition Condition { get; private set; } = WaterCondition.AdequateWater;
    public LightCondition Light { get; private set; } = LightCondition.AdequateLight;
    public float CurrentObservationTime { get; private set; }
    public float ObservationDurationSeconds => GrowthTimeline.Duration;
    public float ObservationProgress => Mathf.Clamp01(CurrentObservationTime / ObservationDurationSeconds);
    public bool HasCompletedObservation => CurrentObservationTime >= ObservationDurationSeconds;

    public float HypocotylLengthMultiplier => Light == LightCondition.NoLight
        ? ClampMultiplier(noLightHypocotylLengthMultiplier, DarkHypocotylDefault, MinHypocotylMultiplier, MaxHypocotylMultiplier)
        : ClampMultiplier(adequateLightHypocotylLengthMultiplier, 1f, MinHypocotylMultiplier, MaxHypocotylMultiplier);

    public float CotyledonOpeningMultiplier => Light == LightCondition.NoLight
        ? ClampMultiplier(noLightCotyledonOpeningMultiplier, DarkOpeningDefault, 0f, 1f)
        : ClampMultiplier(adequateLightCotyledonOpeningMultiplier, 1f, 0f, 1f);

    public Color CotyledonColor => Light == LightCondition.NoLight ? noLightCotyledonColor : adequateLightCotyledonColor;

    public float GrowthLimit => Condition switch
    {
        WaterCondition.NoWater => 0f,
        WaterCondition.ExcessWater => ClampExcessFactor(excessWaterGrowthLimit, DefaultExcessLimit),
        _ => 1f
    };

    private float GrowthRate => Condition switch
    {
        WaterCondition.NoWater => 0f,
        WaterCondition.ExcessWater => ClampExcessFactor(excessWaterGrowthRate, DefaultExcessRate),
        _ => 1f
    };

    public int CurrentStage => (CurrentProgress * GrowthTimeline.Duration) switch
    {
        < 5f => 1,
        < 10f => 2,
        < 20f => 3,
        _ => 4
    };

    public string CurrentStageName => CurrentStage switch
    {
        1 => "Seed",
        2 => "Radicle",
        3 => "Root Development",
        _ => "Sprout"
    };

    public bool IsPlaying => initialized && isActiveAndEnabled && trackingAvailable && playRequested && !HasCompletedObservation;
    public event Action<WaterCondition, LightCondition> ObservationCompletedManually;

    private void Start()
    {
        if (timeline == null)
            timeline = GetComponentInChildren<GrowthTimeline>(true);

        if (timeline == null)
        {
            Debug.LogError("PlantGrowthController needs a GrowthTimeline on its animated model.", this);
            enabled = false;
            return;
        }

        timeline.Pause();
        initialized = true;
        ApplyProgress();
    }

    private void Update()
    {
        if (!IsPlaying)
            return;

        SampleObservationTime(CurrentObservationTime + Time.deltaTime * PlaybackSpeed);
        if (HasCompletedObservation)
            ObservationCompletedManually?.Invoke(Condition, Light);
    }

    public void Play() => playRequested = true;

    public void Pause() => playRequested = false;

    public void ResetGrowth()
    {
        Pause();
        SampleObservationTime(0f);
    }

    public void Replay()
    {
        SampleObservationTime(0f);
        Play();
    }

    public void SetProgress(float progress)
    {
        if (float.IsNaN(progress))
            throw new ArgumentOutOfRangeException(nameof(progress));

        float modelProgress = Mathf.Clamp(progress, 0f, GrowthAtObservation(ObservationDurationSeconds));
        if (GrowthRate > 0f)
            CurrentObservationTime = (float)Math.Min(ObservationDurationSeconds, (double)DurationSeconds * modelProgress / GrowthRate);

        SetModelProgress(modelProgress);
    }

    public void SetObservationProgress(float normalized)
    {
        if (float.IsNaN(normalized))
            throw new ArgumentOutOfRangeException(nameof(normalized));

        SampleObservationTime(Mathf.Clamp01(normalized) * ObservationDurationSeconds);
    }

    public void SetWaterCondition(WaterCondition condition)
    {
        if (condition != WaterCondition.NoWater && condition != WaterCondition.AdequateWater && condition != WaterCondition.ExcessWater)
            throw new ArgumentOutOfRangeException(nameof(condition));

        if (Condition == condition)
            return;

        Condition = condition;
        ResetGrowth();
    }

    public void SetLightCondition(LightCondition condition)
    {
        if (condition != LightCondition.NoLight && condition != LightCondition.AdequateLight)
            throw new ArgumentOutOfRangeException(nameof(condition));

        if (Light == condition)
            return;

        Light = condition;
        ResetGrowth();
    }

    public void SetTrackingAvailable(bool available) => trackingAvailable = available;

    public void SetPlaybackSpeed(float speed)
    {
        if (speed != 0.5f && speed != 1f && speed != 2f)
            throw new ArgumentOutOfRangeException(nameof(speed));

        PlaybackSpeed = speed;
    }

    private void SampleObservationTime(float seconds)
    {
        CurrentObservationTime = Mathf.Clamp(seconds, 0f, ObservationDurationSeconds);
        SetModelProgress(GrowthAtObservation(CurrentObservationTime));
    }

    private void SetModelProgress(float progress)
    {
        if (CurrentProgress == progress)
            return;

        CurrentProgress = progress;
        if (initialized)
            ApplyProgress();
    }

    private float GrowthAtObservation(float seconds) => Mathf.Min(GrowthLimit, seconds / DurationSeconds * GrowthRate);

    private static float ClampExcessFactor(float factor, float defaultValue) =>
        float.IsFinite(factor) ? Mathf.Clamp(factor, MinExcessFactor, MaxExcessFactor) : defaultValue;

    private static float ClampMultiplier(float value, float defaultValue, float min, float max) =>
        float.IsFinite(value) ? Mathf.Clamp(value, min, max) : defaultValue;

    private void ApplyProgress() => timeline.Sample(CurrentProgress * GrowthTimeline.Duration,
        HypocotylLengthMultiplier, CotyledonOpeningMultiplier, CotyledonColor);
}
