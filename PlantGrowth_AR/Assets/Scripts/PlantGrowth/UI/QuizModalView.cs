using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Interactive Mung Bean Germination Quiz modal with segmented progress, icon+color feedback, and missed-question review.</summary>
    [DisallowMultipleComponent]
    public sealed class QuizModalView : MonoBehaviour
    {
        private const string DataResource = "PlantQuiz";
        private const int OptionCount = 4;
        private static readonly string[] Letters = { "A", "B", "C", "D" };

        [Serializable]
        public sealed class QuizOptionRefs
        {
            public Button button;
            public Image background;
            public Image border;
            public Image badgeBg;
            public TMP_Text badgeLetter;
            public Image badgeIcon;
            public TMP_Text optionLabel;

            public bool IsWired => button != null && background != null && border != null &&
                                   badgeBg != null && badgeLetter != null && badgeIcon != null && optionLabel != null;
        }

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

        private readonly struct MissedRecord
        {
            public readonly string Question;
            public readonly string Chosen;
            public readonly string Correct;
            public readonly string Explanation;

            public MissedRecord(string question, string chosen, string correct, string explanation)
            {
                Question = question;
                Chosen = chosen;
                Correct = correct;
                Explanation = explanation;
            }
        }

        [Header("Core & Header")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private TMP_Text scoreBadgeText;
        [SerializeField] private UIButtonVisual closeButton;

        [Header("Segmented Progress")]
        [SerializeField] private Transform progressSegmentsRoot;
        [SerializeField] private Image segmentTemplate;

        [Header("Question View")]
        [SerializeField] private ScrollRect contentScroll;
        [SerializeField] private GameObject questionViewRoot;
        [SerializeField] private TMP_Text questionLabel;
        [SerializeField] private QuizOptionRefs[] options = new QuizOptionRefs[OptionCount];
        [SerializeField] private GameObject feedbackCard;
        [SerializeField] private Image feedbackBg;
        [SerializeField] private Image feedbackIcon;
        [SerializeField] private TMP_Text feedbackHeading;
        [SerializeField] private TMP_Text feedbackBody;
        [SerializeField] private UIButtonVisual nextButton;

        [Header("Summary & Review")]
        [SerializeField] private GameObject summaryViewRoot;
        [SerializeField] private TMP_Text summaryScoreLabel;
        [SerializeField] private TMP_Text summaryAccuracyLabel;
        [SerializeField] private TMP_Text summaryMessageLabel;
        [SerializeField] private GameObject perfectBanner;
        [SerializeField] private Transform reviewListRoot;
        [SerializeField] private GameObject reviewCardTemplate;
        [SerializeField] private UIButtonVisual retryButton;
        [SerializeField] private UIButtonVisual backToArButton;

        [Header("Exit Confirmation")]
        [SerializeField] private GameObject exitConfirmOverlay;
        [SerializeField] private Button exitBackdropButton;
        [SerializeField] private UIButtonVisual keepGoingButton;
        [SerializeField] private UIButtonVisual confirmExitButton;

        private QuizData data;
        private readonly List<Image> segments = new();
        private readonly List<GameObject> spawnedReviewCards = new();
        private readonly List<MissedRecord> missedRecords = new();
        private int[] questionOrder = Array.Empty<int>();
        private int[] segmentResults = Array.Empty<int>();
        private readonly int[] optionOrder = new int[OptionCount];
        private int questionStep;
        private int answeredCount;
        private int score;
        private bool answered;
        private bool finished;
        private bool wasOpen;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            TMP_Text title,
            TMP_Text progress,
            TMP_Text scoreBadge,
            UIButtonVisual close,
            Transform segmentsRoot,
            Image segTemplate,
            ScrollRect scroll,
            GameObject questionView,
            TMP_Text questionTxt,
            QuizOptionRefs[] optionRefs,
            GameObject fbCard,
            Image fbBg,
            Image fbIcon,
            TMP_Text fbHeading,
            TMP_Text fbBody,
            UIButtonVisual next,
            GameObject summaryView,
            TMP_Text sumScore,
            TMP_Text sumAccuracy,
            TMP_Text sumMessage,
            GameObject perfect,
            Transform reviewRoot,
            GameObject reviewTemplate,
            UIButtonVisual retry,
            UIButtonVisual backToAr,
            GameObject exitOverlay,
            Button exitBackdrop,
            UIButtonVisual keepGoing,
            UIButtonVisual confirmExit)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            titleLabel = title;
            progressText = progress;
            scoreBadgeText = scoreBadge;
            closeButton = close;
            progressSegmentsRoot = segmentsRoot;
            segmentTemplate = segTemplate;
            contentScroll = scroll;
            questionViewRoot = questionView;
            questionLabel = questionTxt;
            options = optionRefs;
            feedbackCard = fbCard;
            feedbackBg = fbBg;
            feedbackIcon = fbIcon;
            feedbackHeading = fbHeading;
            feedbackBody = fbBody;
            nextButton = next;
            summaryViewRoot = summaryView;
            summaryScoreLabel = sumScore;
            summaryAccuracyLabel = sumAccuracy;
            summaryMessageLabel = sumMessage;
            perfectBanner = perfect;
            reviewListRoot = reviewRoot;
            reviewCardTemplate = reviewTemplate;
            retryButton = retry;
            backToArButton = backToAr;
            exitConfirmOverlay = exitOverlay;
            exitBackdropButton = exitBackdrop;
            keepGoingButton = keepGoing;
            confirmExitButton = confirmExit;
        }

        public bool IsFullyWired(out string missing)
        {
            var checks = new (string name, UnityEngine.Object obj)[]
            {
                (nameof(coordinator), coordinator),
                (nameof(root), root),
                (nameof(titleLabel), titleLabel),
                (nameof(progressText), progressText),
                (nameof(scoreBadgeText), scoreBadgeText),
                (nameof(closeButton), closeButton),
                (nameof(progressSegmentsRoot), progressSegmentsRoot),
                (nameof(segmentTemplate), segmentTemplate),
                (nameof(contentScroll), contentScroll),
                (nameof(questionViewRoot), questionViewRoot),
                (nameof(questionLabel), questionLabel),
                (nameof(feedbackCard), feedbackCard),
                (nameof(feedbackBg), feedbackBg),
                (nameof(feedbackIcon), feedbackIcon),
                (nameof(feedbackHeading), feedbackHeading),
                (nameof(feedbackBody), feedbackBody),
                (nameof(nextButton), nextButton),
                (nameof(summaryViewRoot), summaryViewRoot),
                (nameof(summaryScoreLabel), summaryScoreLabel),
                (nameof(summaryAccuracyLabel), summaryAccuracyLabel),
                (nameof(summaryMessageLabel), summaryMessageLabel),
                (nameof(perfectBanner), perfectBanner),
                (nameof(reviewListRoot), reviewListRoot),
                (nameof(reviewCardTemplate), reviewCardTemplate),
                (nameof(retryButton), retryButton),
                (nameof(backToArButton), backToArButton),
                (nameof(exitConfirmOverlay), exitConfirmOverlay),
                (nameof(exitBackdropButton), exitBackdropButton),
                (nameof(keepGoingButton), keepGoingButton),
                (nameof(confirmExitButton), confirmExitButton)
            };

            foreach (var (name, obj) in checks)
            {
                if (obj == null)
                {
                    missing = name;
                    return false;
                }
            }

            if (options == null || options.Length != OptionCount)
            {
                missing = nameof(options);
                return false;
            }

            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] == null || !options[i].IsWired)
                {
                    missing = $"{nameof(options)}[{i}]";
                    return false;
                }
            }

            missing = string.Empty;
            return true;
        }

        private void Awake()
        {
            LoadQuizData();
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            closeButton?.Button.onClick.AddListener(RequestClose);
            nextButton?.Button.onClick.AddListener(OnNextClicked);
            retryButton?.Button.onClick.AddListener(RestartQuiz);
            backToArButton?.Button.onClick.AddListener(ForceClose);
            exitBackdropButton?.onClick.AddListener(CancelExit);
            keepGoingButton?.Button.onClick.AddListener(CancelExit);
            confirmExitButton?.Button.onClick.AddListener(ForceClose);

            for (int i = 0; i < OptionCount; i++)
            {
                int slot = i;
                if (options[i] != null && options[i].button != null)
                    options[i].button.onClick.AddListener(() => Choose(slot));
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            closeButton?.Button.onClick.RemoveListener(RequestClose);
            nextButton?.Button.onClick.RemoveListener(OnNextClicked);
            retryButton?.Button.onClick.RemoveListener(RestartQuiz);
            backToArButton?.Button.onClick.RemoveListener(ForceClose);
            exitBackdropButton?.onClick.RemoveListener(CancelExit);
            keepGoingButton?.Button.onClick.RemoveListener(CancelExit);
            confirmExitButton?.Button.onClick.RemoveListener(ForceClose);

            for (int i = 0; i < OptionCount; i++)
                options[i]?.button?.onClick.RemoveAllListeners();

            wasOpen = false;
            StopModalAnims();
        }

        private Coroutine modalFadeCoroutine;
        private Coroutine feedbackPopCoroutine;

        private void StopModalAnims()
        {
            if (modalFadeCoroutine != null)
            {
                StopCoroutine(modalFadeCoroutine);
                modalFadeCoroutine = null;
            }
            if (feedbackPopCoroutine != null)
            {
                StopCoroutine(feedbackPopCoroutine);
                feedbackPopCoroutine = null;
            }
        }

        private void LoadQuizData()
        {
            if (data != null && data.questions != null && data.questions.Length > 0)
                return;

            TextAsset json = Resources.Load<TextAsset>(DataResource);
            if (json != null)
                data = JsonUtility.FromJson<QuizData>(json.text);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Quiz;
            if (root != null)
                root.SetActive(open);

            if (!open)
            {
                wasOpen = false;
                StopModalAnims();
                CancelExit();
                return;
            }

            if (!wasOpen)
            {
                wasOpen = true;
                CancelExit();
                RestartQuiz();
                if (root != null)
                {
                    if (modalFadeCoroutine != null)
                        StopCoroutine(modalFadeCoroutine);
                    modalFadeCoroutine = UITransitionHelper.Fade(this, UITransitionHelper.EnsureCanvasGroup(root), 0f, 1f, 0.18f);
                }
            }
        }

        private void RestartQuiz()
        {
            LoadQuizData();

            if (titleLabel != null)
                titleLabel.text = data != null && !string.IsNullOrEmpty(data.title) ? data.title : "Mung Bean Quiz";

            if (data == null || data.questions == null || data.questions.Length == 0)
            {
                if (questionViewRoot != null)
                    questionViewRoot.SetActive(true);
                if (summaryViewRoot != null)
                    summaryViewRoot.SetActive(false);
                if (questionLabel != null)
                    questionLabel.text = "Quiz questions could not be loaded from Resources/PlantQuiz.json.";
                if (feedbackCard != null)
                    feedbackCard.SetActive(false);
                for (int i = 0; i < OptionCount; i++)
                    options[i]?.button?.gameObject.SetActive(false);
                nextButton?.SetInteractable(false);
                return;
            }

            int total = data.questions.Length;
            questionOrder = new int[total];
            segmentResults = new int[total];
            for (int i = 0; i < total; i++)
                questionOrder[i] = i;
            Shuffle(questionOrder);

            questionStep = 0;
            answeredCount = 0;
            score = 0;
            answered = false;
            finished = false;
            missedRecords.Clear();

            EnsureSegments(total);
            ShowCurrentQuestion();
        }

        private void ShowCurrentQuestion()
        {
            answered = false;
            int total = questionOrder.Length;
            Question q = data.questions[questionOrder[questionStep]];

            if (questionViewRoot != null)
                questionViewRoot.SetActive(true);
            if (summaryViewRoot != null)
                summaryViewRoot.SetActive(false);

            if (progressText != null)
                progressText.text = $"Question {questionStep + 1} of {total}";
            if (scoreBadgeText != null)
                scoreBadgeText.text = $"Score {score}";
            if (questionLabel != null)
                questionLabel.text = q.question;

            for (int i = 0; i < OptionCount; i++)
                optionOrder[i] = i;
            Shuffle(optionOrder);

            UITheme theme = coordinator != null ? coordinator.Theme : null;
            for (int slot = 0; slot < OptionCount; slot++)
            {
                QuizOptionRefs opt = options[slot];
                if (opt == null)
                    continue;

                int rawIndex = optionOrder[slot];
                bool exists = q.options != null && rawIndex < q.options.Length;
                opt.button.gameObject.SetActive(exists);
                if (!exists)
                    continue;

                opt.button.interactable = true;
                opt.optionLabel.text = q.options[rawIndex];
                opt.badgeLetter.gameObject.SetActive(true);
                opt.badgeLetter.text = Letters[slot];
                opt.badgeIcon.gameObject.SetActive(false);

                if (theme != null)
                {
                    opt.background.color = theme.modalSurface;
                    opt.border.color = theme.modalBorder;
                    opt.optionLabel.color = theme.modalInk;
                    opt.badgeBg.color = theme.modalSurfaceSubtle;
                    opt.badgeLetter.color = theme.modalInk;
                }
            }

            if (feedbackCard != null)
                feedbackCard.SetActive(false);

            if (nextButton != null)
            {
                nextButton.SetLabel(questionStep + 1 < total ? "Next Question" : "See Results");
                nextButton.SetInteractable(false);
            }

            RefreshSegments();
            ScrollToTop();
        }

        private void Choose(int slot)
        {
            if (answered || finished || data == null)
                return;

            answered = true;
            answeredCount++;

            Question q = data.questions[questionOrder[questionStep]];
            bool correct = optionOrder[slot] == q.answer;
            if (correct)
            {
                score++;
                segmentResults[questionStep] = 1;
            }
            else
            {
                segmentResults[questionStep] = -1;
                string chosenText = q.options != null && optionOrder[slot] < q.options.Length ? q.options[optionOrder[slot]] : string.Empty;
                string correctText = q.options != null && q.answer >= 0 && q.answer < q.options.Length ? q.options[q.answer] : string.Empty;
                missedRecords.Add(new MissedRecord(q.question, chosenText, correctText, q.explanation));
            }

            UITheme theme = coordinator != null ? coordinator.Theme : null;
            for (int i = 0; i < OptionCount; i++)
            {
                QuizOptionRefs opt = options[i];
                if (opt == null || !opt.button.gameObject.activeSelf)
                    continue;

                opt.button.interactable = false;
                bool isAnswer = optionOrder[i] == q.answer;
                bool isPickedWrong = i == slot && !correct;

                if (isAnswer && theme != null)
                {
                    opt.background.color = theme.emeraldTint;
                    opt.border.color = theme.emerald;
                    opt.optionLabel.color = theme.emeraldDark;
                    opt.badgeBg.color = theme.emerald;
                    opt.badgeLetter.gameObject.SetActive(false);
                    opt.badgeIcon.gameObject.SetActive(true);
                    opt.badgeIcon.sprite = theme.iconCheck;
                    opt.badgeIcon.color = Color.white;
                }
                else if (isPickedWrong && theme != null)
                {
                    opt.background.color = theme.dangerTint;
                    opt.border.color = theme.danger;
                    opt.optionLabel.color = theme.danger;
                    opt.badgeBg.color = theme.danger;
                    opt.badgeLetter.gameObject.SetActive(false);
                    opt.badgeIcon.gameObject.SetActive(true);
                    opt.badgeIcon.sprite = theme.iconClose;
                    opt.badgeIcon.color = Color.white;
                }
                else if (theme != null)
                {
                    opt.background.color = theme.modalSurfaceSubtle;
                    opt.optionLabel.color = theme.modalMuted;
                }
            }

            if (feedbackCard != null && theme != null)
            {
                feedbackCard.SetActive(true);
                feedbackBg.color = correct ? theme.emeraldTint : theme.dangerTint;
                feedbackIcon.sprite = correct ? theme.iconCheck : theme.iconWarning;
                feedbackIcon.color = correct ? theme.emeraldDark : theme.danger;
                feedbackHeading.text = correct ? "Correct!" : "Not quite.";
                feedbackHeading.color = correct ? theme.emeraldDark : theme.danger;
                feedbackBody.text = q.explanation;
                feedbackBody.color = theme.modalInk;
                if (feedbackPopCoroutine != null)
                    StopCoroutine(feedbackPopCoroutine);
                feedbackPopCoroutine = UITransitionHelper.PopIn(
                    this, feedbackCard.transform as RectTransform, UITransitionHelper.EnsureCanvasGroup(feedbackCard), 0.96f, 0.16f);
            }

            if (scoreBadgeText != null)
                scoreBadgeText.text = $"Score {score}";

            RefreshSegments();
            nextButton?.SetInteractable(true);
        }

        private void OnNextClicked()
        {
            if (!answered || finished)
                return;

            questionStep++;
            if (questionStep < questionOrder.Length)
                ShowCurrentQuestion();
            else
                ShowSummary();
        }

        private void ShowSummary()
        {
            finished = true;
            int total = questionOrder.Length;
            int pct = total > 0 ? Mathf.RoundToInt(score * 100f / total) : 0;

            if (questionViewRoot != null)
                questionViewRoot.SetActive(false);
            if (summaryViewRoot != null)
                summaryViewRoot.SetActive(true);

            if (progressText != null)
                progressText.text = "Quiz Complete";
            if (scoreBadgeText != null)
                scoreBadgeText.text = $"{score}/{total}";
            if (summaryScoreLabel != null)
                summaryScoreLabel.text = $"{score} / {total}";
            if (summaryAccuracyLabel != null)
                summaryAccuracyLabel.text = $"{pct}% Accuracy";
            if (summaryMessageLabel != null)
            {
                summaryMessageLabel.text = score == total
                    ? "Outstanding! You understand every stage and condition of mung bean germination."
                    : score >= total * 0.7f
                        ? "Great work! Review any missed concepts below and inspect those parts in AR."
                        : "Keep exploring: run another condition in AR, tap the part pins, and try again!";
            }

            PopulateMissedReview();
            RefreshSegments();
            ScrollToTop();
        }

        private void PopulateMissedReview()
        {
            ClearReviewCards();
            bool perfect = missedRecords.Count == 0;
            if (perfectBanner != null)
                perfectBanner.SetActive(perfect);

            if (perfect || reviewCardTemplate == null || reviewListRoot == null)
                return;

            for (int i = 0; i < missedRecords.Count; i++)
            {
                MissedRecord rec = missedRecords[i];
                GameObject card = Instantiate(reviewCardTemplate, reviewListRoot);
                card.SetActive(true);
                spawnedReviewCards.Add(card);

                TMP_Text qText = card.transform.Find("QuestionText")?.GetComponent<TMP_Text>();
                TMP_Text yoursText = card.transform.Find("YourAnswerText")?.GetComponent<TMP_Text>();
                TMP_Text rightText = card.transform.Find("CorrectAnswerText")?.GetComponent<TMP_Text>();
                TMP_Text expText = card.transform.Find("ExplanationText")?.GetComponent<TMP_Text>();

                if (qText != null)
                    qText.text = rec.Question;
                if (yoursText != null)
                    yoursText.text = $"Your answer: {rec.Chosen}";
                if (rightText != null)
                    rightText.text = $"Correct answer: {rec.Correct}";
                if (expText != null)
                    expText.text = rec.Explanation;
            }
        }

        private void ClearReviewCards()
        {
            for (int i = 0; i < spawnedReviewCards.Count; i++)
            {
                if (spawnedReviewCards[i] != null)
                    Destroy(spawnedReviewCards[i]);
            }
            spawnedReviewCards.Clear();
        }

        private void EnsureSegments(int total)
        {
            for (int i = 0; i < segments.Count; i++)
            {
                if (segments[i] != null)
                    Destroy(segments[i].gameObject);
            }
            segments.Clear();

            if (segmentTemplate == null || progressSegmentsRoot == null)
                return;

            for (int i = 0; i < total; i++)
            {
                Image seg = Instantiate(segmentTemplate, progressSegmentsRoot);
                seg.gameObject.SetActive(true);
                segments.Add(seg);
            }
        }

        private void RefreshSegments()
        {
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            if (theme == null)
                return;

            for (int i = 0; i < segments.Count; i++)
            {
                int state = i < segmentResults.Length ? segmentResults[i] : 0;
                if (state > 0)
                    segments[i].color = theme.emerald;
                else if (state < 0)
                    segments[i].color = theme.danger;
                else if (!finished && i == questionStep)
                    segments[i].color = theme.quizAccent;
                else
                    segments[i].color = theme.modalBorder;
            }
        }

        private void RequestClose()
        {
            if (!finished && answeredCount > 0 && exitConfirmOverlay != null)
                exitConfirmOverlay.SetActive(true);
            else
                ForceClose();
        }

        private void CancelExit()
        {
            if (exitConfirmOverlay != null)
                exitConfirmOverlay.SetActive(false);
        }

        private void ForceClose()
        {
            CancelExit();
            coordinator?.CloseSheet();
        }

        private void ScrollToTop()
        {
            if (contentScroll != null)
            {
                contentScroll.StopMovement();
                contentScroll.verticalNormalizedPosition = 1f;
            }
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
