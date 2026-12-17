using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Bottom 3-tab navigation bar (AR Lab, Quiz, Progress) using Sand Wash active pills
    /// and a Quiz lock indicator until 1 experiment condition is collected.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BottomTabBarView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup rootGroup;

        [Header("Tab Buttons")]
        [SerializeField] private UIButtonVisual arLabTab;
        [SerializeField] private UIButtonVisual quizTab;
        [SerializeField] private GameObject quizLockIcon;
        [SerializeField] private UIButtonVisual progressTab;

        private bool hiddenForActiveQuiz;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject barRoot,
            CanvasGroup barGroup,
            UIButtonVisual arTab,
            UIButtonVisual quiz,
            GameObject lockIcon,
            UIButtonVisual progress)
        {
            coordinator = hudCoordinator;
            root = barRoot;
            rootGroup = barGroup;
            arLabTab = arTab;
            quizTab = quiz;
            quizLockIcon = lockIcon;
            progressTab = progress;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            if (arLabTab != null && arLabTab.Button != null)
                arLabTab.Button.onClick.AddListener(OnArLabClicked);
            if (quizTab != null && quizTab.Button != null)
                quizTab.Button.onClick.AddListener(OnQuizClicked);
            if (progressTab != null && progressTab.Button != null)
                progressTab.Button.onClick.AddListener(OnProgressClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            if (arLabTab != null && arLabTab.Button != null)
                arLabTab.Button.onClick.RemoveListener(OnArLabClicked);
            if (quizTab != null && quizTab.Button != null)
                quizTab.Button.onClick.RemoveListener(OnQuizClicked);
            if (progressTab != null && progressTab.Button != null)
                progressTab.Button.onClick.RemoveListener(OnProgressClicked);
        }

        public void SetHiddenForActiveQuiz(bool hidden)
        {
            if (hiddenForActiveQuiz == hidden)
                return;

            hiddenForActiveQuiz = hidden;
            if (coordinator != null)
                OnStateChanged(coordinator.CurrentSnapshot);
        }

        private void OnArLabClicked() => coordinator?.SetActiveTab(AppTab.ARLab);

        private void OnQuizClicked() => coordinator?.TryOpenQuizTab();

        private void OnProgressClicked() => coordinator?.SetActiveTab(AppTab.Progress);

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool fullScreenModal = snapshot.ActiveSheet == HudSheet.Gallery ||
                                   snapshot.ActiveSheet == HudSheet.Compare ||
                                   snapshot.ActiveSheet == HudSheet.Help;
            bool systemBlocking = snapshot.SystemState == SystemSubState.PermissionRequest ||
                                  snapshot.SystemState == SystemSubState.PermissionDenied ||
                                  snapshot.SystemState == SystemSubState.Unsupported ||
                                  snapshot.SystemState == SystemSubState.AppExited;
            bool hideForQuizPlay = hiddenForActiveQuiz && snapshot.ActiveTab == AppTab.Quiz;
            bool visible = !fullScreenModal && !systemBlocking && !hideForQuizPlay;

            if (root != null && root.activeSelf != visible)
                root.SetActive(visible);

            if (coordinator == null)
                return;

            UITextCatalog.TabsText tabs = coordinator.Text.tabs;
            UITheme theme = coordinator.Theme;
            Color activeBg = theme != null ? (Color)theme.sandWash : new Color32(243, 226, 206, 255);
            Color activeFg = theme != null ? (Color)theme.chestnut : new Color32(143, 79, 32, 255);
            Color inactiveBg = new Color(1f, 1f, 1f, 0f);
            Color inactiveFg = theme != null ? (Color)theme.umber : new Color32(112, 90, 71, 255);

            ConfigureTab(arLabTab, tabs.arLab, snapshot.ActiveTab == AppTab.ARLab, activeBg, activeFg, inactiveBg, inactiveFg);
            ConfigureTab(quizTab, tabs.quiz, snapshot.ActiveTab == AppTab.Quiz, activeBg, activeFg, inactiveBg, inactiveFg);
            ConfigureTab(progressTab, tabs.progress, snapshot.ActiveTab == AppTab.Progress, activeBg, activeFg, inactiveBg, inactiveFg);

            bool quizUnlocked = snapshot.SavedResultCount > 0;
            if (quizLockIcon != null && quizLockIcon.activeSelf == quizUnlocked)
                quizLockIcon.SetActive(!quizUnlocked);

            if (quizTab != null && !quizUnlocked && snapshot.ActiveTab != AppTab.Quiz)
            {
                Color lockedFg = theme != null ? (Color)theme.mutedStone : new Color32(156, 139, 122, 255);
                quizTab.ConfigureColors(inactiveBg, lockedFg, activeBg, activeFg, Color.clear);
                quizTab.SetSelected(false);
            }
        }

        private static void ConfigureTab(
            UIButtonVisual tab,
            string label,
            bool selected,
            Color activeBg,
            Color activeFg,
            Color inactiveBg,
            Color inactiveFg)
        {
            if (tab == null)
                return;

            tab.SetLabel(label);
            tab.ConfigureColors(inactiveBg, inactiveFg, activeBg, activeFg, Color.clear);
            tab.SetSelected(selected);
        }
    }
}
