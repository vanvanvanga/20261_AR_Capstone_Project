# UI Remake Tutorial — Phase 3: Active AR Workspace (`View 2`), Hotspots, & 3 FAB Popovers (`Views 3–5`)

> [!NOTE]
> **Prerequisites:** Phase 0, Phase 1, and Phase 2 complete ([UI_REMAKE_PHASE0_1_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE0_1_TUTORIAL.md), [UI_REMAKE_PHASE2_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE2_TUTORIAL.md)), with `PlantGrowth → UI → Phase 2 - Build and Verify Gate` passing and all 4 Phase 2 prefabs present in `Assets/Prefabs/UI/PlantGrowth/Screens/`.  
> **Target Specs:** [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md) (`Views 2–5`), [UI_ANIMATIONS.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_ANIMATIONS.md) · **Master Plan:** [UI_REMAKE_PLAN.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PLAN.md).

---

## Phase 3 Deliverables Checklist (Must Pass Before Starting Phase 4)

- [ ] **D3.1 Extended [UIKitBuilder.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/Builders/UIKitBuilder.cs):** Adds 4 reusable factory methods (`CreateBorderlessIconButton`, `AttachBadgePill`, `AttachAttentionRing`, `CreateRightPointerTriangle`) preserving existing `UIButtonVisual` and `UIAttentionRing` contracts without altering Core button code.
- [ ] **D3.2 Reusable Discrete Notched Slider:** `Assets/Scripts/PlantGrowth/UI/Core/UIDiscreteNotchSlider.cs` — discrete tap/drag horizontal slider (`Water 0..2`, `Light 0..1`) with snapping fill bar, notch ticks, and `102×102` icon thumb.
- [ ] **D3.3 Active AR Workspace (`View 2`) & Stationary-Thumb Zoom Drawer (`View 4`):** `ZoomSliderDrawerView.cs` + `ActiveARHudView.cs` + `Screen_ActiveARHud.prefab`:
  - Top bar: Ivory `ArTopStatusPill` (`Marker detected` + pulsing Moss dot vs `Marker not detected` + Honey Gold dot) + Honey Help FAB (`HelpBtn`).
  - Non-blocking `TrackingLostReticleBanner`: centered Chestnut framing reticle + Honey warning card (`"Marker lost — align card to resume"`), `raycastTarget = false` on all graphics, dimming **only** `PlaybackAndSaveCard` (`CanvasGroup.alpha = 0.40f`, `blocksRaycasts = false`). Never enables a blocking scrim, keeping `HelpBtn` and `BottomTabBar` clickable.
  - Right FAB column (`FabColumnAnchor`): `PartsFab` (`148×148`, Moss Wash idle / Moss open, `SoftLocked` while playing, badge turning Chestnut + `✓` at `5/5`, `UIAttentionRing` pulsing at `0/5`), `ZoomFab` (`148×148`, Slate-Blue tint, expands stationary-thumb `ZoomInplaceTrack` `162×530 uPx` with `3.0×`/`1.0×` bounds, bottom-anchored fill, draggable `148×148` thumb stationary at `y = 0` on open while `Parts`/`Conditions` FABs shift outward symmetrically, Dark Roast + Caramel-bordered live `ZoomReadoutBadge`, closes on thumb tap or outside tap), `ConditionsFab` (`148×148`, Sienna tint idle / Sienna open, `SoftLocked` while playing).
  - Bottom dock (`BottomDockAboveTabBar` via `UIScaleRole.BottomDockAboveTabBar`): default-expanded `NarrationAccordionCard` (Water + Light glyphs, `"Day X · Stage Title"` expanded / `"Day X"` collapsed, chevron `0°↔180°`, measured stage body) + **one unified `PlaybackAndSaveCard`** housing strictly inside its `Face`: `PlaybackRow` (`PlayPauseBtn` `102×102`, continuous `TimelineScrubber` `0..1` + `"Day"` + notches `0..4`, `SpeedBtn` `0.5×→1×→2×`), conditional `SaveReadyPrompt` (strictly `Day 5 && !CurrentComboSaved && !Playing && !TrackingLost`), and `SaveBar` (`ReplayBtn` far-left with `0.48s` CCW spin, centered `GalleryBtn + badge` / rounded `12px` (`44 uPx`) `SaveShutterBtn` `162×162` + `UIAttentionRing` + `✓` badge when saved / borderless `ToggleHotspotsBtn` constant Slate-Blue).
  - Live `ScreenCapture` Snap-to-Gallery choreography: Warm Ivory `0.16s` `FlashOut` + `0.50s` `FlyRectToTarget` into `GalleryBtn` (holding displayed Gallery count until landing), then `CatchBump` (`0.34s`) + `BadgePop` (`0.36s`), `"Condition Saved (X/6)"` toast, and `6/6` Celebration trigger, with clean `ClearSnapAnim()` cancellation on disable or sheet switch.
- [ ] **D3.4 3D Anatomical Hotspots (`View 2` Overlay):** `UIHotspotPin.cs` + `UI_HotspotPin.prefab` + `HotspotLayerView.cs` + `Screen_HotspotLayer.prefab` — 5 growth-gated anatomical pins projected from `GrowthAxis` / `GrowthCanopy` (with deterministic Edit Mode / no-camera fallback), scaling `1.25×` when selected, ring stroke `#3B2A1E → #4A7C38`, left-anchored `PinCalloutCard` (`706 uPx` wide), delaying `5/5` Celebration (`coordinator.FlushPendingPartsCelebration()`) strictly until the callout closes.
- [ ] **D3.5 Parts Collection Popover (`View 3`):** `PartsSheetView.cs` + `Screen_PartsSheet.prefab` — right-anchored `824 uPx` card with `PartsTriangleConnector`, `"Parts (X/5)"` header, raycastable `ScrollRect`, 5 dynamic rows toggling between discovered `UIAccordionItem` and undiscovered `UIDashedRoundedBorder` (`"Undiscovered Part"`), wired with `OutsideTapDismissController` (no blocking backdrop; ignores clicks inside `PartsFab` so toggling stays clean).
- [ ] **D3.6 Environment Conditions Popover (`View 5`):** `ConditionsSheetView.cs` + `Screen_ConditionsSheet.prefab` — right-anchored `824 uPx` card with `ConditionsTriangleConnector`, `"Conditions"` + `"Changing conditions resets the timeline to Day 0"` notice, notched `Water` (`0..2`) & `Light` (`0..1`) `UIDiscreteNotchSlider`s, `Cancel` (restoring pre-open Water & Light snapshot) & `Done`, wired with `OutsideTapDismissController` (outside tap auto-commits & passes through; ignores clicks inside `ConditionsFab`).
- [ ] **D3.7 Root Canvas & Scene Integration:** Reassembles `PlantARHudCanvas.prefab` in exact sibling z-order inside `SafeArea`: `Screen_ScanOverlay` → `Screen_HotspotLayer` → `Screen_ActiveARHud` → `Screen_PartsSheet` → `Screen_ConditionsSheet` → `Widget_BottomTabBar` → `Screen_Help` → `Widget_ToastOverlay`, and updates [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) (saving cleanly with only `ScanOverlay` active at startup).
- [ ] **D3.8 Phase 3 Verification Gate Passed:** Running `PlantGrowth → UI → Phase 3 - Build and Verify Gate` logs `[Phase3 Gate] PASS` with **0** Console errors, passes all containment, raycast, non-blocking scrim, outside-tap pass-through, `Cancel` revert, and delayed `5/5` Celebration checks, and saves **8** verified `1280×2772` PNGs in `Tools/VerificationCaptures/`.
- [ ] **D3.9 Live Play Mode Smoke Test:** All interactive AR Workspace, Hotspot, Zoom, Parts, Conditions, Snap-to-Gallery, and TrackingLost behaviors verified live in Play Mode.

---

## Step 3.1 — Extend `UIKitBuilder.cs` with 4 Reusable Phase 3 Helpers

Open [UIKitBuilder.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/Builders/UIKitBuilder.cs) and paste these 4 methods right above `AttachScaled(...)`:

```csharp
    public static UIButtonVisual CreateBorderlessIconButton(
        string name, Transform parent, UITheme theme, Sprite iconSprite, Color iconColor,
        float hitSize = 118f, float iconSize = 68f)
    {
        float safeHit = Mathf.Max(theme.minTouchTarget, hitSize);
        GameObject root = CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(safeHit, safeHit);

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;

        var le = root.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = safeHit;
        le.minHeight = le.preferredHeight = safeHit;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;

        GameObject faceObj = CreateChild("Face", root.transform, typeof(RectTransform));
        RectTransform faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect);

        GameObject iconObj = CreateChild("Icon", faceObj.transform, typeof(Image));
        var iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        var iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.preserveAspect = true;
        iconImg.color = iconColor;
        iconImg.raycastTarget = false;

        Button button = root.GetComponent<Button>();
        ConfigureNoNavButton(button, hitImg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(button, null, null, iconImg, null, null, null, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(Color.clear, iconColor, Color.clear, iconColor, Color.clear);
        visual.ConfigureDisabledColors(Color.clear, theme.disabledInk);
        visual.WireSticker(faceRect, null, UIButtonVisual.PressStyle.BorderlessTap, null);
        return visual;
    }

    public static RectTransform AttachBadgePill(
        UIButtonVisual visual, UITheme theme, UIScaleConfig scale,
        Color pillColor, Color inkColor, float offsetX = -10f, float offsetY = -10f)
    {
        GameObject badge = CreateChild("BadgePill", visual.transform, typeof(Image), typeof(LayoutElement));
        badge.GetComponent<LayoutElement>().ignoreLayout = true;
        var rect = badge.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(offsetX, offsetY);
        rect.sizeDelta = new Vector2(58f, 52f);

        var bg = badge.GetComponent<Image>();
        bg.sprite = theme.pillSprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 2.4f;
        bg.color = pillColor;
        bg.raycastTarget = false;

        GameObject border = CreateChild("Border", badge.transform, typeof(Image));
        StretchFull(border.GetComponent<RectTransform>());
        var bImg = border.GetComponent<Image>();
        bImg.sprite = theme.pillSprite;
        bImg.type = Image.Type.Sliced;
        bImg.pixelsPerUnitMultiplier = 2.4f;
        bImg.color = Color.clear;
        bImg.raycastTarget = false;

        TMP_Text countLabel = CreateLabel("Count", badge.transform, theme.fontBold, theme.microSize, inkColor, TextAlignmentOptions.Center, "0", false, scale, theme);
        StretchFull(countLabel.rectTransform, 4f, 0f, 4f, 0f);

        GameObject checkObj = CreateChild("CheckGlyph", badge.transform, typeof(Image));
        var checkRect = checkObj.GetComponent<RectTransform>();
        checkRect.anchorMin = checkRect.anchorMax = new Vector2(0.5f, 0.5f);
        checkRect.sizeDelta = new Vector2(30f, 30f);
        var checkImg = checkObj.GetComponent<Image>();
        checkImg.sprite = theme.iconCheck;
        checkImg.preserveAspect = true;
        checkImg.color = inkColor;
        checkImg.raycastTarget = false;
        checkObj.SetActive(false);

        badge.SetActive(false);

        // Re-wire UIButtonVisual while keeping all existing references intact.
        visual.Wire(
            visual.Button,
            visual.Background,
            visual.Border,
            visual.Icon,
            visual.Label,
            badge,
            countLabel,
            visual.CanvasGroup);
        return rect;
    }

    public static UIAttentionRing AttachAttentionRing(UIButtonVisual visual, UITheme theme, Color ringColor)
    {
        GameObject ringObj = CreateChild("AttentionRing", visual.transform, typeof(Image), typeof(LayoutElement), typeof(UIAttentionRing));
        ringObj.transform.SetAsFirstSibling();
        ringObj.GetComponent<LayoutElement>().ignoreLayout = true;

        var ringRect = ringObj.GetComponent<RectTransform>();
        StretchFull(ringRect);

        var ringImg = ringObj.GetComponent<Image>();
        ringImg.sprite = theme.cardOutlineSprite;
        ringImg.type = Image.Type.Sliced;
        Color initial = ringColor;
        initial.a = 0f;
        ringImg.color = initial;
        ringImg.raycastTarget = false;

        var attention = ringObj.GetComponent<UIAttentionRing>();
        attention.Wire(ringRect, ringImg);
        return attention;
    }

    public static GameObject CreateRightPointerTriangle(
        string name, Transform parent, UITheme theme, Color fillColor, Color borderColor,
        Vector2 anchor, Vector2 anchoredPos, float size = 44f)
    {
        GameObject holder = CreateChild(name, parent, typeof(RectTransform), typeof(LayoutElement));
        holder.GetComponent<LayoutElement>().ignoreLayout = true;
        var hRect = holder.GetComponent<RectTransform>();
        hRect.anchorMin = hRect.anchorMax = anchor;
        hRect.pivot = new Vector2(0f, 0.5f);
        hRect.anchoredPosition = anchoredPos;
        hRect.sizeDelta = new Vector2(size, size);

        GameObject outlineObj = CreateChild("Outline", holder.transform, typeof(Image));
        var oRect = outlineObj.GetComponent<RectTransform>();
        StretchFull(oRect);
        var oImg = outlineObj.GetComponent<Image>();
        oImg.sprite = theme.triangleRightSprite;
        oImg.preserveAspect = true;
        oImg.color = borderColor;
        oImg.raycastTarget = false;

        GameObject fillObj = CreateChild("Fill", holder.transform, typeof(Image));
        var fRect = fillObj.GetComponent<RectTransform>();
        StretchFull(fRect, 0f, 4f, 6f, 4f);
        fRect.anchoredPosition = new Vector2(-4f, 0f);
        var fImg = fillObj.GetComponent<Image>();
        fImg.sprite = theme.triangleRightSprite;
        fImg.preserveAspect = true;
        fImg.color = fillColor;
        fImg.raycastTarget = false;
        return holder;
    }
```

---

## Step 3.2 — Create `UIDiscreteNotchSlider.cs`

Create `Assets/Scripts/PlantGrowth/UI/Core/UIDiscreteNotchSlider.cs`:

```csharp
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Reusable discrete horizontal notched slider (Water 0..2, Light 0..1) supporting tap and drag snapping
    /// with per-step icon and color updates inside an accessible >= 96 uPx hit box.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIDiscreteNotchSlider : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [SerializeField] private RectTransform trackRect;
        [SerializeField] private RectTransform fillRect;
        [SerializeField] private Image fillImage;
        [SerializeField] private RectTransform thumbRect;
        [SerializeField] private Image thumbIcon;
        [SerializeField, Min(2)] private int notchCount = 3;
        [SerializeField] private int currentIndex;
        [SerializeField] private Sprite[] stepIcons;
        [SerializeField] private Color[] stepIconColors;

        private Canvas parentCanvas;

        public int CurrentIndex => currentIndex;
        public int NotchCount => notchCount;
        public event Action<int> ValueChanged;

        public void Wire(
            RectTransform track,
            RectTransform fill,
            Image fillGraphic,
            RectTransform thumb,
            Image icon,
            int steps)
        {
            trackRect = track;
            fillRect = fill;
            fillImage = fillGraphic;
            thumbRect = thumb;
            thumbIcon = icon;
            notchCount = Mathf.Max(2, steps);
            currentIndex = Mathf.Clamp(currentIndex, 0, notchCount - 1);
            ApplyVisuals();
        }

        public void ConfigureVisuals(Color trackFillColor, Sprite[] iconsPerStep, Color[] colorsPerStep)
        {
            if (fillImage != null)
                fillImage.color = trackFillColor;
            stepIcons = iconsPerStep;
            stepIconColors = colorsPerStep;
            ApplyVisuals();
        }

        public void SetValueWithoutNotify(int index)
        {
            currentIndex = Mathf.Clamp(index, 0, notchCount - 1);
            ApplyVisuals();
        }

        public void SetIndex(int index, bool notify = true)
        {
            int clamped = Mathf.Clamp(index, 0, notchCount - 1);
            if (clamped == currentIndex)
            {
                ApplyVisuals();
                return;
            }

            currentIndex = clamped;
            ApplyVisuals();
            if (notify)
                ValueChanged?.Invoke(currentIndex);
        }

        private void Awake()
        {
            parentCanvas = GetComponentInParent<Canvas>();
            ApplyVisuals();
        }

        public void OnPointerDown(PointerEventData eventData) => UpdateFromPointer(eventData);

        public void OnDrag(PointerEventData eventData) => UpdateFromPointer(eventData);

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (trackRect == null || eventData == null)
                return;

            Camera cam = ResolveEventCamera(eventData);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(trackRect, eventData.position, cam, out Vector2 local))
                return;

            Rect r = trackRect.rect;
            if (r.width <= 1f)
                return;

            float norm = Mathf.Clamp01((local.x - r.xMin) / r.width);
            int snapped = Mathf.RoundToInt(norm * (notchCount - 1));
            SetIndex(snapped, notify: true);
        }

        private Camera ResolveEventCamera(PointerEventData eventData)
        {
            if (eventData.pressEventCamera != null)
                return eventData.pressEventCamera;
            if (parentCanvas == null)
                parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null || parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return parentCanvas.worldCamera;
        }

        private void ApplyVisuals()
        {
            float t = notchCount <= 1 ? 0f : currentIndex / (float)(notchCount - 1);

            if (fillRect != null)
            {
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(t, 1f);
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
            }

            if (thumbRect != null)
            {
                thumbRect.anchorMin = new Vector2(t, 0.5f);
                thumbRect.anchorMax = new Vector2(t, 0.5f);
                thumbRect.pivot = new Vector2(0.5f, 0.5f);
                thumbRect.anchoredPosition = Vector2.zero;
            }

            if (thumbIcon != null && stepIcons != null && currentIndex >= 0 && currentIndex < stepIcons.Length)
            {
                thumbIcon.sprite = stepIcons[currentIndex];
                if (stepIconColors != null && currentIndex < stepIconColors.Length)
                    thumbIcon.color = stepIconColors[currentIndex];
            }
        }
    }
}
```

