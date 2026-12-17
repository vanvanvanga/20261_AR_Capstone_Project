using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen Overall Progress dashboard matching Quiz top header:
    /// liquid-filled trophy card (0..100%), 3 mastery pillar cards (Conditions, Parts, Quiz),
    /// per-pillar Reset triggers, and Reset All Progress confirmation.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProgressView : MonoBehaviour
    {
        [Serializable]
        public sealed class PillarCardRefs
        {
            public TMP_Text titleLabel;
            public TMP_Text ratioLabel;
            public UIMaskedFillBar fillBar;
            public GameObject completedCheck;
            public UIButtonVisual resetButton;
        }

        [Header("Core & Top Bar")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private QuizScreenView quizView;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private UIButtonVisual celebratePreviewButton;

        [Header("Hero Liquid Trophy Card")]
        [SerializeField] private RectTransform liquidMaskRect;
        [SerializeField] private RectTransform liquidSurface;
        [SerializeField] private RawImage frontWave;
        [SerializeField] private RawImage backWave;
        [SerializeField] private TMP_Text overallPercentLabel;
        [SerializeField] private TMP_Text overallTitleLabel;
        [SerializeField] private TMP_Text milestonesCountLabel;

        [Header("Three Mastery Pillars")]
        [SerializeField] private PillarCardRefs conditionsPillar = new();
        [SerializeField] private PillarCardRefs partsPillar = new();
        [SerializeField] private PillarCardRefs quizPillar = new();
        [SerializeField] private UIButtonVisual resetAllButton;

        private Coroutine liquidCoroutine;
        private float currentFill;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            QuizScreenView quiz,
            GameObject screenRoot,
            TMP_Text headerTitle,
            UIButtonVisual celebrateBtn,
            RectTransform liquidMask,
            RectTransform liquidSurf,
            RawImage frontWaveImage,
            RawImage backWaveImage,
            TMP_Text overallPct,
            TMP_Text overallTitle,
            TMP_Text milestonesText,
            PillarCardRefs condPillar,
            PillarCardRefs partPillar,
            PillarCardRefs qPillar,
            UIButtonVisual resetAllBtn)
        {
            coordinator = hudCoordinator;
            quizView = quiz;
            root = screenRoot;
            titleLabel = headerTitle;
            celebratePreviewButton = celebrateBtn;
            liquidMaskRect = liquidMask;
            liquidSurface = liquidSurf;
            frontWave = frontWaveImage;
            backWave = backWaveImage;
            overallPercentLabel = overallPct;
            overallTitleLabel = overallTitle;
            milestonesCountLabel = milestonesText;
            conditionsPillar = condPillar;
            partsPillar = partPillar;
            quizPillar = qPillar;
            resetAllButton = resetAllBtn;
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
                if (coordinator.Progress != null)
                    coordinator.Progress.Changed += OnProgressChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            celebratePreviewButton?.Button?.onClick.AddListener(OnCelebrateClicked);
            conditionsPillar?.resetButton?.Button?.onClick.AddListener(() => ConfirmReset(ProgressPillar.Conditions));
            partsPillar?.resetButton?.Button?.onClick.AddListener(() => ConfirmReset(ProgressPillar.Parts));
            quizPillar?.resetButton?.Button?.onClick.AddListener(() => ConfirmReset(ProgressPillar.Quiz));
            resetAllButton?.Button?.onClick.AddListener(() => ConfirmReset(ProgressPillar.All));
        }

        private void OnDisable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged -= OnStateChanged;
                if (coordinator.Progress != null)
                    coordinator.Progress.Changed -= OnProgressChanged;
            }

            celebratePreviewButton?.Button?.onClick.RemoveListener(OnCelebrateClicked);
            conditionsPillar?.resetButton?.Button?.onClick.RemoveAllListeners();
            partsPillar?.resetButton?.Button?.onClick.RemoveAllListeners();
            quizPillar?.resetButton?.Button?.onClick.RemoveAllListeners();
            resetAllButton?.Button?.onClick.RemoveAllListeners();
        }

        private void OnCelebrateClicked() => coordinator?.TriggerPreviewCelebration();

        private void ConfirmReset(ProgressPillar pillar)
        {
            if (coordinator == null)
                return;

            UITextCatalog.ProgressText pText = coordinator.Text.progress;
            UITextCatalog.DialogsText dText = coordinator.Text.dialogs;
            string pillarName = pillar switch
            {
                ProgressPillar.Conditions => pText.pillarConditionsTitle,
                ProgressPillar.Parts => pText.pillarPartsTitle,
                ProgressPillar.Quiz => pText.pillarQuizTitle,
                _ => dText.resetAllLabel
            };

            coordinator.RequestConfirmation(new ConfirmDialogRequest
            {
                Title = UITextCatalog.SafeFormat(dText.resetPillarTitleFormat, pillarName),
                Body = dText.resetBody,
                ConfirmLabel = dText.resetConfirm,
                CancelLabel = dText.cancel,
                IsDestructive = true,
                OnConfirm = () => coordinator.ResetProgressPillar(pillar)
            });
        }

        private void OnProgressChanged()
        {
            if (root != null && root.activeSelf && coordinator != null)
                RefreshDashboard(coordinator.CurrentSnapshot, animateLiquid: true);
        }

        private bool wasVisible;

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool visible = snapshot.ActiveTab == AppTab.Progress && snapshot.SystemState == SystemSubState.None;
            if (visible != wasVisible)
            {
                if (visible)
                    riseFromBottomPending = true;
                wasVisible = visible;
            }
            UIScreenRouter.SetVisible(this, root, visible, ScreenTransition.Crossfade);

            if (visible)
                RefreshDashboard(snapshot, animateLiquid: true);
        }

        private void RefreshDashboard(PlantARHudSnapshot snapshot, bool animateLiquid)
        {
            if (coordinator == null)
                return;

            UITextCatalog.ProgressText pText = coordinator.Text.progress;
            PlayerProgressStore store = coordinator.Progress;

            if (titleLabel != null)
                titleLabel.text = pText.title;
            celebratePreviewButton?.SetLabel(pText.celebrateBtn);

            int condDone = snapshot.SavedResultCount;
            int condTotal = PlayerProgressStore.TotalConditionSlots;
            float condRatio = Mathf.Clamp01(condDone / (float)condTotal);

            int partsDone = store != null ? store.ExploredPartCount : snapshot.ExploredPartCount;
            int partsTotal = PlayerProgressStore.TotalPlantParts;
            float partsRatio = Mathf.Clamp01(partsDone / (float)partsTotal);

            int quizBestCorrect = store != null ? store.QuizBestCorrect : 0;
            int quizTotal = quizView != null ? quizView.TotalQuizQuestions : 8;
            float quizRatio = Mathf.Clamp01(quizBestCorrect / (float)Mathf.Max(1, quizTotal));

            float overall = (condRatio + partsRatio + quizRatio) / 3f;
            int overallPct = Mathf.RoundToInt(overall * 100f);

            int milestones = (condDone >= condTotal ? 1 : 0) +
                             (partsDone >= partsTotal ? 1 : 0) +
                             (quizBestCorrect >= quizTotal ? 1 : 0);

            if (overallTitleLabel != null)
                overallTitleLabel.text = pText.overallLabel;
            if (overallPercentLabel != null)
                overallPercentLabel.text = $"{overallPct}%";
            if (milestonesCountLabel != null)
            {
                milestonesCountLabel.text = milestones >= 3
                    ? pText.allMastered
                    : UITextCatalog.SafeFormat(pText.milestonesCountFormat, milestones);
            }

            BindPillar(conditionsPillar, pText.pillarConditionsTitle,
                UITextCatalog.SafeFormat(pText.ratioFormat, condDone, condTotal), condRatio, condDone >= condTotal, pText.resetConditions);
            BindPillar(partsPillar, pText.pillarPartsTitle,
                UITextCatalog.SafeFormat(pText.ratioFormat, partsDone, partsTotal), partsRatio, partsDone >= partsTotal, pText.resetParts);
            BindPillar(quizPillar, pText.pillarQuizTitle,
                UITextCatalog.SafeFormat(pText.ratioFormat, quizBestCorrect, quizTotal), quizRatio, quizBestCorrect >= quizTotal, pText.resetQuiz);

            bool anyProgress = condDone > 0 || partsDone > 0 || quizBestCorrect > 0 || (store != null && store.QuizConfirmedOnce);
            if (resetAllButton != null)
            {
                resetAllButton.SetLabel(pText.resetAll);
                resetAllButton.SetInteractable(anyProgress);
            }

            AnimateTrophyFill(overall, animateLiquid);
        }

        private static void BindPillar(PillarCardRefs pillar, string title, string ratioText, float ratio, bool completed, string resetLabel)
        {
            if (pillar == null)
                return;

            if (pillar.titleLabel != null)
                pillar.titleLabel.text = title;
            if (pillar.ratioLabel != null)
                pillar.ratioLabel.text = ratioText;
            pillar.fillBar?.SetProgress(ratio);
            if (pillar.completedCheck != null)
                pillar.completedCheck.SetActive(completed);
            if (pillar.resetButton != null)
                pillar.resetButton.SetLabel(resetLabel);
        }

        // ---- Liquid trophy: two counter-scrolling seamless wave layers + vertical rise ----
        private const float FrontWavePeriod = 2.6f;
        private const float BackWavePeriod = 3.8f;
        private const float RiseDuration = 0.72f;
        // Preview: translateY(68px -> fillY) inside a 74px viewBox => liquid starts ~8% up the vessel.
        private const float RiseStartFraction = 1f - 68f / 74f;
        private const float WaveBandHeight = 22f;
        private const int WaveTexWidth = 128;
        private const int WaveTexHeight = 32;

        private static Texture2D frontWaveTex;
        private static Texture2D backWaveTex;

        private float frontScroll;
        private float backScroll;
        private float currentFillY;
        private bool riseFromBottomPending = true;

        private static Texture2D BuildWaveTexture(float phase, float amplitude)
        {
            var tex = new Texture2D(WaveTexWidth, WaveTexHeight, TextureFormat.RGBA32, false)
            {
                name = "ProgressWave",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var px = new Color32[WaveTexWidth * WaveTexHeight];
            float mid = WaveTexHeight * 0.55f;
            for (int x = 0; x < WaveTexWidth; x++)
            {
                // Integer number of periods across the tile => perfectly seamless wrap.
                float u = x / (float)WaveTexWidth * Mathf.PI * 2f;
                float curve = mid + amplitude * Mathf.Sin(u + phase) + amplitude * 0.35f * Mathf.Sin(2f * u + phase * 1.7f);
                for (int y = 0; y < WaveTexHeight; y++)
                {
                    float a = Mathf.Clamp01(curve - y + 0.5f);
                    px[y * WaveTexWidth + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            return tex;
        }

        private void EnsureWaveTextures()
        {
            if (frontWaveTex == null)
                frontWaveTex = BuildWaveTexture(0f, 3.2f);
            if (backWaveTex == null)
                backWaveTex = BuildWaveTexture(2.1f, 3.8f);
            if (frontWave != null && frontWave.texture != frontWaveTex)
                frontWave.texture = frontWaveTex;
            if (backWave != null && backWave.texture != backWaveTex)
                backWave.texture = backWaveTex;
        }

        private float TrophyHeight => liquidMaskRect != null ? Mathf.Max(1f, liquidMaskRect.rect.height) : 148f;

        private void ApplyLiquidLevel(float fillY)
        {
            if (liquidSurface == null)
                return;

            float h = TrophyHeight;
            float fill01 = Mathf.Clamp01(fillY / h);
            float band = WaveBandHeight * (h / 148f);
            liquidSurface.sizeDelta = new Vector2(0f, h + band);
            // Crests hidden entirely at 0%; otherwise the water line sits mid-band.
            float crest = Mathf.Clamp01(fill01 * 20f);
            liquidSurface.anchoredPosition = new Vector2(0f, fillY - h - band * (1f - 0.5f * crest));
            currentFillY = fillY;
        }

        private void Update()
        {
            if (liquidSurface == null || root == null || !root.activeInHierarchy)
                return;

            float dt = Time.unscaledDeltaTime;
            frontScroll = Mathf.Repeat(frontScroll + dt / FrontWavePeriod, 1f);
            backScroll = Mathf.Repeat(backScroll - dt / BackWavePeriod, 1f);
            if (frontWave != null)
                frontWave.uvRect = new Rect(frontScroll, 0f, 1.5f, 1f);
            if (backWave != null)
                backWave.uvRect = new Rect(backScroll, 0f, 1.5f, 1f);
        }

        private void AnimateTrophyFill(float targetFill, bool animate)
        {
            if (liquidSurface == null)
                return;

            EnsureWaveTextures();
            float h = TrophyHeight;
            float targetY = Mathf.Clamp01(targetFill) * h;
            currentFill = targetFill;

            if (!animate || !Application.isPlaying || !isActiveAndEnabled)
            {
                ApplyLiquidLevel(targetY);
                return;
            }

            float fromY = currentFillY;
            if (riseFromBottomPending)
            {
                riseFromBottomPending = false;
                fromY = Mathf.Min(RiseStartFraction * h, targetY);
            }

            if (liquidCoroutine != null)
                StopCoroutine(liquidCoroutine);
            liquidCoroutine = StartCoroutine(LiquidFillRoutine(fromY, targetY, RiseDuration));
        }

        private IEnumerator LiquidFillRoutine(float fromY, float toY, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                ApplyLiquidLevel(Mathf.Lerp(fromY, toY, eased));
                yield return null;
            }
            ApplyLiquidLevel(toY);
            liquidCoroutine = null;
        }
    }
}
