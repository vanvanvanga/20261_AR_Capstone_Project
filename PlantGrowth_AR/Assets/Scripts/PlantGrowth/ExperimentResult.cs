using System;
using UnityEngine;

namespace PlantGrowth
{
    /// <summary>Measurements captured at the end of one observation, independent of the model's lifetime.</summary>
    public sealed class ExperimentResult
    {
        public Guid Id { get; }
        public WaterCondition Water { get; }
        public LightCondition Light { get; }
        public float ObservationSeconds { get; }
        public int SimulatedDay { get; }
        public float GrowthProgress { get; }
        public int GrowthStage { get; }
        public string GrowthStageName { get; }
        public float PrimaryRootMm { get; }
        public float HypocotylMm { get; }
        public float? CotyledonOpeningPercent { get; }
        public Color? CotyledonColor { get; }
        public string Conclusion { get; }

        public string ComboId => $"{Water}_{Light}";

        public string ShortCode
        {
            get
            {
                string w = Water switch
                {
                    WaterCondition.NoWater => "N",
                    WaterCondition.ExcessWater => "E",
                    _ => "A"
                };
                string l = Light == LightCondition.NoLight ? "N" : "A";
                return w + l;
            }
        }

        public string WaterLabel => Water switch
        {
            WaterCondition.NoWater => "No Water",
            WaterCondition.ExcessWater => "Excess Water",
            _ => "Adequate Water"
        };

        public string LightLabel => Light == LightCondition.NoLight ? "No Light" : "Adequate Light";

        public string CotyledonColorLabel => CotyledonColor is Color color
            ? DescribeColor(color)
            : "Not Developed";

        internal ExperimentResult(PlantGrowthController source, GrowthAxis axis, GrowthCanopy canopy)
        {
            Id = Guid.NewGuid();
            Water = source.Condition;
            Light = source.Light;
            ObservationSeconds = source.CurrentObservationTime;
            SimulatedDay = Mathf.Clamp(Mathf.FloorToInt(source.ObservationProgress * 5f + 0.00001f), 0, 5);
            GrowthProgress = source.CurrentProgress;
            GrowthStage = source.CurrentStage;
            GrowthStageName = source.CurrentStageName;
            PrimaryRootMm = axis.PrimaryRootLength * 1000f;
            HypocotylMm = axis.HypocotylLength * 1000f;
            if (canopy.LeafExpansion > 0.001f)
            {
                CotyledonOpeningPercent = canopy.LeafOpening * 100f;
                CotyledonColor = canopy.LeafColor;
            }

            Conclusion = DescribeOutcome();
        }

        private ExperimentResult(
            Guid id,
            WaterCondition water,
            LightCondition light,
            float observationSeconds,
            int simulatedDay,
            float growthProgress,
            int growthStage,
            string growthStageName,
            float primaryRootMm,
            float hypocotylMm,
            float? cotyledonOpeningPercent,
            Color? cotyledonColor,
            string conclusion)
        {
            Id = id == Guid.Empty ? Guid.NewGuid() : id;
            Water = water;
            Light = light;
            ObservationSeconds = observationSeconds;
            SimulatedDay = simulatedDay;
            GrowthProgress = growthProgress;
            GrowthStage = growthStage;
            GrowthStageName = growthStageName;
            PrimaryRootMm = primaryRootMm;
            HypocotylMm = hypocotylMm;
            CotyledonOpeningPercent = cotyledonOpeningPercent;
            CotyledonColor = cotyledonColor;
            Conclusion = string.IsNullOrEmpty(conclusion) ? DescribeOutcome() : conclusion;
        }

        public static ExperimentResult FromSaved(
            Guid id,
            WaterCondition water,
            LightCondition light,
            float observationSeconds,
            int simulatedDay,
            float growthProgress,
            int growthStage,
            string growthStageName,
            float primaryRootMm,
            float hypocotylMm,
            float? cotyledonOpeningPercent,
            Color? cotyledonColor,
            string conclusion)
        {
            return new ExperimentResult(id, water, light, observationSeconds, simulatedDay,
                growthProgress, growthStage, growthStageName, primaryRootMm, hypocotylMm,
                cotyledonOpeningPercent, cotyledonColor, conclusion);
        }

        private string DescribeOutcome()
        {
            if (Water == WaterCondition.NoWater)
                return "The seed stayed unchanged. Water is needed for germination.";
            if (PrimaryRootMm <= 0f)
                return "The seed remained at the seed stage during this observation.";
            if (HypocotylMm <= 0f)
                return Water == WaterCondition.ExcessWater
                    ? "The root emerged, but the shoot had not developed. Prolonged waterlogging can limit oxygen."
                    : "The root emerged before the shoot developed in this observation.";
            if (!CotyledonColor.HasValue)
                return "The stem emerged. The cotyledons were still undeveloped at the end of the observation.";

            return Light == LightCondition.NoLight
                ? "The seed germinated in darkness. Its shoot shows the simulated response to little light."
                : "The shoot and cotyledons developed under adequate light in this simulation.";
        }

        private static string DescribeColor(Color color)
        {
            Color.RGBToHSV(color, out float hue, out float saturation, out float value);
            if (hue >= 0.09f && hue < 0.18f && saturation >= 0.18f)
                return value > 0.75f && saturation < 0.42f ? "Pale yellow" : "Yellow";
            if (hue >= 0.18f && hue < 0.48f && saturation >= 0.18f)
                return "Green";

            return $"#{ColorUtility.ToHtmlStringRGB(color)}";
        }
    }
}
