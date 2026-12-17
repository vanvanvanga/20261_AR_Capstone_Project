using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Right-anchored Environment Conditions sheet with notched discrete Water (0..2) and Light (0..1) tracks,
    /// dynamic icon thumbs (Excess water fill matching border), Cancel snapshot restore, and Done / pass-through auto-commit.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EarthConditionSheetView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private Button backdropButton;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;

        [Header("Notice & Water Track")]
        [SerializeField] private TMP_Text resetNoticeLabel;
        [SerializeField] private TMP_Text waterStatusLabel;
        [SerializeField] private Slider waterSlider;
        [SerializeField] private Image waterThumbBg;
        [SerializeField] private Image waterThumbBorder;
        [SerializeField] private Image waterThumbIcon;

        [Header("Light Track & Actions")]
        [SerializeField] private TMP_Text lightStatusLabel;
        [SerializeField] private Slider lightSlider;
        [SerializeField] private Image lightThumbBg;
        [SerializeField] private Image lightThumbBorder;
        [SerializeField] private Image lightThumbIcon;
        [SerializeField] private UIButtonVisual cancelButton;
        [SerializeField] private UIButtonVisual doneButton;

        private bool wasOpen;
        private bool suppressSliderEvents;
        private WaterCondition snapshotWater;
        private LightCondition snapshotLight;
        private WaterCondition pendingWater;
        private LightCondition pendingLight;
        private Coroutine sheetAnimCoroutine;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject modalRoot,
            Button backdrop,
            RectTransform card,
            CanvasGroup group,
            TMP_Text notice,
            TMP_Text waterLabel,
            Slider wSlider,
            Image wThumbBg,
            Image wThumbBorder,
            Image wThumbIcon,
            TMP_Text lightLabel,
            Slider lSlider,
            Image lThumbBg,
            Image lThumbBorder,
            Image lThumbIcon,
            UIButtonVisual cancelBtn,
            UIButtonVisual doneBtn)
        {
            coordinator = hudCoordinator;
            root = modalRoot;
            backdropButton = backdrop;
            cardRect = card;
            cardGroup = group;
            resetNoticeLabel = notice;
            waterStatusLabel = waterLabel;
            waterSlider = wSlider;
            waterThumbBg = wThumbBg;
            waterThumbBorder = wThumbBorder;
            waterThumbIcon = wThumbIcon;
            lightStatusLabel = lightLabel;
            lightSlider = lSlider;
            lightThumbBg = lThumbBg;
            lightThumbBorder = lThumbBorder;
            lightThumbIcon = lThumbIcon;
            cancelButton = cancelBtn;
            doneButton = doneBtn;
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);

            if (waterSlider != null)
            {
                waterSlider.minValue = 0f;
                waterSlider.maxValue = 2f;
                waterSlider.wholeNumbers = true;
            }
            if (lightSlider != null)
            {
                lightSlider.minValue = 0f;
                lightSlider.maxValue = 1f;
                lightSlider.wholeNumbers = true;
            }
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            backdropButton?.onClick.AddListener(CommitAndClose);
            doneButton?.Button?.onClick.AddListener(CommitAndClose);
            cancelButton?.Button?.onClick.AddListener(CancelAndClose);
            waterSlider?.onValueChanged.AddListener(OnWaterSliderChanged);
            lightSlider?.onValueChanged.AddListener(OnLightSliderChanged);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backdropButton?.onClick.RemoveListener(CommitAndClose);
            doneButton?.Button?.onClick.RemoveListener(CommitAndClose);
            cancelButton?.Button?.onClick.RemoveListener(CancelAndClose);
            waterSlider?.onValueChanged.RemoveListener(OnWaterSliderChanged);
            lightSlider?.onValueChanged.RemoveListener(OnLightSliderChanged);
        }

        public void CommitAndClose()
        {
            if (coordinator != null)
            {
                PlantARHudSnapshot current = coordinator.CurrentSnapshot;
                if (current.Water != pendingWater)
                    coordinator.SetWaterCondition(pendingWater);
                if (current.Light != pendingLight)
                    coordinator.SetLightCondition(pendingLight);
                coordinator.CloseSheet();
            }
        }

        public void CancelAndClose()
        {
            if (coordinator != null)
            {
                if (coordinator.CurrentSnapshot.Water != snapshotWater)
                    coordinator.SetWaterCondition(snapshotWater);
                if (coordinator.CurrentSnapshot.Light != snapshotLight)
                    coordinator.SetLightCondition(snapshotLight);
                coordinator.CloseSheet();
            }
        }

        private void OnWaterSliderChanged(float rawValue)
        {
            if (suppressSliderEvents)
                return;

            pendingWater = Mathf.RoundToInt(rawValue) switch
            {
                0 => WaterCondition.NoWater,
                2 => WaterCondition.ExcessWater,
                _ => WaterCondition.AdequateWater
            };

            coordinator?.SetWaterCondition(pendingWater);
            RefreshVisuals();
        }

        private void OnLightSliderChanged(float rawValue)
        {
            if (suppressSliderEvents)
                return;

            pendingLight = Mathf.RoundToInt(rawValue) == 0 ? LightCondition.NoLight : LightCondition.AdequateLight;
            coordinator?.SetLightCondition(pendingLight);
            RefreshVisuals();
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.ARLab &&
                        snapshot.HasPlant &&
                        snapshot.ActiveSheet == HudSheet.Conditions;

            if (open && !wasOpen)
            {
                snapshotWater = snapshot.Water;
                snapshotLight = snapshot.Light;
                pendingWater = snapshot.Water;
                pendingLight = snapshot.Light;

                suppressSliderEvents = true;
                if (waterSlider != null)
                    waterSlider.SetValueWithoutNotify(pendingWater == WaterCondition.NoWater ? 0f : pendingWater == WaterCondition.ExcessWater ? 2f : 1f);
                if (lightSlider != null)
                    lightSlider.SetValueWithoutNotify(pendingLight == LightCondition.NoLight ? 0f : 1f);
                suppressSliderEvents = false;
            }

            if (root != null && open != wasOpen)
            {
                if (sheetAnimCoroutine != null)
                    StopCoroutine(sheetAnimCoroutine);

                if (open)
                {
                    root.SetActive(true);
                    coordinator?.Audio?.PlayModalOpen();
                    sheetAnimCoroutine = UITransitionHelper.PopIn(this, cardRect, cardGroup, 0.90f, 0.20f);
                }
                else
                {
                    sheetAnimCoroutine = UITransitionHelper.PopOut(this, cardRect, cardGroup, 0.90f, 0.16f, deactivate: true);
                }
                wasOpen = open;
            }

            if (open)
                RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            if (coordinator == null)
                return;

            UITextCatalog.ConditionsText c = coordinator.Text.conditions;
            UITheme theme = coordinator.Theme;

            if (resetNoticeLabel != null)
                resetNoticeLabel.text = c.resetNotice;

            string waterName = pendingWater switch
            {
                WaterCondition.NoWater => c.waterNoWater,
                WaterCondition.ExcessWater => c.waterExcess,
                _ => c.waterAdequate
            };
            if (waterStatusLabel != null)
                waterStatusLabel.text = $"{c.waterPrefix} {waterName}";

            string lightName = pendingLight == LightCondition.NoLight ? c.lightNoLight : c.lightAdequate;
            if (lightStatusLabel != null)
                lightStatusLabel.text = $"{c.lightPrefix} {lightName}";

            cancelButton?.SetLabel(c.cancel);
            doneButton?.SetLabel(c.done);

            if (theme == null)
                return;

            if (waterThumbIcon != null)
            {
                waterThumbIcon.sprite = pendingWater switch
                {
                    WaterCondition.NoWater => theme.iconWaterOff,
                    WaterCondition.ExcessWater => theme.iconWaterExcess,
                    _ => theme.iconWaterDrop
                };
            }
            if (waterThumbBg != null && waterThumbBorder != null && waterThumbIcon != null)
            {
                if (pendingWater == WaterCondition.ExcessWater)
                {
                    // Fill color matches border color for Excess water
                    waterThumbBg.color = theme.slateBlueDark;
                    waterThumbBorder.color = theme.slateBlueDark;
                    waterThumbIcon.color = Color.white;
                }
                else if (pendingWater == WaterCondition.AdequateWater)
                {
                    waterThumbBg.color = theme.slateBlueTint;
                    waterThumbBorder.color = theme.slateBlue;
                    waterThumbIcon.color = theme.slateBlue;
                }
                else
                {
                    waterThumbBg.color = theme.ivory;
                    waterThumbBorder.color = theme.sandstone;
                    waterThumbIcon.color = theme.taupe;
                }
            }

            if (lightThumbIcon != null)
                lightThumbIcon.sprite = pendingLight == LightCondition.NoLight ? theme.iconMoon : theme.iconSun;
            if (lightThumbBg != null && lightThumbBorder != null && lightThumbIcon != null)
            {
                if (pendingLight == LightCondition.NoLight)
                {
                    lightThumbBg.color = theme.ivory;
                    lightThumbBorder.color = theme.sandstone;
                    lightThumbIcon.color = theme.umber;
                }
                else
                {
                    lightThumbBg.color = theme.honeyTint;
                    lightThumbBorder.color = theme.honeyGold;
                    lightThumbIcon.color = theme.honeyDark;
                }
            }
        }
    }
}
