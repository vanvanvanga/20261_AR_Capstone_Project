using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full 5-state Quiz flow (Views 8–12) under one persistent "Mung Bean Quiz" Parchment header:
    /// Confirm, Review, Playing (2×2 sticker tiles + slide-up Feedback Drawer), OutOfLives, and Summary.
    /// Automatically hides BottomTabBar strictly while QuizStage == Playing and cancels all timers/audio cleanly.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuizScreenView : MonoBehaviour
    {
        public const int MaxLives = 3;
        public const float MasteryCelebrationDelaySec = 2.35f;
        public const float ScoreRollDelaySec = 1.16f;
        public const float ScoreRollDurationSec = 0.58f;

        [Serializable]
        private sealed class QuizQuestionBank
        {
            public string title;
            public QuizQuestionItem[] questions;
        }

        [Serializable]
        private sealed class QuizQuestionItem
        {
            public string question;
            public string[] options;
            public int answer;
            public string explanation;
        }

        private sealed class PreparedQuestion
        {
            public string question;
            public string[] options;
            public int correctIndex;
            public string explanation;
        }

        [Serializable]
        public sealed class OptionTileRefs
        {
            public RectTransform revealWrap;
            public CanvasGroup revealGroup;
            public UIButtonVisual buttonVisual;
            public Image fillImage;
            public Image borderImage;
            public Image lipImage;
            public TMP_Text label;
        }

        [Serializable]
        public sealed class FeedbackDrawerRefs
        {
            public GameObject root;
            public RectTransform rect;
            public CanvasGroup group;
            public Image background;
            public Image topBorder;
            public Image icon;
            public TMP_Text titleLabel;
            public Image inlineHeartIcon;
            public TMP_Text explanationLabel;
            public UIButtonVisual nextButton;
        }

        [Serializable]
        public sealed class HeroBadgeSlotRefs
        {
            public RectTransform rect;
            public CanvasGroup group;
            public Image image;
        }

        [Header("Core & Unified Header")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private BottomTabBarView bottomTabBar;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text headerTitleLabel;

        [Header("Stage 1: Confirm (View 8)")]
        [SerializeField] private GameObject confirmRoot;
        [SerializeField] private RectTransform confirmHeroRect;
        [SerializeField] private CanvasGroup confirmHeroGroup;
        [SerializeField] private RectTransform confirmCopyRect;
        [SerializeField] private CanvasGroup confirmCopyGroup;
        [SerializeField] private TMP_Text confirmTitleLabel;
        [SerializeField] private TMP_Text confirmSubtitleLabel;
        [SerializeField] private RectTransform[] confirmChipRects;
        [SerializeField] private CanvasGroup[] confirmChipGroups;
        [SerializeField] private TMP_Text[] confirmChipLabels;
        [SerializeField] private UIButtonVisual startButton;
        [SerializeField] private RectTransform startWrapRect;
        [SerializeField] private CanvasGroup startWrapGroup;
        [SerializeField] private UIButtonVisual notNowButton;
        [SerializeField] private RectTransform notNowWrapRect;
        [SerializeField] private CanvasGroup notNowWrapGroup;

        [Header("Stage 2: Review (View 9)")]
        [SerializeField] private GameObject reviewRoot;
        [SerializeField] private RectTransform reviewHeroRect;
        [SerializeField] private CanvasGroup reviewHeroGroup;
        [SerializeField] private RectTransform reviewCopyRect;
        [SerializeField] private CanvasGroup reviewCopyGroup;
        [SerializeField] private TMP_Text reviewTitleLabel;
        [SerializeField] private TMP_Text reviewSubtitleLabel;
        [SerializeField] private RectTransform lastAttemptCardRect;
        [SerializeField] private CanvasGroup lastAttemptCardGroup;
        [SerializeField] private TMP_Text lastAttemptHeaderLabel;
        [SerializeField] private TMP_Text lastAttemptScoreLabel;
        [SerializeField] private TMP_Text lastAttemptAccuracyLabel;
        [SerializeField] private TMP_Text lastAttemptTimeLabel;
        [SerializeField] private RectTransform bestScoreCardRect;
        [SerializeField] private CanvasGroup bestScoreCardGroup;
        [SerializeField] private TMP_Text bestScoreHeaderLabel;
        [SerializeField] private TMP_Text bestScoreValueLabel;
        [SerializeField] private TMP_Text bestScoreSubLabel;
        [SerializeField] private UIButtonVisual reviewTryAgainButton;
        [SerializeField] private RectTransform reviewTryWrapRect;
        [SerializeField] private CanvasGroup reviewTryWrapGroup;
        [SerializeField] private UIButtonVisual reviewBackButton;
        [SerializeField] private RectTransform reviewBackWrapRect;
        [SerializeField] private CanvasGroup reviewBackWrapGroup;

        [Header("Stage 3: Playing (View 10)")]
        [SerializeField] private GameObject playingRoot;
        [SerializeField] private ScrollRect playingScroll;
        [SerializeField] private RectTransform playingContent;
        [SerializeField] private UIButtonVisual exitButton;
        [SerializeField] private UIMaskedFillBar progressBar;
        [SerializeField] private Image[] lifeHearts = new Image[MaxLives];
        [SerializeField] private RectTransform questionContentRect;
        [SerializeField] private CanvasGroup questionContentGroup;
        [SerializeField] private TMP_Text questionLabel;
        [SerializeField] private OptionTileRefs[] optionTiles = new OptionTileRefs[4];
        [SerializeField] private FeedbackDrawerRefs feedbackDrawer;

        [Header("Stage 4: Out of Lives (View 11)")]
        [SerializeField] private GameObject outOfLivesRoot;
        [SerializeField] private HeroBadgeSlotRefs[] crackedHearts = new HeroBadgeSlotRefs[MaxLives];
        [SerializeField] private RectTransform outCopyRect;
        [SerializeField] private CanvasGroup outCopyGroup;
        [SerializeField] private TMP_Text outTitleLabel;
        [SerializeField] private TMP_Text outBodyLabel;
        [SerializeField] private UIButtonVisual outTryAgainButton;
        [SerializeField] private RectTransform outTryWrapRect;
        [SerializeField] private CanvasGroup outTryWrapGroup;
        [SerializeField] private UIButtonVisual outBackButton;
        [SerializeField] private RectTransform outBackWrapRect;
        [SerializeField] private CanvasGroup outBackWrapGroup;

        [Header("Stage 5: Summary (View 12)")]
        [SerializeField] private GameObject summaryRoot;
        [SerializeField] private HeroBadgeSlotRefs[] summaryStars = new HeroBadgeSlotRefs[MaxLives];
        [SerializeField] private RectTransform summaryRevealRect;
        [SerializeField] private CanvasGroup summaryRevealGroup;
        [SerializeField] private TMP_Text summaryScoreLabel;
        [SerializeField] private TMP_Text summaryAccuracyLabel;
        [SerializeField] private TMP_Text summaryTimeLabel;
        [SerializeField] private TMP_Text summaryLivesLabel;
        [SerializeField] private RectTransform summaryBestCardRect;
        [SerializeField] private CanvasGroup summaryBestCardGroup;
        [SerializeField] private TMP_Text summaryBestHeaderLabel;
        [SerializeField] private TMP_Text summaryBestValueLabel;
        [SerializeField] private RectTransform summaryActionsRect;
        [SerializeField] private CanvasGroup summaryActionsGroup;
        [SerializeField] private UIButtonVisual summaryTryAgainButton;
        [SerializeField] private UIButtonVisual summaryBackButton;

        private readonly List<PreparedQuestion> sessionQuestions = new(12);
        private readonly List<Coroutine> activeCoroutines = new(24);
        private Coroutine masteryCelebrationRoutine;
        private Coroutine scoreRollRoutine;

        private bool wasOpen;
        private QuizStage currentStage = QuizStage.Confirm;
        private int questionIndex;
        private int livesRemaining = MaxLives;
        private int correctCount;
        private int selectedOptionIndex = -1;
        private float sessionStartUnscaledTime;
        private int lastElapsedSeconds;
        private int lastScore;
        private int lastStars;

        private static QuizQuestionItem[] cachedRawQuestions;

        public QuizStage CurrentStage => currentStage;
        public bool IsAnswered => selectedOptionIndex >= 0;
        public int TotalQuestions => sessionQuestions.Count > 0 ? sessionQuestions.Count : GetTotalQuestionCount();
        public int CurrentQuestionCorrectIndex =>
            questionIndex >= 0 && questionIndex < sessionQuestions.Count ? sessionQuestions[questionIndex].correctIndex : 0;

        public Button StartButton => startButton != null ? startButton.Button : null;
        public Button NotNowButton => notNowButton != null ? notNowButton.Button : null;
        public Button ReviewTryAgainButton => reviewTryAgainButton != null ? reviewTryAgainButton.Button : null;
        public Button ReviewBackButton => reviewBackButton != null ? reviewBackButton.Button : null;
        public Button ExitButton => exitButton != null ? exitButton.Button : null;
        public Button FeedbackNextButton => feedbackDrawer != null && feedbackDrawer.nextButton != null ? feedbackDrawer.nextButton.Button : null;
        public Button OutOfLivesTryAgainButton => outTryAgainButton != null ? outTryAgainButton.Button : null;
        public Button OutOfLivesBackButton => outBackButton != null ? outBackButton.Button : null;
        public Button SummaryTryAgainButton => summaryTryAgainButton != null ? summaryTryAgainButton.Button : null;
        public Button SummaryBackButton => summaryBackButton != null ? summaryBackButton.Button : null;
        public RectTransform PlayingContentRect => playingContent;

        public Button[] OptionButtons
        {
            get
            {
                var btns = new Button[optionTiles != null ? optionTiles.Length : 0];
                for (int i = 0; i < btns.Length; i++)
                    btns[i] = optionTiles[i]?.buttonVisual != null ? optionTiles[i].buttonVisual.Button : null;
                return btns;
            }
        }

        public static int GetTotalQuestionCount()
        {
            QuizQuestionItem[] raw = LoadRawQuestions();
            return raw != null && raw.Length > 0 ? raw.Length : 4;
        }

        public void WireCore(PlantARHudCoordinator hudCoordinator, BottomTabBarView tabBar, GameObject visualRoot, TMP_Text headerTitle)
        {
            coordinator = hudCoordinator;
            bottomTabBar = tabBar;
            root = visualRoot;
            headerTitleLabel = headerTitle;
        }

        public void BindRuntimeServices(PlantARHudCoordinator hudCoordinator, BottomTabBarView tabBar)
        {
            coordinator = hudCoordinator;
            bottomTabBar = tabBar;
        }

        public void WireConfirmStage(
            GameObject stageRoot,
            RectTransform heroRect, CanvasGroup heroGroup,
            RectTransform copyRect, CanvasGroup copyGroup, TMP_Text title, TMP_Text subtitle,
            RectTransform[] chipRects, CanvasGroup[] chipGroups, TMP_Text[] chipLabels,
            UIButtonVisual startBtn, RectTransform startWrap, CanvasGroup startGroup,
            UIButtonVisual notNowBtn, RectTransform notNowWrap, CanvasGroup notNowGroup)
        {
            confirmRoot = stageRoot;
            confirmHeroRect = heroRect;
            confirmHeroGroup = heroGroup;
            confirmCopyRect = copyRect;
            confirmCopyGroup = copyGroup;
            confirmTitleLabel = title;
            confirmSubtitleLabel = subtitle;
            confirmChipRects = chipRects;
            confirmChipGroups = chipGroups;
            confirmChipLabels = chipLabels;
            startButton = startBtn;
            startWrapRect = startWrap;
            startWrapGroup = startGroup;
            notNowButton = notNowBtn;
            notNowWrapRect = notNowWrap;
            notNowWrapGroup = notNowGroup;
        }

        public void WireReviewStage(
            GameObject stageRoot,
            RectTransform heroRect, CanvasGroup heroGroup,
            RectTransform copyRect, CanvasGroup copyGroup, TMP_Text title, TMP_Text subtitle,
            RectTransform lastRect, CanvasGroup lastGroup, TMP_Text lastHdr, TMP_Text lastScoreLbl, TMP_Text lastAcc, TMP_Text lastTime,
            RectTransform bestRect, CanvasGroup bestGroup, TMP_Text bestHdr, TMP_Text bestVal, TMP_Text bestSub,
            UIButtonVisual tryBtn, RectTransform tryWrap, CanvasGroup tryGroup,
            UIButtonVisual backBtn, RectTransform backWrap, CanvasGroup backGroup)
        {
            reviewRoot = stageRoot;
            reviewHeroRect = heroRect;
            reviewHeroGroup = heroGroup;
            reviewCopyRect = copyRect;
            reviewCopyGroup = copyGroup;
            reviewTitleLabel = title;
            reviewSubtitleLabel = subtitle;
            lastAttemptCardRect = lastRect;
            lastAttemptCardGroup = lastGroup;
            lastAttemptHeaderLabel = lastHdr;
            lastAttemptScoreLabel = lastScoreLbl;
            lastAttemptAccuracyLabel = lastAcc;
            lastAttemptTimeLabel = lastTime;
            bestScoreCardRect = bestRect;
            bestScoreCardGroup = bestGroup;
            bestScoreHeaderLabel = bestHdr;
            bestScoreValueLabel = bestVal;
            bestScoreSubLabel = bestSub;
            reviewTryAgainButton = tryBtn;
            reviewTryWrapRect = tryWrap;
            reviewTryWrapGroup = tryGroup;
            reviewBackButton = backBtn;
            reviewBackWrapRect = backWrap;
            reviewBackWrapGroup = backGroup;
        }

        public void WirePlayingStage(
            GameObject stageRoot, ScrollRect scroll, RectTransform content,
            UIButtonVisual exitBtn, UIMaskedFillBar bar, Image[] hearts,
            RectTransform qRect, CanvasGroup qGroup, TMP_Text qLabel,
            OptionTileRefs[] tiles, FeedbackDrawerRefs drawer)
        {
            playingRoot = stageRoot;
            playingScroll = scroll;
            playingContent = content;
            exitButton = exitBtn;
            progressBar = bar;
            lifeHearts = hearts;
            questionContentRect = qRect;
            questionContentGroup = qGroup;
            questionLabel = qLabel;
            optionTiles = tiles;
            feedbackDrawer = drawer;
        }

        public void WireOutOfLivesStage(
            GameObject stageRoot, HeroBadgeSlotRefs[] hearts,
            RectTransform copyRect, CanvasGroup copyGroup, TMP_Text title, TMP_Text body,
            UIButtonVisual tryBtn, RectTransform tryWrap, CanvasGroup tryGroup,
            UIButtonVisual backBtn, RectTransform backWrap, CanvasGroup backGroup)
        {
            outOfLivesRoot = stageRoot;
            crackedHearts = hearts;
            outCopyRect = copyRect;
            outCopyGroup = copyGroup;
            outTitleLabel = title;
            outBodyLabel = body;
            outTryAgainButton = tryBtn;
            outTryWrapRect = tryWrap;
            outTryWrapGroup = tryGroup;
            outBackButton = backBtn;
            outBackWrapRect = backWrap;
            outBackWrapGroup = backGroup;
        }

        public void WireSummaryStage(
            GameObject stageRoot, HeroBadgeSlotRefs[] stars,
            RectTransform revealRect, CanvasGroup revealGroup,
            TMP_Text scoreLbl, TMP_Text accLbl, TMP_Text timeLbl, TMP_Text livesLbl,
            RectTransform bestRect, CanvasGroup bestGroup, TMP_Text bestHdr, TMP_Text bestVal,
            RectTransform actionsRect, CanvasGroup actionsGroup,
            UIButtonVisual tryBtn, UIButtonVisual backBtn)
        {
            summaryRoot = stageRoot;
            summaryStars = stars;
            summaryRevealRect = revealRect;
            summaryRevealGroup = revealGroup;
            summaryScoreLabel = scoreLbl;
            summaryAccuracyLabel = accLbl;
            summaryTimeLabel = timeLbl;
            summaryLivesLabel = livesLbl;
            summaryBestCardRect = bestRect;
            summaryBestCardGroup = bestGroup;
            summaryBestHeaderLabel = bestHdr;
            summaryBestValueLabel = bestVal;
            summaryActionsRect = actionsRect;
            summaryActionsGroup = actionsGroup;
            summaryTryAgainButton = tryBtn;
            summaryBackButton = backBtn;
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            BindButtons(true);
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
            BindButtons(false);
            CancelAllChoreography();
            bottomTabBar?.SetHiddenForActiveQuiz(false);
            wasOpen = false;
        }

        private void BindButtons(bool add)
        {
            void Wire(Button b, UnityEngine.Events.UnityAction a)
            {
                if (b == null) return;
                b.onClick.RemoveListener(a);
                if (add) b.onClick.AddListener(a);
            }

            Wire(startButton?.Button, OnStartOrRetryClicked);
            Wire(notNowButton?.Button, OnBackToArClicked);
            Wire(reviewTryAgainButton?.Button, OnStartOrRetryClicked);
            Wire(reviewBackButton?.Button, OnBackToArClicked);
            Wire(exitButton?.Button, OnExitClicked);
            Wire(feedbackDrawer?.nextButton?.Button, OnFeedbackNextClicked);
            Wire(outTryAgainButton?.Button, OnStartOrRetryClicked);
            Wire(outBackButton?.Button, OnBackToArClicked);
            Wire(summaryTryAgainButton?.Button, OnStartOrRetryClicked);
            Wire(summaryBackButton?.Button, OnBackToArClicked);

            if (optionTiles != null)
            {
                for (int i = 0; i < optionTiles.Length; i++)
                {
                    Button btn = optionTiles[i]?.buttonVisual?.Button;
                    if (btn == null) continue;
                    btn.onClick.RemoveAllListeners();
                    if (add)
                    {
                        int idx = i;
                        btn.onClick.AddListener(() => OnOptionSelected(idx));
                    }
                }
            }
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.Quiz &&
                        snapshot.ActiveSheet == HudSheet.None &&
                        !snapshot.ShowBlockingSystemScrim;

            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.Crossfade : ScreenTransition.Instant);

            if (!open)
            {
                CancelAllChoreography();
                bottomTabBar?.SetHiddenForActiveQuiz(false);
                wasOpen = false;
                return;
            }

            if (headerTitleLabel != null && coordinator != null)
                headerTitleLabel.text = coordinator.Text.quiz.title;

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
            {
                bool confirmedOnce = coordinator != null && coordinator.Progress != null && coordinator.Progress.QuizConfirmedOnce;
                EnterStage(confirmedOnce ? QuizStage.Review : QuizStage.Confirm, animate: true);
            }
            else
            {
                bottomTabBar?.SetHiddenForActiveQuiz(currentStage == QuizStage.Playing);
                if (currentStage == QuizStage.Review)
                    BindReviewStage();
            }
        }

        /// <summary>Deterministic helper for Verification Gate and Edit-Mode captures.</summary>
        public void EnterStageForVerification(QuizStage stage, bool answerCorrectly = false)
        {
            BuildSessionQuestions(shuffleOptions: false);
            if (stage == QuizStage.Playing)
            {
                questionIndex = 0;
                livesRemaining = MaxLives;
                correctCount = 0;
                selectedOptionIndex = -1;
                EnterStage(QuizStage.Playing, animate: false);
                if (answerCorrectly)
                {
                    int target = sessionQuestions[0].correctIndex;
                    OnOptionSelected(target, playAudioAndAnim: false);
                }
            }
            else if (stage == QuizStage.OutOfLives)
            {
                questionIndex = 2;
                livesRemaining = 0;
                EnterStage(QuizStage.OutOfLives, animate: false);
            }
            else if (stage == QuizStage.Summary)
            {
                int total = TotalQuestions;
                correctCount = total;
                livesRemaining = MaxLives;
                lastElapsedSeconds = 24;
                lastScore = ComputeScore(correctCount, livesRemaining, lastElapsedSeconds);
                lastStars = 3;
                EnterStage(QuizStage.Summary, animate: false);
            }
            else
            {
                EnterStage(stage, animate: false);
            }
        }

        /// <summary>
        /// Play-Mode dev shortcut helper (F2): unlocks Quiz if needed, opens the real animated
        /// Summary screen with 100% accuracy (3 stars + score roll), and fires the delayed 2.35s
        /// Quiz Mastery Celebration popup so you can inspect the full sequence in one keypress.
        /// </summary>
        public void TriggerDebugPerfectQuizSummary()
        {
            if (coordinator == null) return;

            EnsureQuizUnlockedForDebug();
            BuildSessionQuestions(shuffleOptions: false);

            // Switch to Quiz tab FIRST so OnStateChanged flips wasOpen = true and activates root
            // before EnterStage overrides Review/Confirm with Summary.
            coordinator.SetSystemState(SystemSubState.None);
            coordinator.CloseSheet();
            coordinator.SetActiveTab(AppTab.Quiz);

            int total = TotalQuestions;
            questionIndex = Mathf.Max(0, total - 1);
            correctCount = total;
            livesRemaining = MaxLives;
            selectedOptionIndex = -1;
            lastElapsedSeconds = 18;
            lastScore = ComputeScore(correctCount, livesRemaining, lastElapsedSeconds);
            lastStars = ComputeStars(correctCount, total, livesRemaining);

            coordinator.Progress?.RecordQuizCompletion(lastScore, correctCount, total, lastElapsedSeconds, lastStars, fullMastery: true);
            EnterStage(QuizStage.Summary, animate: true);
        }

        /// <summary>
        /// Play-Mode dev shortcut helper (F3): jumps straight into the animated Out-of-Lives stage
        /// with 3 arched cracked hearts and descending audio sequence.
        /// </summary>
        public void TriggerDebugOutOfLives()
        {
            if (coordinator == null) return;

            EnsureQuizUnlockedForDebug();
            BuildSessionQuestions(shuffleOptions: false);

            coordinator.SetSystemState(SystemSubState.None);
            coordinator.CloseSheet();
            coordinator.SetActiveTab(AppTab.Quiz);

            questionIndex = Mathf.Min(2, Mathf.Max(0, TotalQuestions - 1));
            livesRemaining = 0;
            correctCount = 0;
            selectedOptionIndex = -1;

            EnterStage(QuizStage.OutOfLives, animate: true);
        }

        /// <summary>
        /// Play-Mode dev shortcut helper (F4): opens Active Quiz (Playing) and immediately triggers
        /// the destructive Exit Confirmation dialog ("Leave Quiz Session?").
        /// </summary>
        public void TriggerDebugExitConfirm()
        {
            if (coordinator == null) return;

            EnsureQuizUnlockedForDebug();
            BuildSessionQuestions(shuffleOptions: false);

            coordinator.SetSystemState(SystemSubState.None);
            coordinator.CloseSheet();
            coordinator.SetActiveTab(AppTab.Quiz);

            questionIndex = 0;
            livesRemaining = MaxLives;
            correctCount = 0;
            selectedOptionIndex = -1;
            sessionStartUnscaledTime = Time.unscaledTime;

            EnterStage(QuizStage.Playing, animate: false);
            OnExitClicked();
        }

        private void EnsureQuizUnlockedForDebug()
        {
            if (coordinator?.ResultsManager == null || coordinator.ResultsManager.Results.Count > 0)
                return;

            UITheme theme = coordinator.Theme;
            Color32 moss = theme != null ? theme.moss : new Color32(74, 124, 56, 255);
            coordinator.ResultsManager.RestoreResults(new List<ExperimentResult>
            {
                ExperimentResult.FromSaved(
                    Guid.NewGuid(),
                    WaterCondition.AdequateWater,
                    LightCondition.AdequateLight,
                    10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, moss, "Thriving sprout.")
            });
            coordinator.Progress?.SyncSavedResults(coordinator.ResultsManager.Results);
        }

        private void EnterStage(QuizStage nextStage, bool animate)
        {
            CancelAllChoreography();
            currentStage = nextStage;

            if (confirmRoot != null) confirmRoot.SetActive(nextStage == QuizStage.Confirm);
            if (reviewRoot != null) reviewRoot.SetActive(nextStage == QuizStage.Review);
            if (playingRoot != null) playingRoot.SetActive(nextStage == QuizStage.Playing);
            if (outOfLivesRoot != null) outOfLivesRoot.SetActive(nextStage == QuizStage.OutOfLives);
            if (summaryRoot != null) summaryRoot.SetActive(nextStage == QuizStage.Summary);

            bottomTabBar?.SetHiddenForActiveQuiz(nextStage == QuizStage.Playing);

            switch (nextStage)
            {
                case QuizStage.Confirm:
                    BindConfirmStage();
                    RebuildActiveLayout(confirmRoot);
                    if (animate) RunConfirmIntro(); else SnapConfirmRest();
                    break;
                case QuizStage.Review:
                    BindReviewStage();
                    RebuildActiveLayout(reviewRoot);
                    if (animate) RunReviewIntro(); else SnapReviewRest();
                    break;
                case QuizStage.Playing:
                    BindPlayingQuestion();
                    RebuildActiveLayout(playingRoot);
                    if (animate) RunQuestionIntro(); else SnapQuestionRest();
                    break;
                case QuizStage.OutOfLives:
                    BindOutOfLivesStage();
                    RebuildActiveLayout(outOfLivesRoot);
                    if (animate)
                    {
                        coordinator?.Audio?.PlayOutOfLivesSequence();
                        RunOutOfLivesIntro();
                    }
                    else
                    {
                        SnapOutOfLivesRest();
                    }
                    break;
                case QuizStage.Summary:
                    BindSummaryStage(animate);
                    RebuildActiveLayout(summaryRoot);
                    if (animate)
                    {
                        coordinator?.Audio?.PlayQuizStarSequence(lastStars);
                        RunSummaryIntro();
                    }
                    else
                    {
                        SnapSummaryRest();
                    }
                    break;
            }
        }
        private void RebuildActiveLayout(GameObject stageRoot)
        {
            if (root != null && root.activeInHierarchy)
            {
                Canvas.ForceUpdateCanvases();
                if (root.transform is RectTransform rootRt)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rootRt);
                if (stageRoot != null && stageRoot.transform is RectTransform stageRt)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(stageRt);
                if (stageRoot == playingRoot && playingContent != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(playingContent);
            }
        }
        private void OnStartOrRetryClicked()
        {
            coordinator?.Progress?.SetQuizConfirmedOnce(true);
            BuildSessionQuestions(shuffleOptions: true);
            questionIndex = 0;
            livesRemaining = MaxLives;
            correctCount = 0;
            selectedOptionIndex = -1;
            sessionStartUnscaledTime = Time.unscaledTime;
            EnterStage(QuizStage.Playing, animate: true);
        }

        private void OnBackToArClicked()
        {
            CancelAllChoreography();
            coordinator?.SetActiveTab(AppTab.ARLab);
        }

        private void OnExitClicked()
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            var request = new ConfirmDialogRequest
            {
                Title = q.exitTitle,
                Body = q.exitBody,
                ConfirmLabel = q.exitConfirm,
                CancelLabel = coordinator.Text.dialogs.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    CancelAllChoreography();
                    bool confirmedOnce = coordinator.Progress != null && coordinator.Progress.QuizConfirmedOnce;
                    EnterStage(confirmedOnce ? QuizStage.Review : QuizStage.Confirm, animate: true);
                }
            };

            if (coordinator.HasConfirmDialogListener)
                coordinator.RequestConfirmation(request);
            else
                request.OnConfirm?.Invoke();
        }

        private void OnOptionSelected(int optionIdx) => OnOptionSelected(optionIdx, playAudioAndAnim: true);

        private void OnOptionSelected(int optionIdx, bool playAudioAndAnim)
        {
            if (currentStage != QuizStage.Playing || selectedOptionIndex >= 0)
                return;
            if (questionIndex < 0 || questionIndex >= sessionQuestions.Count)
                return;

            PreparedQuestion q = sessionQuestions[questionIndex];
            selectedOptionIndex = optionIdx;
            bool isCorrect = optionIdx == q.correctIndex;

            if (isCorrect)
                correctCount++;
            else
                livesRemaining = Mathf.Max(0, livesRemaining - 1);

            ApplyAnsweredTileStates(q.correctIndex, optionIdx);
            UpdateHeartsAndProgressBar();
            BindFeedbackDrawer(isCorrect, q.explanation);

            if (playAudioAndAnim && Application.isPlaying && isActiveAndEnabled)
            {
                coordinator?.Audio?.PlayQuizFeedback(isCorrect);
                if (!isCorrect && optionIdx >= 0 && optionIdx < optionTiles.Length && optionTiles[optionIdx]?.buttonVisual != null)
                {
                    Coroutine shake = UITransitionHelper.ShakeHorizontal(
                        this, optionTiles[optionIdx].buttonVisual.transform as RectTransform, 22f, 0.38f);
                    if (shake != null) activeCoroutines.Add(shake);
                }
                if (feedbackDrawer?.rect != null && feedbackDrawer.group != null)
                {
                    float h = Mathf.Max(420f, feedbackDrawer.rect.rect.height);
                    Coroutine pop = StartCoroutine(FeedbackDrawerPopUpRoutine(feedbackDrawer.rect, feedbackDrawer.group, h, 0.32f));
                    activeCoroutines.Add(pop);
                }
            }
            else if (feedbackDrawer?.rect != null && feedbackDrawer.group != null)
            {
                feedbackDrawer.root?.SetActive(true);
                feedbackDrawer.group.alpha = 1f;
                feedbackDrawer.rect.anchoredPosition = Vector2.zero;
            }
        }

        private void OnFeedbackNextClicked()
        {
            if (currentStage != QuizStage.Playing || selectedOptionIndex < 0)
                return;

            if (livesRemaining <= 0)
            {
                coordinator?.Progress?.RecordQuizOutOfLives(correctCount);
                EnterStage(QuizStage.OutOfLives, animate: true);
                return;
            }

            if (questionIndex < sessionQuestions.Count - 1)
            {
                questionIndex++;
                selectedOptionIndex = -1;
                EnterStage(QuizStage.Playing, animate: true);
                return;
            }

            int total = sessionQuestions.Count;
            lastElapsedSeconds = Mathf.Max(4, Mathf.RoundToInt(Time.unscaledTime - sessionStartUnscaledTime));
            lastScore = ComputeScore(correctCount, livesRemaining, lastElapsedSeconds);
            lastStars = ComputeStars(correctCount, total, livesRemaining);
            bool mastery = correctCount >= total && total > 0;

            coordinator?.Progress?.RecordQuizCompletion(lastScore, correctCount, total, lastElapsedSeconds, lastStars, mastery);
            EnterStage(QuizStage.Summary, animate: true);
        }

        private void BindConfirmStage()
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            if (confirmTitleLabel != null) confirmTitleLabel.text = q.confirmTitle;
            if (confirmSubtitleLabel != null) confirmSubtitleLabel.text = q.confirmSubtitle;
            if (confirmChipLabels != null && confirmChipLabels.Length >= 3)
            {
                confirmChipLabels[0].text = UITextCatalog.SafeFormat(q.livesChipFormat, MaxLives);
                confirmChipLabels[1].text = UITextCatalog.SafeFormat(q.questionsChipFormat, GetTotalQuestionCount());
                confirmChipLabels[2].text = q.timedChip;
            }
            if (startButton != null) startButton.SetLabel(q.startQuiz.ToUpperInvariant());
            if (notNowButton != null) notNowButton.SetLabel(q.notNow.ToUpperInvariant());
        }

        private void BindReviewStage()
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            PlayerProgressStore store = coordinator.Progress;
            int total = store != null && store.QuizLastTotal > 0 ? store.QuizLastTotal : GetTotalQuestionCount();
            int lastS = store != null ? store.QuizLastScore : 0;
            int lastC = store != null ? store.QuizLastCorrect : 0;
            int lastSec = store != null ? store.QuizLastSeconds : 0;
            int bestS = store != null ? store.QuizBestScore : 0;

            if (reviewTitleLabel != null) reviewTitleLabel.text = q.reviewTitle;
            if (reviewSubtitleLabel != null) reviewSubtitleLabel.text = q.reviewSubtitle;
            if (lastAttemptHeaderLabel != null) lastAttemptHeaderLabel.text = q.lastAttempt;
            if (lastAttemptScoreLabel != null) lastAttemptScoreLabel.text = lastS.ToString();
            if (lastAttemptAccuracyLabel != null) lastAttemptAccuracyLabel.text = UITextCatalog.SafeFormat(q.accuracyFormat, lastC, total);
            if (lastAttemptTimeLabel != null) lastAttemptTimeLabel.text = UITextCatalog.SafeFormat(q.secondsFormat, lastSec);
            if (bestScoreHeaderLabel != null) bestScoreHeaderLabel.text = q.bestScore;
            if (bestScoreValueLabel != null) bestScoreValueLabel.text = bestS.ToString();
            if (bestScoreSubLabel != null) bestScoreSubLabel.text = q.personalBest;
            if (reviewTryAgainButton != null) reviewTryAgainButton.SetLabel(q.tryAgain.ToUpperInvariant());
            if (reviewBackButton != null) reviewBackButton.SetLabel(q.backToAr.ToUpperInvariant());
            EnsureEqualReviewStatCardWidths();
        }

        private void EnsureEqualReviewStatCardWidths()
        {
            ConfigureEqualWidthCard(lastAttemptCardRect);
            ConfigureEqualWidthCard(bestScoreCardRect);
        }

        private static void ConfigureEqualWidthCard(RectTransform cardRect)
        {
            if (cardRect == null)
                return;

            // Update all LayoutElements (existing prefabs had 2) so preferredWidth = 0 forces an exact 50/50 split.
            LayoutElement[] elements = cardRect.GetComponents<LayoutElement>();
            if (elements == null || elements.Length == 0)
                elements = new[] { cardRect.gameObject.AddComponent<LayoutElement>() };

            for (int i = 0; i < elements.Length; i++)
            {
                elements[i].minWidth = 0f;
                elements[i].preferredWidth = 0f;
                elements[i].flexibleWidth = 1f;
                elements[i].flexibleHeight = 0f;
            }
        }

        private void BindPlayingQuestion()
        {
            if (sessionQuestions.Count == 0)
                BuildSessionQuestions(shuffleOptions: true);

            PreparedQuestion q = sessionQuestions[Mathf.Clamp(questionIndex, 0, sessionQuestions.Count - 1)];
            UITheme theme = coordinator != null ? coordinator.Theme : null;

            if (questionLabel != null)
                questionLabel.text = q.question;

            if (playingScroll != null && playingScroll.content != null)
            {
                playingScroll.StopMovement();
                Vector2 p = playingScroll.content.anchoredPosition;
                p.y = 0f;
                playingScroll.content.anchoredPosition = p;
            }

            if (feedbackDrawer?.root != null)
                feedbackDrawer.root.SetActive(false);

            UpdateHeartsAndProgressBar();

            if (optionTiles != null && theme != null)
            {
                for (int i = 0; i < optionTiles.Length; i++)
                {
                    OptionTileRefs tile = optionTiles[i];
                    if (tile == null) continue;
                    string optText = i < q.options.Length ? q.options[i] : string.Empty;
                    if (tile.label != null) tile.label.text = optText;
                    if (tile.buttonVisual != null)
                    {
                        tile.buttonVisual.ConfigureColors(theme.ivory, theme.espresso, theme.ivory, theme.espresso, theme.sandstone, theme.sandstone);
                        tile.buttonVisual.ConfigureDisabledColors(theme.ivory, theme.espresso);
                        tile.buttonVisual.SetState(UIButtonVisual.InteractionState.Enabled);
                        if (tile.buttonVisual.CanvasGroup != null)
                            tile.buttonVisual.CanvasGroup.alpha = 1f;
                    }
                    if (tile.fillImage != null) tile.fillImage.color = theme.ivory;
                    if (tile.borderImage != null) tile.borderImage.color = theme.sandstone;
                    if (tile.lipImage != null) tile.lipImage.color = theme.sandstone;
                    if (tile.label != null) tile.label.color = theme.espresso;
                }
            }

            if (playingContent != null && playingContent.rect.width > 200f)
                LayoutRebuilder.ForceRebuildLayoutImmediate(playingContent);
        }

        private void ApplyAnsweredTileStates(int correctIdx, int pickedIdx)
        {
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            if (optionTiles == null || theme == null) return;

            for (int i = 0; i < optionTiles.Length; i++)
            {
                OptionTileRefs tile = optionTiles[i];
                if (tile == null || tile.buttonVisual == null) continue;

                bool isRight = i == correctIdx;
                bool isWrongPicked = i == pickedIdx && pickedIdx != correctIdx;
                bool isOther = !isRight && !isWrongPicked;

                Color fill = isRight ? (Color)theme.mossWash : isWrongPicked ? (Color)theme.brickTint : (Color)theme.ivory;
                Color border = isRight ? (Color)theme.moss : isWrongPicked ? (Color)theme.brickRed : (Color)theme.sandstone;
                Color lip = border;
                Color ink = isRight ? (Color)theme.mossDark : isWrongPicked ? (Color)theme.brickDark : (Color)theme.espresso;

                tile.buttonVisual.ConfigureColors(fill, ink, fill, ink, border, lip);
                tile.buttonVisual.ConfigureDisabledColors(fill, ink);
                tile.buttonVisual.SetState(UIButtonVisual.InteractionState.HardDisabled);

                // Override borders/lips directly because HardDisabled uses disabledFg on lip/border otherwise.
                if (tile.fillImage != null) tile.fillImage.color = fill;
                if (tile.borderImage != null) tile.borderImage.color = border;
                if (tile.lipImage != null) tile.lipImage.color = lip;
                if (tile.label != null) tile.label.color = ink;
                if (tile.buttonVisual.CanvasGroup != null)
                    tile.buttonVisual.CanvasGroup.alpha = isOther ? 0.55f : 1f;
            }
        }

        private void UpdateHeartsAndProgressBar()
        {
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            int total = Mathf.Max(1, sessionQuestions.Count);
            float pct = (questionIndex + (IsAnswered ? 1f : 0.2f)) / total;
            progressBar?.SetProgress(pct);

            if (lifeHearts != null && theme != null)
            {
                for (int i = 0; i < lifeHearts.Length; i++)
                {
                    if (lifeHearts[i] == null) continue;
                    bool alive = i < livesRemaining;
                    lifeHearts[i].sprite = alive ? theme.iconHeartFull : theme.iconHeartEmpty;
                    lifeHearts[i].color = alive ? theme.brickRed : theme.taupe;
                }
            }
        }

        private void BindFeedbackDrawer(bool isCorrect, string explanation)
        {
            if (feedbackDrawer == null || feedbackDrawer.root == null || coordinator == null)
                return;

            UITextCatalog.QuizText q = coordinator.Text.quiz;
            UITheme theme = coordinator.Theme;
            feedbackDrawer.root.SetActive(true);

            if (theme != null)
            {
                if (feedbackDrawer.background != null)
                    feedbackDrawer.background.color = isCorrect ? theme.mossWash : theme.brickTint;
                if (feedbackDrawer.topBorder != null)
                    feedbackDrawer.topBorder.color = isCorrect ? theme.moss : theme.brickRed;
                if (feedbackDrawer.icon != null)
                {
                    // Baked multi-color icons: never tint!
                    feedbackDrawer.icon.sprite = isCorrect ? theme.iconCheckFilled : theme.iconCloseFilled;
                    feedbackDrawer.icon.color = Color.white;
                }
                if (feedbackDrawer.titleLabel != null)
                {
                    feedbackDrawer.titleLabel.color = isCorrect ? theme.mossDark : theme.brickDark;
                    feedbackDrawer.titleLabel.text = isCorrect
                        ? q.correctTitle
                        : (livesRemaining > 0
                            ? UITextCatalog.SafeFormat(q.incorrectMinusLifeFormat, 1)
                            : q.incorrectOutOfLives);
                }
                if (feedbackDrawer.inlineHeartIcon != null)
                {
                    bool showHeart = !isCorrect && livesRemaining > 0;
                    feedbackDrawer.inlineHeartIcon.gameObject.SetActive(showHeart);
                    feedbackDrawer.inlineHeartIcon.color = theme.brickDark;
                }
                if (feedbackDrawer.explanationLabel != null)
                {
                    feedbackDrawer.explanationLabel.color = theme.espresso;
                    feedbackDrawer.explanationLabel.text = explanation ?? string.Empty;
                }
                if (feedbackDrawer.nextButton != null)
                {
                    string cta = livesRemaining <= 0
                        ? q.seeResultBtn
                        : (questionIndex < sessionQuestions.Count - 1 ? q.continueBtn : q.finishBtn);
                    feedbackDrawer.nextButton.SetLabel(cta.ToUpperInvariant());
                    Color face = isCorrect ? (Color)theme.moss : (Color)theme.brickRed;
                    Color lip = isCorrect ? (Color)theme.mossDark : (Color)theme.brickDark;
                    feedbackDrawer.nextButton.ConfigureColors(face, Color.white, face, Color.white, face, lip);
                    feedbackDrawer.nextButton.SetState(UIButtonVisual.InteractionState.Enabled);
                }
            }
            if (feedbackDrawer.rect != null)
            {
                Canvas.ForceUpdateCanvases();
                LayoutRebuilder.ForceRebuildLayoutImmediate(feedbackDrawer.rect);
            }
        }

        private void BindOutOfLivesStage()
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            int total = TotalQuestions;
            if (outTitleLabel != null) outTitleLabel.text = q.outOfLivesTitle;
            if (outBodyLabel != null)
                outBodyLabel.text = UITextCatalog.SafeFormat(q.outOfLivesBodyFormat, Mathf.Clamp(questionIndex + 1, 1, total), total);
            if (outTryAgainButton != null) outTryAgainButton.SetLabel(q.tryAgain.ToUpperInvariant());
            if (outBackButton != null) outBackButton.SetLabel(q.backToAr.ToUpperInvariant());
        }

        private void BindSummaryStage(bool animate)
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            UITheme theme = coordinator.Theme;
            int total = Mathf.Max(1, TotalQuestions);
            int bestS = coordinator.Progress != null ? Mathf.Max(coordinator.Progress.QuizBestScore, lastScore) : lastScore;

            if (summaryStars != null && theme != null)
            {
                for (int i = 0; i < summaryStars.Length; i++)
                {
                    if (summaryStars[i]?.image == null) continue;
                    bool earned = (i + 1) <= lastStars;
                    // Baked multi-color star sprites: keep Color.white!
                    summaryStars[i].image.sprite = earned ? theme.iconStarEarned : theme.iconStarEmpty;
                    summaryStars[i].image.color = Color.white;
                }
            }

            if (summaryScoreLabel != null)
                summaryScoreLabel.text = animate ? "0" : lastScore.ToString();
            if (summaryAccuracyLabel != null)
                summaryAccuracyLabel.text = UITextCatalog.SafeFormat(q.accuracyFormat, correctCount, total);
            if (summaryTimeLabel != null)
                summaryTimeLabel.text = UITextCatalog.SafeFormat(q.secondsFormat, lastElapsedSeconds);
            if (summaryLivesLabel != null)
                summaryLivesLabel.text = UITextCatalog.SafeFormat(q.livesLeftFormat, livesRemaining);
            if (summaryBestHeaderLabel != null)
                summaryBestHeaderLabel.text = q.bestScore;
            if (summaryBestValueLabel != null)
                summaryBestValueLabel.text = bestS.ToString();
            if (summaryTryAgainButton != null)
                summaryTryAgainButton.SetLabel(q.tryAgain.ToUpperInvariant());
            if (summaryBackButton != null)
                summaryBackButton.SetLabel(q.backToAr.ToUpperInvariant());
        }

        private void RunConfirmIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapConfirmRest(); return; }
            AddAnim(UITransitionHelper.PopOvershoot(this, confirmHeroRect, confirmHeroGroup, 0.45f, 1.12f, 0.46f, 0.06f, -8f, new Vector2(0f, -36f)));
            AddAnim(UITransitionHelper.FadeSlideUp(this, confirmCopyRect, confirmCopyGroup, 44f, 0.96f, 0.36f, 0.18f));
            if (confirmChipRects != null && confirmChipGroups != null)
            {
                for (int i = 0; i < Mathf.Min(confirmChipRects.Length, confirmChipGroups.Length); i++)
                    AddAnim(UITransitionHelper.FadeSlideUp(this, confirmChipRects[i], confirmChipGroups[i], 30f, 0.84f, 0.38f, 0.28f + i * 0.08f));
            }
            AddAnim(UITransitionHelper.FadeSlideUp(this, startWrapRect, startWrapGroup, 44f, 0.96f, 0.36f, 0.52f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, notNowWrapRect, notNowWrapGroup, 44f, 0.96f, 0.36f, 0.60f));
        }

        private void SnapConfirmRest()
        {
            Snap(confirmHeroRect, confirmHeroGroup);
            Snap(confirmCopyRect, confirmCopyGroup);
            if (confirmChipRects != null && confirmChipGroups != null)
                for (int i = 0; i < Mathf.Min(confirmChipRects.Length, confirmChipGroups.Length); i++)
                    Snap(confirmChipRects[i], confirmChipGroups[i]);
            Snap(startWrapRect, startWrapGroup);
            Snap(notNowWrapRect, notNowWrapGroup);
        }

        private void RunReviewIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapReviewRest(); return; }
            AddAnim(UITransitionHelper.PopOvershoot(this, reviewHeroRect, reviewHeroGroup, 0.45f, 1.12f, 0.46f, 0.06f, -8f, new Vector2(0f, -36f)));
            AddAnim(UITransitionHelper.FadeSlideUp(this, reviewCopyRect, reviewCopyGroup, 44f, 0.96f, 0.36f, 0.18f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, lastAttemptCardRect, lastAttemptCardGroup, 30f, 0.84f, 0.38f, 0.28f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, bestScoreCardRect, bestScoreCardGroup, 30f, 0.84f, 0.38f, 0.38f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, reviewTryWrapRect, reviewTryWrapGroup, 44f, 0.96f, 0.36f, 0.48f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, reviewBackWrapRect, reviewBackWrapGroup, 44f, 0.96f, 0.36f, 0.56f));
        }

        private void SnapReviewRest()
        {
            Snap(reviewHeroRect, reviewHeroGroup);
            Snap(reviewCopyRect, reviewCopyGroup);
            Snap(lastAttemptCardRect, lastAttemptCardGroup);
            Snap(bestScoreCardRect, bestScoreCardGroup);
            Snap(reviewTryWrapRect, reviewTryWrapGroup);
            Snap(reviewBackWrapRect, reviewBackWrapGroup);
        }

        private void RunQuestionIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapQuestionRest(); return; }
            AddAnim(UITransitionHelper.MaskRevealUp(this, questionContentRect, questionContentGroup, 58f, 0.48f, 0.12f));
            if (optionTiles != null)
            {
                for (int i = 0; i < optionTiles.Length; i++)
                {
                    if (optionTiles[i] == null) continue;
                    AddAnim(UITransitionHelper.FadeSlideUp(
                        this, optionTiles[i].revealWrap, optionTiles[i].revealGroup,
                        66f, 1f, 0.38f, 0.30f + i * 0.08f));
                }
            }
        }

        private void SnapQuestionRest()
        {
            Snap(questionContentRect, questionContentGroup);
            if (optionTiles != null)
            {
                for (int i = 0; i < optionTiles.Length; i++)
                {
                    if (optionTiles[i] == null) continue;
                    Snap(optionTiles[i].revealWrap, optionTiles[i].revealGroup);
                }
            }
        }

        private void RunOutOfLivesIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapOutOfLivesRest(); return; }
            float[] delays = { 0.12f, 0.36f, 0.60f };
            if (crackedHearts != null)
            {
                for (int i = 0; i < Mathf.Min(crackedHearts.Length, delays.Length); i++)
                    AddAnim(UITransitionHelper.PopOvershoot(this, crackedHearts[i].rect, crackedHearts[i].group, 0.45f, 1.14f, 0.42f, delays[i], -14f, new Vector2(0f, 14f)));
            }
            AddAnim(UITransitionHelper.FadeSlideUp(this, outCopyRect, outCopyGroup, 44f, 0.96f, 0.36f, 0.94f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, outTryWrapRect, outTryWrapGroup, 44f, 0.96f, 0.36f, 1.12f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, outBackWrapRect, outBackWrapGroup, 44f, 0.96f, 0.36f, 1.22f));
        }

        private void SnapOutOfLivesRest()
        {
            if (crackedHearts != null)
                for (int i = 0; i < crackedHearts.Length; i++)
                    Snap(crackedHearts[i]?.rect, crackedHearts[i]?.group);
            Snap(outCopyRect, outCopyGroup);
            Snap(outTryWrapRect, outTryWrapGroup);
            Snap(outBackWrapRect, outBackWrapGroup);
        }

        private void RunSummaryIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapSummaryRest(); return; }
            float[] starDelays = { 0.12f, 0.38f, 0.64f };
            if (summaryStars != null)
            {
                for (int i = 0; i < Mathf.Min(summaryStars.Length, starDelays.Length); i++)
                    AddAnim(UITransitionHelper.PopOvershoot(this, summaryStars[i].rect, summaryStars[i].group, 0.25f, 1.22f, 0.48f, starDelays[i], -28f, new Vector2(0f, -30f)));
            }

            AddAnim(UITransitionHelper.FadeSlideUp(this, summaryRevealRect, summaryRevealGroup, 30f, 1f, 0.34f, ScoreRollDelaySec));
            scoreRollRoutine = UITransitionHelper.CountUpInt(
                this,
                summaryScoreLabel,
                lastScore,
                ScoreRollDurationSec,
                ScoreRollDelaySec,
                onTick: u => coordinator?.Audio?.PlayScoreTick(u),
                onComplete: () => coordinator?.Audio?.PlayScoreLanding());

            AddAnim(UITransitionHelper.FadeSlideUp(this, summaryBestCardRect, summaryBestCardGroup, 30f, 0.84f, 0.38f, 1.42f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, summaryActionsRect, summaryActionsGroup, 30f, 1f, 0.34f, 1.82f));

            // Strictly 2.35s delayed Quiz Mastery Celebration for 100% accuracy!
            int total = TotalQuestions;
            if (correctCount >= total && total > 0)
            {
                masteryCelebrationRoutine = StartCoroutine(DelayedMasteryCelebration(total));
            }
        }

        private void SnapSummaryRest()
        {
            if (summaryStars != null)
                for (int i = 0; i < summaryStars.Length; i++)
                    Snap(summaryStars[i]?.rect, summaryStars[i]?.group);
            Snap(summaryRevealRect, summaryRevealGroup);
            Snap(summaryBestCardRect, summaryBestCardGroup);
            Snap(summaryActionsRect, summaryActionsGroup);
            if (summaryScoreLabel != null)
                summaryScoreLabel.text = lastScore.ToString();
        }

        private IEnumerator DelayedMasteryCelebration(int total)
        {
            float elapsed = 0f;
            while (elapsed < MasteryCelebrationDelaySec)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            masteryCelebrationRoutine = null;
            if (currentStage == QuizStage.Summary && coordinator != null)
            {
                string timeTxt = UITextCatalog.SafeFormat(coordinator.Text.quiz.secondsFormat, lastElapsedSeconds);
                if (coordinator.HasCelebrationListener)
                    coordinator.TriggerQuizMasteryCelebration(correctCount, total, timeTxt);
                else
                    coordinator.ShowToast(coordinator.Text.celebrations.quizMasteryTitle);
            }
        }

        private static IEnumerator FeedbackDrawerPopUpRoutine(RectTransform rect, CanvasGroup group, float heightPx, float duration)
        {
            group.alpha = 0f;
            rect.anchoredPosition = new Vector2(0f, -heightPx);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Clamp01(u * 1.9f);
                // 0 -> +14 uPx overshoot @ 72% -> 0 settle
                float y = u < 0.72f
                    ? Mathf.Lerp(-heightPx, 14f, 1f - Mathf.Pow(1f - u / 0.72f, 3f))
                    : Mathf.Lerp(14f, 0f, 1f - Mathf.Pow(1f - (u - 0.72f) / 0.28f, 3f));
                rect.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            group.alpha = 1f;
            rect.anchoredPosition = Vector2.zero;
        }

        private void AddAnim(Coroutine c)
        {
            if (c != null) activeCoroutines.Add(c);
        }

        private void CancelAllChoreography()
        {
            for (int i = 0; i < activeCoroutines.Count; i++)
            {
                if (activeCoroutines[i] != null)
                    StopCoroutine(activeCoroutines[i]);
            }
            activeCoroutines.Clear();

            if (scoreRollRoutine != null)
            {
                StopCoroutine(scoreRollRoutine);
                scoreRollRoutine = null;
            }
            if (masteryCelebrationRoutine != null)
            {
                StopCoroutine(masteryCelebrationRoutine);
                masteryCelebrationRoutine = null;
            }
            coordinator?.Audio?.StopScheduledSequences();

            if (root != null && root.activeInHierarchy && root.transform is RectTransform rt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        private static void Snap(RectTransform rect, CanvasGroup group)
        {
            if (group != null) group.alpha = 1f;
            if (rect != null)
            {
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
            }
        }

        private static int ComputeScore(int correct, int lives, int seconds) =>
            Mathf.Max(100, correct * 200 + lives * 50 + Mathf.Max(0, 120 - seconds * 2));

        private static int ComputeStars(int correct, int total, int lives)
        {
            if (correct >= total && lives >= MaxLives) return 3;
            if (correct >= Mathf.CeilToInt(total * 0.75f)) return 2;
            return 1;
        }

        private void BuildSessionQuestions(bool shuffleOptions)
        {
            sessionQuestions.Clear();
            QuizQuestionItem[] raw = LoadRawQuestions();
            if (raw == null || raw.Length == 0)
                return;

            for (int i = 0; i < raw.Length; i++)
            {
                QuizQuestionItem item = raw[i];
                if (item == null || item.options == null || item.options.Length < 4)
                    continue;

                var opts = new string[4];
                int[] order = { 0, 1, 2, 3 };
                if (shuffleOptions)
                {
                    for (int k = order.Length - 1; k > 0; k--)
                    {
                        int r = UnityEngine.Random.Range(0, k + 1);
                        (order[k], order[r]) = (order[r], order[k]);
                    }
                }

                int correctMapped = 0;
                for (int j = 0; j < 4; j++)
                {
                    opts[j] = item.options[order[j]];
                    if (order[j] == item.answer)
                        correctMapped = j;
                }

                sessionQuestions.Add(new PreparedQuestion
                {
                    question = item.question,
                    options = opts,
                    correctIndex = correctMapped,
                    explanation = item.explanation
                });
            }
        }

        private static QuizQuestionItem[] LoadRawQuestions()
        {
            if (cachedRawQuestions != null && cachedRawQuestions.Length > 0)
                return cachedRawQuestions;

            TextAsset asset = Resources.Load<TextAsset>("PlantQuiz");
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                QuizQuestionBank bank = JsonUtility.FromJson<QuizQuestionBank>(asset.text);
                if (bank?.questions != null && bank.questions.Length > 0)
                {
                    cachedRawQuestions = bank.questions;
                    return cachedRawQuestions;
                }
            }

            cachedRawQuestions = new[]
            {
                new QuizQuestionItem
                {
                    question = "What does a mung bean seed need to take in first to start germinating?",
                    options = new[] { "Water", "Sunlight", "Soil nutrients", "Carbon dioxide" },
                    answer = 0,
                    explanation = "Germination starts with seed hydration: the seed absorbs water, swells and its coat splits open."
                },
                new QuizQuestionItem
                {
                    question = "Which part is the first to emerge from the seed?",
                    options = new[] { "Radicle (embryonic root)", "Cotyledons", "Hypocotyl", "Lateral roots" },
                    answer = 0,
                    explanation = "The radicle breaks through the seed coat first and grows downward."
                },
                new QuizQuestionItem
                {
                    question = "In the experiment, what happens to the seed with No Water?",
                    options = new[] { "It stays unchanged and does not germinate", "It germinates faster", "It grows a tall pale stem", "It only grows lateral roots" },
                    answer = 0,
                    explanation = "Without water the seed cannot hydrate, so germination never starts."
                },
                new QuizQuestionItem
                {
                    question = "How does a seedling grown with No Light look compared with one grown in light?",
                    options = new[] { "Taller and thinner with a pale yellow stem", "Shorter with dark green leaves", "Exactly the same", "It does not germinate" },
                    answer = 0,
                    explanation = "Seeds can germinate in darkness, but the seedling becomes elongated and pale because it cannot green."
                }
            };
            return cachedRawQuestions;
        }
    }
}