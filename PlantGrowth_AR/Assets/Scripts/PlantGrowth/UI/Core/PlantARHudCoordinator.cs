using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Stream Fascinator by MARETU


namespace PlantGrowth.UI
{
    public sealed class ConfirmDialogRequest
    {
        public string Title { get; set; }
        public string Body { get; set; }
        public string ConfirmLabel { get; set; }
        public string CancelLabel { get; set; }
        public bool IsDestructive { get; set; }
        public Action OnConfirm { get; set; }
    }

    public sealed class CelebrationRequest
    {
        public string Title { get; set; }
        public string Subtitle { get; set; }
        public string ButtonLabel { get; set; }
        public Sprite BadgeIcon { get; set; }
    }

    /// <summary>Single source of truth coordinating simulation state, experiment results, and modal sheets for the AR HUD.</summary>
    [DisallowMultipleComponent]
    public sealed class PlantARHudCoordinator : MonoBehaviour
    {
        [SerializeField] private UITheme theme;
        [SerializeField] private UITextCatalog textCatalog;
        [SerializeField] private UIScaleConfig scaleConfig;
        [SerializeField] private BeanImageTracker tracker;
        [SerializeField] private ExperimentResultManager resultsManager;
        [SerializeField] private UIAudioPlayer audioPlayer;
        [SerializeField] private PlayerProgressStore progressStore;
        [SerializeField] private Image fullScreenBackdrop;

        private PlantGrowthController activePlant;
        private bool isTracking;
        private float preferredSpeed = 1f;
        private HudSheet activeSheet = HudSheet.None;
        private AppTab activeTab = AppTab.ARLab;
        private float zoomScale = 1.5f;
        private bool viewRotated;
        private bool hotspotsVisible = true;
        private SystemSubState systemState = SystemSubState.None;
        private bool pendingPartsCelebration;
        private Guid compareIdA;
        private Guid compareIdB;
        private bool galleryDeleteMode;
        private UITextCatalog runtimeFallbackText;
        private UIScaleConfig runtimeFallbackScale;
        private PlantARHudSnapshot currentSnapshot;
        private readonly HashSet<string> sessionCompletedConditions = new();
        private bool hasBroadcast;

        public UITheme Theme => theme;
        public UITextCatalog Text => textCatalog != null ? textCatalog : (runtimeFallbackText ??= UITextCatalog.CreateRuntimeFallback());
        public UIScaleConfig ScaleConfig => scaleConfig != null ? scaleConfig : (runtimeFallbackScale ??= UIScaleConfig.CreateRuntimeFallback());
        public UIAudioPlayer Audio => audioPlayer;
        public PlayerProgressStore Progress => progressStore;
        public BeanImageTracker Tracker => tracker;
        public ExperimentResultManager ResultsManager => resultsManager;
        public PlantARHudSnapshot CurrentSnapshot => currentSnapshot;
        public AppTab ActiveTab => activeTab;
        public float ZoomScale => zoomScale;
        public bool HotspotsVisible => hotspotsVisible;
        public SystemSubState SystemState => systemState;
        public Guid CompareIdA => compareIdA;
        public Guid CompareIdB => compareIdB;
        public bool HasConfirmDialogListener => ConfirmRequested != null;
        public bool HasCelebrationListener => CelebrationRequested != null;
        public bool GalleryDeleteMode => galleryDeleteMode;
        public event Action<PlantARHudSnapshot> StateChanged;
        public event Action<string> ToastRequested;
        public event Action<ConfirmDialogRequest> ConfirmRequested;
        public event Action<CelebrationRequest> CelebrationRequested;
        public event Action<bool> HotspotsVisibilityChanged;
        public event Action<float> ZoomScaleChanged;
        public event Action ViewResetRequested;
        public event Action<bool> GalleryDeleteModeChanged;
        private bool CanControl => activePlant != null && isTracking;

        private void Awake()
        {
            if (tracker == null)
                tracker = FindAnyObjectByType<BeanImageTracker>(FindObjectsInactive.Include);
            if (resultsManager == null)
                resultsManager = GetComponent<ExperimentResultManager>() ?? FindAnyObjectByType<ExperimentResultManager>(FindObjectsInactive.Include);
            if (audioPlayer == null)
                audioPlayer = GetComponentInChildren<UIAudioPlayer>(true) ?? FindAnyObjectByType<UIAudioPlayer>(FindObjectsInactive.Include);
            if (progressStore == null)
                progressStore = GetComponent<PlayerProgressStore>() ?? FindAnyObjectByType<PlayerProgressStore>(FindObjectsInactive.Include);
            ApplyCurrentScaleToTheme();
        }

