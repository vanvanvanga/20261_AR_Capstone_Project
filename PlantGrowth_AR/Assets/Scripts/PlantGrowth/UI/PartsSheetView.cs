using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Right-anchored Parts Collection modal aligned to the Parts FAB with a triangular pointer,
    /// expandable/collapsible accordion rows for discovered parts, dashed Undiscovered slots,
    /// and outside-tap dismissal (no top-right Close button).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PartsSheetView : MonoBehaviour
    {
        private static readonly string[] PartIds =
        {
            "SeedCoat",
            "Root",
            "LateralRoots",
            "Hypocotyl",
            "Cotyledons"
        };

        [Serializable]
        public sealed class PartRowRefs
        {
            public string partId;
            public GameObject root;
            public Image background;
            public Image border;
            public Image indicatorIcon;
            public TMP_Text titleLabel;
            public RectTransform chevronRect;
            public Button headerButton;
            public LayoutElement descLayout;
            public CanvasGroup descGroup;
            public TMP_Text descLabel;
            public float collapsedHeight = 0f;
            public float expandedHeight = 132f;
        }

        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private Button backdropButton;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private PartRowRefs[] rows = new PartRowRefs[5];

        private readonly bool[] expanded = { true, false, false, false, false };
        private readonly Coroutine[] rowAnims = new Coroutine[5];
        private bool wasOpen;
        private Coroutine sheetAnimCoroutine;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject modalRoot,
            Button backdrop,
            RectTransform card,
            CanvasGroup group,
            TMP_Text headerTitle,
            PartRowRefs[] partRows)
        {
            coordinator = hudCoordinator;
            root = modalRoot;
            backdropButton = backdrop;
            cardRect = card;
            cardGroup = group;
            titleLabel = headerTitle;
            rows = partRows ?? new PartRowRefs[5];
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

            backdropButton?.onClick.AddListener(Close);
            for (int i = 0; i < rows.Length; i++)
            {
                int index = i;
                rows[i]?.headerButton?.onClick.AddListener(() => OnRowClicked(index));
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backdropButton?.onClick.RemoveListener(Close);
            for (int i = 0; i < rows.Length; i++)
                rows[i]?.headerButton?.onClick.RemoveAllListeners();
        }

        private void Close() => coordinator?.CloseSheet();

        private void OnRowClicked(int index)
        {
            if (index < 0 || index >= rows.Length || coordinator == null)
                return;

            string partId = !string.IsNullOrEmpty(rows[index].partId) ? rows[index].partId : PartIds[index];
            bool discovered = coordinator.Progress != null && coordinator.Progress.IsPartExplored(partId);
            if (!discovered)
                return;

            expanded[index] = !expanded[index];
            coordinator?.Audio?.PlayAccordionToggle();
            ApplyRowAccordion(index, animate: true);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.ARLab &&
                        snapshot.HasPlant &&
                        snapshot.ActiveSheet == HudSheet.Parts;

            if (root != null && open != wasOpen)
            {
                if (sheetAnimCoroutine != null)
                    StopCoroutine(sheetAnimCoroutine);

                if (open)
                {
                    root.SetActive(true);
                    coordinator?.Audio?.PlayModalOpen();
                    sheetAnimCoroutine = UITransitionHelper.PopIn(this, cardRect, cardGroup, 0.90f, 0.20f);
                }
                else
                {
                    sheetAnimCoroutine = UITransitionHelper.PopOut(this, cardRect, cardGroup, 0.90f, 0.16f, deactivate: true);
                }
                wasOpen = open;
            }

            if (!open || coordinator == null)
                return;

            RefreshRows(snapshot);
        }

        private void RefreshRows(PlantARHudSnapshot snapshot)
        {
            UITextCatalog text = coordinator.Text;
            UITheme theme = coordinator.Theme;
            PlayerProgressStore progress = coordinator.Progress;
            int exploredCount = progress != null ? progress.ExploredPartCount : 0;

            if (titleLabel != null)
                titleLabel.text = UITextCatalog.SafeFormat(text.arHud.partsTitleFormat, exploredCount);

            for (int i = 0; i < rows.Length && i < PartIds.Length; i++)
            {
                PartRowRefs row = rows[i];
                if (row == null || row.root == null)
                    continue;

                string partId = !string.IsNullOrEmpty(row.partId) ? row.partId : PartIds[i];
                bool discovered = progress != null && progress.IsPartExplored(partId);

                if (row.border != null && theme != null)
                {
                    row.border.sprite = discovered ? theme.cardOutlineSprite : theme.cardDashedSprite;
                    row.border.color = discovered ? (Color)theme.sandstone : (Color)theme.taupe;
                }
                if (row.background != null && theme != null)
                    row.background.color = discovered ? (Color)theme.ivory : (Color)theme.modalSurfaceSubtle;

                if (row.indicatorIcon != null && theme != null)
                {
                    row.indicatorIcon.sprite = discovered ? theme.iconHotspot : theme.iconLock;
                    row.indicatorIcon.color = discovered ? (Color)theme.moss : (Color)theme.mutedStone;
                }

                if (row.titleLabel != null)
                {
                    row.titleLabel.text = discovered
                        ? text.GetPartName(partId, earlyStage: snapshot.SimulatedDay < 2)
                        : text.arHud.undiscoveredPart;
                    if (theme != null)
                        row.titleLabel.color = discovered ? (Color)theme.espresso : (Color)theme.mutedStone;
                }

                if (row.descLabel != null)
                    row.descLabel.text = discovered ? text.GetPartDescription(partId) : string.Empty;

                if (row.chevronRect != null)
                    row.chevronRect.gameObject.SetActive(discovered);

                if (!discovered)
                    expanded[i] = false;

                ApplyRowAccordion(i, animate: false);
            }
        }

        private float MeasureRowExpandedHeight(PartRowRefs row)
        {
            if (row == null)
                return 0f;

            var body = row.descLayout != null ? row.descLayout.transform as RectTransform : null;
            float width = UITransitionHelper.ParentInnerWidth(body);
            if (width <= 1f && cardRect != null)
            {
                float cardW = cardRect.rect.width > 1f ? cardRect.rect.width : cardRect.sizeDelta.x;
                width = Mathf.Max(200f, cardW - 96f);
            }

            float measured = UITransitionHelper.MeasureStackedHeight(body, width);
            if (measured > 1f)
            {
                row.expandedHeight = measured + 8f;
                return row.expandedHeight;
            }

            if (row.descLabel != null && !string.IsNullOrEmpty(row.descLabel.text))
            {
                row.descLabel.ForceMeshUpdate();
                float h = Mathf.Ceil(row.descLabel.GetPreferredValues(row.descLabel.text, Mathf.Max(200f, width), 0f).y) + 8f;
                if (h > 1f)
                    row.expandedHeight = h;
            }
            return row.expandedHeight;
        }

        private void ApplyRowAccordion(int index, bool animate)
        {
            PartRowRefs row = rows[index];
            if (row == null)
                return;

            bool isOpen = expanded[index];
            float toH = isOpen ? MeasureRowExpandedHeight(row) : row.collapsedHeight;
            if (row.chevronRect != null)
                row.chevronRect.localRotation = Quaternion.Euler(0f, 0f, isOpen ? 180f : 0f);

            if (!animate || !Application.isPlaying || !isActiveAndEnabled)
            {
                if (row.descLayout != null)
                    row.descLayout.preferredHeight = toH;
                if (row.descGroup != null)
                {
                    row.descGroup.alpha = isOpen ? 1f : 0f;
                    row.descGroup.gameObject.SetActive(isOpen);
                }
                return;
            }

            if (rowAnims[index] != null)
                StopCoroutine(rowAnims[index]);

            float fromH = row.descLayout != null ? row.descLayout.preferredHeight : 0f;
            rowAnims[index] = UITransitionHelper.AnimatePreferredHeight(
                this, row.descLayout, row.descGroup, fromH, toH, isOpen, 0.24f);
        }
    }
}
