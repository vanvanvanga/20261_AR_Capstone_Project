# UI Remake Tutorial — Phase 0 (Clean Slate) & Phase 1 (Core Primitives & Validation Harness)

> [!NOTE]
> **Goal:** Remove all legacy and broken UI layers cleanly (**Phase 0**), then build rock-solid reusable runtime primitives, safe Editor UI factories, and an automated Screenshot + Raycast + Containment harness (**Phase 1**) before building Screen 0 (`Scan` & `Help`) in Phase 2.  
> **Target Environment:** Unity `6000.6.4f1`, scene [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity), Input System (`activeInputHandler = 1`).  
> **Master Reference Plan:** [UI_REMAKE_PLAN.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PLAN.md) · **Design Spec:** [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md).

---

## Deliverables Checklist (Must Pass Before Starting Phase 2)

### Phase 0 Deliverables (Clean Slate)
- [ ] **D0.1 Clean Scene:** [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) contains **neither** `GrowthUICanvas` (legacy removed completely) **nor** the old `PlantARHudCanvas`. **`AR Session`** (`ARSession`), **`XR Origin`** (`XROrigin` + `ARTrackedImageManager` + `BeanImageTracker`, with its child `Main Camera` having `ARCameraManager` / `ARCameraBackground`), 3D plant prefabs, and `EventSystem` (`InputSystemUIInputModule`) remain intact with **0 missing scripts**.
- [ ] **D0.2 Legacy Scripts Deleted:** All 7 legacy root UI/auto-bootstrapper scripts and 25 old view scripts removed; all 8 old monolithic builder/audit scripts removed; all 4 obsolete composite prefabs removed (`PlantARHudCanvas.prefab`, `UI_ComparisonModal.prefab`, `UI_QuizModal.prefab`, `UI_HotspotPin.prefab`).
- [ ] **D0.3 Foundation Intact:** Running `PlantGrowth → UI → Phase 1 - Verify UI Foundation` prints `[VerifyFoundation] PASS` (`45/45` `256×256` icons, Nunito/Nunito Sans SDF fonts, 9 shapes, 9 base prefabs, `UITheme`, `UITextCatalog`, `UIScaleConfig`, `UISoundCatalog`), Console has **0 errors**, and entering Play Mode shows live AR camera tracking with zero phantom UI.

### Phase 1 Deliverables (Core Infrastructure & QA Harness)
- [ ] **D1.1 Clean Folders:** All retained runtime infrastructure sits in [Assets/Scripts/PlantGrowth/UI/Core/](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Core/) (`.meta` GUIDs preserved). Empty `Screens/`, `Builders/`, and `Prefabs/Screens/` folders created cleanly.
- [ ] **D1.2 3-State `UIButtonVisual`:** Supports `InteractionState.Enabled`, `SoftLocked` (muted visual styling + **clicks & toasts still fire**), and `HardDisabled` (raycasts off).
- [ ] **D1.3 `OutsideTapDismissController.cs`:** Auto-closes active popovers (`Parts`, `Conditions`, `Zoom`) on outside tap **without** consuming the click on sibling buttons underneath.
- [ ] **D1.4 `UIAccordionItem.cs`:** Smoothly expands/collapses accordions using measured `TMP_Text` height + `0° ↔ 180°` chevron + `PlayAccordionToggle()`.
- [ ] **D1.5 Audited Core Routing & Scaling:** `PlantARHudSnapshot` exposes `ShowBottomTabBar` (`false` on `Scan`, `Compare`, `Help`, `Quiz: Playing`) and `ShowBlockingSystemScrim` (`false` on `TrackingLost`).
- [ ] **D1.6 `UIKitBuilder.cs`:** Reusable safe Editor helpers for cards, buttons, FABs, scroll areas, dividers, and Unity Y-up corner brackets (`┌ ┐ └ ┘`).
- [ ] **D1.7 `UIValidationHarness.cs` + Sandbox Gate Passed:** Offscreen `1280×2772` PNG screenshot capture, parent-card containment check, and `GraphicRaycaster` clickability check verified on a throwaway `Phase1_Sandbox` screen (and sandbox removed afterward).

---

## Before You Start (Safety Checkpoint)

1. Make sure you are on branch `rehaul_ar_bean_ui` and commit or stash a clean safety snapshot before deleting files (so you can always diff or inspect old code in `git show`).
2. **Never delete or modify these AR / Simulation files:**
   - `Assets/Scripts/BeanImageTracker.cs`
   - `Assets/Scripts/PlantGrowth/`: `PlantGrowthController.cs`, `GrowthTimeline.cs`, `GrowthAxis.cs`, `GrowthCanopy.cs`, `GrowthPreviewCamera.cs`, `ExperimentResult.cs`, `ExperimentResultManager.cs`, `WaterCondition.cs`, `LightCondition.cs`
   - `Assets/Resources/`: `PlantQuiz.json`, `PlantUIText.json`, `PlantUIScaleConfig.json`
   - `Assets/UI/PlantGrowth/`: all icons, fonts, shapes, and `.asset` files (`UITheme`, `UITextCatalog`, `UIScaleConfig`, `UISoundCatalog`)
   - `Assets/Prefabs/UI/PlantGrowth/` **base 9 prefabs**: `UI_ActionPillButton`, `UI_BadgePill`, `UI_GlassCard`, `UI_IconButton`, `UI_LightCard`, `UI_MaskedProgressBar`, `UI_OptionChip`, `UI_StickerButton`, `UI_StickerCard`.