        private void Start()
        {
            if (progressStore != null && resultsManager != null && resultsManager.Results.Count == 0)
            {
                List<ExperimentResult> restored = progressStore.BuildRestoredResults();
                if (restored.Count > 0)
                    resultsManager.RestoreResults(restored);
            }
            BroadcastIfChanged(force: true);
        }

        private void OnEnable()
        {
            if (tracker != null)
            {
                tracker.GrowthSelectionChanged += OnGrowthSelectionChanged;
                OnGrowthSelectionChanged(tracker.SelectedGrowth, tracker.SelectedGrowthIsTracking);
            }
            if (resultsManager != null)
                resultsManager.ResultsChanged += OnResultsChanged;
            if (progressStore != null)
                progressStore.Changed += OnProgressChanged;
            if (scaleConfig != null)
                scaleConfig.Changed += ApplyCurrentScaleToTheme;
            ApplyCurrentScaleToTheme();
            ApplySleepTimeout(activeTab == AppTab.ARLab);

            BroadcastIfChanged(force: true);
        }

        private void OnDisable()
        {
            ApplySleepTimeout(false);
            if (scaleConfig != null)
                scaleConfig.Changed -= ApplyCurrentScaleToTheme;
            if (tracker != null)
                tracker.GrowthSelectionChanged -= OnGrowthSelectionChanged;
            if (resultsManager != null)
                resultsManager.ResultsChanged -= OnResultsChanged;
            if (progressStore != null)
                progressStore.Changed -= OnProgressChanged;
            if (activePlant != null)
                activePlant.ObservationCompletedManually -= OnPlantObservationCompletedManually;
            activePlant = null;
            isTracking = false;
        }

        /// <summary>Observation runs need no touches, so only the AR Lab tab keeps the screen awake.</summary>
        private static void ApplySleepTimeout(bool keepAwake)
        {
            if (Application.isPlaying)
                Screen.sleepTimeout = keepAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
        }

        private void Update() => BroadcastIfChanged();

        public void Wire(UITheme uiTheme, BeanImageTracker imageTracker, ExperimentResultManager manager)
        {
            theme = uiTheme;
            tracker = imageTracker;
            resultsManager = manager;
        }

        public void Wire(
            UITheme uiTheme,
            UITextCatalog catalog,
            BeanImageTracker imageTracker,
            ExperimentResultManager manager,
            UIAudioPlayer audio,
            PlayerProgressStore progress)
        {
            theme = uiTheme;
            textCatalog = catalog;
            tracker = imageTracker;
            resultsManager = manager;
            audioPlayer = audio;
            progressStore = progress;
        }

        public void SetScaleConfig(UIScaleConfig config)
        {
            if (scaleConfig != null)
                scaleConfig.Changed -= ApplyCurrentScaleToTheme;
            scaleConfig = config;
            if (isActiveAndEnabled && scaleConfig != null)
                scaleConfig.Changed += ApplyCurrentScaleToTheme;
            ApplyCurrentScaleToTheme();
        }

        public void SetFullScreenBackdrop(Image backdrop) => fullScreenBackdrop = backdrop;

        private void ApplyCurrentScaleToTheme()
        {
            if (theme != null)
                theme.ApplyScaleConfig(ScaleConfig);
        }

        public void TogglePlayPauseOrReplay()
        {
            if (!CanControl)
                return;

            if (activePlant.HasCompletedObservation)
                activePlant.Replay();
            else if (activePlant.IsPlaying)
                activePlant.Pause();
            else
                activePlant.Play();

            BroadcastIfChanged();
        }

        public void ResetExperiment()
        {
            if (!CanControl)
                return;

            activePlant.ResetGrowth();
            ViewResetRequested?.Invoke();
            BroadcastIfChanged();
        }

        public void ReplayExperiment()
        {
            if (!CanControl)
                return;

            activePlant.Replay();
            BroadcastIfChanged();
        }

