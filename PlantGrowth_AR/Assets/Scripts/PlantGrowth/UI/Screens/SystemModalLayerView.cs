using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
using UnityEngine.XR.ARFoundation;
#endif

namespace PlantGrowth.UI
{
    /// <summary>
    /// Blocking system state overlay (View 15): handles PermissionRequest, PermissionDenied,
    /// ARUnsupported, and fullscreen Dark Roast AppExitedScreen.
    /// Strictly enforces Architectural Rule #4: TrackingLost NEVER activates this blocking scrim.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SystemModalLayerView : MonoBehaviour
    {
        [Header("Core & Blocking Scrim")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup scrimGroup;
        [SerializeField] private Image scrimImage;

        [Header("Permission Request Card")]
        [SerializeField] private GameObject permissionCard;
        [SerializeField] private RectTransform permissionCardRect;
        [SerializeField] private CanvasGroup permissionCardGroup;
        [SerializeField] private TMP_Text permissionTitleLabel;
        [SerializeField] private TMP_Text permissionBodyLabel;
        [SerializeField] private UIButtonVisual allowButton;
        [SerializeField] private UIButtonVisual dontAllowButton;

        [Header("Permission Denied Card")]
        [SerializeField] private GameObject deniedCard;
        [SerializeField] private RectTransform deniedCardRect;
        [SerializeField] private CanvasGroup deniedCardGroup;
        [SerializeField] private TMP_Text deniedTitleLabel;
        [SerializeField] private TMP_Text deniedBodyLabel;
        [SerializeField] private UIButtonVisual deniedUnderstandButton;

        [Header("AR Unsupported Card")]
        [SerializeField] private GameObject unsupportedCard;
        [SerializeField] private RectTransform unsupportedCardRect;
        [SerializeField] private CanvasGroup unsupportedCardGroup;
        [SerializeField] private TMP_Text unsupportedTitleLabel;
        [SerializeField] private TMP_Text unsupportedBodyLabel;
        [SerializeField] private UIButtonVisual unsupportedUnderstandButton;

        [Header("App Exited Fullscreen (Dark Roast #26180F)")]
        [SerializeField] private GameObject appExitedScreen;
        [SerializeField] private CanvasGroup appExitedGroup;
        [SerializeField] private TMP_Text appExitedTitleLabel;
        [SerializeField] private TMP_Text appExitedBodyLabel;
        [SerializeField] private UIButtonVisual reopenButton;

        private SystemSubState shownState = SystemSubState.None;
        private bool wasBlocking;
        private Coroutine scrimAnim;
        private Coroutine cardAnim;

        public GameObject Root => root;
        public SystemSubState ShownState => shownState;
        public Button AllowButton => allowButton != null ? allowButton.Button : null;
        public Button DontAllowButton => dontAllowButton != null ? dontAllowButton.Button : null;
        public Button DeniedUnderstandButton => deniedUnderstandButton != null ? deniedUnderstandButton.Button : null;
        public Button UnsupportedUnderstandButton => unsupportedUnderstandButton != null ? unsupportedUnderstandButton.Button : null;
        public Button ReopenButton => reopenButton != null ? reopenButton.Button : null;

        public void WireCore(PlantARHudCoordinator hudCoordinator, GameObject overlayRoot, CanvasGroup scrimCg, Image scrimImg)
        {
            coordinator = hudCoordinator;
            root = overlayRoot;
            scrimGroup = scrimCg;
            scrimImage = scrimImg;
        }

        public void WirePermissionCard(
            GameObject card, RectTransform rect, CanvasGroup group,
            TMP_Text title, TMP_Text body, UIButtonVisual allowBtn, UIButtonVisual dontAllowBtn)
        {
            permissionCard = card;
            permissionCardRect = rect;
            permissionCardGroup = group;
            permissionTitleLabel = title;
            permissionBodyLabel = body;
            allowButton = allowBtn;
            dontAllowButton = dontAllowBtn;
        }

        public void WireDeniedCard(
            GameObject card, RectTransform rect, CanvasGroup group,
            TMP_Text title, TMP_Text body, UIButtonVisual understandBtn)
        {
            deniedCard = card;
            deniedCardRect = rect;
            deniedCardGroup = group;
            deniedTitleLabel = title;
            deniedBodyLabel = body;
            deniedUnderstandButton = understandBtn;
        }

        public void WireUnsupportedCard(
            GameObject card, RectTransform rect, CanvasGroup group,
            TMP_Text title, TMP_Text body, UIButtonVisual understandBtn)
        {
            unsupportedCard = card;
            unsupportedCardRect = rect;
            unsupportedCardGroup = group;
            unsupportedTitleLabel = title;
            unsupportedBodyLabel = body;
            unsupportedUnderstandButton = understandBtn;
        }

        public void WireAppExitedScreen(
            GameObject screen, CanvasGroup group,
            TMP_Text title, TMP_Text body, UIButtonVisual reopenBtn)
        {
            appExitedScreen = screen;
            appExitedGroup = group;
            appExitedTitleLabel = title;
            appExitedBodyLabel = body;
            reopenButton = reopenBtn;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            BindButtons(true);
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
            BindButtons(false);
            StopAnims();
            wasBlocking = false;
            shownState = SystemSubState.None;
        }

        private void BindButtons(bool add)
        {
            void Wire(Button b, UnityEngine.Events.UnityAction a)
            {
                if (b == null) return;
                b.onClick.RemoveListener(a);
                if (add) b.onClick.AddListener(a);
            }

            Wire(allowButton?.Button, OnAllowClicked);
            Wire(dontAllowButton?.Button, OnDontAllowClicked);
            Wire(deniedUnderstandButton?.Button, OnUnderstandClicked);
            Wire(unsupportedUnderstandButton?.Button, OnUnderstandClicked);
            Wire(reopenButton?.Button, OnReopenClicked);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private readonly CameraPermissionWatcher permissionWatcher = new();
        private bool cameraGranted;
        private bool deniedByWatcher;

        private static bool SessionStarted => ARSession.state >= ARSessionState.Ready;

        private void OnApplicationPause(bool paused)
        {
            if (paused) permissionWatcher.NotifyInterrupted(SessionStarted);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) permissionWatcher.NotifyInterrupted(SessionStarted);
        }

        // Only observes the permission: AR Foundation has already asked for it. Android restarts the app when the
        // permission is revoked, so watching stops once it is granted.
        private void Update()
        {
            if (cameraGranted || coordinator == null)
                return;

            cameraGranted = Permission.HasUserAuthorizedPermission(Permission.Camera);
            bool denied = permissionWatcher.Tick(cameraGranted, SessionStarted, Application.isFocused, Time.unscaledDeltaTime);
            SystemSubState state = coordinator.SystemState;

            if (denied && (state == SystemSubState.None || state == SystemSubState.TrackingLost))
            {
                deniedByWatcher = true;
                coordinator.SetSystemState(SystemSubState.PermissionDenied);
            }
            else if (cameraGranted && deniedByWatcher)
            {
                deniedByWatcher = false;
                if (state == SystemSubState.PermissionDenied || state == SystemSubState.AppExited)
                    coordinator.SetSystemState(SystemSubState.None);

                // The session started without a camera, so restart it now that one is available.
                ARSession session = FindAnyObjectByType<ARSession>();
                if (session != null)
                    session.Reset();
            }
        }
#endif

        /// <summary>Deterministic helper for Verification Gate and Edit-Mode Preview Switcher.</summary>
        public void ShowStateForPreview(SystemSubState state)
        {
            ApplyCopy();
            ApplySystemState(state, animate: false);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            ApplyCopy();
            // Rule #4: ShowBlockingSystemScrim is false for SystemSubState.None and SystemSubState.TrackingLost.
            SystemSubState target = snapshot.ShowBlockingSystemScrim ? snapshot.SystemState : SystemSubState.None;
            ApplySystemState(target, animate: Application.isPlaying && isActiveAndEnabled);
        }

        private void ApplySystemState(SystemSubState target, bool animate)
        {
            bool blocking = target == SystemSubState.PermissionRequest ||
                            target == SystemSubState.PermissionDenied ||
                            target == SystemSubState.Unsupported ||
                            target == SystemSubState.AppExited;

            bool stateChanged = target != shownState;
            shownState = target;

            if (!blocking)
            {
                StopAnims();
                if (permissionCard != null) permissionCard.SetActive(false);
                if (deniedCard != null) deniedCard.SetActive(false);
                if (unsupportedCard != null) unsupportedCard.SetActive(false);
                if (appExitedScreen != null) appExitedScreen.SetActive(false);
                if (root != null) root.SetActive(false);
                wasBlocking = false;
                return;
            }

            if (root != null && !root.activeSelf)
                root.SetActive(true);

            bool isAppExited = target == SystemSubState.AppExited;
            if (scrimImage != null && coordinator != null && coordinator.Theme != null)
                scrimImage.color = isAppExited ? (Color)coordinator.Theme.darkRoast : (Color)coordinator.Theme.modalScrim;

            if (permissionCard != null) permissionCard.SetActive(target == SystemSubState.PermissionRequest);
            if (deniedCard != null) deniedCard.SetActive(target == SystemSubState.PermissionDenied);
            if (unsupportedCard != null) unsupportedCard.SetActive(target == SystemSubState.Unsupported);
            if (appExitedScreen != null) appExitedScreen.SetActive(isAppExited);

            RebuildActiveLayout(target);

            if (!animate || (!stateChanged && wasBlocking))
            {
                SnapAllRest();
                wasBlocking = true;
                return;
            }

            StopAnims();
            if (!wasBlocking && scrimGroup != null)
                scrimAnim = UITransitionHelper.Fade(this, scrimGroup, 0f, 1f, 0.18f);

            switch (target)
            {
                case SystemSubState.PermissionRequest:
                    coordinator?.Audio?.PlayModalOpen();
                    cardAnim = UITransitionHelper.PopIn(this, permissionCardRect, permissionCardGroup, 0.92f, 0.20f);
                    break;
                case SystemSubState.PermissionDenied:
                    coordinator?.Audio?.PlayModalOpen();
                    cardAnim = UITransitionHelper.PopIn(this, deniedCardRect, deniedCardGroup, 0.92f, 0.20f);
                    break;
                case SystemSubState.Unsupported:
                    coordinator?.Audio?.PlayModalOpen();
                    cardAnim = UITransitionHelper.PopIn(this, unsupportedCardRect, unsupportedCardGroup, 0.92f, 0.20f);
                    break;
                case SystemSubState.AppExited:
                    if (appExitedGroup != null)
                        cardAnim = UITransitionHelper.Fade(this, appExitedGroup, 0f, 1f, 0.20f);
                    break;
            }

            wasBlocking = true;
        }

        private void ApplyCopy()
        {
            if (coordinator == null) return;
            UITextCatalog.SystemText s = coordinator.Text.system;

            if (permissionTitleLabel != null) permissionTitleLabel.text = s.permTitle;
            if (permissionBodyLabel != null) permissionBodyLabel.text = s.permBody;
            if (allowButton != null) allowButton.SetLabel(s.allow.ToUpperInvariant());
            if (dontAllowButton != null) dontAllowButton.SetLabel(s.dontAllow.ToUpperInvariant());

            if (deniedTitleLabel != null) deniedTitleLabel.text = s.deniedTitle;
            if (deniedBodyLabel != null) deniedBodyLabel.text = s.deniedBody;
            if (deniedUnderstandButton != null) deniedUnderstandButton.SetLabel(s.understandBtn.ToUpperInvariant());

            if (unsupportedTitleLabel != null) unsupportedTitleLabel.text = s.unsupportedTitle;
            if (unsupportedBodyLabel != null) unsupportedBodyLabel.text = s.unsupportedBody;
            if (unsupportedUnderstandButton != null) unsupportedUnderstandButton.SetLabel(s.understandBtn.ToUpperInvariant());

            if (appExitedTitleLabel != null) appExitedTitleLabel.text = s.appClosedTitle;
            if (appExitedBodyLabel != null) appExitedBodyLabel.text = s.appClosedBody;
            if (reopenButton != null) reopenButton.SetLabel(s.reopenBtn.ToUpperInvariant());
        }

        private void OnAllowClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
                Permission.RequestUserPermission(Permission.Camera);
#endif
            coordinator?.SetSystemState(SystemSubState.None);
        }

        private void OnDontAllowClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
            coordinator?.SetSystemState(SystemSubState.PermissionDenied);
        }

