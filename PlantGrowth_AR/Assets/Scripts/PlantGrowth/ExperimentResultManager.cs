using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlantGrowth
{
    [DisallowMultipleComponent]
    public sealed class ExperimentResultManager : MonoBehaviour
    {
        private readonly List<ExperimentResult> results = new(6);
        private IReadOnlyList<ExperimentResult> readOnlyResults;

        public IReadOnlyList<ExperimentResult> Results => readOnlyResults ??= results.AsReadOnly();
        public event Action ResultsChanged;

        public bool HasCombo(WaterCondition water, LightCondition light)
        {
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].Water == water && results[i].Light == light)
                    return true;
            }
            return false;
        }

        public bool TrySave(PlantGrowthController subject, out ExperimentResult result)
        {
            result = null;
            if (subject == null || !subject.HasCompletedObservation ||
                !Mathf.Approximately(subject.CurrentObservationTime, GrowthTimeline.Duration))
                return false;

            GrowthAxis axis = subject.GetComponentInChildren<GrowthAxis>(true);
            GrowthCanopy canopy = subject.GetComponentInChildren<GrowthCanopy>(true);
            if (axis == null || canopy == null)
                return false;

            var snapshot = new ExperimentResult(subject, axis, canopy);
            int row = results.FindIndex(saved => saved.Water == snapshot.Water && saved.Light == snapshot.Light);
            if (row == -1)
                results.Add(snapshot);
            else
                results[row] = snapshot;

            result = snapshot;
            ResultsChanged?.Invoke();
            return true;
        }

        public bool RemoveById(Guid id)
        {
            int idx = results.FindIndex(r => r.Id == id);
            if (idx < 0)
                return false;

            results.RemoveAt(idx);
            ResultsChanged?.Invoke();
            return true;
        }

        public int RemoveByIds(IEnumerable<Guid> ids)
        {
            if (ids == null)
                return 0;

            var set = new HashSet<Guid>(ids);
            int removed = results.RemoveAll(r => set.Contains(r.Id));
            if (removed > 0)
                ResultsChanged?.Invoke();
            return removed;
        }

        public int RemoveByComboIds(IEnumerable<string> comboIds)
        {
            if (comboIds == null)
                return 0;

            var set = new HashSet<string>(comboIds);
            int removed = results.RemoveAll(r => set.Contains(r.ComboId));
            if (removed > 0)
                ResultsChanged?.Invoke();
            return removed;
        }

        public void RestoreResults(IEnumerable<ExperimentResult> saved)
        {
            results.Clear();
            if (saved != null)
            {
                foreach (ExperimentResult item in saved)
                {
                    if (item == null)
                        continue;
                    int existing = results.FindIndex(r => r.Water == item.Water && r.Light == item.Light);
                    if (existing < 0)
                        results.Add(item);
                    else
                        results[existing] = item;
                }
            }
            ResultsChanged?.Invoke();
        }

        public void Clear()
        {
            if (results.Count == 0)
                return;

            results.Clear();
            ResultsChanged?.Invoke();
        }

        public static string ComparisonConclusion(ExperimentResult a, ExperimentResult b)
        {
            if (a == null || b == null || a.Id == b.Id)
                return "Select two different saved results to compare.";

            if (a.Water != b.Water && a.Light != b.Light)
                return "Both conditions changed. To test one factor, keep the other condition the same.";

            if (a.Water != b.Water)
            {
                string outcome = Mathf.Approximately(a.GrowthProgress, b.GrowthProgress)
                    ? "Both results reached the same growth progress in this run."
                    : $"{(a.GrowthProgress > b.GrowthProgress ? a.WaterLabel : b.WaterLabel)} reached further in this run.";
                return outcome + " Water is needed for germination. Prolonged waterlogging can limit oxygen.";
            }

            if (a.Light == b.Light)
                return "Both results use the same conditions. Select two different conditions to compare their effects.";

            if (a.Water == WaterCondition.NoWater)
                return "Neither seed germinated because there was no water, so light made no difference in this run.";

            const string darkGermination = "A seed with enough water can germinate in darkness.";
            bool canCompareStem = a.HypocotylMm > 0f && b.HypocotylMm > 0f;
            bool canCompareLeaves = a.CotyledonOpeningPercent.HasValue && b.CotyledonOpeningPercent.HasValue &&
                a.CotyledonColor.HasValue && b.CotyledonColor.HasValue;
            if (!canCompareStem && !canCompareLeaves)
                return darkGermination + " These shoots did not develop enough to compare stem length, leaf color and opening.";

            ExperimentResult dark = a.Light == LightCondition.NoLight ? a : b;
            ExperimentResult lit = a.Light == LightCondition.AdequateLight ? a : b;
            return FormatLightComparison(dark, lit, darkGermination, canCompareStem, canCompareLeaves);
        }

        private static string FormatLightComparison(ExperimentResult dark, ExperimentResult lit, string context,
            bool canCompareStem, bool canCompareLeaves)
        {
            string stem = DescribeDifference(dark.HypocotylMm, lit.HypocotylMm, "stem length", "a longer stem", "a shorter stem");
            if (!canCompareLeaves)
                return $"{context} Compared with adequate light, the dark-grown shoot had {stem}. Leaf color and opening need developed cotyledons for comparison.";

            string opening = DescribeDifference(dark.CotyledonOpeningPercent.Value, lit.CotyledonOpeningPercent.Value,
                "leaf opening", "wider leaf opening", "less-open leaves");
            string color = CompareLeafColors(dark, lit);
            if (!canCompareStem)
                return $"{context} Compared with adequate light, the dark-grown shoot had {opening}. {color} Stem length needs two developed stems for comparison.";

            return $"{context} Compared with adequate light, the dark-grown shoot had {stem} and {opening}. {color}";
        }

        private static string CompareLeafColors(ExperimentResult dark, ExperimentResult lit)
        {
            string darkRgb = ColorUtility.ToHtmlStringRGB(dark.CotyledonColor.Value);
            string litRgb = ColorUtility.ToHtmlStringRGB(lit.CotyledonColor.Value);
            if (darkRgb == litRgb)
                return "The recorded leaf colors matched.";

            string darkLabel = dark.CotyledonColorLabel.ToLowerInvariant();
            string litLabel = lit.CotyledonColorLabel.ToLowerInvariant();
            if (darkLabel == litLabel)
                return $"The leaves were different shades of {darkLabel}, #{darkRgb} in darkness and #{litRgb} with light.";

            return $"Leaves were {darkLabel} in darkness and {litLabel} with light.";
        }

        private static string DescribeDifference(float dark, float lit, string measure, string greater, string less)
        {
            if (Mathf.Abs(dark - lit) < 0.01f)
                return $"similar {measure}";
            return dark > lit ? greater : less;
        }
    }
}
