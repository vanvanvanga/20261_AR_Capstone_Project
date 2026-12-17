using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen AR Guide & Help modal with Reference Marker card and 4 smooth accordion steps,
    /// each containing body text and a 16:9 dashed image placeholder frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HelpScreenView : MonoBehaviour
    {
        public const int StepCount = 4;

        [Serializable]
        public sealed class HelpStepRefs
        {
            public Button headerButton;
            public TMP_Text titleLabel;
            public RectTransform chevronRect;
            public LayoutElement bodyLayout;
            public CanvasGroup bodyGroup;
            public TMP_Text bodyLabel;
            public TMP_Text imageTitleLabel;
            public TMP_Text placeholderCaptionLabel;
            public float collapsedHeight = 0f;
            public float expandedHeight = 320f;
        }

        [Header("Core & Header")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private UIButtonVisual backButton;
        [SerializeField] private TMP_Text titleLabel;

        [Header("Reference Marker Card")]
        [SerializeField] private RawImage markerPreviewImage;
        [SerializeField] private TMP_Text markerCardTitleLabel;
        [SerializeField] private TMP_Text markerCardSubtitleLabel;

        [Header("Accordion Guide Steps")]
        [SerializeField] private HelpStepRefs[] steps = new HelpStepRefs[StepCount];

        private readonly bool[] expanded = { true, false, false, false };
        private readonly Coroutine[] stepAnims = new Coroutine[StepCount];
        private bool wasOpen;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject modalRoot,
            UIButtonVisual backBtn,
            TMP_Text headerTitle,
            RawImage markerImg,
            TMP_Text markerTitle,
            TMP_Text markerSub,
            HelpStepRefs[] stepRefs)
        {
            coordinator = hudCoordinator;
            root = modalRoot;
            backButton = backBtn;
            titleLabel = headerTitle;
            markerPreviewImage = markerImg;
            markerCardTitleLabel = markerTitle;
            markerCardSubtitleLabel = markerSub;
            steps = stepRefs ?? new HelpStepRefs[StepCount];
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

            backButton?.Button?.onClick.AddListener(Close);
            for (int i = 0; i < steps.Length; i++)
            {
                int index = i;
                steps[i]?.headerButton?.onClick.AddListener(() => ToggleStep(index));
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backButton?.Button?.onClick.RemoveListener(Close);
            for (int i = 0; i < steps.Length; i++)
                steps[i]?.headerButton?.onClick.RemoveAllListeners();
        }

        private void Close() => coordinator?.CloseSheet();

        private void ToggleStep(int index)
        {
            if (index < 0 || index >= steps.Length)
                return;

            expanded[index] = !expanded[index];
            coordinator?.Audio?.PlayAccordionToggle();
            ApplyStepAccordion(index, animate: true);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Help && snapshot.SystemState == SystemSubState.None;
            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.SlideInRight : ScreenTransition.SlideOutRight);

            if (!open)
            {
                wasOpen = false;
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
                BindHelpContent();
        }

        private void BindHelpContent()
        {
            if (coordinator == null)
                return;

            UITextCatalog.HelpText h = coordinator.Text.help;
            if (titleLabel != null)
                titleLabel.text = h.title;
            if (markerCardTitleLabel != null)
                markerCardTitleLabel.text = h.markerCardTitle;
            if (markerCardSubtitleLabel != null)
                markerCardSubtitleLabel.text = h.markerCardSubtitle;

            for (int i = 0; i < steps.Length; i++)
            {
                HelpStepRefs step = steps[i];
                if (step == null)
                    continue;

                UITextCatalog.HelpStepText data = h.steps != null && i < h.steps.Length ? h.steps[i] : null;
                if (data != null)
                {
                    if (step.titleLabel != null)
                        step.titleLabel.text = data.title;
                    if (step.bodyLabel != null)
                        step.bodyLabel.text = data.body;
                    if (step.imageTitleLabel != null)
                        step.imageTitleLabel.text = data.imageLabel;
                }
                if (step.placeholderCaptionLabel != null)
                    step.placeholderCaptionLabel.text = h.placeholderCaption;

                ApplyStepAccordion(i, animate: false);
            }
        }

        private float MeasureStepExpandedHeight(HelpStepRefs step)
        {
            if (step == null)
                return 0f;

            var body = step.bodyLayout != null ? step.bodyLayout.transform as RectTransform : null;
            float width = UITransitionHelper.ParentInnerWidth(body);
            if (width <= 1f && root != null)
            {
                float rootW = root.transform is RectTransform rt && rt.rect.width > 1f ? rt.rect.width : 1280f;
                width = Mathf.Max(200f, rootW - 112f);
            }

            float measured = UITransitionHelper.MeasureStackedHeight(body, width);
            if (measured > 1f)
            {
                step.expandedHeight = measured;
                return step.expandedHeight;
            }
            return step.expandedHeight;
        }

        private void ApplyStepAccordion(int index, bool animate)
        {
            HelpStepRefs step = steps[index];
            if (step == null)
                return;

            bool isOpen = expanded[index];
            float toH = isOpen ? MeasureStepExpandedHeight(step) : step.collapsedHeight;
            if (step.chevronRect != null)
                step.chevronRect.localRotation = Quaternion.Euler(0f, 0f, isOpen ? 180f : 0f);

            if (!animate || !Application.isPlaying || !isActiveAndEnabled)
            {
                if (step.bodyLayout != null)
                    step.bodyLayout.preferredHeight = toH;
                if (step.bodyGroup != null)
                {
                    step.bodyGroup.alpha = isOpen ? 1f : 0f;
                    step.bodyGroup.gameObject.SetActive(isOpen);
                }
                return;
            }

            if (stepAnims[index] != null)
                StopCoroutine(stepAnims[index]);

            float fromH = step.bodyLayout != null ? step.bodyLayout.preferredHeight : 0f;
            stepAnims[index] = UITransitionHelper.AnimatePreferredHeight(
                this, step.bodyLayout, step.bodyGroup, fromH, toH, isOpen, 0.24f);
        }
    }
}