---

## Step 3.3 — Create `ZoomSliderDrawerView.cs` (`View 4`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/ZoomSliderDrawerView.cs`:

```csharp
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
        public const float TrackHeight = 530f;
        public const float HalfTrack = TrackHeight * 0.5f;   // 265 uPx
        public const float HalfTravel = 117f;                // Leaves 74 thumb radius + 74 label strip at both ends
        public const float FabRestOffsetY = 176f;            // ±48 cssPx -> ±176 uPx
        public const float FabClearanceFromEdge = 102f;      // 74 FAB half + 28 gap
        private const float TapDragThresholdPx = 14f;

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
                CloseDrawer(animate: true);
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

        /// <summary>Handles vertical dragging and tap-to-close on ZoomInplaceTrack.</summary>
        public sealed class ZoomTrackDragHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            private ZoomSliderDrawerView owner;
            private Vector2 downPos;
            private bool dragged;

            public void Bind(ZoomSliderDrawerView drawer) => owner = drawer;

            public void OnPointerDown(PointerEventData eventData)
            {
                downPos = eventData.position;
                dragged = false;
            }

            public void OnDrag(PointerEventData eventData)
            {
                if (!dragged && (eventData.position - downPos).sqrMagnitude >= TapDragThresholdPx * TapDragThresholdPx)
                    dragged = true;
                if (dragged)
                    owner?.HandleTrackPointerUpdate(eventData);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                owner?.HandleTrackTapRelease(dragged);
            }
        }
    }
}
```

---

## Step 3.4 — Create `ActiveARHudView.cs` (`View 2`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/ActiveARHudView.cs`:

```csharp
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Active AR Workspace (View 2): top status pill + Help FAB, non-blocking TrackingLostReticleBanner,
    /// right FAB column (Parts, Zoom, Conditions), default-expanded NarrationAccordionCard, unified
    /// PlaybackAndSaveCard (PlaybackRow + SaveReadyPrompt + SaveBar), and Snap-to-Gallery choreography.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActiveARHudView : MonoBehaviour
    {
        [Header("Core & Visibility")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private ZoomSliderDrawerView zoomDrawer;

        [Header("Top Bar")]
        [SerializeField] private Image statusDot;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private UIButtonVisual helpButton;

        [Header("Non-Blocking Tracking Lost Banner")]
        [SerializeField] private GameObject trackingLostBanner;
        [SerializeField] private TMP_Text trackingLostLabel;

        [Header("Right FAB Column")]
        [SerializeField] private UIButtonVisual partsFab;
        [SerializeField] private UIAttentionRing partsAttentionRing;
        [SerializeField] private UIButtonVisual conditionsFab;

        [Header("Narration Accordion")]
        [SerializeField] private UIAccordionItem narrationAccordion;
        [SerializeField] private Image narrationWaterIcon;
        [SerializeField] private Image narrationLightIcon;
        [SerializeField] private TMP_Text narrationTitleLabel;
        [SerializeField] private TMP_Text narrationBodyLabel;

        [Header("Unified Playback & Save Card")]
        [SerializeField] private CanvasGroup playbackCardGroup;
        [SerializeField] private UIButtonVisual playPauseButton;
        [SerializeField] private Slider timelineScrubber;
        [SerializeField] private UIButtonVisual speedButton;
        [SerializeField] private GameObject saveReadyPrompt;
        [SerializeField] private TMP_Text saveReadyPrefixLabel;
        [SerializeField] private TMP_Text saveReadySuffixLabel;
        [SerializeField] private UIButtonVisual replayButton;
        [SerializeField] private UIButtonVisual galleryButton;
        [SerializeField] private UIButtonVisual saveShutterButton;
        [SerializeField] private UIAttentionRing saveAttentionRing;
        [SerializeField] private UIButtonVisual toggleHotspotsButton;

        [Header("Snap-to-Gallery FX")]
        [SerializeField] private Image snapFlashOverlay;
        [SerializeField] private RectTransform snapFlyCard;
        [SerializeField] private CanvasGroup snapFlyGroup;
        [SerializeField] private RawImage snapFlyImage;

        private bool snapInFlight;
        private int? displayedSavedCountOverride;
        private Texture2D snapTexture;
        private Coroutine snapRoutine;
        private string lastNarrationBody;
        private int lastDay;
        private string lastStageTitle;

        public bool IsSnapInFlight => snapInFlight;

        public void WireCore(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            ZoomSliderDrawerView zoomView,
            Image dot,
            TMP_Text statusText,
            UIButtonVisual helpBtn,
            GameObject lostBanner,
            TMP_Text lostText)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            zoomDrawer = zoomView;
            statusDot = dot;
            statusLabel = statusText;
            helpButton = helpBtn;
            trackingLostBanner = lostBanner;
            trackingLostLabel = lostText;
        }

        public void WireFabs(
            UIButtonVisual parts,
            UIAttentionRing partsRing,
            UIButtonVisual conditions)
        {
            partsFab = parts;
            partsAttentionRing = partsRing;
            conditionsFab = conditions;
        }

        public void WireBottomDock(
            UIAccordionItem narration,
            Image waterIcon,
            Image lightIcon,
            TMP_Text narrationTitle,
            TMP_Text narrationBody,
            CanvasGroup cardGroup,
            UIButtonVisual playPause,
            Slider scrubber,
            UIButtonVisual speed,
            GameObject savePrompt,
            TMP_Text promptPrefix,
            TMP_Text promptSuffix,
            UIButtonVisual replay,
            UIButtonVisual gallery,
            UIButtonVisual saveShutter,
            UIAttentionRing saveRing,
            UIButtonVisual hotspotsToggle)
        {
            narrationAccordion = narration;
            narrationWaterIcon = waterIcon;
            narrationLightIcon = lightIcon;
            narrationTitleLabel = narrationTitle;
            narrationBodyLabel = narrationBody;
            playbackCardGroup = cardGroup;
            playPauseButton = playPause;
            timelineScrubber = scrubber;
            speedButton = speed;
            saveReadyPrompt = savePrompt;
            saveReadyPrefixLabel = promptPrefix;
            saveReadySuffixLabel = promptSuffix;
            replayButton = replay;
            galleryButton = gallery;
            saveShutterButton = saveShutter;
            saveAttentionRing = saveRing;
            toggleHotspotsButton = hotspotsToggle;

            if (timelineScrubber != null)
            {
                var scrubListener = timelineScrubber.GetComponent<TimelineScrubListener>();
                if (scrubListener == null)
                    scrubListener = timelineScrubber.gameObject.AddComponent<TimelineScrubListener>();
                scrubListener.Bind(this);
            }
        }

        public void WireSnapFx(Image flashOverlay, RectTransform flyCard, CanvasGroup flyGroup, RawImage flyImage)
        {
            snapFlashOverlay = flashOverlay;
            snapFlyCard = flyCard;
            snapFlyGroup = flyGroup;
            snapFlyImage = flyImage;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        private void Awake()
        {
            if (snapFlashOverlay != null) snapFlashOverlay.gameObject.SetActive(false);
            if (snapFlyCard != null) snapFlyCard.gameObject.SetActive(false);
            if (trackingLostBanner != null) trackingLostBanner.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            helpButton?.Button?.onClick.AddListener(OnHelpClicked);
            partsFab?.Button?.onClick.AddListener(OnPartsClicked);
            conditionsFab?.Button?.onClick.AddListener(OnConditionsClicked);
            playPauseButton?.Button?.onClick.AddListener(OnPlayPauseClicked);
            speedButton?.Button?.onClick.AddListener(OnSpeedClicked);
            replayButton?.Button?.onClick.AddListener(OnReplayClicked);
            galleryButton?.Button?.onClick.AddListener(OnGalleryClicked);
            saveShutterButton?.Button?.onClick.AddListener(OnSaveShutterClicked);
            toggleHotspotsButton?.Button?.onClick.AddListener(OnToggleHotspotsClicked);
            if (timelineScrubber != null) timelineScrubber.onValueChanged.AddListener(OnScrubberChanged);
            if (narrationAccordion != null) narrationAccordion.Toggled += OnNarrationToggled;
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            helpButton?.Button?.onClick.RemoveListener(OnHelpClicked);
            partsFab?.Button?.onClick.RemoveListener(OnPartsClicked);
            conditionsFab?.Button?.onClick.RemoveListener(OnConditionsClicked);
            playPauseButton?.Button?.onClick.RemoveListener(OnPlayPauseClicked);
            speedButton?.Button?.onClick.RemoveListener(OnSpeedClicked);
            replayButton?.Button?.onClick.RemoveListener(OnReplayClicked);
            galleryButton?.Button?.onClick.RemoveListener(OnGalleryClicked);
            saveShutterButton?.Button?.onClick.RemoveListener(OnSaveShutterClicked);
            toggleHotspotsButton?.Button?.onClick.RemoveListener(OnToggleHotspotsClicked);
            if (timelineScrubber != null) timelineScrubber.onValueChanged.RemoveListener(OnScrubberChanged);
            if (narrationAccordion != null) narrationAccordion.Toggled -= OnNarrationToggled;

            ClearSnapAnim();
        }

        private void Update()
        {
            if (root == null || !root.activeInHierarchy || statusDot == null || coordinator == null)
                return;

            PlantARHudSnapshot snapshot = coordinator.CurrentSnapshot;
            bool trackingLost = !snapshot.IsTracking || snapshot.SystemState == SystemSubState.TrackingLost;
            if (!trackingLost)
            {
                // arPulse: scale 1 <-> 1.18, alpha 0.82 <-> 0.35 on 1.8s ease-in-out loop
                float wave = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / 1.8f * Mathf.PI * 2f);
                float s = Mathf.Lerp(1f, 1.18f, wave);
                statusDot.rectTransform.localScale = new Vector3(s, s, 1f);
                Color c = statusDot.color;
                c.a = Mathf.Lerp(0.82f, 0.35f, wave);
                statusDot.color = c;
            }
            else
            {
                statusDot.rectTransform.localScale = Vector3.one;
                Color c = statusDot.color;
                c.a = 1f;
                statusDot.color = c;
            }
        }

        private void OnHelpClicked() => coordinator?.OpenSheet(HudSheet.Help);

        private void OnPartsClicked()
        {
            if (coordinator == null) return;
            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            zoomDrawer?.CloseDrawer(animate: false);
            coordinator.ToggleSheet(HudSheet.Parts);
        }

        private void OnConditionsClicked()
        {
            if (coordinator == null) return;
            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            zoomDrawer?.CloseDrawer(animate: false);
            coordinator.ToggleSheet(HudSheet.Conditions);
        }

        private void OnPlayPauseClicked() => coordinator?.TogglePlayPauseOrReplay();

        internal void OnScrubBegin() => coordinator?.BeginScrub();

        private void OnScrubberChanged(float val) => coordinator?.ScrubTo(val);

        private void OnSpeedClicked()
        {
            if (coordinator == null) return;
            coordinator.CycleSpeed();
            string fmt = coordinator.Text.toasts.speedFormat;
            coordinator.ShowToast(UITextCatalog.SafeFormat(fmt, FormatSpeed(coordinator.CurrentSnapshot.PlaybackSpeed)));
        }

        private void OnReplayClicked()
        {
            if (coordinator == null) return;
            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            if (!s.CanRestart)
            {
                coordinator.ShowToast(coordinator.Text.toasts.alreadyDay0);
                return;
            }

            coordinator.ResetExperiment();
            if (replayButton != null && replayButton.Icon != null)
                UITransitionHelper.SpinZCCW(this, replayButton.Icon.rectTransform, 0.48f);
            coordinator.ShowToast(coordinator.Text.toasts.restartedDay0);
        }

        private void OnGalleryClicked()
        {
            if (coordinator == null) return;
            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            int shownCount = displayedSavedCountOverride ?? s.SavedResultCount;
            if (shownCount <= 0)
            {
                coordinator.ShowToast(coordinator.Text.toasts.saveOneFirst);
                return;
            }
            coordinator.OpenSheet(HudSheet.Gallery);
        }

        private void OnSaveShutterClicked()
        {
            if (coordinator == null || snapInFlight)
                return;

            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            if (s.CurrentComboSaved)
            {
                coordinator.ShowToast(coordinator.Text.toasts.alreadyCollected);
                return;
            }
            if (!s.CanSaveCurrentResult)
            {
                coordinator.ShowToast(coordinator.Text.toasts.growToDay5);
                return;
            }

            TriggerSnapSave();
        }

        private void OnToggleHotspotsClicked() => coordinator?.ToggleHotspotsVisible();

        private void OnNarrationToggled(bool expanded) => RefreshNarrationTitle(expanded);

        private void RefreshNarrationTitle(bool expanded)
        {
            if (narrationTitleLabel == null || coordinator == null)
                return;

            UITextCatalog.ArHudText ar = coordinator.Text.arHud;
            narrationTitleLabel.text = expanded
                ? UITextCatalog.SafeFormat(ar.dayStageFormat, lastDay, lastStageTitle ?? string.Empty)
                : UITextCatalog.SafeFormat(ar.daySummaryFormat, lastDay);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool visible = snapshot.ActiveTab == AppTab.ARLab &&
                           snapshot.HasPlant &&
                           !snapshot.ShowBlockingSystemScrim &&
                           (snapshot.ActiveSheet == HudSheet.None ||
                            snapshot.ActiveSheet == HudSheet.Parts ||
                            snapshot.ActiveSheet == HudSheet.Conditions);

            if (root != null && root.activeSelf != visible)
                root.SetActive(visible);

            if (!visible)
            {
                ClearSnapAnim();
                return;
            }

            if (coordinator == null)
                return;

            UITheme theme = coordinator.Theme;
            UITextCatalog text = coordinator.Text;
            bool isPlaying = snapshot.Playback == PlaybackStatus.Playing;
            bool trackingLost = !snapshot.IsTracking || snapshot.SystemState == SystemSubState.TrackingLost;

            // Top status pill + non-blocking TrackingLost banner
            if (statusLabel != null)
                statusLabel.text = trackingLost ? text.scan.markerLost : text.scan.markerDetected;
            if (statusDot != null && theme != null)
            {
                Color dotCol = trackingLost ? (Color)theme.honeyGold : (Color)theme.moss;
                dotCol.a = statusDot.color.a;
                statusDot.color = dotCol;
            }
            if (trackingLostBanner != null && trackingLostBanner.activeSelf != trackingLost)
                trackingLostBanner.SetActive(trackingLost);
            if (trackingLostLabel != null)
                trackingLostLabel.text = text.scan.trackingLostBanner;

            // Dim ONLY PlaybackAndSaveCard when tracking is lost (no scrim; Help & BottomTabBar stay clickable)
            if (playbackCardGroup != null)
            {
                playbackCardGroup.alpha = trackingLost ? 0.40f : 1f;
                playbackCardGroup.interactable = !trackingLost;
                playbackCardGroup.blocksRaycasts = !trackingLost;
            }

            // Right FAB column
            bool partsOpen = snapshot.ActiveSheet == HudSheet.Parts;
            if (partsFab != null && theme != null)
            {
                partsFab.ConfigureColors(
                    theme.mossWash, theme.mossDark,
                    theme.moss, Color.white,
                    partsOpen ? theme.mossDark : theme.moss);
                partsFab.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                partsFab.SetSelected(partsOpen);
                partsFab.SetState(isPlaying ? UIButtonVisual.InteractionState.SoftLocked : UIButtonVisual.InteractionState.Enabled);

                bool allParts = snapshot.ExploredPartCount >= PlayerProgressStore.TotalPlantParts;
                partsFab.SetBadge(
                    snapshot.ExploredPartCount.ToString(),
                    snapshot.ExploredPartCount > 0,
                    showCheck: allParts,
                    badgeColor: allParts ? (Color)theme.chestnut : (Color)theme.moss);
            }
            if (partsAttentionRing != null)
                partsAttentionRing.SetActive(snapshot.ExploredPartCount == 0 && !isPlaying && !trackingLost && !partsOpen);

            bool condOpen = snapshot.ActiveSheet == HudSheet.Conditions;
            if (conditionsFab != null && theme != null)
            {
                conditionsFab.ConfigureColors(
                    theme.siennaTint, theme.siennaDark,
                    theme.sienna, Color.white,
                    condOpen ? theme.siennaDark : theme.sienna);
                conditionsFab.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                conditionsFab.SetSelected(condOpen);
                conditionsFab.SetState(isPlaying ? UIButtonVisual.InteractionState.SoftLocked : UIButtonVisual.InteractionState.Enabled);
            }

            // Narration Accordion
            lastDay = snapshot.SimulatedDay;
            lastStageTitle = snapshot.StageTitle;
            RefreshNarrationTitle(narrationAccordion == null || narrationAccordion.IsExpanded);

            if (narrationWaterIcon != null && theme != null)
            {
                narrationWaterIcon.sprite = snapshot.Water switch
                {
                    WaterCondition.NoWater => theme.iconWaterOff,
                    WaterCondition.ExcessWater => theme.iconWaterExcess,
                    _ => theme.iconWaterDrop
                };
                narrationWaterIcon.color = snapshot.Water switch
                {
                    WaterCondition.NoWater => theme.umber,
                    WaterCondition.ExcessWater => theme.slateBlueDark,
                    _ => theme.slateBlue
                };
            }
            if (narrationLightIcon != null && theme != null)
            {
                bool lit = snapshot.Light == LightCondition.AdequateLight;
                narrationLightIcon.sprite = lit ? theme.iconSun : theme.iconMoon;
                narrationLightIcon.color = lit ? theme.honeyGold : theme.umber;
            }
            if (narrationBodyLabel != null && lastNarrationBody != snapshot.StageDescription)
            {
                lastNarrationBody = snapshot.StageDescription;
                narrationBodyLabel.text = snapshot.StageDescription ?? string.Empty;
                narrationAccordion?.RefreshExpandedHeight();
            }

            // PlaybackRow
            if (playPauseButton != null && theme != null)
                playPauseButton.SetIcon(isPlaying ? theme.iconPause : theme.iconPlay);
            if (timelineScrubber != null)
                timelineScrubber.SetValueWithoutNotify(snapshot.ObservationProgress);
            if (speedButton != null)
                speedButton.SetLabel(UITextCatalog.SafeFormat(text.arHud.speedFormat, FormatSpeed(snapshot.PlaybackSpeed)));

            // Conditional SaveReadyPrompt
            bool canSaveNew = snapshot.CanSaveCurrentResult && !snapshot.CurrentComboSaved && !isPlaying && !trackingLost;
            if (saveReadyPrompt != null && saveReadyPrompt.activeSelf != canSaveNew)
                saveReadyPrompt.SetActive(canSaveNew);
            if (saveReadyPrefixLabel != null) saveReadyPrefixLabel.text = text.arHud.saveReadyPrefix;
            if (saveReadySuffixLabel != null) saveReadySuffixLabel.text = text.arHud.saveReadySuffix;

            // SaveBar controls
            if (replayButton != null && theme != null)
            {
                replayButton.ConfigureColors(Color.clear, theme.chestnut, Color.clear, theme.chestnut, Color.clear);
                replayButton.ConfigureDisabledColors(Color.clear, theme.mutedStone);
                replayButton.SetState(snapshot.CanRestart ? UIButtonVisual.InteractionState.Enabled : UIButtonVisual.InteractionState.SoftLocked);
            }

            int shownCount = displayedSavedCountOverride ?? snapshot.SavedResultCount;
            bool allSaved = shownCount >= PlayerProgressStore.TotalConditionSlots;
            if (galleryButton != null && theme != null)
            {
                galleryButton.ConfigureColors(Color.clear, theme.honeyDark, Color.clear, theme.honeyDark, Color.clear);
                galleryButton.ConfigureDisabledColors(Color.clear, theme.mutedStone);
                bool galleryEnabled = shownCount > 0 && !isPlaying;
                galleryButton.SetState(galleryEnabled ? UIButtonVisual.InteractionState.Enabled : UIButtonVisual.InteractionState.SoftLocked);
                galleryButton.SetBadge(
                    shownCount.ToString(),
                    shownCount > 0,
                    showCheck: allSaved,
                    badgeColor: allSaved ? (Color)theme.chestnut : (Color)theme.moss);
            }

            if (saveShutterButton != null && theme != null)
            {
                saveShutterButton.ConfigureColors(theme.chestnut, Color.white, theme.chestnut, Color.white, theme.chestnut);
                saveShutterButton.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                saveShutterButton.SetState(canSaveNew ? UIButtonVisual.InteractionState.Enabled : UIButtonVisual.InteractionState.SoftLocked);
                saveShutterButton.SetBadge(
                    string.Empty,
                    snapshot.CurrentComboSaved,
                    showCheck: true,
                    badgeColor: theme.moss);
            }
            if (saveAttentionRing != null)
                saveAttentionRing.SetActive(canSaveNew);

            if (toggleHotspotsButton != null && theme != null)
            {
                toggleHotspotsButton.ConfigureColors(Color.clear, theme.slateBlue, Color.clear, theme.slateBlue, Color.clear);
                toggleHotspotsButton.SetIcon(snapshot.HotspotsVisible ? theme.iconHotspot : theme.iconHotspotOff);
                toggleHotspotsButton.SetState(UIButtonVisual.InteractionState.Enabled);
            }
        }

        private void TriggerSnapSave()
        {
            if (coordinator == null)
                return;

            int preCount = coordinator.CurrentSnapshot.SavedResultCount;
            if (!Application.isPlaying || !isActiveAndEnabled || snapFlyCard == null || galleryButton == null)
            {
                if (coordinator.TrySaveCurrentResult(out _))
                {
                    int newCount = coordinator.CurrentSnapshot.SavedResultCount;
                    coordinator.ShowToast(UITextCatalog.SafeFormat(coordinator.Text.toasts.conditionSavedFormat, newCount));
                    if (newCount >= PlayerProgressStore.TotalConditionSlots)
                        coordinator.TriggerGalleryCompleteCelebration();
                }
                return;
            }

            snapInFlight = true;
            displayedSavedCountOverride = preCount;
            snapRoutine = StartCoroutine(SnapChoreographyRoutine());
        }

        private IEnumerator SnapChoreographyRoutine()
        {
            // Capture live frame at end of frame before UI flash overlays it.
            yield return new WaitForEndOfFrame();
            Texture2D captured = ScreenCapture.CaptureScreenshotAsTexture();
            DestroySnapTexture();
            snapTexture = captured;

            if (!coordinator.TrySaveCurrentResult(out _))
            {
                ClearSnapAnim();
                yield break;
            }

            int finalCount = coordinator.CurrentSnapshot.SavedResultCount;

            // 1. Warm Ivory shutter flash (0.16s)
            if (snapFlashOverlay != null)
            {
                Color flash = coordinator.Theme != null ? (Color)coordinator.Theme.ivory : Color.white;
                flash.a = 0.72f;
                snapFlashOverlay.color = flash;
                UITransitionHelper.FlashOut(this, snapFlashOverlay, 0.72f, 0.16f);
            }

            // 2. Fly thumbnail snapshot into Gallery button (0.50s), holding Gallery count until landing
            if (snapFlyImage != null)
                snapFlyImage.texture = snapTexture;
            if (snapFlyCard != null)
            {
                snapFlyCard.anchoredPosition = Vector2.zero;
                snapFlyCard.localScale = Vector3.one;
                snapFlyCard.gameObject.SetActive(true);
            }
            if (snapFlyGroup != null)
                snapFlyGroup.alpha = 1f;

            bool flyDone = false;
            UITransitionHelper.FlyRectToTarget(
                this,
                snapFlyCard,
                snapFlyGroup,
                galleryButton.transform.position,
                0.50f,
                () => flyDone = true);

            while (!flyDone)
                yield return null;

            if (snapFlyCard != null)
                snapFlyCard.gameObject.SetActive(false);

            // 3. Increment visible Gallery badge + catch-bump (0.34s) + badge-pop (0.36s)
            displayedSavedCountOverride = null;
            OnStateChanged(coordinator.CurrentSnapshot);
            UITransitionHelper.CatchBump(this, galleryButton.transform as RectTransform, 0.34f);
            UITransitionHelper.BadgePop(this, galleryButton.BadgeRect, 0.36f);

            coordinator.ShowToast(UITextCatalog.SafeFormat(coordinator.Text.toasts.conditionSavedFormat, finalCount));
            if (finalCount >= PlayerProgressStore.TotalConditionSlots)
                coordinator.TriggerGalleryCompleteCelebration();

            DestroySnapTexture();
            snapInFlight = false;
            snapRoutine = null;
        }

        public void ClearSnapAnim()
        {
            if (snapRoutine != null)
            {
                StopCoroutine(snapRoutine);
                snapRoutine = null;
            }
            snapInFlight = false;
            displayedSavedCountOverride = null;
            if (snapFlashOverlay != null) snapFlashOverlay.gameObject.SetActive(false);
            if (snapFlyCard != null) snapFlyCard.gameObject.SetActive(false);
            DestroySnapTexture();
        }

        private void DestroySnapTexture()
        {
            if (snapTexture != null)
            {
                if (Application.isPlaying)
                    Destroy(snapTexture);
                else
                    DestroyImmediate(snapTexture);
                snapTexture = null;
            }
            if (snapFlyImage != null)
                snapFlyImage.texture = null;
        }

        private static string FormatSpeed(float speed) =>
            Mathf.Approximately(speed, 0.5f) ? "0.5" : Mathf.Approximately(speed, 2f) ? "2" : "1";

        /// <summary>Pauses playback immediately on scrubber pointer-down before Unity Slider fires OnValueChanged.</summary>
        public sealed class TimelineScrubListener : MonoBehaviour, IPointerDownHandler
        {
            private ActiveARHudView owner;

            public void Bind(ActiveARHudView view) => owner = view;

            public void OnPointerDown(PointerEventData eventData) => owner?.OnScrubBegin();
        }
    }
}
```

