using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth
{
    [DisallowMultipleComponent]
    public sealed class GrowthUIController : MonoBehaviour
    {
        [SerializeField] private BeanImageTracker tracker = null;
        [SerializeField] private GameObject scanPanel = null;
        [SerializeField] private GameObject growthPanel = null;
        [SerializeField] private GameObject controlsPanel = null;
        [SerializeField] private Text searchStatus = null;
        [SerializeField] private Text growthStatus = null;
        [SerializeField] private Text stageTitle = null;
        [SerializeField] private Text dayLabel = null;
        [SerializeField] private Text stageDescription = null;
        [SerializeField] private Slider timeSlider = null;
        [SerializeField] private Text elapsedLabel = null;
        [SerializeField] private Text durationLabel = null;
        [SerializeField] private Button playPauseButton = null;
        [SerializeField] private Text playPauseLabel = null;
        [SerializeField] private Button resetButton = null;
        [SerializeField] private Button replayButton = null;
        [SerializeField] private Button speedHalfButton = null;
        [SerializeField] private Button speedNormalButton = null;
        [SerializeField] private Button speedDoubleButton = null;
        [SerializeField] private Button noWaterButton = null;
        [SerializeField] private Button adequateWaterButton = null;
        [SerializeField] private Button excessWaterButton = null;
        [SerializeField] private Text waterConditionLabel = null;
        [SerializeField] private Text waterDescription = null;
        [SerializeField] private Text growthProgressLabel = null;
        [SerializeField] private Text waterResultLabel = null;
        [SerializeField] private Button noLightButton = null;
        [SerializeField] private Button adequateLightButton = null;
        [SerializeField] private Text lightDescription = null;

        private static readonly string[] StageTitles =
        {
            "Seed Hydration", "Radicle Emergence", "Root Development", "Sprout Formation"
        };

        private static readonly string[] StageDescriptions =
        {
            "The seed absorbs water and begins to swell.",
            "The embryonic root emerges from the seed coat.",
            "The primary root elongates and lateral roots begin to develop.",
            "The hypocotyl elongates and the cotyledons begin to open."
        };

        private static readonly Color32 SpeedNormalFill = new Color32(233, 241, 230, 255);
        private static readonly Color32 SpeedSelectedFill = new Color32(213, 236, 205, 255);
        private static readonly Color32 SpeedNormalInk = new Color32(38, 61, 44, 255);
        private static readonly Color32 SpeedSelectedInk = new Color32(34, 74, 47, 255);

        private PlantGrowthController subject;
        private bool hasTracking;
        private float preferredSpeed = 1f;
        private EventTrigger sliderTrigger;
        private EventTrigger.Entry pauseOnPointerDown;
        private Text halfSpeedLabel;
        private Text normalSpeedLabel;
        private Text doubleSpeedLabel;
        private Text noWaterLabel;
        private Text adequateWaterLabel;
        private Text excessWaterLabel;
        private Text noLightLabel;
        private Text adequateLightLabel;
        private int shownStage = -1;
        private int shownDay = -1;
        private int shownElapsed = -1;
        private int shownDuration = -1;
        private WaterCondition? shownCondition;
        private LightCondition? shownLight;
        private int shownGrowthPercent = -1;
        private int shownResultPercent = -1;
        private bool shownCompletedObservation;

        private bool CanControl => subject != null && hasTracking;

        private void Awake()
        {
            if (tracker == null || scanPanel == null || growthPanel == null || controlsPanel == null ||
                searchStatus == null || growthStatus == null || stageTitle == null || dayLabel == null ||
                stageDescription == null || timeSlider == null || elapsedLabel == null || durationLabel == null ||
                playPauseButton == null || playPauseLabel == null || resetButton == null || replayButton == null ||
                speedHalfButton == null || speedNormalButton == null || speedDoubleButton == null)
            {
                Debug.LogError("Growth UI is missing a reference in the AR scene.", this);
                enabled = false;
                return;
            }

            halfSpeedLabel = speedHalfButton.GetComponentInChildren<Text>(true);
            normalSpeedLabel = speedNormalButton.GetComponentInChildren<Text>(true);
            doubleSpeedLabel = speedDoubleButton.GetComponentInChildren<Text>(true);
            noWaterLabel = noWaterButton?.GetComponentInChildren<Text>(true);
            adequateWaterLabel = adequateWaterButton?.GetComponentInChildren<Text>(true);
            excessWaterLabel = excessWaterButton?.GetComponentInChildren<Text>(true);
            noLightLabel = noLightButton?.GetComponentInChildren<Text>(true);
            adequateLightLabel = adequateLightButton?.GetComponentInChildren<Text>(true);
            sliderTrigger = timeSlider.GetComponent<EventTrigger>() ?? timeSlider.gameObject.AddComponent<EventTrigger>();
            pauseOnPointerDown = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            pauseOnPointerDown.callback.AddListener(PauseOnPointerDown);
        }

        private void OnEnable()
        {
            tracker.GrowthSelectionChanged += SetSelection;
            timeSlider.onValueChanged.AddListener(Scrub);
            sliderTrigger.triggers.Add(pauseOnPointerDown);
            playPauseButton.onClick.AddListener(TogglePlayback);
            resetButton.onClick.AddListener(ResetGrowth);
            replayButton.onClick.AddListener(Replay);
            speedHalfButton.onClick.AddListener(SelectHalfSpeed);
            speedNormalButton.onClick.AddListener(SelectNormalSpeed);
            speedDoubleButton.onClick.AddListener(SelectDoubleSpeed);
            noWaterButton?.onClick.AddListener(SelectNoWater);
            adequateWaterButton?.onClick.AddListener(SelectAdequateWater);
            excessWaterButton?.onClick.AddListener(SelectExcessWater);
            noLightButton?.onClick.AddListener(SelectNoLight);
            adequateLightButton?.onClick.AddListener(SelectAdequateLight);

            searchStatus.text = "Searching for marker...";
            SetSelection(tracker.SelectedGrowth, tracker.SelectedGrowthIsTracking);
        }

        private void OnDisable()
        {
            if (pauseOnPointerDown == null)
                return;

            tracker.GrowthSelectionChanged -= SetSelection;
            timeSlider.onValueChanged.RemoveListener(Scrub);
            sliderTrigger.triggers.Remove(pauseOnPointerDown);
            playPauseButton.onClick.RemoveListener(TogglePlayback);
            resetButton.onClick.RemoveListener(ResetGrowth);
            replayButton.onClick.RemoveListener(Replay);
            speedHalfButton.onClick.RemoveListener(SelectHalfSpeed);
            speedNormalButton.onClick.RemoveListener(SelectNormalSpeed);
            speedDoubleButton.onClick.RemoveListener(SelectDoubleSpeed);
            noWaterButton?.onClick.RemoveListener(SelectNoWater);
            adequateWaterButton?.onClick.RemoveListener(SelectAdequateWater);
            excessWaterButton?.onClick.RemoveListener(SelectExcessWater);
            noLightButton?.onClick.RemoveListener(SelectNoLight);
            adequateLightButton?.onClick.RemoveListener(SelectAdequateLight);
            subject = null;
        }

        private void Update() => RefreshReadout();

        private void SetSelection(PlantGrowthController controller, bool isTracking)
        {
            if (controller != null && controller != subject)
                controller.SetPlaybackSpeed(preferredSpeed);

            subject = controller;
            hasTracking = isTracking && subject != null;
            bool hasSubject = subject != null;
            scanPanel.SetActive(!hasSubject);
            growthPanel.SetActive(hasSubject);
            controlsPanel.SetActive(hasSubject);
            growthStatus.text = hasTracking ? "Marker tracked" : "Marker lost";
            timeSlider.interactable = CanControl;
            resetButton.interactable = CanControl;
            replayButton.interactable = CanControl;
            speedHalfButton.interactable = CanControl;
            speedNormalButton.interactable = CanControl;
            speedDoubleButton.interactable = CanControl;
            playPauseButton.interactable = CanControl;
            if (noWaterButton != null)
                noWaterButton.interactable = CanControl;
            if (adequateWaterButton != null)
                adequateWaterButton.interactable = CanControl;
            if (excessWaterButton != null)
                excessWaterButton.interactable = CanControl;
            if (noLightButton != null)
                noLightButton.interactable = CanControl;
            if (adequateLightButton != null)
                adequateLightButton.interactable = CanControl;
            if (!hasSubject)
                timeSlider.SetValueWithoutNotify(0f);

            UpdateSpeedStyle();
            RefreshReadout();
        }

        private void RefreshReadout()
        {
            if (subject == null)
                return;

            float progress = subject.ObservationProgress;
            timeSlider.SetValueWithoutNotify(progress);
            int stage = subject.Condition == WaterCondition.NoWater ? 0 : Mathf.Clamp(subject.CurrentStage, 1, StageTitles.Length);
            if (stage != shownStage)
            {
                shownStage = stage;
                stageTitle.text = stage == 0 ? "Seed at Rest" : StageTitles[stage - 1];
                stageDescription.text = stage == 0 ? "The seed remains unchanged during observation." : StageDescriptions[stage - 1];
            }

            int day = Mathf.Clamp(Mathf.FloorToInt(progress * 5f + 0.00001f), 0, 5);
            if (day != shownDay)
            {
                shownDay = day;
                dayLabel.text = $"Day {day}";
            }

            int duration = Mathf.CeilToInt(subject.ObservationDurationSeconds);
            int elapsed = subject.HasCompletedObservation ? duration : Mathf.FloorToInt(subject.CurrentObservationTime + 0.0001f);
            if (elapsed != shownElapsed)
            {
                shownElapsed = elapsed;
                elapsedLabel.text = FormatTime(elapsed);
            }
            if (duration != shownDuration)
            {
                shownDuration = duration;
                durationLabel.text = FormatTime(duration);
            }

            string label = subject.IsPlaying ? "Pause" : "Play";
            if (playPauseLabel.text != label)
                playPauseLabel.text = label;
            playPauseButton.interactable = CanControl && !subject.HasCompletedObservation;
            RefreshWaterReadout();
            RefreshLightReadout();
        }

        private void RefreshLightReadout()
        {
            LightCondition light = subject.Light;
            if (shownLight == light)
                return;

            shownLight = light;
            bool noLight = light == LightCondition.NoLight;
            if (lightDescription != null)
            {
                lightDescription.text = noLight
                    ? "Seeds can germinate in darkness, but seedlings become elongated and pale."
                    : "Light promotes greening and normal seedling development.";
            }

            TintOptionButton(noLightButton, noLightLabel, noLight);
            TintOptionButton(adequateLightButton, adequateLightLabel, !noLight);
        }

        private void RefreshWaterReadout()
        {
            WaterCondition condition = subject.Condition;
            bool conditionChanged = shownCondition != condition;
            if (conditionChanged)
            {
                shownCondition = condition;
                RefreshWaterCondition(condition);
            }

            int growthPercent = Mathf.RoundToInt(subject.CurrentProgress * 100f);
            if (growthProgressLabel != null && shownGrowthPercent != growthPercent)
            {
                shownGrowthPercent = growthPercent;
                growthProgressLabel.text = $"Growth Progress · {growthPercent}%";
            }

            bool complete = subject.HasCompletedObservation;
            if (waterResultLabel == null || (!conditionChanged && shownCompletedObservation == complete && (!complete || shownResultPercent == growthPercent)))
                return;

            shownCompletedObservation = complete;
            shownResultPercent = growthPercent;
            waterResultLabel.gameObject.SetActive(complete);
            if (complete)
            {
                waterResultLabel.text = condition switch
                {
                    WaterCondition.NoWater => "Result: Seed unchanged",
                    WaterCondition.AdequateWater when subject.CurrentProgress >= 1f => "Result: Full germination",
                    _ => $"Result: Growth reached {growthPercent}%"
                };
            }
        }

        private void RefreshWaterCondition(WaterCondition condition)
        {
            if (waterConditionLabel != null)
            {
                waterConditionLabel.text = condition switch
                {
                    WaterCondition.NoWater => "No Water",
                    WaterCondition.ExcessWater => "Excess Water",
                    _ => "Adequate Water"
                };
            }
            if (waterDescription != null)
            {
                waterDescription.text = condition switch
                {
                    WaterCondition.NoWater => "Water is required for germination.",
                    WaterCondition.ExcessWater => "Excess water can reduce oxygen availability and restrict germination.",
                    _ => "Adequate water supports normal germination."
                };
            }

            TintOptionButton(noWaterButton, noWaterLabel, condition == WaterCondition.NoWater);
            TintOptionButton(adequateWaterButton, adequateWaterLabel, condition == WaterCondition.AdequateWater);
            TintOptionButton(excessWaterButton, excessWaterLabel, condition == WaterCondition.ExcessWater);
        }

        private static string FormatTime(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        private void PauseOnPointerDown(BaseEventData data)
        {
            if (!CanControl || !(data is PointerEventData pointer) || pointer.button != PointerEventData.InputButton.Left)
                return;

            subject.Pause();
            RefreshReadout();
        }

        private void Scrub(float progress)
        {
            if (!CanControl)
                return;

            subject.Pause();
            subject.SetObservationProgress(progress);
            RefreshReadout();
        }

        private void TogglePlayback()
        {
            if (!CanControl || subject.HasCompletedObservation)
                return;

            if (subject.IsPlaying)
                subject.Pause();
            else
                subject.Play();
            RefreshReadout();
        }

        private void ResetGrowth()
        {
            if (!CanControl)
                return;

            subject.ResetGrowth();
            RefreshReadout();
        }

        private void Replay()
        {
            if (!CanControl)
                return;

            subject.Replay();
            RefreshReadout();
        }

        private void SelectHalfSpeed() => SetSpeed(0.5f);
        private void SelectNormalSpeed() => SetSpeed(1f);
        private void SelectDoubleSpeed() => SetSpeed(2f);

        private void SelectNoWater() => SetCondition(WaterCondition.NoWater);
        private void SelectAdequateWater() => SetCondition(WaterCondition.AdequateWater);
        private void SelectExcessWater() => SetCondition(WaterCondition.ExcessWater);
        private void SelectNoLight() => SetLight(LightCondition.NoLight);
        private void SelectAdequateLight() => SetLight(LightCondition.AdequateLight);

        private void SetCondition(WaterCondition condition)
        {
            if (!CanControl)
                return;

            subject.SetWaterCondition(condition);
            RefreshReadout();
        }

        private void SetLight(LightCondition condition)
        {
            if (!CanControl)
                return;

            subject.SetLightCondition(condition);
            RefreshReadout();
        }

        private void SetSpeed(float speed)
        {
            if (!CanControl)
                return;

            preferredSpeed = speed;
            subject.SetPlaybackSpeed(speed);
            UpdateSpeedStyle();
        }

        private void UpdateSpeedStyle()
        {
            TintOptionButton(speedHalfButton, halfSpeedLabel, preferredSpeed == 0.5f);
            TintOptionButton(speedNormalButton, normalSpeedLabel, preferredSpeed == 1f);
            TintOptionButton(speedDoubleButton, doubleSpeedLabel, preferredSpeed == 2f);
        }

        private static void TintOptionButton(Button button, Text label, bool selected)
        {
            if (button != null && button.targetGraphic != null)
                button.targetGraphic.color = selected ? SpeedSelectedFill : SpeedNormalFill;
            if (label != null)
                label.color = selected ? SpeedSelectedInk : SpeedNormalInk;
        }
    }
}
