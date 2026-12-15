using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Controls the pre-tracking AR scan screen with animated reticle, marker preview, and top utility actions.</summary>
    [DisallowMultipleComponent]
    public sealed class ScanOverlayView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private RectTransform reticleRect;
        [SerializeField] private UIButtonVisual compareButton;
        [SerializeField] private UIButtonVisual quizButton;
        [SerializeField] private UIButtonVisual helpButton;
        [SerializeField] private RawImage markerPreview;
        [SerializeField] private Image pulseDot;
        [SerializeField] private TMP_Text statusTitle;
        [SerializeField] private TMP_Text statusSubtitle;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            RectTransform reticle,
            UIButtonVisual compare,
            UIButtonVisual quiz,
            UIButtonVisual help,
            RawImage preview,
            Image dot,
            TMP_Text title,
            TMP_Text subtitle)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            reticleRect = reticle;
            compareButton = compare;
            quizButton = quiz;
            helpButton = help;
            markerPreview = preview;
            pulseDot = dot;
            statusTitle = title;
            statusSubtitle = subtitle;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            compareButton?.Button.onClick.AddListener(OnCompareClicked);
            quizButton?.Button.onClick.AddListener(OnQuizClicked);
            helpButton?.Button.onClick.AddListener(OnHelpClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            compareButton?.Button.onClick.RemoveListener(OnCompareClicked);
            quizButton?.Button.onClick.RemoveListener(OnQuizClicked);
            helpButton?.Button.onClick.RemoveListener(OnHelpClicked);
        }

        private void Update()
        {
            if (root == null || !root.activeInHierarchy)
                return;

            float wave = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * 2.2f);
            if (reticleRect != null)
            {
                float scale = Mathf.Lerp(0.97f, 1.03f, wave);
                reticleRect.localScale = new Vector3(scale, scale, 1f);
            }

            if (pulseDot != null)
            {
                Color baseColor = coordinator != null && coordinator.Theme != null
                    ? (Color)coordinator.Theme.emerald
                    : new Color(0.13f, 0.63f, 0.42f, 1f);
                baseColor.a = Mathf.Lerp(0.45f, 1f, wave);
                pulseDot.color = baseColor;
            }
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            if (root != null)
                root.SetActive(!snapshot.HasPlant);

            if (compareButton != null)
            {
                int saved = snapshot.SavedResultCount;
                compareButton.SetBadge(saved.ToString(), saved > 0);
                compareButton.SetSelected(snapshot.ActiveSheet == HudSheet.Compare);
            }

            if (quizButton != null)
                quizButton.SetSelected(snapshot.ActiveSheet == HudSheet.Quiz);

            if (helpButton != null)
                helpButton.SetSelected(snapshot.ActiveSheet == HudSheet.Help);

            if (statusTitle != null)
                statusTitle.text = "Ready to Scan";
            if (statusSubtitle != null)
                statusSubtitle.text = "Point your camera at the mung bean marker card to start.";
        }

        private void OnCompareClicked() => coordinator?.ToggleSheet(HudSheet.Compare);
        private void OnQuizClicked() => coordinator?.ToggleSheet(HudSheet.Quiz);
        private void OnHelpClicked() => coordinator?.ToggleSheet(HudSheet.Help);
    }
}