---

## Step 3.5 — Create `UIHotspotPin.cs` & `HotspotLayerView.cs`

### 3.5a — `Assets/Scripts/PlantGrowth/UI/Screens/UIHotspotPin.cs`

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Interactive anatomical pin projected over the 3D mung bean specimen (View 2).</summary>
    [DisallowMultipleComponent]
    public sealed class UIHotspotPin : MonoBehaviour
    {
        [SerializeField] private string partId;
        [SerializeField] private Button button;
        [SerializeField] private Image ringImage;
        [SerializeField] private Image dotImage;
        [SerializeField] private GameObject nameTagRoot;
        [SerializeField] private TMP_Text nameTagLabel;
        [SerializeField] private Color dotColor = Color.white;

        public string PartId => partId;
        public Button Button => button;

        public void Wire(
            string id,
            Color pinDotColor,
            Button targetBtn,
            Image ring,
            Image dot,
            GameObject tagRoot,
            TMP_Text tagText)
        {
            partId = id;
            dotColor = pinDotColor;
            button = targetBtn;
            ringImage = ring;
            dotImage = dot;
            nameTagRoot = tagRoot;
            nameTagLabel = tagText;
            if (dotImage != null)
                dotImage.color = dotColor;
        }

        public void SetState(bool discovered, bool selected, string displayName, UITheme theme)
        {
            if (ringImage != null && theme != null)
                ringImage.color = discovered ? (Color)theme.moss : (Color)theme.espresso;
            if (dotImage != null)
                dotImage.color = dotColor;

            transform.localScale = selected ? new Vector3(1.25f, 1.25f, 1f) : Vector3.one;

            if (nameTagRoot != null)
                nameTagRoot.SetActive(selected);
            if (nameTagLabel != null && !string.IsNullOrEmpty(displayName))
                nameTagLabel.text = displayName;
        }
    }
}
```

### 3.5b — `Assets/Scripts/PlantGrowth/UI/Screens/HotspotLayerView.cs`

```csharp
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
        private GrowthAxis cachedAxis;
        private GrowthCanopy cachedCanopy;
        private Camera uiCamera;
        private Coroutine calloutAnim;

        public string SelectedPartId => selectedPartId;
        public GameObject CalloutCard => calloutCard;
        public Button CalloutCloseButton => calloutCloseButton;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            PlantARViewportController viewport,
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

        public void BindRuntimeServices(PlantARHudCoordinator hudCoordinator, PlantARViewportController viewport)
        {
            coordinator = hudCoordinator;
            viewportController = viewport;
        }

        private void Awake()
        {
            if (calloutCard != null)
                calloutCard.SetActive(false);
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
            calloutCloseButton?.onClick.AddListener(CloseCallout);

            for (int i = 0; i < pins.Length; i++)
            {
                UIHotspotPin pin = pins[i];
                if (pin == null || pin.Button == null) continue;
                string capturedId = pin.PartId;
                pin.Button.onClick.AddListener(() => OnPinClicked(capturedId));
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
            if (viewportController != null)
                viewportController.EmptyViewportTapped -= CloseCallout;
            calloutCloseButton?.onClick.RemoveListener(CloseCallout);

            for (int i = 0; i < pins.Length; i++)
                pins[i]?.Button?.onClick.RemoveAllListeners();

            selectedPartId = null;
            if (calloutCard != null) calloutCard.SetActive(false);
        }

        private void LateUpdate()
        {
            if (root == null || !root.activeInHierarchy || coordinator == null)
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

        private void OnPinClicked(string partId)
        {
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
                if (!string.IsNullOrEmpty(selectedPartId))
                    CloseCallout();
                return;
            }

            if (cachedPlant != snapshot.ActivePlant)
            {
                cachedPlant = snapshot.ActivePlant;
                cachedAxis = cachedPlant != null ? cachedPlant.GetComponentInChildren<GrowthAxis>(true) : null;
                cachedCanopy = cachedPlant != null ? cachedPlant.GetComponentInChildren<GrowthCanopy>(true) : null;
            }

            RefreshPins(snapshot);
            PositionPins(snapshot);
        }

        private void RefreshPins(PlantARHudSnapshot snapshot)
        {
            if (coordinator == null)
                return;

            UITheme theme = coordinator.Theme;
            PlayerProgressStore progress = coordinator.Progress;
            bool earlyRoot = snapshot.StageIndex <= 2;

            for (int i = 0; i < pins.Length; i++)
            {
                UIHotspotPin pin = pins[i];
                if (pin == null) continue;

                bool show = IsPartVisibleAtGrowth(pin.PartId, snapshot);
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

            Camera worldCam = Application.isPlaying ? Camera.main : null;
            if (uiCamera == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            }

            Rect stage = pinsStageRect.rect;
            float zoom = Mathf.Clamp(snapshot.ZoomScale, 1f, 3f);

            for (int i = 0; i < pins.Length; i++)
            {
                UIHotspotPin pin = pins[i];
                if (pin == null || !pin.gameObject.activeSelf) continue;

                Vector2 localPos;
                if (worldCam != null && cachedAxis != null && TryProjectPart(pin.PartId, worldCam, out Vector3 screenPt))
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(pinsStageRect, screenPt, uiCamera, out localPos);
                    localPos.x = Mathf.Clamp(localPos.x, stage.xMin + 64f, stage.xMax - 64f);
                    localPos.y = Mathf.Clamp(localPos.y, stage.yMin + 64f, stage.yMax - 64f);
                }
                else
                {
                    // Deterministic zoom-aware fallback inside the specimen stage for Edit Mode & no-camera runs.
                    Vector2 norm = i < FallbackNormalizedPos.Length ? FallbackNormalizedPos[i] : new Vector2(0.5f, 0.5f);
                    Vector2 centered = (norm - new Vector2(0.5f, 0.5f)) * Mathf.Lerp(1f, 1.38f, (zoom - 1f) * 0.5f);
                    localPos = new Vector2(centered.x * stage.width, centered.y * stage.height);
                }

                ((RectTransform)pin.transform).anchoredPosition = localPos;
            }
        }

        private bool TryProjectPart(string partId, Camera worldCam, out Vector3 screenPt)
        {
            Vector3 localPos = partId switch
            {
                "SeedCoat" => cachedAxis.JunctionPosition,
                "Root" => Vector3.Lerp(cachedAxis.JunctionPosition, cachedAxis.RootTipPosition, 0.72f),
                "LateralRoots" => Vector3.Lerp(cachedAxis.JunctionPosition, cachedAxis.RootTipPosition, 0.50f) + new Vector3(0.006f, 0f, 0f),
                "Hypocotyl" => cachedAxis.HypocotylMidPosition,
                "Cotyledons" => cachedCanopy != null ? cachedCanopy.transform.localPosition + new Vector3(0f, 0.068f, 0f) : cachedAxis.CrownPosition,
                _ => cachedAxis.JunctionPosition
            };

            Vector3 worldPos = cachedAxis.transform.TransformPoint(localPos);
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
    }
}
```

---

## Step 3.6 — Create `PartsSheetView.cs` (`View 3`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/PartsSheetView.cs`:

