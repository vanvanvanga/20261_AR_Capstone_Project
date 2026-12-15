using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth
{
    // Quiz trac nghiem ve qua trinh nay mam cua dau xanh.
    // - Nut "Quiz" nam canh Save Result / Compare Results (an khi cay dang chay, giong hai nut kia).
    // - Bam vao mo bang toan man hinh: moi cau 4 dap an (thu tu dap an duoc tron moi lan lam),
    //   chon xong hien ngay dung/sai kem giai thich, bam Next sang cau tiep theo.
    // - Cuoi bai hien diem va nut Try again; nut x de dong bat ky luc nao.
    // Cau hoi doc tu file du lieu Assets/Resources/PlantQuiz.json (sua/them cau hoi khong can sua code).
    // Tu cai vao GrowthUICanvas khi chay, khong can sua scene.
    public class PlantQuiz : MonoBehaviour
    {
        private const string DataResource = "PlantQuiz";
        private const int OptionCount = 4;

        private static readonly Color32 Surface = new(248, 251, 244, 255);
        private static readonly Color32 Pale = new(224, 236, 221, 255);
        private static readonly Color32 Ink = new(27, 52, 38, 255);
        private static readonly Color32 Muted = new(67, 91, 73, 255);
        private static readonly Color32 Accent = new(29, 86, 59, 255);
        private static readonly Color32 CorrectFill = new(213, 236, 205, 255);
        private static readonly Color32 WrongFill = new(246, 222, 218, 255);
        private static readonly Color32 Rust = new(130, 52, 45, 255);
        private static readonly string[] Letters = { "A", "B", "C", "D" };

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

        private BeanImageTracker tracker;
        private QuizData data;
        private Font font;
        private Sprite rounded;

        private GameObject modal;
        private Text progressLabel;
        private Text questionLabel;
        private Text feedbackLabel;
        private Text nextLabel;
        private Button nextButton;
        private readonly Button[] optionButtons = new Button[OptionCount];
        private readonly Image[] optionFills = new Image[OptionCount];
        private readonly Text[] optionLabels = new Text[OptionCount];

        private int index;
        private int score;
        private bool answered;
        private bool finished;
        private readonly int[] order = new int[OptionCount];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if (FindAnyObjectByType<PlantGrowth.UI.PlantARHudCoordinator>(FindObjectsInactive.Include) != null)
                return;
            var ui = FindAnyObjectByType<GrowthUIController>(FindObjectsInactive.Include);
            if (ui != null && ui.GetComponent<PlantQuiz>() == null)
                ui.gameObject.AddComponent<PlantQuiz>();
        }

        private void Start()
        {
            tracker = FindAnyObjectByType<BeanImageTracker>();
            Transform safe = transform.Find("SafeArea");
            var actions = safe != null ? safe.Find("ExperimentActions") as RectTransform : null;
            var save = actions != null ? actions.Find("SaveResultButton") as RectTransform : null;
            var compare = actions != null ? actions.Find("CompareButton") as RectTransform : null;
            if (actions == null || save == null || compare == null)
            {
                Debug.LogWarning("[PlantQuiz] Khong tim thay ExperimentActions/SaveResultButton/CompareButton.");
                enabled = false;
                return;
            }

            TextAsset json = Resources.Load<TextAsset>(DataResource);
            if (json != null)
                data = JsonUtility.FromJson<QuizData>(json.text);
            if (data == null || data.questions == null || data.questions.Length == 0)
                Debug.LogWarning("[PlantQuiz] Khong doc duoc Resources/PlantQuiz.json.");

            Text sample = compare.GetComponentInChildren<Text>(true);
            font = sample != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var actionsImage = actions.GetComponent<Image>();
            rounded = actionsImage != null ? actionsImage.sprite : null;

            AddQuizButton(save, compare);
            BuildModal();
            modal.SetActive(false);
        }

        // Chia hang nut thanh 3: Save | Compare | Quiz. Nut Quiz nhan ban kieu cua nut Compare.
        private void AddQuizButton(RectTransform save, RectTransform compare)
        {
            RectTransform quiz = Instantiate(compare, compare.parent);
            quiz.name = "QuizButton";
            SetColumn(save, 0f, 1f / 3f, 20f, 7f);
            SetColumn(compare, 1f / 3f, 2f / 3f, 7f, 7f);
            SetColumn(quiz, 2f / 3f, 1f, 7f, 20f);

            foreach (RectTransform rect in new[] { save, compare, quiz })
            {
                Text label = rect.GetComponentInChildren<Text>(true);
                if (label == null)
                    continue;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 22;
                label.resizeTextMaxSize = Mathf.Max(label.fontSize, 22);
            }
            quiz.GetComponentInChildren<Text>(true).text = "Quiz";

            var button = quiz.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.interactable = true;
            button.onClick.AddListener(Open);
        }

        private static void SetColumn(RectTransform rect, float from, float to, float left, float right)
        {
            rect.anchorMin = new Vector2(from, rect.anchorMin.y);
            rect.anchorMax = new Vector2(to, rect.anchorMax.y);
            rect.offsetMin = new Vector2(left, rect.offsetMin.y);
            rect.offsetMax = new Vector2(-right, rect.offsetMax.y);
        }

        private void Open()
        {
            // Dung cay lai trong luc lam quiz, giong khi mo bang so sanh.
            if (tracker != null && tracker.SelectedGrowth != null)
                tracker.SelectedGrowth.Pause();
            modal.transform.SetAsLastSibling();
            modal.SetActive(true);
            Restart();
        }

        private void Close() => modal.SetActive(false);

        private void Restart()
        {
            index = 0;
            score = 0;
            finished = false;
            ShowQuestion();
        }

        private void ShowQuestion()
        {
            answered = false;
            if (data == null || data.questions == null || data.questions.Length == 0)
            {
                progressLabel.text = "";
                questionLabel.text = "Quiz questions could not be loaded.";
                feedbackLabel.text = "";
                SetOptionsVisible(false);
                nextButton.gameObject.SetActive(false);
                return;
            }

            Question question = data.questions[index];
            progressLabel.text = $"Question {index + 1} of {data.questions.Length}   ·   Score {score}";
            questionLabel.text = question.question;
            feedbackLabel.text = "";
            SetOptionsVisible(true);

            // Tron thu tu dap an de lan lam lai khong giong het lan truoc.
            for (int i = 0; i < OptionCount; i++)
                order[i] = i;
            for (int i = OptionCount - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            for (int slot = 0; slot < OptionCount; slot++)
            {
                int option = order[slot];
                bool exists = question.options != null && option < question.options.Length;
                optionButtons[slot].gameObject.SetActive(exists);
                if (!exists)
                    continue;
                optionLabels[slot].text = $"{Letters[slot]}.  {question.options[option]}";
                optionLabels[slot].color = Ink;
                optionFills[slot].color = Pale;
                optionButtons[slot].interactable = true;
            }

            nextButton.gameObject.SetActive(true);
            nextButton.interactable = false;
            nextLabel.text = index + 1 < data.questions.Length ? "Next" : "See score";
        }

        private void Choose(int slot)
        {
            if (answered || finished)
                return;
            answered = true;

            Question question = data.questions[index];
            bool correct = order[slot] == question.answer;
            if (correct)
                score++;

            for (int i = 0; i < OptionCount; i++)
            {
                optionButtons[i].interactable = false;
                if (order[i] == question.answer)
                {
                    optionFills[i].color = CorrectFill;
                    optionLabels[i].color = Accent;
                }
                else if (i == slot)
                {
                    optionFills[i].color = WrongFill;
                    optionLabels[i].color = Rust;
                }
            }

            feedbackLabel.color = correct ? Accent : Rust;
            feedbackLabel.text = (correct ? "Correct! " : "Not quite. ") + question.explanation;
            progressLabel.text = $"Question {index + 1} of {data.questions.Length}   ·   Score {score}";
            nextButton.interactable = true;
        }

        private void Next()
        {
            if (finished)
            {
                Restart();
                return;
            }
            if (!answered)
                return;

            index++;
            if (index < data.questions.Length)
            {
                ShowQuestion();
                return;
            }

            finished = true;
            int total = data.questions.Length;
            progressLabel.text = "Quiz complete";
            questionLabel.text = $"You scored {score} / {total}";
            SetOptionsVisible(false);
            feedbackLabel.color = Muted;
            feedbackLabel.text = score == total
                ? "Excellent! You understand every stage of mung bean germination."
                : score >= total * 0.7f
                    ? "Good job! Review the hotspots in AR to master the remaining parts."
                    : "Keep exploring: run the experiment again and tap the hotspots to learn each part.";
            nextLabel.text = "Try again";
            nextButton.interactable = true;
        }

        private void SetOptionsVisible(bool visible)
        {
            foreach (Button button in optionButtons)
                button.gameObject.SetActive(visible);
        }

        private void BuildModal()
        {
            RectTransform overlay = Rect("QuizPanel", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            modal = overlay.gameObject;
            var dim = overlay.gameObject.AddComponent<Image>();
            dim.color = new Color32(16, 36, 23, 177);
            dim.raycastTarget = true;

            RectTransform card = Rect("QuizCard", overlay, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(36f, -660f), new Vector2(-36f, 660f));
            Paint(card, Surface, 1f, true);
            var shadow = card.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color32(12, 29, 18, 74);
            shadow.effectDistance = new Vector2(0f, -8f);

            Text title = Label(Top(card, "Title", 30f, 64f, 48f, 130f), 46, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            title.text = data != null && !string.IsNullOrEmpty(data.title) ? data.title : "Quiz";
            progressLabel = Label(Top(card, "Progress", 100f, 44f, 48f, 48f), 30, Muted, FontStyle.Bold, TextAnchor.MiddleLeft);

            RectTransform close = Top(card, "CloseButton", 22f, 92f, -1f, 22f);
            close.anchorMin = new Vector2(1f, 1f);
            close.offsetMin = new Vector2(-114f, close.offsetMin.y);
            Button closeButton = MakeButton(close, Pale, out Text closeLabel, 1.5f);
            closeLabel.text = "×";
            closeLabel.fontSize = 52;
            closeLabel.color = Muted;
            closeButton.onClick.AddListener(Close);

            questionLabel = Label(Top(card, "Question", 162f, 200f, 48f, 48f), 40, Ink, FontStyle.Bold, TextAnchor.MiddleLeft);
            questionLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            questionLabel.resizeTextForBestFit = true;
            questionLabel.resizeTextMinSize = 28;
            questionLabel.resizeTextMaxSize = 40;

            for (int slot = 0; slot < OptionCount; slot++)
            {
                RectTransform rect = Top(card, $"Option{slot + 1}", 382f + slot * 138f, 120f, 40f, 40f);
                optionButtons[slot] = MakeButton(rect, Pale, out optionLabels[slot], 1.4f);
                optionFills[slot] = (Image)optionButtons[slot].targetGraphic;
                Text label = optionLabels[slot];
                label.alignment = TextAnchor.MiddleLeft;
                label.fontSize = 33;
                label.fontStyle = FontStyle.Normal;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 24;
                label.resizeTextMaxSize = 33;
                ((RectTransform)label.transform).offsetMin = new Vector2(32f, 8f);
                ((RectTransform)label.transform).offsetMax = new Vector2(-28f, -8f);
                int captured = slot;
                optionButtons[slot].onClick.AddListener(() => Choose(captured));
            }

            feedbackLabel = Label(Top(card, "Feedback", 944f, 200f, 48f, 48f), 31, Muted, FontStyle.Normal, TextAnchor.UpperLeft);
            feedbackLabel.horizontalOverflow = HorizontalWrapMode.Wrap;
            feedbackLabel.resizeTextForBestFit = true;
            feedbackLabel.resizeTextMinSize = 24;
            feedbackLabel.resizeTextMaxSize = 31;

            RectTransform next = Rect("NextButton", card, new Vector2(0f, 0f), new Vector2(1f, 0f),
                new Vector2(48f, 36f), new Vector2(-48f, 146f));
            nextButton = MakeButton(next, Accent, out nextLabel, 1.5f);
            nextLabel.color = Color.white;
            nextButton.onClick.AddListener(Next);
        }

        private Button MakeButton(RectTransform rect, Color color, out Text label, float multiplier)
        {
            Image fill = Paint(rect, color, multiplier, true);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.95f, 0.98f, 0.95f);
            colors.pressedColor = new Color(0.82f, 0.9f, 0.84f);
            colors.selectedColor = Color.white;
            // Giu nguyen mau xanh/do cua dap an sau khi da khoa nut.
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.1f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            RectTransform text = Rect("Label", rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            label = Label(text, 36, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            return button;
        }

        private Image Paint(RectTransform rect, Color color, float multiplier, bool raycast)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = rounded;
            image.type = rounded != null ? Image.Type.Sliced : Image.Type.Simple;
            image.pixelsPerUnitMultiplier = multiplier;
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private Text Label(RectTransform rect, int size, Color color, FontStyle style, TextAnchor alignment)
        {
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        // Hang neo theo mep tren cua cha: cach mep tren 'top', cao 'height', le trai/phai.
        private static RectTransform Top(Transform parent, string name, float top, float height, float left, float right) =>
            Rect(name, parent, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(left, -top - height), new Vector2(-right, -top));

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }
    }
}
