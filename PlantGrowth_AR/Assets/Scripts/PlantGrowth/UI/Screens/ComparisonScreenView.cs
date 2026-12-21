using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen Comparison (View 7): Condition Card A (Sienna) vs B (Slate-Blue) topped with 148×148 filled leaf
    /// heroes, MetricsComparisonCard grouped vertical bar chart with behind-bar dashed gridlines, and full-box tactile
    /// TakeawaySpoilerCard interpolating full "Water + Light" condition names on reveal.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ComparisonScreenView : MonoBehaviour
    {
        public const int MetricCount = 4;
        public const float MaxBarHeightPx = 302f;
        public const float MinNonZeroBarHeightPx = 22f;
        public const float ZeroStubBarHeightPx = 12f;

        [Serializable]
        public sealed class ConditionCardRefs
        {
            public RectTransform cardRect;
            public CanvasGroup cardGroup;
            public Image leafHero;
            public Image pillBg;
            public Image pillBorder;
            public TMP_Text codeLabel;
            public Image waterIcon;
            public TMP_Text waterText;
            public Image lightIcon;
            public TMP_Text lightText;
        }

        [Serializable]
        public sealed class MetricBarRefs
        {
            public RectTransform barARect;
            public Image barAImage;
            public TMP_Text valALabel;
            public CanvasGroup valAGroup;
            public RectTransform barBRect;
            public Image barBImage;
            public TMP_Text valBLabel;
            public CanvasGroup valBGroup;
            public TMP_Text metricNameLabel;
            public TMP_Text metricUnitLabel;
        }

        [Header("Core & Top Bar")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private UIButtonVisual backButton;
        [SerializeField] private TMP_Text titleLabel;

        [Header("Condition Summary Cards")]
        [SerializeField] private ConditionCardRefs cardA;
        [SerializeField] private ConditionCardRefs cardB;

        [Header("Metrics Chart Card")]
        [SerializeField] private RectTransform chartCardRect;
        [SerializeField] private CanvasGroup chartCardGroup;
        [SerializeField] private TMP_Text metricsTitleLabel;
        [SerializeField] private Image legendSwatchA;
        [SerializeField] private TMP_Text legendCodeA;
        [SerializeField] private Image legendSwatchB;
        [SerializeField] private TMP_Text legendCodeB;
        [SerializeField] private MetricBarRefs[] metrics = new MetricBarRefs[MetricCount];

        [Header("Takeaway Spoiler Card (Wrapper Separated from Tactile Button)")]
        [SerializeField] private RectTransform takeawayRevealWrap;
        [SerializeField] private CanvasGroup takeawayRevealGroup;
        [SerializeField] private UIButtonVisual takeawayButton;
        [SerializeField] private GameObject takeawayDashedBorder;
        [SerializeField] private GameObject takeawaySolidBorder;
        [SerializeField] private TMP_Text takeawayTitleLabel;
        [SerializeField] private GameObject hideIndicatorRoot;
        [SerializeField] private TMP_Text hideIndicatorLabel;
        [SerializeField] private GameObject spoilerHiddenRoot;
        [SerializeField] private TMP_Text spoilerBlurPreviewLabel;
        [SerializeField] private TMP_Text spoilerCtaLabel;
        [SerializeField] private GameObject spoilerRevealedRoot;
        [SerializeField] private TMP_Text revealedBodyLabel;

        private readonly List<Coroutine> introCoroutines = new(24);
        private bool wasOpen;
        private bool takeawayRevealed;
        private ExperimentResult currentA;
        private ExperimentResult currentB;

        public bool IsTakeawayRevealed => takeawayRevealed;
        public Button BackButton => backButton != null ? backButton.Button : null;
        public Button TakeawayButton => takeawayButton != null ? takeawayButton.Button : null;
        public string RevealedBodyText => revealedBodyLabel != null ? revealedBodyLabel.text : string.Empty;

        public void WireCore(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            ScrollRect bodyScroll,
            UIButtonVisual backBtn,
            TMP_Text headerTitle)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            scrollRect = bodyScroll;
            backButton = backBtn;
            titleLabel = headerTitle;
        }

        public void WireCardsAndChart(
            ConditionCardRefs a, ConditionCardRefs b,
            RectTransform chartRect, CanvasGroup chartGroup, TMP_Text metricsTitle,
            Image swatchA, TMP_Text codeA, Image swatchB, TMP_Text codeB,
            MetricBarRefs[] metricBars)
        {
            cardA = a;
            cardB = b;
            chartCardRect = chartRect;
            chartCardGroup = chartGroup;
            metricsTitleLabel = metricsTitle;
            legendSwatchA = swatchA;
            legendCodeA = codeA;
            legendSwatchB = swatchB;
            legendCodeB = codeB;
            metrics = metricBars ?? new MetricBarRefs[MetricCount];
        }

        public void WireTakeaway(
            RectTransform revealWrap, CanvasGroup revealGroup,
            UIButtonVisual cardButton, GameObject dashedBorder, GameObject solidBorder,
            TMP_Text heading, GameObject hideRoot, TMP_Text hideLabel,
            GameObject hiddenRoot, TMP_Text blurPreview, TMP_Text ctaLabel,
            GameObject revealedRoot, TMP_Text revealedBody)
        {
            takeawayRevealWrap = revealWrap;
            takeawayRevealGroup = revealGroup;
            takeawayButton = cardButton;
            takeawayDashedBorder = dashedBorder;
            takeawaySolidBorder = solidBorder;
            takeawayTitleLabel = heading;
            hideIndicatorRoot = hideRoot;
            hideIndicatorLabel = hideLabel;
            spoilerHiddenRoot = hiddenRoot;
            spoilerBlurPreviewLabel = blurPreview;
            spoilerCtaLabel = ctaLabel;
            spoilerRevealedRoot = revealedRoot;
            revealedBodyLabel = revealedBody;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        public void SetTakeawayRevealedImmediate(bool revealed)
        {
            takeawayRevealed = revealed;
            ApplyTakeawayVisuals();
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            backButton?.Button?.onClick.AddListener(OnBackClicked);
            takeawayButton?.Button?.onClick.AddListener(OnTakeawayClicked);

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
            takeawayButton?.Button?.onClick.RemoveListener(OnTakeawayClicked);
            CancelIntroAnimations();
            wasOpen = false;
        }

        private void OnBackClicked()
        {
            coordinator?.OpenSheet(HudSheet.Gallery);
        }

        private void OnTakeawayClicked()
        {
            takeawayRevealed = !takeawayRevealed;
            ApplyTakeawayVisuals();
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.ARLab &&
                        snapshot.ActiveSheet == HudSheet.Compare &&
                        !snapshot.ShowBlockingSystemScrim;

            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.SlideInRight : ScreenTransition.SlideOutRight);

            if (!open)
            {
                CancelIntroAnimations();
                wasOpen = false;
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
            {
                takeawayRevealed = false;
                BindComparisonData();
                ResetScrollToTop();
                RunIntroAnimations();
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

        private void BindComparisonData()
        {
            if (coordinator == null)
                return;

            UITextCatalog.ComparisonText c = coordinator.Text.comparison;
            UITheme theme = coordinator.Theme;
            if (titleLabel != null) titleLabel.text = c.title;
            if (metricsTitleLabel != null) metricsTitleLabel.text = c.metricsTitle;
            if (takeawayTitleLabel != null) takeawayTitleLabel.text = c.takeawayTitle;
            if (hideIndicatorLabel != null) hideIndicatorLabel.text = c.hide;
            if (spoilerCtaLabel != null) spoilerCtaLabel.text = c.tapToReveal;

            if (!coordinator.TryGetComparisonPair(out currentA, out currentB))
            {
                currentA = null;
                currentB = null;
                return;
            }

            Color colA = theme != null ? (Color)theme.sienna : new Color32(184, 83, 30, 255);
            Color tintA = theme != null ? (Color)theme.siennaTint : new Color32(255, 245, 236, 255);
            Color colB = theme != null ? (Color)theme.slateBlue : new Color32(43, 122, 158, 255);
            Color tintB = theme != null ? (Color)theme.slateBlueTint : new Color32(224, 241, 248, 255);

            BindConditionCard(cardA, currentA, colA, tintA, c, theme);
            BindConditionCard(cardB, currentB, colB, tintB, c, theme);

            if (legendSwatchA != null) legendSwatchA.color = colA;
            if (legendCodeA != null) { legendCodeA.text = currentA.ShortCode; legendCodeA.color = colA; }
            if (legendSwatchB != null) legendSwatchB.color = colB;
            if (legendCodeB != null) { legendCodeB.text = currentB.ShortCode; legendCodeB.color = colB; }

            float maxRoot = Mathf.Max(currentA.PrimaryRootMm, currentB.PrimaryRootMm, 1f);
            float maxStem = Mathf.Max(currentA.HypocotylMm, currentB.HypocotylMm, 1f);
            float aGrowth = Mathf.Clamp01(currentA.GrowthProgress) * 100f;
            float bGrowth = Mathf.Clamp01(currentB.GrowthProgress) * 100f;
            float aOpen = currentA.CotyledonOpeningPercent ?? 0f;
            float bOpen = currentB.CotyledonOpeningPercent ?? 0f;

            var rows = new (string name, string unit, string av, string bv, float ap, float bp)[]
            {
                (c.metricGrowth, c.metricGrowthUnit, $"{Mathf.RoundToInt(aGrowth)}", $"{Mathf.RoundToInt(bGrowth)}", aGrowth, bGrowth),
                (c.metricRoot, c.metricRootUnit, $"{currentA.PrimaryRootMm:0.0}", $"{currentB.PrimaryRootMm:0.0}", (currentA.PrimaryRootMm / maxRoot) * 100f, (currentB.PrimaryRootMm / maxRoot) * 100f),
                (c.metricStem, c.metricStemUnit, $"{currentA.HypocotylMm:0.0}", $"{currentB.HypocotylMm:0.0}", (currentA.HypocotylMm / maxStem) * 100f, (currentB.HypocotylMm / maxStem) * 100f),
                (c.metricOpen, c.metricOpenUnit, $"{Mathf.RoundToInt(aOpen)}", $"{Mathf.RoundToInt(bOpen)}", aOpen, bOpen)
            };

            Color zeroCol = theme != null ? (Color)theme.sandstone : new Color32(227, 214, 198, 255);
            for (int i = 0; i < metrics.Length && i < rows.Length; i++)
            {
                MetricBarRefs m = metrics[i];
                if (m == null) continue;
                var data = rows[i];

                if (m.metricNameLabel != null) m.metricNameLabel.text = data.name;
                if (m.metricUnitLabel != null) m.metricUnitLabel.text = data.unit;

                SetBarGeometry(m.barARect, m.barAImage, data.ap, colA, zeroCol);
                SetBarGeometry(m.barBRect, m.barBImage, data.bp, colB, zeroCol);

                if (m.valALabel != null) { m.valALabel.text = data.av; m.valALabel.color = colA; }
                if (m.valBLabel != null) { m.valBLabel.text = data.bv; m.valBLabel.color = colB; }
            }

            ApplyTakeawayVisuals();
        }

        private static void SetBarGeometry(RectTransform barRect, Image barImg, float percent, Color activeCol, Color zeroCol)
        {
            float clamped = Mathf.Clamp(percent, 0f, 100f);
            float h = clamped > 0.01f
                ? Mathf.Max(MinNonZeroBarHeightPx, (clamped / 100f) * MaxBarHeightPx)
                : ZeroStubBarHeightPx;

            if (barRect != null)
            {
                barRect.pivot = new Vector2(0.5f, 0f);
                Vector2 sd = barRect.sizeDelta;
                sd.y = Mathf.Round(h);
                barRect.sizeDelta = sd;
            }
            if (barImg != null)
                barImg.color = clamped > 0.01f ? activeCol : zeroCol;
        }

        private static void BindConditionCard(
            ConditionCardRefs card, ExperimentResult res, Color accent, Color tint,
            UITextCatalog.ComparisonText c, UITheme theme)
        {
            if (card == null || res == null) return;

            if (card.pillBg != null) card.pillBg.color = tint;
            if (card.pillBorder != null) card.pillBorder.color = accent;
            if (card.codeLabel != null) { card.codeLabel.text = res.ShortCode; card.codeLabel.color = accent; }

            if (card.leafHero != null && theme != null)
                card.leafHero.color = ResolveLeafHeroColor(res, theme);

            if (card.waterText != null)
            {
                card.waterText.text = res.Water switch
                {
                    WaterCondition.NoWater => c.waterNoWater,
                    WaterCondition.ExcessWater => c.waterExcess,
                    _ => c.waterAdequate
                };
            }
            if (card.lightText != null)
                card.lightText.text = res.Light == LightCondition.NoLight ? c.lightNoLight : c.lightAdequate;

            if (theme != null)
            {
                if (card.waterIcon != null)
                {
                    card.waterIcon.sprite = res.Water switch
                    {
                        WaterCondition.NoWater => theme.iconWaterOff,
                        WaterCondition.ExcessWater => theme.iconWaterExcess,
                        _ => theme.iconWaterDrop
                    };
                    card.waterIcon.color = res.Water switch
                    {
                        WaterCondition.NoWater => theme.umber,
                        WaterCondition.ExcessWater => theme.slateBlueDark,
                        _ => theme.slateBlue
                    };
                }
                if (card.lightIcon != null)
                {
                    card.lightIcon.sprite = res.Light == LightCondition.NoLight ? theme.iconMoon : theme.iconSun;
                    card.lightIcon.color = res.Light == LightCondition.NoLight ? theme.umber : theme.honeyGold;
                }
            }
        }

        private static Color ResolveLeafHeroColor(ExperimentResult res, UITheme theme)
        {
            if (!res.CotyledonColor.HasValue)
                return theme.sandstone;
            return res.Light == LightCondition.NoLight ? (Color)theme.leafPale : (Color)theme.moss;
        }

        private void ApplyTakeawayVisuals()
        {
            if (takeawayDashedBorder != null) takeawayDashedBorder.SetActive(!takeawayRevealed);
            if (takeawaySolidBorder != null) takeawaySolidBorder.SetActive(takeawayRevealed);
            if (hideIndicatorRoot != null) hideIndicatorRoot.SetActive(takeawayRevealed);
            if (spoilerHiddenRoot != null) spoilerHiddenRoot.SetActive(!takeawayRevealed);
            if (spoilerRevealedRoot != null) spoilerRevealedRoot.SetActive(takeawayRevealed);

            if (coordinator == null || currentA == null || currentB == null)
                return;

            string fullA = $"{currentA.WaterLabel} + {currentA.LightLabel}";
            string fullB = $"{currentB.WaterLabel} + {currentB.LightLabel}";
            string fmt = coordinator.Text.comparison.takeawayBodyFormat;

            if (revealedBodyLabel != null)
                revealedBodyLabel.text = UITextCatalog.SafeFormat(fmt, $"<b>{currentA.ShortCode}</b>", fullA, $"<b>{currentB.ShortCode}</b>", fullB);
        }

        private void RunIntroAnimations()
        {
            CancelIntroAnimations();
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                SnapIntroRest();
                return;
            }

            if (cardA != null && cardA.cardRect != null && cardA.cardGroup != null)
                Add(UITransitionHelper.FadeSlideUp(this, cardA.cardRect, cardA.cardGroup, 58f, 0.96f, 0.52f, 0.18f));
            if (cardB != null && cardB.cardRect != null && cardB.cardGroup != null)
                Add(UITransitionHelper.FadeSlideUp(this, cardB.cardRect, cardB.cardGroup, 58f, 0.96f, 0.52f, 0.38f));
            if (chartCardRect != null && chartCardGroup != null)
                Add(UITransitionHelper.FadeSlideUp(this, chartCardRect, chartCardGroup, 58f, 0.96f, 0.52f, 0.60f));

            if (metrics != null)
            {
                for (int i = 0; i < metrics.Length; i++)
                {
                    MetricBarRefs m = metrics[i];
                    if (m == null) continue;
                    float barDelayA = 0.86f + i * 0.14f;
                    float barDelayB = 0.94f + i * 0.14f;
                    float valDelayA = 1.18f + i * 0.14f;
                    float valDelayB = 1.26f + i * 0.14f;

                    if (m.barARect != null) Add(UITransitionHelper.ScaleYFromZero(this, m.barARect, 0.64f, barDelayA));
                    if (m.barBRect != null) Add(UITransitionHelper.ScaleYFromZero(this, m.barBRect, 0.64f, barDelayB));
                    if (m.valALabel != null && m.valAGroup != null)
                        Add(UITransitionHelper.FadeSlideUp(this, m.valALabel.rectTransform, m.valAGroup, 22f, 1f, 0.30f, valDelayA));
                    if (m.valBLabel != null && m.valBGroup != null)
                        Add(UITransitionHelper.FadeSlideUp(this, m.valBLabel.rectTransform, m.valBGroup, 22f, 1f, 0.30f, valDelayB));
                }
            }

            if (takeawayRevealWrap != null && takeawayRevealGroup != null)
                Add(UITransitionHelper.FadeSlideUp(this, takeawayRevealWrap, takeawayRevealGroup, 58f, 0.96f, 0.52f, 1.48f));
        }

        private void Add(Coroutine c)
        {
            if (c != null) introCoroutines.Add(c);
        }

        private void SnapIntroRest()
        {
            if (cardA != null) { if (cardA.cardGroup != null) cardA.cardGroup.alpha = 1f; if (cardA.cardRect != null) cardA.cardRect.localScale = Vector3.one; }
            if (cardB != null) { if (cardB.cardGroup != null) cardB.cardGroup.alpha = 1f; if (cardB.cardRect != null) cardB.cardRect.localScale = Vector3.one; }
            if (chartCardGroup != null) chartCardGroup.alpha = 1f;
            if (chartCardRect != null) chartCardRect.localScale = Vector3.one;
            if (metrics != null)
            {
                for (int i = 0; i < metrics.Length; i++)
                {
                    MetricBarRefs m = metrics[i];
                    if (m == null) continue;
                    if (m.barARect != null) m.barARect.localScale = Vector3.one;
                    if (m.barBRect != null) m.barBRect.localScale = Vector3.one;
                    if (m.valAGroup != null) m.valAGroup.alpha = 1f;
                    if (m.valBGroup != null) m.valBGroup.alpha = 1f;
                }
            }
            if (takeawayRevealGroup != null) takeawayRevealGroup.alpha = 1f;
            if (takeawayRevealWrap != null) takeawayRevealWrap.localScale = Vector3.one;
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
    }
}