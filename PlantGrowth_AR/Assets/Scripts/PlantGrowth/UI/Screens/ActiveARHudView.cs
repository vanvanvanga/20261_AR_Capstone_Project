using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Active AR Workspace (View 2): top status pill + Help FAB, non-blocking TrackingLostReticleBanner,
    /// right FAB column (Parts, Zoom, Conditions), default-expanded NarrationAccordionCard, unified
    /// PlaybackAndSaveCard (PlaybackRow + SaveReadyPrompt + SaveBar), and Snap-to-Gallery choreography.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActiveARHudView : MonoBehaviour
    {
        [Header("Core & Visibility")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private ZoomSliderDrawerView zoomDrawer;

        [Header("Top Bar")]
        [SerializeField] private Image statusDot;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private UIButtonVisual helpButton;

        [Header("Non-Blocking Tracking Lost Banner")]
        [SerializeField] private GameObject trackingLostBanner;
        [SerializeField] private TMP_Text trackingLostLabel;

        [Header("Right FAB Column")]
        [SerializeField] private RectTransform fabColumnRect;
        [SerializeField] private RectTransform bottomDockRect;
        [SerializeField] private RectTransform helpButtonRect;
        [SerializeField] private UIButtonVisual partsFab;
        [SerializeField] private UIAttentionRing partsAttentionRing;
        [SerializeField] private UIButtonVisual conditionsFab;

        [Header("Narration Accordion")]
        [SerializeField] private UIAccordionItem narrationAccordion;
        [SerializeField] private Image narrationWaterIcon;
        [SerializeField] private Image narrationLightIcon;
        [SerializeField] private TMP_Text narrationTitleLabel;
        [SerializeField] private TMP_Text narrationBodyLabel;

        [Header("Unified Playback & Save Card")]
        [SerializeField] private CanvasGroup playbackCardGroup;
        [SerializeField] private UIButtonVisual playPauseButton;
        [SerializeField] private Slider timelineScrubber;
        [SerializeField] private UIButtonVisual speedButton;
        [SerializeField] private GameObject saveReadyPrompt;
        [SerializeField] private TMP_Text saveReadyPrefixLabel;
        [SerializeField] private TMP_Text saveReadySuffixLabel;
        [SerializeField] private UIButtonVisual replayButton;
        [SerializeField] private UIButtonVisual galleryButton;
        [SerializeField] private UIButtonVisual saveShutterButton;
        [SerializeField] private UIAttentionRing saveAttentionRing;
        [SerializeField] private UIButtonVisual toggleHotspotsButton;

        [Header("Snap-to-Gallery FX")]
        [SerializeField] private Image snapFlashOverlay;
        [SerializeField] private RectTransform snapFlyCard;
        [SerializeField] private CanvasGroup snapFlyGroup;
        [SerializeField] private RawImage snapFlyImage;

        private bool snapInFlight;
        private int? displayedSavedCountOverride;
        private Texture2D snapTexture;
        private Coroutine snapRoutine;
        private string lastNarrationBody;
        private int lastDay;
        private string lastStageTitle;

        public bool IsSnapInFlight => snapInFlight;

        public void WireCore(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            ZoomSliderDrawerView zoomView,
            Image dot,
            TMP_Text statusText,
            UIButtonVisual helpBtn,
            GameObject lostBanner,
            TMP_Text lostText)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            zoomDrawer = zoomView;
            statusDot = dot;
            statusLabel = statusText;
            helpButton = helpBtn;
            trackingLostBanner = lostBanner;
            trackingLostLabel = lostText;
        }

        public void WireFabs(
            UIButtonVisual parts,
            UIAttentionRing partsRing,
            UIButtonVisual conditions)
        {
            partsFab = parts;
            partsAttentionRing = partsRing;
            conditionsFab = conditions;
        }

        public void WireBottomDock(
            UIAccordionItem narration,
            Image waterIcon,
            Image lightIcon,
            TMP_Text narrationTitle,
            TMP_Text narrationBody,
            CanvasGroup cardGroup,
            UIButtonVisual playPause,
            Slider scrubber,
            UIButtonVisual speed,
            GameObject savePrompt,
            TMP_Text promptPrefix,
            TMP_Text promptSuffix,
            UIButtonVisual replay,
            UIButtonVisual gallery,
            UIButtonVisual saveShutter,
            UIAttentionRing saveRing,
            UIButtonVisual hotspotsToggle)
        {
            narrationAccordion = narration;
            narrationWaterIcon = waterIcon;
            narrationLightIcon = lightIcon;
            narrationTitleLabel = narrationTitle;
            narrationBodyLabel = narrationBody;
            playbackCardGroup = cardGroup;
            playPauseButton = playPause;
            timelineScrubber = scrubber;
            speedButton = speed;
            saveReadyPrompt = savePrompt;
            saveReadyPrefixLabel = promptPrefix;
            saveReadySuffixLabel = promptSuffix;
            replayButton = replay;
            galleryButton = gallery;
            saveShutterButton = saveShutter;
            saveAttentionRing = saveRing;
            toggleHotspotsButton = hotspotsToggle;

            if (timelineScrubber != null)
            {
                var scrubListener = timelineScrubber.GetComponent<TimelineScrubListener>();
                if (scrubListener == null)
                    scrubListener = timelineScrubber.gameObject.AddComponent<TimelineScrubListener>();
                scrubListener.Bind(this);
            }
        }

        public void WireSnapFx(Image flashOverlay, RectTransform flyCard, CanvasGroup flyGroup, RawImage flyImage)
        {
            snapFlashOverlay = flashOverlay;
            snapFlyCard = flyCard;
            snapFlyGroup = flyGroup;
            snapFlyImage = flyImage;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        private void Awake()
        {
            if (snapFlashOverlay != null) snapFlashOverlay.gameObject.SetActive(false);
            if (snapFlyCard != null) snapFlyCard.gameObject.SetActive(false);
            if (trackingLostBanner != null) trackingLostBanner.SetActive(false);

            if (Application.isPlaying && root != null)
            {
                ARGestureHintView gestureHint = GetComponent<ARGestureHintView>() ?? gameObject.AddComponent<ARGestureHintView>();
                gestureHint.Bind(coordinator, root.transform);
            }
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            helpButton?.Button?.onClick.AddListener(OnHelpClicked);
            partsFab?.Button?.onClick.AddListener(OnPartsClicked);
            conditionsFab?.Button?.onClick.AddListener(OnConditionsClicked);
            playPauseButton?.Button?.onClick.AddListener(OnPlayPauseClicked);
            speedButton?.Button?.onClick.AddListener(OnSpeedClicked);
            replayButton?.Button?.onClick.AddListener(OnReplayClicked);
            galleryButton?.Button?.onClick.AddListener(OnGalleryClicked);
            saveShutterButton?.Button?.onClick.AddListener(OnSaveShutterClicked);
            toggleHotspotsButton?.Button?.onClick.AddListener(OnToggleHotspotsClicked);
            if (timelineScrubber != null) timelineScrubber.onValueChanged.AddListener(OnScrubberChanged);
            if (narrationAccordion != null) narrationAccordion.Toggled += OnNarrationToggled;
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            helpButton?.Button?.onClick.RemoveListener(OnHelpClicked);
            partsFab?.Button?.onClick.RemoveListener(OnPartsClicked);
            conditionsFab?.Button?.onClick.RemoveListener(OnConditionsClicked);
            playPauseButton?.Button?.onClick.RemoveListener(OnPlayPauseClicked);
            speedButton?.Button?.onClick.RemoveListener(OnSpeedClicked);
            replayButton?.Button?.onClick.RemoveListener(OnReplayClicked);
            galleryButton?.Button?.onClick.RemoveListener(OnGalleryClicked);
            saveShutterButton?.Button?.onClick.RemoveListener(OnSaveShutterClicked);
            toggleHotspotsButton?.Button?.onClick.RemoveListener(OnToggleHotspotsClicked);
            if (timelineScrubber != null) timelineScrubber.onValueChanged.RemoveListener(OnScrubberChanged);
            if (narrationAccordion != null) narrationAccordion.Toggled -= OnNarrationToggled;

            ClearSnapAnim();
        }

        private void Update()
        {
            if (root == null || !root.activeInHierarchy || statusDot == null || coordinator == null)
                return;

            PlantARHudSnapshot snapshot = coordinator.CurrentSnapshot;
            bool trackingLost = !snapshot.IsTracking || snapshot.SystemState == SystemSubState.TrackingLost;
            if (!trackingLost)
            {
                // arPulse: scale 1 <-> 1.18, alpha 0.82 <-> 0.35 on 1.8s ease-in-out loop
                float wave = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / 1.8f * Mathf.PI * 2f);
                float s = Mathf.Lerp(1f, 1.18f, wave);
                statusDot.rectTransform.localScale = new Vector3(s, s, 1f);
                Color c = statusDot.color;
                c.a = Mathf.Lerp(0.82f, 0.35f, wave);
                statusDot.color = c;
            }
            else
            {
                statusDot.rectTransform.localScale = Vector3.one;
                Color c = statusDot.color;
                c.a = 1f;
                statusDot.color = c;
            }
        }

        private void OnHelpClicked() => coordinator?.OpenSheet(HudSheet.Help);

        private void OnPartsClicked()
        {
            if (coordinator == null) return;
            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            zoomDrawer?.CloseDrawer(animate: false);
            coordinator.ToggleSheet(HudSheet.Parts);
        }

        private void OnConditionsClicked()
        {
            if (coordinator == null) return;
            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            zoomDrawer?.CloseDrawer(animate: false);
            coordinator.ToggleSheet(HudSheet.Conditions);
        }

        private void OnPlayPauseClicked() => coordinator?.TogglePlayPauseOrReplay();

        internal void OnScrubBegin()
        {
            if (coordinator == null)
                return;

            if (!coordinator.CurrentSnapshot.CanSeekTimeline)
            {
                string msg = coordinator.Text.toasts.playThroughToSeek;
                if (string.IsNullOrWhiteSpace(msg))
                    msg = "Play through this condition once to seek";
                coordinator.ShowToast(msg);
                return;
            }

            coordinator.BeginScrub();
        }

        private void OnScrubberChanged(float val)
        {
            if (coordinator == null)
                return;

            if (!coordinator.CurrentSnapshot.CanSeekTimeline)
            {
                timelineScrubber?.SetValueWithoutNotify(coordinator.CurrentSnapshot.ObservationProgress);
                return;
            }

            coordinator.ScrubTo(val);
        }

        private void OnSpeedClicked()
        {
            if (coordinator == null) return;
            coordinator.CycleSpeed();
            string fmt = coordinator.Text.toasts.speedFormat;
            coordinator.ShowToast(UITextCatalog.SafeFormat(fmt, FormatSpeed(coordinator.CurrentSnapshot.PlaybackSpeed)));
        }

        private void OnReplayClicked()
        {
            if (coordinator == null) return;
            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            if (!s.CanRestart)
            {
                coordinator.ShowToast(coordinator.Text.toasts.alreadyDay0);
                return;
            }

            coordinator.ResetExperiment();
            if (replayButton != null && replayButton.Icon != null)
                UITransitionHelper.SpinZCCW(this, replayButton.Icon.rectTransform, 0.48f);
            coordinator.ShowToast(s.HasGrowthToRestart ? coordinator.Text.toasts.restartedDay0 : coordinator.Text.toasts.viewReset);
        }

        private void OnGalleryClicked()
        {
            if (coordinator == null) return;
            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            int shownCount = displayedSavedCountOverride ?? s.SavedResultCount;
            if (shownCount <= 0)
            {
                coordinator.ShowToast(coordinator.Text.toasts.saveOneFirst);
                return;
            }
            coordinator.OpenSheet(HudSheet.Gallery);
        }

        private void OnSaveShutterClicked()
        {
            if (coordinator == null || snapInFlight)
                return;

            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            if (s.CurrentComboSaved)
            {
                coordinator.ShowToast(coordinator.Text.toasts.alreadyCollected);
                return;
            }
            if (!s.CanSaveCurrentResult)
            {
                coordinator.ShowToast(coordinator.Text.toasts.growToDay5);
                return;
            }

            TriggerSnapSave();
        }

        private void OnToggleHotspotsClicked() => coordinator?.ToggleHotspotsVisible();

        private void OnNarrationToggled(bool expanded) => RefreshNarrationTitle(expanded);

        private void RefreshNarrationTitle(bool expanded)
        {
            if (narrationTitleLabel == null || coordinator == null)
                return;

            UITextCatalog.ArHudText ar = coordinator.Text.arHud;
            narrationTitleLabel.text = expanded
                ? UITextCatalog.SafeFormat(ar.dayStageFormat, lastDay, lastStageTitle ?? string.Empty)
                : UITextCatalog.SafeFormat(ar.daySummaryFormat, lastDay);
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool visible = snapshot.ActiveTab == AppTab.ARLab &&
                           snapshot.HasPlant &&
                           !snapshot.ShowBlockingSystemScrim &&
                           (snapshot.ActiveSheet == HudSheet.None ||
                            snapshot.ActiveSheet == HudSheet.Parts ||
                            snapshot.ActiveSheet == HudSheet.Conditions);

            if (root != null && root.activeSelf != visible)
                root.SetActive(visible);

            if (!visible)
            {
                ClearSnapAnim();
                return;
            }

            if (coordinator == null)
                return;

            UITheme theme = coordinator.Theme;
            UITextCatalog text = coordinator.Text;
            bool isPlaying = snapshot.Playback == PlaybackStatus.Playing;
            bool trackingLost = !snapshot.IsTracking || snapshot.SystemState == SystemSubState.TrackingLost;

            // Top status pill + non-blocking TrackingLost banner
            if (statusLabel != null)
                statusLabel.text = trackingLost ? text.scan.markerLost : text.scan.markerDetected;
            if (statusDot != null && theme != null)
            {
                Color dotCol = trackingLost ? (Color)theme.honeyGold : (Color)theme.moss;
                dotCol.a = statusDot.color.a;
                statusDot.color = dotCol;
            }
            if (trackingLostBanner != null && trackingLostBanner.activeSelf != trackingLost)
                trackingLostBanner.SetActive(trackingLost);
            if (trackingLostLabel != null)
                trackingLostLabel.text = text.scan.trackingLostBanner;

            // Dim ONLY PlaybackAndSaveCard when tracking is lost (no scrim; Help & BottomTabBar stay clickable)
            if (playbackCardGroup != null)
            {
                playbackCardGroup.alpha = trackingLost ? 0.40f : 1f;
                playbackCardGroup.interactable = !trackingLost;
                playbackCardGroup.blocksRaycasts = !trackingLost;
            }

            // Right FAB column
            bool partsOpen = snapshot.ActiveSheet == HudSheet.Parts;
            if (partsFab != null && theme != null)
            {
                Color partsEdge = partsOpen ? (Color)theme.mossDark : (Color)theme.moss;
                partsFab.ConfigureColors(
                    theme.mossWash, theme.mossDark,
                    theme.moss, Color.white,
                    partsEdge, partsEdge);
                partsFab.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                partsFab.SetSelected(partsOpen);
                partsFab.SetState(isPlaying ? UIButtonVisual.InteractionState.SoftLocked : UIButtonVisual.InteractionState.Enabled);

                bool allParts = snapshot.ExploredPartCount >= PlayerProgressStore.TotalPlantParts;
                partsFab.SetBadge(
                    snapshot.ExploredPartCount.ToString(),
                    snapshot.ExploredPartCount > 0,
                    showCheck: allParts,
                    badgeColor: allParts ? (Color)theme.chestnut : (Color)theme.moss);
            }
            if (partsAttentionRing != null)
                partsAttentionRing.SetActive(snapshot.ExploredPartCount == 0 && !isPlaying && !trackingLost && !partsOpen);

            bool condOpen = snapshot.ActiveSheet == HudSheet.Conditions;
            if (conditionsFab != null && theme != null)
            {
                Color condEdge = condOpen ? (Color)theme.siennaDark : (Color)theme.sienna;
                conditionsFab.ConfigureColors(
                    theme.siennaTint, theme.siennaDark,
                    theme.sienna, Color.white,
                    condEdge, condEdge);
                conditionsFab.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                conditionsFab.SetSelected(condOpen);
                conditionsFab.SetState(isPlaying ? UIButtonVisual.InteractionState.SoftLocked : UIButtonVisual.InteractionState.Enabled);
            }

            // Narration Accordion
            lastDay = snapshot.SimulatedDay;
            lastStageTitle = snapshot.StageTitle;
            RefreshNarrationTitle(narrationAccordion == null || narrationAccordion.IsExpanded);

            if (narrationWaterIcon != null && theme != null)
            {
                narrationWaterIcon.sprite = snapshot.Water switch
                {
                    WaterCondition.NoWater => theme.iconWaterOff,
                    WaterCondition.ExcessWater => theme.iconWaterExcess,
                    _ => theme.iconWaterDrop
                };
                narrationWaterIcon.color = snapshot.Water switch
                {
                    WaterCondition.NoWater => theme.umber,
                    WaterCondition.ExcessWater => theme.slateBlueDark,
                    _ => theme.slateBlue
                };
            }
            if (narrationLightIcon != null && theme != null)
            {
                bool lit = snapshot.Light == LightCondition.AdequateLight;
                narrationLightIcon.sprite = lit ? theme.iconSun : theme.iconMoon;
                narrationLightIcon.color = lit ? theme.honeyGold : theme.umber;
            }
            if (narrationBodyLabel != null && lastNarrationBody != snapshot.StageDescription)
            {
                lastNarrationBody = snapshot.StageDescription;
                narrationBodyLabel.text = snapshot.StageDescription ?? string.Empty;
                narrationAccordion?.RefreshExpandedHeight();
            }

            // PlaybackRow
            if (playPauseButton != null && theme != null)
                playPauseButton.SetIcon(isPlaying ? theme.iconPause : theme.iconPlay);
            if (timelineScrubber != null)
            {
                bool canSeek = snapshot.CanSeekTimeline;
                if (timelineScrubber.interactable != canSeek)
                    timelineScrubber.interactable = canSeek;
                if (timelineScrubber.handleRect != null && timelineScrubber.handleRect.gameObject.activeSelf != canSeek)
                    timelineScrubber.handleRect.gameObject.SetActive(canSeek);
                timelineScrubber.SetValueWithoutNotify(snapshot.ObservationProgress);
            }
            if (speedButton != null)
                speedButton.SetLabel(UITextCatalog.SafeFormat(text.arHud.speedFormat, FormatSpeed(snapshot.PlaybackSpeed)));
            // Conditional SaveReadyPrompt
            bool canSaveNew = snapshot.CanSaveCurrentResult && !snapshot.CurrentComboSaved && !isPlaying && !trackingLost;
            if (saveReadyPrompt != null && saveReadyPrompt.activeSelf != canSaveNew)
                saveReadyPrompt.SetActive(canSaveNew);
            if (saveReadyPrefixLabel != null) saveReadyPrefixLabel.text = text.arHud.saveReadyPrefix;
            if (saveReadySuffixLabel != null) saveReadySuffixLabel.text = text.arHud.saveReadySuffix;

            // SaveBar controls
            if (replayButton != null && theme != null)
            {
                replayButton.ConfigureColors(Color.clear, theme.chestnut, Color.clear, theme.chestnut, Color.clear);
                replayButton.ConfigureDisabledColors(Color.clear, theme.mutedStone);
                replayButton.SetState(snapshot.CanRestart ? UIButtonVisual.InteractionState.Enabled : UIButtonVisual.InteractionState.SoftLocked);
            }

            int shownCount = displayedSavedCountOverride ?? snapshot.SavedResultCount;
            bool allSaved = shownCount >= PlayerProgressStore.TotalConditionSlots;
            if (galleryButton != null && theme != null)
            {
                galleryButton.ConfigureColors(Color.clear, theme.honeyDark, Color.clear, theme.honeyDark, Color.clear);
                galleryButton.ConfigureDisabledColors(Color.clear, theme.mutedStone);
                bool galleryEnabled = shownCount > 0 && !isPlaying;
                galleryButton.SetState(galleryEnabled ? UIButtonVisual.InteractionState.Enabled : UIButtonVisual.InteractionState.SoftLocked);
                galleryButton.SetBadge(
                    shownCount.ToString(),
                    shownCount > 0,
                    showCheck: allSaved,
                    badgeColor: allSaved ? (Color)theme.chestnut : (Color)theme.moss);
            }

            if (saveShutterButton != null && theme != null)
            {
                saveShutterButton.ConfigureColors(theme.chestnut, Color.white, theme.chestnut, Color.white, theme.chestnut);
                saveShutterButton.ConfigureDisabledColors(theme.disabledBg, theme.taupe); // Change 2nd param to `theme.disabledInk` for darker border at full opacity
                saveShutterButton.SetState(canSaveNew ? UIButtonVisual.InteractionState.Enabled : UIButtonVisual.InteractionState.SoftLocked);
                saveShutterButton.SetBadge(
                    string.Empty,
                    snapshot.CurrentComboSaved,
                    showCheck: true,
                    badgeColor: theme.moss);
            }
            if (saveAttentionRing != null)
                saveAttentionRing.SetActive(canSaveNew);

            if (toggleHotspotsButton != null && theme != null)
            {
                toggleHotspotsButton.ConfigureColors(Color.clear, theme.slateBlue, Color.clear, theme.slateBlue, Color.clear);
                toggleHotspotsButton.SetIcon(snapshot.HotspotsVisible ? theme.iconHotspot : theme.iconHotspotOff);
                toggleHotspotsButton.SetState(UIButtonVisual.InteractionState.Enabled);
            }

            RefreshFabColumnPosition();
        }

        private void TriggerSnapSave()
        {
            if (coordinator == null)
                return;

            int preCount = coordinator.CurrentSnapshot.SavedResultCount;
            if (!Application.isPlaying || !isActiveAndEnabled || snapFlyCard == null || galleryButton == null)
            {
                if (coordinator.TrySaveCurrentResult(out _))
                {
                    int newCount = coordinator.CurrentSnapshot.SavedResultCount;
                    coordinator.ShowToast(UITextCatalog.SafeFormat(coordinator.Text.toasts.conditionSavedFormat, newCount));
                    if (newCount >= PlayerProgressStore.TotalConditionSlots)
                        coordinator.TriggerGalleryCompleteCelebration();
                }
                return;
            }

            snapInFlight = true;
            displayedSavedCountOverride = preCount;
            snapRoutine = StartCoroutine(SnapChoreographyRoutine());
        }

        private IEnumerator SnapChoreographyRoutine()
        {
            // Capture live frame at end of frame before UI flash overlays it.
            yield return new WaitForEndOfFrame();
            Texture2D captured = ScreenCapture.CaptureScreenshotAsTexture();
            DestroySnapTexture();
            snapTexture = captured;

            if (!coordinator.TrySaveCurrentResult(out _))
            {
                ClearSnapAnim();
                yield break;
            }

            int finalCount = coordinator.CurrentSnapshot.SavedResultCount;

            // 1. Warm Ivory shutter flash (0.16s)
            if (snapFlashOverlay != null)
            {
                Color flash = coordinator.Theme != null ? (Color)coordinator.Theme.ivory : Color.white;
                flash.a = 0.72f;
                snapFlashOverlay.color = flash;
                UITransitionHelper.FlashOut(this, snapFlashOverlay, 0.72f, 0.16f);
            }

            // 2. Fly thumbnail snapshot into Gallery button (0.50s), holding Gallery count until landing
            if (snapFlyImage != null)
                snapFlyImage.texture = snapTexture;
            if (snapFlyCard != null)
            {
                snapFlyCard.anchoredPosition = Vector2.zero;
                snapFlyCard.localScale = Vector3.one;
                snapFlyCard.gameObject.SetActive(true);
            }
            if (snapFlyGroup != null)
                snapFlyGroup.alpha = 1f;

            bool flyDone = false;
            UITransitionHelper.FlyRectToTarget(
                this,
                snapFlyCard,
                snapFlyGroup,
                galleryButton.transform.position,
                0.50f,
                () => flyDone = true);

            while (!flyDone)
                yield return null;

            if (snapFlyCard != null)
                snapFlyCard.gameObject.SetActive(false);

            // 3. Increment visible Gallery badge + catch-bump (0.34s) + badge-pop (0.36s)
            displayedSavedCountOverride = null;
            OnStateChanged(coordinator.CurrentSnapshot);
            UITransitionHelper.CatchBump(this, galleryButton.transform as RectTransform, 0.34f);
            UITransitionHelper.BadgePop(this, galleryButton.BadgeRect, 0.36f);

            coordinator.ShowToast(UITextCatalog.SafeFormat(coordinator.Text.toasts.conditionSavedFormat, finalCount));
            if (finalCount >= PlayerProgressStore.TotalConditionSlots)
                coordinator.TriggerGalleryCompleteCelebration();

            DestroySnapTexture();
            snapInFlight = false;
            snapRoutine = null;
        }

        public void ClearSnapAnim()
        {
            if (snapRoutine != null)
            {
                StopCoroutine(snapRoutine);
                snapRoutine = null;
            }
            snapInFlight = false;
            displayedSavedCountOverride = null;
            if (snapFlashOverlay != null) snapFlashOverlay.gameObject.SetActive(false);
            if (snapFlyCard != null) snapFlyCard.gameObject.SetActive(false);
            DestroySnapTexture();
        }

        private void DestroySnapTexture()
        {
            if (snapTexture != null)
            {
                if (Application.isPlaying)
                    Destroy(snapTexture);
                else
                    DestroyImmediate(snapTexture);
                snapTexture = null;
            }
            if (snapFlyImage != null)
                snapFlyImage.texture = null;
        }

        private static string FormatSpeed(float speed) =>
            Mathf.Approximately(speed, 0.5f) ? "0.5" : Mathf.Approximately(speed, 2f) ? "2" : "1";

        public void WireDynamicLayout(RectTransform fabCol, RectTransform bottomDock, RectTransform helpRect)
        {
            fabColumnRect = fabCol;
            bottomDockRect = bottomDock;
            helpButtonRect = helpRect;
        }
        private void LateUpdate()
        {
            if (root != null && root.activeInHierarchy)
                RefreshFabColumnPosition();
        }

        public void RefreshFabColumnPosition()
        {
            if (root == null || !root.activeInHierarchy || fabColumnRect == null || bottomDockRect == null)
                return;

            var visualRect = root.transform as RectTransform;
            if (visualRect == null)
                return;

            Rect vr = visualRect.rect;
            if (vr.height <= 1f)
                return;

            // Rebuild bottom dock immediately so newly shown SaveReadyPrompt / expanded narration height is up to date.
            LayoutRebuilder.ForceRebuildLayoutImmediate(bottomDockRect);

            // BottomDockAboveTabBar is bottom-anchored (anchorMin.y = anchorMax.y = pivot.y = 0) inside VisualRoot.
            float dockHeight = Mathf.Max(bottomDockRect.rect.height, LayoutUtility.GetPreferredHeight(bottomDockRect));
            float dockTopLocalY = vr.yMin + bottomDockRect.anchoredPosition.y + dockHeight;

            // Lowest & highest points of the 3-FAB stack relative to FabColumnAnchor center.
            float lowestLocalY = -ZoomSliderDrawerView.FabRestOffsetY - 74f;
            float highestLocalY = ZoomSliderDrawerView.FabRestOffsetY + 74f;
            if (conditionsFab != null)
            {
                var cr = (RectTransform)conditionsFab.transform;
                float ch = cr.rect.height > 1f ? cr.rect.height : cr.sizeDelta.y;
                lowestLocalY = cr.anchoredPosition.y - Mathf.Max(ch, 148f) * 0.5f;
            }
            if (partsFab != null)
            {
                var pr = (RectTransform)partsFab.transform;
                float ph = pr.rect.height > 1f ? pr.rect.height : pr.sizeDelta.y;
                highestLocalY = pr.anchoredPosition.y + Mathf.Max(ph, 148f) * 0.5f;
            }

            float anchorBaseY = Mathf.Lerp(vr.yMin, vr.yMax, fabColumnRect.anchorMin.y);
            const float margin = 36f;
            float minCenterY = dockTopLocalY + margin - lowestLocalY;

            // Keep PartsFab cleanly below HelpBtn at top-right.
            float helpBottomLocalY = vr.yMax - 168f;
            if (helpButtonRect != null)
            {
                float hh = helpButtonRect.rect.height > 1f ? helpButtonRect.rect.height : helpButtonRect.sizeDelta.y;
                helpBottomLocalY = vr.yMax + helpButtonRect.anchoredPosition.y - hh;
            }
            float maxCenterY = helpBottomLocalY - margin - highestLocalY;

            float targetCenterY = Mathf.Max(anchorBaseY, minCenterY);
            if (maxCenterY >= anchorBaseY)
                targetCenterY = Mathf.Min(targetCenterY, maxCenterY);

            Vector2 pos = fabColumnRect.anchoredPosition;
            float desiredY = targetCenterY - anchorBaseY;
            if (!Mathf.Approximately(pos.y, desiredY))
            {
                pos.y = desiredY;
                fabColumnRect.anchoredPosition = pos;
            }
        }
    }
}