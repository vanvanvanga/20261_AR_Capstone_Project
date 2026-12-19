using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Right-anchored Environment Conditions popover (View 5): notched discrete Water (0..2) and Light (0..1)
    /// sliders, pre-open snapshot restore on Cancel, Done commit, and OutsideTapDismissController auto-commit
    /// with click-through to sibling HUD controls.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ConditionsSheetView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private OutsideTapDismissController outsideDismiss;
        [SerializeField] private RectTransform toggleFabRect;
        [SerializeField] private GameObject cardRoot;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private RectTransform pointerTriangleRect;
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text noticeLabel;
        [SerializeField] private TMP_Text waterLabel;
        [SerializeField] private UIDiscreteNotchSlider waterSlider;
        [SerializeField] private TMP_Text lightLabel;
        [SerializeField] private UIDiscreteNotchSlider lightSlider;
        [SerializeField] private UIButtonVisual cancelButton;
        [SerializeField] private UIButtonVisual doneButton;

        private bool wasOpen;
        private bool committed;
        private WaterCondition initialWater;
        private LightCondition initialLight;
        private float initialObservationProgress;
        private Coroutine popCoroutine;

        public RectTransform CardRect => cardRect;
        public Button CancelButton => cancelButton != null ? cancelButton.Button : null;
        public Button DoneButton => doneButton != null ? doneButton.Button : null;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            OutsideTapDismissController dismissController,
            RectTransform fabRect,
            GameObject root,
            RectTransform rect,
            CanvasGroup group,
            TMP_Text headerTitle,
            TMP_Text resetNotice,
            TMP_Text waterText,
            UIDiscreteNotchSlider water,
            TMP_Text lightText,
            UIDiscreteNotchSlider light,
            UIButtonVisual cancelBtn,
            UIButtonVisual doneBtn)
        {
            coordinator = hudCoordinator;
            outsideDismiss = dismissController;
            toggleFabRect = fabRect;
            cardRoot = root;
            cardRect = rect;
            cardGroup = group;
            titleLabel = headerTitle;
            noticeLabel = resetNotice;
            waterLabel = waterText;
            waterSlider = water;
            lightLabel = lightText;
            lightSlider = light;
            cancelButton = cancelBtn;
            doneButton = doneBtn;
        }

        public void BindRuntimeServices(
            PlantARHudCoordinator hudCoordinator,
            OutsideTapDismissController dismissController,
            RectTransform fabRect)
        {
            coordinator = hudCoordinator;
            outsideDismiss = dismissController;
            toggleFabRect = fabRect;
        }

        public void SetSlidersForTest(int waterIndex, int lightIndex)
        {
            waterSlider?.SetIndex(waterIndex, notify: true);
            lightSlider?.SetIndex(lightIndex, notify: true);
        }

        private void Awake()
        {
            if (cardRoot != null)
                cardRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
            if (waterSlider != null) waterSlider.ValueChanged += OnWaterChanged;
            if (lightSlider != null) lightSlider.ValueChanged += OnLightChanged;
            cancelButton?.Button?.onClick.AddListener(OnCancelClicked);
            doneButton?.Button?.onClick.AddListener(OnDoneClicked);

            if (outsideDismiss != null && cardRect != null)
                outsideDismiss.Register(cardRect, () => wasOpen, OnOutsideTap);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
            if (waterSlider != null) waterSlider.ValueChanged -= OnWaterChanged;
            if (lightSlider != null) lightSlider.ValueChanged -= OnLightChanged;
            cancelButton?.Button?.onClick.RemoveListener(OnCancelClicked);
            doneButton?.Button?.onClick.RemoveListener(OnDoneClicked);

            if (outsideDismiss != null && cardRect != null)
                outsideDismiss.Unregister(cardRect);

            if (popCoroutine != null)
            {
                StopCoroutine(popCoroutine);
                popCoroutine = null;
            }
            wasOpen = false;
            if (cardRoot != null)
                cardRoot.SetActive(false);
        }

        private void OnWaterChanged(int index)
        {
            WaterCondition next = index switch
            {
                0 => WaterCondition.NoWater,
                2 => WaterCondition.ExcessWater,
                _ => WaterCondition.AdequateWater
            };
            coordinator?.SetWaterCondition(next);
            RefreshLabels(next, coordinator != null ? coordinator.CurrentSnapshot.Light : LightCondition.AdequateLight);
        }

        private void OnLightChanged(int index)
        {
            LightCondition next = index == 0 ? LightCondition.NoLight : LightCondition.AdequateLight;
            coordinator?.SetLightCondition(next);
            RefreshLabels(coordinator != null ? coordinator.CurrentSnapshot.Water : WaterCondition.AdequateWater, next);
        }

        private void OnCancelClicked()
        {
            if (coordinator == null) return;
            committed = true; // Prevent OnStateChanged from restoring a second time
            coordinator.RestoreConditionsSnapshot(initialWater, initialLight, initialObservationProgress);
            coordinator.CloseSheet();
        }

        private void OnDoneClicked()
        {
            committed = true;
            coordinator?.CloseSheet();
        }

        private void OnOutsideTap()
        {
            if (!wasOpen || coordinator == null)
                return;

            // Ignore taps directly on ConditionsFab so clicking the FAB toggles cleanly (OnStateChanged will revert).
            if (toggleFabRect != null && UnityEngine.InputSystem.Pointer.current != null &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    toggleFabRect,
                    UnityEngine.InputSystem.Pointer.current.position.ReadValue(),
                    ResolveEventCamera()))
                return;

            // Same effect as pressing Cancel, while still passing the tap through to sibling HUD buttons.
            OnCancelClicked();
        }
        public void SetPointerTriangle(RectTransform pointer) => pointerTriangleRect = pointer;

        private void LateUpdate()
        {
            if (wasOpen && cardRoot != null && cardRoot.activeInHierarchy)
                AlignToFab();
        }

        public void AlignToFab()
        {
            if (cardRoot == null || !cardRoot.activeInHierarchy || cardRect == null || toggleFabRect == null)
                return;

            var hostRect = transform as RectTransform;
            if (hostRect == null)
                return;

            LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
            Rect hr = hostRect.rect;
            if (hr.height <= 1f)
                return;

            var fabCorners = new Vector3[4];
            toggleFabRect.GetWorldCorners(fabCorners);
            Vector3 fabBottomLeft = hostRect.InverseTransformPoint(fabCorners[0]);
            Vector3 fabTopLeft = hostRect.InverseTransformPoint(fabCorners[1]);
            float fabLeftX = fabBottomLeft.x;
            float fabCenterY = (fabBottomLeft.y + fabTopLeft.y) * 0.5f;

            // Place modal's right edge 36 uPx left of ConditionsFab so the 48 uPx triangle tip meets the button edge.
            const float pointerGap = 27f;
            float rightOffset = (fabLeftX - pointerGap) - hr.xMax;

            float cardH = Mathf.Max(cardRect.rect.height, LayoutUtility.GetPreferredHeight(cardRect));
            float halfCardH = cardH * 0.5f;

            float anchorBaseY = Mathf.Lerp(hr.yMin, hr.yMax, cardRect.anchorMin.y);
            float desiredCenterY = fabCenterY + halfCardH * 0.35f;
            float minCenterY = hr.yMin + 260f + halfCardH;
            float maxCenterY = hr.yMax - 180f - halfCardH;
            float clampedCenterY = Mathf.Clamp(desiredCenterY, minCenterY, Mathf.Max(minCenterY, maxCenterY));

            cardRect.anchoredPosition = new Vector2(rightOffset, clampedCenterY - anchorBaseY);

            if (pointerTriangleRect != null)
            {
                float cardBottomY = clampedCenterY - halfCardH;
                float localYFromBottom = Mathf.Clamp(fabCenterY - cardBottomY, 72f, Mathf.Max(72f, cardH - 72f));
                pointerTriangleRect.anchoredPosition = new Vector2(0f, localYFromBottom);
            }
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Conditions && !snapshot.ShowBlockingSystemScrim;
            if (!open)
            {
                bool shouldRevert = wasOpen && !committed;
                wasOpen = false;
                if (popCoroutine != null)
                {
                    StopCoroutine(popCoroutine);
                    popCoroutine = null;
                }
                if (cardRoot != null && cardRoot.activeSelf)
                    cardRoot.SetActive(false);
                if (shouldRevert)
                {
                    committed = true;
                    coordinator?.RestoreConditionsSnapshot(initialWater, initialLight, initialObservationProgress);
                }
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
            {
                committed = false;
                initialWater = snapshot.Water;
                initialLight = snapshot.Light;
                initialObservationProgress = snapshot.ObservationProgress;
            }

            if (cardRoot != null && !cardRoot.activeSelf)
                cardRoot.SetActive(true);

            if (coordinator != null)
            {
                UITextCatalog.ConditionsText c = coordinator.Text.conditions;
                if (titleLabel != null) titleLabel.text = c.modalTitle;
                if (noticeLabel != null) noticeLabel.text = c.resetNotice;
                cancelButton?.SetLabel(c.cancel);
                doneButton?.SetLabel(c.done);
            }

            waterSlider?.SetValueWithoutNotify(snapshot.Water switch
            {
                WaterCondition.NoWater => 0,
                WaterCondition.ExcessWater => 2,
                _ => 1
            });
            lightSlider?.SetValueWithoutNotify(snapshot.Light == LightCondition.NoLight ? 0 : 1);
            RefreshLabels(snapshot.Water, snapshot.Light);
            AlignToFab();

            if (justOpened)
            {
                if (popCoroutine != null) StopCoroutine(popCoroutine);
                if (Application.isPlaying && isActiveAndEnabled)
                    popCoroutine = UITransitionHelper.PopIn(this, cardRect, cardGroup, 0.92f, 0.20f);
                else
                {
                    if (cardGroup != null) cardGroup.alpha = 1f;
                    if (cardRect != null) cardRect.localScale = Vector3.one;
                }
            }
        }

        private void RefreshLabels(WaterCondition water, LightCondition light)
        {
            if (coordinator == null) return;
            UITheme theme = coordinator.Theme;
            UITextCatalog.ConditionsText c = coordinator.Text.conditions;

            string waterHex = theme != null ? ColorUtility.ToHtmlStringRGB(theme.slateBlueDark) : "1B5A78";
            string lightHex = theme != null ? ColorUtility.ToHtmlStringRGB(theme.honeyDark) : "9E6300";

            string waterName = water switch
            {
                WaterCondition.NoWater => c.waterNoWater,
                WaterCondition.ExcessWater => c.waterExcess,
                _ => c.waterAdequate
            };
            string lightName = light == LightCondition.NoLight ? c.lightNoLight : c.lightAdequate;

            if (waterLabel != null)
                waterLabel.text = $"<color=#{waterHex}>{c.waterPrefix}</color> {waterName}";
            if (lightLabel != null)
                lightLabel.text = $"<color=#{lightHex}>{c.lightPrefix}</color> {lightName}";
        }

        private Camera ResolveEventCamera()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return canvas.worldCamera;
        }
    }
}