using System;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PlantGrowth.UI
{
    /// <summary>
    /// Central base font size and proportional relative 'em' scaling configuration for PlantGrowth AR UI.
    /// Changing baseFontSize in the Inspector or PlantUIScaleConfig.json scales typography tiers, icons, and layout metrics proportionally.
    /// </summary>
    [CreateAssetMenu(menuName = "PlantGrowth/UI Scale Config", fileName = "PlantGrowthUIScaleConfig")]
    public sealed class UIScaleConfig : ScriptableObject
    {
        public const string DefaultResourcePath = "PlantUIScaleConfig";
        public const string DefaultJsonAssetPath = "Assets/Resources/PlantUIScaleConfig.json";

        // Adjust this multiplier in code to test different font + UI scales (e.g. 1.0f, 1.25f, 1.5f, 1.75f).
        // Set UseScriptFontScaleOverride = false when you want to drive scale from the Inspector / JSON instead.
        public const bool UseScriptFontScaleOverride = true;
        public const float ScriptFontScaleOverride = 1.5f;

        [Header("Root Base Font Size & Scale Controls (1280×2772 Baseline)")]
        [Range(28f, 64f)] public float baseFontSize = 44f;
        public float referenceBaseFontSize = 44f;
        [Range(0.5f, 2.5f)] public float globalScaleMultiplier = 1.5f;
        public bool scaleLayoutWithFont = true;
        public float minTouchTargetPx = 96f;

        [Header("Typography Tiers (em relative to baseFontSize)")]
        public float displayScoreEm = 2.55f;
        public float displayEm = 1.27f;
        public float titleEm = 1.09f;
        public float headingEm = 0.91f;
        public float bodyEm = 0.82f;
        public float labelEm = 0.77f;
        public float captionEm = 0.68f;
        public float microEm = 0.55f;

        [Header("Proportional Layout & Icon Metrics (em relative to baseFontSize)")]
        public float cardPaddingEm = 0.64f;
        public float elementGapEm = 0.36f;
        public float borderWidthEm = 0.14f;
        public float stickerLipEm = 0.23f;
        public float cornerRadiusEm = 0.68f;
        public float iconSmallEm = 0.77f;
        public float iconMediumEm = 1.09f;
        public float iconHeroEm = 3.10f;
        public float buttonHeightEm = 2.36f;
        public float fabSizeEm = 2.36f;
        public float tabBarHeightEm = 3.60f; // Taller tab bar (158 uPx @ 1.0x, 238 uPx @ 1.5x)

        public event Action Changed;

        public float EffectiveBaseFontSize => Mathf.Clamp(baseFontSize, 24f, 80f);
        public float EffectiveGlobalMultiplier => Mathf.Clamp(UseScriptFontScaleOverride ? ScriptFontScaleOverride : globalScaleMultiplier, 0.5f, 2.5f); public float FontScaleFactor => (EffectiveBaseFontSize / Mathf.Max(1f, referenceBaseFontSize)) * EffectiveGlobalMultiplier;
        public float LayoutScaleFactor => scaleLayoutWithFont ? FontScaleFactor : EffectiveGlobalMultiplier;
        public float EffectiveMinTouchTarget => Mathf.Max(96f, minTouchTargetPx);

        public float EvaluateFontPx(float em) =>
            Mathf.Max(12f, Mathf.Round(EffectiveBaseFontSize * em * EffectiveGlobalMultiplier));

        public float EvaluateLayoutPx(float em, float minPx = 0f)
        {
            float basis = scaleLayoutWithFont ? EffectiveBaseFontSize : Mathf.Max(1f, referenceBaseFontSize);
            return Mathf.Max(minPx, Mathf.Round(basis * em * EffectiveGlobalMultiplier));
        }

        public void NotifyChanged() => Changed?.Invoke();

        private void OnValidate()
        {
            baseFontSize = Mathf.Clamp(baseFontSize, 24f, 80f);
            referenceBaseFontSize = Mathf.Max(1f, referenceBaseFontSize);
            globalScaleMultiplier = Mathf.Clamp(globalScaleMultiplier, 0.5f, 2.5f);
            minTouchTargetPx = Mathf.Max(96f, minTouchTargetPx);
            Changed?.Invoke();
        }

        [ContextMenu("Import from PlantUIScaleConfig.json")]
        public void ImportFromJsonAsset()
        {
            TextAsset asset = Resources.Load<TextAsset>(DefaultResourcePath);
            string json = asset != null ? asset.text : null;
            if (string.IsNullOrEmpty(json) && File.Exists(DefaultJsonAssetPath))
                json = File.ReadAllText(DefaultJsonAssetPath);

            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning($"[UIScaleConfig] Could not locate {DefaultJsonAssetPath} or Resources/{DefaultResourcePath}.json.");
                return;
            }

            JsonUtility.FromJsonOverwrite(json, this);
#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
#endif
            OnValidate();
        }

        [ContextMenu("Export to PlantUIScaleConfig.json")]
        public void ExportToJsonAsset()
        {
            string dir = Path.GetDirectoryName(DefaultJsonAssetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(DefaultJsonAssetPath, JsonUtility.ToJson(this, true));
#if UNITY_EDITOR
            AssetDatabase.Refresh();
#endif
        }

        /// <summary>Creates an in-memory runtime config populated from Resources/PlantUIScaleConfig.json.</summary>
        public static UIScaleConfig CreateRuntimeFallback()
        {
            UIScaleConfig instance = CreateInstance<UIScaleConfig>();
            instance.hideFlags = HideFlags.HideAndDontSave;
            TextAsset asset = Resources.Load<TextAsset>(DefaultResourcePath);
            if (asset != null && !string.IsNullOrEmpty(asset.text))
                JsonUtility.FromJsonOverwrite(asset.text, instance);
            return instance;
        }
    }
}
