# UI Remake Tutorial — Phase 4: Gallery (`View 6`) & Comparison (`View 7`)

> [!NOTE]
> **Prerequisites:** Phase 0, Phase 1, Phase 2, and Phase 3 complete ([UI_REMAKE_PHASE0_1_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE0_1_TUTORIAL.md), [UI_REMAKE_PHASE2_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE2_TUTORIAL.md), [UI_REMAKE_PHASE3_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE3_TUTORIAL.md)), with `PlantGrowth → UI → Phase 3 - Build and Verify Gate` passing and all 8 Phase 2/3 modular prefabs present in `Assets/Prefabs/UI/PlantGrowth/Screens/`:
> `Screen_ScanOverlay.prefab`, `Widget_BottomTabBar.prefab`, `Screen_Help.prefab`, `Widget_ToastOverlay.prefab`, `Screen_HotspotLayer.prefab`, `Screen_ActiveARHud.prefab`, `Screen_PartsSheet.prefab`, `Screen_ConditionsSheet.prefab`.  
> **Target Specs:** [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md) (`Views 6–7`), [UI_ANIMATIONS.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_ANIMATIONS.md) · **Master Plan:** [UI_REMAKE_PLAN.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PLAN.md).

---

## Phase 4 Deliverables Checklist (Must Pass Before Starting Phase 5)

- [ ] **D4.1 Extended [PlantARHudCoordinator.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Core/PlantARHudCoordinator.cs) & [PlantARHudState.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Core/PlantARHudState.cs):** Adds `CompareIdA`, `CompareIdB`, `HasConfirmDialogListener`, `OpenComparison(Guid, Guid)`, and `TryGetComparisonPair(out ExperimentResult, out ExperimentResult)` without breaking any Phase 1–3 APIs, and ensures `ShowBottomTabBar` stays `true` when `ActiveSheet == HudSheet.Gallery` even if `HasPlant == false`.
- [ ] **D4.2 Extended [UIKitBuilder.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/Builders/UIKitBuilder.cs):** Adds `CreateDashedHorizontalRule(...)` for crisp behind-bar chart gridlines.
- [ ] **D4.3 Gallery Screen (`View 6`):** `Assets/Scripts/PlantGrowth/UI/Screens/GalleryScreenView.cs` + `Screen_Gallery.prefab`:
  - Parchment `#FAF6F0` full-screen canvas reserving bottom clearance for `Widget_BottomTabBar` (visible & clickable on `HudSheet.Gallery`).
  - Dual-mode `GalleryTopBar` + Sandstone divider: Normal mode (`BackBtn`, `"Gallery"`, `"Edit..."` `SoftLocked` at `0` saved) vs Delete mode (`Cancel`, `"Delete Conditions"`, `"All"`/`"None"`, `"Delete (N)"` `.duo-btn-danger` `SoftLocked` at `0`).
  - `GalleryEmptyStateCard` (`0/6` saved, `UIDashedRoundedBorder`, `"Back to AR Lab"` CTA).
  - Top `GalleryHintAndCompareRow` (`"{0}/6 collected · Pick 2 to compare"` / `"{0} selected to delete"` + Chestnut `Compare` CTA `SoftLocked` at `< 2`, `Enabled` at `2`).
  - `2×3` Grid (3 responsive `HorizontalLayoutGroup` rows × 2 equal-width columns) in canonical 6-combo order (`AA`, `AN`, `EA`, `EN`, `NA`, `NN`), showing health-shaded leaf badges, Water/Light glyph pill, selection check circle, `550ms` `UILongPressTrigger` single-delete confirmation, multi-select delete confirmation (with clean Phase 4 fallback when Phase 6 `ConfirmDialogView` is not yet mounted), dashed `LockedSlot`s, and one-shot staggered entrance (`0.06s`, `0.12s + idx * 0.055s`).
- [ ] **D4.4 Comparison Screen (`View 7`):** `Assets/Scripts/PlantGrowth/UI/Screens/ComparisonScreenView.cs` + `Screen_Comparison.prefab`:
  - Parchment `#FAF6F0` full-screen canvas (`BottomTabBar` automatically hidden on `HudSheet.Compare`).
  - `CompareTopBar` (`BackBtn` returning to `HudSheet.Gallery`, `"Comparison"` title, Sandstone divider).
  - Side-by-side `ConditionCardA` (Sienna `#B8531E` / `#FFF5EC`) vs `ConditionCardB` (Slate-Blue `#2B7A9E` / `#E0F1F8`), each topped with centered `148×148 uPx` filled leaf hero (`iconLeafHeroFilled` tinted Moss / `leafPale` / `sandstone`), bold code pill, and Water/Light glyph+text rows.
  - `MetricsComparisonCard`: color-matched swatch legend (`A` Sienna / `B` Slate-Blue), `412 uPx` plot area with behind-bar dashed top/mid gridlines + solid baseline, 4 rising bar pairs (`Growth (%)`, `Root (mm)`, `Stem (mm)`, `Open (%)`; max `302 uPx`, min non-zero `22 uPx`, zero stub `12 uPx` in Sandstone, `pivot (0.5, 0)`) + delayed numeric labels.
  - Full-box tactile `TakeawaySpoilerCard` (Moss Wash `#E5F2DC`, `14 uPx` Moss lip, dashed↔solid Moss border toggle, outer `TakeawayRevealWrap` separated from tactile button, blurred-style preview + Moss `"Tap to reveal takeaway"` CTA → revealed copy interpolating full `Water + Light` names like `"Adequate Water + Adequate Light"` + `Hide` indicator).
  - One-shot slow reveal choreography (`0.18s`, `0.38s`, `0.60s`, bars `0.86/0.94s + idx*0.14s`, values `1.18/1.26s + idx*0.14s`, takeaway `1.48s`).
- [ ] **D4.5 Modular Prefab Builder & Root Canvas Reassembly (`BuildPhase4GalleryCompare.cs`):** Builds `Screen_Gallery.prefab` & `Screen_Comparison.prefab`, reassembles `PlantARHudCanvas.prefab` in exact 10-layer `SafeArea` z-order (`ScanOverlay → HotspotLayer → ActiveARHud → PartsSheet → ConditionsSheet → Gallery → BottomTabBar → Comparison → Help → ToastOverlay`) preserving all Phase 2 & Phase 3 runtime bindings, and re-wires [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) (startup: `ScanOverlay` only).
- [ ] **D4.6 Automated Phase 4 Verification Gate Passed:** Running `PlantGrowth → UI → Phase 4 - Build and Verify Gate` logs `[Phase4 Gate] PASS` with **0** Console errors, passes containment, raycast, `SoftLocked`, `BottomTabBar` visibility parity, long-press single delete, multi-delete, and spoiler reveal checks, and saves **5** verified `1280×2772` PNGs in `Tools/VerificationCaptures/`.
- [ ] **D4.7 Live Play Mode Smoke Test:** All interactive Gallery, long-press delete, multi-select delete, Comparison reveal, and Spoiler toggle behaviors verified live in Play Mode.

---

## Step 4.1 — Extend `PlantARHudCoordinator.cs` with Comparison Selection State

Open [PlantARHudCoordinator.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Core/PlantARHudCoordinator.cs) and make these three small additions:

1. **Add two private fields** right after `private bool pendingPartsCelebration;`:

```csharp
        private Guid compareIdA;
        private Guid compareIdB;
```

2. **Add three public properties** right after `public SystemSubState SystemState => systemState;`:

```csharp
        public Guid CompareIdA => compareIdA;
        public Guid CompareIdB => compareIdB;
        public bool HasConfirmDialogListener => ConfirmRequested != null;
```

3. **Add `OpenComparison` and `TryGetComparisonPair`** right after `ToggleSheet(HudSheet sheet)`:

```csharp
        public void OpenComparison(Guid firstId, Guid secondId)
        {
            if (firstId == Guid.Empty || secondId == Guid.Empty || firstId == secondId)
                return;

            compareIdA = firstId;
            compareIdB = secondId;
            OpenSheet(HudSheet.Compare);
        }

        public bool TryGetComparisonPair(out ExperimentResult first, out ExperimentResult second)
        {
            first = null;
            second = null;
            if (resultsManager == null)
                return false;

            IReadOnlyList<ExperimentResult> list = resultsManager.Results;
            for (int i = 0; i < list.Count; i++)
            {
                ExperimentResult r = list[i];
                if (r == null)
                    continue;
                if (r.Id == compareIdA)
                    first = r;
                else if (r.Id == compareIdB)
                    second = r;
            }

            if ((first == null || second == null) && list.Count >= 2)
            {
                first ??= list[0];
                second = first.Id == list[0].Id ? list[1] : list[0];
                compareIdA = first.Id;
                compareIdB = second.Id;
            }

            return first != null && second != null;
        }
```

> [!TIP]
> Keeping `HasConfirmDialogListener` on the coordinator lets `GalleryScreenView` open the real `ConfirmDialogView` automatically once Phase 6 mounts it, while still allowing delete flows to work cleanly during Phase 4 Play Mode smoke tests.

4. **Update `ShowBottomTabBar` in [PlantARHudState.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Core/PlantARHudState.cs):**
   Per `UI_DESIGN_SPEC.md` View 0, `BottomTabBar` must stay visible on `Gallery` even when `HasPlant == false` (for example, in the Phase 4 Verification Gate where no mock `BeanAnchor` is spawned, or if tracking drops while viewing Gallery). Change line 87 inside `ShowBottomTabBar` from:

```csharp
            (HasPlant || ActiveTab != AppTab.ARLab) &&
```

   to:

```csharp
            (HasPlant || ActiveTab != AppTab.ARLab || ActiveSheet == HudSheet.Gallery) &&
```

---

## Step 4.2 — Extend `UIKitBuilder.cs` with `CreateDashedHorizontalRule`

Open [UIKitBuilder.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/Builders/UIKitBuilder.cs) and paste this helper method directly above `AttachScaled(...)`:

```csharp
    /// <summary>
    /// Creates a behind-bar dashed horizontal rule (used for MetricsComparisonCard top/mid gridlines).
    /// Non-raycastable and anchored horizontally inside the plot area.
    /// </summary>
    public static GameObject CreateDashedHorizontalRule(
        string name, Transform parent, Color color, float anchorY,
        float heightPx = 6f, int dashCount = 18, float dashRatio = 0.55f)
    {
        GameObject rule = CreateChild(name, parent, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        rule.GetComponent<LayoutElement>().ignoreLayout = true;

        var rect = rule.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, anchorY);
        rect.anchorMax = new Vector2(1f, anchorY);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, heightPx);

        int count = Mathf.Max(4, dashCount);
        float fillWeight = Mathf.Clamp(dashRatio, 0.2f, 0.85f);
        float gapWeight = 1f - fillWeight;

        var hlg = rule.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 0f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        for (int i = 0; i < count; i++)
        {
            GameObject dash = CreateChild($"D_{i}", rule.transform, typeof(Image), typeof(LayoutElement));
            var dLe = dash.GetComponent<LayoutElement>();
            dLe.flexibleWidth = fillWeight;
            dLe.minHeight = heightPx;
            var dImg = dash.GetComponent<Image>();
            dImg.color = color;
            dImg.raycastTarget = false;

            if (i < count - 1)
            {
                GameObject gap = CreateChild($"G_{i}", rule.transform, typeof(RectTransform), typeof(LayoutElement));
                gap.GetComponent<LayoutElement>().flexibleWidth = gapWeight;
            }
        }

        return rule;
    }
```

---