---

## Part A — Phase 0: Clean Slate & Legacy Removal

### Step 0.1 — Clean `AR_BeanTracking.unity`
1. Open [Assets/Scenes/Main/AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) in the Unity Editor.
2. In the **Hierarchy** window:
   - Select **`GrowthUICanvas`** and delete it (`Del`). *(Legacy screen removed per remake plan.)*
   - Select **`PlantARHudCanvas`** and delete it (`Del`).
3. Verify the remaining scene objects are intact:
   - **`AR Session`** (`ARSession`) & **`XR Origin`** (`XROrigin` + `ARTrackedImageManager` + `BeanImageTracker`, with its child **`Main Camera`** containing `ARCameraManager` and `ARCameraBackground`).
   - `EventSystem` has **EventSystem** and **InputSystemUIInputModule** (with `Actions Asset = DefaultInputActions`). Add or restore one via `GameObject → UI → Event System` if missing.
4. Save the scene (`Ctrl+S`).

### Step 0.2 — Delete the 7 Legacy Root Scripts
In Unity's **Project** window (`Assets/Scripts/PlantGrowth/`), delete these **7** files (deleting inside Unity removes both `.cs` and `.cs.meta` cleanly):
- `GrowthUIController.cs`
- `ExperimentComparisonUI.cs`
- `PlantHotspots.cs` *(has `[RuntimeInitializeOnLoadMethod]`)*
- `PlantQuiz.cs` *(has `[RuntimeInitializeOnLoadMethod]`)*
- `PlantRunLayout.cs` *(has `[RuntimeInitializeOnLoadMethod]`)*
- `PlantViewGestures.cs` *(has `[RuntimeInitializeOnLoadMethod]`)*
- `PlantZoomControl.cs` *(has `[RuntimeInitializeOnLoadMethod]`)*

> [!WARNING]
> **Why all 7 must go together:** The 5 scripts marked `[RuntimeInitializeOnLoadMethod]` call `FindAnyObjectByType<GrowthUIController>()` at runtime boot and would throw compile errors (`CS0246`) or inject old runtime UI if left behind.

### Step 0.3 — Delete the 26 Old UI View & Pin Scripts
Go to `Assets/Scripts/PlantGrowth/UI/` and delete **only** these 26 obsolete view/pin scripts:
- `ActiveARHudView.cs`, `ARHudHeaderView.cs`, `BottomTabBarView.cs`, `CelebrationModalView.cs`
- `CompactZoomPillView.cs`, `ComparisonModalView.cs`, `ComparisonScreenView.cs`, `ConditionSheetView.cs`
- `ConfirmDialogView.cs`, `EarthConditionSheetView.cs`, `EarthScanOverlayView.cs`, `GalleryView.cs`
- `GestureHintView.cs`, `HelpScreenView.cs`, `HelpSheetView.cs`, `PartsSheetView.cs`
- `Phase4ModalPlaceholderView.cs`, `PlantHotspotsView.cs`, `PlaybackDockView.cs`, `ProgressView.cs`
- `QuizModalView.cs`, `QuizScreenView.cs`, `ScanOverlayView.cs`, `SystemModalView.cs`
- `ToastOverlayView.cs`, `UIHotspotPin.cs`

**Confirm these 17 files STILL EXIST in `Assets/Scripts/PlantGrowth/UI/`:**
`PlantARHudCoordinator.cs`, `PlantARHudState.cs`, `PlantARViewportController.cs`, `PlayerProgressStore.cs`, `UIAttentionRing.cs`, `UIAudioPlayer.cs`, `UIButtonVisual.cs`, `UILongPressTrigger.cs`, `UIMaskedFillBar.cs`, `UIScaleConfig.cs`, `UIScaledElement.cs`, `UIScreenRouter.cs`, `UIScreenRouteState.cs`, `UISoundCatalog.cs`, `UITextCatalog.cs`, `UITheme.cs`, `UITransitionHelper.cs`.

### Step 0.4 — Delete the 8 Old Editor UI Builder & Audit Scripts
Go to `Assets/Scripts/Editor/PlantGrowthUI/` and delete these **8** files:
- `BuildEarthUIHelpers.cs`, `BuildEarthUIScreens.Core.cs`, `BuildEarthUIScreens.cs`
- `BuildPhase2Hud.cs`, `BuildPhase3ViewportTools.cs`, `BuildPhase4Modals.cs`
- `BuildPlantGrowthUI.cs`, `VerifyPhase5UI.cs`

**Keep:** `BuildUIFoundation.cs` (do **not** delete it — it generates and verifies the `256×256` icons, SDF fonts, `UITheme`, `UIScaleConfig`, `UISoundCatalog`, and the 9 base prefabs).

### Step 0.5 — Delete the 4 Obsolete Composite Prefabs
In `Assets/Prefabs/UI/PlantGrowth/`, delete:
- `PlantARHudCanvas.prefab`
- `UI_ComparisonModal.prefab`
- `UI_HotspotPin.prefab`
- `UI_QuizModal.prefab`

