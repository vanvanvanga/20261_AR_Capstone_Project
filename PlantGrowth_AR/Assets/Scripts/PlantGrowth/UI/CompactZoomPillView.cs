using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Compact lower-right zoom pill that expands on tap into a horizontal slider and Reset View tray.</summary>
    [DisallowMultipleComponent]
    public sealed class CompactZoomPillView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private PlantARViewportController viewportController;
        [SerializeField] private GameObject root;
        [SerializeField] private UIButtonVisual togglePillButton;
        [SerializeField] private GameObject expandedTray;
        [SerializeField] private UIButtonVisual zoomOutButton;
        [SerializeField] private Slider zoomSlider;
        [SerializeField] private UIButtonVisual zoomInButton;
        [SerializeField] private UIButtonVisual resetViewButton;

        private bool isExpanded;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            PlantARViewportController viewport,
            GameObject visualRoot,
            UIButtonVisual togglePill,
            GameObject tray,
            UIButtonVisual zoomOut,
            Slider slider,
            UIButtonVisual zoomIn,
            UIButtonVisual resetView)
        {
            coordinator = hudCoordinator;
            viewportController = viewport;
            root = visualRoot;
            togglePillButton = togglePill;
            expandedTray = tray;
            zoomOutButton = zoomOut;
            zoomSlider = slider;
            zoomInButton = zoomIn;
            resetViewButton = resetView;
        }

        public void Collapse()
        {
            if (!isExpanded && (expandedTray == null || !expandedTray.activeSelf))
                return;

            isExpanded = false;
            ApplyExpandedState();
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            if (viewportController != null)
            {
                viewportController.ZoomChanged += OnZoomChanged;
                viewportController.EmptyViewportTapped += Collapse;
                OnZoomChanged(viewportController.Zoom);
            }

            togglePillButton?.Button.onClick.AddListener(OnToggleClicked);
            zoomOutButton?.Button.onClick.AddListener(OnZoomOutClicked);
            zoomInButton?.Button.onClick.AddListener(OnZoomInClicked);
            resetViewButton?.Button.onClick.AddListener(OnResetViewClicked);
            zoomSlider?.onValueChanged.AddListener(OnSliderChanged);

            ApplyExpandedState();
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            if (viewportController != null)
            {
                viewportController.ZoomChanged -= OnZoomChanged;
                viewportController.EmptyViewportTapped -= Collapse;
            }

            togglePillButton?.Button.onClick.RemoveListener(OnToggleClicked);
            zoomOutButton?.Button.onClick.RemoveListener(OnZoomOutClicked);
            zoomInButton?.Button.onClick.RemoveListener(OnZoomInClicked);
            resetViewButton?.Button.onClick.RemoveListener(OnResetViewClicked);
            zoomSlider?.onValueChanged.RemoveListener(OnSliderChanged);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool visible = snapshot.HasPlant && snapshot.ActiveSheet == HudSheet.None;
            if (root != null)
                root.SetActive(visible);

            if (!visible)
            {
                Collapse();
                return;
            }

            bool tracking = snapshot.IsTracking;
            togglePillButton?.SetInteractable(tracking);
            resetViewButton?.SetInteractable(tracking);
            if (zoomSlider != null)
                zoomSlider.interactable = tracking;

            RefreshZoomStepButtons(tracking);
        }

        private void OnZoomChanged(float zoom)
        {
            if (togglePillButton != null)
                togglePillButton.SetLabel(zoom.ToString("0.0", CultureInfo.InvariantCulture) + "×");

            if (zoomSlider != null)
                zoomSlider.SetValueWithoutNotify(zoom);

            bool tracking = coordinator != null && coordinator.CurrentSnapshot.IsTracking;
            RefreshZoomStepButtons(tracking);
        }

        private void RefreshZoomStepButtons(bool tracking)
        {
            float zoom = viewportController != null ? viewportController.Zoom : PlantARViewportController.DefaultZoom;
            zoomOutButton?.SetInteractable(tracking && zoom > PlantARViewportController.MinZoom + 0.001f);
            zoomInButton?.SetInteractable(tracking && zoom < PlantARViewportController.MaxZoom - 0.001f);
        }

        private void OnToggleClicked()
        {
            isExpanded = !isExpanded;
            ApplyExpandedState();
        }

        private Coroutine trayPopCoroutine;

        private void ApplyExpandedState()
        {
            if (expandedTray != null)
            {
                bool wasActive = expandedTray.activeSelf;
                if (isExpanded && !wasActive)
                {
                    if (trayPopCoroutine != null)
                        StopCoroutine(trayPopCoroutine);
                    trayPopCoroutine = UITransitionHelper.PopIn(
                        this, expandedTray.transform as RectTransform, UITransitionHelper.EnsureCanvasGroup(expandedTray), 0.95f, 0.16f);
                }
                else if (!isExpanded)
                {
                    if (trayPopCoroutine != null)
                    {
                        StopCoroutine(trayPopCoroutine);
                        trayPopCoroutine = null;
                    }
                    expandedTray.SetActive(false);
                }
            }
            togglePillButton?.SetSelected(isExpanded);
        }

        private void OnZoomOutClicked() => viewportController?.ZoomOut();
        private void OnZoomInClicked() => viewportController?.ZoomIn();
        private void OnResetViewClicked() => viewportController?.ResetView();
        private void OnSliderChanged(float value) => viewportController?.SetZoom(value);
    }
}
