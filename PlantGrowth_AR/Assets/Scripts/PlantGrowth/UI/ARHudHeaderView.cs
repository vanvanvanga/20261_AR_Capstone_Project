using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Compact top HUD header showing stage, simulated day, quick actions, condition summary pill, and tracking-loss alert.</summary>
    [DisallowMultipleComponent]
    public sealed class ARHudHeaderView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private Image trackingDot;
        [SerializeField] private TMP_Text stageTitle;
        [SerializeField] private TMP_Text stageSubtitle;
        [SerializeField] private TMP_Text dayBadgeLabel;
        [SerializeField] private UIButtonVisual compareButton;
        [SerializeField] private UIButtonVisual quizButton;
        [SerializeField] private UIButtonVisual helpButton;
        [SerializeField] private Button conditionPillButton;
        [SerializeField] private Image waterPillIcon;
        [SerializeField] private TMP_Text waterPillLabel;
        [SerializeField] private Image lightPillIcon;
        [SerializeField] private TMP_Text lightPillLabel;
        [SerializeField] private RectTransform conditionChevron;
        [SerializeField] private GameObject trackingLostBanner;
        [SerializeField] private TMP_Text trackingLostLabel;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            Image dot,
            TMP_Text stageTitleText,
            TMP_Text stageSubtitleText,
            TMP_Text dayLabel,
            UIButtonVisual compare,
            UIButtonVisual quiz,
            UIButtonVisual help,
            Button conditionPill,
            Image waterIcon,
            TMP_Text waterText,
            Image lightIcon,
            TMP_Text lightText,
            RectTransform chevron,
            GameObject lostBanner,
            TMP_Text lostLabel)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            trackingDot = dot;
            stageTitle = stageTitleText;
            stageSubtitle = stageSubtitleText;
            dayBadgeLabel = dayLabel;
            compareButton = compare;
            quizButton = quiz;
            helpButton = help;
            conditionPillButton = conditionPill;
            waterPillIcon = waterIcon;
            waterPillLabel = waterText;
            lightPillIcon = lightIcon;
            lightPillLabel = lightText;
            conditionChevron = chevron;
            trackingLostBanner = lostBanner;
            trackingLostLabel = lostLabel;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            conditionPillButton?.onClick.AddListener(OnConditionPillClicked);
            compareButton?.Button.onClick.AddListener(OnCompareClicked);
            quizButton?.Button.onClick.AddListener(OnQuizClicked);
            helpButton?.Button.onClick.AddListener(OnHelpClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            conditionPillButton?.onClick.RemoveListener(OnConditionPillClicked);
            compareButton?.Button.onClick.RemoveListener(OnCompareClicked);
            quizButton?.Button.onClick.RemoveListener(OnQuizClicked);
            helpButton?.Button.onClick.RemoveListener(OnHelpClicked);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            if (root != null)
                root.SetActive(snapshot.HasPlant);

            if (!snapshot.HasPlant)
                return;

            UITheme theme = coordinator != null ? coordinator.Theme : null;

            if (stageTitle != null)
                stageTitle.text = snapshot.StageTitle;
            if (stageSubtitle != null)
                stageSubtitle.text = snapshot.StageDescription;
            if (dayBadgeLabel != null)
                dayBadgeLabel.text = $"Day {snapshot.SimulatedDay}";

            if (trackingDot != null && theme != null)
                trackingDot.color = snapshot.IsTracking ? theme.emerald : theme.warning;

            if (trackingLostBanner != null)
                trackingLostBanner.SetActive(!snapshot.IsTracking);
            if (trackingLostLabel != null && !snapshot.IsTracking)
                trackingLostLabel.text = "Marker lost — point back at the mung bean card to resume.";

            UpdateConditionPill(snapshot, theme);

            if (conditionChevron != null)
            {
                float zAngle = snapshot.ActiveSheet == HudSheet.Conditions ? 180f : 0f;
                conditionChevron.localEulerAngles = new Vector3(0f, 0f, zAngle);
            }

            if (compareButton != null)
            {
                int saved = snapshot.SavedResultCount;
                compareButton.SetBadge(saved.ToString(), saved > 0);
                compareButton.SetSelected(snapshot.ActiveSheet == HudSheet.Compare);
            }
            if (quizButton != null)
                quizButton.SetSelected(snapshot.ActiveSheet == HudSheet.Quiz);
            if (helpButton != null)
                helpButton.SetSelected(snapshot.ActiveSheet == HudSheet.Help);
        }

        private void UpdateConditionPill(PlantARHudSnapshot snapshot, UITheme theme)
        {
            if (waterPillLabel != null)
            {
                waterPillLabel.text = snapshot.Water switch
                {
                    WaterCondition.NoWater => "No Water",
                    WaterCondition.ExcessWater => "Excess Water",
                    _ => "Adequate Water"
                };
            }

            if (waterPillIcon != null && theme != null)
            {
                waterPillIcon.sprite = snapshot.Water switch
                {
                    WaterCondition.NoWater => theme.iconWaterOff,
                    WaterCondition.ExcessWater => theme.iconWaterExcess,
                    _ => theme.iconWaterDrop
                };
                waterPillIcon.color = theme.waterAccent;
            }

            if (lightPillLabel != null)
                lightPillLabel.text = snapshot.Light == LightCondition.NoLight ? "No Light" : "Adequate Light";

            if (lightPillIcon != null && theme != null)
            {
                lightPillIcon.sprite = snapshot.Light == LightCondition.NoLight ? theme.iconMoon : theme.iconSun;
                lightPillIcon.color = theme.lightAccent;
            }
        }

        private void OnConditionPillClicked() => coordinator?.ToggleSheet(HudSheet.Conditions);
        private void OnCompareClicked() => coordinator?.ToggleSheet(HudSheet.Compare);
        private void OnQuizClicked() => coordinator?.ToggleSheet(HudSheet.Quiz);
        private void OnHelpClicked() => coordinator?.ToggleSheet(HudSheet.Help);
    }
}