```csharp
using System;
using TMPro;
using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Right-anchored Parts Collection popover (View 3) with dynamic discovered accordions,
    /// dashed undiscovered slots, and OutsideTapDismissController pass-through (no blocking scrim).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PartsSheetView : MonoBehaviour
    {
        [Serializable]
        public sealed class PartRowRefs
        {
            public string partId;
            public GameObject discoveredCard;
            public UIAccordionItem accordion;
            public TMP_Text titleLabel;
            public TMP_Text bodyLabel;
            public GameObject undiscoveredCard;
            public TMP_Text undiscoveredLabel;
        }

        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private OutsideTapDismissController outsideDismiss;
        [SerializeField] private RectTransform toggleFabRect;
        [SerializeField] private GameObject cardRoot;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private TMP_Text headerTitleLabel;
        [SerializeField] private PartRowRefs[] rows = new PartRowRefs[5];

        private bool wasOpen;
        private Coroutine popCoroutine;

        public RectTransform CardRect => cardRect;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            OutsideTapDismissController dismissController,
            RectTransform fabRect,
            GameObject root,
            RectTransform rect,
            CanvasGroup group,
            TMP_Text header,
            PartRowRefs[] rowRefs)
        {
            coordinator = hudCoordinator;
            outsideDismiss = dismissController;
            toggleFabRect = fabRect;
            cardRoot = root;
            cardRect = rect;
            cardGroup = group;
            headerTitleLabel = header;
            rows = rowRefs ?? Array.Empty<PartRowRefs>();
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
            if (outsideDismiss != null && cardRect != null)
                outsideDismiss.Register(cardRect, () => wasOpen, OnOutsideTap);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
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

        private void OnOutsideTap()
        {
            if (!wasOpen || coordinator == null)
                return;

            // Ignore taps directly inside PartsFab so the FAB button toggles cleanly without close-then-reopen.
            if (toggleFabRect != null && UnityEngine.InputSystem.Pointer.current != null &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    toggleFabRect,
                    UnityEngine.InputSystem.Pointer.current.position.ReadValue(),
                    ResolveEventCamera()))
                return;

            coordinator.CloseSheet();
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Parts && !snapshot.ShowBlockingSystemScrim;
            if (!open)
            {
                wasOpen = false;
                if (popCoroutine != null)
                {
                    StopCoroutine(popCoroutine);
                    popCoroutine = null;
                }
                if (cardRoot != null && cardRoot.activeSelf)
                    cardRoot.SetActive(false);
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;

            if (cardRoot != null && !cardRoot.activeSelf)
                cardRoot.SetActive(true);

            BindRows(snapshot);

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

        private void BindRows(PlantARHudSnapshot snapshot)
        {
            if (coordinator == null)
                return;

            if (headerTitleLabel != null)
                headerTitleLabel.text = UITextCatalog.SafeFormat(coordinator.Text.arHud.partsTitleFormat, snapshot.ExploredPartCount);

            PlayerProgressStore progress = coordinator.Progress;
            string undiscoveredText = coordinator.Text.arHud.undiscoveredPart;

            for (int i = 0; i < rows.Length; i++)
            {
                PartRowRefs row = rows[i];
                if (row == null) continue;

                bool discovered = progress != null && progress.IsPartExplored(row.partId);
                if (row.discoveredCard != null && row.discoveredCard.activeSelf != discovered)
                    row.discoveredCard.SetActive(discovered);
                if (row.undiscoveredCard != null && row.undiscoveredCard.activeSelf == discovered)
                    row.undiscoveredCard.SetActive(!discovered);

                if (discovered)
                {
                    if (row.titleLabel != null)
                        row.titleLabel.text = coordinator.Text.GetPartName(row.partId);
                    if (row.bodyLabel != null)
                        row.bodyLabel.text = coordinator.Text.GetPartDescription(row.partId);
                    row.accordion?.RefreshExpandedHeight();
                }
                else if (row.undiscoveredLabel != null)
                {
                    row.undiscoveredLabel.text = undiscoveredText;
                }
            }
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
```

---

## Step 3.7 — Create `ConditionsSheetView.cs` (`View 5`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/ConditionsSheetView.cs`:

```csharp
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
        private WaterCondition initialWater;
        private LightCondition initialLight;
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
            coordinator.SetWaterCondition(initialWater);
            coordinator.SetLightCondition(initialLight);
            coordinator.CloseSheet();
        }

        private void OnDoneClicked() => coordinator?.CloseSheet();

        private void OnOutsideTap()
        {
            if (!wasOpen || coordinator == null)
                return;

            // Ignore taps directly on ConditionsFab so clicking the FAB toggles cleanly.
            if (toggleFabRect != null && UnityEngine.InputSystem.Pointer.current != null &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    toggleFabRect,
                    UnityEngine.InputSystem.Pointer.current.position.ReadValue(),
                    ResolveEventCamera()))
                return;

            // Auto-commit current values and pass the tap through to sibling HUD buttons.
            coordinator.CloseSheet();
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Conditions && !snapshot.ShowBlockingSystemScrim;
            if (!open)
            {
                wasOpen = false;
                if (popCoroutine != null)
                {
                    StopCoroutine(popCoroutine);
                    popCoroutine = null;
                }
                if (cardRoot != null && cardRoot.activeSelf)
                    cardRoot.SetActive(false);
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
            {
                initialWater = snapshot.Water;
                initialLight = snapshot.Light;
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
```

---

## Step 3.8 — Create `BuildPhase3ActiveAR.cs` (Modular Prefab Builders + Phase 3 Gate)

Create `Assets/Scripts/Editor/PlantGrowthUI/Builders/BuildPhase3ActiveAR.cs`:

```csharp
using System;
using System.Linq;
using System.Reflection;
using PlantGrowth;
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Builds modular Phase 3 prefabs (UI_HotspotPin, HotspotLayer, ActiveARHud, PartsSheet, ConditionsSheet),
/// reassembles PlantARHudCanvas.prefab with Phase 2 + Phase 3 prefabs in strict z-order, wires AR_BeanTracking.unity,
/// and runs the automated 8-capture Phase 3 Verification Gate.
/// </summary>
public static class BuildPhase3ActiveAR
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string BeanAnchorPath = "Assets/Prefabs/BeanAnchor.prefab";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 3 - Build and Verify Gate")]
    public static void BuildAndVerifyPhase3()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 3 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");

        // Ensure Phase 2 modular prefabs exist before assembling the combined root canvas.
        GameObject scanPrefab = RequirePrefab(ScreensFolder + "/Screen_ScanOverlay.prefab");
        GameObject tabPrefab = RequirePrefab(ScreensFolder + "/Widget_BottomTabBar.prefab");
        GameObject helpPrefab = RequirePrefab(ScreensFolder + "/Screen_Help.prefab");
        GameObject toastPrefab = RequirePrefab(ScreensFolder + "/Widget_ToastOverlay.prefab");

        theme.ApplyScaleConfig(scale);

        // 1. Author standalone Phase 3 modular prefabs inside a clean temporary Stage Canvas.
        GameObject tempCanvas = CreateRootCanvasShell("TempPhase3Stage", theme, text, scale, sounds,
            out Transform safe, out PlantARHudCoordinator coord, out UIAudioPlayer audio,
            out OutsideTapDismissController dismiss, out PlantARViewportController viewport);
        try
        {
            GameObject pinPrefab = SaveModulePrefab(BuildHotspotPinPrefab(safe, theme, scale), ScreensFolder + "/UI_HotspotPin.prefab");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            GameObject hotspotPrefab = SaveModulePrefab(BuildHotspotLayer(safe, coord, viewport, pinPrefab, theme, scale), ScreensFolder + "/Screen_HotspotLayer.prefab");
            GameObject activePrefab = SaveModulePrefab(BuildActiveARHud(safe, coord, dismiss, audio, theme, scale), ScreensFolder + "/Screen_ActiveARHud.prefab");
            GameObject partsPrefab = SaveModulePrefab(BuildPartsSheet(safe, coord, dismiss, audio, theme, scale), ScreensFolder + "/Screen_PartsSheet.prefab");
            GameObject condPrefab = SaveModulePrefab(BuildConditionsSheet(safe, coord, dismiss, theme, scale), ScreensFolder + "/Screen_ConditionsSheet.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Reassemble PlantARHudCanvas.prefab in exact z-order inside SafeArea:
            // ScanOverlay -> HotspotLayer -> ActiveARHud -> PartsSheet -> ConditionsSheet -> BottomTabBar -> Help -> Toast
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds,
                out Transform hudSafe, out PlantARHudCoordinator hudCoord, out UIAudioPlayer hudAudio,
                out OutsideTapDismissController hudDismiss, out PlantARViewportController hudViewport);
            try
            {
                WireRootHudFromModules(
                    hudSafe,
                    scanPrefab, hotspotPrefab, activePrefab, partsPrefab, condPrefab, tabPrefab, helpPrefab, toastPrefab,
                    hudCoord, hudAudio, hudDismiss, hudViewport);
                PrefabUtility.SaveAsPrefabAsset(hudCanvas, RootCanvasPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(hudCanvas);
            }
        }
        finally
        {
            Object.DestroyImmediate(tempCanvas);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 3. Re-wire AR_BeanTracking.unity cleanly (startup state: ScanOverlay only).
        WireIntoScene(theme, text, scale, sounds);

        // 4. Execute full Phase 3 Verification Gate (8 PNG captures + containment + raycast + state tests).
        VerifyPhase3Instance(theme);
    }

    private static GameObject RequirePrefab(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(path)
        ?? throw new InvalidOperationException($"Missing required Phase 2 prefab at {path}. Run Phase 2 Gate first.");

    private static GameObject CreateRootCanvasShell(
        string name, UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds,
        out Transform safeTransform, out PlantARHudCoordinator coord, out UIAudioPlayer audioPlayer,
        out OutsideTapDismissController dismiss, out PlantARViewportController viewport)
    {
        var canvasObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(ExperimentResultManager),
            typeof(PlayerProgressStore),
            typeof(AudioSource),
            typeof(UIAudioPlayer),
            typeof(PlantARHudCoordinator),
            typeof(PlantARViewportController),
            typeof(OutsideTapDismissController));

        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 2772f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        var audioSource = canvasObj.GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        coord = canvasObj.GetComponent<PlantARHudCoordinator>();
        var results = canvasObj.GetComponent<ExperimentResultManager>();
        var progress = canvasObj.GetComponent<PlayerProgressStore>();
        audioPlayer = canvasObj.GetComponent<UIAudioPlayer>();
        viewport = canvasObj.GetComponent<PlantARViewportController>();
        dismiss = canvasObj.GetComponent<OutsideTapDismissController>();

        coord.Wire(theme, text, null, results, audioPlayer, progress);
        coord.SetScaleConfig(scale);
        audioPlayer.Wire(audioSource, sounds);
        viewport.Wire(coord);

        GameObject safeObj = UIKitBuilder.CreateChild("SafeArea", canvasObj.transform, typeof(RectTransform), typeof(SafeArea));
        UIKitBuilder.StretchFull(safeObj.GetComponent<RectTransform>());
        var safeArea = safeObj.GetComponent<SafeArea>();
        safeArea.ReferenceOrientation = ScreenOrientation.Portrait;
        safeArea.Edges = SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Right | SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left;
        safeTransform = safeObj.transform;
        return canvasObj;
    }

    private static GameObject BuildHotspotPinPrefab(Transform parent, UITheme theme, UIScaleConfig scale)
    {
        GameObject root = UIKitBuilder.CreateChild("UI_HotspotPin", parent, typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIHotspotPin));
        var rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(102f, 102f); // >= 96 uPx touch target

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(root.GetComponent<Button>(), hitImg);

        GameObject ringObj = UIKitBuilder.CreateChild("OuterRing", root.transform, typeof(Image));
        var rRect = ringObj.GetComponent<RectTransform>();
        rRect.anchorMin = rRect.anchorMax = new Vector2(0.5f, 0.5f);
        rRect.sizeDelta = new Vector2(62f, 62f);
        var ringImg = ringObj.GetComponent<Image>();
        ringImg.sprite = theme.circleRingSprite;
        ringImg.preserveAspect = true;
        ringImg.color = theme.espresso;
        ringImg.raycastTarget = false;

        GameObject whiteHalo = UIKitBuilder.CreateChild("WhiteHalo", ringObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(whiteHalo.GetComponent<RectTransform>(), 5f, 5f, 5f, 5f);
        var haloImg = whiteHalo.GetComponent<Image>();
        haloImg.sprite = theme.circleSprite;
        haloImg.preserveAspect = true;
        haloImg.color = Color.white;
        haloImg.raycastTarget = false;

        GameObject dotObj = UIKitBuilder.CreateChild("InnerDot", ringObj.transform, typeof(Image));
        var dRect = dotObj.GetComponent<RectTransform>();
        dRect.anchorMin = dRect.anchorMax = new Vector2(0.5f, 0.5f);
        dRect.sizeDelta = new Vector2(36f, 36f);
        var dotImg = dotObj.GetComponent<Image>();
        dotImg.sprite = theme.circleSprite;
        dotImg.preserveAspect = true;
        dotImg.color = theme.chestnut;
        dotImg.raycastTarget = false;

        GameObject tag = UIKitBuilder.CreateChild("NameTag", root.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var tagRect = tag.GetComponent<RectTransform>();
        tagRect.anchorMin = tagRect.anchorMax = new Vector2(0.5f, 1f);
        tagRect.pivot = new Vector2(0.5f, 0f);
        tagRect.anchoredPosition = new Vector2(0f, 12f);
        var tagBg = tag.GetComponent<Image>();
        tagBg.sprite = theme.cardSprite;
        tagBg.type = Image.Type.Sliced;
        tagBg.color = theme.ivory;
        tagBg.raycastTarget = false;

        GameObject tagBorder = UIKitBuilder.CreateChild("Border", tag.transform, typeof(Image), typeof(LayoutElement));
        tagBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(tagBorder.GetComponent<RectTransform>());
        var tbImg = tagBorder.GetComponent<Image>();
        tbImg.sprite = theme.cardOutlineSprite;
        tbImg.type = Image.Type.Sliced;
        tbImg.color = theme.espresso;
        tbImg.raycastTarget = false;

        var tagHlg = tag.GetComponent<HorizontalLayoutGroup>();
        tagHlg.padding = new RectOffset(20, 20, 8, 8);
        tagHlg.childAlignment = TextAnchor.MiddleCenter;
        tagHlg.childControlWidth = true;
        tagHlg.childControlHeight = true;
        tagHlg.childForceExpandWidth = false;
        tagHlg.childForceExpandHeight = false;

        var tagFit = tag.GetComponent<ContentSizeFitter>();
        tagFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        tagFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_Text tagLabel = UIKitBuilder.CreateLabel("Label", tag.transform, theme.fontBold, theme.microSize, theme.espresso, TextAlignmentOptions.Center, "Part", false, scale, theme);
        tagLabel.gameObject.AddComponent<LayoutElement>();
        tag.SetActive(false);

        root.GetComponent<UIHotspotPin>().Wire("SeedCoat", theme.chestnut, root.GetComponent<Button>(), ringImg, dotImg, tag, tagLabel);
        return root;
    }

    private static GameObject BuildHotspotLayer(
        Transform safe, PlantARHudCoordinator coord, PlantARViewportController viewport,
        GameObject pinPrefab, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_HotspotLayer", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<HotspotLayerView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());

        // Pins stage keeps 404 uPx bottom clearance matching Seedling3DStage.
        GameObject pinsStage = UIKitBuilder.CreateChild("PinsStage", visual.transform, typeof(RectTransform));
        var stageRect = pinsStage.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(stageRect, 48f, 460f, 48f, 200f);

        var pinInstances = new UIHotspotPin[HotspotLayerView.PartIds.Length];
        for (int i = 0; i < HotspotLayerView.PartIds.Length; i++)
        {
            GameObject pinObj = (GameObject)PrefabUtility.InstantiatePrefab(pinPrefab, pinsStage.transform);
            string partId = HotspotLayerView.PartIds[i];
            pinObj.name = $"Pin_{partId}";
            var pin = pinObj.GetComponent<UIHotspotPin>();
            pin.Wire(
                partId,
                HotspotLayerView.PartColors[i],
                pin.Button,
                pinObj.transform.Find("OuterRing")?.GetComponent<Image>(),
                pinObj.transform.Find("OuterRing/InnerDot")?.GetComponent<Image>(),
                pinObj.transform.Find("NameTag")?.gameObject,
                pinObj.transform.Find("NameTag/Label")?.GetComponent<TMP_Text>());
            pinInstances[i] = pin;
        }

        // Left-anchored PinCalloutCard (706 uPx wide, Ivory + Chestnut border/lip)
        GameObject callout = UIKitBuilder.CreateStickerCard("PinCalloutCard", visual.transform, theme, theme.ivory, theme.walnut, theme.chestnut, out RectTransform cFace, out _, 12f);
        var cGroup = callout.AddComponent<CanvasGroup>();
        var cRect = callout.GetComponent<RectTransform>();
        cRect.anchorMin = cRect.anchorMax = new Vector2(0f, 0.5f);
        cRect.pivot = new Vector2(0f, 0.5f);
        cRect.anchoredPosition = new Vector2(44f, 60f);
        cRect.sizeDelta = new Vector2(706f, 0f);
        callout.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var cVlg = cFace.gameObject.AddComponent<VerticalLayoutGroup>();
        cVlg.padding = new RectOffset(32, 24, 24, 28);
        cVlg.spacing = 12f;
        cVlg.childControlWidth = true;
        cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true;
        cVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup cHdr = UIKitBuilder.CreateHRow("Header", cFace, 12f, TextAnchor.MiddleLeft);
        var cTitle = UIKitBuilder.CreateLabel("Title", cHdr.transform, theme.fontBold, theme.labelSize, theme.chestnut, TextAlignmentOptions.Left, "Plant Part", true, scale, theme);
        cTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual closeVis = UIKitBuilder.CreateBorderlessIconButton("CloseBtn", cHdr.transform, theme, theme.iconClose, theme.umber, 96f, 44f);

        var cBody = UIKitBuilder.CreateLabel("Body", cFace, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.TopLeft, "Part description", true, scale, theme);
        cBody.gameObject.AddComponent<LayoutElement>().minHeight = 64f;

        callout.SetActive(false);
        visual.SetActive(false);

        view.Wire(coord, viewport, visual, stageRect, pinInstances, callout, cRect, cGroup, cTitle, cBody, closeVis.Button);
        return host;
    }

    private static GameObject BuildActiveARHud(
        Transform safe, PlantARHudCoordinator coord, OutsideTapDismissController dismiss,
        UIAudioPlayer audio, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_ActiveARHud", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var hudView = host.AddComponent<ActiveARHudView>();
        var zoomView = host.AddComponent<ZoomSliderDrawerView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());

        // ---- 1. Top Bar (Status Pill + Honey Help FAB) ----
        GameObject statusCard = UIKitBuilder.CreateStickerCard("ArTopStatusPill", visual.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform sFace, out _, 10f);
        var sRect = statusCard.GetComponent<RectTransform>();
        sRect.anchorMin = sRect.anchorMax = sRect.pivot = new Vector2(0f, 1f);
        sRect.anchoredPosition = new Vector2(36f, -36f);
        sRect.sizeDelta = new Vector2(0f, 100f);
        statusCard.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        var sRow = UIKitBuilder.CreateHRow("Inner", sFace, 18f, TextAnchor.MiddleLeft, padding: new RectOffset(32, 36, 14, 14));
        UIKitBuilder.StretchFull(sRow.GetComponent<RectTransform>());
        Image statusDot = UIKitBuilder.CreateIconGlyph("Dot", sRow.transform, theme.circleSprite, theme.moss, 32f);
        TMP_Text statusLabel = UIKitBuilder.CreateLabel("StatusLabel", sRow.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Marker detected", false, scale, theme);
        statusLabel.gameObject.AddComponent<LayoutElement>();

        UIButtonVisual helpBtn = UIKitBuilder.CreateRoundedFab("HelpBtn", visual.transform, theme, scale, theme.honeyTint, theme.honeyGold, theme.honeyDark, theme.iconHelp, 132f);
        var hRect = helpBtn.GetComponent<RectTransform>();
        hRect.anchorMin = hRect.anchorMax = hRect.pivot = new Vector2(1f, 1f);
        hRect.anchoredPosition = new Vector2(-36f, -36f);

        // ---- 2. Non-Blocking TrackingLostReticleBanner (raycastTarget = false on EVERY graphic!) ----
        GameObject lostBanner = UIKitBuilder.CreateChild("TrackingLostReticleBanner", visual.transform, typeof(RectTransform));
        var lbRect = lostBanner.GetComponent<RectTransform>();
        lbRect.anchorMin = lbRect.anchorMax = new Vector2(0.5f, 0.56f);
        lbRect.sizeDelta = new Vector2(560f, 560f);
        UIKitBuilder.CreateCornerBracket(lostBanner.transform, theme, new Vector2(0f, 1f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(lostBanner.transform, theme, new Vector2(1f, 1f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(lostBanner.transform, theme, new Vector2(0f, 0f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(lostBanner.transform, theme, new Vector2(1f, 0f), 102f, 14f);

        GameObject lostCard = UIKitBuilder.CreateStickerCard("WarningCard", lostBanner.transform, theme, theme.honeyTint, theme.honeyGold, theme.honeyGold, out RectTransform lFace, out _, 10f);
        foreach (Image img in lostCard.GetComponentsInChildren<Image>(true)) img.raycastTarget = false;
        var lcRect = lostCard.GetComponent<RectTransform>();
        lcRect.anchorMin = lcRect.anchorMax = new Vector2(0.5f, 0.5f);
        lcRect.sizeDelta = new Vector2(780f, 118f);
        var lcRow = UIKitBuilder.CreateHRow("Row", lFace, 18f, TextAnchor.MiddleCenter, padding: new RectOffset(28, 28, 12, 12));
        UIKitBuilder.StretchFull(lcRow.GetComponent<RectTransform>());
        UIKitBuilder.CreateIconGlyph("WarnIcon", lcRow.transform, theme.iconWarning, theme.honeyDark, 52f);
        TMP_Text lostLabel = UIKitBuilder.CreateLabel("Label", lcRow.transform, theme.fontBold, theme.captionSize, theme.honeyDark, TextAlignmentOptions.Center, "Marker lost — align card to resume", true, scale, theme);
        lostLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        lostBanner.SetActive(false);

        // ---- 3. Right FAB Column (Parts, Zoom + In-Place Drawer, Conditions) ----
        GameObject fabCol = UIKitBuilder.CreateChild("FabColumnAnchor", visual.transform, typeof(RectTransform));
        var fcRect = fabCol.GetComponent<RectTransform>();
        fcRect.anchorMin = fcRect.anchorMax = new Vector2(1f, 0.52f);
        fcRect.pivot = new Vector2(1f, 0.5f);
        fcRect.anchoredPosition = new Vector2(-36f, 0f);
        fcRect.sizeDelta = new Vector2(148f, 148f);

        UIButtonVisual partsFab = UIKitBuilder.CreateRoundedFab("PartsFab", fabCol.transform, theme, scale, theme.mossWash, theme.moss, theme.mossDark, theme.iconPartsStack, 148f, theme.moss);
        var partsRect = partsFab.GetComponent<RectTransform>();
        partsRect.anchorMin = partsRect.anchorMax = partsRect.pivot = new Vector2(0.5f, 0.5f);
        partsRect.anchoredPosition = new Vector2(0f, ZoomSliderDrawerView.FabRestOffsetY);
        UIKitBuilder.AttachBadgePill(partsFab, theme, scale, theme.moss, Color.white, -12f, -12f);
        UIAttentionRing partsRing = UIKitBuilder.AttachAttentionRing(partsFab, theme, theme.chestnut);

        UIButtonVisual zoomFab = UIKitBuilder.CreateRoundedFab("ZoomFab", fabCol.transform, theme, scale, theme.slateBlueTint, theme.slateBlue, theme.slateBlueDark, theme.iconZoomPlus, 148f, theme.slateBlue);
        var zfRect = zoomFab.GetComponent<RectTransform>();
        zfRect.anchorMin = zfRect.anchorMax = zfRect.pivot = new Vector2(0.5f, 0.5f);
        zfRect.anchoredPosition = Vector2.zero;

        UIButtonVisual condFab = UIKitBuilder.CreateRoundedFab("ConditionsFab", fabCol.transform, theme, scale, theme.siennaTint, theme.sienna, theme.siennaDark, theme.iconSliders, 148f, theme.sienna);
        var condRect = condFab.GetComponent<RectTransform>();
        condRect.anchorMin = condRect.anchorMax = condRect.pivot = new Vector2(0.5f, 0.5f);
        condRect.anchoredPosition = new Vector2(0f, -ZoomSliderDrawerView.FabRestOffsetY);

        // Stationary-Thumb Zoom Inline Drawer (162x530 uPx)
        GameObject zoomDrawerObj = UIKitBuilder.CreateStickerCard("ZoomInplaceTrack", fabCol.transform, theme, theme.ivory, theme.slateBlue, theme.slateBlue, out RectTransform zFace, out _, 12f);
        var zHit = zoomDrawerObj.AddComponent<Image>();
        zHit.color = Color.clear;
        zHit.canvasRenderer.cullTransparentMesh = false;
        var zGroup = zoomDrawerObj.AddComponent<CanvasGroup>();
        var zRect = zoomDrawerObj.GetComponent<RectTransform>();
        zRect.anchorMin = zRect.anchorMax = new Vector2(0.5f, 0.5f);
        zRect.pivot = new Vector2(0.5f, 0.5f);
        zRect.sizeDelta = new Vector2(162f, ZoomSliderDrawerView.TrackHeight);
        zRect.anchoredPosition = Vector2.zero;

        TMP_Text zMax = UIKitBuilder.CreateLabel("MaxLabel", zFace, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Center, "3.0×", false, scale, theme);
        var zMaxRt = zMax.rectTransform;
        zMaxRt.anchorMin = new Vector2(0f, 1f); zMaxRt.anchorMax = new Vector2(1f, 1f); zMaxRt.pivot = new Vector2(0.5f, 1f);
        zMaxRt.anchoredPosition = new Vector2(0f, -14f); zMaxRt.sizeDelta = new Vector2(0f, 44f);

        TMP_Text zMin = UIKitBuilder.CreateLabel("MinLabel", zFace, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Center, "1.0×", false, scale, theme);
        var zMinRt = zMin.rectTransform;
        zMinRt.anchorMin = new Vector2(0f, 0f); zMinRt.anchorMax = new Vector2(1f, 0f); zMinRt.pivot = new Vector2(0.5f, 0f);
        zMinRt.anchoredPosition = new Vector2(0f, 14f); zMinRt.sizeDelta = new Vector2(0f, 44f);

        GameObject zRailObj = UIKitBuilder.CreateChild("VerticalRail", zFace, typeof(Image));
        var zrRect = zRailObj.GetComponent<RectTransform>();
        zrRect.anchorMin = zrRect.anchorMax = new Vector2(0.5f, 0.5f);
        zrRect.sizeDelta = new Vector2(30f, ZoomSliderDrawerView.HalfTravel * 2f);
        var zrImg = zRailObj.GetComponent<Image>();
        zrImg.sprite = theme.pillSprite; zrImg.type = Image.Type.Sliced; zrImg.color = theme.sandstone; zrImg.raycastTarget = false;

        GameObject zFillObj = UIKitBuilder.CreateChild("Fill", zRailObj.transform, typeof(Image));
        var zfFillRect = zFillObj.GetComponent<RectTransform>();
        zfFillRect.anchorMin = Vector2.zero; zfFillRect.anchorMax = new Vector2(1f, 0.25f);
        zfFillRect.offsetMin = zfFillRect.offsetMax = Vector2.zero;
        var zfFillImg = zFillObj.GetComponent<Image>();
        zfFillImg.sprite = theme.pillSprite; zfFillImg.type = Image.Type.Sliced; zfFillImg.color = theme.slateBlue; zfFillImg.raycastTarget = false;

        GameObject zThumbObj = UIKitBuilder.CreateChild("ZoomStationaryThumb", zFace, typeof(Image));
        var zThumbRect = zThumbObj.GetComponent<RectTransform>();
        zThumbRect.anchorMin = zThumbRect.anchorMax = new Vector2(0.5f, 0.5f);
        zThumbRect.sizeDelta = new Vector2(148f, 148f);
        var ztImg = zThumbObj.GetComponent<Image>();
        ztImg.sprite = theme.cardSprite; ztImg.type = Image.Type.Sliced; ztImg.color = theme.slateBlue; ztImg.raycastTarget = false;

        GameObject zThumbBorder = UIKitBuilder.CreateChild("Border", zThumbObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(zThumbBorder.GetComponent<RectTransform>());
        var ztbImg = zThumbBorder.GetComponent<Image>();
        ztbImg.sprite = theme.cardOutlineSprite; ztbImg.type = Image.Type.Sliced; ztbImg.color = theme.slateBlueDark; ztbImg.raycastTarget = false;

        Image zThumbIcon = UIKitBuilder.CreateIconGlyph("Icon", zThumbObj.transform, theme.iconZoom, Color.white, 58f);
        zThumbIcon.rectTransform.anchorMin = zThumbIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        // Dark Roast live readout badge beside thumb
        GameObject zBadge = UIKitBuilder.CreateChild("ZoomReadoutBadge", zThumbObj.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var zbRect = zBadge.GetComponent<RectTransform>();
        zbRect.anchorMin = zbRect.anchorMax = new Vector2(0f, 0.5f);
        zbRect.pivot = new Vector2(1f, 0.5f);
        zbRect.anchoredPosition = new Vector2(-28f, 0f);
        var zbBg = zBadge.GetComponent<Image>();
        zbBg.sprite = theme.cardSprite; zbBg.type = Image.Type.Sliced; zbBg.color = theme.darkRoast; zbBg.raycastTarget = false;

        GameObject zbBorder = UIKitBuilder.CreateChild("Border", zBadge.transform, typeof(Image), typeof(LayoutElement));
        zbBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(zbBorder.GetComponent<RectTransform>());
        var zbbImg = zbBorder.GetComponent<Image>();
        zbbImg.sprite = theme.cardOutlineSprite; zbbImg.type = Image.Type.Sliced; zbbImg.color = theme.caramel; zbbImg.raycastTarget = false;

        var zbHlg = zBadge.GetComponent<HorizontalLayoutGroup>();
        zbHlg.padding = new RectOffset(28, 28, 10, 10);
        zbHlg.childAlignment = TextAnchor.MiddleCenter;
        zbHlg.childControlWidth = true; zbHlg.childControlHeight = true;
        zbHlg.childForceExpandWidth = false; zbHlg.childForceExpandHeight = false;
        var zbFit = zBadge.GetComponent<ContentSizeFitter>();
        zbFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        zbFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_Text zReadout = UIKitBuilder.CreateLabel("Value", zBadge.transform, theme.fontBold, theme.captionSize, theme.ivory, TextAlignmentOptions.Center, "1.5×", false, scale, theme);
        zReadout.gameObject.AddComponent<LayoutElement>();
        zoomDrawerObj.SetActive(false);

        zoomView.Wire(coord, dismiss, zoomFab, zoomDrawerObj, zRect, zGroup, zrRect, zfFillRect, zThumbRect, zReadout, zMax, zMin, partsRect, condRect);

        // ---- 4. Bottom Dock Above Tab Bar ----
        GameObject dock = UIKitBuilder.CreateChild("BottomDockAboveTabBar", visual.transform, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        var dockRect = dock.GetComponent<RectTransform>();
        dockRect.anchorMin = new Vector2(0f, 0f);
        dockRect.anchorMax = new Vector2(1f, 0f);
        dockRect.pivot = new Vector2(0.5f, 0f);
        dockRect.offsetMin = new Vector2(36f, 164f);
        dockRect.offsetMax = new Vector2(-36f, 164f);
        UIKitBuilder.AttachScaled(dock, scale, UIScaleRole.BottomDockAboveTabBar);
        var dockVlg = dock.GetComponent<VerticalLayoutGroup>();
        dockVlg.spacing = 18f;
        dockVlg.childControlWidth = true; dockVlg.childControlHeight = true;
        dockVlg.childForceExpandWidth = true; dockVlg.childForceExpandHeight = false;
        dock.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 4a. Default-expanded NarrationAccordionCard
        GameObject narCard = UIKitBuilder.CreateStickerCard("NarrationAccordionCard", dock.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform nFace, out _, 10f);
        var narAcc = narCard.AddComponent<UIAccordionItem>();
        var nVlg = nFace.gameObject.AddComponent<VerticalLayoutGroup>();
        nVlg.padding = new RectOffset(32, 32, 18, 18);
        nVlg.spacing = 10f;
        nVlg.childControlWidth = true; nVlg.childControlHeight = true;
        nVlg.childForceExpandWidth = true; nVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup nHdr = UIKitBuilder.CreateHRow("Header", nFace, 16f, TextAnchor.MiddleLeft);
        nHdr.gameObject.AddComponent<LayoutElement>().minHeight = 76f;
        var nhHit = nHdr.gameObject.AddComponent<Image>();
        nhHit.color = Color.clear; nhHit.canvasRenderer.cullTransparentMesh = false;
        var nhBtn = nHdr.gameObject.AddComponent<Button>();
        UIKitBuilder.ConfigureNoNavButton(nhBtn, nhHit);

        Image narWater = UIKitBuilder.CreateIconGlyph("WaterGlyph", nHdr.transform, theme.iconWaterDrop, theme.slateBlue, 48f);
        Image narLight = UIKitBuilder.CreateIconGlyph("LightGlyph", nHdr.transform, theme.iconSun, theme.honeyGold, 48f);
        TMP_Text narTitle = UIKitBuilder.CreateLabel("Title", nHdr.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "Day 0 · Seed Hydration", false, scale, theme);
        narTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        Image narChev = UIKitBuilder.CreateIconGlyph("Chevron", nHdr.transform, theme.iconChevronDown, theme.umber, 40f);

        GameObject narBody = UIKitBuilder.CreateChild("Body", nFace, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        var nbLe = narBody.GetComponent<LayoutElement>();
        var nbGroup = narBody.GetComponent<CanvasGroup>();
        var nbVlg = narBody.GetComponent<VerticalLayoutGroup>();
        nbVlg.padding = new RectOffset(0, 0, 2, 6);
        nbVlg.childControlWidth = true; nbVlg.childControlHeight = true;
        nbVlg.childForceExpandWidth = true; nbVlg.childForceExpandHeight = false;
        TMP_Text narBodyText = UIKitBuilder.CreateLabel("BodyText", narBody.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.TopLeft, "The seed absorbs water, swells, and softens its protective seed coat.", true, scale, theme);
        narAcc.Wire(nhBtn, narChev.rectTransform, nbLe, nbGroup, audio, startExpanded: true, widthFallback: 1120f);

        // 4b. Unified PlaybackAndSaveCard (PlaybackRow + SaveReadyPrompt + SaveBar ALL strictly inside Face!)
        GameObject pbCard = UIKitBuilder.CreateStickerCard("PlaybackAndSaveCard", dock.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform pbFace, out _, 10f);
        var pbGroup = pbCard.AddComponent<CanvasGroup>();
        var pbVlg = pbFace.gameObject.AddComponent<VerticalLayoutGroup>();
        pbVlg.padding = new RectOffset(32, 32, 22, 20);
        pbVlg.spacing = 18f;
        pbVlg.childControlWidth = true; pbVlg.childControlHeight = true;
        pbVlg.childForceExpandWidth = true; pbVlg.childForceExpandHeight = false;

        // Row 1: PlaybackRow
        HorizontalLayoutGroup pbRow = UIKitBuilder.CreateHRow("PlaybackRow", pbFace, 22f, TextAnchor.MiddleCenter);
        pbRow.gameObject.AddComponent<LayoutElement>().minHeight = 112f;

        UIButtonVisual playBtn = UIKitBuilder.CreateRoundedFab("PlayPauseBtn", pbRow.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, theme.iconPlay, 108f, theme.chestnut);

        VerticalLayoutGroup scrubCol = UIKitBuilder.CreateVCol("ScrubColumn", pbRow.transform, 8f, TextAnchor.MiddleCenter);
        scrubCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject sliderObj = UIKitBuilder.CreateChild("TimelineScrubber", scrubCol.transform, typeof(RectTransform), typeof(Image), typeof(Slider), typeof(LayoutElement));
        var slLe = sliderObj.GetComponent<LayoutElement>();
        slLe.minHeight = slLe.preferredHeight = 64f;
        var slHit = sliderObj.GetComponent<Image>(); slHit.color = Color.clear; slHit.canvasRenderer.cullTransparentMesh = false;

        GameObject trackBg = UIKitBuilder.CreateChild("Track", sliderObj.transform, typeof(Image));
        var tbRect = trackBg.GetComponent<RectTransform>();
        tbRect.anchorMin = new Vector2(0f, 0.5f); tbRect.anchorMax = new Vector2(1f, 0.5f);
        tbRect.sizeDelta = new Vector2(0f, 22f);
        var trackImg = trackBg.GetComponent<Image>();
        trackImg.sprite = theme.barTrackSprite; trackImg.type = Image.Type.Sliced; trackImg.color = theme.sandstone; trackImg.raycastTarget = false;

        GameObject fillArea = UIKitBuilder.CreateChild("Fill Area", sliderObj.transform, typeof(RectTransform));
        var faRect = fillArea.GetComponent<RectTransform>();
        faRect.anchorMin = new Vector2(0f, 0.5f); faRect.anchorMax = new Vector2(1f, 0.5f);
        faRect.sizeDelta = new Vector2(0f, 22f);
        GameObject fillGo = UIKitBuilder.CreateChild("Fill", fillArea.transform, typeof(Image));
        var fRect = fillGo.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(fRect);
        var fImg = fillGo.GetComponent<Image>();
        fImg.sprite = theme.barFillSprite; fImg.type = Image.Type.Sliced; fImg.color = theme.chestnut; fImg.raycastTarget = false;

        GameObject handleArea = UIKitBuilder.CreateChild("Handle Slide Area", sliderObj.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(handleArea.GetComponent<RectTransform>(), 24f, 0f, 24f, 0f);
        GameObject handleGo = UIKitBuilder.CreateChild("Handle", handleArea.transform, typeof(Image));
        var hdRect = handleGo.GetComponent<RectTransform>();
        hdRect.sizeDelta = new Vector2(52f, 52f);
        var hdImg = handleGo.GetComponent<Image>();
        hdImg.sprite = theme.circleSprite; hdImg.color = theme.chestnut;

        var slider = sliderObj.GetComponent<Slider>();
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = 0f;
        slider.fillRect = fRect;
        slider.handleRect = hdRect;
        slider.targetGraphic = hdImg;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };

        HorizontalLayoutGroup notchRow = UIKitBuilder.CreateHRow("DayNotches", scrubCol.transform, 4f, TextAnchor.MiddleCenter, expandW: true);
        TMP_Text dayLbl = UIKitBuilder.CreateLabel("DayWord", notchRow.transform, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Left, "Day", false, scale, theme);
        dayLbl.gameObject.AddComponent<LayoutElement>().minWidth = 82f;
        for (int d = 0; d <= 4; d++)
            UIKitBuilder.CreateLabel($"Tick_{d}", notchRow.transform, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Center, d.ToString(), false, scale, theme);

        UIButtonVisual speedBtn = UIKitBuilder.CreateStickerButton("SpeedBtn", pbRow.transform, theme, scale, theme.mossWash, theme.moss, theme.mossDark, "1×", null, 128f, 102f, theme.moss);

        // Row 2: Conditional SaveReadyPrompt
        HorizontalLayoutGroup promptRow = UIKitBuilder.CreateHRow("SaveReadyPrompt", pbFace, 10f, TextAnchor.MiddleCenter);
        promptRow.gameObject.AddComponent<LayoutElement>().minHeight = 52f;
        TMP_Text promptPre = UIKitBuilder.CreateLabel("Prefix", promptRow.transform, theme.fontBold, theme.captionSize, theme.chestnut, TextAlignmentOptions.Right, "New condition ready! Tap", false, scale, theme);
        UIKitBuilder.CreateIconGlyph("CamIcon", promptRow.transform, theme.iconCamera, theme.chestnut, 42f);
        TMP_Text promptSuf = UIKitBuilder.CreateLabel("Suffix", promptRow.transform, theme.fontBold, theme.captionSize, theme.chestnut, TextAlignmentOptions.Left, "to collect.", false, scale, theme);
        promptRow.gameObject.SetActive(false);

        // Row 3: SaveBar (Replay far-left, centered Gallery + SaveShutter + ToggleHotspots)
        GameObject saveBar = UIKitBuilder.CreateChild("SaveBar", pbFace, typeof(RectTransform), typeof(LayoutElement));
        var sbLe = saveBar.GetComponent<LayoutElement>();
        sbLe.minHeight = sbLe.preferredHeight = 166f;

        UIButtonVisual replayBtn = UIKitBuilder.CreateBorderlessIconButton("ReplayBtn", saveBar.transform, theme, theme.iconReset, theme.chestnut, 118f, 68f);
        var rpRect = replayBtn.GetComponent<RectTransform>();
        rpRect.anchorMin = rpRect.anchorMax = new Vector2(0f, 0.5f);
        rpRect.pivot = new Vector2(0f, 0.5f);
        rpRect.anchoredPosition = Vector2.zero;

        HorizontalLayoutGroup centerActions = UIKitBuilder.CreateHRow("CenterActions", saveBar.transform, 44f, TextAnchor.MiddleCenter);
        var caRect = centerActions.GetComponent<RectTransform>();
        caRect.anchorMin = caRect.anchorMax = new Vector2(0.5f, 0.5f);
        caRect.pivot = new Vector2(0.5f, 0.5f);
        caRect.sizeDelta = new Vector2(546f, 166f);

        UIButtonVisual galleryBtn = UIKitBuilder.CreateBorderlessIconButton("GalleryBtn", centerActions.transform, theme, theme.iconGallery, theme.honeyDark, 148f, 76f);
        UIKitBuilder.AttachBadgePill(galleryBtn, theme, scale, theme.moss, Color.white, -12f, -12f);

        UIButtonVisual saveShutter = UIKitBuilder.CreateRoundedFab("SaveShutterBtn", centerActions.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, theme.iconCamera, 162f, theme.chestnut);
        UIKitBuilder.AttachBadgePill(saveShutter, theme, scale, theme.moss, Color.white, -8f, -8f);
        UIAttentionRing saveRing = UIKitBuilder.AttachAttentionRing(saveShutter, theme, theme.chestnut);

        UIButtonVisual toggleHotspots = UIKitBuilder.CreateBorderlessIconButton("ToggleHotspotsBtn", centerActions.transform, theme, theme.iconHotspot, theme.slateBlue, 148f, 76f);

        // ---- 5. Snap-to-Gallery FX Overlays ----
        GameObject flashObj = UIKitBuilder.CreateChild("SnapFlashOverlay", visual.transform, typeof(Image));
        UIKitBuilder.StretchFull(flashObj.GetComponent<RectTransform>());
        var flashImg = flashObj.GetComponent<Image>();
        flashImg.color = new Color(1f, 0.99f, 0.97f, 0f);
        flashImg.raycastTarget = false;
        flashObj.SetActive(false);

        GameObject flyObj = UIKitBuilder.CreateChild("SnapFlyCard", visual.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
        var flyRect = flyObj.GetComponent<RectTransform>();
        flyRect.anchorMin = flyRect.anchorMax = new Vector2(0.5f, 0.5f);
        flyRect.sizeDelta = new Vector2(680f, 920f);
        var flyFrame = flyObj.GetComponent<Image>();
        flyFrame.sprite = theme.cardSprite; flyFrame.type = Image.Type.Sliced; flyFrame.color = theme.ivory; flyFrame.raycastTarget = false;
        GameObject flyRawGo = UIKitBuilder.CreateChild("Snapshot", flyObj.transform, typeof(RawImage));
        UIKitBuilder.StretchFull(flyRawGo.GetComponent<RectTransform>(), 16f, 16f, 16f, 16f);
        var flyRaw = flyRawGo.GetComponent<RawImage>();
        flyRaw.raycastTarget = false;
        flyObj.SetActive(false);

        visual.SetActive(false);

        hudView.WireCore(coord, visual, zoomView, statusDot, statusLabel, helpBtn, lostBanner, lostLabel);
        hudView.WireFabs(partsFab, partsRing, condFab);
        hudView.WireBottomDock(narAcc, narWater, narLight, narTitle, narBodyText, pbGroup, playBtn, slider, speedBtn,
            promptRow.gameObject, promptPre, promptSuf, replayBtn, galleryBtn, saveShutter, saveRing, toggleHotspots);
        hudView.WireSnapFx(flashImg, flyRect, flyObj.GetComponent<CanvasGroup>(), flyRaw);
        return host;
    }

    private static GameObject BuildPartsSheet(
        Transform safe, PlantARHudCoordinator coord, OutsideTapDismissController dismiss,
        UIAudioPlayer audio, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_PartsSheet", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<PartsSheetView>();

        // Right-anchored card ONLY — NO full-screen backdrop button (outside clicks pass through).
        GameObject card = UIKitBuilder.CreateStickerCard("PartsModalCard", host.transform, theme, theme.ivory, theme.walnut, theme.chestnut, out RectTransform face, out _, 14f);
        var cGroup = card.AddComponent<CanvasGroup>();
        var cRect = card.GetComponent<RectTransform>();
        cRect.anchorMin = cRect.anchorMax = new Vector2(1f, 0.52f);
        cRect.pivot = new Vector2(1f, 0.5f);
        cRect.anchoredPosition = new Vector2(-206f, ZoomSliderDrawerView.FabRestOffsetY - 40f);
        cRect.sizeDelta = new Vector2(824f, 760f);

        UIKitBuilder.CreateRightPointerTriangle("PartsTriangleConnector", card.transform, theme, theme.ivory, theme.chestnut,
            new Vector2(1f, 1f), new Vector2(-4f, -92f), 48f);

        var cVlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        cVlg.padding = new RectOffset(28, 28, 24, 24);
        cVlg.spacing = 16f;
        cVlg.childControlWidth = true; cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true; cVlg.childForceExpandHeight = false;

        TMP_Text hdrTitle = UIKitBuilder.CreateLabel("Title", face, theme.fontDisplay, theme.headingSize, theme.chestnut, TextAlignmentOptions.Left, "Parts (0/5)", false, scale, theme);
        UIKitBuilder.CreateScrollArea("PartsScroll", face, 14f, out RectTransform content);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(2, 2, 4, 8);

        var rows = new PartsSheetView.PartRowRefs[HotspotLayerView.PartIds.Length];
        for (int i = 0; i < HotspotLayerView.PartIds.Length; i++)
        {
            string partId = HotspotLayerView.PartIds[i];
            Color dotCol = HotspotLayerView.PartColors[i];

            // Discovered accordion row
            GameObject dCard = UIKitBuilder.CreateStickerCard($"PartDiscovered_{partId}", content, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform dFace, out _, 0f);
            var acc = dCard.AddComponent<UIAccordionItem>();
            var dVlg = dFace.gameObject.AddComponent<VerticalLayoutGroup>();
            dVlg.padding = new RectOffset(24, 24, 16, 16);
            dVlg.spacing = 10f;
            dVlg.childControlWidth = true; dVlg.childControlHeight = true;
            dVlg.childForceExpandWidth = true; dVlg.childForceExpandHeight = false;

            HorizontalLayoutGroup dHdr = UIKitBuilder.CreateHRow("Header", dFace, 16f, TextAnchor.MiddleLeft);
            dHdr.gameObject.AddComponent<LayoutElement>().minHeight = 68f;
            var dhHit = dHdr.gameObject.AddComponent<Image>();
            dhHit.color = Color.clear; dhHit.canvasRenderer.cullTransparentMesh = false;
            var dhBtn = dHdr.gameObject.AddComponent<Button>();
            UIKitBuilder.ConfigureNoNavButton(dhBtn, dhHit);

            UIKitBuilder.CreateIconGlyph("Dot", dHdr.transform, theme.circleSprite, dotCol, 34f);
            TMP_Text pTitle = UIKitBuilder.CreateLabel("Title", dHdr.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, partId, false, scale, theme);
            pTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Image chev = UIKitBuilder.CreateIconGlyph("Chevron", dHdr.transform, theme.iconChevronDown, theme.umber, 36f);

            GameObject body = UIKitBuilder.CreateChild("Body", dFace, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var bLe = body.GetComponent<LayoutElement>();
            var bGrp = body.GetComponent<CanvasGroup>();
            var bVlg = body.GetComponent<VerticalLayoutGroup>();
            bVlg.padding = new RectOffset(50, 0, 2, 4);
            bVlg.childControlWidth = true; bVlg.childControlHeight = true;
            bVlg.childForceExpandWidth = true; bVlg.childForceExpandHeight = false;
            TMP_Text pBody = UIKitBuilder.CreateLabel("BodyText", body.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.TopLeft, "Description", true, scale, theme);
            acc.Wire(dhBtn, chev.rectTransform, bLe, bGrp, audio, startExpanded: false, widthFallback: 660f);

            // Undiscovered dashed placeholder row
            GameObject uCard = UIKitBuilder.CreateChild($"PartUndiscovered_{partId}", content, typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            uCard.GetComponent<LayoutElement>().minHeight = 96f;
            var uBg = uCard.GetComponent<Image>();
            uBg.sprite = theme.cardSprite; uBg.type = Image.Type.Sliced; uBg.color = theme.ivory; uBg.raycastTarget = false;
            GameObject uDash = UIKitBuilder.CreateChild("DashedBorder", uCard.transform, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
            uDash.GetComponent<LayoutElement>().ignoreLayout = true;
            UIKitBuilder.StretchFull(uDash.GetComponent<RectTransform>());
            uDash.GetComponent<UIDashedRoundedBorder>().Configure(theme.taupe, 44f, 6f, 22f, 14f);
            var uHlg = uCard.GetComponent<HorizontalLayoutGroup>();
            uHlg.padding = new RectOffset(28, 28, 16, 16);
            uHlg.childAlignment = TextAnchor.MiddleLeft;
            uHlg.childControlWidth = true; uHlg.childControlHeight = true;
            uHlg.childForceExpandWidth = true; uHlg.childForceExpandHeight = false;
            TMP_Text uLabel = UIKitBuilder.CreateLabel("Label", uCard.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "Undiscovered Part", false, scale, theme);

            dCard.SetActive(false);

            rows[i] = new PartsSheetView.PartRowRefs
            {
                partId = partId,
                discoveredCard = dCard,
                accordion = acc,
                titleLabel = pTitle,
                bodyLabel = pBody,
                undiscoveredCard = uCard,
                undiscoveredLabel = uLabel
            };
        }

        card.SetActive(false);
        view.Wire(coord, dismiss, null, card, cRect, cGroup, hdrTitle, rows);
        return host;
    }

    private static GameObject BuildConditionsSheet(
        Transform safe, PlantARHudCoordinator coord, OutsideTapDismissController dismiss,
        UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_ConditionsSheet", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ConditionsSheetView>();

        // Right-anchored card ONLY — NO full-screen backdrop button (outside clicks auto-commit & pass through).
        GameObject card = UIKitBuilder.CreateStickerCard("ConditionsModalCard", host.transform, theme, theme.ivory, theme.walnut, theme.chestnut, out RectTransform face, out _, 14f);
        var cGroup = card.AddComponent<CanvasGroup>();
        var cRect = card.GetComponent<RectTransform>();
        cRect.anchorMin = cRect.anchorMax = new Vector2(1f, 0.52f);
        cRect.pivot = new Vector2(1f, 0.5f);
        cRect.anchoredPosition = new Vector2(-206f, -ZoomSliderDrawerView.FabRestOffsetY + 60f);
        cRect.sizeDelta = new Vector2(824f, 0f);
        card.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        UIKitBuilder.CreateRightPointerTriangle("ConditionsTriangleConnector", card.transform, theme, theme.ivory, theme.chestnut,
            new Vector2(1f, 0f), new Vector2(-4f, 92f), 48f);

        var cVlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        cVlg.padding = new RectOffset(32, 32, 26, 28);
        cVlg.spacing = 20f;
        cVlg.childControlWidth = true; cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true; cVlg.childForceExpandHeight = false;

        VerticalLayoutGroup hdrCol = UIKitBuilder.CreateVCol("Header", face, 6f);
        TMP_Text title = UIKitBuilder.CreateLabel("Title", hdrCol.transform, theme.fontDisplay, theme.headingSize, theme.chestnut, TextAlignmentOptions.Left, "Conditions", false, scale, theme);
        TMP_Text notice = UIKitBuilder.CreateLabel("Notice", hdrCol.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "Changing conditions resets the timeline to Day 0", true, scale, theme);

        // Water Notched Slider (0..2)
        VerticalLayoutGroup wCol = UIKitBuilder.CreateVCol("WaterBlock", face, 10f);
        TMP_Text waterLabel = UIKitBuilder.CreateLabel("WaterLabel", wCol.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Water: Adequate", false, scale, theme);
        UIDiscreteNotchSlider waterSlider = CreateNotchedSlider("WaterSlider", wCol.transform, theme, 3, theme.slateBlue,
            new[] { theme.iconWaterOff, theme.iconWaterDrop, theme.iconWaterExcess },
            new Color[] { theme.umber, theme.slateBlue, theme.slateBlueDark });

        // Light Notched Slider (0..1)
        VerticalLayoutGroup lCol = UIKitBuilder.CreateVCol("LightBlock", face, 10f);
        TMP_Text lightLabel = UIKitBuilder.CreateLabel("LightLabel", lCol.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Light: Adequate", false, scale, theme);
        UIDiscreteNotchSlider lightSlider = CreateNotchedSlider("LightSlider", lCol.transform, theme, 2, theme.honeyGold,
            new[] { theme.iconMoon, theme.iconSun },
            new Color[] { theme.umber, theme.honeyGold });

        // Equal-width Cancel + Done actions
        HorizontalLayoutGroup btnRow = UIKitBuilder.CreateHRow("ActionsRow", face, 20f, TextAnchor.MiddleCenter, expandW: true);
        UIButtonVisual cancelBtn = UIKitBuilder.CreateStickerButton("CancelBtn", btnRow.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "Cancel", null, 96f, 114f, theme.taupe);
        UIButtonVisual doneBtn = UIKitBuilder.CreateStickerButton("DoneBtn", btnRow.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "Done", null, 96f, 114f, theme.chestnut);

        card.SetActive(false);
        view.Wire(coord, dismiss, null, card, cRect, cGroup, title, notice, waterLabel, waterSlider, lightLabel, lightSlider, cancelBtn, doneBtn);
        return host;
    }

    private static UIDiscreteNotchSlider CreateNotchedSlider(
        string name, Transform parent, UITheme theme, int steps, Color fillColor,
        Sprite[] stepIcons, Color[] stepColors)
    {
        GameObject root = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(Image), typeof(LayoutElement), typeof(UIDiscreteNotchSlider));
        var le = root.GetComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = 104f;
        var hit = root.GetComponent<Image>();
        hit.color = Color.clear;
        hit.canvasRenderer.cullTransparentMesh = false;

        GameObject rail = UIKitBuilder.CreateChild("Rail", root.transform, typeof(Image));
        var railRect = rail.GetComponent<RectTransform>();
        railRect.anchorMin = new Vector2(0f, 0.5f);
        railRect.anchorMax = new Vector2(1f, 0.5f);
        railRect.offsetMin = new Vector2(51f, -15f);
        railRect.offsetMax = new Vector2(-51f, 15f);
        var railImg = rail.GetComponent<Image>();
        railImg.sprite = theme.pillSprite; railImg.type = Image.Type.Sliced; railImg.color = theme.sandstone; railImg.raycastTarget = false;

        GameObject fill = UIKitBuilder.CreateChild("Fill", rail.transform, typeof(Image));
        var fillRect = fill.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(fillRect);
        var fillImg = fill.GetComponent<Image>();
        fillImg.sprite = theme.pillSprite; fillImg.type = Image.Type.Sliced; fillImg.color = fillColor; fillImg.raycastTarget = false;

        for (int i = 0; i < steps; i++)
        {
            float t = steps <= 1 ? 0f : i / (float)(steps - 1);
            GameObject notch = UIKitBuilder.CreateChild($"Notch_{i}", rail.transform, typeof(Image));
            var nr = notch.GetComponent<RectTransform>();
            nr.anchorMin = nr.anchorMax = new Vector2(t, 0.5f);
            nr.sizeDelta = new Vector2(20f, 44f);
            var nImg = notch.GetComponent<Image>();
            nImg.sprite = theme.pillSprite; nImg.type = Image.Type.Sliced; nImg.color = theme.taupe; nImg.raycastTarget = false;
        }

        GameObject thumb = UIKitBuilder.CreateChild("Thumb", rail.transform, typeof(Image));
        var tRect = thumb.GetComponent<RectTransform>();
        tRect.anchorMin = tRect.anchorMax = new Vector2(0.5f, 0.5f);
        tRect.sizeDelta = new Vector2(102f, 102f);
        var tBg = thumb.GetComponent<Image>();
        tBg.sprite = theme.cardSprite; tBg.type = Image.Type.Sliced; tBg.color = theme.ivory; tBg.raycastTarget = false;

        GameObject tBorder = UIKitBuilder.CreateChild("Border", thumb.transform, typeof(Image));
        UIKitBuilder.StretchFull(tBorder.GetComponent<RectTransform>());
        var tbImg = tBorder.GetComponent<Image>();
        tbImg.sprite = theme.cardOutlineSprite; tbImg.type = Image.Type.Sliced; tbImg.color = theme.espresso; tbImg.raycastTarget = false;

        Image icon = UIKitBuilder.CreateIconGlyph("Icon", thumb.transform, stepIcons[Mathf.Min(1, stepIcons.Length - 1)], stepColors[Mathf.Min(1, stepColors.Length - 1)], 52f);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        var slider = root.GetComponent<UIDiscreteNotchSlider>();
        slider.Wire(railRect, fillRect, fillImg, tRect, icon, steps);
        slider.ConfigureVisuals(fillColor, stepIcons, stepColors);
        return slider;
    }

    private static GameObject SaveModulePrefab(GameObject obj, string assetPath)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, assetPath);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    private static void WireRootHudFromModules(
        Transform safe,
        GameObject scanPrefab, GameObject hotspotPrefab, GameObject activePrefab,
        GameObject partsPrefab, GameObject condPrefab, GameObject tabPrefab,
        GameObject helpPrefab, GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio,
        OutsideTapDismissController dismiss, PlantARViewportController viewport)
    {
        GameObject scan = (GameObject)PrefabUtility.InstantiatePrefab(scanPrefab, safe);
        GameObject hotspot = (GameObject)PrefabUtility.InstantiatePrefab(hotspotPrefab, safe);
        GameObject active = (GameObject)PrefabUtility.InstantiatePrefab(activePrefab, safe);
        GameObject parts = (GameObject)PrefabUtility.InstantiatePrefab(partsPrefab, safe);
        GameObject cond = (GameObject)PrefabUtility.InstantiatePrefab(condPrefab, safe);
        GameObject tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, safe);
        GameObject help = (GameObject)PrefabUtility.InstantiatePrefab(helpPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        var partsFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/PartsFab") as RectTransform;
        var condFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/ConditionsFab") as RectTransform;

        BindField(scan.GetComponent<ScanOverlayView>(), "coordinator", coord);
        BindField(tab.GetComponent<BottomTabBarView>(), "coordinator", coord);
        BindField(help.GetComponent<HelpScreenView>(), "coordinator", coord);
        BindField(toast.GetComponent<ToastOverlayView>(), "coordinator", coord);

        var hotspotView = hotspot.GetComponent<HotspotLayerView>();
        hotspotView.BindRuntimeServices(coord, viewport);

        var activeView = active.GetComponent<ActiveARHudView>();
        activeView.BindRuntimeCoordinator(coord);

        var zoomView = active.GetComponent<ZoomSliderDrawerView>();
        zoomView.BindRuntimeServices(coord, dismiss);

        var partsView = parts.GetComponent<PartsSheetView>();
        partsView.BindRuntimeServices(coord, dismiss, partsFabRect);

        var condView = cond.GetComponent<ConditionsSheetView>();
        condView.BindRuntimeServices(coord, dismiss, condFabRect);

        foreach (UIAccordionItem acc in help.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
        foreach (UIAccordionItem acc in active.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
        foreach (UIAccordionItem acc in parts.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
    }

    private static void BindField(Object target, string propertyName, Object value)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireIntoScene(UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        BeanImageTracker tracker = roots.SelectMany(r => r.GetComponentsInChildren<BeanImageTracker>(true)).Single();

        if (Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Length == 0)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        foreach (GameObject oldHud in roots.Where(r => r.GetComponent<PlantARHudCoordinator>() != null).ToArray())
            Object.DestroyImmediate(oldHud);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "PlantARHudCanvas";

        var coord = instance.GetComponent<PlantARHudCoordinator>();
        var results = instance.GetComponent<ExperimentResultManager>();
        var progress = instance.GetComponent<PlayerProgressStore>();
        var audio = instance.GetComponent<UIAudioPlayer>();
        coord.Wire(theme, text, tracker, results, audio, progress);
        coord.SetScaleConfig(scale);
        audio.Wire(instance.GetComponent<AudioSource>(), sounds);

        EditorUtility.SetDirty(instance);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void VerifyPhase3Instance(UITheme theme)
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject beanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BeanAnchorPath)
            ?? throw new InvalidOperationException($"Missing {BeanAnchorPath}");

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
        GameObject mockBean = (GameObject)PrefabUtility.InstantiatePrefab(beanPrefab);

        try
        {
            var canvas = instance.GetComponent<Canvas>();
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var progress = instance.GetComponent<PlayerProgressStore>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var scan = instance.GetComponentInChildren<ScanOverlayView>(true);
            var hotspot = instance.GetComponentInChildren<HotspotLayerView>(true);
            var active = instance.GetComponentInChildren<ActiveARHudView>(true);
            var zoom = instance.GetComponentInChildren<ZoomSliderDrawerView>(true);
            var parts = instance.GetComponentInChildren<PartsSheetView>(true);
            var cond = instance.GetComponentInChildren<ConditionsSheetView>(true);
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

            var mockPlant = mockBean.GetComponent<PlantGrowthController>()
                ?? throw new InvalidOperationException("BeanAnchor.prefab missing PlantGrowthController.");
            var timeline = mockBean.GetComponentInChildren<GrowthTimeline>(true)
                ?? throw new InvalidOperationException("BeanAnchor.prefab missing GrowthTimeline.");

            Invoke(timeline, "Awake");
            Invoke(mockPlant, "Start");
            mockPlant.SetTrackingAvailable(true);
            mockPlant.SetObservationProgress(0.42f); // Day 2

            Invoke(progress, "Awake");
            Invoke(coord, "Awake");
            Invoke(hotspot, "Awake");
            Invoke(active, "Awake");
            Invoke(zoom, "Awake");
            Invoke(parts, "Awake");
            Invoke(cond, "Awake");
            Invoke(toast, "Awake");

            Invoke(coord, "OnEnable");
            Invoke(scan, "OnEnable");
            Invoke(hotspot, "OnEnable");
            Invoke(active, "OnEnable");
            Invoke(zoom, "OnEnable");
            Invoke(parts, "OnEnable");
            Invoke(cond, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(toast, "OnEnable");

            progress.ResetPillar(ProgressPillar.All, results);

            // Simulate marker locked onto mockBean
            typeof(PlantARHudCoordinator)
                .GetMethod("OnGrowthSelectionChanged", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(coord, new object[] { mockPlant, true });

            var scanVisual = scan.transform.Find("VisualRoot")?.gameObject;
            var activeVisual = active.transform.Find("VisualRoot")?.gameObject
                ?? throw new InvalidOperationException("ActiveARHud missing VisualRoot.");
            var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject
                ?? throw new InvalidOperationException("BottomTabBar missing TabBarRoot.");

            if (scanVisual != null && scanVisual.activeSelf)
                throw new InvalidOperationException("[Phase3] ScanOverlay must hide once Active AR plant is selected.");
            if (!activeVisual.activeSelf || !tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase3] ActiveARHud and BottomTabBar must be visible on Active AR.");

            var helpBtn = activeVisual.transform.Find("HelpBtn")?.GetComponent<Button>();
            var partsFab = activeVisual.transform.Find("FabColumnAnchor/PartsFab")?.GetComponent<Button>();
            var zoomFab = activeVisual.transform.Find("FabColumnAnchor/ZoomFab")?.GetComponent<Button>();
            var condFab = activeVisual.transform.Find("FabColumnAnchor/ConditionsFab")?.GetComponent<Button>();

            var pbFace = (RectTransform)activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard/Face");
            var pbRow = (RectTransform)pbFace.Find("PlaybackRow");
            var savePrompt = (RectTransform)pbFace.Find("SaveReadyPrompt");
            var saveBar = (RectTransform)pbFace.Find("SaveBar");

            var playBtn = pbRow.Find("PlayPauseBtn")?.GetComponent<Button>();
            var speedBtn = pbRow.Find("SpeedBtn")?.GetComponent<Button>();
            var replayBtn = saveBar.Find("ReplayBtn")?.GetComponent<Button>();
            var galleryBtn = saveBar.Find("CenterActions/GalleryBtn")?.GetComponent<Button>();
            var saveShutterBtn = saveBar.Find("CenterActions/SaveShutterBtn")?.GetComponent<Button>();
            var toggleHotspotsBtn = saveBar.Find("CenterActions/ToggleHotspotsBtn")?.GetComponent<Button>();

            var narAcc = activeVisual.transform.Find("BottomDockAboveTabBar/NarrationAccordionCard")?.GetComponent<UIAccordionItem>();
            if (narAcc == null || !narAcc.IsExpanded)
                throw new InvalidOperationException("[Phase3] NarrationAccordionCard must start expanded by default.");

            // Check 1: Active AR Default + Containment (SaveBar STRICTLY inside PlaybackAndSaveCard/Face) + Raycast
            UIValidationHarness.AssertChildrenInsideContainer(pbFace, pbRow, saveBar);
            UIValidationHarness.AssertChildrenInsideContainer(pbFace,
                (RectTransform)replayBtn.transform,
                (RectTransform)galleryBtn.transform,
                (RectTransform)saveShutterBtn.transform,
                (RectTransform)toggleHotspotsBtn.transform);
            UIValidationHarness.AssertButtonsRaycastable(canvas,
                helpBtn, partsFab, zoomFab, condFab,
                playBtn, speedBtn, replayBtn, galleryBtn, saveShutterBtn, toggleHotspotsBtn);

            galleryBtn.onClick.Invoke();
            if (!toast.IsShowing || toast.CurrentMessage != coord.Text.toasts.saveOneFirst)
                throw new InvalidOperationException($"[Phase3] SoftLocked Gallery tap expected '{coord.Text.toasts.saveOneFirst}', got '{toast.CurrentMessage}'.");
            toast.HideImmediate();

            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_active_default.png", theme.darkRoast);

            // Check 2: Collapsed Narration
            narAcc.SetExpanded(false, playAudio: false, animate: false);
            var narTitle = activeVisual.transform.Find("BottomDockAboveTabBar/NarrationAccordionCard/Face/Header/Title")?.GetComponent<TMP_Text>();
            if (narTitle == null || narTitle.text != "Day 2")
                throw new InvalidOperationException($"[Phase3] Collapsed narration title expected 'Day 2', got '{narTitle?.text}'.");
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_active_collapsed.png", theme.darkRoast);
            narAcc.SetExpanded(true, playAudio: false, animate: false);

            // Check 3: Day 5 Save-Ready
            mockPlant.SetObservationProgress(1f);
            BroadcastNow(coord);
            if (!savePrompt.gameObject.activeSelf)
                throw new InvalidOperationException("[Phase3] SaveReadyPrompt must appear at Day 5 unsaved.");
            UIValidationHarness.AssertChildrenInsideContainer(pbFace, savePrompt, saveBar);
            var saveVisual = saveShutterBtn.GetComponent<UIButtonVisual>();
            if (saveVisual.CurrentState != UIButtonVisual.InteractionState.Enabled)
                throw new InvalidOperationException("[Phase3] SaveShutterBtn must be Enabled at Day 5 unsaved.");
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_active_saveready.png", theme.darkRoast);

            // Check 4: TrackingLost Non-Blocking (HelpBtn + BottomTabBar MUST stay raycastable!)
            coord.SetSystemState(SystemSubState.TrackingLost);
            var lostBanner = activeVisual.transform.Find("TrackingLostReticleBanner");
            if (lostBanner == null || !lostBanner.gameObject.activeSelf)
                throw new InvalidOperationException("[Phase3] TrackingLostReticleBanner must be visible during TrackingLost.");
            foreach (Graphic g in lostBanner.GetComponentsInChildren<Graphic>(true))
            {
                if (g.raycastTarget)
                    throw new InvalidOperationException($"[Phase3] TrackingLost graphic '{g.name}' must have raycastTarget = false.");
            }
            var pbGroup = activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard")?.GetComponent<CanvasGroup>();
            if (pbGroup == null || Mathf.Abs(pbGroup.alpha - 0.40f) > 0.02f)
                throw new InvalidOperationException($"[Phase3] PlaybackAndSaveCard alpha expected 0.40 during TrackingLost, got {pbGroup?.alpha}.");

            var tabAr = tabBarRoot.transform.Find("TabAR")?.GetComponent<Button>();
            var tabProg = tabBarRoot.transform.Find("TabProgress")?.GetComponent<Button>();
            UIValidationHarness.AssertButtonsRaycastable(canvas, helpBtn, tabAr, tabProg);
            string p4 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_active_trackinglost.png", theme.darkRoast);
            coord.SetSystemState(SystemSubState.None);

            // Check 5: Parts Popover (2/5 discovered + sibling HUD pass-through!)
            coord.ExplorePart("SeedCoat");
            coord.ExplorePart("Root");
            toast.HideImmediate();
            coord.OpenSheet(HudSheet.Parts);
            UIValidationHarness.AssertButtonsRaycastable(canvas, helpBtn, playBtn, toggleHotspotsBtn);
            var partsTitle = parts.transform.Find("PartsModalCard/Face/Title")?.GetComponent<TMP_Text>();
            if (partsTitle == null || partsTitle.text != "Parts (2/5)")
                throw new InvalidOperationException($"[Phase3] Parts title expected 'Parts (2/5)', got '{partsTitle?.text}'.");
            string p5 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_parts_popover.png", theme.darkRoast);
            coord.CloseSheet();

            // Check 6: Zoom Stationary-Thumb Drawer (1.8x)
            zoom.SetZoomImmediate(1.8f);
            zoom.OpenDrawer(animate: false);
            if (!zoom.IsOpen || zoom.ReadoutLabel.text != "1.8×")
                throw new InvalidOperationException($"[Phase3] Zoom readout expected '1.8×', got '{zoom.ReadoutLabel?.text}'.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, helpBtn, playBtn);
            string p6 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_zoom_drawer.png", theme.darkRoast);
            zoom.CloseDrawer(animate: false);

            // Check 7: Conditions Popover + Cancel Revert
            coord.OpenSheet(HudSheet.Conditions);
            cond.SetSlidersForTest(2, 0); // ExcessWater, NoLight
            if (mockPlant.Condition != WaterCondition.ExcessWater || mockPlant.Light != LightCondition.NoLight)
                throw new InvalidOperationException("[Phase3] Conditions sliders failed to update PlantGrowthController.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, cond.CancelButton, cond.DoneButton, toggleHotspotsBtn);
            string p7 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_conditions_popover.png", theme.darkRoast);
            cond.CancelButton.onClick.Invoke();
            if (mockPlant.Condition != WaterCondition.AdequateWater || mockPlant.Light != LightCondition.AdequateLight)
                throw new InvalidOperationException("[Phase3] Conditions Cancel must restore pre-open Water & Light snapshot.");

            // Check 8: Hotspot Callout + Delayed 5/5 Celebration
            mockPlant.SetObservationProgress(1f);
            BroadcastNow(coord);
            coord.ExplorePart("LateralRoots");
            coord.ExplorePart("Hypocotyl");
            toast.HideImmediate();

            CelebrationRequest firedCelebration = null;
            Action<CelebrationRequest> handler = req => firedCelebration = req;
            coord.CelebrationRequested += handler;
            try
            {
                hotspot.SelectPinForPreview("Cotyledons");
                toast.HideImmediate();
                if (firedCelebration != null)
                    throw new InvalidOperationException("[Phase3] 5/5 Celebration must wait until the last Hotspot callout closes.");
                if (hotspot.CalloutCard == null || !hotspot.CalloutCard.activeSelf)
                    throw new InvalidOperationException("[Phase3] PinCalloutCard did not open for Cotyledons.");
                UIValidationHarness.AssertButtonsRaycastable(canvas, hotspot.CalloutCloseButton);
                string p8 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase3_hotspot_callout.png", theme.darkRoast);

                hotspot.CalloutCloseButton.onClick.Invoke();
                if (firedCelebration == null || firedCelebration.Title != coord.Text.celebrations.allPartsTitle)
                    throw new InvalidOperationException("[Phase3] Closing 5th pin callout must fire All 5 Parts Celebration.");

                Debug.Log($"[Phase3 Gate] PASS — 8 Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}\n  - {p4}\n  - {p5}\n  - {p6}\n  - {p7}\n  - {p8}");
                EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p1));
            }
            finally
            {
                coord.CelebrationRequested -= handler;
            }
        }
        finally
        {
            Object.DestroyImmediate(mockBean);
            Object.DestroyImmediate(instance);
        }
    }

    private static void BroadcastNow(PlantARHudCoordinator coord)
    {
        typeof(PlantARHudCoordinator)
            .GetMethod("BroadcastIfChanged", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.Invoke(coord, new object[] { true });
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }
}
```

