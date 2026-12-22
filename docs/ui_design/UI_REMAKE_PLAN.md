# PlantGrowth AR — From-Scratch UI Remake Plan (`UI_REMAKE_PLAN.md`)

> [!IMPORTANT]
> **Sources of Truth:** [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md) (`1280 × 2772` baseline, `k = 3.67816×`, `1.00 em = 44 uPx`), [UI_ANIMATIONS.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_ANIMATIONS.md), and [plant_growth_design_system_preview.html](file:///C:/Users/Nguy%E1%BB%85n%20H%E1%BB%93ng%20V%C3%A2n/.gemini/antigravity/brain/c40b037d-6401-4458-890e-9ba5de67c347/plant_growth_design_system_preview.html).  
> **Companion Execution Guide:** [UI_REMAKE_PHASE0_1_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE0_1_TUTORIAL.md).

## Confirmed Design Decisions

1. **Strict Spec Conformance (`BottomTabBar`):** `BottomTabBar` is **hidden** on `Scan`, `Comparison`, `Help`, and `Quiz: Playing`, and shown on `Active AR`, `Parts`, `Zoom`, `Conditions`, `Quiz` (`Confirm` / `Review` / `OutOfLives` / `Summary`), and `Progress` (exact match to [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md#L206)).
2. **Legacy Removal (`GrowthUICanvas`):** Delete `GrowthUICanvas` from [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) and delete all 7 legacy root UI / auto-bootstrapper scripts (`GrowthUIController.cs`, `ExperimentComparisonUI.cs`, `PlantHotspots.cs`, `PlantQuiz.cs`, `PlantRunLayout.cs`, `PlantViewGestures.cs`, `PlantZoomControl.cs`) completely in Phase 0.
3. **Why Remake Instead of Patch:** The previous builder pass placed `SaveReadyBanner` and `SaveBar` (`ReplayBtn`, `GalleryBtn`, `SaveSnapBtn`, `HotspotsBtn`) outside `PlaybackBar`, inverted the `ScanOverlay` corner brackets, allowed `SystemModalLayer`'s full-screen scrim to block clicks when tracking was lost, disabled raycasts on soft-locked buttons, left `ActiveARHud` enabled over `ScanOverlay` in Edit Mode, and left several `HorizontalLayoutGroup` / `ScrollRect` containers unexpanded or unclickable. Modular per-screen prefabs + a per-phase screenshot/raycast/containment gate eliminate those failure modes cleanly.

---

## Section 1 — Keep vs. Rebuild Boundary

| Scope | Decision | Exact Paths / Symbols |
| --- | --- | --- |
| **AR Foundation / ARCore & 3D Growth Logic** | **Keep untouched** | `Assets/Scripts/BeanImageTracker.cs` (`ARTrackedImageManager`, `ARSession`, `XR Origin`, `Main Camera`), `PlantGrowthController.cs` (`GrowthTimeline.cs`, `GrowthAxis.cs`, `GrowthCanopy.cs`), `ExperimentResult.cs`, `ExperimentResultManager.cs`, `WaterCondition.cs`, `LightCondition.cs`, `PlantARViewportController.cs`, `SafeArea.cs` |
| **Spec-Verified Assets & JSON Data** | **Keep untouched** | [export_preview_icons.py](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Tools/export_preview_icons.py), `Assets/UI/PlantGrowth/Icons/` (`45/45` `256×256` RGBA PNGs), `Fonts/` (Nunito / Nunito Sans SDFs), `Shapes/` (9-slice cards/outlines/pills/circles), [PlantUIText.json](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Resources/PlantUIText.json), [PlantQuiz.json](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Resources/PlantQuiz.json), [PlantUIScaleConfig.json](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Resources/PlantUIScaleConfig.json), `UITheme`, `UITextCatalog`, `UIScaleConfig`, `UISoundCatalog`, `UIAudioPlayer`, `PlayerProgressStore`, `BuildUIFoundation.cs`, and the 9 base foundation prefabs in `Assets/Prefabs/UI/PlantGrowth/` |
| **Core Runtime Infrastructure** | **Retain & upgrade** | Move into `Assets/Scripts/PlantGrowth/UI/Core/`: `PlantARHudState.cs`, `PlantARHudCoordinator.cs`, `UIScaledElement.cs`, `UIScreenRouter.cs`, `UIScreenRouteState.cs`, `UITransitionHelper.cs`, `UIButtonVisual.cs` (upgrade to 3-state `InteractionState`), `UIMaskedFillBar.cs`, `UILongPressTrigger.cs`, `UIAttentionRing.cs`; add `OutsideTapDismissController.cs` and `UIAccordionItem.cs` |
| **Legacy & Monolithic UI Layer** | **Delete & rebuild** | Delete `GrowthUICanvas` from scene; delete the 7 legacy root scripts (`GrowthUIController`, `ExperimentComparisonUI`, `PlantHotspots`, `PlantQuiz`, `PlantRunLayout`, `PlantViewGestures`, `PlantZoomControl`); delete the 25 old UI view scripts (`ActiveARHudView`, `ARHudHeaderView`, `BottomTabBarView`, `CelebrationModalView`, `CompactZoomPillView`, `ComparisonModalView`, `ComparisonScreenView`, `ConditionSheetView`, `ConfirmDialogView`, `EarthConditionSheetView`, `EarthScanOverlayView`, `GalleryView`, `GestureHintView`, `HelpScreenView`, `HelpSheetView`, `PartsSheetView`, `Phase4ModalPlaceholderView`, `PlantHotspotsView`, `PlaybackDockView`, `ProgressView`, `QuizModalView`, `QuizScreenView`, `ScanOverlayView`, `SystemModalView`, `ToastOverlayView`, `UIHotspotPin`); delete the 8 old editor builders/auditors (`BuildEarthUIHelpers`, `BuildEarthUIScreens.Core`, `BuildEarthUIScreens`, `BuildPhase2Hud`, `BuildPhase3ViewportTools`, `BuildPhase4Modals`, `BuildPlantGrowthUI`, `VerifyPhase5UI`); delete `PlantARHudCanvas.prefab`, `UI_ComparisonModal.prefab`, `UI_QuizModal.prefab`, `UI_HotspotPin.prefab` |

---

## Section 2 — Five Architectural Rules Baked In From Day 1

1. **Modular Per-Screen Prefabs + Safe Layout Primitives (`UIKitBuilder`)**
   - Build one compact Editor script & prefab per logical view under `Assets/Scripts/Editor/PlantGrowthUI/Builders/` and `Assets/Prefabs/UI/PlantGrowth/Screens/`, mounted into one root `PlantARHudCanvas.prefab` (zero 1,300-line monolithic builder files).
   - Every container uses `UIKitBuilder` helpers (`CreateHRow`, `CreateVCol`, `CreateStickerCard`, `CreateScrollArea`, `CreateHeaderDivider`, `CreateCornerBracket`) that enforce explicit `childControlWidth/Height`, `ignoreLayout = true` on decorative borders/dividers, raycastable `Image(Color.clear)` + `viewport` on every `ScrollRect`, and Unity-native Y-up corner anchoring (`anchorMin = anchorMax = pivot = cornerAnchor`, `raycastTarget = false`).
2. **3-State `StickerButton` (`Enabled` / `SoftLocked` / `HardDisabled`)**
   - Replaces boolean `SetInteractable(false)` that blocked raycasts (`blocksRaycasts = false`) and swallowed feedback clicks.
   - `SoftLocked` renders muted disabled styling (`0.60` alpha, `#E3D6C6`/`#9C8B7A`) while **remaining clickable** so locked `Quiz`, `Gallery`, `Save`, `Replay`, `Parts`, and `Conditions` taps always fire their toast / guidance prompt.
   - `HardDisabled` turns off raycasts strictly when input must be ignored (e.g., already-answered Quiz tiles while the feedback drawer is open).
3. **True Outside-Tap Pass-Through (`OutsideTapDismissController`)**
   - `Parts`, `Conditions`, and `Zoom` popovers have **no** full-screen `Backdrop` button swallowing sibling HUD clicks.
   - A lightweight Input System listener (`Pointer.current.press.wasPressedThisFrame`) checks `RectTransformUtility.RectangleContainsScreenPoint`; tapping outside the active popover auto-commits and closes it while letting the underlying button (`Toggle Hotspots`, `Play/Pause`, `Save`, or a pin) execute in the same tap.
4. **Strict Non-Blocking vs. Blocking Overlay Separation**
   - `TrackingLostBanner` lives inside the Active AR layer with `raycastTarget = false` (dimming only `PlaybackAndSaveCard` to `0.40` alpha) — it **never** enables `SystemModalLayer` or its full-screen scrim, keeping tabs and Help clickable while tracking is lost.
   - `SystemModalLayer` activates its `#26180F @ 68%` blocking scrim **strictly** for `PermissionRequest`, `PermissionDenied`, `ARUnsupported`, and `AppExited`.
5. **Mandatory Per-Phase Screenshot + Raycast + Box-Containment Gate (`UIValidationHarness`)**
   - Every phase ends by running `UIValidationHarness` on the built screen(s):
     - **Screenshot Capture (`1280 × 2772` PNGs):** Captures each built view offscreen and compares side-by-side against `plant_growth_design_system_preview.html`.
     - **Box-Containment Audit (`AssertChildrenInsideContainer`):** Fails if any child control's world corners escape its parent container card (catching out-of-box buttons like `SaveBar`).
     - **Raycast Clickability Audit (`AssertButtonsRaycastable`):** Casts `GraphicRaycaster.Raycast` at the center of every visible interactive button/slider/scroll view on the active screen and fails if a scrim, sibling card, or dead backdrop intercepts the hit.
     - **Edit-Mode Screen Preview Switcher:** `PlantGrowth → UI → Preview View → ...` lets you preview any single screen cleanly in Editor while saving `AR_BeanTracking.unity` with only `ScanOverlay` active at startup.

---

## Section 3 — Phased Remake Roadmap (Phases 0–7)

### Phase 0 — Clean Slate & Legacy Removal
- Remove `GrowthUICanvas` and old `PlantARHudCanvas` from [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity).
- Delete all 7 legacy root UI scripts (including the 5 `[RuntimeInitializeOnLoadMethod]` auto-bootstrappers), the 25 old UI view scripts, the 8 old editor builders, and the 4 obsolete composite prefabs.
- Verify `0` compile errors, `0` missing scripts on scene objects, `BuildUIFoundation.VerifyFoundation()` passes (`45/45` `256×256` icons + Nunito SDFs + 9 base prefabs), and Play Mode boots AR cleanly with zero phantom UI.

### Phase 1 — Core Runtime Primitives, Coordinator Audit & Validation Harness
- Organize `Assets/Scripts/PlantGrowth/UI/Core/` cleanly; upgrade `UIButtonVisual` (`InteractionState`: `Enabled`, `SoftLocked`, `HardDisabled`); author `OutsideTapDismissController.cs` and `UIAccordionItem.cs`; audit `PlantARHudState`, `PlantARHudCoordinator`, `UIScaledElement`, and `UIScreenRouter`.
- Author Editor `UIKitBuilder.cs` and `UIValidationHarness.cs` (`CaptureViewToPng`, `AssertChildrenInsideContainer`, `AssertButtonsRaycastable`).
- **Gate:** Build & audit a throwaway `Phase1_Sandbox` screen verifying 3-state buttons, inward `┌ ┐ └ ┘` reticle brackets, containment, raycasting, and clean `1280×2772` PNG export.

### Phase 2 — Global Shell (`View 0`), Scan (`View 1`), & Help (`View 14`)
- Build `PlantARHudCanvas` (`1280×2772`, Match Width `0`, `SafeArea`), `BottomTabBar` (`AR Lab`, `Quiz`, `Progress`, hidden on `Scan`, `Compare`, `Help`, `Quiz: Playing`), and `ToastOverlayPill` (`#26180F` border & fill).
- Build `ScanOverlay` (inward Chestnut `┌ ┐ └ ┘` reticle, `MarkerGhostCard`, `IdlePromptCard` / pulsing `DetectingPill`, Honey Help FAB) and `HelpScreen` (Parchment header + sandstone divider, working raycastable `ScrollRect` + `viewport`, `ReferenceMarkerCard`, 4 dynamic `UIAccordionItem` steps with `16:9` placeholders).
- **Gate:** Capture & inspect `1280×2772` PNGs of `Scan` (idle & detecting) and `Help`; pass raycast + containment checks.

### Phase 3 — Active AR Workspace (`View 2`), Hotspots, & 3 FAB Popovers (`Views 3–5`)
- Build `ActiveARHud` strictly matching [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md#L228-L252):
  - Top bar: `"Marker detected"` / `"Marker not detected"` pill + Honey Help FAB.
  - Right FAB column: `Parts` (Moss, badge, `0/5` `UIAttentionRing`), `Zoom` (Slate-Blue stationary-thumb `1.0×–3.0×` drawer + Dark Roast readout), `Conditions` (Sienna).
  - Bottom dock (`BottomDockAboveTabBar`): default-expanded `NarrationAccordionCard` + **one unified `PlaybackAndSaveCard`** housing `PlaybackRow`, conditional `SaveReadyPrompt`, and `SaveBar` (`Replay` far-left, centered `Gallery + badge` / rounded `SaveShutter + ✓` / borderless `ToggleHotspots`).
  - Non-blocking `TrackingLostReticleBanner` (dims `PlaybackAndSaveCard` to `0.40` without any scrim) + live `ScreenCapture` Snap-to-Gallery fly-in choreography.
- Build `HotspotLayer` (`UI_HotspotPin` prefab + `PinCalloutCard` delaying `5/5` Celebration until last callout closes), `PartsSheet` (5 dynamic accordions + dashed undiscovered + right triangle pointer), and `ConditionsSheet` (notched discrete Water `0..2` & Light `0..1` sliders, `Cancel` / `Done`), wired with `OutsideTapDismissController`.
- **Gate:** Inspect PNGs of `Active AR` (default, collapsed narration, save-ready, tracking-lost), `Parts`, `Zoom`, `Conditions`, and `Hotspot Callout`; pass containment (confirming `SaveBar` sits strictly inside `PlaybackAndSaveCard`) and raycast checks.

### Phase 4 — Gallery (`View 6`) & Comparison (`View 7`)
- Build `GalleryScreen` (Parchment header + `Edit...`, top hint row + `Compare` CTA, `2×3` grid of 6 slots with `550ms` long-press single delete + multi-select `Delete Conditions` bar, `EmptyStateCard`).
- Build `ComparisonScreen` (`A` Sienna vs `B` Slate-Blue cards topped with centered `148×148 uPx` filled leaf heroes + bold code pills + Water/Light rows, `MetricsComparisonCard` with color-matched legend, behind-bar dashed gridlines + baseline, 4 rising bar pairs + delayed values, and full-box tactile `TakeawaySpoilerCard` with full `Water + Light` names).
- **Gate:** Inspect PNGs of `Gallery` (empty, 2 selected, delete mode) and `Comparison` (hidden & revealed takeaway); pass raycast + containment checks.

### Phase 5 — Quiz Flow (`Views 8–12`) & Overall Progress (`View 13`)
- Build `QuizScreen` with unified `"Mung Bean Quiz"` Parchment header across all 5 states (`Confirm` unboxed `176 uPx` clipboard + `3` chips, `Review` unboxed `176 uPx` trophy + equal `Last Attempt` / `Best Score` cards, `Playing` `74 uPx` margins + Chestnut highlight progress bar + mask-reveal question + `2×2` tiles + slide-up feedback drawer, `OutOfLives` arched cracked hearts, `Summary` arched `192/228/192 uPx` stars + `132 uPx` score roll + `2.35s` mastery celebration).
- Build `ProgressScreen` (`"Overall Progress"` + `Celebrate`, Sand Wash hero card with dual counter-scrolling masked `LiquidTrophy` waves + `%`, 3 mastery pillar cards, `Reset All Progress`).
- **Gate:** Inspect PNGs of all 5 Quiz sub-views + Feedback Drawer + `Progress` (`0%` & `100%`); pass raycast + containment checks.

### Phase 6 — System States (`View 15`), Global Modals (`View 16`), & Editor Preview Switcher
- Build `SystemModalLayer` (blocking scrim strictly for `PermissionRequest`, `PermissionDenied`, `ARUnsupported`, Dark Roast `AppExitedScreen`), `ConfirmDialog`, and `CelebrationModal` (8-ray sunburst, ring burst, 12 confetti chips, medallion, sparkles, fanfare).
- Build `PlantGrowth → UI → Preview View` Editor menu and verify clean scene save (`ScanOverlay` startup state only).
- **Gate:** Inspect PNGs of all System cards, `ConfirmDialog`, and `CelebrationModal`; pass raycast + containment checks.

### Phase 7 — Full Multi-Scale, Audio, Runtime & Device QA Sign-Off
- Run complete `UIValidationHarness` across all 17 views × **`0.85×`, `1.00×`, `1.25×` `baseFontSize`** × **4 screen/notch profiles** (`1280×2772`, `1280×2772 Notched + 3-Btn Nav`, `1080×2340 Notched`, `720×1280`), verify all 15 `UISoundCatalog` overrides + pre-synthesized PCM buffers (4-layer DSLR `cameraSnap`, quiz chimes, ticks, fanfare), run end-to-end Play Mode/state regressions, and verify on Android hardware (`1280×2772`).