### Step 0.6 — Phase 0 Verification Gate
1. Wait for Unity to finish recompiling. Open the **Console** (`Ctrl+Shift+C`) and confirm **0 errors** (clear warnings if unrelated).
2. In the top menu bar, click **`PlantGrowth → UI → Phase 1 - Verify UI Foundation`**.
   - **Expected Console output:** `[VerifyFoundation] PASS: UITheme, UITextCatalog, UIScaleConfig, UISoundCatalog, TMP Nunito fonts, 9 shapes, 256x256 icons, and 9 base prefabs verified.`
3. Check the scene for missing scripts by inspecting `AR Session`, `XR Origin`, and `Main Camera` in the Inspector (zero `"The associated script can not be loaded"` warnings).
4. Press **Play** for 5 seconds: verify there is **zero** Canvas/UI rendered over the camera feed and zero runtime exceptions, then exit Play Mode.

---

## Part B — Phase 1: Core Runtime Primitives, Coordinator Audit & Validation Harness

### Step 1.1 — Organize Clean Remake Folders
In Unity's **Project** window (always move `.cs` files inside Unity so `.meta` GUIDs stay attached to `BuildUIFoundation` prefabs and `.asset` files):
1. Create folders:
   - `Assets/Scripts/PlantGrowth/UI/Core/`
   - `Assets/Scripts/PlantGrowth/UI/Screens/`
   - `Assets/Scripts/Editor/PlantGrowthUI/Builders/`
   - `Assets/Prefabs/UI/PlantGrowth/Screens/`
   - `Tools/VerificationCaptures/` *(created outside `Assets/` so PNGs don't bloat Unity AssetDatabase)*
2. Drag all **17** retained scripts from `Assets/Scripts/PlantGrowth/UI/` into `Assets/Scripts/PlantGrowth/UI/Core/`.

### Step 1.2 — Upgrade `UIButtonVisual.cs` to 3-State Interaction (`Enabled` / `SoftLocked` / `HardDisabled`)
Why: Previously, `SetInteractable(false)` set `canvasGroup.blocksRaycasts = false`, preventing users from tapping locked `Quiz`, `Gallery`, `Save`, `Replay`, `Parts`, or `Conditions` controls to see helpful guidance toasts (`"Save 1 condition first to unlock Quiz"`).

Open [UIButtonVisual.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UIButtonVisual.cs) (now under `Core/`) and update it with the 3-state enum and `SetState` method below (keeping `SetInteractable(bool)` as a thin wrapper so `BuildUIFoundation` continues compiling cleanly):

```csharp
public enum InteractionState
{
    Enabled,
    SoftLocked,   // Looks muted (0.6 alpha + disabled palette) AND stays clickable so onClick can show guidance toasts.
    HardDisabled  // Looks muted AND blocks raycasts + button click events.
}
```

Replace the single `bool isInteractable = true;` state and `SetInteractable(bool interactable)` method with:

```csharp
private InteractionState interactionState = InteractionState.Enabled;
public InteractionState CurrentState => interactionState;

public void SetInteractable(bool interactable)
{
    SetState(interactable ? InteractionState.Enabled : InteractionState.HardDisabled);
}

public void SetState(InteractionState nextState)
{
    interactionState = nextState;
    bool allowClick = nextState != InteractionState.HardDisabled;
    bool fullVisual = nextState == InteractionState.Enabled;

    if (button != null)
    {
        button.interactable = allowClick;
        var colors = button.colors;
        colors.disabledColor = Color.white;
        button.colors = colors;
    }

    if (canvasGroup != null)
    {
        canvasGroup.alpha = fullVisual ? 1f : DisabledAlpha;
        canvasGroup.interactable = allowClick;
        canvasGroup.blocksRaycasts = allowClick;
    }

    if (!fullVisual)
        AnimatePress(false);

    ApplySelectionVisual();
}
```

And update two lines that previously checked `isInteractable`:
- In `OnPointerDown`: change `if (!isInteractable || pressStyle == PressStyle.None)` to `if (interactionState != InteractionState.Enabled || pressStyle == PressStyle.None)` (so `SoftLocked` buttons don't dip physically, while `button.onClick` still fires!).
- In `ApplySelectionVisual`: change `bool mutedDisabled = !isInteractable && useCustomDisabledPalette;` to `bool mutedDisabled = interactionState != InteractionState.Enabled && useCustomDisabledPalette;`.

### Step 1.3 — Create `OutsideTapDismissController.cs` (True Outside-Tap Pass-Through)
Why: `Parts`, `Conditions`, and `Zoom` popovers must close & auto-commit whenever the user taps outside them, **while still letting the underlying button (`Toggle Hotspots`, `Play/Pause`, `Save`, pin) execute in the exact same tap**. No full-screen blocking `Backdrop` buttons!

Create `Assets/Scripts/PlantGrowth/UI/Core/OutsideTapDismissController.cs`:

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Detects pointer-down anywhere outside registered open popover RectTransforms using the Unity Input System
    /// and invokes dismissal without intercepting UGUI raycasts — allowing sibling HUD buttons to click through in one tap.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OutsideTapDismissController : MonoBehaviour
    {
        private readonly List<(RectTransform rect, Func<bool> isOpen, Action dismiss)> tracked = new();
        private Camera uiCamera;

        public void SetCamera(Camera cameraOverride) => uiCamera = cameraOverride;

        public void Register(RectTransform popoverRect, Func<bool> isOpenCheck, Action onDismiss)
        {
            if (popoverRect == null || isOpenCheck == null || onDismiss == null)
                return;

            for (int i = 0; i < tracked.Count; i++)
            {
                if (tracked[i].rect == popoverRect)
                {
                    tracked[i] = (popoverRect, isOpenCheck, onDismiss);
                    return;
                }
            }
            tracked.Add((popoverRect, isOpenCheck, onDismiss));
        }

        public void Unregister(RectTransform popoverRect)
        {
            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                if (tracked[i].rect == popoverRect)
                    tracked.RemoveAt(i);
            }
        }

        private void Update()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || !pointer.press.wasPressedThisFrame)
                return;

            Vector2 screenPos = pointer.position.ReadValue();
            Camera cam = ResolveEventCamera();

            for (int i = 0; i < tracked.Count; i++)
            {
                (RectTransform rect, Func<bool> isOpen, Action dismiss) entry = tracked[i];
                if (entry.rect == null || !entry.rect.gameObject.activeInHierarchy || !entry.isOpen())
                    continue;

                if (!RectTransformUtility.RectangleContainsScreenPoint(entry.rect, screenPos, cam))
                    entry.dismiss();
            }
        }

        private Camera ResolveEventCamera()
        {
            if (uiCamera != null)
                return uiCamera;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return canvas.worldCamera;
        }
    }
}
```

### Step 1.4 — Create `UIAccordionItem.cs` (Measured Smooth Expand/Collapse)
Why: Unifies the collapsible **Narration card**, **Parts** rows, and **Help** steps with dynamic text-height measurement (`baseFontSize`-safe) and `0° ↔ 180°` chevron rotation.

Create `Assets/Scripts/PlantGrowth/UI/Core/UIAccordionItem.cs`:

```csharp
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Reusable collapsible accordion component measuring dynamic content height before tweening LayoutElement.preferredHeight.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIAccordionItem : MonoBehaviour
    {
        [SerializeField] private Button headerButton;
        [SerializeField] private RectTransform chevronRect;
        [SerializeField] private LayoutElement bodyLayout;
        [SerializeField] private CanvasGroup bodyGroup;
        [SerializeField] private RectTransform measureRoot;
        [SerializeField] private UIAudioPlayer audioPlayer;
        [SerializeField] private bool expanded = true;
        [SerializeField] private float fallbackWidth = 900f;
        [SerializeField] private float extraBottomPadding = 8f;

        private Coroutine animCoroutine;

        public bool IsExpanded => expanded;
        public event Action<bool> Toggled;

        public void Wire(
            Button header,
            RectTransform chevron,
            LayoutElement layout,
            CanvasGroup group,
            UIAudioPlayer audio = null,
            bool startExpanded = true,
            float widthFallback = 900f)
        {
            headerButton = header;
            chevronRect = chevron;
            bodyLayout = layout;
            bodyGroup = group;
            measureRoot = layout != null ? layout.transform as RectTransform : null;
            audioPlayer = audio;
            expanded = startExpanded;
            fallbackWidth = Mathf.Max(200f, widthFallback);
        }

        private void Awake() => ApplyState(animate: false);

        private void OnEnable()
        {
            if (headerButton != null)
                headerButton.onClick.AddListener(Toggle);
            ApplyState(animate: false);
        }

        private void OnDisable()
        {
            if (headerButton != null)
                headerButton.onClick.RemoveListener(Toggle);
        }

        public void Toggle() => SetExpanded(!expanded, playAudio: true, animate: true);

        public void SetExpanded(bool open, bool playAudio = false, bool animate = true)
        {
            if (expanded == open)
                return;

            expanded = open;
            if (playAudio)
                audioPlayer?.PlayAccordionToggle();
            ApplyState(animate);
            Toggled?.Invoke(expanded);
        }

        public void RefreshExpandedHeight()
        {
            if (expanded)
                ApplyState(animate: false);
        }

        private void ApplyState(bool animate)
        {
            float targetH = expanded ? MeasureContentHeight() : 0f;
            if (chevronRect != null)
                chevronRect.localRotation = Quaternion.Euler(0f, 0f, expanded ? 180f : 0f);

            if (animCoroutine != null)
                StopCoroutine(animCoroutine);

            if (!animate || !Application.isPlaying || !isActiveAndEnabled)
            {
                if (bodyLayout != null)
                    bodyLayout.preferredHeight = targetH;
                if (bodyGroup != null)
                {
                    bodyGroup.alpha = expanded ? 1f : 0f;
                    bodyGroup.gameObject.SetActive(expanded);
                }
                return;
            }

            float fromH = bodyLayout != null ? bodyLayout.preferredHeight : 0f;
            animCoroutine = UITransitionHelper.AnimatePreferredHeight(this, bodyLayout, bodyGroup, fromH, targetH, expanded, 0.24f);
        }

        private float MeasureContentHeight()
        {
            RectTransform target = measureRoot != null
                ? measureRoot
                : (bodyLayout != null ? bodyLayout.transform as RectTransform : null);
            if (target == null)
                return 0f;

            float width = UITransitionHelper.ParentInnerWidth(target);
            if (width <= 1f)
                width = fallbackWidth;

            float measured = UITransitionHelper.MeasureStackedHeight(target, width);
            if (measured > 1f)
                return measured + extraBottomPadding;

            TMP_Text tmp = target.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null && !string.IsNullOrEmpty(tmp.text))
            {
                tmp.ForceMeshUpdate();
                return Mathf.Ceil(tmp.GetPreferredValues(tmp.text, width, 0f).y) + extraBottomPadding;
            }

            return 96f;
        }
    }
}
```

### Step 1.5 — Audit `PlantARHudState.cs` & Verify `Core/` Helpers
1. Open [PlantARHudState.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/PlantARHudState.cs) (in `Core/`) and add two explicit, spec-driven visibility properties inside `PlantARHudSnapshot` right below `CanOpenGallery`:
   ```csharp
   /// <summary>Matches UI_DESIGN_SPEC View 0: hidden on Scan, Compare, Help, or system-blocking states (Quiz: Playing hides via tab view).</summary>
   public bool ShowBottomTabBar =>
       (HasPlant || ActiveTab != AppTab.ARLab) &&
       ActiveSheet != HudSheet.Compare &&
       ActiveSheet != HudSheet.Help &&
       SystemState != SystemSubState.PermissionRequest &&
       SystemState != SystemSubState.PermissionDenied &&
       SystemState != SystemSubState.Unsupported &&
       SystemState != SystemSubState.AppExited;

   /// <summary>TrackingLost uses an in-canvas non-blocking warning banner, never a full-screen blocking scrim.</summary>
   public bool ShowBlockingSystemScrim =>
       SystemState == SystemSubState.PermissionRequest ||
       SystemState == SystemSubState.PermissionDenied ||
       SystemState == SystemSubState.Unsupported ||
       SystemState == SystemSubState.AppExited;
   ```
2. Verify [UIScaledElement.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UIScaledElement.cs) includes `BottomDockAboveTabBar` in `UIScaleRole`.
3. Verify [UIScreenRouter.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UIScreenRouter.cs) and [UITransitionHelper.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UITransitionHelper.cs) use `TryGetComponent(out T existing) && existing != null` instead of `GetComponent<T>() ?? AddComponent<T>()` (Unity's fake-null `??` bug in Edit Mode).

### Step 1.6 — Create `UIKitBuilder.cs` (Safe Editor Primitives Factory)
Create `Assets/Scripts/Editor/PlantGrowthUI/Builders/UIKitBuilder.cs`. Notice how every layout helper below prevents the exact layout/anchoring/raycast failures from before:
- `CreateCornerBracket`: uses Unity's native Y-up coordinates (`anchorMin = anchorMax = pivot = cornerAnchor`) so Top-Left renders `┌`, Top-Right `┐`, Bottom-Left `└`, Bottom-Right `┘`, with `raycastTarget = false`.
- `CreateStickerCard`: uses `VerticalLayoutGroup` padding for the bottom lip so child buttons always expand inside the `Face` container cleanly.
- `CreateScrollArea`: creates a `ScrollRect` with a clear raycastable `Image` (`Color.clear`), `RectMask2D`, wired `viewport`, and `ContentSizeFitter` content stack.
- `CreateHeaderDivider`: sets `LayoutElement.ignoreLayout = true` so dividers never distort horizontal header bars.

```csharp
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Safe modular UI creation primitives aligned strictly with UI_DESIGN_SPEC.md (1280x2772 baseline).</summary>
public static class UIKitBuilder
{
    public static GameObject CreateChild(string name, Transform parent, params System.Type[] components)
    {
        var go = new GameObject(name, components);
        go.transform.SetParent(parent, false);
        return go;
    }