        public void SetSpeed(float speed)
        {
            if (!Mathf.Approximately(speed, 0.5f) && !Mathf.Approximately(speed, 1f) && !Mathf.Approximately(speed, 2f))
                return;

            preferredSpeed = speed;
            if (activePlant != null)
                activePlant.SetPlaybackSpeed(speed);

            BroadcastIfChanged();
        }

        public void CycleSpeed()
        {
            float next = preferredSpeed < 0.75f ? 1f : preferredSpeed < 1.5f ? 2f : 0.5f;
            SetSpeed(next);
        }

        public bool CanSeekCurrentCondition()
        {
            if (!CanControl)
                return false;
            return HasCompletedConditionManually(activePlant.Condition, activePlant.Light);
        }

        public void BeginScrub()
        {
            if (!CanSeekCurrentCondition())
                return;

            activePlant.Pause();
            BroadcastIfChanged();
        }

        public void ScrubTo(float normalized)
        {
            if (!CanSeekCurrentCondition())
                return;

            activePlant.Pause();
            activePlant.SetObservationProgress(Mathf.Clamp01(normalized));
            BroadcastIfChanged();
        }
        public void SetWaterCondition(WaterCondition condition)
        {
            if (!CanControl)
                return;

            activePlant.SetWaterCondition(condition);
            BroadcastIfChanged();
        }

        public void SetLightCondition(LightCondition condition)
        {
            if (!CanControl)
                return;

            activePlant.SetLightCondition(condition);
            BroadcastIfChanged();
        }

        public bool TrySaveCurrentResult(out ExperimentResult saved)
        {
            saved = null;
            if (!CanControl || resultsManager == null)
                return false;

            bool ok = resultsManager.TrySave(activePlant, out saved);
            if (ok)
            {
                audioPlayer?.PlayCameraSnap();
                if (progressStore != null)
                    progressStore.SyncSavedResults(resultsManager.Results);
            }

            BroadcastIfChanged();
            return ok;
        }

        public bool DeleteSavedResult(Guid id)
        {
            if (resultsManager == null || !resultsManager.RemoveById(id))
                return false;

            progressStore?.SyncSavedResults(resultsManager.Results);
            ShowToast(Text.toasts.conditionDeleted);
            BroadcastIfChanged();
            return true;
        }

        public int DeleteSavedResults(IReadOnlyCollection<Guid> ids)
        {
            if (resultsManager == null || ids == null || ids.Count == 0)
                return 0;

            int removed = resultsManager.RemoveByIds(ids);
            if (removed <= 0)
                return 0;

            progressStore?.SyncSavedResults(resultsManager.Results);
            string suffix = removed == 1 ? string.Empty : "s";
            ShowToast(UITextCatalog.SafeFormat(Text.toasts.multiDeletedFormat, removed, suffix));
            BroadcastIfChanged();
            return removed;
        }

        public void SetActiveTab(AppTab tab)
        {
            if (activeTab == tab && activeSheet == HudSheet.None)
                return;

            if (tab != AppTab.ARLab && activePlant != null)
                activePlant.Pause();

            activeTab = tab;
            ApplySleepTimeout(tab == AppTab.ARLab);
            if (tab != AppTab.ARLab)
                activeSheet = HudSheet.None;

            BroadcastIfChanged();
        }

        public bool TryOpenQuizTab()
        {
            int savedCount = resultsManager != null ? resultsManager.Results.Count : 0;
            if (savedCount <= 0)
            {
                ShowToast(Text.toasts.saveOneToUnlockQuiz);
                return false;
            }

            SetActiveTab(AppTab.Quiz);
            return true;
        }

        public void SetZoomScale(float scale)
        {
            float clamped = Mathf.Clamp(scale, 1f, 3f);
            if (Mathf.Approximately(zoomScale, clamped))
                return;

            zoomScale = clamped;
            ZoomScaleChanged?.Invoke(zoomScale);
            BroadcastIfChanged();
        }

        /// <summary>Reported by the viewport so Restart stays available at Day 0 while the plant is turned.</summary>
        public void SetViewRotated(bool rotated)
        {
            if (viewRotated == rotated)
                return;

            viewRotated = rotated;
            BroadcastIfChanged();
        }

        public void SetHotspotsVisible(bool visible)
        {
            if (hotspotsVisible == visible)
                return;

            hotspotsVisible = visible;
            HotspotsVisibilityChanged?.Invoke(hotspotsVisible);
            ShowToast(hotspotsVisible ? Text.toasts.hotspotsVisible : Text.toasts.hotspotsHidden);
            BroadcastIfChanged();
        }

