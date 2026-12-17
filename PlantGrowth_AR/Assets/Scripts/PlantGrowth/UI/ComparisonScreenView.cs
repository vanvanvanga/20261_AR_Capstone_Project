using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Side-by-side Condition Comparison screen with Sienna (#B8531E) vs Slate-Blue (#2B7A9E) accents,
    /// centered large filled leaf hero icons, bold condition short codes, rising animated metrics bar chart,
    /// and a full-box tactile Takeaway Conclusion spoiler card.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ComparisonScreenView : MonoBehaviour
    {
        [Serializable]
        public sealed class ConditionCardRefs
        {
            public RectTransform rect;
            public CanvasGroup group;
            public Image border;
            public Image leafHeroIcon;
            public Image codePillBg;
            public TMP_Text codeLabel;
            public Image waterIcon;
            public TMP_Text waterText;
            public Image lightIcon;
            public TMP_Text lightText;
        }

        [Serializable]
        public sealed class MetricRowRefs
        {
            public TMP_Text metricLabel;
            public RectTransform barARect;
            public TMP_Text valueALabel;
            public RectTransform barBRect;
            public TMP_Text valueBLabel;
        }

        [Header("Core & Navigation")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GalleryView galleryView;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform headerRect;
        [SerializeField] private CanvasGroup headerGroup;
        [SerializeField] private UIButtonVisual backButton;
        [SerializeField] private TMP_Text titleLabel;

        [Header("Condition Cards")]
        [SerializeField] private ConditionCardRefs cardA = new();
        [SerializeField] private ConditionCardRefs cardB = new();

        [Header("Metrics Comparison Chart")]
        [SerializeField] private RectTransform metricsCardRect;
        [SerializeField] private CanvasGroup metricsCardGroup;
        [SerializeField] private TMP_Text metricsTitleLabel;
        [SerializeField] private Image legendSwatchA;
        [SerializeField] private TMP_Text legendLabelA;
        [SerializeField] private Image legendSwatchB;
        [SerializeField] private TMP_Text legendLabelB;
        [SerializeField] private float maxBarHeightPx = 180f;
        [SerializeField] private MetricRowRefs[] metricRows = new MetricRowRefs[4];

        [Header("Takeaway Spoiler Card")]
        [SerializeField] private RectTransform takeawayCardRect;
        [SerializeField] private CanvasGroup takeawayCardGroup;
        [SerializeField] private UIButtonVisual takeawaySpoilerButton;
        [SerializeField] private TMP_Text takeawayTitleLabel;
        [SerializeField] private Image takeawayEyeIcon;
        [SerializeField] private GameObject spoilerCoverGroup;
        [SerializeField] private TMP_Text tapToRevealLabel;
        [SerializeField] private GameObject revealedBodyGroup;
        [SerializeField] private TMP_Text takeawayBodyLabel;

        private bool takeawayRevealed;
        private bool wasOpen;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GalleryView gallery,
            GameObject screenRoot,
            RectTransform headerR,
            CanvasGroup headerG,
            UIButtonVisual backBtn,
            TMP_Text headerTitle,
            ConditionCardRefs aCard,
            ConditionCardRefs bCard,
            RectTransform metricsR,
            CanvasGroup metricsG,
            TMP_Text metricsTitle,
            Image swatchA,
            TMP_Text legA,
            Image swatchB,
            TMP_Text legB,
            MetricRowRefs[] rows,
            RectTransform takeawayR,
            CanvasGroup takeawayG,
            UIButtonVisual takeawayBtn,
            TMP_Text takeawayTitle,
            Image eyeIcon,
            GameObject coverGroup,
            TMP_Text tapRevealText,
            GameObject bodyGroup,
            TMP_Text bodyText)
        {
            coordinator = hudCoordinator;
            galleryView = gallery;
            root = screenRoot;
            headerRect = headerR;
            headerGroup = headerG;
            backButton = backBtn;
            titleLabel = headerTitle;
            cardA = aCard;
            cardB = bCard;
            metricsCardRect = metricsR;
            metricsCardGroup = metricsG;
            metricsTitleLabel = metricsTitle;
            legendSwatchA = swatchA;
            legendLabelA = legA;
            legendSwatchB = swatchB;
            legendLabelB = legB;
            metricRows = rows ?? new MetricRowRefs[4];
            takeawayCardRect = takeawayR;
            takeawayCardGroup = takeawayG;
            takeawaySpoilerButton = takeawayBtn;
            takeawayTitleLabel = takeawayTitle;
            takeawayEyeIcon = eyeIcon;
            spoilerCoverGroup = coverGroup;
            tapToRevealLabel = tapRevealText;
            revealedBodyGroup = bodyGroup;
            takeawayBodyLabel = bodyText;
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

            backButton?.Button?.onClick.AddListener(OnBackToGallery);
            takeawaySpoilerButton?.Button?.onClick.AddListener(ToggleTakeaway);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backButton?.Button?.onClick.RemoveListener(OnBackToGallery);
            takeawaySpoilerButton?.Button?.onClick.RemoveListener(ToggleTakeaway);
        }

        private void OnBackToGallery() => coordinator?.OpenSheet(HudSheet.Gallery);

        private void ToggleTakeaway()
        {
            takeawayRevealed = !takeawayRevealed;
            ApplyTakeawayVisual();
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.ARLab && snapshot.ActiveSheet == HudSheet.Compare;
            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.SlideInRight : ScreenTransition.SlideOutRight);

            if (!open)
            {
                wasOpen = false;
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
                takeawayRevealed = false;

            RenderComparison(animateEntrance: justOpened);
        }

        private void RenderComparison(bool animateEntrance)
        {
            if (coordinator == null)
                return;

            ExperimentResult a = galleryView != null ? galleryView.SelectedResultA : null;
            ExperimentResult b = galleryView != null ? galleryView.SelectedResultB : null;
            IReadOnlyList<ExperimentResult> results = coordinator.ResultsManager?.Results;
            if ((a == null || b == null) && results != null && results.Count >= 2)
            {
                a ??= results[0];
                b ??= results[1];
            }

            if (a == null || b == null)
            {
                coordinator.OpenSheet(HudSheet.Gallery);
                return;
            }

            UITextCatalog.ComparisonText c = coordinator.Text.comparison;
            UITheme theme = coordinator.Theme;
            Color colA = theme != null ? (Color)theme.sienna : new Color32(184, 83, 30, 255);
            Color colB = theme != null ? (Color)theme.slateBlue : new Color32(43, 122, 158, 255);

            if (titleLabel != null)
                titleLabel.text = c.title;
            if (metricsTitleLabel != null)
                metricsTitleLabel.text = c.metricsTitle;

            BindConditionCard(cardA, a, colA, c, theme);
            BindConditionCard(cardB, b, colB, c, theme);

            if (legendSwatchA != null)
                legendSwatchA.color = colA;
            if (legendLabelA != null)
            {
                legendLabelA.text = a.ShortCode;
                legendLabelA.color = colA;
            }
            if (legendSwatchB != null)
                legendSwatchB.color = colB;
            if (legendLabelB != null)
            {
                legendLabelB.text = b.ShortCode;
                legendLabelB.color = colB;
            }

            RenderBars(a, b, c, animateEntrance);

            if (takeawayTitleLabel != null)
                takeawayTitleLabel.text = c.takeawayTitle;
            if (tapToRevealLabel != null)
                tapToRevealLabel.text = c.tapToReveal;
            if (takeawayBodyLabel != null)
            {
                takeawayBodyLabel.text = UITextCatalog.SafeFormat(
                    c.takeawayBodyFormat,
                    a.ShortCode, FormatFullConditionLabel(a, c),
                    b.ShortCode, FormatFullConditionLabel(b, c));
            }
            ApplyTakeawayVisual();

            if (animateEntrance)
            {
                UITransitionHelper.FadeSlideUp(this, headerRect, headerGroup, 24f, 0.98f, 0.36f, 0.04f);
                UITransitionHelper.FadeSlideUp(this, cardA?.rect, cardA?.group, 58f, 0.96f, 0.52f, 0.18f);
                UITransitionHelper.FadeSlideUp(this, cardB?.rect, cardB?.group, 58f, 0.96f, 0.52f, 0.38f);
                UITransitionHelper.FadeSlideUp(this, metricsCardRect, metricsCardGroup, 58f, 0.96f, 0.52f, 0.60f);
                UITransitionHelper.FadeSlideUp(this, takeawayCardRect, takeawayCardGroup, 58f, 0.96f, 0.52f, 1.48f);
            }
        }

        private static string FormatFullConditionLabel(ExperimentResult r, UITextCatalog.ComparisonText c)
        {
            if (r == null || c == null)
                return string.Empty;

            string waterLabel = r.Water switch
            {
                WaterCondition.NoWater => c.waterNoWater,
                WaterCondition.ExcessWater => $"{c.waterExcess} Water",
                _ => $"{c.waterAdequate} Water"
            };
            string lightLabel = r.Light == LightCondition.NoLight
                ? c.lightNoLight
                : $"{c.lightAdequate} Light";
            return $"{waterLabel} + {lightLabel}";
        }

        private void BindConditionCard(
            ConditionCardRefs card,
            ExperimentResult r,
            Color accentColor,
            UITextCatalog.ComparisonText c,
            UITheme theme)
        {
            if (card == null)
                return;

            if (card.leafHeroIcon != null && theme != null)
            {
                card.leafHeroIcon.sprite = theme.iconLeafHeroFilled;
                card.leafHeroIcon.color = GalleryView.ResolveBotanicalLeafColor(r, theme);
            }

            if (card.border != null)
                card.border.color = accentColor;
            if (card.codePillBg != null)
                card.codePillBg.color = new Color(accentColor.r, accentColor.g, accentColor.b, 0.14f);
            if (card.codeLabel != null)
            {
                card.codeLabel.text = r.ShortCode;
                card.codeLabel.color = accentColor;
            }

            if (card.waterText != null)
            {
                card.waterText.text = r.Water switch
                {
                    WaterCondition.NoWater => c.waterNoWater,
                    WaterCondition.ExcessWater => c.waterExcess,
                    _ => c.waterAdequate
                };
            }
            if (card.lightText != null)
            {
                card.lightText.text = r.Light == LightCondition.NoLight ? c.lightNoLight : c.lightAdequate;
            }

            if (theme == null)
                return;

            if (card.waterIcon != null)
            {
                card.waterIcon.sprite = r.Water switch
                {
                    WaterCondition.NoWater => theme.iconWaterOff,
                    WaterCondition.ExcessWater => theme.iconWaterExcess,
                    _ => theme.iconWaterDrop
                };
                card.waterIcon.color = r.Water switch
                {
                    WaterCondition.NoWater => theme.taupe,
                    WaterCondition.ExcessWater => theme.slateBlueDark,
                    _ => theme.slateBlue
                };
            }

            if (card.lightIcon != null)
            {
                card.lightIcon.sprite = r.Light == LightCondition.NoLight ? theme.iconMoon : theme.iconSun;
                card.lightIcon.color = r.Light == LightCondition.NoLight ? theme.umber : theme.honeyGold;
            }
        }

        private void RenderBars(ExperimentResult a, ExperimentResult b, UITextCatalog.ComparisonText c, bool animate)
        {
            float maxRoot = Mathf.Max(20f, Mathf.Max(a.PrimaryRootMm, b.PrimaryRootMm));
            float maxStem = Mathf.Max(20f, Mathf.Max(a.HypocotylMm, b.HypocotylMm));
            float openA = a.CotyledonOpeningPercent ?? 0f;
            float openB = b.CotyledonOpeningPercent ?? 0f;
            float growthA = Mathf.Clamp01(a.GrowthProgress) * 100f;
            float growthB = Mathf.Clamp01(b.GrowthProgress) * 100f;

            SetBarPair(0, $"{c.metricGrowth}\n{c.metricGrowthUnit}", growthA / 100f, $"{Mathf.RoundToInt(growthA)}%",
                growthB / 100f, $"{Mathf.RoundToInt(growthB)}%", animate);
            SetBarPair(1, $"{c.metricRoot}\n{c.metricRootUnit}", a.PrimaryRootMm / maxRoot, $"{Mathf.RoundToInt(a.PrimaryRootMm)}",
                b.PrimaryRootMm / maxRoot, $"{Mathf.RoundToInt(b.PrimaryRootMm)}", animate);
            SetBarPair(2, $"{c.metricStem}\n{c.metricStemUnit}", a.HypocotylMm / maxStem, $"{Mathf.RoundToInt(a.HypocotylMm)}",
                b.HypocotylMm / maxStem, $"{Mathf.RoundToInt(b.HypocotylMm)}", animate);
            SetBarPair(3, $"{c.metricOpen}\n{c.metricOpenUnit}", openA / 100f, $"{Mathf.RoundToInt(openA)}%",
                openB / 100f, $"{Mathf.RoundToInt(openB)}%", animate);
        }

        private void SetBarPair(int index, string label, float ratioA, string textA, float ratioB, string textB, bool animate)
        {
            if (metricRows == null || index < 0 || index >= metricRows.Length)
                return;

            MetricRowRefs row = metricRows[index];
            if (row == null)
                return;

            if (row.metricLabel != null)
                row.metricLabel.text = label;
            if (row.valueALabel != null)
                row.valueALabel.text = textA;
            if (row.valueBLabel != null)
                row.valueBLabel.text = textB;

            ApplyBarRect(row.barARect, ratioA, animate, 0.86f + index * 0.14f);
            ApplyBarRect(row.barBRect, ratioB, animate, 0.94f + index * 0.14f);
            ApplyBarValueFade(row.valueALabel, animate, 1.18f + index * 0.14f);
            ApplyBarValueFade(row.valueBLabel, animate, 1.26f + index * 0.14f);
        }

        private void ApplyBarValueFade(TMP_Text label, bool animate, float delay)
        {
            if (label == null)
                return;

            CanvasGroup cg = UITransitionHelper.EnsureCanvasGroup(label.gameObject);
            if (animate)
            {
                UITransitionHelper.FadeSlideUp(this, label.rectTransform, cg, 22f, 1f, 0.30f, delay);
            }
            else
            {
                cg.alpha = 1f;
                label.rectTransform.localScale = Vector3.one;
            }
        }

        private void ApplyBarRect(RectTransform barRect, float ratio01, bool animate, float delay)
        {
            if (barRect == null)
                return;

            float targetH = Mathf.Max(8f, Mathf.Clamp01(ratio01) * maxBarHeightPx);
            Vector2 sd = barRect.sizeDelta;
            sd.y = targetH;
            barRect.sizeDelta = sd;

            if (animate)
                UITransitionHelper.ScaleYFromZero(this, barRect, 0.64f, delay);
            else
                barRect.localScale = Vector3.one;
        }

        private void ApplyTakeawayVisual()
        {
            if (spoilerCoverGroup != null)
                spoilerCoverGroup.SetActive(!takeawayRevealed);
            if (revealedBodyGroup != null)
                revealedBodyGroup.SetActive(takeawayRevealed);

            if (takeawayEyeIcon != null && coordinator?.Theme != null)
            {
                takeawayEyeIcon.sprite = takeawayRevealed ? coordinator.Theme.iconEyeOff : coordinator.Theme.iconEye;
            }
        }
    }
}
