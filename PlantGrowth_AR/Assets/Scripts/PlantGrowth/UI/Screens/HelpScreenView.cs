using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen AR Guide & Help (View 14) with Reference Marker card and 4 independent UIAccordionItem steps,
    /// each housing body instructions and a 16:9 dashed image placeholder frame inside a raycastable ScrollRect.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HelpScreenView : MonoBehaviour
    {
        public const int StepCount = 4;

        [Serializable]
        public sealed class HelpStepRefs
        {
            public UIAccordionItem accordion;
            public TMP_Text titleLabel;
            public TMP_Text bodyLabel;
            public TMP_Text imageTitleLabel;
            public TMP_Text placeholderCaptionLabel;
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

        private bool wasOpen;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject screenRoot,
            UIButtonVisual backBtn,
            TMP_Text headerTitle,
            RawImage markerImg,
            TMP_Text markerTitle,
            TMP_Text markerSub,
            HelpStepRefs[] stepRefs)
        {
            coordinator = hudCoordinator;
            root = screenRoot;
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
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
            backButton?.Button?.onClick.RemoveListener(Close);
        }

        private void Close() => coordinator?.CloseSheet();

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Help && !snapshot.ShowBlockingSystemScrim;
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
            if (titleLabel != null) titleLabel.text = h.title;
            if (markerCardTitleLabel != null) markerCardTitleLabel.text = h.markerCardTitle;
            if (markerCardSubtitleLabel != null) markerCardSubtitleLabel.text = h.markerCardSubtitle;

            for (int i = 0; i < steps.Length; i++)
            {
                HelpStepRefs step = steps[i];
                if (step == null) continue;

                UITextCatalog.HelpStepText data = h.steps != null && i < h.steps.Length ? h.steps[i] : null;
                if (data != null)
                {
                    if (step.titleLabel != null) step.titleLabel.text = data.title;
                    if (step.bodyLabel != null) step.bodyLabel.text = data.body;
                    if (step.imageTitleLabel != null) step.imageTitleLabel.text = data.imageLabel;
                }
                if (step.placeholderCaptionLabel != null)
                    step.placeholderCaptionLabel.text = h.placeholderCaption;

                step.accordion?.RefreshExpandedHeight();
            }

            ScrollRect sr = root != null ? root.GetComponentInChildren<ScrollRect>(true) : null;
            if (sr != null)
            {
                if (sr.scrollSensitivity < 32f) sr.scrollSensitivity = 64f;
                if (sr.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(sr.content);
                sr.verticalNormalizedPosition = 1f;
            }
        }
    }
}