        private void OnUnderstandClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
            coordinator?.SetSystemState(SystemSubState.AppExited);
        }

        private void OnReopenClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
            coordinator?.SetSystemState(SystemSubState.None);
        }

        private void RebuildActiveLayout(SystemSubState target)
        {
            if (root == null || !root.activeInHierarchy) return;
            Canvas.ForceUpdateCanvases();
            if (root.transform is RectTransform rt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);

            GameObject activeObj = target switch
            {
                SystemSubState.PermissionRequest => permissionCard,
                SystemSubState.PermissionDenied => deniedCard,
                SystemSubState.Unsupported => unsupportedCard,
                SystemSubState.AppExited => appExitedScreen,
                _ => null
            };
            if (activeObj != null && activeObj.transform is RectTransform activeRt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(activeRt);
        }

        private void SnapAllRest()
        {
            if (scrimGroup != null) scrimGroup.alpha = 1f;
            Snap(permissionCardRect, permissionCardGroup);
            Snap(deniedCardRect, deniedCardGroup);
            Snap(unsupportedCardRect, unsupportedCardGroup);
            if (appExitedGroup != null) appExitedGroup.alpha = 1f;
        }

        private static void Snap(RectTransform rect, CanvasGroup group)
        {
            if (group != null) group.alpha = 1f;
            if (rect != null) rect.localScale = Vector3.one;
        }

        private void StopAnims()
        {
            if (scrimAnim != null) { StopCoroutine(scrimAnim); scrimAnim = null; }
            if (cardAnim != null) { StopCoroutine(cardAnim); cardAnim = null; }
        }
    }
}