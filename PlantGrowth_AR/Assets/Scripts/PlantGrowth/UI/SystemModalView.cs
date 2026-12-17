using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Handles Tracking Lost framing banner and system modal overlays:
    /// Camera Permission Request, Permission Denied, AR Unsupported, and App Exited (Dark Roast).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SystemModalView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;

        [Header("Tracking Lost Banner")]
        [SerializeField] private GameObject trackingLostBanner;
        [SerializeField] private TMP_Text trackingLostLabel;

        [Header("Permission Request Card")]
        [SerializeField] private GameObject permissionCard;
        [SerializeField] private TMP_Text permTitleLabel;
        [SerializeField] private TMP_Text permBodyLabel;
        [SerializeField] private UIButtonVisual allowButton;
        [SerializeField] private UIButtonVisual dontAllowButton;

        [Header("Permission Denied Card")]
        [SerializeField] private GameObject deniedCard;
        [SerializeField] private TMP_Text deniedTitleLabel;
        [SerializeField] private TMP_Text deniedBodyLabel;
        [SerializeField] private UIButtonVisual deniedUnderstandButton;
        [SerializeField] private UIButtonVisual deniedRetryButton;

        [Header("AR Unsupported Card")]
        [SerializeField] private GameObject unsupportedCard;
        [SerializeField] private TMP_Text unsupportedTitleLabel;
        [SerializeField] private TMP_Text unsupportedBodyLabel;
        [SerializeField] private UIButtonVisual unsupportedUnderstandButton;

        [Header("App Exited Dark Roast Screen")]
        [SerializeField] private GameObject appExitedScreen;
        [SerializeField] private TMP_Text appClosedTitleLabel;
        [SerializeField] private TMP_Text appClosedBodyLabel;
        [SerializeField] private UIButtonVisual reopenButton;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject overlayRoot,
            GameObject lostBanner,
            TMP_Text lostText,
            GameObject permRoot,
            TMP_Text permTitle,
            TMP_Text permBody,
            UIButtonVisual allowBtn,
            UIButtonVisual dontAllowBtn,
            GameObject deniedRoot,
            TMP_Text deniedTitle,
            TMP_Text deniedBody,
            UIButtonVisual deniedUnderstandBtn,
            UIButtonVisual deniedRetryBtn,
            GameObject unsupportedRoot,
            TMP_Text unsupportedTitle,
            TMP_Text unsupportedBody,
            UIButtonVisual unsupportedUnderstandBtn,
            GameObject exitedRoot,
            TMP_Text closedTitle,
            TMP_Text closedBody,
            UIButtonVisual reopenBtn)
        {
            coordinator = hudCoordinator;
            root = overlayRoot;
            trackingLostBanner = lostBanner;
            trackingLostLabel = lostText;
            permissionCard = permRoot;
            permTitleLabel = permTitle;
            permBodyLabel = permBody;
            allowButton = allowBtn;
            dontAllowButton = dontAllowBtn;
            deniedCard = deniedRoot;
            deniedTitleLabel = deniedTitle;
            deniedBodyLabel = deniedBody;
            deniedUnderstandButton = deniedUnderstandBtn;
            deniedRetryButton = deniedRetryBtn;
            unsupportedCard = unsupportedRoot;
            unsupportedTitleLabel = unsupportedTitle;
            unsupportedBodyLabel = unsupportedBody;
            unsupportedUnderstandButton = unsupportedUnderstandBtn;
            appExitedScreen = exitedRoot;
            appClosedTitleLabel = closedTitle;
            appClosedBodyLabel = closedBody;
            reopenButton = reopenBtn;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            allowButton?.Button?.onClick.AddListener(OnAllowClicked);
            dontAllowButton?.Button?.onClick.AddListener(OnDontAllowClicked);
            deniedUnderstandButton?.Button?.onClick.AddListener(OnUnderstandClicked);
            deniedRetryButton?.Button?.onClick.AddListener(OnAllowClicked);
            unsupportedUnderstandButton?.Button?.onClick.AddListener(OnUnderstandClicked);
            reopenButton?.Button?.onClick.AddListener(OnReopenClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            allowButton?.Button?.onClick.RemoveListener(OnAllowClicked);
            dontAllowButton?.Button?.onClick.RemoveListener(OnDontAllowClicked);
            deniedUnderstandButton?.Button?.onClick.RemoveListener(OnUnderstandClicked);
            deniedRetryButton?.Button?.onClick.RemoveListener(OnAllowClicked);
            unsupportedUnderstandButton?.Button?.onClick.RemoveListener(OnUnderstandClicked);
            reopenButton?.Button?.onClick.RemoveListener(OnReopenClicked);
        }

        private void OnAllowClicked() => coordinator?.SetSystemState(SystemSubState.None);

        private void OnDontAllowClicked() => coordinator?.SetSystemState(SystemSubState.PermissionDenied);

        private void OnUnderstandClicked() => coordinator?.SetSystemState(SystemSubState.AppExited);

        private void OnReopenClicked() => coordinator?.SetSystemState(SystemSubState.PermissionRequest);

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool showLostBanner = (snapshot.HasPlant && !snapshot.IsTracking &&
                                   snapshot.ActiveTab == AppTab.ARLab &&
                                   snapshot.ActiveSheet == HudSheet.None &&
                                   snapshot.SystemState == SystemSubState.None) ||
                                  snapshot.SystemState == SystemSubState.TrackingLost;

            bool showPerm = snapshot.SystemState == SystemSubState.PermissionRequest;
            bool showDenied = snapshot.SystemState == SystemSubState.PermissionDenied;
            bool showUnsupported = snapshot.SystemState == SystemSubState.Unsupported;
            bool showExited = snapshot.SystemState == SystemSubState.AppExited;

            bool anyVisible = showLostBanner || showPerm || showDenied || showUnsupported || showExited;
            if (root != null && root.activeSelf != anyVisible)
                root.SetActive(anyVisible);

            if (trackingLostBanner != null)
                trackingLostBanner.SetActive(showLostBanner);
            if (permissionCard != null)
                permissionCard.SetActive(showPerm);
            if (deniedCard != null)
                deniedCard.SetActive(showDenied);
            if (unsupportedCard != null)
                unsupportedCard.SetActive(showUnsupported);
            if (appExitedScreen != null)
                appExitedScreen.SetActive(showExited);

            if (!anyVisible || coordinator == null)
                return;

            UITextCatalog text = coordinator.Text;
            if (trackingLostLabel != null)
                trackingLostLabel.text = text.scan.trackingLostBanner;

            if (permTitleLabel != null)
                permTitleLabel.text = text.system.permTitle;
            if (permBodyLabel != null)
                permBodyLabel.text = text.system.permBody;
            allowButton?.SetLabel(text.system.allow);
            dontAllowButton?.SetLabel(text.system.dontAllow);

            if (deniedTitleLabel != null)
                deniedTitleLabel.text = text.system.deniedTitle;
            if (deniedBodyLabel != null)
                deniedBodyLabel.text = text.system.deniedBody;
            deniedUnderstandButton?.SetLabel(text.system.understandBtn);
            deniedRetryButton?.SetLabel(text.system.allow);

            if (unsupportedTitleLabel != null)
                unsupportedTitleLabel.text = text.system.unsupportedTitle;
            if (unsupportedBodyLabel != null)
                unsupportedBodyLabel.text = text.system.unsupportedBody;
            unsupportedUnderstandButton?.SetLabel(text.system.understandBtn);

            if (appClosedTitleLabel != null)
                appClosedTitleLabel.text = text.system.appClosedTitle;
            if (appClosedBodyLabel != null)
                appClosedBodyLabel.text = text.system.appClosedBody;
            reopenButton?.SetLabel(text.system.reopenBtn);
        }
    }
}