## Step 4.3 — Create `GalleryScreenView.cs` (`View 6`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/GalleryScreenView.cs` and paste the complete script:

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen Gallery (View 6) displaying the 6 canonical Water × Light experiment slots in a 2×3 grid.
    /// Supports Compare selection (pick 2), 550ms long-press single delete, multi-select Edit/Delete mode,
    /// EmptyStateCard fallback, SoftLocked guidance toasts, and one-shot staggered entrance choreography.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GalleryScreenView : MonoBehaviour
    {
        public const int SlotCount = 6;

        [Serializable]
        public sealed class SlotRefs
        {
            public WaterCondition water;
            public LightCondition light;
            public string shortCode;
            public RectTransform slotRect;
            public CanvasGroup slotGroup;

            [Header("Saved Card")]
            public GameObject savedCard;
            public UIButtonVisual savedButton;
            public UILongPressTrigger longPress;
            public Image savedFill;
            public Image savedBorder;
            public Image savedLip;
            public Image leafBadgeBg;
            public Image leafBadgeIcon;
            public TMP_Text codeLabel;
            public GameObject checkCircle;
            public Image checkCircleBg;
            public Image checkCircleIcon;
            public Image waterGlyph;
            public Image lightGlyph;
            public TMP_Text healthLabel;

            [Header("Locked Slot")]
            public GameObject lockedCard;
            public TMP_Text lockedLabel;
        }

        public static readonly (WaterCondition water, LightCondition light, string code)[] CanonicalCombos =
        {
            (WaterCondition.AdequateWater, LightCondition.AdequateLight, "AA"),
            (WaterCondition.AdequateWater, LightCondition.NoLight, "AN"),
            (WaterCondition.ExcessWater, LightCondition.AdequateLight, "EA"),
            (WaterCondition.ExcessWater, LightCondition.NoLight, "EN"),
            (WaterCondition.NoWater, LightCondition.AdequateLight, "NA"),
            (WaterCondition.NoWater, LightCondition.NoLight, "NN")
        };

        [Header("Core")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private ScrollRect scrollRect;

        [Header("Top Bar — Normal Mode")]
        [SerializeField] private GameObject normalTopBar;
        [SerializeField] private UIButtonVisual backButton;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private UIButtonVisual editButton;

        [Header("Top Bar — Delete Mode")]
        [SerializeField] private GameObject deleteTopBar;
        [SerializeField] private UIButtonVisual cancelDeleteButton;
        [SerializeField] private TMP_Text deleteTitleLabel;
        [SerializeField] private UIButtonVisual selectAllButton;
        [SerializeField] private UIButtonVisual deleteConfirmButton;

        [Header("Empty State")]
        [SerializeField] private GameObject emptyStateCard;
        [SerializeField] private CanvasGroup emptyStateGroup;
        [SerializeField] private TMP_Text emptyTitleLabel;
        [SerializeField] private TMP_Text emptyBodyLabel;
        [SerializeField] private UIButtonVisual emptyBackButton;

        [Header("Filled State — Hint & Compare Row")]
        [SerializeField] private GameObject filledContent;
        [SerializeField] private RectTransform hintRowRect;
        [SerializeField] private CanvasGroup hintRowGroup;
        [SerializeField] private TMP_Text hintLabel;
        [SerializeField] private UIButtonVisual compareButton;

        [Header("2×3 Grid Slots")]
        [SerializeField] private SlotRefs[] slots = new SlotRefs[SlotCount];

        private readonly List<Guid> selectedCompareIds = new(2);
        private readonly List<Guid> selectedDeleteIds = new(SlotCount);
        private readonly Dictionary<int, ExperimentResult> slotResults = new(SlotCount);
        private readonly List<Coroutine> introCoroutines = new(10);

        private bool wasOpen;
        private bool deleteMode;
        private bool pendingIntro;
        private int lastSavedCount;

        public bool IsDeleteMode => deleteMode;
        public IReadOnlyList<Guid> SelectedCompareIds => selectedCompareIds;
        public IReadOnlyList<Guid> SelectedDeleteIds => selectedDeleteIds;

        public Button BackButton => backButton != null ? backButton.Button : null;
        public Button EditButton => editButton != null ? editButton.Button : null;
        public Button CancelDeleteButton => cancelDeleteButton != null ? cancelDeleteButton.Button : null;
        public Button SelectAllButton => selectAllButton != null ? selectAllButton.Button : null;
        public Button DeleteConfirmButton => deleteConfirmButton != null ? deleteConfirmButton.Button : null;
        public Button CompareButton => compareButton != null ? compareButton.Button : null;
        public Button EmptyBackButton => emptyBackButton != null ? emptyBackButton.Button : null;

        public void WireCore(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            ScrollRect bodyScroll)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            scrollRect = bodyScroll;
        }

        public void WireTopBar(
            GameObject normalRow, UIButtonVisual backBtn, TMP_Text title, UIButtonVisual editBtn,
            GameObject deleteRow, UIButtonVisual cancelBtn, TMP_Text delTitle, UIButtonVisual allBtn, UIButtonVisual delConfirmBtn)
        {
            normalTopBar = normalRow;
            backButton = backBtn;
            titleLabel = title;
            editButton = editBtn;
            deleteTopBar = deleteRow;
            cancelDeleteButton = cancelBtn;
            deleteTitleLabel = delTitle;
            selectAllButton = allBtn;
            deleteConfirmButton = delConfirmBtn;
        }

        public void WireBody(
            GameObject emptyCard, CanvasGroup emptyGroup, TMP_Text emptyTitle, TMP_Text emptyBody, UIButtonVisual emptyCta,
            GameObject filledRoot, RectTransform hintRect, CanvasGroup hintGroup, TMP_Text hint, UIButtonVisual compareBtn,
            SlotRefs[] slotRefs)
        {
            emptyStateCard = emptyCard;
            emptyStateGroup = emptyGroup;
            emptyTitleLabel = emptyTitle;
            emptyBodyLabel = emptyBody;
            emptyBackButton = emptyCta;
            filledContent = filledRoot;
            hintRowRect = hintRect;
            hintRowGroup = hintGroup;
            hintLabel = hint;
            compareButton = compareBtn;
            slots = slotRefs ?? new SlotRefs[SlotCount];
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        public SlotRefs GetSlot(int index) =>
            slots != null && index >= 0 && index < slots.Length ? slots[index] : null;

        public void TriggerLongPressForTest(int slotIndex)
        {
            OnSlotLongPressed(slotIndex);
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            backButton?.Button?.onClick.AddListener(OnBackClicked);
            editButton?.Button?.onClick.AddListener(OnEditClicked);
            cancelDeleteButton?.Button?.onClick.AddListener(OnCancelDeleteClicked);
            selectAllButton?.Button?.onClick.AddListener(OnSelectAllClicked);
            deleteConfirmButton?.Button?.onClick.AddListener(OnConfirmMultiDeleteClicked);
            compareButton?.Button?.onClick.AddListener(OnCompareClicked);
            emptyBackButton?.Button?.onClick.AddListener(OnBackClicked);

            if (slots != null)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    int idx = i;
                    UILongPressTrigger trigger = slots[i]?.longPress;
                    if (trigger == null) continue;
                    // Wire exclusively via UILongPressTrigger so quick tap & 550ms long press never double-fire.
                    trigger.ShortClicked += () => OnSlotShortClicked(idx);
                    trigger.LongPressed += () => OnSlotLongPressed(idx);
                }
            }

            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backButton?.Button?.onClick.RemoveListener(OnBackClicked);
            editButton?.Button?.onClick.RemoveListener(OnEditClicked);
            cancelDeleteButton?.Button?.onClick.RemoveListener(OnCancelDeleteClicked);
            selectAllButton?.Button?.onClick.RemoveListener(OnSelectAllClicked);
            deleteConfirmButton?.Button?.onClick.RemoveListener(OnConfirmMultiDeleteClicked);
            compareButton?.Button?.onClick.RemoveListener(OnCompareClicked);
            emptyBackButton?.Button?.onClick.RemoveListener(OnBackClicked);

            CancelIntroAnimations();
            deleteMode = false;
            wasOpen = false;
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.ARLab &&
                        snapshot.ActiveSheet == HudSheet.Gallery &&
                        !snapshot.ShowBlockingSystemScrim;

            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.SlideInRight : ScreenTransition.SlideOutRight);

            if (!open)
            {
                CancelIntroAnimations();
                deleteMode = false;
                wasOpen = false;
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
            {
                deleteMode = false;
                selectedDeleteIds.Clear();
                pendingIntro = true;
            }

            RefreshView();
        }

        private void RefreshView()
        {
            if (coordinator == null)
                return;

            UITextCatalog.GalleryText g = coordinator.Text.gallery;
            UITheme theme = coordinator.Theme;

            // 1. Rebuild canonical slot -> ExperimentResult lookup and prune stale selections.
            slotResults.Clear();
            var liveIds = new HashSet<Guid>();
            IReadOnlyList<ExperimentResult> results = coordinator.ResultsManager != null
                ? coordinator.ResultsManager.Results
                : Array.Empty<ExperimentResult>();

            for (int i = 0; i < results.Count; i++)
            {
                ExperimentResult r = results[i];
                if (r == null) continue;
                liveIds.Add(r.Id);

                int slotIdx = FindCanonicalIndex(r.Water, r.Light);
                if (slotIdx >= 0)
                    slotResults[slotIdx] = r;
            }

            selectedCompareIds.RemoveAll(id => !liveIds.Contains(id));
            selectedDeleteIds.RemoveAll(id => !liveIds.Contains(id));

            lastSavedCount = results.Count;
            bool hasSaved = lastSavedCount > 0;
            bool showDeleteMode = deleteMode && hasSaved;
            if (!hasSaved)
                deleteMode = false;

            // 2. Top Bar (Normal vs Delete Mode)
            if (normalTopBar != null) normalTopBar.SetActive(!showDeleteMode);
            if (deleteTopBar != null) deleteTopBar.SetActive(showDeleteMode);

            if (titleLabel != null) titleLabel.text = g.title;
            if (deleteTitleLabel != null) deleteTitleLabel.text = g.deleteTitle;
            if (cancelDeleteButton != null) cancelDeleteButton.SetLabel(g.cancel);

            if (editButton != null && theme != null)
            {
                editButton.SetLabel(g.edit);
                editButton.ConfigureColors(theme.ivory, theme.moss, theme.ivory, theme.moss, theme.taupe, theme.taupe);
                editButton.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                editButton.SetState(hasSaved ? UIButtonVisual.InteractionState.Enabled : UIButtonVisual.InteractionState.SoftLocked);
            }

            bool allSelectedForDelete = hasSaved && selectedDeleteIds.Count == lastSavedCount;
            if (selectAllButton != null && theme != null)
            {
                selectAllButton.SetLabel(allSelectedForDelete ? g.none : g.all);
                selectAllButton.ConfigureColors(theme.ivory, theme.moss, theme.ivory, theme.moss, theme.taupe, theme.taupe);
                selectAllButton.SetState(UIButtonVisual.InteractionState.Enabled);
            }

            if (deleteConfirmButton != null && theme != null)
            {
                deleteConfirmButton.SetLabel(UITextCatalog.SafeFormat(g.deleteCountFormat, selectedDeleteIds.Count));
                deleteConfirmButton.ConfigureColors(theme.brickRed, Color.white, theme.brickRed, Color.white, theme.brickRed, theme.brickDark);
                deleteConfirmButton.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                deleteConfirmButton.SetState(selectedDeleteIds.Count > 0
                    ? UIButtonVisual.InteractionState.Enabled
                    : UIButtonVisual.InteractionState.SoftLocked);
            }

            // 3. Empty State vs Filled Grid
            if (emptyStateCard != null) emptyStateCard.SetActive(!hasSaved);
            if (filledContent != null) filledContent.SetActive(hasSaved);

            if (!hasSaved)
            {
                if (emptyTitleLabel != null) emptyTitleLabel.text = g.emptyTitle;
                if (emptyBodyLabel != null) emptyBodyLabel.text = g.emptyBody;
                if (emptyBackButton != null) emptyBackButton.SetLabel(g.backToAr);
            }
            else
            {
                // Hint & Compare Row
                if (hintLabel != null)
                {
                    hintLabel.text = showDeleteMode
                        ? UITextCatalog.SafeFormat(g.selectedToDeleteFormat, selectedDeleteIds.Count)
                        : UITextCatalog.SafeFormat(g.progressHintFormat, lastSavedCount);
                }

                bool canCompare = selectedCompareIds.Count == 2;
                if (compareButton != null && theme != null)
                {
                    compareButton.gameObject.SetActive(!showDeleteMode);
                    compareButton.SetLabel(g.compare);
                    compareButton.ConfigureColors(theme.chestnut, Color.white, theme.chestnut, Color.white, theme.chestnut, theme.walnut);
                    compareButton.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                    compareButton.SetState(canCompare
                        ? UIButtonVisual.InteractionState.Enabled
                        : UIButtonVisual.InteractionState.SoftLocked);
                }

                // Bind 6 slots in canonical AA/AN/EA/EN/NA/NN order
                for (int i = 0; i < slots.Length; i++)
                    BindSlot(slots[i], i, showDeleteMode, g, theme);
            }

            // Reset scroll & run one-shot staggered entrance on screen entry only.
            if (pendingIntro)
            {
                pendingIntro = false;
                ResetScrollToTop();
                RunIntroAnimations(hasSaved);
            }
        }

        private void ResetScrollToTop()
        {
            if (scrollRect == null || scrollRect.content == null)
                return;

            scrollRect.StopMovement();
            Vector2 pos = scrollRect.content.anchoredPosition;
            pos.y = 0f;
            scrollRect.content.anchoredPosition = pos;

            if (scrollRect.content.rect.width > 200f)
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
        }

        private void BindSlot(SlotRefs slot, int index, bool showDeleteMode, UITextCatalog.GalleryText g, UITheme theme)
        {
            if (slot == null)
                return;

            bool isSaved = slotResults.TryGetValue(index, out ExperimentResult res) && res != null;
            if (slot.savedCard != null) slot.savedCard.SetActive(isSaved);
            if (slot.lockedCard != null) slot.lockedCard.SetActive(!isSaved);

            if (!isSaved)
            {
                if (slot.lockedLabel != null)
                    slot.lockedLabel.text = g.lockedSlot;
                return;
            }

            bool isSelected = showDeleteMode
                ? selectedDeleteIds.Contains(res.Id)
                : selectedCompareIds.Contains(res.Id);

            Color healthColor = ResolveHealthColor(res.Water, res.Light, theme);
            string healthText = ResolveHealthLabel(res.Water, res.Light, g);

            if (slot.codeLabel != null)
                slot.codeLabel.text = res.ShortCode;
            if (slot.healthLabel != null)
                slot.healthLabel.text = healthText;
            if (slot.leafBadgeBg != null)
                slot.leafBadgeBg.color = healthColor;
            if (slot.leafBadgeIcon != null)
                slot.leafBadgeIcon.color = Color.white;

            if (theme != null)
            {
                Color cardBg = isSelected
                    ? (showDeleteMode ? (Color)theme.brickTint : (Color)theme.sandWash)
                    : (Color)theme.ivory;
                Color selColor = showDeleteMode ? (Color)theme.brickRed : (Color)theme.chestnut;
                Color borderCol = isSelected ? selColor : (Color)theme.sandstone;
                Color lipCol = isSelected
                    ? (showDeleteMode ? (Color)theme.brickDark : (Color)theme.walnut)
                    : (Color)theme.sandstoneLip;

                if (slot.savedFill != null) slot.savedFill.color = cardBg;
                if (slot.savedBorder != null) slot.savedBorder.color = borderCol;
                if (slot.savedLip != null) slot.savedLip.color = lipCol;

                if (slot.waterGlyph != null)
                {
                    slot.waterGlyph.sprite = res.Water switch
                    {
                        WaterCondition.NoWater => theme.iconWaterOff,
                        WaterCondition.ExcessWater => theme.iconWaterExcess,
                        _ => theme.iconWaterDrop
                    };
                    slot.waterGlyph.color = res.Water switch
                    {
                        WaterCondition.NoWater => theme.umber,
                        WaterCondition.ExcessWater => theme.slateBlueDark,
                        _ => theme.slateBlue
                    };
                }

                if (slot.lightGlyph != null)
                {
                    slot.lightGlyph.sprite = res.Light == LightCondition.NoLight ? theme.iconMoon : theme.iconSun;
                    slot.lightGlyph.color = res.Light == LightCondition.NoLight ? theme.umber : theme.honeyGold;
                }

                if (slot.checkCircle != null)
                {
                    bool showCircle = showDeleteMode || isSelected;
                    slot.checkCircle.SetActive(showCircle);
                    if (slot.checkCircleBg != null)
                        slot.checkCircleBg.color = isSelected ? selColor : (Color)theme.sandstone;
                    if (slot.checkCircleIcon != null)
                        slot.checkCircleIcon.gameObject.SetActive(isSelected);
                }
            }
        }

        private void OnBackClicked()
        {
            coordinator?.CloseSheet();
        }

        private void OnEditClicked()
        {
            if (coordinator == null) return;
            if (lastSavedCount <= 0)
            {
                coordinator.ShowToast(coordinator.Text.toasts.saveOneFirst);
                return;
            }
            deleteMode = true;
            selectedDeleteIds.Clear();
            RefreshView();
        }

        private void OnCancelDeleteClicked()
        {
            deleteMode = false;
            selectedDeleteIds.Clear();
            RefreshView();
        }

        private void OnSelectAllClicked()
        {
            if (coordinator == null || coordinator.ResultsManager == null)
                return;

            IReadOnlyList<ExperimentResult> results = coordinator.ResultsManager.Results;
            bool allSelected = results.Count > 0 && selectedDeleteIds.Count == results.Count;
            selectedDeleteIds.Clear();
            if (!allSelected)
            {
                for (int i = 0; i < results.Count; i++)
                {
                    if (results[i] != null)
                        selectedDeleteIds.Add(results[i].Id);
                }
            }
            RefreshView();
        }

        private void OnConfirmMultiDeleteClicked()
        {
            if (coordinator == null) return;
            int count = selectedDeleteIds.Count;
            if (count <= 0)
            {
                coordinator.ShowToast("Select at least 1 condition to delete");
                return;
            }

            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            string suffix = count == 1 ? string.Empty : "s";
            var idsCopy = new List<Guid>(selectedDeleteIds);

            RequestConfirmOrExecute(new ConfirmDialogRequest
            {
                Title = UITextCatalog.SafeFormat(d.deleteMultiTitleFormat, count, suffix),
                Body = UITextCatalog.SafeFormat(d.deleteMultiBodyFormat, count, suffix),
                ConfirmLabel = UITextCatalog.SafeFormat(coordinator.Text.gallery.deleteCountFormat, count),
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    coordinator.DeleteSavedResults(idsCopy);
                    selectedDeleteIds.Clear();
                    deleteMode = false;
                    RefreshView();
                }
            });
        }

        private void OnCompareClicked()
        {
            if (coordinator == null) return;
            if (selectedCompareIds.Count != 2)
            {
                coordinator.ShowToast("Pick 2 conditions to compare");
                return;
            }
            coordinator.OpenComparison(selectedCompareIds[0], selectedCompareIds[1]);
        }

        private void OnSlotShortClicked(int slotIndex)
        {
            if (!slotResults.TryGetValue(slotIndex, out ExperimentResult res) || res == null)
                return;

            if (deleteMode)
            {
                if (!selectedDeleteIds.Remove(res.Id))
                    selectedDeleteIds.Add(res.Id);
            }
            else
            {
                if (!selectedCompareIds.Remove(res.Id))
                {
                    if (selectedCompareIds.Count >= 2)
                        selectedCompareIds.RemoveAt(0);
                    selectedCompareIds.Add(res.Id);
                }
            }

            RefreshView();
        }

        private void OnSlotLongPressed(int slotIndex)
        {
            if (coordinator == null || deleteMode)
                return;
            if (!slotResults.TryGetValue(slotIndex, out ExperimentResult res) || res == null)
                return;

            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            Guid targetId = res.Id;
            RequestConfirmOrExecute(new ConfirmDialogRequest
            {
                Title = d.deleteSingleTitle,
                Body = d.deleteSingleBody,
                ConfirmLabel = d.deleteSingleConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    coordinator.DeleteSavedResult(targetId);
                    selectedCompareIds.Remove(targetId);
                    RefreshView();
                }
            });
        }

        private void RequestConfirmOrExecute(ConfirmDialogRequest request)
        {
            if (coordinator == null || request == null)
                return;

            // Phase 6 mounts ConfirmDialogView to subscribe to ConfirmRequested; before then, execute cleanly in Play Mode.
            if (coordinator.HasConfirmDialogListener)
                coordinator.RequestConfirmation(request);
            else
                request.OnConfirm?.Invoke();
        }

        private void RunIntroAnimations(bool hasSaved)
        {
            CancelIntroAnimations();
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                SnapIntroRest();
                return;
            }

            if (!hasSaved)
            {
                if (emptyStateCard != null && emptyStateGroup != null)
                {
                    Coroutine c = UITransitionHelper.FadeSlideUp(
                        this, emptyStateCard.transform as RectTransform, emptyStateGroup,
                        offsetY: 30f, startScale: 0.90f, duration: 0.36f, delay: 0.08f);
                    if (c != null) introCoroutines.Add(c);
                }
                return;
            }

            if (hintRowRect != null && hintRowGroup != null)
            {
                Coroutine h = UITransitionHelper.FadeSlideUp(
                    this, hintRowRect, hintRowGroup,
                    offsetY: 32f, startScale: 0.96f, duration: 0.34f, delay: 0.06f);
                if (h != null) introCoroutines.Add(h);
            }

            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                SlotRefs s = slots[i];
                if (s == null || s.slotRect == null || s.slotGroup == null) continue;
                float delay = 0.12f + i * 0.055f;
                Coroutine c = UITransitionHelper.FadeSlideUp(
                    this, s.slotRect, s.slotGroup,
                    offsetY: 30f, startScale: 0.88f, duration: 0.36f, delay: delay);
                if (c != null) introCoroutines.Add(c);
            }
        }

        private void SnapIntroRest()
        {
            if (emptyStateGroup != null) emptyStateGroup.alpha = 1f;
            if (emptyStateCard != null) emptyStateCard.transform.localScale = Vector3.one;
            if (hintRowGroup != null) hintRowGroup.alpha = 1f;
            if (hintRowRect != null) hintRowRect.localScale = Vector3.one;
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                SlotRefs s = slots[i];
                if (s == null) continue;
                if (s.slotGroup != null) s.slotGroup.alpha = 1f;
                if (s.slotRect != null) s.slotRect.localScale = Vector3.one;
            }
        }

        private void CancelIntroAnimations()
        {
            for (int i = 0; i < introCoroutines.Count; i++)
            {
                if (introCoroutines[i] != null)
                    StopCoroutine(introCoroutines[i]);
            }
            introCoroutines.Clear();
            SnapIntroRest();
        }

        private static int FindCanonicalIndex(WaterCondition water, LightCondition light)
        {
            for (int i = 0; i < CanonicalCombos.Length; i++)
            {
                if (CanonicalCombos[i].water == water && CanonicalCombos[i].light == light)
                    return i;
            }
            return -1;
        }

        private static Color ResolveHealthColor(WaterCondition water, LightCondition light, UITheme theme)
        {
            if (theme == null) return new Color32(74, 124, 56, 255);
            if (water == WaterCondition.NoWater) return theme.mutedStone;
            if (water == WaterCondition.ExcessWater) return theme.leafStunted;
            return light == LightCondition.NoLight ? new Color32(217, 165, 32, 255) : (Color)theme.moss;
        }

        private static string ResolveHealthLabel(WaterCondition water, LightCondition light, UITextCatalog.GalleryText g)
        {
            if (water == WaterCondition.NoWater) return g.healthDormant;
            if (water == WaterCondition.ExcessWater) return g.healthStunted;
            return light == LightCondition.NoLight ? g.healthEtiolated : g.healthHealthy;
        }
    }
}
```

---

## Step 4.4 — Create `ComparisonScreenView.cs` (`View 7`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/ComparisonScreenView.cs` and paste the complete script:

```csharp
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen Comparison (View 7): Condition Card A (Sienna) vs B (Slate-Blue) topped with 148×148 filled leaf
    /// heroes, MetricsComparisonCard grouped vertical bar chart with behind-bar dashed gridlines, and full-box tactile
    /// TakeawaySpoilerCard interpolating full "Water + Light" condition names on reveal.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ComparisonScreenView : MonoBehaviour
    {
        public const int MetricCount = 4;
        public const float MaxBarHeightPx = 302f;
        public const float MinNonZeroBarHeightPx = 22f;
        public const float ZeroStubBarHeightPx = 12f;

        [Serializable]
        public sealed class ConditionCardRefs
        {
            public RectTransform cardRect;
            public CanvasGroup cardGroup;
            public Image leafHero;
            public Image pillBg;
            public Image pillBorder;
            public TMP_Text codeLabel;
            public Image waterIcon;
            public TMP_Text waterText;
            public Image lightIcon;
            public TMP_Text lightText;
        }

        [Serializable]
        public sealed class MetricBarRefs
        {
            public RectTransform barARect;
            public Image barAImage;
            public TMP_Text valALabel;
            public CanvasGroup valAGroup;
            public RectTransform barBRect;
            public Image barBImage;
            public TMP_Text valBLabel;
            public CanvasGroup valBGroup;
            public TMP_Text metricNameLabel;
            public TMP_Text metricUnitLabel;
        }

        [Header("Core & Top Bar")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private UIButtonVisual backButton;
        [SerializeField] private TMP_Text titleLabel;

        [Header("Condition Summary Cards")]
        [SerializeField] private ConditionCardRefs cardA;
        [SerializeField] private ConditionCardRefs cardB;

        [Header("Metrics Chart Card")]
        [SerializeField] private RectTransform chartCardRect;
        [SerializeField] private CanvasGroup chartCardGroup;
        [SerializeField] private TMP_Text metricsTitleLabel;
        [SerializeField] private Image legendSwatchA;
        [SerializeField] private TMP_Text legendCodeA;
        [SerializeField] private Image legendSwatchB;
        [SerializeField] private TMP_Text legendCodeB;
        [SerializeField] private MetricBarRefs[] metrics = new MetricBarRefs[MetricCount];

        [Header("Takeaway Spoiler Card (Wrapper Separated from Tactile Button)")]
        [SerializeField] private RectTransform takeawayRevealWrap;
        [SerializeField] private CanvasGroup takeawayRevealGroup;
        [SerializeField] private UIButtonVisual takeawayButton;
        [SerializeField] private GameObject takeawayDashedBorder;
        [SerializeField] private GameObject takeawaySolidBorder;
        [SerializeField] private TMP_Text takeawayTitleLabel;
        [SerializeField] private GameObject hideIndicatorRoot;
        [SerializeField] private TMP_Text hideIndicatorLabel;
        [SerializeField] private GameObject spoilerHiddenRoot;
        [SerializeField] private TMP_Text spoilerBlurPreviewLabel;
        [SerializeField] private TMP_Text spoilerCtaLabel;
        [SerializeField] private GameObject spoilerRevealedRoot;
        [SerializeField] private TMP_Text revealedBodyLabel;

        private readonly List<Coroutine> introCoroutines = new(24);
        private bool wasOpen;
        private bool takeawayRevealed;
        private ExperimentResult currentA;
        private ExperimentResult currentB;

        public bool IsTakeawayRevealed => takeawayRevealed;
        public Button BackButton => backButton != null ? backButton.Button : null;
        public Button TakeawayButton => takeawayButton != null ? takeawayButton.Button : null;
        public string RevealedBodyText => revealedBodyLabel != null ? revealedBodyLabel.text : string.Empty;

        public void WireCore(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            ScrollRect bodyScroll,
            UIButtonVisual backBtn,
            TMP_Text headerTitle)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            scrollRect = bodyScroll;
            backButton = backBtn;
            titleLabel = headerTitle;
        }

        public void WireCardsAndChart(
            ConditionCardRefs a, ConditionCardRefs b,
            RectTransform chartRect, CanvasGroup chartGroup, TMP_Text metricsTitle,
            Image swatchA, TMP_Text codeA, Image swatchB, TMP_Text codeB,
            MetricBarRefs[] metricBars)
        {
            cardA = a;
            cardB = b;
            chartCardRect = chartRect;
            chartCardGroup = chartGroup;
            metricsTitleLabel = metricsTitle;
            legendSwatchA = swatchA;
            legendCodeA = codeA;
            legendSwatchB = swatchB;
            legendCodeB = codeB;
            metrics = metricBars ?? new MetricBarRefs[MetricCount];
        }

        public void WireTakeaway(
            RectTransform revealWrap, CanvasGroup revealGroup,
            UIButtonVisual cardButton, GameObject dashedBorder, GameObject solidBorder,
            TMP_Text heading, GameObject hideRoot, TMP_Text hideLabel,
            GameObject hiddenRoot, TMP_Text blurPreview, TMP_Text ctaLabel,
            GameObject revealedRoot, TMP_Text revealedBody)
        {
            takeawayRevealWrap = revealWrap;
            takeawayRevealGroup = revealGroup;
            takeawayButton = cardButton;
            takeawayDashedBorder = dashedBorder;
            takeawaySolidBorder = solidBorder;
            takeawayTitleLabel = heading;
            hideIndicatorRoot = hideRoot;
            hideIndicatorLabel = hideLabel;
            spoilerHiddenRoot = hiddenRoot;
            spoilerBlurPreviewLabel = blurPreview;
            spoilerCtaLabel = ctaLabel;
            spoilerRevealedRoot = revealedRoot;
            revealedBodyLabel = revealedBody;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        public void SetTakeawayRevealedImmediate(bool revealed)
        {
            takeawayRevealed = revealed;
            ApplyTakeawayVisuals();
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            backButton?.Button?.onClick.AddListener(OnBackClicked);
            takeawayButton?.Button?.onClick.AddListener(OnTakeawayClicked);

            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backButton?.Button?.onClick.RemoveListener(OnBackClicked);
            takeawayButton?.Button?.onClick.RemoveListener(OnTakeawayClicked);
            CancelIntroAnimations();
            wasOpen = false;
        }

        private void OnBackClicked()
        {
            coordinator?.OpenSheet(HudSheet.Gallery);
        }

        private void OnTakeawayClicked()
        {
            takeawayRevealed = !takeawayRevealed;
            ApplyTakeawayVisuals();
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.ARLab &&
                        snapshot.ActiveSheet == HudSheet.Compare &&
                        !snapshot.ShowBlockingSystemScrim;

            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.SlideInRight : ScreenTransition.SlideOutRight);

            if (!open)
            {
                CancelIntroAnimations();
                wasOpen = false;
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
            {
                takeawayRevealed = false;
                BindComparisonData();
                ResetScrollToTop();
                RunIntroAnimations();
            }
        }

        private void ResetScrollToTop()
        {
            if (scrollRect == null || scrollRect.content == null)
                return;

            scrollRect.StopMovement();
            Vector2 pos = scrollRect.content.anchoredPosition;
            pos.y = 0f;
            scrollRect.content.anchoredPosition = pos;

            if (scrollRect.content.rect.width > 200f)
                LayoutRebuilder.ForceRebuildLayoutImmediate(scrollRect.content);
        }

        private void BindComparisonData()
        {
            if (coordinator == null)
                return;

            UITextCatalog.ComparisonText c = coordinator.Text.comparison;
            UITheme theme = coordinator.Theme;
            if (titleLabel != null) titleLabel.text = c.title;
            if (metricsTitleLabel != null) metricsTitleLabel.text = c.metricsTitle;
            if (takeawayTitleLabel != null) takeawayTitleLabel.text = c.takeawayTitle;
            if (hideIndicatorLabel != null) hideIndicatorLabel.text = c.hide;
            if (spoilerCtaLabel != null) spoilerCtaLabel.text = c.tapToReveal;

            if (!coordinator.TryGetComparisonPair(out currentA, out currentB))
            {
                currentA = null;
                currentB = null;
                return;
            }

            Color colA = theme != null ? (Color)theme.sienna : new Color32(184, 83, 30, 255);
            Color tintA = theme != null ? (Color)theme.siennaTint : new Color32(255, 245, 236, 255);
            Color colB = theme != null ? (Color)theme.slateBlue : new Color32(43, 122, 158, 255);
            Color tintB = theme != null ? (Color)theme.slateBlueTint : new Color32(224, 241, 248, 255);

            BindConditionCard(cardA, currentA, colA, tintA, c, theme);
            BindConditionCard(cardB, currentB, colB, tintB, c, theme);

            if (legendSwatchA != null) legendSwatchA.color = colA;
            if (legendCodeA != null) { legendCodeA.text = currentA.ShortCode; legendCodeA.color = colA; }
            if (legendSwatchB != null) legendSwatchB.color = colB;
            if (legendCodeB != null) { legendCodeB.text = currentB.ShortCode; legendCodeB.color = colB; }

            float maxRoot = Mathf.Max(currentA.PrimaryRootMm, currentB.PrimaryRootMm, 1f);
            float maxStem = Mathf.Max(currentA.HypocotylMm, currentB.HypocotylMm, 1f);
            float aGrowth = Mathf.Clamp01(currentA.GrowthProgress) * 100f;
            float bGrowth = Mathf.Clamp01(currentB.GrowthProgress) * 100f;
            float aOpen = currentA.CotyledonOpeningPercent ?? 0f;
            float bOpen = currentB.CotyledonOpeningPercent ?? 0f;

            var rows = new (string name, string unit, string av, string bv, float ap, float bp)[]
            {
                (c.metricGrowth, c.metricGrowthUnit, $"{Mathf.RoundToInt(aGrowth)}", $"{Mathf.RoundToInt(bGrowth)}", aGrowth, bGrowth),
                (c.metricRoot, c.metricRootUnit, $"{currentA.PrimaryRootMm:0.0}", $"{currentB.PrimaryRootMm:0.0}", (currentA.PrimaryRootMm / maxRoot) * 100f, (currentB.PrimaryRootMm / maxRoot) * 100f),
                (c.metricStem, c.metricStemUnit, $"{currentA.HypocotylMm:0.0}", $"{currentB.HypocotylMm:0.0}", (currentA.HypocotylMm / maxStem) * 100f, (currentB.HypocotylMm / maxStem) * 100f),
                (c.metricOpen, c.metricOpenUnit, $"{Mathf.RoundToInt(aOpen)}", $"{Mathf.RoundToInt(bOpen)}", aOpen, bOpen)
            };

            Color zeroCol = theme != null ? (Color)theme.sandstone : new Color32(227, 214, 198, 255);
            for (int i = 0; i < metrics.Length && i < rows.Length; i++)
            {
                MetricBarRefs m = metrics[i];
                if (m == null) continue;
                var data = rows[i];

                if (m.metricNameLabel != null) m.metricNameLabel.text = data.name;
                if (m.metricUnitLabel != null) m.metricUnitLabel.text = data.unit;

                SetBarGeometry(m.barARect, m.barAImage, data.ap, colA, zeroCol);
                SetBarGeometry(m.barBRect, m.barBImage, data.bp, colB, zeroCol);

                if (m.valALabel != null) { m.valALabel.text = data.av; m.valALabel.color = colA; }
                if (m.valBLabel != null) { m.valBLabel.text = data.bv; m.valBLabel.color = colB; }
            }

            ApplyTakeawayVisuals();
        }

        private static void SetBarGeometry(RectTransform barRect, Image barImg, float percent, Color activeCol, Color zeroCol)
        {
            float clamped = Mathf.Clamp(percent, 0f, 100f);
            float h = clamped > 0.01f
                ? Mathf.Max(MinNonZeroBarHeightPx, (clamped / 100f) * MaxBarHeightPx)
                : ZeroStubBarHeightPx;

            if (barRect != null)
            {
                barRect.pivot = new Vector2(0.5f, 0f);
                Vector2 sd = barRect.sizeDelta;
                sd.y = Mathf.Round(h);
                barRect.sizeDelta = sd;
            }
            if (barImg != null)
                barImg.color = clamped > 0.01f ? activeCol : zeroCol;
        }

        private static void BindConditionCard(
            ConditionCardRefs card, ExperimentResult res, Color accent, Color tint,
            UITextCatalog.ComparisonText c, UITheme theme)
        {
            if (card == null || res == null) return;

            if (card.pillBg != null) card.pillBg.color = tint;
            if (card.pillBorder != null) card.pillBorder.color = accent;
            if (card.codeLabel != null) { card.codeLabel.text = res.ShortCode; card.codeLabel.color = accent; }

            if (card.leafHero != null && theme != null)
                card.leafHero.color = ResolveLeafHeroColor(res, theme);

            if (card.waterText != null)
            {
                card.waterText.text = res.Water switch
                {
                    WaterCondition.NoWater => c.waterNoWater,
                    WaterCondition.ExcessWater => c.waterExcess,
                    _ => c.waterAdequate
                };
            }
            if (card.lightText != null)
                card.lightText.text = res.Light == LightCondition.NoLight ? c.lightNoLight : c.lightAdequate;

            if (theme != null)
            {
                if (card.waterIcon != null)
                {
                    card.waterIcon.sprite = res.Water switch
                    {
                        WaterCondition.NoWater => theme.iconWaterOff,
                        WaterCondition.ExcessWater => theme.iconWaterExcess,
                        _ => theme.iconWaterDrop
                    };
                    card.waterIcon.color = res.Water switch
                    {
                        WaterCondition.NoWater => theme.umber,
                        WaterCondition.ExcessWater => theme.slateBlueDark,
                        _ => theme.slateBlue
                    };
                }
                if (card.lightIcon != null)
                {
                    card.lightIcon.sprite = res.Light == LightCondition.NoLight ? theme.iconMoon : theme.iconSun;
                    card.lightIcon.color = res.Light == LightCondition.NoLight ? theme.umber : theme.honeyGold;
                }
            }
        }

        private static Color ResolveLeafHeroColor(ExperimentResult res, UITheme theme)
        {
            if (!res.CotyledonColor.HasValue)
                return theme.sandstone;
            return res.Light == LightCondition.NoLight ? (Color)theme.leafPale : (Color)theme.moss;
        }

        private void ApplyTakeawayVisuals()
        {
            if (takeawayDashedBorder != null) takeawayDashedBorder.SetActive(!takeawayRevealed);
            if (takeawaySolidBorder != null) takeawaySolidBorder.SetActive(takeawayRevealed);
            if (hideIndicatorRoot != null) hideIndicatorRoot.SetActive(takeawayRevealed);
            if (spoilerHiddenRoot != null) spoilerHiddenRoot.SetActive(!takeawayRevealed);
            if (spoilerRevealedRoot != null) spoilerRevealedRoot.SetActive(takeawayRevealed);

            if (coordinator == null || currentA == null || currentB == null)
                return;

            string fullA = $"{currentA.WaterLabel} + {currentA.LightLabel}";
            string fullB = $"{currentB.WaterLabel} + {currentB.LightLabel}";
            string fmt = coordinator.Text.comparison.takeawayBodyFormat;

            if (revealedBodyLabel != null)
                revealedBodyLabel.text = UITextCatalog.SafeFormat(fmt, $"<b>{currentA.ShortCode}</b>", fullA, $"<b>{currentB.ShortCode}</b>", fullB);
            if (spoilerBlurPreviewLabel != null)
                spoilerBlurPreviewLabel.text = $"Comparing {currentA.ShortCode} against {currentB.ShortCode} highlights how water triggers germination while light drives chlorophyll greening and compact stems.";
        }

        private void RunIntroAnimations()
        {
            CancelIntroAnimations();
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                SnapIntroRest();
                return;
            }

            if (cardA != null && cardA.cardRect != null && cardA.cardGroup != null)
                Add(UITransitionHelper.FadeSlideUp(this, cardA.cardRect, cardA.cardGroup, 58f, 0.96f, 0.52f, 0.18f));
            if (cardB != null && cardB.cardRect != null && cardB.cardGroup != null)
                Add(UITransitionHelper.FadeSlideUp(this, cardB.cardRect, cardB.cardGroup, 58f, 0.96f, 0.52f, 0.38f));
            if (chartCardRect != null && chartCardGroup != null)
                Add(UITransitionHelper.FadeSlideUp(this, chartCardRect, chartCardGroup, 58f, 0.96f, 0.52f, 0.60f));

            if (metrics != null)
            {
                for (int i = 0; i < metrics.Length; i++)
                {
                    MetricBarRefs m = metrics[i];
                    if (m == null) continue;
                    float barDelayA = 0.86f + i * 0.14f;
                    float barDelayB = 0.94f + i * 0.14f;
                    float valDelayA = 1.18f + i * 0.14f;
                    float valDelayB = 1.26f + i * 0.14f;

                    if (m.barARect != null) Add(UITransitionHelper.ScaleYFromZero(this, m.barARect, 0.64f, barDelayA));
                    if (m.barBRect != null) Add(UITransitionHelper.ScaleYFromZero(this, m.barBRect, 0.64f, barDelayB));
                    if (m.valALabel != null && m.valAGroup != null)
                        Add(UITransitionHelper.FadeSlideUp(this, m.valALabel.rectTransform, m.valAGroup, 22f, 1f, 0.30f, valDelayA));
                    if (m.valBLabel != null && m.valBGroup != null)
                        Add(UITransitionHelper.FadeSlideUp(this, m.valBLabel.rectTransform, m.valBGroup, 22f, 1f, 0.30f, valDelayB));
                }
            }

            if (takeawayRevealWrap != null && takeawayRevealGroup != null)
                Add(UITransitionHelper.FadeSlideUp(this, takeawayRevealWrap, takeawayRevealGroup, 58f, 0.96f, 0.52f, 1.48f));
        }

        private void Add(Coroutine c)
        {
            if (c != null) introCoroutines.Add(c);
        }

        private void SnapIntroRest()
        {
            if (cardA != null) { if (cardA.cardGroup != null) cardA.cardGroup.alpha = 1f; if (cardA.cardRect != null) cardA.cardRect.localScale = Vector3.one; }
            if (cardB != null) { if (cardB.cardGroup != null) cardB.cardGroup.alpha = 1f; if (cardB.cardRect != null) cardB.cardRect.localScale = Vector3.one; }
            if (chartCardGroup != null) chartCardGroup.alpha = 1f;
            if (chartCardRect != null) chartCardRect.localScale = Vector3.one;
            if (metrics != null)
            {
                for (int i = 0; i < metrics.Length; i++)
                {
                    MetricBarRefs m = metrics[i];
                    if (m == null) continue;
                    if (m.barARect != null) m.barARect.localScale = Vector3.one;
                    if (m.barBRect != null) m.barBRect.localScale = Vector3.one;
                    if (m.valAGroup != null) m.valAGroup.alpha = 1f;
                    if (m.valBGroup != null) m.valBGroup.alpha = 1f;
                }
            }
            if (takeawayRevealGroup != null) takeawayRevealGroup.alpha = 1f;
            if (takeawayRevealWrap != null) takeawayRevealWrap.localScale = Vector3.one;
        }

        private void CancelIntroAnimations()
        {
            for (int i = 0; i < introCoroutines.Count; i++)
            {
                if (introCoroutines[i] != null)
                    StopCoroutine(introCoroutines[i]);
            }
            introCoroutines.Clear();
            SnapIntroRest();
        }
    }
}
```