        public void ToggleHotspotsVisible() => SetHotspotsVisible(!hotspotsVisible);
        public void SetGalleryDeleteMode(bool active)
        {
            if (galleryDeleteMode == active)
                return;

            galleryDeleteMode = active;
            GalleryDeleteModeChanged?.Invoke(galleryDeleteMode);
        }

        public void SetSystemState(SystemSubState nextState)
        {
            if (systemState == nextState)
                return;

            systemState = nextState;
            BroadcastIfChanged();
        }

        public void ExplorePart(string partId)
        {
            if (progressStore == null || string.IsNullOrEmpty(partId))
                return;

            if (!progressStore.MarkPartExplored(partId, out bool isNew, out bool allFiveNow) || !isNew)
                return;

            ShowToast(UITextCatalog.SafeFormat(Text.toasts.partDiscoveredFormat, progressStore.ExploredPartCount));
            if (allFiveNow)
                pendingPartsCelebration = true;

            BroadcastIfChanged();
        }

        public void FlushPendingPartsCelebration()
        {
            if (!pendingPartsCelebration)
                return;

            pendingPartsCelebration = false;
            TriggerCelebration(
                Text.celebrations.allPartsTitle,
                Text.celebrations.allPartsSubtitle,
                Text.celebrations.awesomeBtn,
                theme != null ? theme.iconTrophyHero : null);
        }

        public void TriggerGalleryCompleteCelebration()
        {
            TriggerCelebration(
                Text.celebrations.galleryCompleteTitle,
                Text.celebrations.galleryCompleteSubtitle,
                Text.celebrations.awesomeBtn,
                theme != null ? theme.iconTrophyHero : null);
        }

        public void TriggerQuizMasteryCelebration(int correct, int total, string timeFormatted)
        {
            TriggerCelebration(
                Text.celebrations.quizMasteryTitle,
                UITextCatalog.SafeFormat(Text.celebrations.quizMasterySubtitleFormat, correct, total, timeFormatted),
                Text.celebrations.awesomeBtn,
                theme != null ? theme.iconTrophyHero : null);
        }

        public void TriggerPreviewCelebration()
        {
            TriggerCelebration(
                Text.celebrations.previewTitle,
                Text.celebrations.previewSubtitle,
                Text.celebrations.awesomeBtn,
                theme != null ? theme.iconTrophyHero : null);
        }

        public void TriggerCelebration(string title, string subtitle, string buttonLabel, Sprite badgeIcon = null)
        {
            audioPlayer?.PlayCelebrationFanfare();
            CelebrationRequested?.Invoke(new CelebrationRequest
            {
                Title = title,
                Subtitle = subtitle,
                ButtonLabel = buttonLabel,
                BadgeIcon = badgeIcon
            });
        }

        public void ShowToast(string message)
        {
            if (!string.IsNullOrEmpty(message))
                ToastRequested?.Invoke(message);
        }

        public void RequestConfirmation(ConfirmDialogRequest request)
        {
            if (request != null)
                ConfirmRequested?.Invoke(request);
        }

        public void ResetProgressPillar(ProgressPillar pillar)
        {
            if (pillar == ProgressPillar.Conditions || pillar == ProgressPillar.All)
                sessionCompletedConditions.Clear();
            progressStore?.ResetPillar(pillar, resultsManager);
            ShowToast(Text.toasts.progressReset);
            BroadcastIfChanged();
        }

        public void OpenSheet(HudSheet sheet)
        {
            if ((sheet == HudSheet.Compare || sheet == HudSheet.Quiz || sheet == HudSheet.Gallery || sheet == HudSheet.Parts || sheet == HudSheet.Conditions || sheet == HudSheet.Help) &&
                activePlant != null)
            {
                activePlant.Pause();
            }

            activeSheet = sheet;
            BroadcastIfChanged();
        }

        public void CloseSheet()
        {
            if (activeSheet == HudSheet.None)
                return;

            activeSheet = HudSheet.None;
            BroadcastIfChanged();
        }

        public void ToggleSheet(HudSheet sheet)
        {
            if (activeSheet == sheet)
                CloseSheet();
            else
                OpenSheet(sheet);
        }

