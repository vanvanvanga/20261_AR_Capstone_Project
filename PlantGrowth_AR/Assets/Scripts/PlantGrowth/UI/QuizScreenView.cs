using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full 5-stage Mung Bean Quiz screen:
    /// Confirm (first-time), Review (returning), Active Playing (2x2 tiles, 3 lives, feedback drawer),
    /// OutOfLives (cracked hearts + descending audio), and Summary (arched stars, score tick-up, celebration).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuizScreenView : MonoBehaviour
    {
        private const string DataResource = "PlantQuiz";
        private const int OptionCount = 4;
        private const int MaxLives = 3;

        [Serializable]
        private class QuizData
        {
            public string title;
            public Question[] questions;
        }

        [Serializable]
        private class Question
        {
            public string question;
            public string[] options;
            public int answer;
            public string explanation;
        }

        [Serializable]
        public sealed class AnswerTileRefs
        {
            public RectTransform rect;
            public CanvasGroup group;
            public UIButtonVisual buttonVisual;
            public Image border;
            public Image lip;
            public TMP_Text label;
        }

        [Header("Core & Shared Top Bar")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private BottomTabBarView bottomTabBar;
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject sharedTopBar;
        [SerializeField] private TMP_Text sharedTitleLabel;

        [Header("1. Confirm View (First Time)")]
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private RectTransform confirmIconRect;
        [SerializeField] private CanvasGroup confirmIconGroup;
        [SerializeField] private RectTransform[] confirmStaggerRects = new RectTransform[0];
        [SerializeField] private TMP_Text confirmTitleLabel;
        [SerializeField] private TMP_Text confirmSubtitleLabel;
        [SerializeField] private TMP_Text confirmLivesChipLabel;
        [SerializeField] private TMP_Text confirmQsChipLabel;
        [SerializeField] private TMP_Text confirmTimedChipLabel;
        [SerializeField] private UIButtonVisual startQuizButton;
        [SerializeField] private UIButtonVisual notNowButton;

        [Header("2. Review View (Returning)")]
        [SerializeField] private GameObject reviewPanel;
        [SerializeField] private RectTransform reviewIconRect;
        [SerializeField] private CanvasGroup reviewIconGroup;
        [SerializeField] private RectTransform[] reviewStaggerRects = new RectTransform[0];
        [SerializeField] private TMP_Text reviewTitleLabel;
        [SerializeField] private TMP_Text reviewSubtitleLabel;
        [SerializeField] private TMP_Text lastAttemptHeading;
        [SerializeField] private TMP_Text lastAttemptScoreLabel;
        [SerializeField] private TMP_Text lastAttemptMetaLabel;
        [SerializeField] private TMP_Text bestScoreHeading;
        [SerializeField] private TMP_Text bestScoreValueLabel;
        [SerializeField] private TMP_Text bestScoreMetaLabel;
        [SerializeField] private UIButtonVisual reviewTryAgainButton;
        [SerializeField] private UIButtonVisual reviewBackArButton;

        [Header("3. Active Playing View")]
        [SerializeField] private GameObject playingPanel;
        [SerializeField] private UIButtonVisual exitPlayingButton;
        [SerializeField] private UIMaskedFillBar progressBar;
        [SerializeField] private TMP_Text questionCounterLabel;
        [SerializeField] private Image[] lifeHearts = new Image[MaxLives];
        [SerializeField] private RectTransform questionRect;
        [SerializeField] private CanvasGroup questionGroup;
        [SerializeField] private TMP_Text questionLabel;
        [SerializeField] private AnswerTileRefs[] answerTiles = new AnswerTileRefs[OptionCount];

        [Header("Feedback Drawer")]
        [SerializeField] private GameObject feedbackDrawer;
        [SerializeField] private RectTransform feedbackDrawerRect;
        [SerializeField] private CanvasGroup feedbackDrawerGroup;
        [SerializeField] private Image feedbackDrawerBg;
        [SerializeField] private Image feedbackDrawerBorder;
        [SerializeField] private Image feedbackStatusIcon;
        [SerializeField] private TMP_Text feedbackTitleLabel;
        [SerializeField] private Image feedbackMinusHeartIcon;
        [SerializeField] private TMP_Text feedbackBodyLabel;
        [SerializeField] private UIButtonVisual feedbackContinueButton;

        [Header("4. Out of Lives View")]
        [SerializeField] private GameObject outOfLivesPanel;
        [SerializeField] private RectTransform[] brokenHeartRects = new RectTransform[MaxLives];
        [SerializeField] private CanvasGroup[] brokenHeartGroups = new CanvasGroup[MaxLives];
        [SerializeField] private RectTransform[] outStaggerRects = new RectTransform[0];
        [SerializeField] private TMP_Text outTitleLabel;
        [SerializeField] private TMP_Text outBodyLabel;
        [SerializeField] private UIButtonVisual outRetryButton;
        [SerializeField] private UIButtonVisual outBackArButton;

        [Header("5. Summary View")]
        [SerializeField] private GameObject summaryPanel;
        [SerializeField] private Image[] summaryStarImages = new Image[3];
        [SerializeField] private RectTransform[] summaryStarRects = new RectTransform[3];
        [SerializeField] private CanvasGroup[] summaryStarGroups = new CanvasGroup[3];
        [SerializeField] private TMP_Text summaryScoreLabel;
        [SerializeField] private TMP_Text summaryAccuracyLabel;
        [SerializeField] private TMP_Text summaryTimeLabel;
        [SerializeField] private RectTransform bestScoreCardRect;
        [SerializeField] private CanvasGroup bestScoreCardGroup;
        [SerializeField] private TMP_Text summaryBestScoreLabel;
        [SerializeField] private TMP_Text summaryBestHeading;
        [SerializeField] private RectTransform summaryActionsRect;
        [SerializeField] private CanvasGroup summaryActionsGroup;
        [SerializeField] private UIButtonVisual summaryRetryButton;
        [SerializeField] private UIButtonVisual summaryBackArButton;

        private QuizData data;
        private QuizStage stage = QuizStage.Confirm;
        private QuizStage previousStage = QuizStage.Confirm;
        private int[] questionOrder = Array.Empty<int>();
        private readonly int[] optionOrder = new int[OptionCount];
        private int questionIndex;
        private int lives = MaxLives;
        private int correctCount;
        private int score;
        private float startUnscaledTime;
        private bool answeredCurrent;
        private bool wasTabActive;
        private bool wasConfirmedOnce;
        private Coroutine drawerCoroutine;
        private Coroutine sequenceCoroutine;

        public int TotalQuizQuestions
        {
            get
            {
                EnsureDataLoaded();
                return data != null && data.questions != null && data.questions.Length > 0 ? data.questions.Length : 8;
            }
        }

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            BottomTabBarView tabBar,
            GameObject screenRoot,
            GameObject topBar,
            TMP_Text topTitle,
            GameObject cfmPanel,
            RectTransform cfmIconRect,
            CanvasGroup cfmIconGroup,
            RectTransform[] cfmStagger,
            TMP_Text cfmTitle,
            TMP_Text cfmSub,
            TMP_Text cfmLivesChip,
            TMP_Text cfmQsChip,
            TMP_Text cfmTimedChip,
            UIButtonVisual startBtn,
            UIButtonVisual notNowBtn,
            GameObject revPanel,
            RectTransform revIconRect,
            CanvasGroup revIconGroup,
            RectTransform[] revStagger,
            TMP_Text revTitle,
            TMP_Text revSub,
            TMP_Text lastHead,
            TMP_Text lastScore,
            TMP_Text lastMeta,
            TMP_Text bestHead,
            TMP_Text bestScore,
            TMP_Text bestMeta,
            UIButtonVisual revRetryBtn,
            UIButtonVisual revBackBtn,
            GameObject playPanel,
            UIButtonVisual exitBtn,
            UIMaskedFillBar progBar,
            TMP_Text qCounter,
            Image[] hearts,
            RectTransform qRect,
            CanvasGroup qGroup,
            TMP_Text qText,
            AnswerTileRefs[] tiles,
            GameObject fbDrawer,
            RectTransform fbRect,
            CanvasGroup fbGroup,
            Image fbBg,
            Image fbBorder,
            Image fbStatusImg,
            TMP_Text fbTitle,
            Image fbHeartImg,
            TMP_Text fbBody,
            UIButtonVisual fbContBtn,
            GameObject oolPanel,
            RectTransform[] oolHearts,
            CanvasGroup[] oolHeartGroups,
            RectTransform[] oolStagger,
            TMP_Text oolTitle,
            TMP_Text oolBody,
            UIButtonVisual oolRetryBtn,
            UIButtonVisual oolBackBtn,
            GameObject sumPanel,
            Image[] sumStars,
            RectTransform[] sumStarRs,
            CanvasGroup[] sumStarGs,
            TMP_Text sumScore,
            TMP_Text sumAcc,
            TMP_Text sumTime,
            RectTransform sumBestRect,
            CanvasGroup sumBestGroup,
            TMP_Text sumBestVal,
            TMP_Text sumBestHead,
            RectTransform sumActionsR,
            CanvasGroup sumActionsG,
            UIButtonVisual sumRetryBtn,
            UIButtonVisual sumBackBtn)
        {
            coordinator = hudCoordinator;
            bottomTabBar = tabBar;
            root = screenRoot;
            sharedTopBar = topBar;
            sharedTitleLabel = topTitle;
            confirmPanel = cfmPanel;
            confirmIconRect = cfmIconRect;
            confirmIconGroup = cfmIconGroup;
            confirmStaggerRects = cfmStagger ?? new RectTransform[0];
            confirmTitleLabel = cfmTitle;
            confirmSubtitleLabel = cfmSub;
            confirmLivesChipLabel = cfmLivesChip;
            confirmQsChipLabel = cfmQsChip;
            confirmTimedChipLabel = cfmTimedChip;
            startQuizButton = startBtn;
            notNowButton = notNowBtn;
            reviewPanel = revPanel;
            reviewIconRect = revIconRect;
            reviewIconGroup = revIconGroup;
            reviewStaggerRects = revStagger ?? new RectTransform[0];
            reviewTitleLabel = revTitle;
            reviewSubtitleLabel = revSub;
            lastAttemptHeading = lastHead;
            lastAttemptScoreLabel = lastScore;
            lastAttemptMetaLabel = lastMeta;
            bestScoreHeading = bestHead;
            bestScoreValueLabel = bestScore;
            bestScoreMetaLabel = bestMeta;
            reviewTryAgainButton = revRetryBtn;
            reviewBackArButton = revBackBtn;
            playingPanel = playPanel;
            exitPlayingButton = exitBtn;
            progressBar = progBar;
            questionCounterLabel = qCounter;
            lifeHearts = hearts ?? new Image[MaxLives];
            questionRect = qRect;
            questionGroup = qGroup;
            questionLabel = qText;
            answerTiles = tiles ?? new AnswerTileRefs[OptionCount];
            feedbackDrawer = fbDrawer;
            feedbackDrawerRect = fbRect;
            feedbackDrawerGroup = fbGroup;
            feedbackDrawerBg = fbBg;
            feedbackDrawerBorder = fbBorder;
            feedbackStatusIcon = fbStatusImg;
            feedbackTitleLabel = fbTitle;
            feedbackMinusHeartIcon = fbHeartImg;
            feedbackBodyLabel = fbBody;
            feedbackContinueButton = fbContBtn;
            outOfLivesPanel = oolPanel;
            brokenHeartRects = oolHearts ?? new RectTransform[MaxLives];
            brokenHeartGroups = oolHeartGroups ?? new CanvasGroup[MaxLives];
            outStaggerRects = oolStagger ?? new RectTransform[0];
            outTitleLabel = oolTitle;
            outBodyLabel = oolBody;
            outRetryButton = oolRetryBtn;
            outBackArButton = oolBackBtn;
            summaryPanel = sumPanel;
            summaryStarImages = sumStars ?? new Image[3];
            summaryStarRects = sumStarRs ?? new RectTransform[3];
            summaryStarGroups = sumStarGs ?? new CanvasGroup[3];
            summaryScoreLabel = sumScore;
            summaryAccuracyLabel = sumAcc;
            summaryTimeLabel = sumTime;
            bestScoreCardRect = sumBestRect;
            bestScoreCardGroup = sumBestGroup;
            summaryBestScoreLabel = sumBestVal;
            summaryBestHeading = sumBestHead;
            summaryActionsRect = sumActionsR;
            summaryActionsGroup = sumActionsG;
            summaryRetryButton = sumRetryBtn;
            summaryBackArButton = sumBackBtn;
        }

        private void Awake()
        {
            EnsureDataLoaded();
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

            startQuizButton?.Button?.onClick.AddListener(StartNewQuiz);
            notNowButton?.Button?.onClick.AddListener(GoBackToAr);
            reviewTryAgainButton?.Button?.onClick.AddListener(StartNewQuiz);
            reviewBackArButton?.Button?.onClick.AddListener(GoBackToAr);
            exitPlayingButton?.Button?.onClick.AddListener(OnExitPlayingClicked);
            feedbackContinueButton?.Button?.onClick.AddListener(OnFeedbackContinueClicked);
            outRetryButton?.Button?.onClick.AddListener(StartNewQuiz);
            outBackArButton?.Button?.onClick.AddListener(GoBackToAr);
            summaryRetryButton?.Button?.onClick.AddListener(StartNewQuiz);
            summaryBackArButton?.Button?.onClick.AddListener(GoBackToAr);

            for (int i = 0; i < answerTiles.Length; i++)
            {
                int tileIdx = i;
                answerTiles[i]?.buttonVisual?.Button?.onClick.AddListener(() => OnOptionClicked(tileIdx));
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged -= OnStateChanged;
                if (coordinator.Progress != null)
                    coordinator.Progress.Changed -= OnProgressChanged;
            }

            startQuizButton?.Button?.onClick.RemoveListener(StartNewQuiz);
            notNowButton?.Button?.onClick.RemoveListener(GoBackToAr);
            reviewTryAgainButton?.Button?.onClick.RemoveListener(StartNewQuiz);
            reviewBackArButton?.Button?.onClick.RemoveListener(GoBackToAr);
            exitPlayingButton?.Button?.onClick.RemoveListener(OnExitPlayingClicked);
            feedbackContinueButton?.Button?.onClick.RemoveListener(OnFeedbackContinueClicked);
            outRetryButton?.Button?.onClick.RemoveListener(StartNewQuiz);
            outBackArButton?.Button?.onClick.RemoveListener(GoBackToAr);
            summaryRetryButton?.Button?.onClick.RemoveListener(StartNewQuiz);
            summaryBackArButton?.Button?.onClick.RemoveListener(GoBackToAr);

            for (int i = 0; i < answerTiles.Length; i++)
                answerTiles[i]?.buttonVisual?.Button?.onClick.RemoveAllListeners();

            bottomTabBar?.SetHiddenForActiveQuiz(false);
        }

        private void EnsureDataLoaded()
        {
            if (data != null && data.questions != null && data.questions.Length > 0)
                return;

            TextAsset asset = Resources.Load<TextAsset>(DataResource);
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
                data = JsonUtility.FromJson<QuizData>(asset.text);
        }

        private void OnProgressChanged()
        {
            if (coordinator == null)
                return;

            bool confirmed = coordinator.Progress != null && coordinator.Progress.QuizConfirmedOnce;
            if (wasConfirmedOnce && !confirmed && stage != QuizStage.Confirm)
            {
                stage = QuizStage.Confirm;
                if (wasTabActive)
                    ApplyStageVisibility(animate: false);
            }
            wasConfirmedOnce = confirmed;
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool active = snapshot.ActiveTab == AppTab.Quiz && snapshot.SystemState == SystemSubState.None;
            UIScreenRouter.SetVisible(this, root, active, ScreenTransition.Crossfade);

            if (!active)
            {
                if (wasTabActive)
                {
                    wasTabActive = false;
                    bottomTabBar?.SetHiddenForActiveQuiz(false);
                    StopActiveSequences();
                }
                return;
            }

            bool justOpened = !wasTabActive;
            wasTabActive = true;
            if (justOpened)
            {
                bool confirmedOnce = coordinator?.Progress != null && coordinator.Progress.QuizConfirmedOnce;
                wasConfirmedOnce = confirmedOnce;
                stage = confirmedOnce ? QuizStage.Review : QuizStage.Confirm;
                ApplyStageVisibility(animate: true);
            }
        }

        private void GoBackToAr()
        {
            StopActiveSequences();
            bottomTabBar?.SetHiddenForActiveQuiz(false);
            coordinator?.SetActiveTab(AppTab.ARLab);
        }

        private void ReturnToLandingStage()
        {
            StopActiveSequences();
            bool confirmedOnce = coordinator?.Progress != null && coordinator.Progress.QuizConfirmedOnce;
            stage = confirmedOnce ? QuizStage.Review : QuizStage.Confirm;
            ApplyStageVisibility(animate: true);
        }

        private void OnExitPlayingClicked()
        {
            if (coordinator == null)
                return;

            UITextCatalog.QuizText q = coordinator.Text.quiz;
            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            coordinator.RequestConfirmation(new ConfirmDialogRequest
            {
                Title = q.exitTitle,
                Body = q.exitBody,
                ConfirmLabel = q.exitConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = ReturnToLandingStage
            });
        }

        private void StartNewQuiz()
        {
            EnsureDataLoaded();
            if (data == null || data.questions == null || data.questions.Length == 0 || coordinator == null)
                return;

            StopActiveSequences();
            coordinator.Progress?.SetQuizConfirmedOnce(true);
            wasConfirmedOnce = true;

            int count = data.questions.Length;
            questionOrder = new int[count];
            for (int i = 0; i < count; i++)
                questionOrder[i] = i;
            Shuffle(questionOrder);

            questionIndex = 0;
            lives = MaxLives;
            correctCount = 0;
            score = 0;
            startUnscaledTime = Time.unscaledTime;
            answeredCurrent = false;

            stage = QuizStage.Playing;
            ApplyStageVisibility(animate: true);
            BindCurrentQuestion();
        }

        private void OnOptionClicked(int tileIndex)
        {
            if (answeredCurrent || data == null || questionIndex >= questionOrder.Length || coordinator == null)
                return;

            answeredCurrent = true;
            Question q = data.questions[questionOrder[questionIndex]];
            int chosenOption = optionOrder[tileIndex];
            bool isCorrect = chosenOption == q.answer;

            if (isCorrect)
            {
                correctCount++;
                score += 100;
            }
            else
            {
                lives = Mathf.Max(0, lives - 1);
            }

            coordinator.Audio?.PlayQuizFeedback(isCorrect);
            UITheme theme = coordinator.Theme;

            for (int i = 0; i < answerTiles.Length; i++)
            {
                AnswerTileRefs tile = answerTiles[i];
                if (tile == null)
                    continue;

                int mappedOpt = optionOrder[i];
                bool isAnswer = mappedOpt == q.answer;
                if (theme != null)
                {
                    if (isAnswer)
                    {
                        tile.buttonVisual?.ConfigureColors(theme.mossWash, theme.mossDark, theme.mossWash, theme.mossDark, theme.moss);
                        tile.buttonVisual?.WireSticker(tile.buttonVisual.FaceRect, tile.lip, UIButtonVisual.PressStyle.StickerLip, theme.moss);
                    }
                    else if (i == tileIndex && !isCorrect)
                    {
                        tile.buttonVisual?.ConfigureColors(theme.brickTint, theme.brickDark, theme.brickTint, theme.brickDark, theme.brickRed);
                        tile.buttonVisual?.WireSticker(tile.buttonVisual.FaceRect, tile.lip, UIButtonVisual.PressStyle.StickerLip, theme.brickRed);
                    }
                }
                tile.buttonVisual?.SetInteractable(false);
            }

            if (!isCorrect && tileIndex >= 0 && tileIndex < answerTiles.Length && answerTiles[tileIndex]?.rect != null)
                UITransitionHelper.ShakeHorizontal(this, answerTiles[tileIndex].rect, 16f, 0.38f);

            RefreshHeartsVisual();
            ShowFeedbackDrawer(isCorrect, q.explanation);
        }

        private void OnFeedbackContinueClicked()
        {
            if (feedbackDrawer != null)
                feedbackDrawer.SetActive(false);

            if (lives <= 0)
            {
                EnterOutOfLivesStage();
                return;
            }

            if (questionIndex + 1 >= questionOrder.Length)
            {
                EnterSummaryStage();
                return;
            }

            questionIndex++;
            answeredCurrent = false;
            BindCurrentQuestion();
        }

        private void BindCurrentQuestion()
        {
            if (data == null || questionOrder.Length == 0 || coordinator == null)
                return;

            Question q = data.questions[questionOrder[questionIndex]];
            int total = questionOrder.Length;
            float progressRatio = (questionIndex + 0.5f) / Mathf.Max(1, total);
            progressBar?.SetProgress(progressRatio);
            if (questionCounterLabel != null)
                questionCounterLabel.text = $"{questionIndex + 1}/{total}";

            RefreshHeartsVisual();

            if (questionLabel != null)
                questionLabel.text = q.question;
            UITransitionHelper.MaskRevealUp(this, questionRect, questionGroup, 48f, 0.44f, 0.05f);

            for (int i = 0; i < OptionCount; i++)
                optionOrder[i] = i;
            Shuffle(optionOrder);

            UITheme theme = coordinator.Theme;
            for (int i = 0; i < answerTiles.Length && i < OptionCount; i++)
            {
                AnswerTileRefs tile = answerTiles[i];
                if (tile == null)
                    continue;

                int mapped = optionOrder[i];
                string optText = q.options != null && mapped < q.options.Length ? q.options[mapped] : string.Empty;
                if (tile.label != null)
                    tile.label.text = optText;

                if (tile.buttonVisual != null)
                {
                    if (theme != null)
                    {
                        tile.buttonVisual.ConfigureColors(theme.ivory, theme.espresso, theme.sandWash, theme.chestnut, theme.sandstone);
                        tile.buttonVisual.WireSticker(tile.buttonVisual.FaceRect, tile.lip, UIButtonVisual.PressStyle.StickerLip, theme.sandstoneLip);
                    }
                    tile.buttonVisual.SetSelected(false);
                    tile.buttonVisual.SetInteractable(true);
                }

                UITransitionHelper.FadeSlideUp(this, tile.rect, tile.group, 36f, 0.96f, 0.34f, 0.08f + i * 0.055f);
            }

            if (feedbackDrawer != null)
                feedbackDrawer.SetActive(false);
        }

        private void ShowFeedbackDrawer(bool isCorrect, string explanation)
        {
            if (feedbackDrawer == null || coordinator == null)
                return;

            UITextCatalog.QuizText qt = coordinator.Text.quiz;
            UITheme theme = coordinator.Theme;

            bool outOfLives = !isCorrect && lives <= 0;
            bool isLast = questionIndex + 1 >= questionOrder.Length;

            if (feedbackTitleLabel != null)
            {
                feedbackTitleLabel.text = isCorrect
                    ? qt.correctTitle
                    : (outOfLives ? qt.incorrectOutOfLives : qt.incorrectMinusLifeFormat);
                if (theme != null)
                    feedbackTitleLabel.color = isCorrect ? (Color)theme.mossDark : (Color)theme.brickDark;
            }

            if (feedbackMinusHeartIcon != null)
                feedbackMinusHeartIcon.gameObject.SetActive(!isCorrect && !outOfLives);

            if (feedbackStatusIcon != null && theme != null)
                feedbackStatusIcon.sprite = isCorrect ? theme.iconCheckFilled : theme.iconCloseFilled;

            if (feedbackBodyLabel != null)
                feedbackBodyLabel.text = explanation ?? string.Empty;

            if (feedbackDrawerBg != null && feedbackDrawerBorder != null && theme != null)
            {
                feedbackDrawerBg.color = isCorrect ? (Color)theme.mossWash : (Color)theme.brickTint;
                feedbackDrawerBorder.color = isCorrect ? (Color)theme.moss : (Color)theme.brickRed;
            }

            if (feedbackContinueButton != null)
            {
                string btnText = outOfLives ? qt.seeResultBtn : (isLast ? qt.finishBtn : qt.continueBtn);
                feedbackContinueButton.SetLabel(btnText);
                if (theme != null)
                {
                    Color fill = isCorrect ? (Color)theme.moss : (Color)theme.brickRed;
                    Color lip = isCorrect ? (Color)theme.mossDark : (Color)theme.brickDark;
                    feedbackContinueButton.ConfigureColors(fill, Color.white, lip, Color.white, lip);
                    feedbackContinueButton.WireSticker(feedbackContinueButton.FaceRect, feedbackContinueButton.LipImage,
                        UIButtonVisual.PressStyle.StickerLip, lip);
                }
            }

            if (drawerCoroutine != null)
                StopCoroutine(drawerCoroutine);

            feedbackDrawer.SetActive(true);
            UITransitionHelper.Fade(this, feedbackDrawerGroup, 0f, 1f, 0.22f);
            drawerCoroutine = UITransitionHelper.SlideAnchored(this, feedbackDrawerRect, new Vector2(0f, -260f), Vector2.zero, 0.26f);
        }

        private void EnterOutOfLivesStage()
        {
            stage = QuizStage.OutOfLives;
            coordinator?.Progress?.RecordQuizOutOfLives(correctCount);
            coordinator?.Audio?.PlayOutOfLivesSequence();
            ApplyStageVisibility(animate: true);
        }

        private void EnterSummaryStage()
        {
            stage = QuizStage.Summary;
            int total = Mathf.Max(1, questionOrder.Length);
            int elapsedSec = Mathf.Max(1, Mathf.RoundToInt(Time.unscaledTime - startUnscaledTime));
            int stars = correctCount >= total ? 3 : correctCount >= Mathf.CeilToInt(total * 0.65f) ? 2 : correctCount > 0 ? 1 : 0;
            bool fullMastery = correctCount >= total;

            coordinator?.Progress?.RecordQuizCompletion(score, correctCount, total, elapsedSec, stars, fullMastery);
            ApplyStageVisibility(animate: true);
            PlaySummaryChoreography(score, correctCount, total, elapsedSec, stars, fullMastery);
        }

        private void ApplyStageVisibility(bool animate)
        {
            bool isPlaying = stage == QuizStage.Playing;
            bottomTabBar?.SetHiddenForActiveQuiz(isPlaying);

            if (sharedTopBar != null)
                sharedTopBar.SetActive(true);

            bool animateStage = animate && Application.isPlaying && isActiveAndEnabled && previousStage != stage;
            bool enteringPlaying = stage == QuizStage.Playing && previousStage != QuizStage.Playing;
            bool leavingPlaying = stage != QuizStage.Playing && previousStage == QuizStage.Playing;
            previousStage = stage;

            ScreenTransition inKind = !animateStage
                ? ScreenTransition.Instant
                : enteringPlaying
                    ? ScreenTransition.QuizSlideScaleInRight
                    : leavingPlaying
                        ? ScreenTransition.QuizSlideScaleInLeft
                        : ScreenTransition.Crossfade;

            ScreenTransition outKind = !animateStage
                ? ScreenTransition.Instant
                : enteringPlaying
                    ? ScreenTransition.QuizSlideScaleOutLeft
                    : leavingPlaying
                        ? ScreenTransition.QuizSlideScaleOutRight
                        : ScreenTransition.Crossfade;

            RouteQuizPanel(confirmPanel, stage == QuizStage.Confirm, inKind, outKind);
            RouteQuizPanel(reviewPanel, stage == QuizStage.Review, inKind, outKind);
            RouteQuizPanel(playingPanel, isPlaying, inKind, outKind);
            RouteQuizPanel(outOfLivesPanel, stage == QuizStage.OutOfLives, inKind, outKind);
            RouteQuizPanel(summaryPanel, stage == QuizStage.Summary, inKind, outKind);

            if (coordinator == null)
                return;

            UITextCatalog.QuizText qt = coordinator.Text.quiz;
            if (sharedTitleLabel != null)
                sharedTitleLabel.text = qt.title;

            if (stage == QuizStage.Confirm)
            {
                if (confirmTitleLabel != null)
                    confirmTitleLabel.text = qt.confirmTitle;
                if (confirmSubtitleLabel != null)
                    confirmSubtitleLabel.text = qt.confirmSubtitle;
                if (confirmLivesChipLabel != null)
                    confirmLivesChipLabel.text = UITextCatalog.SafeFormat(qt.livesChipFormat, MaxLives);
                if (confirmQsChipLabel != null)
                    confirmQsChipLabel.text = UITextCatalog.SafeFormat(qt.questionsChipFormat, TotalQuizQuestions);
                if (confirmTimedChipLabel != null)
                    confirmTimedChipLabel.text = qt.timedChip;
                startQuizButton?.SetLabel(qt.startQuiz);
                notNowButton?.SetLabel(qt.notNow);

                if (animate)
                {
                    UITransitionHelper.PopOvershoot(this, confirmIconRect, confirmIconGroup, 0.55f, 1.12f, 0.44f, 0.02f);
                    StaggerRects(confirmStaggerRects, 0.08f);
                }
            }
            else if (stage == QuizStage.Review)
            {
                PlayerProgressStore p = coordinator.Progress;
                int total = TotalQuizQuestions;
                if (reviewTitleLabel != null)
                    reviewTitleLabel.text = qt.reviewTitle;
                if (reviewSubtitleLabel != null)
                    reviewSubtitleLabel.text = qt.reviewSubtitle;
                if (lastAttemptHeading != null)
                    lastAttemptHeading.text = qt.lastAttempt;
                if (lastAttemptScoreLabel != null)
                    lastAttemptScoreLabel.text = p != null ? p.QuizLastScore.ToString() : "0";
                if (lastAttemptMetaLabel != null)
                {
                    int lastCorrect = p != null ? p.QuizLastCorrect : 0;
                    int lastTotal = p != null && p.QuizLastTotal > 0 ? p.QuizLastTotal : total;
                    int lastSec = p != null ? p.QuizLastSeconds : 0;
                    lastAttemptMetaLabel.text =
                        $"{UITextCatalog.SafeFormat(qt.accuracyFormat, lastCorrect, lastTotal)} · {UITextCatalog.SafeFormat(qt.secondsFormat, lastSec)}";
                }
                if (bestScoreHeading != null)
                    bestScoreHeading.text = qt.bestScore;
                if (bestScoreValueLabel != null)
                    bestScoreValueLabel.text = p != null ? p.QuizBestScore.ToString() : "0";
                if (bestScoreMetaLabel != null)
                {
                    int bestCorrect = p != null ? p.QuizBestCorrect : 0;
                    bestScoreMetaLabel.text = UITextCatalog.SafeFormat(qt.accuracyFormat, bestCorrect, total);
                }
                reviewTryAgainButton?.SetLabel(qt.tryAgain);
                reviewBackArButton?.SetLabel(qt.backToAr);

                if (animate)
                {
                    UITransitionHelper.PopOvershoot(this, reviewIconRect, reviewIconGroup, 0.55f, 1.12f, 0.44f, 0.02f);
                    StaggerRects(reviewStaggerRects, 0.08f);
                }
            }
            else if (stage == QuizStage.OutOfLives)
            {
                int total = Mathf.Max(1, questionOrder.Length);
                if (outTitleLabel != null)
                    outTitleLabel.text = qt.outOfLivesTitle;
                if (outBodyLabel != null)
                    outBodyLabel.text = UITextCatalog.SafeFormat(qt.outOfLivesBodyFormat, questionIndex + 1, total);
                outRetryButton?.SetLabel(qt.tryAgain);
                outBackArButton?.SetLabel(qt.backToAr);

                if (animate)
                {
                    for (int i = 0; i < brokenHeartRects.Length; i++)
                        UITransitionHelper.PopOvershoot(this, brokenHeartRects[i], brokenHeartGroups[i], 0.45f, 1.16f, 0.42f, 0.12f + i * 0.22f);
                    StaggerRects(outStaggerRects, 0.36f);
                }
            }
        }

        private void PlaySummaryChoreography(int finalScore, int correct, int total, int elapsedSec, int stars, bool fullMastery)
        {
            if (coordinator == null)
                return;

            UITextCatalog.QuizText qt = coordinator.Text.quiz;
            UITheme theme = coordinator.Theme;
            PlayerProgressStore p = coordinator.Progress;

            if (summaryAccuracyLabel != null)
                summaryAccuracyLabel.text = UITextCatalog.SafeFormat(qt.accuracyFormat, correct, total);
            if (summaryTimeLabel != null)
                summaryTimeLabel.text = UITextCatalog.SafeFormat(qt.secondsFormat, elapsedSec);
            if (summaryBestHeading != null)
                summaryBestHeading.text = qt.bestScore;
            if (summaryBestScoreLabel != null)
                summaryBestScoreLabel.text = p != null ? p.QuizBestScore.ToString() : finalScore.ToString();
            summaryRetryButton?.SetLabel(qt.tryAgain);
            summaryBackArButton?.SetLabel(qt.backToAr);

            for (int i = 0; i < summaryStarImages.Length; i++)
            {
                bool earned = (i + 1) <= stars;
                if (summaryStarImages[i] != null && theme != null)
                    summaryStarImages[i].sprite = earned ? theme.iconStarEarned : theme.iconStarEmpty;

                UITransitionHelper.PopOvershoot(
                    this,
                    summaryStarRects[i],
                    summaryStarGroups[i],
                    0.38f, 1.18f, 0.44f, 0.12f + i * 0.26f, -12f);
            }

            coordinator.Audio?.PlayQuizStarSequence(stars);

            UITransitionHelper.CountUpInt(
                this,
                summaryScoreLabel,
                finalScore,
                0.58f,
                1.14f,
                t => coordinator.Audio?.PlayScoreTick(t),
                () => coordinator.Audio?.PlayScoreLanding());

            UITransitionHelper.FadeSlideUp(this, bestScoreCardRect, bestScoreCardGroup, 28f, 0.88f, 0.38f, 1.42f);
            UITransitionHelper.FadeSlideUp(this, summaryActionsRect, summaryActionsGroup, 36f, 0.98f, 0.34f, 1.82f);

            if (fullMastery && Application.isPlaying && isActiveAndEnabled)
            {
                sequenceCoroutine = StartCoroutine(DelayedMasteryCelebration(
                    correct, total, UITextCatalog.SafeFormat(qt.secondsFormat, elapsedSec)));
            }
        }

        private void RouteQuizPanel(GameObject panel, bool targetVisible, ScreenTransition inKind, ScreenTransition outKind)
        {
            if (panel == null)
                return;
            UIScreenRouter.SetVisible(this, panel, targetVisible, targetVisible ? inKind : outKind);
        }

        private IEnumerator DelayedMasteryCelebration(int correct, int total, string formattedTime)
        {
            float wait = 0f;
            while (wait < 2.35f)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }
            if (wasTabActive && stage == QuizStage.Summary)
                coordinator?.TriggerQuizMasteryCelebration(correct, total, formattedTime);
            sequenceCoroutine = null;
        }

        private void RefreshHeartsVisual()
        {
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            if (theme == null || lifeHearts == null)
                return;

            for (int i = 0; i < lifeHearts.Length; i++)
            {
                if (lifeHearts[i] == null)
                    continue;
                bool full = i < lives;
                lifeHearts[i].sprite = full ? theme.iconHeartFull : theme.iconHeartEmpty;
                lifeHearts[i].color = full ? (Color)theme.brickRed : (Color)theme.taupe;
            }
        }

        private void StaggerRects(RectTransform[] rects, float baseDelay)
        {
            if (rects == null)
                return;

            for (int i = 0; i < rects.Length; i++)
            {
                RectTransform r = rects[i];
                if (r == null)
                    continue;
                UITransitionHelper.FadeSlideUp(this, r, UITransitionHelper.EnsureCanvasGroup(r.gameObject), 32f, 0.96f, 0.36f, baseDelay + i * 0.08f);
            }
        }

        private void StopActiveSequences()
        {
            if (drawerCoroutine != null)
            {
                StopCoroutine(drawerCoroutine);
                drawerCoroutine = null;
            }
            if (sequenceCoroutine != null)
            {
                StopCoroutine(sequenceCoroutine);
                sequenceCoroutine = null;
            }
            coordinator?.Audio?.StopScheduledSequences();
        }

        private static void Shuffle(int[] array)
        {
            for (int i = array.Length - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (array[i], array[j]) = (array[j], array[i]);
            }
        }
    }
}