---

## Step 4.5 — Create `BuildPhase4GalleryCompare.cs`

Create `Assets/Scripts/Editor/PlantGrowthUI/Builders/BuildPhase4GalleryCompare.cs` and paste the complete script:

```csharp
using System;
using System.Collections.Generic;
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
/// Builds modular Phase 4 prefabs (Screen_Gallery, Screen_Comparison), reassembles PlantARHudCanvas.prefab
/// in strict 10-layer SafeArea z-order preserving all Phase 2 & 3 bindings, re-wires AR_BeanTracking.unity,
/// and runs the automated 5-capture Phase 4 Verification Gate.
/// </summary>
public static class BuildPhase4GalleryCompare
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 4 - Build and Verify Gate")]
    public static void BuildAndVerifyPhase4()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 4 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");

        // Ensure all Phase 2 & Phase 3 modular prefabs exist.
        GameObject scanPrefab = RequirePrefab(ScreensFolder + "/Screen_ScanOverlay.prefab");
        GameObject hotspotPrefab = RequirePrefab(ScreensFolder + "/Screen_HotspotLayer.prefab");
        GameObject activePrefab = RequirePrefab(ScreensFolder + "/Screen_ActiveARHud.prefab");
        GameObject partsPrefab = RequirePrefab(ScreensFolder + "/Screen_PartsSheet.prefab");
        GameObject condPrefab = RequirePrefab(ScreensFolder + "/Screen_ConditionsSheet.prefab");
        GameObject tabPrefab = RequirePrefab(ScreensFolder + "/Widget_BottomTabBar.prefab");
        GameObject helpPrefab = RequirePrefab(ScreensFolder + "/Screen_Help.prefab");
        GameObject toastPrefab = RequirePrefab(ScreensFolder + "/Widget_ToastOverlay.prefab");

        theme.ApplyScaleConfig(scale);

        // 1. Author standalone Phase 4 modular prefabs inside a clean temporary Stage Canvas.
        GameObject tempCanvas = CreateRootCanvasShell("TempPhase4Stage", theme, text, scale, sounds,
            out Transform safe, out PlantARHudCoordinator coord, out _, out _, out _);
        try
        {
            GameObject galleryPrefab = SaveModulePrefab(BuildGalleryScreen(safe, coord, theme, scale), ScreensFolder + "/Screen_Gallery.prefab");
            GameObject comparePrefab = SaveModulePrefab(BuildComparisonScreen(safe, coord, theme, scale), ScreensFolder + "/Screen_Comparison.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Reassemble PlantARHudCanvas.prefab in exact 10-layer z-order inside SafeArea:
            // ScanOverlay -> HotspotLayer -> ActiveARHud -> PartsSheet -> ConditionsSheet -> Gallery -> BottomTabBar -> Comparison -> Help -> ToastOverlay
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds,
                out Transform hudSafe, out PlantARHudCoordinator hudCoord, out UIAudioPlayer hudAudio,
                out OutsideTapDismissController hudDismiss, out PlantARViewportController hudViewport);
            try
            {
                WireRootHudFromModules(
                    hudSafe,
                    scanPrefab, hotspotPrefab, activePrefab, partsPrefab, condPrefab,
                    galleryPrefab, tabPrefab, comparePrefab, helpPrefab, toastPrefab,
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

        // 4. Execute full Phase 4 Verification Gate (5 PNG captures + containment + raycast + interactive flows).
        VerifyPhase4Instance(theme);
    }

    private static GameObject RequirePrefab(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(path)
        ?? throw new InvalidOperationException($"Missing required prefab at {path}. Run Phase 2 & 3 Gates first.");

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

    private static GameObject BuildGalleryScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Gallery", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<GalleryScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;

        // Reserve bottom clearance for Widget_BottomTabBar (stays visible on Gallery).
        float bottomPad = Mathf.Round(theme.tabBarHeightPx) + 20f;
        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(44, 44, 28, Mathf.RoundToInt(bottomPad));
        vVlg.spacing = 28f;
        vVlg.childControlWidth = true;
        vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true;
        vVlg.childForceExpandHeight = false;

        // ---- 1. Dual-Mode Top Bar + Sandstone Divider ----
        GameObject headerWrap = UIKitBuilder.CreateChild("GalleryTopBar", visual.transform, typeof(RectTransform), typeof(LayoutElement));
        var hLe = headerWrap.GetComponent<LayoutElement>();
        hLe.minHeight = hLe.preferredHeight = 160f;
        UIKitBuilder.CreateHeaderDivider(headerWrap.transform, theme);

        // Normal Mode Row
        HorizontalLayoutGroup normalRow = UIKitBuilder.CreateHRow("NormalTopBar", headerWrap.transform, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 22));
        UIKitBuilder.StretchFull(normalRow.GetComponent<RectTransform>());
        UIButtonVisual backBtn = UIKitBuilder.CreateRoundedFab("BackBtn", normalRow.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, theme.iconBack, 118f);
        TMP_Text titleLbl = UIKitBuilder.CreateLabel("Title", normalRow.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Gallery", false, scale, theme);
        titleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual editBtn = UIKitBuilder.CreateStickerButton("EditBtn", normalRow.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "Edit...", null, 180f, 108f, theme.taupe);

        // Delete Mode Row
        HorizontalLayoutGroup deleteRow = UIKitBuilder.CreateHRow("DeleteTopBar", headerWrap.transform, 16f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 22));
        UIKitBuilder.StretchFull(deleteRow.GetComponent<RectTransform>());
        UIButtonVisual cancelDelBtn = UIKitBuilder.CreateStickerButton("CancelDeleteBtn", deleteRow.transform, theme, scale, theme.ivory, theme.taupe, theme.espresso, "Cancel", null, 196f, 108f, theme.taupe);
        TMP_Text delTitleLbl = UIKitBuilder.CreateLabel("DeleteTitle", deleteRow.transform, theme.fontDisplay, theme.headingSize, theme.brickRed, TextAlignmentOptions.Left, "Delete Conditions", false, scale, theme);
        delTitleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual allBtn = UIKitBuilder.CreateStickerButton("SelectAllBtn", deleteRow.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "All", null, 136f, 108f, theme.taupe);
        UIButtonVisual delConfirmBtn = UIKitBuilder.CreateStickerButton("DeleteConfirmBtn", deleteRow.transform, theme, scale, theme.brickRed, theme.brickDark, Color.white, "Delete (0)", null, 240f, 108f, theme.brickRed);
        deleteRow.gameObject.SetActive(false);

        // ---- 2. Scrollable Body ----
        ScrollRect bodyScroll = UIKitBuilder.CreateScrollArea("GalleryScroll", visual.transform, 32f, out RectTransform content);
        bodyScroll.GetComponent<RectTransform>().sizeDelta = new Vector2(1192f, 2200f);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 8, 32);

        // 2a. Empty State Card (dashed border)
        GameObject emptyCard = UIKitBuilder.CreateChild("GalleryEmptyStateCard", content, typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var ecBg = emptyCard.GetComponent<Image>();
        ecBg.sprite = theme.cardSprite;
        ecBg.type = Image.Type.Sliced;
        ecBg.color = theme.ivory;
        ecBg.raycastTarget = false;

        GameObject ecDash = UIKitBuilder.CreateChild("DashedBorder", emptyCard.transform, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
        ecDash.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(ecDash.GetComponent<RectTransform>());
        ecDash.GetComponent<UIDashedRoundedBorder>().Configure(theme.taupe, 44f, 8f, 22f, 16f);

        var ecVlg = emptyCard.GetComponent<VerticalLayoutGroup>();
        ecVlg.padding = new RectOffset(64, 64, 72, 72);
        ecVlg.spacing = 32f;
        ecVlg.childAlignment = TextAnchor.MiddleCenter;
        ecVlg.childControlWidth = true; ecVlg.childControlHeight = true;
        ecVlg.childForceExpandWidth = true; ecVlg.childForceExpandHeight = false;

        TMP_Text emptyTitle = UIKitBuilder.CreateLabel("EmptyTitle", emptyCard.transform, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "No Conditions Collected Yet", true, scale, theme);
        TMP_Text emptyBody = UIKitBuilder.CreateLabel("EmptyBody", emptyCard.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Finish growing a mung bean in AR and tap the camera Save button to collect your first condition.", true, scale, theme);
        UIButtonVisual emptyCta = UIKitBuilder.CreateStickerButton("BackToArBtn", emptyCard.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "Back to AR Lab", null, 360f, 148f, theme.chestnut);

        // 2b. Filled Content (Hint/Compare Row + 3×2 Grid)
        VerticalLayoutGroup filledCol = UIKitBuilder.CreateVCol("FilledContent", content, 36f);
        HorizontalLayoutGroup hintRow = UIKitBuilder.CreateHRow("GalleryHintAndCompareRow", filledCol.transform, 24f, TextAnchor.MiddleCenter);
        var hintGroup = hintRow.gameObject.AddComponent<CanvasGroup>();
        hintRow.gameObject.AddComponent<LayoutElement>().minHeight = 132f;

        TMP_Text hintLbl = UIKitBuilder.CreateLabel("HintLabel", hintRow.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "0/6 collected · Pick 2 to compare", true, scale, theme);
        hintLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual compareBtn = UIKitBuilder.CreateStickerButton("CompareBtn", hintRow.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "Compare", theme.iconCompare, 290f, 128f, theme.chestnut);

        // 3 HorizontalLayoutGroup rows × 2 equal-width columns = responsive 2×3 grid
        var slots = new GalleryScreenView.SlotRefs[GalleryScreenView.SlotCount];
        for (int rowIdx = 0; rowIdx < 3; rowIdx++)
        {
            HorizontalLayoutGroup gridRow = UIKitBuilder.CreateHRow($"GridRow_{rowIdx}", filledCol.transform, 44f, TextAnchor.UpperCenter, expandW: true, expandH: true);
            for (int colIdx = 0; colIdx < 2; colIdx++)
            {
                int slotIdx = rowIdx * 2 + colIdx;
                var combo = GalleryScreenView.CanonicalCombos[slotIdx];
                slots[slotIdx] = BuildGallerySlot(gridRow.transform, slotIdx, combo.water, combo.light, combo.code, theme, scale);
            }
        }

        visual.SetActive(false);
        view.WireCore(coord, visual, bodyScroll);
        view.WireTopBar(normalRow.gameObject, backBtn, titleLbl, editBtn,
            deleteRow.gameObject, cancelDelBtn, delTitleLbl, allBtn, delConfirmBtn);
        view.WireBody(emptyCard, emptyCard.GetComponent<CanvasGroup>(), emptyTitle, emptyBody, emptyCta,
            filledCol.gameObject, hintRow.GetComponent<RectTransform>(), hintGroup, hintLbl, compareBtn, slots);
        return host;
    }

    private static GalleryScreenView.SlotRefs BuildGallerySlot(
        Transform rowParent, int index, WaterCondition water, LightCondition light, string code,
        UITheme theme, UIScaleConfig scale)
    {
        GameObject holder = UIKitBuilder.CreateChild($"Slot_{index}_{code}", rowParent, typeof(RectTransform), typeof(CanvasGroup), typeof(LayoutElement));
        var hLe = holder.GetComponent<LayoutElement>();
        hLe.minHeight = hLe.preferredHeight = 324f;
        hLe.flexibleWidth = 1f;

        // ---- Saved Card (no VLG on root so StretchFull(faceRect, 0, lip, 0, 0) gives crisp StickerLip press dip!) ----
        const float lipPx = 12f;
        GameObject savedObj = UIKitBuilder.CreateChild("SavedCard", holder.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(UIButtonVisual), typeof(UILongPressTrigger));
        UIKitBuilder.StretchFull(savedObj.GetComponent<RectTransform>());
        var hitImg = savedObj.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(savedObj.GetComponent<Button>(), hitImg);

        GameObject lipObj = UIKitBuilder.CreateChild("Lip", savedObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite;
        lipImg.type = Image.Type.Sliced;
        lipImg.color = theme.sandstoneLip;
        lipImg.raycastTarget = false;

        GameObject faceObj = UIKitBuilder.CreateChild("Face", savedObj.transform, typeof(RectTransform));
        var faceRect = faceObj.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(faceRect, 0f, lipPx, 0f, 0f);

        GameObject fillObj = UIKitBuilder.CreateChild("Fill", faceObj.transform, typeof(Image), typeof(LayoutElement));
        fillObj.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(fillObj.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
        var fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = theme.cardSprite;
        fillImg.type = Image.Type.Sliced;
        fillImg.color = theme.ivory;
        fillImg.raycastTarget = false;

        GameObject borderObj = UIKitBuilder.CreateChild("Border", faceObj.transform, typeof(Image), typeof(LayoutElement));
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(borderObj.GetComponent<RectTransform>());
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = theme.sandstone;
        borderImg.raycastTarget = false;

        var fVlg = faceObj.AddComponent<VerticalLayoutGroup>();
        fVlg.padding = new RectOffset(36, 36, 32, 30);
        fVlg.spacing = 20f;
        fVlg.childAlignment = TextAnchor.UpperLeft;
        fVlg.childControlWidth = true; fVlg.childControlHeight = true;
        fVlg.childForceExpandWidth = true; fVlg.childForceExpandHeight = false;

        // Top row: Leaf badge + ShortCode + selection check circle
        HorizontalLayoutGroup topRow = UIKitBuilder.CreateHRow("TopRow", faceObj.transform, 18f, TextAnchor.MiddleLeft);
        GameObject leafBgObj = UIKitBuilder.CreateChild("LeafBadge", topRow.transform, typeof(Image), typeof(LayoutElement));
        var lbLe = leafBgObj.GetComponent<LayoutElement>();
        lbLe.minWidth = lbLe.preferredWidth = 102f;
        lbLe.minHeight = lbLe.preferredHeight = 102f;
        var leafBgImg = leafBgObj.GetComponent<Image>();
        leafBgImg.sprite = theme.cardSprite;
        leafBgImg.type = Image.Type.Sliced;
        leafBgImg.color = theme.moss;
        leafBgImg.raycastTarget = false;

        Image leafIcon = UIKitBuilder.CreateIconGlyph("LeafIcon", leafBgObj.transform, theme.iconLeaf, Color.white, 54f);
        leafIcon.rectTransform.anchorMin = leafIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        leafIcon.rectTransform.anchoredPosition = Vector2.zero;

        TMP_Text codeLbl = UIKitBuilder.CreateLabel("CodeLabel", topRow.transform, theme.fontBold, theme.headingSize, theme.espresso, TextAlignmentOptions.Left, code, false, scale, theme);
        codeLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject chkObj = UIKitBuilder.CreateChild("CheckCircle", topRow.transform, typeof(Image), typeof(LayoutElement));
        var chkLe = chkObj.GetComponent<LayoutElement>();
        chkLe.minWidth = chkLe.preferredWidth = 74f;
        chkLe.minHeight = chkLe.preferredHeight = 74f;
        var chkBgImg = chkObj.GetComponent<Image>();
        chkBgImg.sprite = theme.circleSprite;
        chkBgImg.preserveAspect = true;
        chkBgImg.color = theme.chestnut;
        chkBgImg.raycastTarget = false;

        Image chkIcon = UIKitBuilder.CreateIconGlyph("CheckIcon", chkObj.transform, theme.iconCheck, Color.white, 40f);
        chkIcon.rectTransform.anchorMin = chkIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        chkIcon.rectTransform.anchoredPosition = Vector2.zero;
        chkObj.SetActive(false);

        // Middle row: inline Water + Light glyph pill
        HorizontalLayoutGroup pillWrap = UIKitBuilder.CreateHRow("GlyphPillWrap", faceObj.transform, 0f, TextAnchor.MiddleLeft);
        GameObject glyphPill = UIKitBuilder.CreateChild("GlyphPill", pillWrap.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        var gpBg = glyphPill.GetComponent<Image>();
        gpBg.sprite = theme.cardSprite; gpBg.type = Image.Type.Sliced; gpBg.color = theme.ivory; gpBg.raycastTarget = false;
        GameObject gpBorder = UIKitBuilder.CreateChild("Border", glyphPill.transform, typeof(Image), typeof(LayoutElement));
        gpBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(gpBorder.GetComponent<RectTransform>());
        var gpbImg = gpBorder.GetComponent<Image>();
        gpbImg.sprite = theme.cardOutlineSprite; gpbImg.type = Image.Type.Sliced; gpbImg.color = theme.sandstone; gpbImg.raycastTarget = false;

        var gpHlg = glyphPill.GetComponent<HorizontalLayoutGroup>();
        gpHlg.padding = new RectOffset(24, 24, 14, 14);
        gpHlg.spacing = 22f;
        gpHlg.childAlignment = TextAnchor.MiddleCenter;
        gpHlg.childControlWidth = true; gpHlg.childControlHeight = true;
        gpHlg.childForceExpandWidth = false; gpHlg.childForceExpandHeight = false;

        Image wGlyph = UIKitBuilder.CreateIconGlyph("WaterGlyph", glyphPill.transform, theme.iconWaterDrop, theme.slateBlue, 48f);
        Image lGlyph = UIKitBuilder.CreateIconGlyph("LightGlyph", glyphPill.transform, theme.iconSun, theme.honeyGold, 48f);

        // Bottom health label
        TMP_Text healthLbl = UIKitBuilder.CreateLabel("HealthLabel", faceObj.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "Thriving Sprout", true, scale, theme);

        // Wire UIButtonVisual with null icon/label so it never overwrites the multi-color child icons & labels.
        var savedVis = savedObj.GetComponent<UIButtonVisual>();
        savedVis.Wire(savedObj.GetComponent<Button>(), null, null, null, null, null, null, savedObj.GetComponent<CanvasGroup>());
        savedVis.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, null);

        // ---- Locked Dashed Slot ----
        GameObject lockedObj = UIKitBuilder.CreateChild("LockedSlot", holder.transform, typeof(Image), typeof(VerticalLayoutGroup));
        UIKitBuilder.StretchFull(lockedObj.GetComponent<RectTransform>());
        var lkBg = lockedObj.GetComponent<Image>();
        lkBg.sprite = theme.cardSprite; lkBg.type = Image.Type.Sliced; lkBg.color = Color.clear; lkBg.raycastTarget = false;

        GameObject lkDash = UIKitBuilder.CreateChild("DashedBorder", lockedObj.transform, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
        lkDash.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(lkDash.GetComponent<RectTransform>());
        lkDash.GetComponent<UIDashedRoundedBorder>().Configure(theme.taupe, 44f, 8f, 22f, 16f);

        var lkVlg = lockedObj.GetComponent<VerticalLayoutGroup>();
        lkVlg.padding = new RectOffset(28, 28, 28, 28);
        lkVlg.spacing = 16f;
        lkVlg.childAlignment = TextAnchor.MiddleCenter;
        lkVlg.childControlWidth = true; lkVlg.childControlHeight = true;
        lkVlg.childForceExpandWidth = false; lkVlg.childForceExpandHeight = false;

        UIKitBuilder.CreateIconGlyph("LockIcon", lockedObj.transform, theme.iconLock, theme.mutedStone, 54f);
        TMP_Text lockedLbl = UIKitBuilder.CreateLabel("LockedLabel", lockedObj.transform, theme.fontBold, theme.captionSize, theme.mutedStone, TextAlignmentOptions.Center, "Locked Slot", false, scale, theme);

        savedObj.SetActive(false);

        return new GalleryScreenView.SlotRefs
        {
            water = water,
            light = light,
            shortCode = code,
            slotRect = holder.GetComponent<RectTransform>(),
            slotGroup = holder.GetComponent<CanvasGroup>(),
            savedCard = savedObj,
            savedButton = savedVis,
            longPress = savedObj.GetComponent<UILongPressTrigger>(),
            savedFill = fillImg,
            savedBorder = borderImg,
            savedLip = lipImg,
            leafBadgeBg = leafBgImg,
            leafBadgeIcon = leafIcon,
            codeLabel = codeLbl,
            checkCircle = chkObj,
            checkCircleBg = chkBgImg,
            checkCircleIcon = chkIcon,
            waterGlyph = wGlyph,
            lightGlyph = lGlyph,
            healthLabel = healthLbl,
            lockedCard = lockedObj,
            lockedLabel = lockedLbl
        };
    }

    private static GameObject BuildComparisonScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Comparison", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ComparisonScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;

        // BottomTabBar is automatically hidden on HudSheet.Compare.
        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(44, 44, 28, 36);
        vVlg.spacing = 28f;
        vVlg.childControlWidth = true;
        vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true;
        vVlg.childForceExpandHeight = false;

        // ---- 1. Top Bar ----
        HorizontalLayoutGroup topBar = UIKitBuilder.CreateHRow("CompareTopBar", visual.transform, 28f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 22));
        topBar.gameObject.AddComponent<LayoutElement>().minHeight = 160f;
        UIButtonVisual backBtn = UIKitBuilder.CreateRoundedFab("BackBtn", topBar.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, theme.iconBack, 118f);
        UIKitBuilder.CreateHeaderDivider(topBar.transform, theme);
        TMP_Text titleLbl = UIKitBuilder.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Comparison", false, scale, theme);
        titleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        // ---- 2. Scrollable Body ----
        ScrollRect bodyScroll = UIKitBuilder.CreateScrollArea("CompareScroll", visual.transform, 36f, out RectTransform content);
        bodyScroll.GetComponent<RectTransform>().sizeDelta = new Vector2(1192f, 2360f);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 8, 36);

        // 2a. Condition Summary Cards A (Sienna) vs B (Slate-Blue)
        HorizontalLayoutGroup cardsRow = UIKitBuilder.CreateHRow("ConditionCardsRow", content, 36f, TextAnchor.UpperCenter, expandW: true, expandH: true);
        var cardA = BuildConditionSummaryCard("ConditionCardA", cardsRow.transform, "AA", theme.sienna, theme.siennaTint, theme, scale);
        var cardB = BuildConditionSummaryCard("ConditionCardB", cardsRow.transform, "AN", theme.slateBlue, theme.slateBlueTint, theme, scale);

        // 2b. MetricsComparisonCard (legend + behind-bar dashed gridlines + 4 rising bar pairs)
        GameObject chartCard = UIKitBuilder.CreateStickerCard("MetricsComparisonCard", content, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform chFace, out _, 12f);
        var chartGroup = chartCard.AddComponent<CanvasGroup>();
        var chVlg = chFace.gameObject.AddComponent<VerticalLayoutGroup>();
        chVlg.padding = new RectOffset(44, 44, 40, 40);
        chVlg.spacing = 28f;
        chVlg.childControlWidth = true; chVlg.childControlHeight = true;
        chVlg.childForceExpandWidth = true; chVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup chHdr = UIKitBuilder.CreateHRow("Header", chFace, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 0, 22));
        chHdr.gameObject.AddComponent<LayoutElement>().minHeight = 68f;
        UIKitBuilder.CreateHeaderDivider(chHdr.transform, theme);
        TMP_Text metricsTitle = UIKitBuilder.CreateLabel("MetricsTitle", chHdr.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "Metrics Comparison", false, scale, theme);
        metricsTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        HorizontalLayoutGroup legRow = UIKitBuilder.CreateHRow("Legend", chHdr.transform, 36f, TextAnchor.MiddleRight);
        BuildLegendItem(legRow.transform, "LegendA", "AA", theme.sienna, theme, scale, out Image swA, out TMP_Text legCodeA);
        BuildLegendItem(legRow.transform, "LegendB", "AN", theme.slateBlue, theme, scale, out Image swB, out TMP_Text legCodeB);

        // Plot Area (412 uPx) with behind-bar dashed top/mid rules & solid baseline
        GameObject plotWrap = UIKitBuilder.CreateVCol("PlotWrap", chFace, 16f).gameObject;
        GameObject plotArea = UIKitBuilder.CreateChild("PlotArea", plotWrap.transform, typeof(RectTransform), typeof(LayoutElement));
        var pLe = plotArea.GetComponent<LayoutElement>();
        pLe.minHeight = pLe.preferredHeight = 412f;

        UIKitBuilder.CreateDashedHorizontalRule("GridTop", plotArea.transform, theme.sandstone, 1f, 6f, 20, 0.55f);
        UIKitBuilder.CreateDashedHorizontalRule("GridMid", plotArea.transform, theme.sandstone, 0.5f, 6f, 20, 0.55f);

        GameObject baseline = UIKitBuilder.CreateChild("Baseline", plotArea.transform, typeof(Image));
        var blRect = baseline.GetComponent<RectTransform>();
        blRect.anchorMin = new Vector2(0f, 0f); blRect.anchorMax = new Vector2(1f, 0f); blRect.pivot = new Vector2(0.5f, 0f);
        blRect.anchoredPosition = Vector2.zero; blRect.sizeDelta = new Vector2(0f, 6f);
        baseline.GetComponent<Image>().color = theme.sandstone;
        baseline.GetComponent<Image>().raycastTarget = false;

        HorizontalLayoutGroup barsLayer = UIKitBuilder.CreateHRow("BarsLayer", plotArea.transform, 20f, TextAnchor.LowerCenter, expandW: true, expandH: true);
        UIKitBuilder.StretchFull(barsLayer.GetComponent<RectTransform>());
        HorizontalLayoutGroup labelsRow = UIKitBuilder.CreateHRow("MetricLabelsRow", plotWrap.transform, 20f, TextAnchor.UpperCenter, expandW: true, expandH: false);

        var metricRefs = new ComparisonScreenView.MetricBarRefs[ComparisonScreenView.MetricCount];
        string[] defNames = { "Growth", "Root", "Stem", "Open" };
        string[] defUnits = { "(%)", "(mm)", "(mm)", "(%)" };
        for (int i = 0; i < ComparisonScreenView.MetricCount; i++)
        {
            HorizontalLayoutGroup pairCol = UIKitBuilder.CreateHRow($"Pair_{defNames[i]}", barsLayer.transform, 14f, TextAnchor.LowerCenter, controlW: false, controlH: false, expandW: false, expandH: true);
            BuildSingleBar(pairCol.transform, "BarA", theme.sienna, theme, scale, out RectTransform bARect, out Image bAImg, out TMP_Text vALbl, out CanvasGroup vAGrp);
            BuildSingleBar(pairCol.transform, "BarB", theme.slateBlue, theme, scale, out RectTransform bBRect, out Image bBImg, out TMP_Text vBLbl, out CanvasGroup vBGrp);

            VerticalLayoutGroup lblCol = UIKitBuilder.CreateVCol($"Lbl_{defNames[i]}", labelsRow.transform, 4f, TextAnchor.UpperCenter, expandW: true);
            TMP_Text nLbl = UIKitBuilder.CreateLabel("Name", lblCol.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Center, defNames[i], false, scale, theme);
            TMP_Text uLbl = UIKitBuilder.CreateLabel("Unit", lblCol.transform, theme.fontRegular, theme.microSize, theme.umber, TextAlignmentOptions.Center, defUnits[i], false, scale, theme);

            metricRefs[i] = new ComparisonScreenView.MetricBarRefs
            {
                barARect = bARect, barAImage = bAImg, valALabel = vALbl, valAGroup = vAGrp,
                barBRect = bBRect, barBImage = bBImg, valBLabel = vBLbl, valBGroup = vBGrp,
                metricNameLabel = nLbl, metricUnitLabel = uLbl
            };
        }

        // 2c. Full-Box Tactile TakeawaySpoilerCard (outer reveal wrapper separated from tactile button!)
        GameObject revealWrap = UIKitBuilder.CreateChild("TakeawayRevealWrap", content, typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        var rwVlg = revealWrap.GetComponent<VerticalLayoutGroup>();
        rwVlg.childControlWidth = true; rwVlg.childControlHeight = true;
        rwVlg.childForceExpandWidth = true; rwVlg.childForceExpandHeight = false;

        GameObject spoilerBtnObj = UIKitBuilder.CreateChild("TakeawaySpoilerCard", revealWrap.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(UIButtonVisual));
        var spHit = spoilerBtnObj.GetComponent<Image>();
        spHit.color = Color.clear;
        spHit.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(spoilerBtnObj.GetComponent<Button>(), spHit);

        var spVlg = spoilerBtnObj.AddComponent<VerticalLayoutGroup>();
        spVlg.padding = new RectOffset(0, 0, 0, 14);
        spVlg.childControlWidth = true; spVlg.childControlHeight = true;
        spVlg.childForceExpandWidth = true; spVlg.childForceExpandHeight = true;

        GameObject spLip = UIKitBuilder.CreateChild("Lip", spoilerBtnObj.transform, typeof(Image), typeof(LayoutElement));
        spLip.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(spLip.GetComponent<RectTransform>());
        var spLipImg = spLip.GetComponent<Image>();
        spLipImg.sprite = theme.cardSprite; spLipImg.type = Image.Type.Sliced; spLipImg.color = theme.moss; spLipImg.raycastTarget = false;

        GameObject spFace = UIKitBuilder.CreateChild("Face", spoilerBtnObj.transform, typeof(RectTransform), typeof(VerticalLayoutGroup));
        GameObject spFill = UIKitBuilder.CreateChild("Fill", spFace.transform, typeof(Image), typeof(LayoutElement));
        spFill.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(spFill.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
        var spFillImg = spFill.GetComponent<Image>();
        spFillImg.sprite = theme.cardSprite; spFillImg.type = Image.Type.Sliced; spFillImg.color = theme.mossWash; spFillImg.raycastTarget = false;

        GameObject spDashed = UIKitBuilder.CreateChild("DashedBorder", spFace.transform, typeof(UIDashedRoundedBorder), typeof(LayoutElement));
        spDashed.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(spDashed.GetComponent<RectTransform>());
        spDashed.GetComponent<UIDashedRoundedBorder>().Configure(theme.moss, 44f, 8f, 22f, 16f);

        GameObject spSolid = UIKitBuilder.CreateChild("SolidBorder", spFace.transform, typeof(Image), typeof(LayoutElement));
        spSolid.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(spSolid.GetComponent<RectTransform>());
        var spSolidImg = spSolid.GetComponent<Image>();
        spSolidImg.sprite = theme.cardOutlineSprite; spSolidImg.type = Image.Type.Sliced; spSolidImg.color = theme.moss; spSolidImg.raycastTarget = false;
        spSolid.SetActive(false);

        var spContentVlg = spFace.GetComponent<VerticalLayoutGroup>();
        spContentVlg.padding = new RectOffset(44, 44, 36, 36);
        spContentVlg.spacing = 22f;
        spContentVlg.childControlWidth = true; spContentVlg.childControlHeight = true;
        spContentVlg.childForceExpandWidth = true; spContentVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup spHdr = UIKitBuilder.CreateHRow("Header", spFace.transform, 16f, TextAnchor.MiddleLeft);
        TMP_Text spTitle = UIKitBuilder.CreateLabel("Title", spHdr.transform, theme.fontBold, theme.labelSize, theme.mossDark, TextAlignmentOptions.Left, "Takeaway Conclusion", false, scale, theme);
        spTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        HorizontalLayoutGroup hideRow = UIKitBuilder.CreateHRow("HideIndicator", spHdr.transform, 12f, TextAnchor.MiddleRight);
        UIKitBuilder.CreateIconGlyph("EyeOff", hideRow.transform, theme.iconEyeOff, theme.mossDark, 44f);
        TMP_Text hideLbl = UIKitBuilder.CreateLabel("HideLabel", hideRow.transform, theme.fontBold, theme.captionSize, theme.mossDark, TextAlignmentOptions.Right, "Hide", false, scale, theme);
        hideRow.gameObject.SetActive(false);

        // Hidden spoiler overlay
        GameObject hiddenRoot = UIKitBuilder.CreateChild("SpoilerHidden", spFace.transform, typeof(RectTransform), typeof(LayoutElement));
        hiddenRoot.GetComponent<LayoutElement>().minHeight = 148f;
        TMP_Text blurPreview = UIKitBuilder.CreateLabel("BlurPreview", hiddenRoot.transform, theme.fontRegular, theme.captionSize, new Color(0.23f, 0.16f, 0.12f, 0.20f), TextAlignmentOptions.Center, "Comparing AA against AN highlights how water triggers germination while light drives chlorophyll greening.", true, scale, theme);
        UIKitBuilder.StretchFull(blurPreview.rectTransform, 16f, 8f, 16f, 8f);

        GameObject ctaPill = UIKitBuilder.CreateChild("RevealCtaPill", hiddenRoot.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var cpRect = ctaPill.GetComponent<RectTransform>();
        cpRect.anchorMin = cpRect.anchorMax = new Vector2(0.5f, 0.5f);
        var cpBg = ctaPill.GetComponent<Image>();
        cpBg.sprite = theme.cardSprite; cpBg.type = Image.Type.Sliced; cpBg.color = theme.moss; cpBg.raycastTarget = false;
        var cpHlg = ctaPill.GetComponent<HorizontalLayoutGroup>();
        cpHlg.padding = new RectOffset(40, 40, 22, 22);
        cpHlg.spacing = 16f;
        cpHlg.childAlignment = TextAnchor.MiddleCenter;
        cpHlg.childControlWidth = true; cpHlg.childControlHeight = true;
        cpHlg.childForceExpandWidth = false; cpHlg.childForceExpandHeight = false;
        var cpFit = ctaPill.AddComponent<ContentSizeFitter>();
        cpFit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        cpFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        UIKitBuilder.CreateIconGlyph("Eye", ctaPill.transform, theme.iconEye, Color.white, 48f);
        TMP_Text ctaLbl = UIKitBuilder.CreateLabel("Label", ctaPill.transform, theme.fontBold, theme.captionSize, Color.white, TextAlignmentOptions.Center, "Tap to reveal takeaway", false, scale, theme);
        ctaLbl.gameObject.AddComponent<LayoutElement>();

        // Revealed takeaway body
        VerticalLayoutGroup revealedWrap = UIKitBuilder.CreateVCol("SpoilerRevealed", spFace.transform, 0f);
        TMP_Text revBody = UIKitBuilder.CreateLabel("Body", revealedWrap.transform, theme.fontRegular, theme.bodySize, theme.espresso, TextAlignmentOptions.TopLeft, "Takeaway body...", true, scale, theme);
        revealedWrap.gameObject.SetActive(false);

        // Pass null faceRect so VLG-driven dynamic height never fights press translation.
        var spVis = spoilerBtnObj.GetComponent<UIButtonVisual>();
        spVis.Wire(spoilerBtnObj.GetComponent<Button>(), null, null, null, null, null, null, spoilerBtnObj.GetComponent<CanvasGroup>());
        spVis.WireSticker(null, spLipImg, UIButtonVisual.PressStyle.BorderlessTap, null);

        visual.SetActive(false);
        view.WireCore(coord, visual, bodyScroll, backBtn, titleLbl);
        view.WireCardsAndChart(cardA, cardB, chartCard.GetComponent<RectTransform>(), chartGroup, metricsTitle, swA, legCodeA, swB, legCodeB, metricRefs);
        view.WireTakeaway(revealWrap.GetComponent<RectTransform>(), revealWrap.GetComponent<CanvasGroup>(),
            spVis, spDashed, spSolid, spTitle, hideRow.gameObject, hideLbl,
            hiddenRoot, blurPreview, ctaLbl, revealedWrap.gameObject, revBody);
        return host;
    }

    private static ComparisonScreenView.ConditionCardRefs BuildConditionSummaryCard(
        string name, Transform parent, string defaultCode, Color accent, Color tint, UITheme theme, UIScaleConfig scale)
    {
        GameObject card = UIKitBuilder.CreateStickerCard(name, parent, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform face, out _, 12f);
        card.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var grp = card.AddComponent<CanvasGroup>();

        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(36, 36, 32, 32);
        vlg.spacing = 22f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

        // Centered 148x148 filled leaf hero
        HorizontalLayoutGroup heroRow = UIKitBuilder.CreateHRow("LeafHeroWrap", face, 0f, TextAnchor.MiddleCenter);
        Image hero = UIKitBuilder.CreateIconGlyph("LeafHero", heroRow.transform, theme.iconLeafHeroFilled, theme.moss, 148f);

        // Centered bold code pill
        HorizontalLayoutGroup pillWrap = UIKitBuilder.CreateHRow("CodePillWrap", face, 0f, TextAnchor.MiddleCenter);
        GameObject pill = UIKitBuilder.CreateChild("CodePill", pillWrap.transform, typeof(Image), typeof(HorizontalLayoutGroup));
        var pBg = pill.GetComponent<Image>();
        pBg.sprite = theme.cardSprite; pBg.type = Image.Type.Sliced; pBg.color = tint; pBg.raycastTarget = false;
        GameObject pBord = UIKitBuilder.CreateChild("Border", pill.transform, typeof(Image), typeof(LayoutElement));
        pBord.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(pBord.GetComponent<RectTransform>());
        var pbImg = pBord.GetComponent<Image>();
        pbImg.sprite = theme.cardOutlineSprite; pbImg.type = Image.Type.Sliced; pbImg.color = accent; pbImg.raycastTarget = false;
        var pHlg = pill.GetComponent<HorizontalLayoutGroup>();
        pHlg.padding = new RectOffset(44, 44, 12, 12);
        pHlg.childAlignment = TextAnchor.MiddleCenter;
        pHlg.childControlWidth = true; pHlg.childControlHeight = true;
        pHlg.childForceExpandWidth = false; pHlg.childForceExpandHeight = false;
        TMP_Text codeLbl = UIKitBuilder.CreateLabel("Code", pill.transform, theme.fontDisplay, theme.labelSize, accent, TextAlignmentOptions.Center, defaultCode, false, scale, theme);

        // Water & Light summary rows
        VerticalLayoutGroup rows = UIKitBuilder.CreateVCol("ConditionRows", face, 14f);
        HorizontalLayoutGroup wRow = UIKitBuilder.CreateHRow("WaterRow", rows.transform, 18f, TextAnchor.MiddleLeft);
        Image wIcon = UIKitBuilder.CreateIconGlyph("Icon", wRow.transform, theme.iconWaterDrop, theme.slateBlue, 48f);
        TMP_Text wTxt = UIKitBuilder.CreateLabel("Text", wRow.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Adequate", false, scale, theme);
        wTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        HorizontalLayoutGroup lRow = UIKitBuilder.CreateHRow("LightRow", rows.transform, 18f, TextAnchor.MiddleLeft);
        Image lIcon = UIKitBuilder.CreateIconGlyph("Icon", lRow.transform, theme.iconSun, theme.honeyGold, 48f);
        TMP_Text lTxt = UIKitBuilder.CreateLabel("Text", lRow.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Left, "Adequate", false, scale, theme);
        lTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        return new ComparisonScreenView.ConditionCardRefs
        {
            cardRect = card.GetComponent<RectTransform>(),
            cardGroup = grp,
            leafHero = hero,
            pillBg = pBg,
            pillBorder = pbImg,
            codeLabel = codeLbl,
            waterIcon = wIcon,
            waterText = wTxt,
            lightIcon = lIcon,
            lightText = lTxt
        };
    }

    private static void BuildLegendItem(
        Transform parent, string name, string code, Color color, UITheme theme, UIScaleConfig scale,
        out Image swatch, out TMP_Text codeLabel)
    {
        HorizontalLayoutGroup item = UIKitBuilder.CreateHRow(name, parent, 12f, TextAnchor.MiddleLeft);
        GameObject swObj = UIKitBuilder.CreateChild("Swatch", item.transform, typeof(Image), typeof(LayoutElement));
        var le = swObj.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = 44f;
        le.minHeight = le.preferredHeight = 44f;
        swatch = swObj.GetComponent<Image>();
        swatch.sprite = theme.cardSprite;
        swatch.type = Image.Type.Sliced;
        swatch.pixelsPerUnitMultiplier = 2.6f;
        swatch.color = color;
        swatch.raycastTarget = false;

        codeLabel = UIKitBuilder.CreateLabel("Code", item.transform, theme.fontBold, theme.captionSize, color, TextAlignmentOptions.Left, code, false, scale, theme);
    }

    private static void BuildSingleBar(
        Transform parent, string name, Color color, UITheme theme, UIScaleConfig scale,
        out RectTransform barRect, out Image barImg, out TMP_Text valLabel, out CanvasGroup valGroup)
    {
        VerticalLayoutGroup col = UIKitBuilder.CreateVCol(name, parent, 12f, TextAnchor.LowerCenter, controlW: false, controlH: false, expandW: false, expandH: false);
        col.GetComponent<RectTransform>().sizeDelta = new Vector2(80f, 380f);

        TMP_Text val = UIKitBuilder.CreateLabel("Val", col.transform, theme.fontBold, theme.microSize, color, TextAlignmentOptions.Center, "0", false, scale, theme);
        val.rectTransform.sizeDelta = new Vector2(84f, 44f);
        valGroup = val.gameObject.AddComponent<CanvasGroup>();
        valLabel = val;

        GameObject barObj = UIKitBuilder.CreateChild("Bar", col.transform, typeof(Image));
        barRect = barObj.GetComponent<RectTransform>();
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.sizeDelta = new Vector2(58f, 180f);
        barImg = barObj.GetComponent<Image>();
        barImg.sprite = theme.cardSprite;
        barImg.type = Image.Type.Sliced;
        barImg.pixelsPerUnitMultiplier = 1.6f;
        barImg.color = color;
        barImg.raycastTarget = false;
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
        GameObject partsPrefab, GameObject condPrefab, GameObject galleryPrefab,
        GameObject tabPrefab, GameObject comparePrefab, GameObject helpPrefab, GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio,
        OutsideTapDismissController dismiss, PlantARViewportController viewport)
    {
        // Exact 10-layer SafeArea sibling z-order:
        // BottomTabBar sits above Gallery (visible) and below Comparison/Help (hidden on those sheets).
        GameObject scan = (GameObject)PrefabUtility.InstantiatePrefab(scanPrefab, safe);
        GameObject hotspot = (GameObject)PrefabUtility.InstantiatePrefab(hotspotPrefab, safe);
        GameObject active = (GameObject)PrefabUtility.InstantiatePrefab(activePrefab, safe);
        GameObject parts = (GameObject)PrefabUtility.InstantiatePrefab(partsPrefab, safe);
        GameObject cond = (GameObject)PrefabUtility.InstantiatePrefab(condPrefab, safe);
        GameObject gallery = (GameObject)PrefabUtility.InstantiatePrefab(galleryPrefab, safe);
        GameObject tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, safe);
        GameObject compare = (GameObject)PrefabUtility.InstantiatePrefab(comparePrefab, safe);
        GameObject help = (GameObject)PrefabUtility.InstantiatePrefab(helpPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        var partsFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/PartsFab") as RectTransform;
        var condFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/ConditionsFab") as RectTransform;

        BindField(scan.GetComponent<ScanOverlayView>(), "coordinator", coord);
        BindField(tab.GetComponent<BottomTabBarView>(), "coordinator", coord);
        BindField(help.GetComponent<HelpScreenView>(), "coordinator", coord);
        BindField(toast.GetComponent<ToastOverlayView>(), "coordinator", coord);

        hotspot.GetComponent<HotspotLayerView>().BindRuntimeServices(coord, viewport, dismiss);
        active.GetComponent<ActiveARHudView>().BindRuntimeCoordinator(coord);
        active.GetComponent<ZoomSliderDrawerView>().BindRuntimeServices(coord, dismiss);
        parts.GetComponent<PartsSheetView>().BindRuntimeServices(coord, dismiss, partsFabRect);
        cond.GetComponent<ConditionsSheetView>().BindRuntimeServices(coord, dismiss, condFabRect);
        gallery.GetComponent<GalleryScreenView>().BindRuntimeCoordinator(coord);
        compare.GetComponent<ComparisonScreenView>().BindRuntimeCoordinator(coord);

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

    private static void VerifyPhase4Instance(UITheme theme)
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);

        try
        {
            var canvas = instance.GetComponent<Canvas>();
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var progress = instance.GetComponent<PlayerProgressStore>();
            var gallery = instance.GetComponentInChildren<GalleryScreenView>(true);
            var compare = instance.GetComponentInChildren<ComparisonScreenView>(true);
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

            Invoke(progress, "Awake");
            Invoke(coord, "Awake");
            Invoke(gallery, "Awake");
            Invoke(compare, "Awake");
            Invoke(toast, "Awake");

            Invoke(coord, "OnEnable");
            Invoke(gallery, "OnEnable");
            Invoke(compare, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(toast, "OnEnable");

            var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject
                ?? throw new InvalidOperationException("BottomTabBar missing TabBarRoot.");

            // ---- Check 1: Empty Gallery (0/6) + SoftLocked Edit... ----
            results.Clear();
            coord.OpenSheet(HudSheet.Gallery);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase4] BottomTabBar must remain visible on Gallery.");
            var editVis = gallery.EditButton.GetComponent<UIButtonVisual>();
            if (editVis.CurrentState != UIButtonVisual.InteractionState.SoftLocked)
                throw new InvalidOperationException("[Phase4] Edit... button must be SoftLocked when 0 conditions exist.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, gallery.BackButton, gallery.EmptyBackButton, gallery.EditButton);
            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_gallery_empty.png", theme.parchment);

            // ---- Check 2: Filled Gallery (4/6 saved, 2 selected for Compare) ----
            var mockResults = BuildMockResults();
            results.RestoreResults(mockResults);
            gallery.GetSlot(0).longPress.enabled = true;
            // Toggle slots 0 (AA) and 1 (AN) via short click handler simulation
            var shortClickMethod = typeof(GalleryScreenView).GetMethod("OnSlotShortClicked", BindingFlags.Instance | BindingFlags.NonPublic);
            shortClickMethod?.Invoke(gallery, new object[] { 0 });
            shortClickMethod?.Invoke(gallery, new object[] { 1 });

            var compareVis = gallery.CompareButton.GetComponent<UIButtonVisual>();
            if (compareVis.CurrentState != UIButtonVisual.InteractionState.Enabled)
                throw new InvalidOperationException("[Phase4] Compare button must be Enabled once 2 cards are selected.");

            var contentRect = gallery.transform.Find("VisualRoot/GalleryScroll/Viewport/Content") as RectTransform;
            UIValidationHarness.AssertChildrenInsideContainer(contentRect, gallery.GetSlot(0).slotRect, gallery.GetSlot(1).slotRect);
            UIValidationHarness.AssertButtonsRaycastable(canvas, gallery.BackButton, gallery.EditButton, gallery.CompareButton);
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_gallery_selected2.png", theme.parchment);

            // Verify 550ms long-press fires ConfirmRequested for single delete
            ConfirmDialogRequest capturedSingle = null;
            Action<ConfirmDialogRequest> singleHandler = req => capturedSingle = req;
            coord.ConfirmRequested += singleHandler;
            try
            {
                gallery.TriggerLongPressForTest(0);
                if (capturedSingle == null || !capturedSingle.IsDestructive || capturedSingle.Title != coord.Text.dialogs.deleteSingleTitle)
                    throw new InvalidOperationException("[Phase4] Long-press must raise destructive single-delete ConfirmDialogRequest.");
            }
            finally
            {
                coord.ConfirmRequested -= singleHandler;
            }

            // ---- Check 3: Gallery Multi-Select Delete Mode ----
            gallery.EditButton.onClick.Invoke();
            shortClickMethod?.Invoke(gallery, new object[] { 0 });
            shortClickMethod?.Invoke(gallery, new object[] { 2 });
            UIValidationHarness.AssertButtonsRaycastable(canvas, gallery.CancelDeleteButton, gallery.SelectAllButton, gallery.DeleteConfirmButton);
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_gallery_delete_mode.png", theme.parchment);

            ConfirmDialogRequest capturedMulti = null;
            Action<ConfirmDialogRequest> multiHandler = req => capturedMulti = req;
            coord.ConfirmRequested += multiHandler;
            try
            {
                gallery.DeleteConfirmButton.onClick.Invoke();
                if (capturedMulti == null || !capturedMulti.IsDestructive || !capturedMulti.Title.Contains("2"))
                    throw new InvalidOperationException("[Phase4] Multi-delete must raise destructive ConfirmDialogRequest referencing 2 items.");
            }
            finally
            {
                coord.ConfirmRequested -= multiHandler;
            }

            gallery.CancelDeleteButton.onClick.Invoke();

            // ---- Check 4: Comparison Screen — Hidden Spoiler (BottomTabBar MUST hide!) ----
            coord.OpenComparison(mockResults[0].Id, mockResults[1].Id);
            if (tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase4] BottomTabBar must be hidden on Comparison.");
            if (compare.IsTakeawayRevealed)
                throw new InvalidOperationException("[Phase4] Comparison takeaway spoiler must start hidden.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, compare.BackButton, compare.TakeawayButton);
            string p4 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_comparison_hidden.png", theme.parchment);

            // ---- Check 5: Comparison Screen — Revealed Takeaway (full Water + Light names!) ----
            compare.TakeawayButton.onClick.Invoke();
            if (!compare.IsTakeawayRevealed ||
                !compare.RevealedBodyText.Contains("Adequate Water + Adequate Light") ||
                !compare.RevealedBodyText.Contains("Adequate Water + No Light"))
            {
                throw new InvalidOperationException($"[Phase4] Revealed takeaway must interpolate full Water + Light names. Got: '{compare.RevealedBodyText}'");
            }
            string p5 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase4_comparison_revealed.png", theme.parchment);

            Debug.Log($"[Phase4 Gate] PASS — 5 Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}\n  - {p4}\n  - {p5}");
            EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p1));
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    private static List<ExperimentResult> BuildMockResults()
    {
        return new List<ExperimentResult>
        {
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, new Color32(74, 124, 56, 255), "Healthy sprout."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, new Color32(244, 232, 171, 255), "Etiolated shoot."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.5f, 2, "Radicle Emergence", 18.0f, 0f, null, null, "Stunted root."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0.0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed.")
        };
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }
}
```