---

## Step 3.9 — Run Phase 3 Verification Gate & Visual Inspection

1. Wait for Unity to finish compiling (**0** errors in Console).
2. Click **`PlantGrowth → UI → Phase 3 - Build and Verify Gate`**.
3. Confirm Console prints **`[Phase3 Gate] PASS`**, and visually inspect all **8** PNGs in `Tools/VerificationCaptures/` side-by-side with `plant_growth_design_system_preview.html`:
   - **`phase3_active_default.png`:** Ivory `Marker detected` pill + Moss dot top-left, Honey Help FAB top-right, 3 right-column FABs (`Parts` Moss + pulsing ring, `Zoom` Slate-Blue, `Conditions` Sienna), expanded `NarrationAccordionCard`, **and** `PlaybackRow` + `SaveBar` (`Replay` far-left, centered `Gallery` / rounded-square `SaveShutter` / borderless `ToggleHotspots`) strictly **inside** `PlaybackAndSaveCard`. `BottomTabBar` is visible beneath the dock.
   - **`phase3_active_collapsed.png`:** `NarrationAccordionCard` collapses cleanly to `"Day 2"` with chevron rotated down/up accordingly and zero leftover gap.
   - **`phase3_active_saveready.png`:** Inline `"New condition ready! Tap [camera] to collect."` prompt renders cleanly between `PlaybackRow` and `SaveBar` inside `PlaybackAndSaveCard`, and `SaveShutterBtn` glows Chestnut with active attention ring.
   - **`phase3_active_trackinglost.png`:** Centered Chestnut reticle + Honey `"Marker lost — align card to resume"` banner, **no** dark blocking scrim, **only** `PlaybackAndSaveCard` dimmed to `40%`, top-left pill shows Honey dot + `"Marker not detected"`, and `HelpBtn` + `BottomTabBar` remain bright and clickable.
   - **`phase3_parts_popover.png`:** Right-anchored card with Chestnut right-pointing triangle tail aligned to `PartsFab`, `"Parts (2/5)"` header, 2 discovered accordion rows, 3 dashed `"Undiscovered Part"` rows, zero backdrop scrim.
   - **`phase3_zoom_drawer.png`:** `ZoomInplaceTrack` (`162×530`) expands with `3.0×` / `1.0×` labels, active thumb centered at `ZoomFab`'s spot showing Dark Roast `"1.8×"` badge, `PartsFab` and `ConditionsFab` shifted outward cleanly with zero overlap.
   - **`phase3_conditions_popover.png`:** Right-anchored card with triangle tail aligned to `ConditionsFab`, `"Conditions"` + reset notice, notched Water (3 notches) & Light (2 notches) sliders with icon thumbs, equal-width `Cancel` / `Done` sticker buttons.
   - **`phase3_hotspot_callout.png`:** 5 colored anatomical pins on specimen stage with selected `Cotyledons` scaled `1.25×` + NameTag, left-anchored Ivory/Chestnut `PinCalloutCard` with title, description, and `×` close button.

