using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Side-by-side Experiment Comparison Lab modal with chip pickers, color swatches, and masked metric bars.</summary>
    [DisallowMultipleComponent]
    public sealed class ComparisonModalView : MonoBehaviour
    {
        [Serializable]
        public sealed class MetricRowRefs
        {
            public TMP_Text valueA;
            public TMP_Text valueB;
            public TMP_Text deltaLabel;
            public UIMaskedFillBar barA;
            public UIMaskedFillBar barB;

            public bool IsWired => valueA != null && valueB != null && deltaLabel != null && barA != null && barB != null;
        }

        private enum PickerTarget { None, A, B }

        [Header("Core")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private TMP_Text savedCountBadge;
        [SerializeField] private UIButtonVisual closeButton;
        [SerializeField] private UIButtonVisual clearButton;

        [Header("Empty State")]
        [SerializeField] private GameObject emptyStateCard;
        [SerializeField] private TMP_Text emptyTitle;
        [SerializeField] private TMP_Text emptyBody;
        [SerializeField] private UIButtonVisual emptyBackButton;

        [Header("Comparison Content")]
        [SerializeField] private GameObject comparisonContent;
        [SerializeField] private Button selectorAButton;
        [SerializeField] private TMP_Text selectorALabel;
        [SerializeField] private Button selectorBButton;
        [SerializeField] private TMP_Text selectorBLabel;
        [SerializeField] private TMP_Text summaryALabel;
        [SerializeField] private Image swatchA;
        [SerializeField] private TMP_Text colorALabel;
        [SerializeField] private TMP_Text summaryBLabel;
        [SerializeField] private Image swatchB;
        [SerializeField] private TMP_Text colorBLabel;
        [SerializeField] private MetricRowRefs[] metricRows = new MetricRowRefs[4];
        [SerializeField] private TMP_Text conclusionLabel;

        [Header("Picker Overlay")]
        [SerializeField] private GameObject pickerSheetOverlay;
        [SerializeField] private Button pickerBackdropButton;
        [SerializeField] private TMP_Text pickerTitle;
        [SerializeField] private Transform pickerListRoot;
        [SerializeField] private UIButtonVisual pickerRowTemplate;
        [SerializeField] private UIButtonVisual pickerCloseButton;

        [Header("Clear Confirmation")]
        [SerializeField] private GameObject clearConfirmOverlay;
        [SerializeField] private Button clearBackdropButton;
        [SerializeField] private UIButtonVisual cancelClearButton;
        [SerializeField] private UIButtonVisual confirmClearButton;

        private readonly List<GameObject> spawnedPickerRows = new();
        private ExperimentResult selectedA;
        private ExperimentResult selectedB;
        private PickerTarget activePicker = PickerTarget.None;
        private bool wasOpen;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            ScrollRect scroll,
            TMP_Text countBadge,
            UIButtonVisual close,
            UIButtonVisual clear,
            GameObject emptyCard,
            TMP_Text emptyTitleText,
            TMP_Text emptyBodyText,
            UIButtonVisual emptyBack,
            GameObject content,
            Button selectA,
            TMP_Text selectALabel,
            Button selectB,
            TMP_Text selectBLabel,
            TMP_Text sumA,
            Image leafSwatchA,
            TMP_Text leafLabelA,
            TMP_Text sumB,
            Image leafSwatchB,
            TMP_Text leafLabelB,
            MetricRowRefs[] rows,
            TMP_Text conclusion,
            GameObject pickerOverlay,
            Button pickerBackdrop,
            TMP_Text pickerTitleText,
            Transform pickerList,
            UIButtonVisual pickerTemplate,
            UIButtonVisual pickerClose,
            GameObject clearOverlay,
            Button clearBackdrop,
            UIButtonVisual cancelClear,
            UIButtonVisual confirmClear)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            scrollRect = scroll;
            savedCountBadge = countBadge;
            closeButton = close;
            clearButton = clear;
            emptyStateCard = emptyCard;
            emptyTitle = emptyTitleText;
            emptyBody = emptyBodyText;
            emptyBackButton = emptyBack;
            comparisonContent = content;
            selectorAButton = selectA;
            selectorALabel = selectALabel;
            selectorBButton = selectB;
            selectorBLabel = selectBLabel;
            summaryALabel = sumA;
            swatchA = leafSwatchA;
            colorALabel = leafLabelA;
            summaryBLabel = sumB;
            swatchB = leafSwatchB;
            colorBLabel = leafLabelB;
            metricRows = rows;
            conclusionLabel = conclusion;
            pickerSheetOverlay = pickerOverlay;
            pickerBackdropButton = pickerBackdrop;
            pickerTitle = pickerTitleText;
            pickerListRoot = pickerList;
            pickerRowTemplate = pickerTemplate;
            pickerCloseButton = pickerClose;
            clearConfirmOverlay = clearOverlay;
            clearBackdropButton = clearBackdrop;
            cancelClearButton = cancelClear;
            confirmClearButton = confirmClear;
        }

        public bool IsFullyWired(out string missing)
        {
            var checks = new (string name, UnityEngine.Object obj)[]
            {
                (nameof(coordinator), coordinator),
                (nameof(root), root),
                (nameof(scrollRect), scrollRect),
                (nameof(savedCountBadge), savedCountBadge),
                (nameof(closeButton), closeButton),
                (nameof(clearButton), clearButton),
                (nameof(emptyStateCard), emptyStateCard),
                (nameof(emptyTitle), emptyTitle),
                (nameof(emptyBody), emptyBody),
                (nameof(emptyBackButton), emptyBackButton),
                (nameof(comparisonContent), comparisonContent),
                (nameof(selectorAButton), selectorAButton),
                (nameof(selectorALabel), selectorALabel),
                (nameof(selectorBButton), selectorBButton),
                (nameof(selectorBLabel), selectorBLabel),
                (nameof(summaryALabel), summaryALabel),
                (nameof(swatchA), swatchA),
                (nameof(colorALabel), colorALabel),
                (nameof(summaryBLabel), summaryBLabel),
                (nameof(swatchB), swatchB),
                (nameof(colorBLabel), colorBLabel),
                (nameof(conclusionLabel), conclusionLabel),
                (nameof(pickerSheetOverlay), pickerSheetOverlay),
                (nameof(pickerBackdropButton), pickerBackdropButton),
                (nameof(pickerTitle), pickerTitle),
                (nameof(pickerListRoot), pickerListRoot),
                (nameof(pickerRowTemplate), pickerRowTemplate),
                (nameof(pickerCloseButton), pickerCloseButton),
                (nameof(clearConfirmOverlay), clearConfirmOverlay),
                (nameof(clearBackdropButton), clearBackdropButton),
                (nameof(cancelClearButton), cancelClearButton),
                (nameof(confirmClearButton), confirmClearButton)
            };

            foreach (var (name, obj) in checks)
            {
                if (obj == null)
                {
                    missing = name;
                    return false;
                }
            }

            if (metricRows == null || metricRows.Length != 4)
            {
                missing = nameof(metricRows);
                return false;
            }

            for (int i = 0; i < metricRows.Length; i++)
            {
                if (metricRows[i] == null || !metricRows[i].IsWired)
                {
                    missing = $"{nameof(metricRows)}[{i}]";
                    return false;
                }
            }

            missing = string.Empty;
            return true;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                if (coordinator.ResultsManager != null)
                    coordinator.ResultsManager.ResultsChanged += RefreshContent;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            closeButton?.Button.onClick.AddListener(CloseModal);
            emptyBackButton?.Button.onClick.AddListener(CloseModal);
            clearButton?.Button.onClick.AddListener(OpenClearConfirm);
            clearBackdropButton?.onClick.AddListener(CloseClearConfirm);
            cancelClearButton?.Button.onClick.AddListener(CloseClearConfirm);
            confirmClearButton?.Button.onClick.AddListener(ConfirmClear);
            selectorAButton?.onClick.AddListener(OpenPickerA);
            selectorBButton?.onClick.AddListener(OpenPickerB);
            pickerBackdropButton?.onClick.AddListener(ClosePicker);
            pickerCloseButton?.Button.onClick.AddListener(ClosePicker);
        }

        private void OnDisable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged -= OnStateChanged;
                if (coordinator.ResultsManager != null)
                    coordinator.ResultsManager.ResultsChanged -= RefreshContent;
            }

            closeButton?.Button.onClick.RemoveListener(CloseModal);
            emptyBackButton?.Button.onClick.RemoveListener(CloseModal);
            clearButton?.Button.onClick.RemoveListener(OpenClearConfirm);
            clearBackdropButton?.onClick.RemoveListener(CloseClearConfirm);
            cancelClearButton?.Button.onClick.RemoveListener(CloseClearConfirm);
            confirmClearButton?.Button.onClick.RemoveListener(ConfirmClear);
            selectorAButton?.onClick.RemoveListener(OpenPickerA);
            selectorBButton?.onClick.RemoveListener(OpenPickerB);
            pickerBackdropButton?.onClick.RemoveListener(ClosePicker);
            pickerCloseButton?.Button.onClick.RemoveListener(ClosePicker);
            wasOpen = false;
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
                fadeCoroutine = null;
            }
        }

        private Coroutine fadeCoroutine;

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Compare;
            if (root != null)
                root.SetActive(open);

            if (!open)
            {
                wasOpen = false;
                if (fadeCoroutine != null)
                {
                    StopCoroutine(fadeCoroutine);
                    fadeCoroutine = null;
                }
                ClosePicker();
                CloseClearConfirm();
                return;
            }

            if (!wasOpen)
            {
                wasOpen = true;
                ClosePicker();
                CloseClearConfirm();
                RefreshContent();
                if (scrollRect != null)
                {
                    scrollRect.StopMovement();
                    scrollRect.verticalNormalizedPosition = 1f;
                }
                if (root != null)
                {
                    if (fadeCoroutine != null)
                        StopCoroutine(fadeCoroutine);
                    fadeCoroutine = UITransitionHelper.Fade(this, UITransitionHelper.EnsureCanvasGroup(root), 0f, 1f, 0.18f);
                }
            }
            else
            {
                RefreshContent();
            }
        }

        private void RefreshContent()
        {
            ExperimentResultManager manager = coordinator != null ? coordinator.ResultsManager : null;
            IReadOnlyList<ExperimentResult> results = manager != null ? manager.Results : Array.Empty<ExperimentResult>();
            int count = results.Count;

            if (savedCountBadge != null)
                savedCountBadge.text = $"{count}/6 saved";
            clearButton?.SetInteractable(count > 0);

            if (count < 2)
            {
                if (emptyStateCard != null)
                    emptyStateCard.SetActive(true);
                if (comparisonContent != null)
                    comparisonContent.SetActive(false);

                PopulateEmptyState(results);
                return;
            }

            if (emptyStateCard != null)
                emptyStateCard.SetActive(false);
            if (comparisonContent != null)
                comparisonContent.SetActive(true);

            int idxA = FindMatchIndex(results, selectedA, 0);
            int idxB = FindMatchIndex(results, selectedB, idxA == 0 ? 1 : 0);
            if (idxA == idxB)
                idxB = idxA == 0 ? 1 : 0;

            selectedA = results[idxA];
            selectedB = results[idxB];

            if (selectorALabel != null)
                selectorALabel.text = FormatConditionLabel(selectedA);
            if (selectorBLabel != null)
                selectorBLabel.text = FormatConditionLabel(selectedB);

            PopulateSummary(selectedA, summaryALabel, swatchA, colorALabel);
            PopulateSummary(selectedB, summaryBLabel, swatchB, colorBLabel);
            PopulateMetrics(selectedA, selectedB);

            if (conclusionLabel != null)
                conclusionLabel.text = ExperimentResultManager.ComparisonConclusion(selectedA, selectedB);
        }

        private void PopulateEmptyState(IReadOnlyList<ExperimentResult> results)
        {
            if (results.Count == 0)
            {
                if (emptyTitle != null)
                    emptyTitle.text = "No Saved Experiments Yet";
                if (emptyBody != null)
                    emptyBody.text = "Run a simulation to Day 5 (0:30) and tap Save. Save two different Water or Light conditions to compare root length, stem height, and leaf opening side by side.";
                return;
            }

            ExperimentResult first = results[0];
            string nextSuggestion = first.Light == LightCondition.AdequateLight
                ? "Try running No Light with the same water setting to see how darkness stretches the stem!"
                : "Try running Adequate Light with the same water setting to compare leaf greening and opening!";
            if (first.Water == WaterCondition.NoWater)
                nextSuggestion = "Try running Adequate Water next to contrast dormancy with full germination!";

            if (emptyTitle != null)
                emptyTitle.text = "1 More Experiment Needed";
            if (emptyBody != null)
                emptyBody.text = $"Saved so far: {FormatConditionLabel(first)}.\n\n{nextSuggestion}";
        }

        private static void PopulateSummary(ExperimentResult result, TMP_Text summary, Image swatch, TMP_Text colorLabel)
        {
            if (summary != null)
            {
                summary.text =
                    $"{FormatConditionLabel(result)}\n" +
                    $"Day {result.SimulatedDay} · {FormatNum(result.ObservationSeconds)} s · {result.GrowthStageName}";
            }

            if (swatch != null)
            {
                bool hasColor = result.CotyledonColor.HasValue;
                swatch.gameObject.SetActive(hasColor);
                if (hasColor)
                    swatch.color = result.CotyledonColor.Value;
            }

            if (colorLabel != null)
                colorLabel.text = $"Leaf color: {result.CotyledonColorLabel}";
        }

        private void PopulateMetrics(ExperimentResult a, ExperimentResult b)
        {
            if (metricRows == null || metricRows.Length < 4)
                return;

            // 0: Growth Progress %
            float pctA = a.GrowthProgress * 100f;
            float pctB = b.GrowthProgress * 100f;
            SetRow(metricRows[0], FormatPercent(pctA), FormatPercent(pctB), a.GrowthProgress, b.GrowthProgress,
                FormatDelta(pctA, pctB, "%", 0.5f, "0.#"));

            // 1: Primary Root Length mm
            float maxRoot = Mathf.Max(a.PrimaryRootMm, b.PrimaryRootMm);
            SetRow(metricRows[1], $"{FormatNum(a.PrimaryRootMm)} mm", $"{FormatNum(b.PrimaryRootMm)} mm",
                maxRoot > 0f ? a.PrimaryRootMm / maxRoot : 0f,
                maxRoot > 0f ? b.PrimaryRootMm / maxRoot : 0f,
                FormatDelta(a.PrimaryRootMm, b.PrimaryRootMm, " mm", 0.1f, "0.0"));

            // 2: Hypocotyl Length mm
            float maxStem = Mathf.Max(a.HypocotylMm, b.HypocotylMm);
            SetRow(metricRows[2], $"{FormatNum(a.HypocotylMm)} mm", $"{FormatNum(b.HypocotylMm)} mm",
                maxStem > 0f ? a.HypocotylMm / maxStem : 0f,
                maxStem > 0f ? b.HypocotylMm / maxStem : 0f,
                FormatDelta(a.HypocotylMm, b.HypocotylMm, " mm", 0.1f, "0.0"));

            // 3: Cotyledon Opening %
            string openDelta = (!a.CotyledonOpeningPercent.HasValue && !b.CotyledonOpeningPercent.HasValue)
                ? "Undeveloped"
                : !a.CotyledonOpeningPercent.HasValue
                    ? "B developed"
                    : !b.CotyledonOpeningPercent.HasValue
                        ? "A developed"
                        : FormatDelta(a.CotyledonOpeningPercent.Value, b.CotyledonOpeningPercent.Value, "%", 0.5f, "0.#");

            SetRow(metricRows[3], FormatPercent(a.CotyledonOpeningPercent), FormatPercent(b.CotyledonOpeningPercent),
                (a.CotyledonOpeningPercent ?? 0f) / 100f,
                (b.CotyledonOpeningPercent ?? 0f) / 100f,
                openDelta);
        }

        private static void SetRow(MetricRowRefs row, string textA, string textB, float normA, float normB, string delta)
        {
            if (row == null)
                return;
            if (row.valueA != null)
                row.valueA.text = textA;
            if (row.valueB != null)
                row.valueB.text = textB;
            if (row.deltaLabel != null)
                row.deltaLabel.text = delta;
            row.barA?.SetProgress(normA);
            row.barB?.SetProgress(normB);
        }

        private void OpenPickerA() => OpenPicker(PickerTarget.A);
        private void OpenPickerB() => OpenPicker(PickerTarget.B);

        private void OpenPicker(PickerTarget target)
        {
            ExperimentResultManager manager = coordinator != null ? coordinator.ResultsManager : null;
            if (manager == null || manager.Results.Count < 2 || pickerSheetOverlay == null)
                return;

            activePicker = target;
            if (pickerTitle != null)
                pickerTitle.text = target == PickerTarget.A ? "Choose Experiment A" : "Choose Experiment B";

            ClearPickerRows();
            UITheme theme = coordinator.Theme;
            IReadOnlyList<ExperimentResult> results = manager.Results;
            ExperimentResult currentSlot = target == PickerTarget.A ? selectedA : selectedB;
            ExperimentResult otherSlot = target == PickerTarget.A ? selectedB : selectedA;

            for (int i = 0; i < results.Count; i++)
            {
                ExperimentResult item = results[i];
                UIButtonVisual row = Instantiate(pickerRowTemplate, pickerListRoot);
                row.gameObject.SetActive(true);
                spawnedPickerRows.Add(row.gameObject);

                bool isCurrent = currentSlot != null && item.Id == currentSlot.Id;
                bool isOther = otherSlot != null && item.Id == otherSlot.Id;

                string label = FormatConditionLabel(item);
                if (isOther)
                    label += target == PickerTarget.A ? "  (Currently B)" : "  (Currently A)";

                row.SetLabel(label);
                if (theme != null)
                {
                    row.SetIcon(isCurrent ? theme.iconCheck : null);
                    Color activeBg = target == PickerTarget.A ? theme.emeraldTint : theme.compareTealTint;
                    Color activeFg = target == PickerTarget.A ? theme.emeraldDark : theme.compareTeal;
                    row.ConfigureColors(theme.modalSurfaceSubtle, theme.modalInk, activeBg, activeFg, theme.modalBorder);
                }
                row.SetSelected(isCurrent);

                ExperimentResult captured = item;
                row.Button.onClick.AddListener(() => PickResult(captured));
            }

            pickerSheetOverlay.SetActive(true);
        }

        private void PickResult(ExperimentResult chosen)
        {
            if (activePicker == PickerTarget.A)
            {
                if (selectedB != null && chosen.Id == selectedB.Id)
                    selectedB = selectedA;
                selectedA = chosen;
            }
            else if (activePicker == PickerTarget.B)
            {
                if (selectedA != null && chosen.Id == selectedA.Id)
                    selectedA = selectedB;
                selectedB = chosen;
            }

            ClosePicker();
            RefreshContent();
        }

        private void ClosePicker()
        {
            activePicker = PickerTarget.None;
            if (pickerSheetOverlay != null)
                pickerSheetOverlay.SetActive(false);
            ClearPickerRows();
        }

        private void ClearPickerRows()
        {
            for (int i = 0; i < spawnedPickerRows.Count; i++)
            {
                if (spawnedPickerRows[i] != null)
                    Destroy(spawnedPickerRows[i]);
            }
            spawnedPickerRows.Clear();
        }

        private void OpenClearConfirm()
        {
            if (clearConfirmOverlay != null)
                clearConfirmOverlay.SetActive(true);
        }

        private void CloseClearConfirm()
        {
            if (clearConfirmOverlay != null)
                clearConfirmOverlay.SetActive(false);
        }

        private void ConfirmClear()
        {
            CloseClearConfirm();
            ClosePicker();
            selectedA = null;
            selectedB = null;
            coordinator?.ResultsManager?.Clear();
            RefreshContent();
        }

        private void CloseModal() => coordinator?.CloseSheet();

        private static int FindMatchIndex(IReadOnlyList<ExperimentResult> results, ExperimentResult prev, int fallback)
        {
            if (prev != null)
            {
                for (int i = 0; i < results.Count; i++)
                {
                    if (results[i].Water == prev.Water && results[i].Light == prev.Light)
                        return i;
                }
            }
            return Mathf.Clamp(fallback, 0, results.Count - 1);
        }

        private static string FormatConditionLabel(ExperimentResult r) => $"{r.WaterLabel} · {r.LightLabel}";
        private static string FormatNum(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);

        private static string FormatPercent(float? value) => value.HasValue
            ? $"{value.Value.ToString("0.#", CultureInfo.InvariantCulture)}%"
            : "Not Developed";

        private static string FormatDelta(float a, float b, string unit, float threshold, string format)
        {
            float diff = Mathf.Abs(a - b);
            if (diff < threshold)
                return "Same";
            string prefix = a > b ? "A +" : "B +";
            return $"{prefix}{diff.ToString(format, CultureInfo.InvariantCulture)}{unit}";
        }
    }
}
