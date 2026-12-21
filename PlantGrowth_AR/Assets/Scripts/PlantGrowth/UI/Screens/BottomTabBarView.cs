using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Persistent 3-tab switcher (AR Lab, Quiz, Progress). Strictly hidden on Scan, Compare, Help, and Active Quiz.
    /// Uses UIButtonVisual.InteractionState.SoftLocked on Quiz when 0 conditions exist so tapping it still shows a guidance toast.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BottomTabBarView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private UIButtonVisual arLabTab;
        [SerializeField] private UIButtonVisual quizTab;
        [SerializeField] private GameObject quizLockIcon;
        [SerializeField] private UIButtonVisual progressTab;

        private bool hiddenForActiveQuiz;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject barRoot,
            UIButtonVisual arTab,
            UIButtonVisual quiz,
            GameObject lockIcon,
            UIButtonVisual progress)
        {
            coordinator = hudCoordinator;
            root = barRoot;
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
                coordinator.GalleryDeleteModeChanged += OnGalleryDeleteModeChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            arLabTab?.Button?.onClick.AddListener(OnArLabClicked);
            quizTab?.Button?.onClick.AddListener(OnQuizClicked);
            progressTab?.Button?.onClick.AddListener(OnProgressClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged -= OnStateChanged;
                coordinator.GalleryDeleteModeChanged -= OnGalleryDeleteModeChanged;
            }

            arLabTab?.Button?.onClick.RemoveListener(OnArLabClicked);
            quizTab?.Button?.onClick.RemoveListener(OnQuizClicked);
            progressTab?.Button?.onClick.RemoveListener(OnProgressClicked);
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
        private void OnGalleryDeleteModeChanged(bool _)
        {
            if (coordinator != null)
                OnStateChanged(coordinator.CurrentSnapshot);
        }
        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool hideForGalleryDelete = coordinator != null && coordinator.GalleryDeleteMode && snapshot.ActiveSheet == HudSheet.Gallery;
            bool visible = snapshot.ShowBottomTabBar &&
                           !(hiddenForActiveQuiz && snapshot.ActiveTab == AppTab.Quiz) &&
                           !hideForGalleryDelete;
            if (root != null && root.activeSelf != visible)
                root.SetActive(visible);

            if (coordinator == null)
                return;

            UITextCatalog.TabsText tabs = coordinator.Text.tabs;
            UITheme theme = coordinator.Theme;
            Color activeBg = theme != null ? (Color)theme.sandWash : new Color32(243, 226, 206, 255);
            Color activeFg = theme != null ? (Color)theme.walnut : new Color32(104, 55, 20, 255);
            Color activeBorder = theme != null ? (Color)theme.chestnut : new Color32(143, 79, 32, 255);
            Color inactiveBg = Color.clear;
            Color inactiveFg = theme != null ? (Color)theme.umber : new Color32(112, 90, 71, 255);
            Color lockedBg = Color.clear;
            Color lockedFg = theme != null ? (Color)theme.mutedStone : new Color32(156, 139, 122, 255);

            ConfigureTab(arLabTab, tabs.arLab, snapshot.ActiveTab == AppTab.ARLab, activeBg, activeFg, activeBorder, inactiveBg, inactiveFg);
            ConfigureTab(progressTab, tabs.progress, snapshot.ActiveTab == AppTab.Progress, activeBg, activeFg, activeBorder, inactiveBg, inactiveFg);

            bool quizUnlocked = snapshot.SavedResultCount > 0;
            if (quizLockIcon != null && quizLockIcon.activeSelf == quizUnlocked)
                quizLockIcon.SetActive(!quizUnlocked);

            if (quizTab != null)
            {
                quizTab.SetLabel((tabs.quiz ?? string.Empty).ToUpperInvariant());
                if (!quizUnlocked && snapshot.ActiveTab != AppTab.Quiz)
                {
                    quizTab.ConfigureColors(lockedBg, lockedFg, activeBg, activeFg, Color.clear);
                    quizTab.ConfigureDisabledColors(lockedBg, lockedFg);
                    quizTab.SetSelected(false);
                    quizTab.SetState(UIButtonVisual.InteractionState.SoftLocked);
                }
                else
                {
                    quizTab.ConfigureColors(inactiveBg, inactiveFg, activeBg, activeFg,
                        snapshot.ActiveTab == AppTab.Quiz ? activeBorder : Color.clear);
                    quizTab.SetSelected(snapshot.ActiveTab == AppTab.Quiz);
                    quizTab.SetState(UIButtonVisual.InteractionState.Enabled);
                }
            }
        }

        private static void ConfigureTab(
            UIButtonVisual tab, string label, bool selected,
            Color activeBg, Color activeFg, Color activeBorder,
            Color inactiveBg, Color inactiveFg)
        {
            if (tab == null) return;
            tab.SetLabel((label ?? string.Empty).ToUpperInvariant());
            tab.ConfigureColors(inactiveBg, inactiveFg, activeBg, activeFg, selected ? activeBorder : Color.clear);
            tab.SetSelected(selected);
            tab.SetState(UIButtonVisual.InteractionState.Enabled);
        }
    }
}