---

## Step 3.10 — Live Play Mode Smoke Test

Press **Play** in Unity Editor (with `AR_BeanTracking.unity` open) and test end-to-end:

1. **Tracking & Active AR Transition:** Scan the mung bean marker card (or use XR Simulation environment). Confirm `ScanOverlay` swaps cleanly to `ActiveARHud` + `BottomTabBar` + `HotspotLayer`.
2. **Narration Accordion:** Tap the `Day X · Stage` header to verify smooth `0.24s` collapse/expand, chevron rotation, and dynamic header title swap (`"Day X"` ↔ `"Day X · Stage"`).
3. **Playback & `SoftLocked` Feedback:** Tap **Play** — confirm the timeline animates smoothly. While playing, tap **Parts**, **Conditions**, **Gallery**, and **SaveShutter** and confirm each stays clickable and displays **`"Pause playback first"`**. Tap **Speed** to cycle `0.5× → 1× → 2×`. Pause, drag the scrubber to Day 0, and confirm **Replay** shows **`"Already at Day 0"`**; scrub to Day 2 and tap **Replay** to watch the `0.48s` CCW arrow spin.
4. **Zoom Stationary-Thumb Drawer:** Tap **Zoom** FAB — confirm the thumb stays stationary under your finger/cursor while `Parts`/`Conditions` move out. Drag vertically `1.0× ↔ 3.0×` and verify both the Dark Roast badge and 3D plant scale update live. Tap outside on **Toggle Hotspots** and confirm Zoom closes **and** Hotspots toggles in **one tap**.
5. **Parts Popover Outside-Tap Pass-Through:** Tap **Parts** FAB, expand a discovered part, then tap directly on **Play** or **Help** — confirm the popover closes while the tapped button executes immediately in the same tap.
6. **Conditions Popover & Cancel Revert:** Open **Conditions**, move Water/Light sliders (verify timeline resets to Day 0 and plant morphology updates), tap **Cancel** (confirm previous Water/Light restored), reopen, change sliders, tap outside on a HUD control (confirm auto-commit + click-through).
7. **Hotspots & Delayed `5/5` Celebration:** Tap pins as the plant grows through Day 5. On the **5th** undiscovered pin, confirm the `PinCalloutCard` opens **first**, and the **All 5 Parts Explored!** celebration fires only **after** you tap `×` (or tap empty viewport).
8. **Day 5 Snap-to-Gallery Choreography:** Scrub to Day 5, tap **SaveShutter** — verify the 4-layer DSLR shutter sound plays, the Warm Ivory flash (`0.16s`) triggers, the captured frame flies into **Gallery** (`0.50s`), the badge count increments **only after landing**, and **Gallery** performs its catch-bump + badge-pop!

Once Step 3.9 and Step 3.10 pass cleanly, you are ready for **Phase 4 (Gallery `View 6` & Comparison `View 7`)**!
