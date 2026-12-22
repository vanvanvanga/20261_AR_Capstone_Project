using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    public enum UIScaleRole
    {
        DisplayScore,
        Display,
        Title,
        Heading,
        Body,
        Label,
        Caption,
        Micro,
        CardContainer,
        StickerButton,
        IconSmall,
        IconMedium,
        IconHero,
        FabButton,
        TabBar,
        BottomDockAboveTabBar
    }

    /// <summary>
    /// Attaches a semantic scaling role to a TMP label, container, button, or icon so updating
    /// UIScaleConfig.baseFontSize proportionally rescales elements while enforcing the >= 96 uPx touch floor.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIScaledElement : MonoBehaviour
    {
        [SerializeField] private UIScaleConfig scaleConfig;
        [SerializeField] private UIScaleRole role = UIScaleRole.Body;
        [SerializeField, Min(0.1f)] private float customMultiplier = 1f;
        [SerializeField] private bool scaleNineSlicePpu = false;

        private UIScaleConfig subscribedConfig;

        private void OnEnable()
        {
            Subscribe();
            ApplyScale();
        }

        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();
        private void OnValidate()
        {
            customMultiplier = Mathf.Max(0.1f, customMultiplier);
            if (isActiveAndEnabled)
            {
                Subscribe();
                ApplyScale();
            }
        }

        public void Configure(UIScaleConfig config, UIScaleRole targetRole, float multiplier = 1f, bool scalePpu = false)
        {
            if (subscribedConfig != null && subscribedConfig != config)
                Unsubscribe();

            scaleConfig = config;
            role = targetRole;
            customMultiplier = Mathf.Max(0.1f, multiplier);
            scaleNineSlicePpu = scalePpu;

            if (isActiveAndEnabled)
            {
                Subscribe();
                ApplyScale();
            }
        }

        public void ApplyScale()
        {
            if (this == null)
            {
                Unsubscribe();
                return;
            }

            if (scaleConfig == null)
                return;

            float mult = Mathf.Max(0.1f, customMultiplier);
            switch (role)
            {
                case UIScaleRole.DisplayScore:
                    SetFont(scaleConfig.EvaluateFontPx(scaleConfig.displayScoreEm * mult));
                    break;
                case UIScaleRole.Display:
                    SetFont(scaleConfig.EvaluateFontPx(scaleConfig.displayEm * mult));
                    break;
                case UIScaleRole.Title:
                    SetFont(scaleConfig.EvaluateFontPx(scaleConfig.titleEm * mult));
                    break;
                case UIScaleRole.Heading:
                    SetFont(scaleConfig.EvaluateFontPx(scaleConfig.headingEm * mult));
                    break;
                case UIScaleRole.Body:
                    SetFont(scaleConfig.EvaluateFontPx(scaleConfig.bodyEm * mult));
                    break;
                case UIScaleRole.Label:
                    SetFont(scaleConfig.EvaluateFontPx(scaleConfig.labelEm * mult));
                    break;
                case UIScaleRole.Caption:
                    SetFont(scaleConfig.EvaluateFontPx(scaleConfig.captionEm * mult));
                    break;
                case UIScaleRole.Micro:
                    SetFont(scaleConfig.EvaluateFontPx(scaleConfig.microEm * mult));
                    break;
                case UIScaleRole.CardContainer:
                    ApplyCardContainerScale(mult);
                    break;
                case UIScaleRole.StickerButton:
                    ApplyMinHeight(scaleConfig.EvaluateLayoutPx(scaleConfig.buttonHeightEm * mult, scaleConfig.EffectiveMinTouchTarget));
                    ApplyNineSliceIfEnabled();
                    break;
                case UIScaleRole.FabButton:
                    float fabPx = scaleConfig.EvaluateLayoutPx(scaleConfig.fabSizeEm * mult, scaleConfig.EffectiveMinTouchTarget);
                    ApplySquareSize(fabPx, enforceLayout: true);
                    ApplyNineSliceIfEnabled();
                    break;
                case UIScaleRole.TabBar:
                    ApplyMinHeight(scaleConfig.EvaluateLayoutPx(scaleConfig.tabBarHeightEm * mult, scaleConfig.EffectiveMinTouchTarget));
                    break;
                case UIScaleRole.BottomDockAboveTabBar:
                    if (TryGetComponent(out RectTransform dockRt))
                    {
                        float tabH = scaleConfig.EvaluateLayoutPx(scaleConfig.tabBarHeightEm, scaleConfig.EffectiveMinTouchTarget);
                        Vector2 pos = dockRt.anchoredPosition;
                        pos.y = tabH + 12f * mult;
                        dockRt.anchoredPosition = pos;
                    }
                    break;
                case UIScaleRole.IconSmall:
                    ApplySquareSize(scaleConfig.EvaluateLayoutPx(scaleConfig.iconSmallEm * mult, 16f), enforceLayout: false);
                    break;
                case UIScaleRole.IconMedium:
                    ApplySquareSize(scaleConfig.EvaluateLayoutPx(scaleConfig.iconMediumEm * mult, 20f), enforceLayout: false);
                    break;
                case UIScaleRole.IconHero:
                    ApplySquareSize(scaleConfig.EvaluateLayoutPx(scaleConfig.iconHeroEm * mult, 48f), enforceLayout: false);
                    break;
            }
        }

        private void Subscribe()
        {
            if (scaleConfig == null || subscribedConfig == scaleConfig)
                return;

            Unsubscribe();
            subscribedConfig = scaleConfig;
            subscribedConfig.Changed += ApplyScale;
        }

        private void Unsubscribe()
        {
            if (subscribedConfig != null)
            {
                subscribedConfig.Changed -= ApplyScale;
                subscribedConfig = null;
            }
        }

        private void SetFont(float fontSize)
        {
            if (TryGetComponent(out TMP_Text text))
                text.fontSize = fontSize;
        }

        private void ApplyCardContainerScale(float mult)
        {
            int pad = Mathf.RoundToInt(scaleConfig.EvaluateLayoutPx(scaleConfig.cardPaddingEm * mult, 8f));
            float gap = scaleConfig.EvaluateLayoutPx(scaleConfig.elementGapEm * mult, 4f);
            if (TryGetComponent(out HorizontalOrVerticalLayoutGroup layoutGroup))
            {
                layoutGroup.padding = new RectOffset(pad, pad, pad, pad);
                layoutGroup.spacing = gap;
            }
            ApplyNineSliceIfEnabled();
        }

        private void ApplyMinHeight(float heightPx)
        {
            if (TryGetComponent(out LayoutElement le))
            {
                le.minHeight = heightPx;
                le.preferredHeight = heightPx;
            }
            else if (TryGetComponent(out RectTransform rt))
            {
                Vector2 sd = rt.sizeDelta;
                sd.y = heightPx;
                rt.sizeDelta = sd;
            }
        }

        private void ApplySquareSize(float sizePx, bool enforceLayout)
        {
            if (TryGetComponent(out LayoutElement le))
            {
                if (enforceLayout)
                {
                    le.minWidth = sizePx;
                    le.minHeight = sizePx;
                }
                le.preferredWidth = sizePx;
                le.preferredHeight = sizePx;
            }
            else if (TryGetComponent(out RectTransform rt))
            {
                rt.sizeDelta = new Vector2(sizePx, sizePx);
            }
        }

        private void ApplyNineSliceIfEnabled()
        {
            if (!scaleNineSlicePpu)
                return;

            if (TryGetComponent(out Image img) && img.type == Image.Type.Sliced)
                img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.5f, scaleConfig.LayoutScaleFactor);
        }
    }
}
