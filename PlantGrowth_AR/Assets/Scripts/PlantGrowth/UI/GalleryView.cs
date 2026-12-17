using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen 6-slot (2x3) Conditions Gallery with Pick-2 Compare mode, 550ms long-press single delete,
    /// and multi-select Edit/Delete mode.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GalleryView : MonoBehaviour
    {
        public const int SlotCount = 6;

        [Serializable]
        public sealed class GallerySlotRefs
        {
            public GameObject root;
            public RectTransform rect;
            public CanvasGroup canvasGroup;
            public UIButtonVisual buttonVisual;
            public UILongPressTrigger longPressTrigger;
            public Image background;
            public Image border;
            public GameObject populatedGroup;
            public Image leafHeroIcon;
            public TMP_Text shortCodeLabel;
            public Image waterIcon;
            public Image lightIcon;
            public TMP_Text healthLabel;
            public GameObject selectionBadge;
            public GameObject lockedGroup;
            public TMP_Text lockedLabel;
        }

        [Header("Core & Top Bar")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private UIButtonVisual backButton;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private UIButtonVisual editButton;

        [Header("Compare Hint Row & Delete Bar")]
        [SerializeField] private GameObject compareBarRoot;
        [SerializeField] private TMP_Text progressHintLabel;
        [SerializeField] private UIButtonVisual compareButton;
        [SerializeField] private GameObject deleteBarRoot;
        [SerializeField] private TMP_Text deleteSelectedLabel;
        [SerializeField] private UIButtonVisual cancelDeleteButton;
        [SerializeField] private UIButtonVisual selectAllNoneButton;
        [SerializeField] private UIButtonVisual confirmDeleteButton;

        [Header("Grid & Empty State")]
        [SerializeField] private GameObject gridContainer;
        [SerializeField] private GallerySlotRefs[] slots = new GallerySlotRefs[SlotCount];
        [SerializeField] private GameObject emptyStateRoot;
        [SerializeField] private TMP_Text emptyTitleLabel;
        [SerializeField] private TMP_Text emptyBodyLabel;
        [SerializeField] private UIButtonVisual backToArButton;

        private readonly List<Guid> comparePicked = new(2);
        private readonly HashSet<Guid> deletePicked = new();
        private readonly Guid[] slotResultIds = new Guid[SlotCount];
        private bool deleteMode;
        private bool wasOpen;
        private HudSheet lastSheet = HudSheet.None;

        public ExperimentResult SelectedResultA { get; private set; }
        public ExperimentResult SelectedResultB { get; private set; }

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject screenRoot,
            UIButtonVisual backBtn,
            TMP_Text headerTitle,
            UIButtonVisual editBtn,
            GameObject cmpBar,
            TMP_Text hintLabel,
            UIButtonVisual cmpBtn,
            GameObject delBar,
            TMP_Text delSelectedText,
            UIButtonVisual cancelDelBtn,
            UIButtonVisual allNoneBtn,
            UIButtonVisual confirmDelBtn,
            GameObject gridRoot,
            GallerySlotRefs[] slotRefs,
            GameObject emptyRoot,
            TMP_Text emptyTitle,
            TMP_Text emptyBody,
            UIButtonVisual backArBtn)
        {
            coordinator = hudCoordinator;
            root = screenRoot;
            backButton = backBtn;
            titleLabel = headerTitle;
            editButton = editBtn;
            compareBarRoot = cmpBar;
            progressHintLabel = hintLabel;
            compareButton = cmpBtn;
            deleteBarRoot = delBar;
            deleteSelectedLabel = delSelectedText;
            cancelDeleteButton = cancelDelBtn;
            selectAllNoneButton = allNoneBtn;
            confirmDeleteButton = confirmDelBtn;
            gridContainer = gridRoot;
            slots = slotRefs ?? new GallerySlotRefs[SlotCount];
            emptyStateRoot = emptyRoot;
            emptyTitleLabel = emptyTitle;
            emptyBodyLabel = emptyBody;
            backToArButton = backArBtn;
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            backButton?.Button?.onClick.AddListener(OnBackClicked);
            editButton?.Button?.onClick.AddListener(EnterDeleteMode);
            compareButton?.Button?.onClick.AddListener(OnCompareClicked);
            cancelDeleteButton?.Button?.onClick.AddListener(ExitDeleteMode);
            selectAllNoneButton?.Button?.onClick.AddListener(ToggleSelectAllOrNone);
            confirmDeleteButton?.Button?.onClick.AddListener(OnConfirmDeleteSelectedClicked);
            backToArButton?.Button?.onClick.AddListener(OnBackClicked);

            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                GallerySlotRefs slot = slots[i];
                if (slot?.longPressTrigger != null)
                {
                    slot.longPressTrigger.ShortClicked += () => OnSlotShortClicked(index);
                    slot.longPressTrigger.LongPressed += () => OnSlotLongPressed(index);
                }
                else if (slot?.buttonVisual != null && slot.buttonVisual.Button != null)
                {
                    slot.buttonVisual.Button.onClick.AddListener(() => OnSlotShortClicked(index));
                }
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backButton?.Button?.onClick.RemoveListener(OnBackClicked);
            editButton?.Button?.onClick.RemoveListener(EnterDeleteMode);
            compareButton?.Button?.onClick.RemoveListener(OnCompareClicked);
            cancelDeleteButton?.Button?.onClick.RemoveListener(ExitDeleteMode);
            selectAllNoneButton?.Button?.onClick.RemoveListener(ToggleSelectAllOrNone);
            confirmDeleteButton?.Button?.onClick.RemoveListener(OnConfirmDeleteSelectedClicked);
            backToArButton?.Button?.onClick.RemoveListener(OnBackClicked);

            for (int i = 0; i < slots.Length; i++)
            {
                slots[i]?.buttonVisual?.Button?.onClick.RemoveAllListeners();
            }
        }

        private void OnBackClicked()
        {
            deleteMode = false;
            coordinator?.CloseSheet();
        }

        private void EnterDeleteMode()
        {
            if (coordinator?.ResultsManager == null || coordinator.ResultsManager.Results.Count == 0)
                return;

            deleteMode = true;
            deletePicked.Clear();
            RefreshGallery(playStagger: false);
        }

        private void ExitDeleteMode()
        {
            deleteMode = false;
            deletePicked.Clear();
            RefreshGallery(playStagger: false);
        }

        private void ToggleSelectAllOrNone()
        {
            if (coordinator?.ResultsManager == null)
                return;

            IReadOnlyList<ExperimentResult> results = coordinator.ResultsManager.Results;
            bool allSelected = results.Count > 0 && deletePicked.Count >= results.Count;
            deletePicked.Clear();
            if (!allSelected)
            {
                for (int i = 0; i < results.Count; i++)
                    deletePicked.Add(results[i].Id);
            }
            RefreshGallery(playStagger: false);
        }

        private void OnConfirmDeleteSelectedClicked()
        {
            if (coordinator == null || deletePicked.Count == 0)
                return;

            int count = deletePicked.Count;
            string plural = count == 1 ? string.Empty : "s";
            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            var idsCopy = new List<Guid>(deletePicked);

            coordinator.RequestConfirmation(new ConfirmDialogRequest
            {
                Title = UITextCatalog.SafeFormat(d.deleteMultiTitleFormat, count, plural),
                Body = UITextCatalog.SafeFormat(d.deleteMultiBodyFormat, count, plural),
                ConfirmLabel = d.deleteSingleConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    coordinator.DeleteSavedResults(idsCopy);
                    deletePicked.Clear();
                    PruneCompareSelections();
                    if ((coordinator.ResultsManager?.Results.Count ?? 0) == 0)
                        deleteMode = false;
                    RefreshGallery(playStagger: false);
                }
            });
        }

        private void OnSlotShortClicked(int index)
        {
            if (index < 0 || index >= SlotCount || slotResultIds[index] == Guid.Empty)
                return;

            Guid id = slotResultIds[index];
            if (deleteMode)
            {
                if (!deletePicked.Add(id))
                    deletePicked.Remove(id);
                RefreshGallery(playStagger: false);
                return;
            }

            int existing = comparePicked.IndexOf(id);
            if (existing >= 0)
            {
                comparePicked.RemoveAt(existing);
            }
            else
            {
                if (comparePicked.Count >= 2)
                    comparePicked.RemoveAt(0);
                comparePicked.Add(id);
            }
            RefreshGallery(playStagger: false);
        }

        private void OnSlotLongPressed(int index)
        {
            if (deleteMode || coordinator == null || index < 0 || index >= SlotCount || slotResultIds[index] == Guid.Empty)
                return;

            Guid targetId = slotResultIds[index];
            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            coordinator.RequestConfirmation(new ConfirmDialogRequest
            {
                Title = d.deleteSingleTitle,
                Body = d.deleteSingleBody,
                ConfirmLabel = d.deleteSingleConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    coordinator.DeleteSavedResult(targetId);
                    comparePicked.Remove(targetId);
                    RefreshGallery(playStagger: false);
                }
            });
        }

        private void OnCompareClicked()
        {
            if (coordinator?.ResultsManager == null || comparePicked.Count < 2)
                return;

            SelectedResultA = FindResult(comparePicked[0]);
            SelectedResultB = FindResult(comparePicked[1]);
            if (SelectedResultA == null || SelectedResultB == null)
                return;

            coordinator.OpenSheet(HudSheet.Compare);
        }

        private ExperimentResult FindResult(Guid id)
        {
            IReadOnlyList<ExperimentResult> results = coordinator?.ResultsManager?.Results;
            if (results == null)
                return null;

            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].Id == id)
                    return results[i];
            }
            return null;
        }

        private void PruneCompareSelections()
        {
            for (int i = comparePicked.Count - 1; i >= 0; i--)
            {
                if (FindResult(comparePicked[i]) == null)
                    comparePicked.RemoveAt(i);
            }
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.ARLab && snapshot.ActiveSheet == HudSheet.Gallery;
            ScreenTransition routeKind = open
                ? (lastSheet == HudSheet.Compare ? ScreenTransition.SlideInLeft : ScreenTransition.SlideInRight)
                : (snapshot.ActiveSheet == HudSheet.Compare ? ScreenTransition.FadeScaleOut : ScreenTransition.SlideOutRight);
            lastSheet = snapshot.ActiveSheet;
            UIScreenRouter.SetVisible(this, root, open, routeKind);

            if (!open)
            {
                wasOpen = false;
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
            {
                deleteMode = false;
                deletePicked.Clear();
                PruneCompareSelections();
                if (comparePicked.Count == 0 && coordinator?.ResultsManager != null)
                {
                    IReadOnlyList<ExperimentResult> list = coordinator.ResultsManager.Results;
                    if (list.Count >= 2)
                    {
                        comparePicked.Add(list[0].Id);
                        comparePicked.Add(list[1].Id);
                    }
                }
            }

            RefreshGallery(playStagger: justOpened);
        }

        private void RefreshGallery(bool playStagger)
        {
            if (coordinator == null)
                return;

            UITextCatalog.GalleryText g = coordinator.Text.gallery;
            UITheme theme = coordinator.Theme;
            IReadOnlyList<ExperimentResult> results = coordinator.ResultsManager != null
                ? coordinator.ResultsManager.Results
                : Array.Empty<ExperimentResult>();
            int count = results.Count;

            if (titleLabel != null)
                titleLabel.text = deleteMode ? g.deleteTitle : g.title;

            if (editButton != null)
            {
                editButton.SetLabel(g.edit);
                editButton.SetInteractable(count > 0 && !deleteMode);
                editButton.gameObject.SetActive(!deleteMode);
            }

            bool hasResults = count > 0;
            if (emptyStateRoot != null)
                emptyStateRoot.SetActive(!hasResults);
            if (gridContainer != null)
                gridContainer.SetActive(hasResults);

            if (emptyTitleLabel != null)
                emptyTitleLabel.text = g.emptyTitle;
            if (emptyBodyLabel != null)
                emptyBodyLabel.text = g.emptyBody;
            backToArButton?.SetLabel(g.backToAr);

            if (compareBarRoot != null)
                compareBarRoot.SetActive(!deleteMode && hasResults);
            if (deleteBarRoot != null)
                deleteBarRoot.SetActive(deleteMode && hasResults);

            if (progressHintLabel != null)
                progressHintLabel.text = UITextCatalog.SafeFormat(g.progressHintFormat, count);

            if (compareButton != null)
            {
                compareButton.SetLabel(g.compare);
                compareButton.SetInteractable(comparePicked.Count == 2);
            }

            if (deleteSelectedLabel != null)
                deleteSelectedLabel.text = UITextCatalog.SafeFormat(g.selectedToDeleteFormat, deletePicked.Count);
            cancelDeleteButton?.SetLabel(g.cancel);
            if (selectAllNoneButton != null)
                selectAllNoneButton.SetLabel(deletePicked.Count >= count && count > 0 ? g.none : g.all);
            if (confirmDeleteButton != null)
            {
                confirmDeleteButton.SetLabel(UITextCatalog.SafeFormat(g.deleteCountFormat, deletePicked.Count));
                confirmDeleteButton.SetInteractable(deletePicked.Count > 0);
            }

            for (int i = 0; i < slots.Length && i < SlotCount; i++)
            {
                GallerySlotRefs slot = slots[i];
                if (slot == null || slot.root == null)
                    continue;

                if (i < count)
                {
                    ExperimentResult r = results[i];
                    slotResultIds[i] = r.Id;
                    bool isPicked = deleteMode ? deletePicked.Contains(r.Id) : comparePicked.Contains(r.Id);

                    if (slot.populatedGroup != null)
                        slot.populatedGroup.SetActive(true);
                    if (slot.lockedGroup != null)
                        slot.lockedGroup.SetActive(false);

                    if (slot.background != null && theme != null)
                        slot.background.color = isPicked
                            ? (deleteMode ? (Color)theme.brickTint : (Color)theme.sandWash)
                            : (Color)theme.ivory;

                    if (slot.border != null && theme != null)
                    {
                        slot.border.sprite = theme.cardOutlineSprite;
                        slot.border.color = isPicked
                            ? (deleteMode ? (Color)theme.brickRed : (Color)theme.chestnut)
                            : (Color)theme.sandstone;
                    }

                    if (slot.selectionBadge != null)
                        slot.selectionBadge.SetActive(isPicked);

                    if (slot.shortCodeLabel != null)
                    {
                        slot.shortCodeLabel.text = r.ShortCode;
                        if (theme != null)
                            slot.shortCodeLabel.color = theme.espresso;
                    }

                    if (slot.healthLabel != null)
                        slot.healthLabel.text = ResolveHealthLabel(r, g);

                    if (slot.leafHeroIcon != null && theme != null)
                    {
                        slot.leafHeroIcon.sprite = theme.iconLeafHeroFilled;
                        slot.leafHeroIcon.color = ResolveBotanicalLeafColor(r, theme);
                    }

                    ApplyConditionIcons(slot, r, theme);

                    if (slot.buttonVisual != null)
                        slot.buttonVisual.SetInteractable(true);
                }
                else
                {
                    slotResultIds[i] = Guid.Empty;
                    if (slot.populatedGroup != null)
                        slot.populatedGroup.SetActive(false);
                    if (slot.lockedGroup != null)
                        slot.lockedGroup.SetActive(true);
                    if (slot.lockedLabel != null)
                        slot.lockedLabel.text = g.lockedSlot;
                    if (slot.background != null && theme != null)
                        slot.background.color = theme.modalSurfaceSubtle;
                    if (slot.border != null && theme != null)
                    {
                        slot.border.sprite = theme.cardDashedSprite;
                        slot.border.color = theme.taupe;
                    }
                    if (slot.selectionBadge != null)
                        slot.selectionBadge.SetActive(false);
                }

                if (playStagger && hasResults)
                    UITransitionHelper.FadeSlideUp(this, slot.rect, slot.canvasGroup, 36f, 0.94f, 0.34f, i * 0.055f);
            }
        }

        private static string ResolveHealthLabel(ExperimentResult r, UITextCatalog.GalleryText g)
        {
            if (r.Water == WaterCondition.NoWater)
                return g.healthDormant;
            if (r.Water == WaterCondition.ExcessWater)
                return g.healthStunted;
            return r.Light == LightCondition.NoLight ? g.healthEtiolated : g.healthHealthy;
        }

        internal static Color ResolveBotanicalLeafColor(ExperimentResult r, UITheme theme)
        {
            if (theme == null)
                return Color.white;
            if (r.Water == WaterCondition.NoWater)
                return theme.sienna;
            if (r.Water == WaterCondition.ExcessWater)
                return theme.leafStunted;
            return r.Light == LightCondition.NoLight ? theme.leafPale : theme.moss;
        }

        private static void ApplyConditionIcons(GallerySlotRefs slot, ExperimentResult r, UITheme theme)
        {
            if (theme == null)
                return;

            if (slot.waterIcon != null)
            {
                slot.waterIcon.sprite = r.Water switch
                {
                    WaterCondition.NoWater => theme.iconWaterOff,
                    WaterCondition.ExcessWater => theme.iconWaterExcess,
                    _ => theme.iconWaterDrop
                };
                slot.waterIcon.color = r.Water switch
                {
                    WaterCondition.NoWater => theme.taupe,
                    WaterCondition.ExcessWater => theme.slateBlueDark,
                    _ => theme.slateBlue
                };
            }

            if (slot.lightIcon != null)
            {
                slot.lightIcon.sprite = r.Light == LightCondition.NoLight ? theme.iconMoon : theme.iconSun;
                slot.lightIcon.color = r.Light == LightCondition.NoLight ? theme.umber : theme.honeyGold;
            }
        }
    }
}
