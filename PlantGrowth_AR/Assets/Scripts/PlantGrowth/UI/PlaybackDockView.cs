using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Thumb-zone bottom playback dock with stage-marked scrubber, smart Play/Pause/Replay CTA, speed cycler, and save toast.</summary>
    [DisallowMultipleComponent]
    public sealed class PlaybackDockView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text biologyStatusLabel;
        [SerializeField] private TMP_Text timerLabel;
        [SerializeField] private Slider timelineSlider;
        [SerializeField] private UIMaskedFillBar maskedProgressBar;
        [SerializeField] private UIButtonVisual speedButton;
        [SerializeField] private UIButtonVisual resetButton;
        [SerializeField] private UIButtonVisual primaryPlayButton;
        [SerializeField] private UIButtonVisual saveButton;
        [SerializeField] private CanvasGroup toastGroup;
        [SerializeField] private TMP_Text toastLabel;

        private EventTrigger sliderTrigger;
        private EventTrigger.Entry pointerDownEntry;
        private Coroutine toastCoroutine;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            TMP_Text biologyLabel,
            TMP_Text timeLabel,
            Slider slider,
            UIMaskedFillBar fillBar,
            UIButtonVisual speed,
            UIButtonVisual reset,
            UIButtonVisual primaryPlay,
            UIButtonVisual save,
            CanvasGroup toastCanvasGroup,
            TMP_Text toastText)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            biologyStatusLabel = biologyLabel;
            timerLabel = timeLabel;
            timelineSlider = slider;
            maskedProgressBar = fillBar;
            speedButton = speed;
            resetButton = reset;
            primaryPlayButton = primaryPlay;
            saveButton = save;
            toastGroup = toastCanvasGroup;
            toastLabel = toastText;
        }

        private void Awake()
        {
            if (timelineSlider != null)
            {
                sliderTrigger = timelineSlider.GetComponent<EventTrigger>() ?? timelineSlider.gameObject.AddComponent<EventTrigger>();
                pointerDownEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                pointerDownEntry.callback.AddListener(OnSliderPointerDown);
            }
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            if (timelineSlider != null)
            {
                timelineSlider.onValueChanged.AddListener(OnSliderValueChanged);
                if (sliderTrigger != null && pointerDownEntry != null && !sliderTrigger.triggers.Contains(pointerDownEntry))
                    sliderTrigger.triggers.Add(pointerDownEntry);
            }

            speedButton?.Button.onClick.AddListener(OnSpeedClicked);
            resetButton?.Button.onClick.AddListener(OnResetClicked);
            primaryPlayButton?.Button.onClick.AddListener(OnPrimaryPlayClicked);
            saveButton?.Button.onClick.AddListener(OnSaveClicked);

            if (toastGroup != null)
            {
                toastGroup.alpha = 0f;
                toastGroup.gameObject.SetActive(false);
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            if (timelineSlider != null)
            {
                timelineSlider.onValueChanged.RemoveListener(OnSliderValueChanged);
                if (sliderTrigger != null && pointerDownEntry != null)
                    sliderTrigger.triggers.Remove(pointerDownEntry);
            }

            speedButton?.Button.onClick.RemoveListener(OnSpeedClicked);
            resetButton?.Button.onClick.RemoveListener(OnResetClicked);
            primaryPlayButton?.Button.onClick.RemoveListener(OnPrimaryPlayClicked);
            saveButton?.Button.onClick.RemoveListener(OnSaveClicked);

            if (toastCoroutine != null)
            {
                StopCoroutine(toastCoroutine);
                toastCoroutine = null;
            }
            StopSavePulse();
        }

        private Coroutine savePulseCoroutine;
        private bool isSavePulsing;

        private void UpdateSavePulse(bool shouldPulse)
        {
            if (saveButton == null)
                return;
            if (shouldPulse == isSavePulsing)
                return;

            isSavePulsing = shouldPulse;
            if (savePulseCoroutine != null)
            {
                StopCoroutine(savePulseCoroutine);
                savePulseCoroutine = null;
            }

            var rt = saveButton.transform as RectTransform;
            if (shouldPulse)
                savePulseCoroutine = UITransitionHelper.PulseScale(this, rt, 1.0f, 1.05f, 1.4f);
            else if (rt != null)
                rt.localScale = Vector3.one;
        }

        private void StopSavePulse()
        {
            isSavePulsing = false;
            if (savePulseCoroutine != null)
            {
                StopCoroutine(savePulseCoroutine);
                savePulseCoroutine = null;
            }
            if (saveButton != null)
                saveButton.transform.localScale = Vector3.one;
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            if (root != null)
                root.SetActive(snapshot.HasPlant);

            if (!snapshot.HasPlant)
            {
                StopSavePulse();
                if (toastGroup != null)
                    toastGroup.gameObject.SetActive(false);
                return;
            }

            UITheme theme = coordinator != null ? coordinator.Theme : null;

            if (biologyStatusLabel != null)
            {
                int growthPct = Mathf.RoundToInt(snapshot.GrowthProgress * 100f);
                biologyStatusLabel.text = snapshot.StageIndex == 0
                    ? $"Day {snapshot.SimulatedDay}  ·  Seed at Rest"
                    : $"Day {snapshot.SimulatedDay}  ·  Growth {growthPct}%";
            }

            if (timerLabel != null)
                timerLabel.text = $"{FormatTime(snapshot.ElapsedSeconds)} / {FormatTime(snapshot.DurationSeconds)}";

            if (timelineSlider != null)
            {
                timelineSlider.interactable = snapshot.IsTracking;
                timelineSlider.SetValueWithoutNotify(snapshot.ObservationProgress);
            }

            if (maskedProgressBar != null)
                maskedProgressBar.SetProgress(snapshot.ObservationProgress);

            if (speedButton != null)
            {
                speedButton.SetLabel(FormatSpeed(snapshot.PlaybackSpeed));
                speedButton.SetInteractable(snapshot.IsTracking);
            }

            if (resetButton != null)
                resetButton.SetInteractable(snapshot.IsTracking);

            if (primaryPlayButton != null)
            {
                primaryPlayButton.SetInteractable(snapshot.IsTracking);
                switch (snapshot.Playback)
                {
                    case PlaybackStatus.Playing:
                        primaryPlayButton.SetLabel("Pause");
                        if (theme != null)
                            primaryPlayButton.SetIcon(theme.iconPause);
                        break;
                    case PlaybackStatus.Completed:
                        primaryPlayButton.SetLabel("Replay");
                        if (theme != null)
                            primaryPlayButton.SetIcon(theme.iconReplay);
                        break;
                    default:
                        primaryPlayButton.SetLabel("Play");
                        if (theme != null)
                            primaryPlayButton.SetIcon(theme.iconPlay);
                        break;
                }
            }

            if (saveButton != null)
            {
                saveButton.SetInteractable(snapshot.CanSaveCurrentResult);
                saveButton.SetSelected(snapshot.CurrentComboSaved);
                saveButton.SetLabel(snapshot.CurrentComboSaved ? "Saved" : "Save");
                if (theme != null)
                    saveButton.SetIcon(snapshot.CurrentComboSaved ? theme.iconCheck : theme.iconSave);
                UpdateSavePulse(snapshot.CanSaveCurrentResult && !snapshot.CurrentComboSaved);
            }
        }

        private void OnSliderPointerDown(BaseEventData eventData)
        {
            if (eventData is PointerEventData pointer && pointer.button != PointerEventData.InputButton.Left)
                return;

            coordinator?.BeginScrub();
        }

        private void OnSliderValueChanged(float value)
        {
            if (maskedProgressBar != null)
                maskedProgressBar.SetProgress(value);
            coordinator?.ScrubTo(value);
        }

        private void OnSpeedClicked() => coordinator?.CycleSpeed();
        private void OnResetClicked() => coordinator?.ResetExperiment();
        private void OnPrimaryPlayClicked() => coordinator?.TogglePlayPauseOrReplay();

        private void OnSaveClicked()
        {
            if (coordinator == null)
                return;

            if (coordinator.TrySaveCurrentResult(out ExperimentResult saved) && saved != null)
            {
                int count = coordinator.CurrentSnapshot.SavedResultCount;
                ShowToast($"Saved ({count}/6): {saved.WaterLabel} · {saved.LightLabel}");
            }
        }

        private void ShowToast(string message)
        {
            if (toastGroup == null || toastLabel == null)
                return;

            toastLabel.text = message;
            if (toastCoroutine != null)
                StopCoroutine(toastCoroutine);
            toastCoroutine = StartCoroutine(ToastRoutine());
        }

        private IEnumerator ToastRoutine()
        {
            toastGroup.gameObject.SetActive(true);
            toastGroup.alpha = 0f;
            yield return UITransitionHelper.Fade(this, toastGroup, 0f, 1f, 0.15f);
            yield return new WaitForSecondsRealtime(1.8f);
            yield return UITransitionHelper.Fade(this, toastGroup, 1f, 0f, 0.35f, deactivateOnZero: true);
            toastCoroutine = null;
        }

        private static string FormatTime(int seconds) => $"{seconds / 60}:{seconds % 60:00}";

        private static string FormatSpeed(float speed) =>
            speed < 0.75f ? "0.5×" : speed > 1.5f ? "2×" : "1×";
    }
}
