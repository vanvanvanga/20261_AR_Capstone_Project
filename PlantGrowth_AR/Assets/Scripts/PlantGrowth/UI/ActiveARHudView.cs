using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Controls the Active AR HUD chrome (Earth/Botanical design):
    /// top status pill + Help, right FAB column (Parts, fixed-anchor Zoom drawer, Conditions),
    /// default-expanded Narration accordion, Playback bar with Day 0-4 notches, and Save bar.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ActiveARHudView : MonoBehaviour
    {
        [Header("Core")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private EarthConditionSheetView conditionSheet;
        [SerializeField] private GameObject root;

        [Header("Top Chrome")]
        [SerializeField] private Image statusDot;
        [SerializeField] private RectTransform statusDotRect;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private UIButtonVisual helpButton;

        [Header("Right FAB Column & Zoom Drawer")]
        [SerializeField] private UIButtonVisual partsFab;
        [SerializeField] private UIButtonVisual zoomFab;
        [SerializeField] private GameObject zoomDrawerRoot;
        [SerializeField] private RectTransform zoomDrawerRect;
        [SerializeField] private CanvasGroup zoomDrawerGroup;
        [SerializeField] private Slider zoomSlider;
        [SerializeField] private TMP_Text zoomReadoutLabel;
        [SerializeField] private TMP_Text zoomMaxLabel;
        [SerializeField] private TMP_Text zoomMinLabel;
        [SerializeField] private UIButtonVisual conditionsFab;

        [Header("Narration Accordion (Expanded by Default)")]
        [SerializeField] private Button narrationHeaderButton;
        [SerializeField] private TMP_Text narrationDayPillLabel;
        [SerializeField] private Image narrationWaterIcon;
        [SerializeField] private Image narrationLightIcon;
        [SerializeField] private RectTransform narrationChevronRect;
        [SerializeField] private LayoutElement narrationBodyLayout;
        [SerializeField] private CanvasGroup narrationBodyGroup;
        [SerializeField] private TMP_Text narrationTitleLabel;
        [SerializeField] private TMP_Text narrationDescLabel;
        [SerializeField] private float narrationCollapsedHeight = 0f;
        [SerializeField] private float narrationExpandedHeight = 148f;

        [Header("Playback Bar")]
        [SerializeField] private UIButtonVisual playPauseButton;
        [SerializeField] private Slider timelineSlider;
        [SerializeField] private TMP_Text dayUnitLabel;
        [SerializeField] private UIButtonVisual speedButton;

        [Header("Save Prompt & Save Bar")]
        [SerializeField] private GameObject saveReadyBanner;
        [SerializeField] private TMP_Text saveReadyPrefixLabel;
        [SerializeField] private TMP_Text saveReadySuffixLabel;
        [SerializeField] private UIButtonVisual replayButton;
        [SerializeField] private UIButtonVisual galleryButton;
        [SerializeField] private UIButtonVisual saveSnapButton;
        [SerializeField] private RectTransform saveSnapRect;
        [SerializeField] private UIButtonVisual hotspotsToggleButton;
        [SerializeField] private RectTransform flyGhostRect;
        [SerializeField] private CanvasGroup flyGhostGroup;
        [SerializeField] private RawImage flyThumbnail;
        [SerializeField] private Image snapFlashOverlay;

        [Header("Attention Ring FX (fabGlow, 2.0s loop)")]
        [SerializeField] private UIAttentionRing partsAttentionRing;
        [SerializeField] private UIAttentionRing saveAttentionRing;

        private bool narrationExpanded = true;
        private bool zoomOpen;
        private bool suppressZoomSlider;
        private bool isScrubbing;
        private Coroutine zoomAnimCoroutine;
        private Coroutine narrationAnimCoroutine;
        private Coroutine chevronAnimCoroutine;
        private Coroutine spinAnimCoroutine;
        private Coroutine flyAnimCoroutine;

        // Snap-to-Gallery choreography (snapFlashOut 0.16s -> snapFlyIntoCollection 0.50s -> arCatchBump 0.34s + arBadgePop 0.36s)
        private Coroutine snapRoutine;
        private Coroutine bumpRoutine;
        private Coroutine badgePopRoutine;
        private bool snapHoldActive;
        private int snapHoldCount;
        private int pendingSnapCount;
        private Texture2D snapTexture;

        // Stationary-thumb zoom drawer
        private bool zoomDragging;
        private bool zoomPointerOnHandle;
        private Vector2 zoomPointerDownPos;
        private float zoomPointerDownTime;
        private bool fabShiftActive;
        private bool fabRestCaptured;
        private float partsRestLocalY;
        private float condRestLocalY;
        private readonly Vector3[] zoomCorners = new Vector3[4];

        private AppTab lastTab = AppTab.ARLab;
        private HudSheet lastSheet = HudSheet.None;
        private string lastNarrationDesc;
        private string lastNarrationTitle;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            EarthConditionSheetView condSheet,
            GameObject hudRoot,
            Image dotImg,
            RectTransform dotTransform,
            TMP_Text statusText,
            UIButtonVisual helpBtn,
            UIButtonVisual partsBtn,
            UIButtonVisual zoomBtn,
            GameObject zoomDrawer,
            RectTransform zoomRect,
            CanvasGroup zoomGroup,
            Slider zoomSldr,
            TMP_Text zoomReadout,
            TMP_Text zoomMax,
            TMP_Text zoomMin,
            UIButtonVisual condBtn,
            Button narHeaderBtn,
            TMP_Text narDayLabel,
            Image narWaterImg,
            Image narLightImg,
            RectTransform narChevron,
            LayoutElement narBodyLayout,
            CanvasGroup narBodyGroup,
            TMP_Text narTitle,
            TMP_Text narDesc,
            UIButtonVisual playBtn,
            Slider scrubber,
            TMP_Text dayUnit,
            UIButtonVisual speedBtn,
            GameObject readyBanner,
            TMP_Text readyPrefix,
            TMP_Text readySuffix,
            UIButtonVisual replayBtn,
            UIButtonVisual galleryBtn,
            UIButtonVisual snapBtn,
            RectTransform snapRect,
            UIButtonVisual hotspotsBtn,
            RectTransform ghostRect,
            CanvasGroup ghostGroup,
            RawImage ghostThumbnail,
            Image flashOverlay,
            UIAttentionRing partsRing,
            UIAttentionRing saveRing)
        {
            coordinator = hudCoordinator;
            conditionSheet = condSheet;
            root = hudRoot;
            statusDot = dotImg;
            statusDotRect = dotTransform;
            statusLabel = statusText;
            helpButton = helpBtn;
            partsFab = partsBtn;
            zoomFab = zoomBtn;
            zoomDrawerRoot = zoomDrawer;
            zoomDrawerRect = zoomRect;
            zoomDrawerGroup = zoomGroup;
            zoomSlider = zoomSldr;
            zoomReadoutLabel = zoomReadout;
            zoomMaxLabel = zoomMax;
            zoomMinLabel = zoomMin;
            conditionsFab = condBtn;
            narrationHeaderButton = narHeaderBtn;
            narrationDayPillLabel = narDayLabel;
            narrationWaterIcon = narWaterImg;
            narrationLightIcon = narLightImg;
            narrationChevronRect = narChevron;
            narrationBodyLayout = narBodyLayout;
            narrationBodyGroup = narBodyGroup;
            narrationTitleLabel = narTitle;
            narrationDescLabel = narDesc;
            playPauseButton = playBtn;
            timelineSlider = scrubber;
            dayUnitLabel = dayUnit;
            speedButton = speedBtn;
            saveReadyBanner = readyBanner;
            saveReadyPrefixLabel = readyPrefix;
            saveReadySuffixLabel = readySuffix;
            replayButton = replayBtn;
            galleryButton = galleryBtn;
            saveSnapButton = snapBtn;
            saveSnapRect = snapRect;
            hotspotsToggleButton = hotspotsBtn;
            flyGhostRect = ghostRect;
            flyGhostGroup = ghostGroup;
            flyThumbnail = ghostThumbnail;
            snapFlashOverlay = flashOverlay;
            partsAttentionRing = partsRing;
            saveAttentionRing = saveRing;
        }

        private void Awake()
        {
            if (zoomDrawerRoot != null)
                zoomDrawerRoot.SetActive(false);
            if (flyGhostRect != null)
                flyGhostRect.gameObject.SetActive(false);
            ApplyNarrationImmediate();
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                coordinator.ZoomScaleChanged += OnCoordinatorZoomChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            helpButton?.Button?.onClick.AddListener(OnHelpClicked);
            partsFab?.Button?.onClick.AddListener(OnPartsClicked);
            zoomFab?.Button?.onClick.AddListener(OnZoomClicked);
            conditionsFab?.Button?.onClick.AddListener(OnConditionsClicked);
            narrationHeaderButton?.onClick.AddListener(OnNarrationHeaderClicked);
            playPauseButton?.Button?.onClick.AddListener(OnPlayPauseClicked);
            speedButton?.Button?.onClick.AddListener(OnSpeedClicked);
            replayButton?.Button?.onClick.AddListener(OnReplayClicked);
            galleryButton?.Button?.onClick.AddListener(OnGalleryClicked);
            saveSnapButton?.Button?.onClick.AddListener(OnSaveSnapClicked);
            hotspotsToggleButton?.Button?.onClick.AddListener(OnHotspotsClicked);
            zoomSlider?.onValueChanged.AddListener(OnZoomSliderChanged);
            if (zoomSlider != null)
                AttachZoomPointerTriggers(zoomSlider.gameObject);

            if (timelineSlider != null)
            {
                timelineSlider.onValueChanged.AddListener(OnTimelineSliderChanged);
                AttachScrubPointerTriggers(timelineSlider.gameObject);
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged -= OnStateChanged;
                coordinator.ZoomScaleChanged -= OnCoordinatorZoomChanged;
            }

            helpButton?.Button?.onClick.RemoveListener(OnHelpClicked);
            partsFab?.Button?.onClick.RemoveListener(OnPartsClicked);
            zoomFab?.Button?.onClick.RemoveListener(OnZoomClicked);
            conditionsFab?.Button?.onClick.RemoveListener(OnConditionsClicked);
            narrationHeaderButton?.onClick.RemoveListener(OnNarrationHeaderClicked);
            playPauseButton?.Button?.onClick.RemoveListener(OnPlayPauseClicked);
            speedButton?.Button?.onClick.RemoveListener(OnSpeedClicked);
            replayButton?.Button?.onClick.RemoveListener(OnReplayClicked);
            galleryButton?.Button?.onClick.RemoveListener(OnGalleryClicked);
            saveSnapButton?.Button?.onClick.RemoveListener(OnSaveSnapClicked);
            hotspotsToggleButton?.Button?.onClick.RemoveListener(OnHotspotsClicked);
            zoomSlider?.onValueChanged.RemoveListener(OnZoomSliderChanged);
            timelineSlider?.onValueChanged.RemoveListener(OnTimelineSliderChanged);
            CancelSnapAnim(finishSave: true);
        }

        private void Update()
        {
            if (root == null || !root.activeInHierarchy || statusDotRect == null)
                return;

            float pulse = 0.85f + 0.25f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f));
            statusDotRect.localScale = new Vector3(pulse, pulse, 1f);
        }

        private void LateUpdate()
        {
            if (root == null || !root.activeInHierarchy)
                return;

            if (zoomOpen && zoomDrawerRoot != null && zoomDrawerRoot.activeSelf)
                AlignZoomDrawerToFab(false);
            UpdateFabShiftAroundZoom();
        }

        public void DismissOpenFabSheets(bool commitConditions = true)
        {
            if (coordinator == null)
                return;

            HudSheet sheet = coordinator.CurrentSnapshot.ActiveSheet;
            if (sheet == HudSheet.Conditions)
            {
                if (commitConditions && conditionSheet != null)
                    conditionSheet.CommitAndClose();
                else
                    coordinator.CloseSheet();
            }
            else if (sheet == HudSheet.Parts)
            {
                coordinator.CloseSheet();
            }

            if (zoomOpen)
                SetZoomDrawerOpen(false);
        }

        private void OnHelpClicked()
        {
            DismissOpenFabSheets(true);
            coordinator?.OpenSheet(HudSheet.Help);
        }

        private void OnPartsClicked()
        {
            if (coordinator == null)
                return;

            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.ActiveSheet == HudSheet.Parts)
            {
                coordinator.CloseSheet();
                return;
            }

            if (!s.CanOpenParts)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }

            DismissOpenFabSheets(true);
            coordinator.OpenSheet(HudSheet.Parts);
        }

        private void OnZoomClicked()
        {
            bool opening = !zoomOpen;
            if (opening)
                DismissOpenFabSheets(true);
            SetZoomDrawerOpen(opening);
        }

        private void OnConditionsClicked()
        {
            if (coordinator == null)
                return;

            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.ActiveSheet == HudSheet.Conditions)
            {
                DismissOpenFabSheets(true);
                return;
            }

            if (!s.CanOpenConditions)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }

            DismissOpenFabSheets(true);
            coordinator.OpenSheet(HudSheet.Conditions);
        }

        private void OnNarrationHeaderClicked()
        {
            narrationExpanded = !narrationExpanded;
            coordinator?.Audio?.PlayAccordionToggle();
            AnimateNarrationState();
        }

        private void OnPlayPauseClicked()
        {
            DismissOpenFabSheets(true);
            coordinator?.TogglePlayPauseOrReplay();
        }

        private void OnSpeedClicked()
        {
            DismissOpenFabSheets(true);
            if (coordinator == null)
                return;

            coordinator.CycleSpeed();
            float spd = coordinator.CurrentSnapshot.PlaybackSpeed;
            coordinator.ShowToast(UITextCatalog.SafeFormat(coordinator.Text.toasts.speedFormat, FormatSpeedNumber(spd)));
        }

        private void OnReplayClicked()
        {
            DismissOpenFabSheets(true);
            if (coordinator == null)
                return;

            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (!s.HasPlant || s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }

            if (!s.CanRestart)
            {
                coordinator.ShowToast(coordinator.Text.toasts.alreadyDay0);
                return;
            }

            if (replayButton != null && replayButton.Icon != null)
            {
                if (spinAnimCoroutine != null)
                    StopCoroutine(spinAnimCoroutine);
                spinAnimCoroutine = UITransitionHelper.SpinZCCW(this, replayButton.Icon.rectTransform, 0.48f);
            }

            coordinator.ResetExperiment();
            coordinator.ShowToast(coordinator.Text.toasts.restartedDay0);
        }

        private void OnGalleryClicked()
        {
            DismissOpenFabSheets(true);
            if (coordinator == null)
                return;

            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (s.Playback == PlaybackStatus.Playing)
            {
                coordinator.ShowToast(coordinator.Text.toasts.pauseFirst);
                return;
            }
            if (s.SavedResultCount <= 0)
            {
                coordinator.ShowToast(coordinator.Text.toasts.saveOneFirst);
                return;
            }

            coordinator.OpenSheet(HudSheet.Gallery);
        }

        private void OnSaveSnapClicked()
        {
            DismissOpenFabSheets(true);
            if (coordinator == null || snapRoutine != null)
                return;

            PlantARHudSnapshot s = coordinator.CurrentSnapshot;
            if (!s.HasPlant || s.Playback != PlaybackStatus.Completed)
            {
                coordinator.ShowToast(coordinator.Text.toasts.growToDay5);
                return;
            }

            if (s.CurrentComboSaved)
            {
                coordinator.ShowToast(coordinator.Text.toasts.alreadyCollected);
                return;
            }

            // Hold the Gallery count at its pre-save value: saving raises StateChanged synchronously and the
            // badge must only increment after the thumbnail lands (UI_DESIGN_SPEC checklist #7).
            snapHoldCount = s.SavedResultCount;
            snapHoldActive = true;
            if (!coordinator.TrySaveCurrentResult(out _))
            {
                snapHoldActive = false;
                RefreshGalleryBadge(coordinator.CurrentSnapshot);
                return;
            }

            pendingSnapCount = coordinator.CurrentSnapshot.SavedResultCount;
            snapRoutine = StartCoroutine(SnapRoutine());
        }

        private IEnumerator SnapRoutine()
        {
            // 1. Capture the live camera + UI frame before the flash overlay is drawn.
            yield return new WaitForEndOfFrame();
            ReleaseSnapTexture();
            snapTexture = CaptureFrame();

            // 2. Warm Ivory flash (0.16s).
            if (snapFlashOverlay != null)
            {
                Color c = snapFlashOverlay.color;
                c.a = 0.72f;
                snapFlashOverlay.color = c;
                UITransitionHelper.FlashOut(this, snapFlashOverlay, 0.72f, 0.16f);
            }

            // 3. Thumbnail flies (0.50s) from the frame centre into the Gallery button.
            if (flyGhostRect != null && galleryButton != null)
            {
                if (flyThumbnail != null)
                {
                    flyThumbnail.enabled = snapTexture != null;
                    if (snapTexture != null)
                    {
                        flyThumbnail.texture = snapTexture;
                        float aspect = Mathf.Clamp01(snapTexture.width / (float)Mathf.Max(1, snapTexture.height));
                        flyThumbnail.uvRect = new Rect(0f, (1f - aspect) * 0.5f, 1f, aspect);
                    }
                }

                flyGhostRect.gameObject.SetActive(true);
                flyGhostRect.position = root.transform.position;
                flyGhostRect.localScale = Vector3.one;
                if (flyGhostGroup != null)
                    flyGhostGroup.alpha = 1f;

                bool landed = false;
                flyAnimCoroutine = UITransitionHelper.FlyRectToTarget(
                    this, flyGhostRect, flyGhostGroup, galleryButton.transform.position, 0.50f, () => landed = true);
                while (!landed)
                    yield return null;

                flyAnimCoroutine = null;
                flyGhostRect.gameObject.SetActive(false);
            }

            // 4. Landed: release the count hold, then catch-bump (0.34s) + badge pop (0.36s).
            snapHoldActive = false;
            snapRoutine = null;
            if (coordinator != null)
                RefreshGalleryBadge(coordinator.CurrentSnapshot);

            if (galleryButton != null)
            {
                bumpRoutine = UITransitionHelper.CatchBump(this, galleryButton.transform as RectTransform, 0.34f);
                badgePopRoutine = UITransitionHelper.BadgePop(this, galleryButton.BadgeRect, 0.36f);
            }

            ReleaseSnapTexture();
            FinishSaveSnap(pendingSnapCount);
        }

        private static Texture2D CaptureFrame()
        {
            try
            {
                return ScreenCapture.CaptureScreenshotAsTexture();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private void ReleaseSnapTexture()
        {
            if (snapTexture != null)
            {
                if (flyThumbnail != null && flyThumbnail.texture == snapTexture)
                    flyThumbnail.texture = null;
                Destroy(snapTexture);
                snapTexture = null;
            }
        }

        /// <summary>clearSnapAnim: cancels flash + fly-in + bump/pop timers when the screen leaves Active AR.</summary>
        private void CancelSnapAnim(bool finishSave)
        {
            bool wasRunning = snapRoutine != null;
            if (snapRoutine != null)
            {
                StopCoroutine(snapRoutine);
                snapRoutine = null;
            }
            if (flyAnimCoroutine != null)
            {
                StopCoroutine(flyAnimCoroutine);
                flyAnimCoroutine = null;
            }
            if (bumpRoutine != null)
            {
                StopCoroutine(bumpRoutine);
                bumpRoutine = null;
            }
            if (badgePopRoutine != null)
            {
                StopCoroutine(badgePopRoutine);
                badgePopRoutine = null;
            }

            if (galleryButton != null)
            {
                if (galleryButton.transform is RectTransform gr)
                    gr.localScale = Vector3.one;
                if (galleryButton.BadgeRect != null)
                    galleryButton.BadgeRect.localScale = Vector3.one;
            }
            if (flyGhostRect != null)
                flyGhostRect.gameObject.SetActive(false);
            if (snapFlashOverlay != null)
                snapFlashOverlay.gameObject.SetActive(false);

            ReleaseSnapTexture();
            snapHoldActive = false;

            if (wasRunning && coordinator != null)
            {
                RefreshGalleryBadge(coordinator.CurrentSnapshot);
                if (finishSave)
                    FinishSaveSnap(pendingSnapCount);
            }
        }

        private void RefreshGalleryBadge(PlantARHudSnapshot snapshot)
        {
            if (galleryButton == null)
                return;

            int count = snapHoldActive ? snapHoldCount : snapshot.SavedResultCount;
            bool complete = count >= PlayerProgressStore.TotalConditionSlots;
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            Color? color = theme != null ? (complete ? (Color)theme.chestnut : (Color)theme.moss) : null;
            galleryButton.SetBadge(count.ToString(), true, complete, color);
        }

        private void FinishSaveSnap(int count)
        {
            if (coordinator == null)
                return;

            coordinator.ShowToast(UITextCatalog.SafeFormat(coordinator.Text.toasts.conditionSavedFormat, count));
            if (count >= PlayerProgressStore.TotalConditionSlots)
                coordinator.TriggerGalleryCompleteCelebration();
        }

        private void OnHotspotsClicked()
        {
            DismissOpenFabSheets(true);
            coordinator?.ToggleHotspotsVisible();
        }

        private void OnZoomSliderChanged(float value)
        {
            if (suppressZoomSlider)
                return;

            coordinator?.SetZoomScale(value);
            UpdateZoomReadout(value);
        }

        private void OnCoordinatorZoomChanged(float value)
        {
            UpdateZoomReadout(value);
            if (zoomSlider == null)
                return;

            suppressZoomSlider = true;
            zoomSlider.SetValueWithoutNotify(Mathf.Clamp(value, 1f, 3f));
            suppressZoomSlider = false;
        }

        private void OnTimelineSliderChanged(float value)
        {
            if (isScrubbing)
                coordinator?.ScrubTo(value);
        }

        private void AttachScrubPointerTriggers(GameObject sliderObj)
        {
            var trigger = sliderObj.TryGetComponent(out EventTrigger existing) && existing != null
                ? existing
                : sliderObj.AddComponent<EventTrigger>();
            trigger.triggers.RemoveAll(e => e.eventID == EventTriggerType.PointerDown || e.eventID == EventTriggerType.PointerUp);

            var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downEntry.callback.AddListener(_ =>
            {
                DismissOpenFabSheets(true);
                isScrubbing = true;
                coordinator?.BeginScrub();
                if (timelineSlider != null)
                    coordinator?.ScrubTo(timelineSlider.value);
            });
            trigger.triggers.Add(downEntry);

            var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upEntry.callback.AddListener(_ => isScrubbing = false);
            trigger.triggers.Add(upEntry);
        }

        private void SetZoomDrawerOpen(bool open)
        {
            zoomOpen = open;
            zoomFab?.SetSelected(open);
            if (zoomDrawerRoot == null)
                return;

            if (zoomAnimCoroutine != null)
                StopCoroutine(zoomAnimCoroutine);

            if (open)
            {
                if (coordinator != null)
                    OnCoordinatorZoomChanged(coordinator.ZoomScale);
                zoomDrawerRoot.SetActive(true);
                LayoutRebuilder.ForceRebuildLayoutImmediate(zoomDrawerRect);
                zoomDragging = false;
                AlignZoomDrawerToFab(true);
                zoomAnimCoroutine = UITransitionHelper.PopIn(this, zoomDrawerRect, zoomDrawerGroup, 0.88f, 0.18f);
            }
            else if (zoomDrawerRoot.activeSelf)
            {
                zoomAnimCoroutine = UITransitionHelper.PopOut(this, zoomDrawerRect, zoomDrawerGroup, 0.88f, 0.15f, deactivate: true);
            }
        }

        private void AttachZoomPointerTriggers(GameObject sliderObj)
        {
            var trigger = sliderObj.TryGetComponent(out EventTrigger existing) && existing != null
                ? existing
                : sliderObj.AddComponent<EventTrigger>();
            trigger.triggers.RemoveAll(e => e.eventID == EventTriggerType.PointerDown || e.eventID == EventTriggerType.PointerUp);

            var downEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            downEntry.callback.AddListener(data =>
            {
                var ped = data as PointerEventData;
                zoomDragging = true;
                zoomPointerDownTime = Time.unscaledTime;
                zoomPointerDownPos = ped != null ? ped.position : Vector2.zero;
                zoomPointerOnHandle = ped != null && zoomSlider != null && zoomSlider.handleRect != null &&
                                      RectTransformUtility.RectangleContainsScreenPoint(zoomSlider.handleRect, ped.position, ped.pressEventCamera);
            });
            trigger.triggers.Add(downEntry);

            var upEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            upEntry.callback.AddListener(data =>
            {
                var ped = data as PointerEventData;
                zoomDragging = false;

                // Tapping the stationary thumb (no drag) closes the drawer; dragging adjusts zoom 1.0x-3.0x.
                bool isTap = ped != null && zoomPointerOnHandle &&
                             Time.unscaledTime - zoomPointerDownTime < 0.35f &&
                             Vector2.Distance(ped.position, zoomPointerDownPos) < 20f;
                zoomPointerOnHandle = false;
                if (isTap && zoomOpen)
                    SetZoomDrawerOpen(false);
            });
            trigger.triggers.Add(upEntry);
        }

        /// <summary>
        /// Stationary-thumb zoom drawer: the track offset is derived from the current zoom scale (the handle's
        /// position along the track) so the [zoom+] thumb always lands exactly over the Zoom FAB while the FAB
        /// itself never moves. Frozen while a finger is dragging so the slider math stays stable; it glides back
        /// into alignment on release.
        /// </summary>
        private void AlignZoomDrawerToFab(bool immediate)
        {
            if (zoomDrawerRect == null || zoomSlider == null || zoomSlider.handleRect == null || zoomFab == null)
                return;
            if (zoomDragging && !immediate)
                return;

            Vector3 delta = zoomFab.transform.position - zoomSlider.handleRect.position;
            delta.z = 0f;
            if (immediate)
            {
                zoomDrawerRect.position += delta;
                return;
            }

            if (delta.sqrMagnitude < 0.0001f)
                return;
            float k = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
            zoomDrawerRect.position += delta * k;
        }

        /// <summary>Parts / Conditions FABs shift outward just clear of the expanded zoom track, then settle back.</summary>
        private void UpdateFabShiftAroundZoom()
        {
            bool want = zoomOpen && zoomDrawerRoot != null && zoomDrawerRoot.activeSelf;
            if (!want && !fabShiftActive)
                return;
            if (partsFab == null || conditionsFab == null || zoomFab == null)
                return;

            var partsRt = partsFab.transform as RectTransform;
            var condRt = conditionsFab.transform as RectTransform;
            var fabCol = zoomFab.transform.parent as RectTransform;
            if (partsRt == null || condRt == null || fabCol == null)
                return;

            if (!fabRestCaptured)
            {
                if (!want)
                    return;
                partsRestLocalY = partsRt.localPosition.y;
                condRestLocalY = condRt.localPosition.y;
                fabRestCaptured = true;
            }

            float targetParts = partsRestLocalY;
            float targetCond = condRestLocalY;
            if (want && zoomDrawerRect != null)
            {
                zoomDrawerRect.GetWorldCorners(zoomCorners);
                float top = fabCol.InverseTransformPoint(zoomCorners[1]).y;
                float bottom = fabCol.InverseTransformPoint(zoomCorners[0]).y;
                const float gap = 24f;
                float half = partsRt.rect.height * 0.5f;
                targetParts = Mathf.Max(partsRestLocalY, top + gap + half);
                targetCond = Mathf.Min(condRestLocalY, bottom - gap - half);
            }

            float k = 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime);
            Vector3 pp = partsRt.localPosition;
            Vector3 cp = condRt.localPosition;
            pp.y = Mathf.Lerp(pp.y, targetParts, k);
            cp.y = Mathf.Lerp(cp.y, targetCond, k);

            if (!want && Mathf.Abs(pp.y - partsRestLocalY) < 0.5f && Mathf.Abs(cp.y - condRestLocalY) < 0.5f)
            {
                pp.y = partsRestLocalY;
                cp.y = condRestLocalY;
                fabShiftActive = false;
                fabRestCaptured = false;
            }
            else
            {
                fabShiftActive = true;
            }

            partsRt.localPosition = pp;
            condRt.localPosition = cp;
        }

        private void UpdateZoomReadout(float scale)
        {
            if (coordinator == null)
                return;

            if (zoomReadoutLabel != null)
                zoomReadoutLabel.text = UITextCatalog.SafeFormat(coordinator.Text.arHud.zoomReadoutFormat, scale);
            if (zoomMaxLabel != null)
                zoomMaxLabel.text = coordinator.Text.arHud.zoomMaxLabel;
            if (zoomMinLabel != null)
                zoomMinLabel.text = coordinator.Text.arHud.zoomMinLabel;
        }

        private void ApplyNarrationImmediate()
        {
            if (narrationBodyLayout != null)
                narrationBodyLayout.preferredHeight = narrationExpanded ? narrationExpandedHeight : narrationCollapsedHeight;
            if (narrationBodyGroup != null)
            {
                narrationBodyGroup.alpha = narrationExpanded ? 1f : 0f;
                narrationBodyGroup.gameObject.SetActive(narrationExpanded);
            }
            if (narrationChevronRect != null)
                narrationChevronRect.localRotation = Quaternion.Euler(0f, 0f, narrationExpanded ? 180f : 0f);
        }

        /// <summary>
        /// Measures the real preferred height of the Narration body (title + description at their current width and
        /// font size) so the accordion never clips long text or larger baseFontSize presets.
        /// </summary>
        private float MeasureNarrationExpandedHeight()
        {
            var body = narrationBodyLayout != null ? narrationBodyLayout.transform as RectTransform : null;
            float measured = UITransitionHelper.MeasureStackedHeight(body, UITransitionHelper.ParentInnerWidth(body));
            if (measured > 1f)
                narrationExpandedHeight = measured;
            return narrationExpandedHeight;
        }

        private void RefreshNarrationHeightForText()
        {
            if (!narrationExpanded || narrationBodyLayout == null)
                return;

            float from = narrationBodyLayout.preferredHeight;
            float to = MeasureNarrationExpandedHeight();
            if (Mathf.Abs(to - from) < 1f)
                return;

            if (narrationAnimCoroutine != null)
                StopCoroutine(narrationAnimCoroutine);
            narrationAnimCoroutine = UITransitionHelper.AnimatePreferredHeight(
                this, narrationBodyLayout, null, from, to, true, 0.24f);
        }

        private void AnimateNarrationState()
        {
            if (narrationAnimCoroutine != null)
                StopCoroutine(narrationAnimCoroutine);

            float fromH = narrationBodyLayout != null ? narrationBodyLayout.preferredHeight : 0f;
            float toH = narrationExpanded ? MeasureNarrationExpandedHeight() : narrationCollapsedHeight;
            narrationAnimCoroutine = UITransitionHelper.AnimatePreferredHeight(
                this, narrationBodyLayout, narrationBodyGroup, fromH, toH, narrationExpanded, 0.24f);

            if (narrationChevronRect != null)
            {
                if (chevronAnimCoroutine != null)
                    StopCoroutine(chevronAnimCoroutine);
                chevronAnimCoroutine = StartCoroutine(RotateChevronRoutine(narrationExpanded ? 180f : 0f));
            }
        }

        private IEnumerator RotateChevronRoutine(float targetDeg)
        {
            float startDeg = narrationChevronRect.localEulerAngles.z;
            float duration = 0.22f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float angle = Mathf.LerpAngle(startDeg, targetDeg, 1f - Mathf.Pow(1f - t, 3f));
                narrationChevronRect.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }
            narrationChevronRect.localRotation = Quaternion.Euler(0f, 0f, targetDeg);
            chevronAnimCoroutine = null;
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool visible = snapshot.ActiveTab == AppTab.ARLab &&
                           snapshot.HasPlant &&
                           snapshot.SystemState == SystemSubState.None &&
                           snapshot.ActiveSheet != HudSheet.Gallery &&
                           snapshot.ActiveSheet != HudSheet.Compare &&
                           snapshot.ActiveSheet != HudSheet.Help;

            bool tabChanged = snapshot.ActiveTab != lastTab;
            bool wasOverlaySheet = lastSheet == HudSheet.Gallery || lastSheet == HudSheet.Help || lastSheet == HudSheet.Compare;
            bool isOverlaySheet = snapshot.ActiveSheet == HudSheet.Gallery || snapshot.ActiveSheet == HudSheet.Help || snapshot.ActiveSheet == HudSheet.Compare;
            ScreenTransition routeKind = tabChanged
                ? ScreenTransition.Crossfade
                : !visible && isOverlaySheet
                    ? ScreenTransition.FadeScaleOut
                    : visible && wasOverlaySheet
                        ? ScreenTransition.SlideInLeft
                        : ScreenTransition.Instant;
            lastTab = snapshot.ActiveTab;
            lastSheet = snapshot.ActiveSheet;
            UIScreenRouter.SetVisible(this, root, visible, routeKind);

            if (!visible)
                CancelSnapAnim(finishSave: true);

            if (!visible || coordinator == null)
                return;

            UITheme theme = coordinator.Theme;
            UITextCatalog text = coordinator.Text;

            if (statusLabel != null)
                statusLabel.text = snapshot.IsTracking ? text.scan.markerDetected : text.scan.markerLost;
            if (statusDot != null && theme != null)
                statusDot.color = snapshot.IsTracking ? (Color)theme.moss : (Color)theme.honeyGold;

            // Right FAB column states
            if (partsFab != null)
            {
                bool partsComplete = snapshot.ExploredPartCount >= PlayerProgressStore.TotalPlantParts;
                partsFab.SetBadge($"{snapshot.ExploredPartCount}/{PlayerProgressStore.TotalPlantParts}", true, partsComplete,
                    theme != null ? (partsComplete ? (Color)theme.chestnut : (Color)theme.moss) : null);
                partsFab.SetSelected(snapshot.ActiveSheet == HudSheet.Parts);
                partsFab.SetInteractable(snapshot.CanOpenParts || snapshot.ActiveSheet == HudSheet.Parts);
            }
            // fabGlow attention ring while nothing has been explored yet (0/5) and Parts can be opened.
            partsAttentionRing?.SetActive(snapshot.ExploredPartCount == 0 && snapshot.CanOpenParts && snapshot.ActiveSheet != HudSheet.Parts);
            if (conditionsFab != null)
            {
                conditionsFab.SetSelected(snapshot.ActiveSheet == HudSheet.Conditions);
                conditionsFab.SetInteractable(snapshot.CanOpenConditions || snapshot.ActiveSheet == HudSheet.Conditions);
            }
            zoomFab?.SetSelected(zoomOpen);
            UpdateZoomReadout(snapshot.ZoomScale);

            // Narration card
            if (narrationDayPillLabel != null)
                narrationDayPillLabel.text = UITextCatalog.SafeFormat(text.arHud.daySummaryFormat, snapshot.SimulatedDay);
            if (narrationTitleLabel != null)
                narrationTitleLabel.text = UITextCatalog.SafeFormat(text.arHud.dayStageFormat, snapshot.SimulatedDay, snapshot.StageTitle);
            if (narrationDescLabel != null)
                narrationDescLabel.text = snapshot.StageDescription;
            if (narrationTitleLabel != null && narrationDescLabel != null &&
                (lastNarrationDesc != narrationDescLabel.text || lastNarrationTitle != narrationTitleLabel.text))
            {
                lastNarrationDesc = narrationDescLabel.text;
                lastNarrationTitle = narrationTitleLabel.text;
                RefreshNarrationHeightForText();
            }
            ApplyConditionGlyphs(theme, snapshot.Water, snapshot.Light);

            // Playback bar
            if (playPauseButton != null && theme != null)
            {
                Sprite icon = snapshot.Playback == PlaybackStatus.Playing
                    ? theme.iconPause
                    : snapshot.Playback == PlaybackStatus.Completed
                        ? theme.iconReplay
                        : theme.iconPlay;
                playPauseButton.SetIcon(icon);
                playPauseButton.SetInteractable(snapshot.IsTracking);
            }

            if (timelineSlider != null && !isScrubbing)
                timelineSlider.SetValueWithoutNotify(snapshot.ObservationProgress);

            if (dayUnitLabel != null)
                dayUnitLabel.text = text.arHud.dayLabel;

            if (speedButton != null)
                speedButton.SetLabel(UITextCatalog.SafeFormat(text.arHud.speedFormat, FormatSpeedNumber(snapshot.PlaybackSpeed)));

            // Save-ready prompt & Save bar
            bool showSaveBanner = snapshot.CanSaveCurrentResult && !snapshot.CurrentComboSaved;
            if (saveReadyBanner != null && saveReadyBanner.activeSelf != showSaveBanner)
                saveReadyBanner.SetActive(showSaveBanner);
            if (saveReadyPrefixLabel != null)
                saveReadyPrefixLabel.text = text.arHud.saveReadyPrefix;
            if (saveReadySuffixLabel != null)
                saveReadySuffixLabel.text = text.arHud.saveReadySuffix;

            if (replayButton != null)
                replayButton.SetInteractable(snapshot.CanRestart);

            if (galleryButton != null)
            {
                RefreshGalleryBadge(snapshot);
                galleryButton.SetInteractable(snapshot.CanOpenGallery);
            }

            if (saveSnapButton != null)
            {
                saveSnapButton.SetInteractable(snapshot.CanSaveCurrentResult);
                // ✓ complete badge once this Water + Light combination has already been collected.
                saveSnapButton.SetBadge(string.Empty, snapshot.CurrentComboSaved, true,
                    theme != null ? (Color)theme.moss : null);
            }
            saveAttentionRing?.SetActive(snapshot.CanSaveCurrentResult && !snapshot.CurrentComboSaved && snapRoutine == null);

            if (hotspotsToggleButton != null && theme != null)
                hotspotsToggleButton.SetIcon(snapshot.HotspotsVisible ? theme.iconHotspot : theme.iconHotspotOff);
        }

        private void ApplyConditionGlyphs(UITheme theme, WaterCondition water, LightCondition light)
        {
            if (theme == null)
                return;

            if (narrationWaterIcon != null)
            {
                narrationWaterIcon.sprite = water switch
                {
                    WaterCondition.NoWater => theme.iconWaterOff,
                    WaterCondition.ExcessWater => theme.iconWaterExcess,
                    _ => theme.iconWaterDrop
                };
                narrationWaterIcon.color = water switch
                {
                    WaterCondition.NoWater => theme.taupe,
                    WaterCondition.ExcessWater => theme.slateBlueDark,
                    _ => theme.slateBlue
                };
            }

            if (narrationLightIcon != null)
            {
                narrationLightIcon.sprite = light == LightCondition.NoLight ? theme.iconMoon : theme.iconSun;
                narrationLightIcon.color = light == LightCondition.NoLight ? theme.umber : theme.honeyGold;
            }
        }

        private static string FormatSpeedNumber(float speed)
        {
            return Mathf.Approximately(speed, 0.5f) ? "0.5" : Mathf.Approximately(speed, 2f) ? "2" : "1";
        }
    }
}
