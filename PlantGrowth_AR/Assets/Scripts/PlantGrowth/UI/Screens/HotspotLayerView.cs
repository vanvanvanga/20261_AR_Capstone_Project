using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Projects 5 growth-gated anatomical hotspot pins over the 3D seedling (with deterministic Edit Mode
    /// fallback positions), manages the left-anchored PinCalloutCard, and defers the 5/5 Celebration until
    /// the last callout closes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HotspotLayerView : MonoBehaviour
    {
        public static readonly string[] PartIds =
        {
            "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons"
        };

        public static readonly Color32[] PartColors =
        {
            new(245, 158, 11, 255),  // SeedCoat #F59E0B
            new(184, 83, 30, 255),   // Root #B8531E
            new(143, 79, 32, 255),   // LateralRoots #8F4F20
            new(43, 122, 158, 255),  // Hypocotyl #2B7A9E
            new(74, 124, 56, 255)    // Cotyledons #4A7C38
        };

        private static readonly Vector2[] FallbackNormalizedPos =
        {
            new(0.46f, 0.56f), // SeedCoat
            new(0.43f, 0.31f), // Root
            new(0.58f, 0.36f), // LateralRoots
            new(0.50f, 0.64f), // Hypocotyl
            new(0.54f, 0.78f)  // Cotyledons
        };

        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private PlantARViewportController viewportController;
        [SerializeField] private OutsideTapDismissController outsideDismiss;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform pinsStageRect;
        [SerializeField] private UIHotspotPin[] pins = new UIHotspotPin[5];

        [Header("Pin Callout Card")]
        [SerializeField] private GameObject calloutCard;
        [SerializeField] private RectTransform calloutRect;
        [SerializeField] private CanvasGroup calloutGroup;
        [SerializeField] private TMP_Text calloutTitleLabel;
        [SerializeField] private TMP_Text calloutBodyLabel;
        [SerializeField] private Button calloutCloseButton;

        private string selectedPartId;
        private PlantGrowthController cachedPlant;
        private GrowthTimeline cachedTimeline;
        private GrowthAxis cachedAxis;
        private GrowthCanopy cachedCanopy;
        private Canvas cachedCanvas;
        private Camera uiCamera;
        private Camera cachedWorldCamera;
        private bool[] pinEligible = Array.Empty<bool>();
        private Coroutine calloutAnim;
        private RectTransform calloutOverlayHost;
        private bool ownsCalloutOverlayHost;

        // We're getting freaky on a Friday night no?

        public string SelectedPartId => selectedPartId;
        public GameObject CalloutCard => calloutCard;
        public Button CalloutCloseButton => calloutCloseButton;

        public void Wire(
    PlantARHudCoordinator hudCoordinator,
    PlantARViewportController viewport,
    OutsideTapDismissController dismissController,
    GameObject layerRoot,
    RectTransform stageRect,
    UIHotspotPin[] pinInstances,
    GameObject card,
    RectTransform cardRect,
    CanvasGroup cardGroup,
    TMP_Text titleLabel,
    TMP_Text bodyLabel,
    Button closeBtn)
        {
            coordinator = hudCoordinator;
            viewportController = viewport;
            outsideDismiss = dismissController;
            root = layerRoot;
            pinsStageRect = stageRect;
            pins = pinInstances ?? Array.Empty<UIHotspotPin>();
            calloutCard = card;
            calloutRect = cardRect;
            calloutGroup = cardGroup;
            calloutTitleLabel = titleLabel;
            calloutBodyLabel = bodyLabel;
            calloutCloseButton = closeBtn;
        }

        public void BindRuntimeServices(
            PlantARHudCoordinator hudCoordinator,
            PlantARViewportController viewport,
            OutsideTapDismissController dismissController = null)
        {
            coordinator = hudCoordinator;
            viewportController = viewport;
            outsideDismiss = dismissController;
        }

        private void Awake()
        {
            if (calloutCard != null)
                calloutCard.SetActive(false);
            EnsureCalloutLayerAboveActiveHud();
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
            if (viewportController != null)
                viewportController.EmptyViewportTapped += CloseCallout;
            if (outsideDismiss != null && calloutRect != null)
                outsideDismiss.Register(calloutRect, () => calloutCard != null && calloutCard.activeSelf, OnOutsideTap);
            calloutCloseButton?.onClick.AddListener(CloseCallout);

            for (int i = 0; i < pins.Length; i++)
            {
                UIHotspotPin pin = pins[i];
                if (pin == null || pin.Button == null) continue;
                string capturedId = pin.PartId;
                pin.Button.onClick.AddListener(() => OnPinClicked(capturedId));
            }
            if (Application.isPlaying)
                Application.onBeforeRender += OnBeforeRenderUpdatePins;
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
            if (viewportController != null)
                viewportController.EmptyViewportTapped -= CloseCallout;
            if (outsideDismiss != null && calloutRect != null)
                outsideDismiss.Unregister(calloutRect);

            Application.onBeforeRender -= OnBeforeRenderUpdatePins;
            calloutCloseButton?.onClick.RemoveListener(CloseCallout);

            for (int i = 0; i < pins.Length; i++)
                pins[i]?.Button?.onClick.RemoveAllListeners();

            if (calloutAnim != null)
            {
                StopCoroutine(calloutAnim);
                calloutAnim = null;
            }
            selectedPartId = null;
            if (calloutCard != null) calloutCard.SetActive(false);
        }

        private void OnDestroy()
        {
            if (ownsCalloutOverlayHost && calloutOverlayHost != null)
                Destroy(calloutOverlayHost.gameObject);
        }

        private void LateUpdate()
        {
            if (root == null || !root.activeInHierarchy || coordinator == null)
                return;
            PositionPins(coordinator.CurrentSnapshot);
        }

        private void OnBeforeRenderUpdatePins()
        {
            if (!Application.isPlaying || root == null || !root.activeInHierarchy || coordinator == null)
                return;
            PositionPins(coordinator.CurrentSnapshot);
        }

        public void SelectPinForPreview(string partId) => OnPinClicked(partId);

        public void CloseCallout()
        {
            if (string.IsNullOrEmpty(selectedPartId) && (calloutCard == null || !calloutCard.activeSelf))
                return;

            selectedPartId = null;
            if (calloutAnim != null)
                StopCoroutine(calloutAnim);
            if (calloutCard != null)
                calloutCard.SetActive(false);

            if (coordinator != null)
            {
                RefreshPins(coordinator.CurrentSnapshot);
                // Spec rule: trigger 5/5 Celebration strictly AFTER the last callout closes.
                coordinator.FlushPendingPartsCelebration();
            }
        }

        private void OnOutsideTap()
        {
            if (calloutCard == null || !calloutCard.activeSelf)
                return;

            // Ignore taps directly on an active hotspot pin so switching pins (or tapping the selected pin) stays seamless.
            if (UnityEngine.InputSystem.Pointer.current != null)
            {
                Vector2 pos = UnityEngine.InputSystem.Pointer.current.position.ReadValue();
                Camera cam = ResolveEventCamera();
                for (int i = 0; i < pins.Length; i++)
                {
                    UIHotspotPin pin = pins[i];
                    if (pin == null || !pin.gameObject.activeInHierarchy) continue;
                    if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pin.transform, pos, cam))
                        return;
                }
            }

            CloseCallout();
        }

        private Camera ResolveEventCamera()
        {
            if (cachedCanvas == null)
                cachedCanvas = GetComponentInParent<Canvas>();
            if (cachedCanvas == null || cachedCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            uiCamera = cachedCanvas.worldCamera;
            return uiCamera;
        }

        private Camera ResolveWorldCamera()
        {
            if (cachedWorldCamera != null && cachedWorldCamera.isActiveAndEnabled)
                return cachedWorldCamera;

            cachedWorldCamera = Camera.main;
            if (cachedWorldCamera == null)
                cachedWorldCamera = FindAnyObjectByType<Camera>();
            return cachedWorldCamera;
        }

        private void RefreshPlantCache(PlantGrowthController activePlant)
        {
            if (cachedPlant == activePlant && (activePlant == null || (cachedAxis != null && cachedTimeline != null)))
                return;

            cachedPlant = activePlant;
            cachedTimeline = cachedPlant != null ? cachedPlant.GetComponentInChildren<GrowthTimeline>(true) : null;
            cachedAxis = cachedPlant != null ? cachedPlant.GetComponentInChildren<GrowthAxis>(true) : null;
            cachedCanopy = cachedPlant != null ? cachedPlant.GetComponentInChildren<GrowthCanopy>(true) : null;
        }

        private void OnPinClicked(string partId)
        {
            if (selectedPartId == partId && calloutCard != null && calloutCard.activeSelf)
            {
                CloseCallout();
                return;
            }

            if (coordinator == null || string.IsNullOrEmpty(partId))
                return;

            selectedPartId = partId;
            coordinator.ExplorePart(partId);
            PlantARHudSnapshot snapshot = coordinator.CurrentSnapshot;
            RefreshPins(snapshot);
            ShowCallout(partId, snapshot);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool visible = snapshot.ActiveTab == AppTab.ARLab &&
                           snapshot.HasPlant &&
                           snapshot.IsTracking &&
                           snapshot.SystemState != SystemSubState.TrackingLost &&
                           !snapshot.ShowBlockingSystemScrim &&
                           snapshot.HotspotsVisible &&
                           snapshot.ActiveSheet == HudSheet.None;

            if (root != null && root.activeSelf != visible)
                root.SetActive(visible);

            if (!visible)
            {
                CloseCallout();
                return;
            }

            if (cachedPlant != snapshot.ActivePlant)
            {
                cachedPlant = snapshot.ActivePlant;
                cachedAxis = cachedPlant != null ? cachedPlant.GetComponentInChildren<GrowthAxis>(true) : null;
                cachedCanopy = cachedPlant != null ? cachedPlant.GetComponentInChildren<GrowthCanopy>(true) : null;
            }

            RefreshPlantCache(snapshot.ActivePlant);
            RefreshPins(snapshot);
            PositionPins(snapshot);
        }

        private void RefreshPins(PlantARHudSnapshot snapshot)
        {
            if (coordinator == null)
                return;

            if (pinEligible.Length != pins.Length)
                pinEligible = new bool[pins.Length];

            UITheme theme = coordinator.Theme;
            PlayerProgressStore progress = coordinator.Progress;
            bool earlyRoot = snapshot.StageIndex <= 2;

            for (int i = 0; i < pins.Length; i++)
            {
                UIHotspotPin pin = pins[i];
                if (pin == null) continue;

                bool show = IsPartVisibleAtGrowth(pin.PartId, snapshot);
                pinEligible[i] = show;
                if (pin.gameObject.activeSelf != show)
                    pin.gameObject.SetActive(show);

                if (!show) continue;
                bool discovered = progress != null && progress.IsPartExplored(pin.PartId);
                bool selected = pin.PartId == selectedPartId;
                string label = coordinator.Text.GetPartName(pin.PartId, earlyRoot && pin.PartId == "Root");
                pin.SetState(discovered, selected, label, theme);
            }
        }

        private void PositionPins(PlantARHudSnapshot snapshot)
        {
            if (pinsStageRect == null)
                return;

            if (pinEligible.Length != pins.Length)
                RefreshPins(snapshot);

            RefreshPlantCache(snapshot.ActivePlant);

            Camera worldCam = Application.isPlaying ? ResolveWorldCamera() : null;
            Camera eventCam = ResolveEventCamera();
            bool useLiveProjection = Application.isPlaying && worldCam != null && cachedAxis != null;

            Rect stage = pinsStageRect.rect;
            float zoom = Mathf.Clamp(snapshot.ZoomScale, 1f, 3f);
            const float offscreenMarginPx = 80f;

            for (int i = 0; i < pins.Length; i++)
            {
                UIHotspotPin pin = pins[i];
                if (pin == null) continue;

                bool eligible = i < pinEligible.Length && pinEligible[i];
                if (!eligible)
                {
                    if (pin.gameObject.activeSelf)
                        pin.gameObject.SetActive(false);
                    continue;
                }

                if (useLiveProjection)
                {
                    bool visible = TryProjectPart(pin.PartId, worldCam, out Vector3 screenPt) &&
                                   screenPt.x >= -offscreenMarginPx && screenPt.x <= Screen.width + offscreenMarginPx &&
                                   screenPt.y >= -offscreenMarginPx && screenPt.y <= Screen.height + offscreenMarginPx;

                    if (pin.gameObject.activeSelf != visible)
                        pin.gameObject.SetActive(visible);

                    if (!visible)
                        continue;

                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(pinsStageRect, screenPt, eventCam, out Vector2 localPos))
                        ((RectTransform)pin.transform).anchoredPosition = localPos;
                }
                else
                {
                    if (!pin.gameObject.activeSelf)
                        pin.gameObject.SetActive(true);

                    // Deterministic zoom-aware fallback inside the specimen stage for Edit Mode & no-camera runs.
                    Vector2 norm = i < FallbackNormalizedPos.Length ? FallbackNormalizedPos[i] : new Vector2(0.5f, 0.5f);
                    Vector2 centered = (norm - new Vector2(0.5f, 0.5f)) * Mathf.Lerp(1f, 1.38f, (zoom - 1f) * 0.5f);
                    ((RectTransform)pin.transform).anchoredPosition = new Vector2(centered.x * stage.width, centered.y * stage.height);
                }
            }
        }

        private bool TryProjectPart(string partId, Camera worldCam, out Vector3 screenPt)
        {
            Vector3 worldPos;
            switch (partId)
            {
                case "SeedCoat":
                    if (cachedTimeline != null && cachedTimeline.TryGetSeedWorldPosition(out worldPos))
                        break;
                    if (cachedCanopy != null && cachedCanopy.TryGetSeedCoatPeelWorldPosition(out worldPos))
                        break;
                    worldPos = cachedAxis.transform.TransformPoint(cachedAxis.CrownPosition);
                    break;

                case "Root":
                    worldPos = cachedAxis.transform.TransformPoint(cachedAxis.PrimaryRootMidPosition);
                    break;

                case "LateralRoots":
                    worldPos = cachedAxis.transform.TransformPoint(cachedAxis.LateralRootMidPosition);
                    break;

                case "Hypocotyl":
                    worldPos = cachedAxis.transform.TransformPoint(cachedAxis.HypocotylMidPosition);
                    break;

                case "Cotyledons":
                    if (cachedCanopy != null && cachedCanopy.TryGetCotyledonsWorldPosition(out worldPos))
                        break;
                    worldPos = cachedAxis.transform.TransformPoint(cachedAxis.CrownPosition);
                    break;

                default:
                    worldPos = cachedAxis.transform.TransformPoint(cachedAxis.JunctionPosition);
                    break;
            }

            screenPt = worldCam.WorldToScreenPoint(worldPos);
            return screenPt.z > 0.01f;
        }

        private bool IsPartVisibleAtGrowth(string partId, PlantARHudSnapshot snapshot)
        {
            float p = snapshot.GrowthProgress;
            return partId switch
            {
                "SeedCoat" => true,
                "Root" => p >= 0.167f,
                "LateralRoots" => p >= 0.41f || (cachedAxis != null && cachedAxis.VisibleLateralRoots > 0),
                "Hypocotyl" => p >= 0.67f,
                "Cotyledons" => p >= 0.78f,
                _ => false
            };
        }

        private void ShowCallout(string partId, PlantARHudSnapshot snapshot)
        {
            if (calloutCard == null || coordinator == null)
                return;

            EnsureCalloutLayerAboveActiveHud();

            bool earlyRoot = snapshot.StageIndex <= 2 && partId == "Root";
            if (calloutTitleLabel != null)
                calloutTitleLabel.text = coordinator.Text.GetPartName(partId, earlyRoot);
            if (calloutBodyLabel != null)
                calloutBodyLabel.text = coordinator.Text.GetPartDescription(partId);

            if (calloutRect != null)
            {
                // Keep left-anchored callout cleanly between top HUD bar and bottom dock.
                int idx = Array.IndexOf(PartIds, partId);
                float t = idx >= 0 ? idx / 4f : 0.5f;
                float clampedY = Mathf.Lerp(-120f, 220f, t);
                calloutRect.anchoredPosition = new Vector2(44f, clampedY);
                calloutRect.pivot = new Vector2(0f, 0.5f);
            }

            if (calloutAnim != null)
                StopCoroutine(calloutAnim);

            calloutCard.SetActive(true);
            if (Application.isPlaying && isActiveAndEnabled)
                calloutAnim = UITransitionHelper.PopIn(this, calloutRect, calloutGroup, 0.92f, 0.20f);
            else
            {
                if (calloutGroup != null) calloutGroup.alpha = 1f;
                if (calloutRect != null) calloutRect.localScale = Vector3.one;
            }
        }

        private void EnsureCalloutLayerAboveActiveHud()
        {
            if (!Application.isPlaying || calloutCard == null)
                return;

            Transform safeArea = transform.parent;
            if (safeArea == null)
                return;

            if (calloutOverlayHost == null)
            {
                Transform existing = safeArea.Find("HotspotCalloutOverlay");
                if (existing is RectTransform existingRt)
                {
                    calloutOverlayHost = existingRt;
                }
                else
                {
                    var hostObj = new GameObject("HotspotCalloutOverlay", typeof(RectTransform));
                    hostObj.transform.SetParent(safeArea, false);
                    calloutOverlayHost = hostObj.GetComponent<RectTransform>();
                    calloutOverlayHost.anchorMin = Vector2.zero;
                    calloutOverlayHost.anchorMax = Vector2.one;
                    calloutOverlayHost.pivot = new Vector2(0.5f, 0.5f);
                    calloutOverlayHost.offsetMin = Vector2.zero;
                    calloutOverlayHost.offsetMax = Vector2.zero;
                    ownsCalloutOverlayHost = true;
                }
            }

            ActiveARHudView activeHudView = safeArea.GetComponentInChildren<ActiveARHudView>(true);
            Transform activeHud = activeHudView != null && activeHudView.transform.parent == safeArea
                ? activeHudView.transform
                : safeArea.Find("Screen_ActiveARHud");

            if (activeHud != null)
            {
                int activeIdx = activeHud.GetSiblingIndex();
                int currentIdx = calloutOverlayHost.GetSiblingIndex();
                int targetIdx = currentIdx < activeIdx ? activeIdx : activeIdx + 1;
                if (currentIdx != targetIdx)
                    calloutOverlayHost.SetSiblingIndex(targetIdx);
            }

            if (calloutCard.transform.parent != calloutOverlayHost)
                calloutCard.transform.SetParent(calloutOverlayHost, false);
            calloutCard.transform.SetAsLastSibling();
        }
    }
}