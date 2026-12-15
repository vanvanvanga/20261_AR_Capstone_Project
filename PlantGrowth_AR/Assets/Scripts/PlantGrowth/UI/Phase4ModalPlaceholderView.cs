using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Temporary dismissible modal placeholder for Compare and Quiz until Phase 4 installs full views.</summary>
    [DisallowMultipleComponent]
    public sealed class Phase4ModalPlaceholderView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private Button backdropButton;
        [SerializeField] private UIButtonVisual closeButton;
        [SerializeField] private Image badgeIcon;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            Button backdrop,
            UIButtonVisual close,
            Image icon,
            TMP_Text title,
            TMP_Text body)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            backdropButton = backdrop;
            closeButton = close;
            badgeIcon = icon;
            titleLabel = title;
            bodyLabel = body;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            backdropButton?.onClick.AddListener(Close);
            closeButton?.Button.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backdropButton?.onClick.RemoveListener(Close);
            closeButton?.Button.onClick.RemoveListener(Close);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool show = snapshot.ActiveSheet == HudSheet.Compare || snapshot.ActiveSheet == HudSheet.Quiz;
            if (root != null)
                root.SetActive(show);

            if (!show)
                return;

            UITheme theme = coordinator != null ? coordinator.Theme : null;
            bool isCompare = snapshot.ActiveSheet == HudSheet.Compare;

            if (badgeIcon != null && theme != null)
            {
                badgeIcon.sprite = isCompare ? theme.iconCompare : theme.iconQuiz;
                badgeIcon.color = isCompare ? theme.emerald : theme.quizAccent;
            }

            if (titleLabel != null)
                titleLabel.text = isCompare ? "Compare Results" : "Mung Bean Quiz";

            if (bodyLabel != null)
            {
                bodyLabel.text = isCompare
                    ? $"You currently have {snapshot.SavedResultCount}/6 experiment result(s) saved in this session.\n\nThe full side-by-side Comparison Lab will be installed in Phase 4."
                    : "The full interactive Mung Bean Germination Quiz (with progress bar, icons, and missed-question review) will be installed in Phase 4.";
            }
        }

        private void Close() => coordinator?.CloseSheet();
    }
}
