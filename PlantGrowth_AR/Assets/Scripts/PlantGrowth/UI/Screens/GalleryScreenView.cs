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
        [SerializeField] private GameObject deleteBottomBar;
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

        public void WireDeleteBottomBar(GameObject bottomBar) => deleteBottomBar = bottomBar;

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
            coordinator?.SetGalleryDeleteMode(false);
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
                coordinator?.SetGalleryDeleteMode(false);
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

            // 2. Top Bar & Bottom Bar (Normal vs Delete Mode)
            if (normalTopBar != null) normalTopBar.SetActive(!showDeleteMode);
            if (deleteTopBar != null) deleteTopBar.SetActive(showDeleteMode);
            if (deleteBottomBar != null) deleteBottomBar.SetActive(showDeleteMode);
            coordinator?.SetGalleryDeleteMode(showDeleteMode);

            if (titleLabel != null) titleLabel.text = g.title;
            if (deleteTitleLabel != null) deleteTitleLabel.text = g.deleteTitle;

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
                selectAllButton.gameObject.SetActive(showDeleteMode);
                selectAllButton.SetLabel("Select all");
                Color edgeCol = allSelectedForDelete ? (Color)theme.moss : (Color)theme.taupe;
                selectAllButton.ConfigureColors(theme.ivory, theme.moss, theme.moss, Color.white, edgeCol, edgeCol);
                selectAllButton.SetSelected(allSelectedForDelete);
                selectAllButton.SetState(UIButtonVisual.InteractionState.Enabled);
            }

            if (deleteConfirmButton != null && theme != null)
            {
                int delCount = selectedDeleteIds.Count;
                string noun = delCount == 1 ? "OBSERVATION" : "OBSERVATIONS";
                deleteConfirmButton.SetLabel($"DELETE {delCount} {noun}");
                deleteConfirmButton.ConfigureColors(theme.brickRed, Color.white, theme.brickRed, Color.white, theme.brickRed, theme.brickDark);
                deleteConfirmButton.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                deleteConfirmButton.SetState(delCount > 0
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
                Color lipCol = borderCol;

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
                coordinator.ShowToast("Select at least 1 observation to delete");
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
                coordinator.ShowToast("Pick 2 observations to compare");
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

// Stream APPLE DOT COM by Pinocchio-P