        public void OpenComparison(Guid firstId, Guid secondId)
        {
            if (firstId == Guid.Empty || secondId == Guid.Empty || firstId == secondId)
                return;

            compareIdA = firstId;
            compareIdB = secondId;
            OpenSheet(HudSheet.Compare);
        }

        public bool TryGetComparisonPair(out ExperimentResult first, out ExperimentResult second)
        {
            first = null;
            second = null;
            if (resultsManager == null)
                return false;

            IReadOnlyList<ExperimentResult> list = resultsManager.Results;
            for (int i = 0; i < list.Count; i++)
            {
                ExperimentResult r = list[i];
                if (r == null)
                    continue;
                if (r.Id == compareIdA)
                    first = r;
                else if (r.Id == compareIdB)
                    second = r;
            }

            if ((first == null || second == null) && list.Count >= 2)
            {
                first ??= list[0];
                second = first.Id == list[0].Id ? list[1] : list[0];
                compareIdA = first.Id;
                compareIdB = second.Id;
            }

            return first != null && second != null;
        }

        private void OnGrowthSelectionChanged(PlantGrowthController controller, bool tracking)
        {
            if (activePlant != null && activePlant != controller)
                activePlant.ObservationCompletedManually -= OnPlantObservationCompletedManually;

            if (controller != null && controller != activePlant)
            {
                controller.SetPlaybackSpeed(preferredSpeed);
                controller.ObservationCompletedManually += OnPlantObservationCompletedManually;
            }

            activePlant = controller;
            isTracking = tracking && activePlant != null;
            if (activePlant == null && activeSheet == HudSheet.Conditions)
                activeSheet = HudSheet.None;

            BroadcastIfChanged();
        }

        private void OnPlantObservationCompletedManually(WaterCondition water, LightCondition light)
        {
            sessionCompletedConditions.Add(PlayerProgressStore.GetConditionKey(water, light));
            progressStore?.MarkConditionPlayedThrough(water, light);
            BroadcastIfChanged();
        }

        private bool HasCompletedConditionManually(WaterCondition water, LightCondition light)
        {
            if (progressStore != null)
                return progressStore.HasPlayedConditionManually(water, light);
            return sessionCompletedConditions.Contains(PlayerProgressStore.GetConditionKey(water, light));
        }

        private void OnResultsChanged() => BroadcastIfChanged();

        private void OnProgressChanged() => BroadcastIfChanged();

        private void BroadcastIfChanged(bool force = false)
        {
            PlantARHudSnapshot next = BuildSnapshot();
            if (!force && hasBroadcast && next.Equals(currentSnapshot))
                return;

            currentSnapshot = next;
            hasBroadcast = true;
            UpdateFullScreenBackdrop(next);
            StateChanged?.Invoke(next);
        }