---

## Step 4.6 — Run Phase 4 Verification Gate & Visual Inspection

1. Wait for Unity to finish compiling (**0** errors in Console).
2. Click **`PlantGrowth → UI → Phase 4 - Build and Verify Gate`**.
3. Confirm Console prints **`[Phase4 Gate] PASS`**, and visually inspect all **5** PNGs in `Tools/VerificationCaptures/` side-by-side with `plant_growth_design_system_preview.html`:
   - **`phase4_gallery_empty.png`:** Parchment `#FAF6F0` canvas, `GalleryTopBar` (`BackBtn`, Chestnut `"Gallery"`, muted `SoftLocked` `"Edit..."`), dashed `GalleryEmptyStateCard` with Chestnut `"Back to AR Lab"` button, and visible `BottomTabBar`.
   - **`phase4_gallery_selected2.png`:** Hint row (`"4/6 collected · Pick 2 to compare"`) + active Chestnut `"Compare"` button, `2×3` grid with `AA` & `AN` highlighted in Sand Wash `#F3E2CE` + Chestnut border/check circles, `EA` & `NA` unselected Ivory cards, and `2` dashed `"Locked Slot"` placeholders.
   - **`phase4_gallery_delete_mode.png`:** Red `"Delete Conditions"` top bar with `"Cancel"`, `"All"`, and active brick-red `"Delete (2)"`, selected tiles tinted brick tint `#FDE4E1` with brick-red borders and check circles, `"2 selected to delete"` hint, and `"Compare"` button hidden.
   - **`phase4_comparison_hidden.png`:** `BottomTabBar` hidden, Sienna `AA` vs Slate-Blue `AN` summary cards topped with centered `148×148` filled leaf heroes (Moss vs Pale Yellow), `MetricsComparisonCard` with color-matched legend, behind-bar dashed gridlines + solid baseline, 4 bar pairs + numeric labels, and dashed Moss Wash spoiler card with `"Tap to reveal takeaway"`.
   - **`phase4_comparison_revealed.png`:** Solid Moss border, `"Hide"` indicator with `eyeOff` icon, and revealed scientific takeaway containing both `"Adequate Water + Adequate Light"` and `"Adequate Water + No Light"`.