    public static T AddViewHost<T>(GameObject visualRoot) where T : Component
    {
        GameObject host = CreateChild(visualRoot.name + "_View", visualRoot.transform.parent, typeof(RectTransform), typeof(T));
        host.transform.SetSiblingIndex(visualRoot.transform.GetSiblingIndex());
        host.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
        return host.GetComponent<T>();
    }

    public static void StretchFull(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    public static void ConfigureNoNavButton(Button button, Graphic target)
    {
        if (button == null) return;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        if (target != null) button.targetGraphic = target;
    }

    public static HorizontalLayoutGroup CreateHRow(
        string name, Transform parent, float spacing, TextAnchor align = TextAnchor.MiddleLeft,
        bool controlW = true, bool controlH = true, bool expandW = false, bool expandH = false,
        RectOffset padding = null)
    {
        GameObject go = CreateChild(name, parent, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var hlg = go.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childAlignment = align;
        hlg.childControlWidth = controlW;
        hlg.childControlHeight = controlH;
        hlg.childForceExpandWidth = expandW;
        hlg.childForceExpandHeight = expandH;
        if (padding != null) hlg.padding = padding;
        return hlg;
    }

    public static VerticalLayoutGroup CreateVCol(
        string name, Transform parent, float spacing, TextAnchor align = TextAnchor.UpperLeft,
        bool controlW = true, bool controlH = true, bool expandW = true, bool expandH = false,
        RectOffset padding = null)
    {
        GameObject go = CreateChild(name, parent, typeof(RectTransform), typeof(VerticalLayoutGroup));
        var vlg = go.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = spacing;
        vlg.childAlignment = align;
        vlg.childControlWidth = controlW;
        vlg.childControlHeight = controlH;
        vlg.childForceExpandWidth = expandW;
        vlg.childForceExpandHeight = expandH;
        if (padding != null) vlg.padding = padding;
        return vlg;
    }

    public static TextMeshProUGUI CreateLabel(
        string name, Transform parent, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions align, string text = "", bool wrap = true, UIScaleConfig scale = null, UITheme theme = null)
    {
        GameObject go = CreateChild(name, parent, typeof(TextMeshProUGUI));
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.text = text ?? string.Empty;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        if (scale != null && theme != null)
            AttachScaled(go, scale, InferTextRole(size, theme));
        return tmp;
    }

    public static GameObject CreateStickerCard(
        string name, Transform parent, UITheme theme, Color faceColor, Color lipColor, Color borderColor,
        out RectTransform faceRect, out Image borderImg, float lipPx = -1f)
    {
        float lip = lipPx >= 0f ? lipPx : theme.stickerLipPx;
        GameObject root = CreateChild(name, parent, typeof(RectTransform), typeof(VerticalLayoutGroup));
        var vlg = root.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(lip));
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        GameObject lipObj = CreateChild("Lip", root.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(lipObj.GetComponent<RectTransform>());
        lipObj.GetComponent<LayoutElement>().ignoreLayout = true;
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite;
        lipImg.type = Image.Type.Sliced;
        lipImg.color = lipColor;
        lipImg.raycastTarget = false;

        GameObject faceObj = CreateChild("Face", root.transform, typeof(Image));
        faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect);
        var faceBg = faceObj.GetComponent<Image>();
        faceBg.sprite = theme.cardSprite;
        faceBg.type = Image.Type.Sliced;
        faceBg.color = faceColor;

        GameObject borderObj = CreateChild("Border", faceObj.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(borderObj.GetComponent<RectTransform>());
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = borderColor;
        borderImg.raycastTarget = false;
        return root;
    }

    public static UIButtonVisual CreateStickerButton(
        string name, Transform parent, UITheme theme, UIScaleConfig scale,
        Color faceColor, Color lipColor, Color textColor, string labelText,
        Sprite iconSprite = null, float minWidth = 96f, float height = 108f, Color? borderColor = null)
    {
        float safeH = Mathf.Max(theme.minTouchTarget, height);
        float lip = Mathf.Max(8f, theme.stickerLipPx);
        GameObject root = CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(Mathf.Max(theme.minTouchTarget, minWidth), safeH);

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;

        var le = root.GetComponent<LayoutElement>();
        le.minWidth = Mathf.Max(theme.minTouchTarget, minWidth);
        le.minHeight = safeH;
        le.preferredHeight = safeH;

        GameObject lipObj = CreateChild("Lip", root.transform, typeof(Image));
        StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite;
        lipImg.type = Image.Type.Sliced;
        lipImg.color = lipColor;
        lipImg.raycastTarget = false;

        GameObject faceObj = CreateChild("Face", root.transform, typeof(Image), typeof(HorizontalLayoutGroup));
        RectTransform faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect, 0f, lip, 0f, 0f);
        var faceBg = faceObj.GetComponent<Image>();
        faceBg.sprite = theme.cardSprite;
        faceBg.type = Image.Type.Sliced;
        faceBg.color = faceColor;
        faceBg.raycastTarget = false;

        var hlg = faceObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(24, 24, 8, 8);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        GameObject borderObj = CreateChild("Border", faceObj.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(borderObj.GetComponent<RectTransform>());
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = borderColor ?? lipColor;
        borderImg.raycastTarget = false;

        Image iconImg = null;
        if (iconSprite != null)
        {
            GameObject iconObj = CreateChild("Icon", faceObj.transform, typeof(Image), typeof(LayoutElement));
            var iconLe = iconObj.GetComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = 38f;
            iconLe.minHeight = iconLe.preferredHeight = 38f;
            iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.color = textColor;
            iconImg.raycastTarget = false;
        }

        TMP_Text tmp = CreateLabel("Label", faceObj.transform, theme.fontBold, theme.labelSize, textColor, TextAlignmentOptions.Center, labelText, false, scale, theme);
        Button button = root.GetComponent<Button>();
        ConfigureNoNavButton(button, hitImg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(button, faceBg, borderImg, iconImg, tmp, null, null, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(faceColor, textColor, faceColor, textColor, borderColor ?? lipColor);
        visual.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
        visual.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, lipColor);
        AttachScaled(root, scale, UIScaleRole.StickerButton, safeH / Mathf.Max(1f, theme.buttonHeightPx));
        return visual;
    }

    public static ScrollRect CreateScrollArea(string name, Transform parent, float spacing, out RectTransform content)
    {
        GameObject scrollObj = CreateChild(name, parent, typeof(Image), typeof(ScrollRect), typeof(RectMask2D), typeof(LayoutElement));
        scrollObj.GetComponent<LayoutElement>().flexibleHeight = 1f;
        var hit = scrollObj.GetComponent<Image>();
        hit.color = Color.clear;
        hit.canvasRenderer.cullTransparentMesh = false;

        GameObject viewport = CreateChild("Viewport", scrollObj.transform, typeof(RectTransform));
        var vpRect = viewport.GetComponent<RectTransform>();
        StretchFull(vpRect);

        VerticalLayoutGroup contentVlg = CreateVCol("Content", viewport.transform, spacing);
        content = contentVlg.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(0f, 0f);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var sr = scrollObj.GetComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.viewport = vpRect;
        sr.content = content;
        return sr;
    }

    public static GameObject CreateHeaderDivider(Transform header, UITheme theme)
    {
        GameObject div = CreateChild("BottomDivider", header, typeof(Image), typeof(LayoutElement));
        div.GetComponent<LayoutElement>().ignoreLayout = true;
        var r = div.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0f, 0f);
        r.anchorMax = new Vector2(1f, 0f);
        r.pivot = new Vector2(0.5f, 0f);
        r.anchoredPosition = Vector2.zero;
        r.sizeDelta = new Vector2(0f, 4f);
        var img = div.GetComponent<Image>();
        img.color = theme.sandstone;
        img.raycastTarget = false;
        return div;
    }

    /// <summary>
    /// Creates an inward-facing L corner bracket using Unity UI Y-up coordinates (0 = bottom, 1 = top).
    /// Pass cornerAnchor = (0,1) Top-Left, (1,1) Top-Right, (0,0) Bottom-Left, (1,0) Bottom-Right.
    /// </summary>
    public static void CreateCornerBracket(Transform parent, UITheme theme, Vector2 cornerAnchor, float legLen = 84f, float thickness = 14f)
    {
        GameObject corner = CreateChild($"Corner_{cornerAnchor.x:0}_{cornerAnchor.y:0}", parent, typeof(RectTransform));
        var cr = corner.GetComponent<RectTransform>();
        cr.anchorMin = cornerAnchor;
        cr.anchorMax = cornerAnchor;
        cr.pivot = cornerAnchor;
        cr.anchoredPosition = Vector2.zero;
        cr.sizeDelta = new Vector2(legLen, legLen);

        void MakeBar(string barName, Vector2 size)
        {
            GameObject bar = CreateChild(barName, corner.transform, typeof(Image));
            var r = bar.GetComponent<RectTransform>();
            r.anchorMin = cornerAnchor;
            r.anchorMax = cornerAnchor;
            r.pivot = cornerAnchor;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = size;
            var img = bar.GetComponent<Image>();
            img.sprite = theme.pillSprite;
            img.type = Image.Type.Sliced;
            img.color = theme.chestnut;
            img.raycastTarget = false;
        }

        MakeBar("H", new Vector2(legLen, thickness));
        MakeBar("V", new Vector2(thickness, legLen));
    }

    public static UIScaledElement AttachScaled(GameObject go, UIScaleConfig config, UIScaleRole role, float mult = 1f)
    {
        if (go == null || config == null) return null;
        UIScaledElement el = go.TryGetComponent(out UIScaledElement existing) && existing != null
            ? existing
            : go.AddComponent<UIScaledElement>();
        el.Configure(config, role, mult, false);
        return el;
    }

    private static UIScaleRole InferTextRole(float size, UITheme theme)
    {
        if (size >= theme.displayScoreSize - 4f) return UIScaleRole.DisplayScore;
        if (size >= theme.displaySize - 2f) return UIScaleRole.Display;
        if (size >= theme.titleSize - 2f) return UIScaleRole.Title;
        if (size >= theme.headingSize - 2f) return UIScaleRole.Heading;
        if (size >= theme.bodySize - 1f) return UIScaleRole.Body;
        if (size >= theme.labelSize - 1f) return UIScaleRole.Label;
        return size >= theme.captionSize - 1f ? UIScaleRole.Caption : UIScaleRole.Micro;
    }
}
```

### Step 1.7 — Create `UIValidationHarness.cs` (Screenshot + Raycast + Containment Gate)
Create `Assets/Scripts/Editor/PlantGrowthUI/UIValidationHarness.cs`. Notice that `UIValidationHarness` uses an offscreen `Camera` + `RenderTexture` (`1280×2772`) temporarily switched to `RenderMode.ScreenSpaceCamera` so screenshots capture **clean PNGs even in Unity batchmode (`-batchmode`)** without needing an open Game View window, then restores the Canvas back to `ScreenSpaceOverlay`.

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using PlantGrowth.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Automated UI layout containment, raycast clickability, and 1280x2772 offscreen PNG capture harness.</summary>
public static class UIValidationHarness
{
    public const string CaptureFolder = "Tools/VerificationCaptures";

    public static void AssertChildrenInsideContainer(RectTransform container, params RectTransform[] children)
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(container);

        var parentCorners = new Vector3[4];
        var childCorners = new Vector3[4];
        container.GetWorldCorners(parentCorners);
        float pMinX = parentCorners[0].x - 1f, pMinY = parentCorners[0].y - 1f;
        float pMaxX = parentCorners[2].x + 1f, pMaxY = parentCorners[2].y + 1f;

        foreach (RectTransform child in children)
        {
            if (child == null || !child.gameObject.activeInHierarchy) continue;
            child.GetWorldCorners(childCorners);
            if (childCorners[0].x < pMinX || childCorners[0].y < pMinY ||
                childCorners[2].x > pMaxX || childCorners[2].y > pMaxY)
            {
                throw new InvalidOperationException(
                    $"[Containment] '{child.name}' escapes container '{container.name}'.");
            }
        }
    }

    public static void AssertButtonsRaycastable(Canvas canvas, params Button[] buttons)
    {
        AssertButtonsRaycastable(canvas, 1280, 2772, buttons);
    }

    public static void AssertButtonsRaycastable(Canvas canvas, int width, int height, params Button[] buttons)
    {
        GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>()
            ?? throw new InvalidOperationException("Canvas missing GraphicRaycaster.");
        EventSystem es = EventSystem.current ?? Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
            throw new InvalidOperationException("No EventSystem found for raycast audit.");

        bool setupOffscreen = !Application.isPlaying && canvas.renderMode == RenderMode.ScreenSpaceOverlay;
        RenderMode prevMode = canvas.renderMode;
        Camera prevCam = canvas.worldCamera;
        float prevPlaneDist = canvas.planeDistance;
        GameObject camObj = null;
        Camera cam = null;
        RenderTexture rt = null;

        try
        {
            if (setupOffscreen)
            {
                camObj = new GameObject("__RaycastCam", typeof(Camera));
                cam = camObj.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.clear;
                cam.orthographic = true;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                camObj.transform.position = new Vector3(0f, 0f, -10f);

                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
                Canvas.ForceUpdateCanvases();

                cam.targetTexture = rt;
                cam.Render();
            }
            else
            {
                Canvas.ForceUpdateCanvases();
            }

            var corners = new Vector3[4];
            var hits = new List<RaycastResult>();
            var pointerData = new PointerEventData(es);

            foreach (Button btn in buttons)
            {
                if (btn == null || !btn.gameObject.activeInHierarchy || !btn.interactable) continue;
                ((RectTransform)btn.transform).GetWorldCorners(corners);
                Vector2 centerWorld = (corners[0] + corners[2]) * 0.5f;
                pointerData.position = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? centerWorld
                    : RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, centerWorld);

                hits.Clear();
                raycaster.Raycast(pointerData, hits);
                if (hits.Count == 0)
                    throw new InvalidOperationException($"[Raycast] No raycast hit on '{btn.name}'.");

                GameObject topHit = hits[0].gameObject;
                if (!topHit.transform.IsChildOf(btn.transform))
                    throw new InvalidOperationException($"[Raycast] '{btn.name}' blocked by '{topHit.name}'.");
            }
        }
        finally
        {
            if (setupOffscreen)
            {
                if (cam != null) cam.targetTexture = null;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlaneDist;
                if (rt != null) Object.DestroyImmediate(rt);
                if (camObj != null) Object.DestroyImmediate(camObj);
            }
        }
    }

    public static string CaptureCanvasToPng(Canvas canvas, string fileName, Color clearColor, int width = 1280, int height = 2772)
    {
        Directory.CreateDirectory(CaptureFolder);
        string outPath = Path.Combine(CaptureFolder, fileName);

        RenderMode prevMode = canvas.renderMode;
        Camera prevCam = canvas.worldCamera;
        float prevPlaneDist = canvas.planeDistance;

        var camObj = new GameObject("__CaptureCam", typeof(Camera));
        var cam = camObj.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = clearColor;
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camObj.transform.position = new Vector3(0f, 0f, -10f);

        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            Canvas.ForceUpdateCanvases();

            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            cam.targetTexture = null;
            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCam;
            canvas.planeDistance = prevPlaneDist;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camObj);
        }

        return outPath;
    }
}
```

### Step 1.8 — Phase 1 Verification Gate (Sandbox Smoke Test)
Add a temporary Editor menu method `PlantGrowth → UI → Phase 1 - Run Sandbox Gate` (you can place it in a small throwaway test method in `UIValidationHarness.cs` and delete the menu method once verified) that:
1. Instantiates a temporary `Canvas` (`1280×2772`, `Match Width = 0`), sets `Screen.SetResolution` / rect to `1280×2772`, and loads `PlantGrowthUITheme.asset` + `PlantGrowthUIScaleConfig.asset`.
2. Builds:
   - One `UIKitBuilder.CreateStickerCard("SandboxCard", ...)` holding three `UIKitBuilder.CreateStickerButton`s tested under `InteractionState.Enabled`, `SoftLocked` (click still fires a Debug.Log), and `HardDisabled` (raycast audit skips / blocks).
   - One `FramingReticle` (`720×720`) using `UIKitBuilder.CreateCornerBracket` at `(0,1)`, `(1,1)`, `(0,0)`, `(1,0)`.
   - One `UIAccordionItem` row toggling open/closed.
3. Calls:
   - `UIValidationHarness.AssertChildrenInsideContainer(...)`
   - `UIValidationHarness.AssertButtonsRaycastable(canvas, enabledBtn, softLockedBtn)`
   - `UIValidationHarness.CaptureCanvasToPng(canvas, "phase1_sandbox.png", theme.darkRoast)`
4. Destroys the temporary `Canvas` in `finally`.
5. **Visual Check:** Open `Tools/VerificationCaptures/phase1_sandbox.png` and verify:
   - All 4 framing reticle brackets face **inward** (`┌ ┐ └ ┘`), matching the preview.
   - All 3 buttons sit cleanly **inside** the Ivory card border/lip (`SandboxCard`).
   - Console reports `0` exceptions and `0` errors.

Once **Phase 0** (`[VerifyFoundation] PASS`, clean scene, 0 errors) and **Phase 1** (`phase1_sandbox.png`, containment + raycast pass) are verified, you are ready to build **Phase 2 (Global Shell, Scan, & Help)**!
