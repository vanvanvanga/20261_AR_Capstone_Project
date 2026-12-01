using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth
{
    [DisallowMultipleComponent]
    public sealed class ExperimentComparisonUI : MonoBehaviour
    {
        [SerializeField] private BeanImageTracker tracker = null;
        [SerializeField] private ExperimentResultManager resultsManager = null;
        [SerializeField] private Button saveResultButton = null;
        [SerializeField] private Button compareButton = null;
        [SerializeField] private Button closeButton = null;
        [SerializeField] private Button clearButton = null;
        [SerializeField] private Button confirmClearButton = null;
        [SerializeField] private Button cancelClearButton = null;
        [SerializeField] private GameObject comparisonPanel = null;
        [SerializeField] private GameObject clearConfirmationPanel = null;
        [SerializeField] private GameObject comparisonDetails = null;
        [SerializeField] private Dropdown selectorA = null;
        [SerializeField] private Dropdown selectorB = null;
        [SerializeField] private Text statusLabel = null;
        [SerializeField] private Text saveStatusLabel = null;
        [SerializeField] private Text conclusionLabel = null;
        [SerializeField] private Text summaryA = null;
        [SerializeField] private Text summaryB = null;
        [SerializeField] private ComparisonBar[] bars = null;
        [SerializeField] private ScrollRect comparisonScroll = null;
        [SerializeField] private CanvasGroup[] backgroundGroups = Array.Empty<CanvasGroup>();

        private const int GrowthBar = 0;
        private const int RootBar = 1;
        private const int HypocotylBar = 2;
        private const int OpeningBar = 3;

        private PlantGrowthController selectedPlant;
        private bool selectedIsTracking;
        private ExperimentResult selectedA;
        private ExperimentResult selectedB;
        private bool wired;

        private bool CanSave => selectedPlant != null && selectedIsTracking &&
            selectedPlant.HasCompletedObservation && !comparisonPanel.activeSelf;

        private void Awake()
        {
            if (tracker == null || resultsManager == null || saveResultButton == null || compareButton == null ||
                closeButton == null || clearButton == null || confirmClearButton == null || cancelClearButton == null ||
                comparisonPanel == null || clearConfirmationPanel == null || comparisonDetails == null ||
                selectorA == null || selectorB == null || statusLabel == null || saveStatusLabel == null ||
                conclusionLabel == null || summaryA == null || summaryB == null || bars == null || bars.Length != 4 ||
                Array.Exists(bars, bar => bar == null || !bar.IsBound))
            {
                Debug.LogError("The experiment comparison UI is missing a reference in the AR scene.", this);
                enabled = false;
                return;
            }

            comparisonPanel.SetActive(false);
            clearConfirmationPanel.SetActive(false);
            wired = true;
        }

        private void OnEnable()
        {
            if (!wired)
                return;

            tracker.GrowthSelectionChanged += SetSelectedPlant;
            resultsManager.ResultsChanged += RefreshResults;
            saveResultButton.onClick.AddListener(SaveResult);
            compareButton.onClick.AddListener(OpenComparison);
            closeButton.onClick.AddListener(CloseComparison);
            clearButton.onClick.AddListener(RequestClear);
            confirmClearButton.onClick.AddListener(ConfirmClear);
            cancelClearButton.onClick.AddListener(CancelClear);
            selectorA.onValueChanged.AddListener(SelectA);
            selectorB.onValueChanged.AddListener(SelectB);
            SetSelectedPlant(tracker.SelectedGrowth, tracker.SelectedGrowthIsTracking);
            RefreshResults();
        }

        private void OnDisable()
        {
            if (!wired)
                return;

            if (tracker != null)
                tracker.GrowthSelectionChanged -= SetSelectedPlant;
            if (resultsManager != null)
                resultsManager.ResultsChanged -= RefreshResults;
            saveResultButton.onClick.RemoveListener(SaveResult);
            compareButton.onClick.RemoveListener(OpenComparison);
            closeButton.onClick.RemoveListener(CloseComparison);
            clearButton.onClick.RemoveListener(RequestClear);
            confirmClearButton.onClick.RemoveListener(ConfirmClear);
            cancelClearButton.onClick.RemoveListener(CancelClear);
            selectorA.onValueChanged.RemoveListener(SelectA);
            selectorB.onValueChanged.RemoveListener(SelectB);
            if (comparisonPanel.activeSelf)
            {
                clearConfirmationPanel.SetActive(false);
                comparisonPanel.SetActive(false);
                SetBackgroundInteraction(true);
            }
            selectedPlant = null;
        }

        private void Update()
        {
            saveResultButton.interactable = CanSave;
            if (selectedPlant == null || !selectedPlant.HasCompletedObservation)
                ClearSaveStatus();
        }

        private void SetSelectedPlant(PlantGrowthController plant, bool isTracking)
        {
            if (selectedPlant != plant)
                ClearSaveStatus();

            selectedPlant = plant;
            selectedIsTracking = isTracking;
            if (comparisonPanel.activeSelf && selectedPlant != null)
                selectedPlant.Pause();
            saveResultButton.interactable = CanSave;
        }

        private void SaveResult()
        {
            if (CanSave)
                saveStatusLabel.text = resultsManager.TrySave(selectedPlant, out _) ? "Result Saved" : "Could not save this result.";
        }

        private void OpenComparison()
        {
            if (comparisonPanel.activeSelf || !compareButton.IsInteractable())
                return;

            if (selectedPlant != null)
                selectedPlant.Pause();
            SetBackgroundInteraction(false);
            comparisonPanel.SetActive(true);
            clearConfirmationPanel.SetActive(false);
            RefreshResults();
            if (comparisonScroll != null)
            {
                comparisonScroll.StopMovement();
                comparisonScroll.verticalNormalizedPosition = 1f;
            }
            Focus(closeButton);
        }

        private void CloseComparison()
        {
            if (!comparisonPanel.activeSelf || !closeButton.IsInteractable())
                return;

            clearConfirmationPanel.SetActive(false);
            comparisonPanel.SetActive(false);
            SetBackgroundInteraction(true);
            saveResultButton.interactable = CanSave;
            Focus(compareButton);
        }

        private void SetBackgroundInteraction(bool interactive)
        {
            foreach (CanvasGroup group in backgroundGroups)
            {
                if (group == null)
                    continue;

                group.interactable = interactive;
                group.blocksRaycasts = interactive;
            }
        }

        private void RequestClear()
        {
            if (!comparisonPanel.activeSelf || !clearButton.IsInteractable() || resultsManager.Results.Count == 0)
                return;

            clearConfirmationPanel.SetActive(true);
            RefreshComparison();
            Focus(cancelClearButton);
        }

        private void ConfirmClear()
        {
            if (!clearConfirmationPanel.activeSelf)
                return;

            clearConfirmationPanel.SetActive(false);
            resultsManager.Clear();
            ClearSaveStatus();
            Focus(closeButton);
        }

        private void CancelClear()
        {
            clearConfirmationPanel.SetActive(false);
            RefreshComparison();
            Focus(clearButton);
        }

        private void ClearSaveStatus()
        {
            if (saveStatusLabel.text.Length != 0)
                saveStatusLabel.text = string.Empty;
        }

        private static void Focus(Selectable control)
        {
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(control.gameObject);
        }

        private void RefreshResults()
        {
            IReadOnlyList<ExperimentResult> results = resultsManager.Results;
            var options = new List<string>(results.Count);
            foreach (ExperimentResult result in results)
                options.Add($"{result.WaterLabel} · {result.LightLabel}");
            if (options.Count == 0)
                options.Add("No saved results");

            int indexA = FindChoice(results, selectedA, 0);
            int indexB = FindChoice(results, selectedB, indexA == 0 && results.Count > 1 ? 1 : 0);
            SetOptions(selectorA, options, indexA);
            SetOptions(selectorB, options, indexB);
            selectedA = results.Count > 0 ? results[indexA] : null;
            selectedB = results.Count > 1 ? results[indexB] : null;
            RefreshComparison();
        }

        private static int FindChoice(IReadOnlyList<ExperimentResult> results, ExperimentResult previous, int fallback)
        {
            if (previous != null)
            {
                for (int index = 0; index < results.Count; index++)
                {
                    ExperimentResult item = results[index];
                    if (item.Water == previous.Water && item.Light == previous.Light)
                        return index;
                }
            }
            return fallback;
        }

        private static void SetOptions(Dropdown selector, List<string> options, int index)
        {
            selector.Hide();
            selector.ClearOptions();
            selector.AddOptions(options);
            selector.SetValueWithoutNotify(index);
            selector.RefreshShownValue();
        }

        private void SelectA(int index)
        {
            if (index < 0 || index >= resultsManager.Results.Count)
                return;

            selectedA = resultsManager.Results[index];
            RefreshComparison();
        }

        private void SelectB(int index)
        {
            if (index < 0 || index >= resultsManager.Results.Count)
                return;

            selectedB = resultsManager.Results[index];
            RefreshComparison();
        }

        private void RefreshComparison()
        {
            int count = resultsManager.Results.Count;
            bool confirming = clearConfirmationPanel.activeSelf;
            bool canCompare = count >= 2 && selectedA != null && selectedB != null && selectedA.Id != selectedB.Id;
            closeButton.interactable = !confirming;
            selectorA.interactable = count >= 2 && !confirming;
            selectorB.interactable = count >= 2 && !confirming;
            clearButton.interactable = count != 0 && !confirming;
            comparisonDetails.SetActive(canCompare);

            statusLabel.text = count switch
            {
                0 => "Save two completed results to compare.",
                1 => "One result saved. Save one more to compare.",
                _ when !canCompare => "Choose different results for A and B.",
                _ => $"{count} saved results"
            };
            if (!canCompare)
                return;

            summaryA.text = Summarize(selectedA);
            summaryB.text = Summarize(selectedB);
            bars[GrowthBar].Set(Percent(selectedA.GrowthProgress * 100f), Percent(selectedB.GrowthProgress * 100f),
                selectedA.GrowthProgress, selectedB.GrowthProgress);
            SetLengths(bars[RootBar], selectedA.PrimaryRootMm, selectedB.PrimaryRootMm);
            SetLengths(bars[HypocotylBar], selectedA.HypocotylMm, selectedB.HypocotylMm);
            bars[OpeningBar].Set(Percent(selectedA.CotyledonOpeningPercent), Percent(selectedB.CotyledonOpeningPercent),
                (selectedA.CotyledonOpeningPercent ?? 0f) / 100f, (selectedB.CotyledonOpeningPercent ?? 0f) / 100f);
            conclusionLabel.text = ExperimentResultManager.ComparisonConclusion(selectedA, selectedB);
        }

        private static string Summarize(ExperimentResult result) =>
            $"{result.WaterLabel} · {result.LightLabel}\n" +
            $"Day {result.SimulatedDay} · {Number(result.ObservationSeconds)} s · {result.GrowthStageName}\n" +
            $"Cotyledon Color: {FormatLeafColor(result)}";

        private static string FormatLeafColor(ExperimentResult result)
        {
            string label = result.CotyledonColorLabel;
            return result.CotyledonColor is Color color && label[0] != '#'
                ? $"{label} (#{ColorUtility.ToHtmlStringRGB(color)})"
                : label;
        }

        private static void SetLengths(ComparisonBar bar, float first, float second)
        {
            float maximum = Mathf.Max(first, second);
            float fractionA = maximum > 0f ? first / maximum : 0f;
            float fractionB = maximum > 0f ? second / maximum : 0f;
            bar.Set($"{Number(first)} mm", $"{Number(second)} mm", fractionA, fractionB);
        }

        private static string Number(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);

        private static string Percent(float? value) => value.HasValue
            ? $"{value.Value.ToString("0.#", CultureInfo.InvariantCulture)}%"
            : "Not Developed";

        [Serializable]
        private sealed class ComparisonBar
        {
            [SerializeField] private Text valueA = null;
            [SerializeField] private Text valueB = null;
            [SerializeField] private Image fillA = null;
            [SerializeField] private Image fillB = null;

            public bool IsBound => valueA != null && valueB != null && fillA != null && fillB != null;

            public void Set(string first, string second, float fractionA, float fractionB)
            {
                valueA.text = first;
                valueB.text = second;
                fillA.fillAmount = Mathf.Clamp01(fractionA);
                fillB.fillAmount = Mathf.Clamp01(fractionB);
            }
        }
    }
}