---

## Step 4.7 — Live Play Mode Smoke Test

Press **Play** in Unity Editor (with [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) open) and test end-to-end:

1. **Empty Gallery State:** Confirm `GalleryBtn` on Active AR shows `"Save 1 condition first"` while `0/6` are saved.
2. **Snap → Gallery Transition:** Complete and save `2` different conditions (e.g., `Adequate + Adequate` and `Adequate + No Light`). Tap `GalleryBtn` and verify the `2×3` grid slides in with staggered card entrances and `BottomTabBar` visible.
3. **2-Card Compare Selection:** Tap **1** saved card — confirm `CompareBtn` remains `SoftLocked` and tapping it shows a toast. Tap a **2nd** saved card — confirm `CompareBtn` becomes active Chestnut; tapping a **3rd** card replaces the oldest pick cleanly.
4. **Comparison Choreography & Spoiler Toggle:** Tap **Compare** — verify `BottomTabBar` hides, cards stagger in (`0.18s`/`0.38s`), chart card enters (`0.60s`), bars rise (`0.86s+`), values fade in (`1.18s+`), and spoiler card enters (`1.48s`). Tap anywhere on the spoiler card to toggle hidden ↔ revealed (interpolating full `Water + Light` names).
5. **Back Navigation:** Tap `BackBtn` on Comparison — confirm it returns to `Gallery` with `BottomTabBar` restored. Tap `BackBtn` on Gallery — confirm it returns to `ActiveARHud`.
6. **550ms Long-Press Single Delete:** Press and hold a saved card for `~0.6s` — confirm it deletes cleanly (or opens `ConfirmDialog` once Phase 6 is installed) without triggering a Compare selection toggle on release.
7. **`Edit...` Multi-Delete Mode:** Tap `Edit...`, test `All` / `None`, select multiple cards, tap `Delete (N)`, and confirm deletion updates both the `2×3` grid and the AR `GalleryBtn` badge count (falling back to `EmptyStateCard` when `0` remain).

Once Step 4.6 and Step 4.7 pass cleanly, you are ready for **Phase 5 (Quiz Flow `Views 8–12` & Overall Progress `View 13`)**!
