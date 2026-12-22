using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Stationary-thumb vertical Zoom inline slider drawer (View 4, 1.0x-3.0x).
    /// Expanding shifts ZoomInplaceTrack vertically so the active thumb stays pinned at y = 0 (over ZoomFab),
    /// while Parts and Conditions FABs shift symmetrically outward without overlap.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ZoomSliderDrawerView : MonoBehaviour
    {
        public const float TrackHeight = 680f;
        public const float HalfTrack = TrackHeight * 0.5f;   // 340 uPx
        public const float HalfTravel = 186f;                // Leaves 74 thumb radius + 80 label strip at both ends
        public const float RailHeight = (HalfTravel + 56f) * 2f; // 484 uPx (reaches near 3.0x/1.0x labels; ends stay hidden under 148uPx thumb at extremes)
        public const float FabRestOffsetY = 176f;            // ±48 cssPx -> ±176 uPx
        public const float FabClearanceFromEdge = 102f;      // 74 FAB half + 28 gap

        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private OutsideTapDismissController outsideDismiss;
        [SerializeField] private UIButtonVisual openButton;
        [SerializeField] private GameObject drawerRoot;
        [SerializeField] private RectTransform drawerRect;
        [SerializeField] private CanvasGroup drawerGroup;
        [SerializeField] private RectTransform railRect;
        [SerializeField] private RectTransform fillRect;
        [SerializeField] private RectTransform thumbRect;
        [SerializeField] private TMP_Text readoutLabel;
        [SerializeField] private TMP_Text maxLabel;
        [SerializeField] private TMP_Text minLabel;
        [SerializeField] private RectTransform partsFabRect;
        [SerializeField] private RectTransform conditionsFabRect;

        private bool isOpen;
        private bool closing;
        private Coroutine animCoroutine;

        public bool IsOpen => isOpen;
        public RectTransform DrawerRect => drawerRect;
        public RectTransform ThumbRect => thumbRect;
        public TMP_Text ReadoutLabel => readoutLabel;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            OutsideTapDismissController dismissController,
            UIButtonVisual zoomFab,
            GameObject trackRoot,
            RectTransform trackRect,
            CanvasGroup trackGroup,
            RectTransform rail,
            RectTransform fill,
            RectTransform thumb,
            TMP_Text readout,
            TMP_Text topMaxLabel,
            TMP_Text botMinLabel,
            RectTransform partsFab,
            RectTransform condFab)
        {
            coordinator = hudCoordinator;
            outsideDismiss = dismissController;
            openButton = zoomFab;
            drawerRoot = trackRoot;
            drawerRect = trackRect;
            drawerGroup = trackGroup;
            railRect = rail;
            fillRect = fill;
            thumbRect = thumb;
            readoutLabel = readout;
            maxLabel = topMaxLabel;
            minLabel = botMinLabel;
            partsFabRect = partsFab;
            conditionsFabRect = condFab;

            if (drawerRect != null)
            {
                var drag = drawerRect.GetComponent<ZoomTrackDragHandler>();
                if (drag == null)
                    drag = drawerRect.gameObject.AddComponent<ZoomTrackDragHandler>();
                drag.Bind(this);
            }
        }

        public void BindRuntimeServices(PlantARHudCoordinator hudCoordinator, OutsideTapDismissController dismissController)
        {
            coordinator = hudCoordinator;
            outsideDismiss = dismissController;
        }

        private void Awake()
        {
            if (drawerRoot != null)
                drawerRoot.SetActive(false);
            ResetFabPositions();
        }

        private void OnEnable()
        {
            openButton?.Button?.onClick.AddListener(OnOpenButtonClicked);
            if (coordinator != null)
            {
                coordinator.ZoomScaleChanged += OnZoomScaleChanged;
                coordinator.StateChanged += OnStateChanged;
                ApplyZoomVisuals(coordinator.ZoomScale);
                if (maxLabel != null) maxLabel.text = coordinator.Text.arHud.zoomMaxLabel;
                if (minLabel != null) minLabel.text = coordinator.Text.arHud.zoomMinLabel;
            }
            if (outsideDismiss != null && drawerRect != null)
                outsideDismiss.Register(drawerRect, () => isOpen && !closing, OnOutsideTap);
        }

        private void OnDisable()
        {
            openButton?.Button?.onClick.RemoveListener(OnOpenButtonClicked);
            if (coordinator != null)
            {
                coordinator.ZoomScaleChanged -= OnZoomScaleChanged;
                coordinator.StateChanged -= OnStateChanged;
            }
            if (outsideDismiss != null && drawerRect != null)
                outsideDismiss.Unregister(drawerRect);

            if (animCoroutine != null)
            {
                StopCoroutine(animCoroutine);
                animCoroutine = null;
            }
            isOpen = false;
            closing = false;
            if (drawerRoot != null) drawerRoot.SetActive(false);
            if (openButton != null) openButton.gameObject.SetActive(true);
            ResetFabPositions();
        }

        private void OnOpenButtonClicked()
        {
            if (isOpen)
                CloseDrawer(animate: true);
            else
                OpenDrawer(animate: true);
        }

        private void OnOutsideTap()
        {
            if (!isOpen || closing)
                return;

            // Ignore taps directly on the ZoomFab button so clicking the button toggles cleanly.
            if (openButton != null && Pointer.current != null &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    openButton.transform as RectTransform,
                    Pointer.current.position.ReadValue(),
                    ResolveEventCamera()))
                return;

            CloseDrawer(animate: true);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            if (!isOpen)
                return;

            bool shouldStayOpen = snapshot.ActiveTab == AppTab.ARLab &&
                                  snapshot.HasPlant &&
                                  !snapshot.ShowBlockingSystemScrim &&
                                  snapshot.ActiveSheet == HudSheet.None;
            if (!shouldStayOpen)
                CloseDrawer(animate: false);
        }

        private void OnZoomScaleChanged(float zoom)
        {
            ApplyZoomVisuals(zoom);
        }

        public void OpenDrawer(bool animate = true)
        {
            if (drawerRoot == null || drawerRect == null)
                return;

            // Close Parts/Conditions popover if one was open so only one FAB control is expanded.
            if (coordinator != null && (coordinator.CurrentSnapshot.ActiveSheet == HudSheet.Parts || coordinator.CurrentSnapshot.ActiveSheet == HudSheet.Conditions))
                coordinator.CloseSheet();

            float zoom = coordinator != null ? coordinator.ZoomScale : PlantARViewportController.DefaultZoom;
            float norm = Mathf.InverseLerp(PlantARViewportController.MinZoom, PlantARViewportController.MaxZoom, zoom);
            float thumbLocalY = Mathf.Lerp(-HalfTravel, HalfTravel, norm);

            // Pin the thumb at local y = 0 inside FabColumnAnchor (stationary over ZoomFabButton).
            float drawerY = -thumbLocalY;
            drawerRect.anchoredPosition = new Vector2(0f, drawerY);
            float pivotY = Mathf.Clamp01((thumbLocalY + HalfTrack) / TrackHeight);
            drawerRect.pivot = new Vector2(0.5f, pivotY);
            // Keep visual center aligned after pivot adjustment.
            drawerRect.anchoredPosition = new Vector2(0f, 0f);

            float drawerBottom = -thumbLocalY - HalfTrack;
            float drawerTop = -thumbLocalY + HalfTrack;

            if (partsFabRect != null)
                partsFabRect.anchoredPosition = new Vector2(0f, Mathf.Max(FabRestOffsetY, drawerTop + FabClearanceFromEdge));
            if (conditionsFabRect != null)
                conditionsFabRect.anchoredPosition = new Vector2(0f, Mathf.Min(-FabRestOffsetY, drawerBottom - FabClearanceFromEdge));

            ApplyZoomVisuals(zoom);

            isOpen = true;
            closing = false;
            if (openButton != null)
                openButton.gameObject.SetActive(false);

            if (animCoroutine != null)
                StopCoroutine(animCoroutine);

            drawerRoot.SetActive(true);
            if (animate && Application.isPlaying && isActiveAndEnabled)
                animCoroutine = UITransitionHelper.PopIn(this, drawerRect, drawerGroup, 0.92f, 0.20f);
            else
            {
                if (drawerGroup != null) drawerGroup.alpha = 1f;
                drawerRect.localScale = Vector3.one;
            }
        }

        public void CloseDrawer(bool animate = true)
        {
            if (!isOpen && (drawerRoot == null || !drawerRoot.activeSelf))
                return;

            isOpen = false;
            if (animCoroutine != null)
                StopCoroutine(animCoroutine);

            if (animate && Application.isPlaying && isActiveAndEnabled && drawerGroup != null && drawerRect != null)
            {
                closing = true;
                animCoroutine = StartCoroutine(CloseRoutine());
            }
            else
            {
                closing = false;
                if (drawerRoot != null) drawerRoot.SetActive(false);
                if (openButton != null) openButton.gameObject.SetActive(true);
                ResetFabPositions();
            }
        }

        public void SetZoomImmediate(float zoom)
        {
            float clamped = Mathf.Clamp(zoom, PlantARViewportController.MinZoom, PlantARViewportController.MaxZoom);
            if (coordinator != null)
                coordinator.SetZoomScale(clamped);
            ApplyZoomVisuals(clamped);
        }

        internal void HandleTrackPointerUpdate(PointerEventData eventData)
        {
            if (drawerRect == null || eventData == null)
                return;

            Camera cam = ResolveEventCamera(eventData);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(drawerRect, eventData.position, cam, out Vector2 local))
                return;

            // Convert from pivot-relative local Y back to drawer-center-relative Y.
            float centerOffsetY = (drawerRect.pivot.y - 0.5f) * TrackHeight;
            float centeredY = local.y + centerOffsetY;
            float norm = Mathf.InverseLerp(-HalfTravel, HalfTravel, centeredY);
            float zoom = Mathf.Lerp(PlantARViewportController.MinZoom, PlantARViewportController.MaxZoom, norm);
            zoom = Mathf.Round(zoom * 10f) * 0.1f;
            SetZoomImmediate(zoom);
        }

        internal void HandleTrackTapRelease(bool dragged)
        {
            if (!dragged)
            {
                coordinator?.Audio?.PlayButtonPress();
                CloseDrawer(animate: true);
            }
        }

        private System.Collections.IEnumerator CloseRoutine()
        {
            yield return UITransitionHelper.PopOut(this, drawerRect, drawerGroup, 0.92f, 0.17f, deactivate: true);
            closing = false;
            if (openButton != null) openButton.gameObject.SetActive(true);
            ResetFabPositions();
            animCoroutine = null;
        }

        private void ApplyZoomVisuals(float zoom)
        {
            float clamped = Mathf.Clamp(zoom, PlantARViewportController.MinZoom, PlantARViewportController.MaxZoom);
            float norm = Mathf.InverseLerp(PlantARViewportController.MinZoom, PlantARViewportController.MaxZoom, clamped);
            float thumbCenteredY = Mathf.Lerp(-HalfTravel, HalfTravel, norm);

            if (thumbRect != null)
            {
                thumbRect.anchorMin = thumbRect.anchorMax = new Vector2(0.5f, 0.5f);
                thumbRect.pivot = new Vector2(0.5f, 0.5f);
                thumbRect.anchoredPosition = new Vector2(0f, thumbCenteredY);
            }

            if (fillRect != null)
            {
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(1f, norm);
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
            }

            if (readoutLabel != null)
            {
                string fmt = coordinator != null ? coordinator.Text.arHud.zoomReadoutFormat : "{0:0.0}×";
                readoutLabel.text = UITextCatalog.SafeFormat(fmt, clamped);
            }
        }

        private void ResetFabPositions()
        {
            if (partsFabRect != null)
                partsFabRect.anchoredPosition = new Vector2(0f, FabRestOffsetY);
            if (conditionsFabRect != null)
                conditionsFabRect.anchoredPosition = new Vector2(0f, -FabRestOffsetY);
        }

        private Camera ResolveEventCamera(PointerEventData eventData = null)
        {
            if (eventData != null && eventData.pressEventCamera != null)
                return eventData.pressEventCamera;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return canvas.worldCamera;
        }

    }
}