        private Image EnsureFullScreenBackdrop()
        {
            if (fullScreenBackdrop != null)
                return fullScreenBackdrop;

            Transform existing = transform.Find("FullScreenBackdrop");
            if (existing != null && existing.TryGetComponent(out Image existingImg))
            {
                fullScreenBackdrop = existingImg;
                return fullScreenBackdrop;
            }

            if (!Application.isPlaying)
                return null;

            var go = new GameObject("FullScreenBackdrop", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            go.transform.SetAsFirstSibling();

            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            fullScreenBackdrop = go.GetComponent<Image>();
            fullScreenBackdrop.raycastTarget = false;
            go.SetActive(false);
            return fullScreenBackdrop;
        }

        private void UpdateFullScreenBackdrop(PlantARHudSnapshot snapshot)
        {
            Image backdrop = EnsureFullScreenBackdrop();
            if (backdrop == null)
                return;

            bool show = snapshot.ShowOpaqueBackdrop;
            if (show)
            {
                Color targetColor = snapshot.SystemState == SystemSubState.AppExited
                    ? (theme != null ? (Color)theme.darkRoast : new Color32(38, 24, 15, 255))
                    : (theme != null ? (Color)theme.parchment : new Color32(250, 246, 240, 255));
                if (backdrop.color != targetColor)
                    backdrop.color = targetColor;
            }

            if (backdrop.gameObject.activeSelf != show)
                backdrop.gameObject.SetActive(show);
        }

        private void ResolveStageText(int stage, LightCondition light, out string title, out string description)
        {
            UITextCatalog.StagesText s = Text.stages;
            switch (stage)
            {
                case 0:
                    title = s.dormantTitle;
                    description = s.dormantDesc;
                    break;
                case 1:
                    title = s.seedHydrationTitle;
                    description = s.seedHydrationDesc;
                    break;
                case 2:
                    title = s.radicleEmergenceTitle;
                    description = s.radicleEmergenceDesc;
                    break;
                case 3:
                    title = s.rootDevelopmentTitle;
                    description = s.rootDevelopmentDesc;
                    break;
                default:
                    title = s.sproutFormationTitle;
                    description = light == LightCondition.NoLight
                        ? s.sproutFormationDarkDesc
                        : s.sproutFormationLitDesc;
                    break;
            }
        }

        private PlantARHudSnapshot BuildSnapshot()
        {
            bool hasPlant = activePlant != null;
            int savedCount = resultsManager != null ? resultsManager.Results.Count : 0;
            int exploredPartsCount = progressStore != null ? progressStore.ExploredPartCount : 0;

            if (!hasPlant)
            {
                ResolveStageText(1, LightCondition.AdequateLight, out string defaultTitle, out string defaultDesc);
                return new PlantARHudSnapshot(
                    hasPlant: false,
                    isTracking: false,
                    activePlant: null,
                    stageIndex: 1,
                    stageTitle: defaultTitle,
                    stageDescription: defaultDesc,
                    simulatedDay: 0,
                    observationProgress: 0f,
                    growthProgress: 0f,
                    elapsedSeconds: 0,
                    durationSeconds: Mathf.CeilToInt(GrowthTimeline.Duration),
                    PlaybackStatus.Ready,
                    preferredSpeed,
                    WaterCondition.AdequateWater,
                    LightCondition.AdequateLight,
                    savedCount,
                    currentComboSaved: false,
                    canSaveCurrentResult: false,
                    activeSheet,
                    activeTab,
                    zoomScale,
                    hotspotsVisible,
                    exploredPartsCount,
                    systemState);
            }

            float obsProgress = activePlant.ObservationProgress;
            int stage = activePlant.Condition == WaterCondition.NoWater
                ? 0
                : Mathf.Clamp(activePlant.CurrentStage, 1, 4);
            ResolveStageText(stage, activePlant.Light, out string title, out string desc);

            int day = Mathf.Clamp(Mathf.FloorToInt(obsProgress * 5f + 0.00001f), 0, 5);
            int duration = Mathf.CeilToInt(activePlant.ObservationDurationSeconds);
            int elapsed = activePlant.HasCompletedObservation
                ? duration
                : Mathf.FloorToInt(activePlant.CurrentObservationTime + 0.0001f);

            PlaybackStatus playback = activePlant.HasCompletedObservation
                ? PlaybackStatus.Completed
                : activePlant.IsPlaying
                    ? PlaybackStatus.Playing
                    : activePlant.CurrentObservationTime <= 0.0001f
                        ? PlaybackStatus.Ready
                        : PlaybackStatus.Paused;

            bool comboSaved = IsComboSaved(activePlant.Condition, activePlant.Light);
            bool canSave = isTracking && activePlant.HasCompletedObservation && activeSheet != HudSheet.Compare;
            bool canSeek = isTracking && HasCompletedConditionManually(activePlant.Condition, activePlant.Light);

            return new PlantARHudSnapshot(
                hasPlant: true,
                isTracking,
                activePlant,
                stage,
                title,
                desc,
                day,
                obsProgress,
                activePlant.CurrentProgress,
                elapsed,
                duration,
                playback,
                preferredSpeed,
                activePlant.Condition,
                activePlant.Light,
                savedCount,
                comboSaved,
                canSave,
                activeSheet,
                activeTab,
                zoomScale,
                hotspotsVisible,
                exploredPartsCount,
                systemState,
                canSeek,
                viewChanged: viewRotated || Mathf.Abs(zoomScale - PlantARViewportController.DefaultZoom) > 0.005f);
        }

        private bool IsComboSaved(WaterCondition water, LightCondition light)
        {
            if (resultsManager == null)
                return false;

            IReadOnlyList<ExperimentResult> results = resultsManager.Results;
            for (int i = 0; i < results.Count; i++)
            {
                if (results[i].Water == water && results[i].Light == light)
                    return true;
            }
            return false;
        }
    }
}
