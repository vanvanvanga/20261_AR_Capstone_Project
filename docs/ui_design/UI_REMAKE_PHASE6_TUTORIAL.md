# UI Remake Tutorial — Phase 6: System States (`View 15`), Global Modals (`View 16`), Dev Shortcuts & Editor Preview Switcher

> [!NOTE]
> **Prerequisites:** Phase 0 through Phase 5 complete ([UI_REMAKE_PHASE0_1_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE0_1_TUTORIAL.md), [UI_REMAKE_PHASE2_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE2_TUTORIAL.md), [UI_REMAKE_PHASE3_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE3_TUTORIAL.md), [UI_REMAKE_PHASE4_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE4_TUTORIAL.md), [UI_REMAKE_PHASE5_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE5_TUTORIAL.md)), with `PlantGrowth → UI → Phase 5 - Build and Verify Gate` passing and all **12** Phase 2–5 modular prefabs present in `Assets/Prefabs/UI/PlantGrowth/Screens/`:
> `Screen_ScanOverlay.prefab`, `Widget_BottomTabBar.prefab`, `Screen_Help.prefab`, `Widget_ToastOverlay.prefab`, `Screen_HotspotLayer.prefab`, `Screen_ActiveARHud.prefab`, `Screen_PartsSheet.prefab`, `Screen_ConditionsSheet.prefab`, `Screen_Gallery.prefab`, `Screen_Comparison.prefab`, `Screen_Quiz.prefab`, `Screen_Progress.prefab`.  
> **Target Specs:** [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md) (`Views 15–16`), [UI_ANIMATIONS.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_ANIMATIONS.md) (`§4`, `§4.1`), [UI_FEEDBACK.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_FEEDBACK.md) · **Master Plan:** [UI_REMAKE_PLAN.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PLAN.md).

---

## Phase 6 Deliverables Checklist (Must Pass Before Starting Phase 7)

- [ ] **D6.1 Dev Debug Helpers in [QuizScreenView.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Screens/QuizScreenView.cs) & Deduplicated `F9` in [ProgressScreenView.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Screens/ProgressScreenView.cs):**
  - Adds `TriggerDebugPerfectQuizSummary()`, `TriggerDebugOutOfLives()`, and `TriggerDebugExitConfirm()` to `QuizScreenView` so `F2` plays the real animated Summary star cascade, score roll, and **`2.35s`** Quiz Mastery Celebration popup (and `F3`/`F4` jump straight to Out-of-Lives and Exit Confirmation).
  - Removes the standalone `Update()` `F9` listener from `ProgressScreenView` (keeping `public void TriggerDebugAllMilestonesAchieved()` intact) so `PlantARDevShortcuts` is the single owner of all Play Mode hotkeys with zero double-firing.
- [ ] **D6.2 System States Overlay (`View 15` — `SystemModalLayerView.cs` + `Screen_SystemModalLayer.prefab`):**
  - `Assets/Scripts/PlantGrowth/UI/Screens/SystemModalLayerView.cs` enforcing **Architectural Rule #4**: activates its `#26180F @ 68%` (`theme.modalScrim`) blocking scrim **strictly** for `PermissionRequest`, `PermissionDenied`, `Unsupported`, and `AppExited` (`snapshot.ShowBlockingSystemScrim`), **never** for `TrackingLost`.
  - Content-fitted Ivory sticker cards (`border` & `lip` matched to `theme.taupe`) for `PermissionRequest` (`ALLOW` primary + `DON'T ALLOW` secondary, calling Android `Permission.RequestUserPermission(Permission.Camera)` on device builds), `PermissionDenied` (`I UNDERSTAND` danger → `AppExited`), `ARUnsupported` (`I UNDERSTAND` danger → `AppExited`), and fullscreen Dark Roast `#26180F` `AppExitedScreen` (`REOPEN` primary → `SystemSubState.None`), with `0.18s` scrim fade + `0.20s` card pop-in.
- [ ] **D6.3 Global Confirmation Dialog (`View 16a` — `ConfirmDialogView.cs` + `Screen_ConfirmDialog.prefab`):**
  - `Assets/Scripts/PlantGrowth/UI/Screens/ConfirmDialogView.cs` subscribing to `PlantARHudCoordinator.ConfirmRequested`.
  - Blocking `#26180F @ 68%` scrim + content-fitted Ivory `.duo-card` (`theme.taupe` border & lip), equal-width `CANCEL` (`.duo-btn-secondary`) and `CONFIRM` (`.duo-btn-danger` when `IsDestructive`, else `.duo-btn-primary`), `0.18s` scrim fade + `0.20s` pop-in, and `Escape` key cancel support.
  - Automatically replaces direct fallbacks with real confirmation dialogs for Quiz Exit (`"Leave Quiz Session?"` — resolving the pending item in [UI_FEEDBACK.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_FEEDBACK.md)), Gallery single/multi delete, and Progress pillar/full reset.
- [ ] **D6.4 Global Celebration Modal (`View 16b` — `CelebrationModalView.cs` + `Screen_CelebrationModal.prefab`):**
  - `Assets/Scripts/PlantGrowth/UI/Screens/CelebrationModalView.cs` subscribing to `PlantARHudCoordinator.CelebrationRequested` (**without** double-playing fanfare since `PlantARHudCoordinator.TriggerCelebration` already invokes `audioPlayer?.PlayCelebrationFanfare()`).
  - Blocking `#26180F @ 72%` scrim + content-fitted Ivory `.duo-card` (`theme.chestnut` border, `theme.walnut` lip) implementing the complete `UI_ANIMATIONS.md §4.1` choreography: elastic `celCardPop` (`0.46s`), procedural anti-aliased 8-ray rotating sunburst (`14s` linear loop), shockwave `celRingBurst` (`0.72s @ 0.14s`), `12` deterministic Earth/Botanical flat-vector confetti chips (`0.95s` burst + gravity settle), twisting `236×236 uPx` gold medallion (`0.56s @ 0.12s`, baked `Color.white` for `iconTrophyHero`), 2 twinkling corner sparkles (`1.6s` loop), staggered copy (`0.24s`) & `"AWESOME!"` CTA (`0.38s`), and clean festive static pose in Edit Mode PNG captures.
  - Automatically fires real celebration popups for Quiz Mastery (`100%` after `2.35s` Summary choreography), All 5 Parts Explored (after last callout closes), Gallery Complete (`6/6`), and All Milestones Mastered (`100%` Progress).
- [ ] **D6.5 Dev Play-Mode Shortcuts (`PlantARDevShortcuts.cs`):**
  - `Assets/Scripts/PlantGrowth/UI/Core/PlantARDevShortcuts.cs` compiled strictly under `#if UNITY_EDITOR || DEVELOPMENT_BUILD` (zero code/overhead in Release builds) and mounted on `PlantARHudCanvas`, providing single-keypress access (`F1`–`F11`, `Shift + F10`) to every slow-to-reach popup, modal, and effect using the Unity Input System (`Keyboard.current`).
- [ ] **D6.6 Modular Builder & 15-Layer Root Canvas Reassembly (`BuildPhase6SystemModals.cs`):**
  - `Assets/Scripts/Editor/PlantGrowthUI/Builders/BuildPhase6SystemModals.cs` builds `Screen_SystemModalLayer.prefab`, `Screen_ConfirmDialog.prefab`, and `Screen_CelebrationModal.prefab`, reassembles `PlantARHudCanvas.prefab` in exact **15-layer** `SafeArea` z-order (`ScanOverlay → HotspotLayer → ActiveARHud → PartsSheet → ConditionsSheet → Gallery → Quiz → Progress → BottomTabBar → Comparison → Help → SystemModalLayer → ConfirmDialog → CelebrationModal → ToastOverlay`) preserving all Phase 2–5 bindings, mounts & wires `PlantARDevShortcuts`, and re-wires [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) (startup state: `ScanOverlay` only).
- [ ] **D6.7 Editor Preview Switcher (`PlantGrowthUIViewPreviewMenu.cs`):**
  - `Assets/Scripts/Editor/PlantGrowthUI/PlantGrowthUIViewPreviewMenu.cs` exposes `PlantGrowth → UI → Preview View → ...` menu items (`00` Reset Startup through `16b` Celebration Modal) for instant Edit Mode inspection, plus `ResetCanvasToStartup(GameObject)` so the scene is always saved cleanly in `ScanOverlay` startup state.
- [ ] **D6.8 Automated Phase 6 Verification Gate Passed:**
  - Running `PlantGrowth → UI → Phase 6 - Build and Verify Gate` logs `[Phase6 Gate] PASS` with **0** Console errors, asserts containment, raycast clickability, blocking-scrim interception on underlying controls, **Rule #4 non-blocking `TrackingLost` parity**, Confirm callback execution, Celebration dismiss, clean `ScanOverlay`-only scene startup, and saves **6** verified `1280×2772` PNGs in `Tools/VerificationCaptures/`.
- [ ] **D6.9 Live Play Mode Smoke Test (Including Dev Shortcut Walkthrough):**
  - All `F1`–`F11` shortcuts plus organic Exit Confirm, Delete Confirm, Reset Confirm, `2.35s` Quiz Mastery Celebration, and System blocking overlays verified live in Play Mode.

> [!IMPORTANT]
> **Key Rules Carried Into Phase 6:**
> - **Baked-Color Icons:** Always keep `Color.white` on `iconTrophyHero` (and all other baked multi-color sprites). Only tint monochrome icons (`iconWarning`, `iconCamera`, `iconTrophy`, `iconSparkles`, `iconCheck`, `iconClose`).
> - **Matching Border & Lip Colors:** On Ivory modal cards and sticker buttons, match the lip color to the border color (e.g., `theme.taupe` border + lip on Confirm/System cards; `theme.chestnut` border + `theme.walnut` lip on Celebration card matching primary emphasis).
> - **Content-Fitted Modal Cards:** Every centered modal card uses `flexibleHeight = 0f` inside a `MiddleCenter` layout container so height hugs content tightly instead of stretching full screen.
> - **Input System Only:** All keyboard shortcuts use `UnityEngine.InputSystem.Keyboard.current` (never legacy `UnityEngine.Input`).

---

## Step 6.1 — Add Quiz Dev Triggers & Deduplicate `F9` in `ProgressScreenView`

### 6.1a — Edit [QuizScreenView.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Screens/QuizScreenView.cs)

Open [QuizScreenView.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Screens/QuizScreenView.cs) and paste these three Play-Mode debug helpers directly below `EnterStageForVerification(...)` (right after line 503):

```csharp
        /// <summary>
        /// Play-Mode dev shortcut helper (F2): unlocks Quiz if needed, opens the real animated
        /// Summary screen with 100% accuracy (3 stars + score roll), and fires the delayed 2.35s
        /// Quiz Mastery Celebration popup so you can inspect the full sequence in one keypress.
        /// </summary>
        public void TriggerDebugPerfectQuizSummary()
        {
            if (coordinator == null) return;

            EnsureQuizUnlockedForDebug();
            BuildSessionQuestions(shuffleOptions: false);

            // Switch to Quiz tab FIRST so OnStateChanged flips wasOpen = true and activates root
            // before EnterStage overrides Review/Confirm with Summary.
            coordinator.SetSystemState(SystemSubState.None);
            coordinator.CloseSheet();
            coordinator.SetActiveTab(AppTab.Quiz);

            int total = TotalQuestions;
            questionIndex = Mathf.Max(0, total - 1);
            correctCount = total;
            livesRemaining = MaxLives;
            selectedOptionIndex = -1;
            lastElapsedSeconds = 18;
            lastScore = ComputeScore(correctCount, livesRemaining, lastElapsedSeconds);
            lastStars = ComputeStars(correctCount, total, livesRemaining);

            coordinator.Progress?.RecordQuizCompletion(lastScore, correctCount, total, lastElapsedSeconds, lastStars, fullMastery: true);
            EnterStage(QuizStage.Summary, animate: true);
        }

        /// <summary>
        /// Play-Mode dev shortcut helper (F3): jumps straight into the animated Out-of-Lives stage
        /// with 3 arched cracked hearts and descending audio sequence.
        /// </summary>
        public void TriggerDebugOutOfLives()
        {
            if (coordinator == null) return;

            EnsureQuizUnlockedForDebug();
            BuildSessionQuestions(shuffleOptions: false);

            coordinator.SetSystemState(SystemSubState.None);
            coordinator.CloseSheet();
            coordinator.SetActiveTab(AppTab.Quiz);

            questionIndex = Mathf.Min(2, Mathf.Max(0, TotalQuestions - 1));
            livesRemaining = 0;
            correctCount = 0;
            selectedOptionIndex = -1;

            EnterStage(QuizStage.OutOfLives, animate: true);
        }

        /// <summary>
        /// Play-Mode dev shortcut helper (F4): opens Active Quiz (Playing) and immediately triggers
        /// the destructive Exit Confirmation dialog ("Leave Quiz Session?").
        /// </summary>
        public void TriggerDebugExitConfirm()
        {
            if (coordinator == null) return;

            EnsureQuizUnlockedForDebug();
            BuildSessionQuestions(shuffleOptions: false);

            coordinator.SetSystemState(SystemSubState.None);
            coordinator.CloseSheet();
            coordinator.SetActiveTab(AppTab.Quiz);

            questionIndex = 0;
            livesRemaining = MaxLives;
            correctCount = 0;
            selectedOptionIndex = -1;
            sessionStartUnscaledTime = Time.unscaledTime;

            EnterStage(QuizStage.Playing, animate: false);
            OnExitClicked();
        }

        private void EnsureQuizUnlockedForDebug()
        {
            if (coordinator?.ResultsManager == null || coordinator.ResultsManager.Results.Count > 0)
                return;

            UITheme theme = coordinator.Theme;
            Color32 moss = theme != null ? theme.moss : new Color32(74, 124, 56, 255);
            coordinator.ResultsManager.RestoreResults(new List<ExperimentResult>
            {
                ExperimentResult.FromSaved(
                    Guid.NewGuid(),
                    WaterCondition.AdequateWater,
                    LightCondition.AdequateLight,
                    10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, moss, "Thriving sprout.")
            });
            coordinator.Progress?.SyncSavedResults(coordinator.ResultsManager.Results);
        }
```

> [!TIP]
> **Why switch to `AppTab.Quiz` before calling `EnterStage(QuizStage.Summary, animate: true)`?**  
> `OnStateChanged` checks `bool justOpened = !wasOpen;` and calls `EnterStage(confirmedOnce ? Review : Confirm)`. Calling `SetActiveTab(AppTab.Quiz)` **first** runs `OnStateChanged` synchronously and sets `wasOpen = true`, so our subsequent `EnterStage(QuizStage.Summary, animate: true)` isn't overwritten.

### 6.1b — Edit [ProgressScreenView.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Screens/ProgressScreenView.cs)

Open [ProgressScreenView.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Screens/ProgressScreenView.cs) and remove the duplicate `F9` `Update()` listener so `PlantARDevShortcuts` owns all hotkeys cleanly (keep `public void TriggerDebugAllMilestonesAchieved()` right where it is!):

1. **Remove line 6:** `using UnityEngine.InputSystem;`
2. **Remove lines 136–144** (the entire `private void Update()` method):

```csharp
        private void Update()
        {
            if (!Application.isPlaying || coordinator == null)
                return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.f9Key.wasPressedThisFrame)
                TriggerDebugAllMilestonesAchieved();
        }
```

---

## Step 6.2 — Create `SystemModalLayerView.cs` (`View 15`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/SystemModalLayerView.cs` and paste the complete script:

```csharp
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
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
```

---

## Step 6.3 — Create `ConfirmDialogView.cs` (`View 16a`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/ConfirmDialogView.cs` and paste the complete script:

```csharp
using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Global two-action confirmation modal (View 16a) subscribing to PlantARHudCoordinator.ConfirmRequested.
    /// Serves Quiz Exit confirmation, Gallery single/multi delete, and Progress pillar/full reset.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ConfirmDialogView : MonoBehaviour
    {
        [Header("Core & Scrim")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup scrimGroup;
        [SerializeField] private Image scrimImage;

        [Header("Card & Copy")]
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;

        [Header("Actions")]
        [SerializeField] private UIButtonVisual cancelButton;
        [SerializeField] private UIButtonVisual confirmButton;

        private ConfirmDialogRequest pendingRequest;
        private Coroutine scrimAnim;
        private Coroutine cardAnim;

        public GameObject Root => root;
        public bool IsOpen => root != null && root.activeSelf;
        public Button CancelButton => cancelButton != null ? cancelButton.Button : null;
        public Button ConfirmButton => confirmButton != null ? confirmButton.Button : null;
        public string CurrentTitle => titleLabel != null ? titleLabel.text : string.Empty;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject modalRoot,
            CanvasGroup scrimCg,
            Image scrimImg,
            RectTransform dialogRect,
            CanvasGroup dialogGroup,
            TMP_Text title,
            TMP_Text body,
            UIButtonVisual cancelBtn,
            UIButtonVisual confirmBtn)
        {
            coordinator = hudCoordinator;
            root = modalRoot;
            scrimGroup = scrimCg;
            scrimImage = scrimImg;
            cardRect = dialogRect;
            cardGroup = dialogGroup;
            titleLabel = title;
            bodyLabel = body;
            cancelButton = cancelBtn;
            confirmButton = confirmBtn;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
                coordinator.ConfirmRequested += Show;

            cancelButton?.Button?.onClick.AddListener(OnCancelClicked);
            confirmButton?.Button?.onClick.AddListener(OnConfirmClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.ConfirmRequested -= Show;

            cancelButton?.Button?.onClick.RemoveListener(OnCancelClicked);
            confirmButton?.Button?.onClick.RemoveListener(OnConfirmClicked);
            StopAnims();
            pendingRequest = null;
        }

        private void Update()
        {
            if (!Application.isPlaying || !IsOpen)
                return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                OnCancelClicked();
        }

        public void Show(ConfirmDialogRequest request)
        {
            if (request == null || root == null)
                return;

            pendingRequest = request;
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            string defaultCancel = coordinator != null ? coordinator.Text.dialogs.cancel : "Cancel";

            if (scrimImage != null && theme != null)
                scrimImage.color = theme.modalScrim;

            if (titleLabel != null)
                titleLabel.text = request.Title ?? string.Empty;
            if (bodyLabel != null)
                bodyLabel.text = request.Body ?? string.Empty;

            if (cancelButton != null)
            {
                string cancelText = string.IsNullOrWhiteSpace(request.CancelLabel) ? defaultCancel : request.CancelLabel;
                cancelButton.SetLabel(cancelText.ToUpperInvariant());
            }

            if (confirmButton != null && theme != null)
            {
                string confirmText = string.IsNullOrWhiteSpace(request.ConfirmLabel) ? "CONFIRM" : request.ConfirmLabel;
                confirmButton.SetLabel(confirmText.ToUpperInvariant());

                if (request.IsDestructive)
                {
                    confirmButton.ConfigureColors(theme.brickRed, Color.white, theme.brickRed, Color.white, theme.brickRed, theme.brickDark);
                }
                else
                {
                    confirmButton.ConfigureColors(theme.chestnut, Color.white, theme.chestnut, Color.white, theme.chestnut, theme.walnut);
                }
                confirmButton.SetState(UIButtonVisual.InteractionState.Enabled);
            }

            root.SetActive(true);
            RebuildLayout();
            StopAnims();

            if (Application.isPlaying && isActiveAndEnabled)
            {
                coordinator?.Audio?.PlayModalOpen();
                if (scrimGroup != null)
                    scrimAnim = UITransitionHelper.Fade(this, scrimGroup, 0f, 1f, 0.18f);
                cardAnim = UITransitionHelper.PopIn(this, cardRect, cardGroup, 0.92f, 0.20f);
            }
            else
            {
                if (scrimGroup != null) scrimGroup.alpha = 1f;
                if (cardGroup != null) cardGroup.alpha = 1f;
                if (cardRect != null) cardRect.localScale = Vector3.one;
            }
        }

        public void HideImmediate()
        {
            StopAnims();
            pendingRequest = null;
            if (root != null)
                root.SetActive(false);
        }

        private void OnCancelClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
            HideImmediate();
        }

        private void OnConfirmClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
            Action action = pendingRequest?.OnConfirm;
            HideImmediate();
            action?.Invoke();
        }

        private void RebuildLayout()
        {
            if (root == null || !root.activeInHierarchy) return;
            Canvas.ForceUpdateCanvases();
            if (root.transform is RectTransform rt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            if (cardRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
        }

        private void StopAnims()
        {
            if (scrimAnim != null) { StopCoroutine(scrimAnim); scrimAnim = null; }
            if (cardAnim != null) { StopCoroutine(cardAnim); cardAnim = null; }
        }
    }
}
```

---

## Step 6.4 — Create `CelebrationModalView.cs` (`View 16b` — Full `UI_ANIMATIONS.md §4.1` Choreography)

Create `Assets/Scripts/PlantGrowth/UI/Screens/CelebrationModalView.cs` and paste the complete script:

```csharp
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Global milestone celebration modal (View 16b) subscribing to PlantARHudCoordinator.CelebrationRequested.
    /// Implements UI_ANIMATIONS.md §4.1: elastic card pop (0.46s), procedural 8-ray rotating sunburst (14s),
    /// shockwave ring burst (0.72s @ 0.14s), 12 deterministic Earth/Botanical confetti chips (0.95s),
    /// twisting gold medallion (0.56s @ 0.12s), 2 twinkling corner sparkles (1.6s), and staggered copy/CTA.
    /// NOTE: Audio fanfare is already played by PlantARHudCoordinator.TriggerCelebration() — do NOT double-play here.
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class CelebrationModalView : MonoBehaviour
    {
        public const int ConfettiCount = 12;
        private const int SunburstTexSize = 256;
        private const float RaysSpinDegPerSec = 360f / 14f;

        private static readonly Vector2[] ConfettiTargets =
        {
            new(-210f,  155f),
            new(-155f,  230f),
            new( -55f,  255f),
            new(  55f,  255f),
            new( 155f,  230f),
            new( 210f,  155f),
            new(-235f,   40f),
            new( 235f,   40f),
            new(-195f,  -85f),
            new( 195f,  -85f),
            new(-110f, -155f),
            new( 110f, -155f)
        };

        private static readonly float[] ConfettiRotations =
        {
            -28f, 34f, -18f, 22f, -36f, 30f, -45f, 40f, 26f, -24f, 18f, -32f
        };

        private static readonly float[] ConfettiDelays =
        {
            0.15f, 0.17f, 0.19f, 0.16f, 0.21f, 0.18f, 0.23f, 0.20f, 0.24f, 0.22f, 0.25f, 0.17f
        };

        [Header("Core & Scrim")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup scrimGroup;
        [SerializeField] private Image scrimImage;

        [Header("Elastic Card")]
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;

        [Header("Celebration FX Stage")]
        [SerializeField] private RawImage sunburstImage;
        [SerializeField] private RectTransform sunburstRect;
        [SerializeField] private RectTransform ringBurstRect;
        [SerializeField] private Image ringBurstImage;
        [SerializeField] private RectTransform medallionRect;
        [SerializeField] private CanvasGroup medallionGroup;
        [SerializeField] private Image badgeIconImage;
        [SerializeField] private RectTransform[] sparkleRects = new RectTransform[2];
        [SerializeField] private CanvasGroup[] sparkleGroups = new CanvasGroup[2];
        [SerializeField] private RectTransform[] confettiRects = new RectTransform[ConfettiCount];
        [SerializeField] private CanvasGroup[] confettiGroups = new CanvasGroup[ConfettiCount];

        [Header("Copy & Dismiss CTA")]
        [SerializeField] private RectTransform copyWrapRect;
        [SerializeField] private CanvasGroup copyWrapGroup;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text subtitleLabel;
        [SerializeField] private RectTransform ctaWrapRect;
        [SerializeField] private CanvasGroup ctaWrapGroup;
        [SerializeField] private UIButtonVisual awesomeButton;

        private readonly List<Coroutine> anims = new(24);
        private Texture2D sunburstTex;
        private Vector2 copyRestPos;
        private Vector2 ctaRestPos;
        private bool restPosCaptured;

        public GameObject Root => root;
        public bool IsOpen => root != null && root.activeSelf;
        public Button AwesomeButton => awesomeButton != null ? awesomeButton.Button : null;
        public string CurrentTitle => titleLabel != null ? titleLabel.text : string.Empty;

        public void WireCore(
            PlantARHudCoordinator hudCoordinator,
            GameObject modalRoot,
            CanvasGroup scrimCg,
            Image scrimImg,
            RectTransform elasticCardRect,
            CanvasGroup elasticCardGroup)
        {
            coordinator = hudCoordinator;
            root = modalRoot;
            scrimGroup = scrimCg;
            scrimImage = scrimImg;
            cardRect = elasticCardRect;
            cardGroup = elasticCardGroup;
        }

        public void WireFxStage(
            RawImage raysRaw,
            RectTransform raysRect,
            RectTransform ringRect,
            Image ringImg,
            RectTransform medRect,
            CanvasGroup medGroup,
            Image badgeIcon,
            RectTransform[] sparkles,
            CanvasGroup[] sparkleCgs,
            RectTransform[] confetti,
            CanvasGroup[] confettiCgs)
        {
            sunburstImage = raysRaw;
            sunburstRect = raysRect;
            ringBurstRect = ringRect;
            ringBurstImage = ringImg;
            medallionRect = medRect;
            medallionGroup = medGroup;
            badgeIconImage = badgeIcon;
            sparkleRects = sparkles ?? new RectTransform[2];
            sparkleGroups = sparkleCgs ?? new CanvasGroup[2];
            confettiRects = confetti ?? new RectTransform[ConfettiCount];
            confettiGroups = confettiCgs ?? new CanvasGroup[ConfettiCount];

            EnsureSunburstTexture();
        }

        public void WireCopyAndCta(
            RectTransform copyRect,
            CanvasGroup copyGroup,
            TMP_Text title,
            TMP_Text subtitle,
            RectTransform ctaRect,
            CanvasGroup ctaGroup,
            UIButtonVisual button)
        {
            copyWrapRect = copyRect;
            copyWrapGroup = copyGroup;
            titleLabel = title;
            subtitleLabel = subtitle;
            ctaWrapRect = ctaRect;
            ctaWrapGroup = ctaGroup;
            awesomeButton = button;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        private void Awake()
        {
            EnsureSunburstTexture();
            if (Application.isPlaying && root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            EnsureSunburstTexture();
            if (coordinator != null && Application.isPlaying)
                coordinator.CelebrationRequested += Show;

            if (awesomeButton?.Button != null && Application.isPlaying)
                awesomeButton.Button.onClick.AddListener(OnAwesomeClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null && Application.isPlaying)
                coordinator.CelebrationRequested -= Show;

            if (awesomeButton?.Button != null && Application.isPlaying)
                awesomeButton.Button.onClick.RemoveListener(OnAwesomeClicked);

            StopAllAnims();
        }

        private void OnDestroy()
        {
            if (sunburstTex != null)
            {
                if (Application.isPlaying) Destroy(sunburstTex);
                else DestroyImmediate(sunburstTex);
                sunburstTex = null;
            }
        }

        private void Update()
        {
            if (!IsOpen)
                return;

            EnsureSunburstTexture();

            if (!Application.isPlaying)
                return;

            // Continuous 14s rotating 8-ray sunburst
            if (sunburstRect != null)
                sunburstRect.Rotate(0f, 0f, -RaysSpinDegPerSec * Time.unscaledDeltaTime);

            // Continuous 1.6s corner sparkle twinkle loop
            float t = Time.unscaledTime;
            for (int i = 0; i < sparkleRects.Length; i++)
            {
                float wave = 0.5f - 0.5f * Mathf.Cos(((t + i * 0.45f) / 1.6f) * Mathf.PI * 2f);
                float s = Mathf.Lerp(0.75f, 1.15f, wave);
                if (sparkleRects[i] != null)
                    sparkleRects[i].localScale = new Vector3(s, s, 1f);
                if (i < sparkleGroups.Length && sparkleGroups[i] != null)
                    sparkleGroups[i].alpha = Mathf.Lerp(0.55f, 1f, wave);
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                OnAwesomeClicked();
        }

        public void Show(CelebrationRequest request)
        {
            if (request == null || root == null)
                return;

            EnsureSunburstTexture();
            UITheme theme = coordinator != null ? coordinator.Theme : null;

            // View 16b uses #26180F @ 72% (alpha 184)
            if (scrimImage != null)
                scrimImage.color = new Color32(38, 24, 15, 184);

            if (titleLabel != null)
                titleLabel.text = request.Title ?? string.Empty;
            if (subtitleLabel != null)
                subtitleLabel.text = request.Subtitle ?? string.Empty;
            if (awesomeButton != null)
            {
                string btnText = !string.IsNullOrWhiteSpace(request.ButtonLabel)
                    ? request.ButtonLabel
                    : (coordinator != null ? coordinator.Text.celebrations.awesomeBtn : "Awesome!");
                awesomeButton.SetLabel(btnText.ToUpperInvariant());
            }

            if (badgeIconImage != null)
            {
                Sprite icon = request.BadgeIcon != null
                    ? request.BadgeIcon
                    : (theme != null ? theme.iconTrophyHero : null);
                badgeIconImage.sprite = icon;
                // Keep Color.white for baked multi-color iconTrophyHero!
                badgeIconImage.color = Color.white;
            }

            root.SetActive(true);
            RebuildLayout();
            CaptureRestPositions();
            StopAllAnims();

            if (Application.isPlaying && isActiveAndEnabled)
                PlayEntranceChoreography();
            else
                ApplyStaticFestivePose();
        }

        public void HideImmediate()
        {
            StopAllAnims();
            if (root != null)
                root.SetActive(false);
        }

        private void OnAwesomeClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
            HideImmediate();
        }

        private void PlayEntranceChoreography()
        {
            // 1. Scrim fade (0.18s)
            if (scrimGroup != null)
                AddAnim(UITransitionHelper.Fade(this, scrimGroup, 0f, 1f, 0.18f));

            // 2. Elastic card pop (0.46s)
            if (cardRect != null && cardGroup != null)
                AddAnim(StartCoroutine(ElasticCardPopRoutine(cardRect, cardGroup, 0.46f)));

            // 3. Shockwave ring burst (0.72s @ 0.14s delay)
            if (ringBurstRect != null && ringBurstImage != null)
                AddAnim(StartCoroutine(RingBurstRoutine(ringBurstRect, ringBurstImage, 0.14f, 0.72f)));

            // 4. Twisting golden medallion (0.56s @ 0.12s delay)
            if (medallionRect != null && medallionGroup != null)
                AddAnim(StartCoroutine(MedallionPopRoutine(medallionRect, medallionGroup, 0.12f, 0.56f)));

            // 5. 12 deterministic flat-vector confetti bursts (0.95s staggered 0.15s–0.25s)
            for (int i = 0; i < Mathf.Min(confettiRects.Length, ConfettiTargets.Length); i++)
            {
                if (confettiRects[i] == null || i >= confettiGroups.Length || confettiGroups[i] == null)
                    continue;
                AddAnim(StartCoroutine(ConfettiBurstRoutine(
                    confettiRects[i],
                    confettiGroups[i],
                    ConfettiTargets[i],
                    ConfettiRotations[i],
                    ConfettiDelays[i],
                    0.95f)));
            }

            // 6. Staggered copy (0.24s) & CTA (0.38s)
            if (copyWrapRect != null && copyWrapGroup != null)
            {
                copyWrapRect.anchoredPosition = copyRestPos;
                AddAnim(UITransitionHelper.FadeSlideUp(this, copyWrapRect, copyWrapGroup, 30f, 1f, 0.34f, 0.24f));
            }
            if (ctaWrapRect != null && ctaWrapGroup != null)
            {
                ctaWrapRect.anchoredPosition = ctaRestPos;
                AddAnim(UITransitionHelper.FadeSlideUp(this, ctaWrapRect, ctaWrapGroup, 30f, 1f, 0.34f, 0.38f));
            }
        }

        private void ApplyStaticFestivePose()
        {
            if (scrimGroup != null) scrimGroup.alpha = 1f;
            if (cardGroup != null) cardGroup.alpha = 1f;
            if (cardRect != null)
            {
                cardRect.localScale = Vector3.one;
                cardRect.localRotation = Quaternion.identity;
            }
            if (medallionGroup != null) medallionGroup.alpha = 1f;
            if (medallionRect != null)
            {
                medallionRect.localScale = Vector3.one;
                medallionRect.localRotation = Quaternion.identity;
            }
            if (ringBurstRect != null && ringBurstImage != null)
            {
                ringBurstRect.localScale = new Vector3(1.18f, 1.18f, 1f);
                Color c = ringBurstImage.color;
                c.a = 0.42f;
                ringBurstImage.color = c;
            }
            for (int i = 0; i < Mathf.Min(confettiRects.Length, ConfettiTargets.Length); i++)
            {
                if (confettiRects[i] != null)
                {
                    confettiRects[i].anchoredPosition = ConfettiTargets[i] * 0.78f;
                    confettiRects[i].localScale = Vector3.one;
                    confettiRects[i].localRotation = Quaternion.Euler(0f, 0f, ConfettiRotations[i]);
                }
                if (i < confettiGroups.Length && confettiGroups[i] != null)
                    confettiGroups[i].alpha = 0.95f;
            }
            for (int i = 0; i < sparkleRects.Length; i++)
            {
                if (sparkleRects[i] != null) sparkleRects[i].localScale = Vector3.one;
                if (i < sparkleGroups.Length && sparkleGroups[i] != null) sparkleGroups[i].alpha = 1f;
            }
            if (copyWrapGroup != null) copyWrapGroup.alpha = 1f;
            if (ctaWrapGroup != null) ctaWrapGroup.alpha = 1f;
        }

        private static IEnumerator ElasticCardPopRoutine(RectTransform rect, CanvasGroup group, float duration)
        {
            group.alpha = 0f;
            rect.localScale = new Vector3(0.72f, 0.72f, 1f);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Clamp01(u * 2.5f);

                float s;
                if (u < 0.62f)
                    s = Mathf.Lerp(0.72f, 1.05f, EaseOutCubic(u / 0.62f));
                else if (u < 0.82f)
                    s = Mathf.Lerp(1.05f, 0.98f, EaseOutCubic((u - 0.62f) / 0.20f));
                else
                    s = Mathf.Lerp(0.98f, 1.0f, EaseOutCubic((u - 0.82f) / 0.18f));

                rect.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            group.alpha = 1f;
            rect.localScale = Vector3.one;
        }

        private static IEnumerator MedallionPopRoutine(RectTransform rect, CanvasGroup group, float delay, float duration)
        {
            group.alpha = 0f;
            rect.localScale = new Vector3(0.2f, 0.2f, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, 24f);

            yield return WaitUnscaled(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Clamp01(u * 2.6f);

                float s, rot;
                if (u < 0.58f)
                {
                    float e = EaseOutCubic(u / 0.58f);
                    s = Mathf.Lerp(0.2f, 1.18f, e);
                    rot = Mathf.Lerp(24f, -8f, e);
                }
                else if (u < 0.80f)
                {
                    float e = EaseOutCubic((u - 0.58f) / 0.22f);
                    s = Mathf.Lerp(1.18f, 0.95f, e);
                    rot = Mathf.Lerp(-8f, 4f, e);
                }
                else
                {
                    float e = EaseOutCubic((u - 0.80f) / 0.20f);
                    s = Mathf.Lerp(0.95f, 1.0f, e);
                    rot = Mathf.Lerp(4f, 0f, e);
                }

                rect.localScale = new Vector3(s, s, 1f);
                rect.localRotation = Quaternion.Euler(0f, 0f, rot);
                yield return null;
            }
            group.alpha = 1f;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }

        private static IEnumerator RingBurstRoutine(RectTransform rect, Image img, float delay, float duration)
        {
            Color c = img.color;
            c.a = 0f;
            img.color = c;
            rect.localScale = new Vector3(0.45f, 0.45f, 1f);

            yield return WaitUnscaled(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float e = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                float s = Mathf.Lerp(0.45f, 1.55f, e);
                rect.localScale = new Vector3(s, s, 1f);
                c.a = Mathf.Lerp(0.9f, 0f, e);
                img.color = c;
                yield return null;
            }
            c.a = 0f;
            img.color = c;
        }

        private static IEnumerator ConfettiBurstRoutine(
            RectTransform rect, CanvasGroup group, Vector2 targetOffset, float targetRot, float delay, float duration)
        {
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = new Vector3(0.3f, 0.3f, 1f);
            rect.localRotation = Quaternion.identity;
            group.alpha = 0f;

            yield return WaitUnscaled(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                if (u < 0.52f)
                {
                    float e = 1f - Mathf.Pow(1f - u / 0.52f, 4f);
                    rect.anchoredPosition = Vector2.Lerp(Vector2.zero, targetOffset, e);
                    float s = Mathf.Lerp(0.3f, 1.05f, e);
                    rect.localScale = new Vector3(s, s, 1f);
                    rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, targetRot, e));
                    group.alpha = Mathf.Clamp01(u / 0.14f);
                }
                else
                {
                    float e = (u - 0.52f) / 0.48f;
                    Vector2 settled = targetOffset + new Vector2(0f, -52f);
                    rect.anchoredPosition = Vector2.Lerp(targetOffset, settled, e * e);
                    float s = Mathf.Lerp(1.05f, 0.7f, e);
                    rect.localScale = new Vector3(s, s, 1f);
                    rect.localRotation = Quaternion.Euler(0f, 0f, targetRot + 45f * e);
                    group.alpha = 1f - e;
                }
                yield return null;
            }
            group.alpha = 0f;
        }

        private static IEnumerator WaitUnscaled(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - Mathf.Clamp01(t);
            return 1f - inv * inv * inv;
        }

        private void EnsureSunburstTexture()
        {
            if (sunburstImage == null)
                return;

            if (sunburstTex == null)
                sunburstTex = BuildSunburstTexture();

            sunburstImage.texture = sunburstTex;
            sunburstImage.color = Color.white;
        }

        private static Texture2D BuildSunburstTexture()
        {
            var tex = new Texture2D(SunburstTexSize, SunburstTexSize, TextureFormat.RGBA32, false)
            {
                name = "CelebrationSunburst8Ray",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };

            var pixels = new Color32[SunburstTexSize * SunburstTexSize];
            float half = SunburstTexSize * 0.5f;
            Color32 rayA = new(255, 224, 130, 178); // #FFE082 soft gold
            Color32 rayB = new(243, 226, 206, 128); // #F3E2CE sand wash
            const int rays = 8;
            float sector = (Mathf.PI * 2f) / rays;

            for (int y = 0; y < SunburstTexSize; y++)
            {
                for (int x = 0; x < SunburstTexSize; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist >= 1f)
                    {
                        pixels[y * SunburstTexSize + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float angle = Mathf.Atan2(dy, dx);
                    if (angle < 0f) angle += Mathf.PI * 2f;
                    int idx = Mathf.FloorToInt(angle / sector);
                    float local = (angle - idx * sector) / sector; // 0..1 inside sector

                    // Flat tapered wedge (38% width per ray) with subtle outer fade so circle stays crisp
                    float wedge = 1f - Mathf.SmoothStep(0.32f, 0.36f, Mathf.Abs(local - 0.5f) * 2f);
                    float radialFade = 1f - Mathf.SmoothStep(0.72f, 0.99f, dist);
                    Color32 baseCol = (idx % 2 == 0) ? rayA : rayB;
                    byte a = (byte)Mathf.RoundToInt(baseCol.a * wedge * radialFade);
                    pixels[y * SunburstTexSize + x] = new Color32(baseCol.r, baseCol.g, baseCol.b, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        private void CaptureRestPositions()
        {
            if (restPosCaptured)
                return;
            if (copyWrapRect != null) copyRestPos = copyWrapRect.anchoredPosition;
            if (ctaWrapRect != null) ctaRestPos = ctaWrapRect.anchoredPosition;
            restPosCaptured = true;
        }

        private void RebuildLayout()
        {
            if (root == null || !root.activeInHierarchy) return;
            Canvas.ForceUpdateCanvases();
            if (root.transform is RectTransform rt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            if (cardRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
        }

        private void AddAnim(Coroutine c)
        {
            if (c != null) anims.Add(c);
        }

        private void StopAllAnims()
        {
            for (int i = 0; i < anims.Count; i++)
            {
                if (anims[i] != null)
                    StopCoroutine(anims[i]);
            }
            anims.Clear();
        }
    }
}
```

---

## Step 6.5 — Create `PlantARDevShortcuts.cs` (One-Keypress Popups & Effects)

Create `Assets/Scripts/PlantGrowth/UI/Core/PlantARDevShortcuts.cs` and paste the complete script. It is compiled **strictly** inside `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, so zero debug code ships in production Release APKs:

| Key | Action (Play Mode Only) | What It Lets You Test Immediately |
| :---: | :--- | :--- |
| **`F1`** | Show & log hotkey cheat-sheet | Toast + Console listing of all shortcuts |
| **`F2`** | **Quiz Perfect Run → Summary + `2.35s` Celebration** | Runs 3-star cascade, score roll, ticks, and automatic Quiz Mastery Celebration modal |
| **`F3`** | **Quiz Out-of-Lives** | Runs 3 arched cracked hearts wobble + descending chime sequence |
| **`F4`** | **Quiz Exit Confirm Popup** | Opens Active Quiz (`Playing`) and triggers destructive `"Leave Quiz Session?"` dialog |
| **`F5`** | **All 5 Parts Explored Celebration** | Marks all 5 parts discovered and fires the `5/5 Parts` Celebration modal + fanfare |
| **`F6`** | **Gallery Complete (`6/6`) Celebration** | Seeds all 6 conditions and fires the `6/6 Gallery Complete` Celebration modal |
| **`F7`** | **Cycle Blocking System Popups** | `PermissionRequest → PermissionDenied → Unsupported → AppExited → None` |
| **`F8`** | **Toggle Non-Blocking `TrackingLost`** | Verifies banner dims `PlaybackAndSaveCard` to `0.40` with **zero scrim** |
| **`F9`** | **All Milestones Mastered (`100%` Progress)** | Fills all 3 pillars, rises Liquid Trophy, and fires Celebration modal |
| **`F10`** | **Sample Destructive `ConfirmDialog`** | Opens `"Reset All Progress?"` confirmation dialog |
| **`Shift + F10`** | **Instant Hard Reset to `0%`** | Clears all saved conditions, parts, and quiz history (no popup) |
| **`F11`** | **Jump Active AR Plant to Day 5** | Makes the Save shutter ready immediately to test Snap-to-Gallery flash & fly-in |

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine.InputSystem;
#endif

namespace PlantGrowth.UI
{
    /// <summary>
    /// Play-Mode developer keyboard shortcuts (F1–F11) for jumping straight to slow-to-reach
    /// popups, celebrations, confirmation dialogs, and system states. Compiled out of Release builds.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlantARDevShortcuts : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private QuizScreenView quizView;
        [SerializeField] private ProgressScreenView progressView;

        public void Wire(PlantARHudCoordinator hudCoordinator, QuizScreenView quiz, ProgressScreenView progress)
        {
            coordinator = hudCoordinator;
            quizView = quiz;
            progressView = progress;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static readonly SystemSubState[] BlockingCycle =
        {
            SystemSubState.PermissionRequest,
            SystemSubState.PermissionDenied,
            SystemSubState.Unsupported,
            SystemSubState.AppExited,
            SystemSubState.None
        };

        private int systemCycleIndex;

        private void Awake()
        {
            if (coordinator == null)
                coordinator = GetComponent<PlantARHudCoordinator>() ?? FindAnyObjectByType<PlantARHudCoordinator>(FindObjectsInactive.Include);
            if (quizView == null)
                quizView = GetComponentInChildren<QuizScreenView>(true) ?? FindAnyObjectByType<QuizScreenView>(FindObjectsInactive.Include);
            if (progressView == null)
                progressView = GetComponentInChildren<ProgressScreenView>(true) ?? FindAnyObjectByType<ProgressScreenView>(FindObjectsInactive.Include);
        }

        private void Update()
        {
            if (!Application.isPlaying || coordinator == null)
                return;

            Keyboard kb = Keyboard.current;
            if (kb == null)
                return;

            bool shift = (kb.leftShiftKey != null && kb.leftShiftKey.isPressed) ||
                         (kb.rightShiftKey != null && kb.rightShiftKey.isPressed);

            if (kb.f1Key.wasPressedThisFrame)
                PrintHelp();
            else if (kb.f2Key.wasPressedThisFrame)
                quizView?.TriggerDebugPerfectQuizSummary();
            else if (kb.f3Key.wasPressedThisFrame)
                quizView?.TriggerDebugOutOfLives();
            else if (kb.f4Key.wasPressedThisFrame)
                quizView?.TriggerDebugExitConfirm();
            else if (kb.f5Key.wasPressedThisFrame)
                TriggerAllPartsCelebration();
            else if (kb.f6Key.wasPressedThisFrame)
                TriggerGalleryCompleteCelebration();
            else if (kb.f7Key.wasPressedThisFrame)
                CycleBlockingSystemState();
            else if (kb.f8Key.wasPressedThisFrame)
                ToggleTrackingLost();
            else if (kb.f9Key.wasPressedThisFrame)
                progressView?.TriggerDebugAllMilestonesAchieved();
            else if (kb.f10Key.wasPressedThisFrame)
            {
                if (shift) HardResetAllProgress();
                else OpenSampleConfirmDialog();
            }
            else if (kb.f11Key.wasPressedThisFrame)
                JumpActivePlantToDay5();
        }

        private void PrintHelp()
        {
            const string msg =
                "[Dev Shortcuts]\n" +
                "  F1: Help cheat-sheet\n" +
                "  F2: Quiz Perfect Summary -> 2.35s Mastery Celebration\n" +
                "  F3: Quiz Out-of-Lives sequence\n" +
                "  F4: Quiz Playing -> Exit Confirm Dialog\n" +
                "  F5: All 5 Parts Explored Celebration\n" +
                "  F6: Gallery Complete (6/6) Celebration\n" +
                "  F7: Cycle System Modals (PermReq -> Denied -> Unsupported -> AppExited -> None)\n" +
                "  F8: Toggle non-blocking TrackingLost banner\n" +
                "  F9: Progress 100% All Milestones Celebration\n" +
                "  F10: Open Sample ConfirmDialog  |  Shift+F10: Hard reset to 0%\n" +
                "  F11: Jump active AR plant to Day 5 (Save-ready)";
            Debug.Log(msg);
            coordinator.ShowToast("Dev hotkeys logged to Console (F1–F11)");
        }

        private void TriggerAllPartsCelebration()
        {
            if (coordinator.Progress != null)
            {
                string[] ids = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
                foreach (string id in ids)
                    coordinator.Progress.MarkPartExplored(id, out _, out _);
            }
            coordinator.TriggerCelebration(
                coordinator.Text.celebrations.allPartsTitle,
                coordinator.Text.celebrations.allPartsSubtitle,
                coordinator.Text.celebrations.awesomeBtn,
                coordinator.Theme != null ? coordinator.Theme.iconTrophyHero : null);
        }

        private void TriggerGalleryCompleteCelebration()
        {
            if (coordinator.ResultsManager != null)
            {
                UITheme theme = coordinator.Theme;
                Color32 moss = theme != null ? theme.moss : new Color32(74, 124, 56, 255);
                Color32 pale = theme != null ? theme.leafPale : new Color32(244, 232, 171, 255);
                coordinator.ResultsManager.RestoreResults(new List<ExperimentResult>
                {
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, moss, "Thriving sprout."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, pale, "Etiolated shoot."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed."),
                    ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed.")
                });
                coordinator.Progress?.SyncSavedResults(coordinator.ResultsManager.Results);
            }
            coordinator.TriggerGalleryCompleteCelebration();
        }

        private void CycleBlockingSystemState()
        {
            SystemSubState next = BlockingCycle[systemCycleIndex];
            systemCycleIndex = (systemCycleIndex + 1) % BlockingCycle.Length;
            coordinator.SetSystemState(next);
            Debug.Log($"[Dev Shortcuts] SystemState -> {next}");
        }

        private void ToggleTrackingLost()
        {
            SystemSubState next = coordinator.SystemState == SystemSubState.TrackingLost
                ? SystemSubState.None
                : SystemSubState.TrackingLost;
            coordinator.SetSystemState(next);
            coordinator.ShowToast($"TrackingLost: {(next == SystemSubState.TrackingLost ? "ON (non-blocking)" : "OFF")}");
        }

        private void OpenSampleConfirmDialog()
        {
            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            coordinator.RequestConfirmation(new ConfirmDialogRequest
            {
                Title = UITextCatalog.SafeFormat(d.resetPillarTitleFormat, d.resetAllLabel),
                Body = d.resetBody,
                ConfirmLabel = d.resetConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () => coordinator.ResetProgressPillar(ProgressPillar.All)
            });
        }

        private void HardResetAllProgress()
        {
            coordinator.ResetProgressPillar(ProgressPillar.All);
            coordinator.SetSystemState(SystemSubState.None);
            coordinator.ShowToast("[DEV] All progress reset to 0%");
        }

        private void JumpActivePlantToDay5()
        {
            PlantGrowthController plant = coordinator.CurrentSnapshot.ActivePlant;
            if (plant == null)
            {
                coordinator.ShowToast("[DEV] No active AR plant tracking yet");
                return;
            }
            plant.Pause();
            plant.SetObservationProgress(1f);
            coordinator.ShowToast("[DEV] Jumped plant to Day 5 (Save ready)");
        }
#endif
    }
}
```

---

## Step 6.6 — Create `BuildPhase6SystemModals.cs` (15-Layer Canvas & Automated Gate)

Create `Assets/Scripts/Editor/PlantGrowthUI/Builders/BuildPhase6SystemModals.cs` and paste the complete script:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PlantGrowth;
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Builds modular Phase 6 prefabs (Screen_SystemModalLayer, Screen_ConfirmDialog, Screen_CelebrationModal),
/// reassembles PlantARHudCanvas.prefab in exact 15-layer SafeArea z-order preserving all Phase 2–5 bindings,
/// mounts PlantARDevShortcuts, re-wires AR_BeanTracking.unity cleanly (startup: ScanOverlay only),
/// and executes the automated 6-capture Phase 6 Verification Gate.
/// </summary>
public static class BuildPhase6SystemModals
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 6 - Build and Verify Gate")]
    public static void BuildAndVerifyPhase6()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 6 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");

        // Require all 12 Phase 2–5 modular prefabs.
        GameObject scanPrefab = RequirePrefab(ScreensFolder + "/Screen_ScanOverlay.prefab");
        GameObject hotspotPrefab = RequirePrefab(ScreensFolder + "/Screen_HotspotLayer.prefab");
        GameObject activePrefab = RequirePrefab(ScreensFolder + "/Screen_ActiveARHud.prefab");
        GameObject partsPrefab = RequirePrefab(ScreensFolder + "/Screen_PartsSheet.prefab");
        GameObject condPrefab = RequirePrefab(ScreensFolder + "/Screen_ConditionsSheet.prefab");
        GameObject galleryPrefab = RequirePrefab(ScreensFolder + "/Screen_Gallery.prefab");
        GameObject quizPrefab = RequirePrefab(ScreensFolder + "/Screen_Quiz.prefab");
        GameObject progressPrefab = RequirePrefab(ScreensFolder + "/Screen_Progress.prefab");
        GameObject tabPrefab = RequirePrefab(ScreensFolder + "/Widget_BottomTabBar.prefab");
        GameObject comparePrefab = RequirePrefab(ScreensFolder + "/Screen_Comparison.prefab");
        GameObject helpPrefab = RequirePrefab(ScreensFolder + "/Screen_Help.prefab");
        GameObject toastPrefab = RequirePrefab(ScreensFolder + "/Widget_ToastOverlay.prefab");

        theme.ApplyScaleConfig(scale);

        // 1. Author standalone Phase 6 modular prefabs inside a clean temporary stage canvas.
        GameObject tempCanvas = CreateRootCanvasShell("TempPhase6Stage", theme, text, scale, sounds,
            out Transform safe, out PlantARHudCoordinator coord, out _, out _, out _, out _);
        try
        {
            GameObject systemPrefab = SaveModulePrefab(BuildSystemModalLayer(safe, coord, theme, scale), ScreensFolder + "/Screen_SystemModalLayer.prefab");
            GameObject confirmPrefab = SaveModulePrefab(BuildConfirmDialog(safe, coord, theme, scale), ScreensFolder + "/Screen_ConfirmDialog.prefab");
            GameObject celPrefab = SaveModulePrefab(BuildCelebrationModal(safe, coord, theme, scale), ScreensFolder + "/Screen_CelebrationModal.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Reassemble PlantARHudCanvas.prefab in exact 15-layer z-order inside SafeArea:
            // ScanOverlay -> HotspotLayer -> ActiveARHud -> PartsSheet -> ConditionsSheet -> Gallery
            // -> Quiz -> Progress -> BottomTabBar -> Comparison -> Help
            // -> SystemModalLayer -> ConfirmDialog -> CelebrationModal -> ToastOverlay
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds,
                out Transform hudSafe, out PlantARHudCoordinator hudCoord, out UIAudioPlayer hudAudio,
                out OutsideTapDismissController hudDismiss, out PlantARViewportController hudViewport,
                out PlantARDevShortcuts hudShortcuts);
            try
            {
                WireRootHudFromModules(
                    hudSafe,
                    scanPrefab, hotspotPrefab, activePrefab, partsPrefab, condPrefab,
                    galleryPrefab, quizPrefab, progressPrefab, tabPrefab, comparePrefab, helpPrefab,
                    systemPrefab, confirmPrefab, celPrefab, toastPrefab,
                    hudCoord, hudAudio, hudDismiss, hudViewport, hudShortcuts);
                PrefabUtility.SaveAsPrefabAsset(hudCanvas, RootCanvasPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(hudCanvas);
            }
        }
        finally
        {
            Object.DestroyImmediate(tempCanvas);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // 3. Re-wire AR_BeanTracking.unity cleanly (startup state: ScanOverlay only).
        WireIntoScene(theme, text, scale, sounds);

        // 4. Execute full Phase 6 Verification Gate (6 PNG captures + containment + raycast + scrim/Rule#4 checks).
        VerifyPhase6Instance(theme);
    }

    private static GameObject RequirePrefab(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(path)
        ?? throw new InvalidOperationException($"Missing required prefab at {path}. Run Phase 2–5 Gates first.");

    private static GameObject CreateRootCanvasShell(
        string name, UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds,
        out Transform safeTransform, out PlantARHudCoordinator coord, out UIAudioPlayer audioPlayer,
        out OutsideTapDismissController dismiss, out PlantARViewportController viewport,
        out PlantARDevShortcuts devShortcuts)
    {
        var canvasObj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster),
            typeof(ExperimentResultManager),
            typeof(PlayerProgressStore),
            typeof(AudioSource),
            typeof(UIAudioPlayer),
            typeof(PlantARHudCoordinator),
            typeof(PlantARViewportController),
            typeof(OutsideTapDismissController),
            typeof(PlantARDevShortcuts));

        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        var scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 2772f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        var audioSource = canvasObj.GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        coord = canvasObj.GetComponent<PlantARHudCoordinator>();
        var results = canvasObj.GetComponent<ExperimentResultManager>();
        var progress = canvasObj.GetComponent<PlayerProgressStore>();
        audioPlayer = canvasObj.GetComponent<UIAudioPlayer>();
        viewport = canvasObj.GetComponent<PlantARViewportController>();
        dismiss = canvasObj.GetComponent<OutsideTapDismissController>();
        devShortcuts = canvasObj.GetComponent<PlantARDevShortcuts>();

        coord.Wire(theme, text, null, results, audioPlayer, progress);
        coord.SetScaleConfig(scale);
        audioPlayer.Wire(audioSource, sounds);
        viewport.Wire(coord);

        GameObject safeObj = UIKitBuilder.CreateChild("SafeArea", canvasObj.transform, typeof(RectTransform), typeof(SafeArea));
        UIKitBuilder.StretchFull(safeObj.GetComponent<RectTransform>());
        var safeArea = safeObj.GetComponent<SafeArea>();
        safeArea.ReferenceOrientation = ScreenOrientation.Portrait;
        safeArea.Edges = SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Right | SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left;
        safeTransform = safeObj.transform;
        return canvasObj;
    }

    // =========================================================================
    // VIEW 15 — SYSTEM MODAL LAYER
    // =========================================================================
    private static GameObject BuildSystemModalLayer(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_SystemModalLayer", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<SystemModalLayerView>();

        GameObject overlay = CreateScrimRoot("OverlayRoot", host.transform, theme.modalScrim, out CanvasGroup scrimCg, out Image scrimImg);
        var overlayVlg = overlay.AddComponent<VerticalLayoutGroup>();
        overlayVlg.padding = new RectOffset(74, 74, 74, 74);
        overlayVlg.childAlignment = TextAnchor.MiddleCenter;
        overlayVlg.childControlWidth = true;
        overlayVlg.childControlHeight = true;
        overlayVlg.childForceExpandWidth = true;
        overlayVlg.childForceExpandHeight = false;

        // 1. Permission Request Card
        GameObject permCard = BuildModalCard(overlay.transform, "PermissionRequestCard", theme, theme.ivory, theme.taupe, theme.taupe,
            out RectTransform permFace, out RectTransform permRect, out CanvasGroup permCg);
        HorizontalLayoutGroup permIconRow = UIKitBuilder.CreateHRow("IconRow", permFace, 0f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("CameraIcon", permIconRow.transform, theme.iconCamera, theme.chestnut, 92f);
        TMP_Text permTitle = UIKitBuilder.CreateLabel("Title", permFace, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "Camera Permission Required", true, scale, theme);
        TMP_Text permBody = UIKitBuilder.CreateLabel("Body", permFace, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "PlantGrowth AR needs camera access to detect the mung bean marker card and project the 3D seedling.", true, scale, theme);
        HorizontalLayoutGroup permBtns = UIKitBuilder.CreateHRow("Buttons", permFace, 24f, TextAnchor.MiddleCenter, expandW: true);
        UIButtonVisual dontAllowBtn = UIKitBuilder.CreateStickerButton("DontAllowBtn", permBtns.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "DON'T ALLOW", null, 200f, 144f, theme.taupe);
        dontAllowBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        dontAllowBtn.Label.fontStyle = FontStyles.UpperCase;
        UIButtonVisual allowBtn = UIKitBuilder.CreateStickerButton("AllowBtn", permBtns.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "ALLOW", null, 200f, 144f, theme.chestnut);
        allowBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        allowBtn.Label.fontStyle = FontStyles.UpperCase;

        // 2. Permission Denied Card
        GameObject deniedCard = BuildModalCard(overlay.transform, "PermissionDeniedCard", theme, theme.ivory, theme.taupe, theme.taupe,
            out RectTransform deniedFace, out RectTransform deniedRect, out CanvasGroup deniedCg);
        HorizontalLayoutGroup denIconRow = UIKitBuilder.CreateHRow("IconRow", deniedFace, 0f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("WarnIcon", denIconRow.transform, theme.iconWarning, theme.brickRed, 92f);
        TMP_Text deniedTitle = UIKitBuilder.CreateLabel("Title", deniedFace, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "Camera Access Denied", true, scale, theme);
        TMP_Text deniedBody = UIKitBuilder.CreateLabel("Body", deniedFace, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "To use AR, open Settings → Apps → PlantGrowth AR → Permissions → Camera → Allow while using the app.", true, scale, theme);
        UIButtonVisual deniedBtn = UIKitBuilder.CreateStickerButton("UnderstandBtn", deniedFace, theme, scale, theme.brickRed, theme.brickDark, Color.white, "I UNDERSTAND", null, 320f, 144f, theme.brickRed);
        deniedBtn.Label.fontStyle = FontStyles.UpperCase;

        // 3. AR Unsupported Card
        GameObject unsupCard = BuildModalCard(overlay.transform, "ARUnsupportedCard", theme, theme.ivory, theme.taupe, theme.taupe,
            out RectTransform unsupFace, out RectTransform unsupRect, out CanvasGroup unsupCg);
        HorizontalLayoutGroup unsIconRow = UIKitBuilder.CreateHRow("IconRow", unsupFace, 0f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("WarnIcon", unsIconRow.transform, theme.iconWarning, theme.honeyDark, 92f);
        TMP_Text unsupTitle = UIKitBuilder.CreateLabel("Title", unsupFace, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "AR Not Supported", true, scale, theme);
        TMP_Text unsupBody = UIKitBuilder.CreateLabel("Body", unsupFace, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "This device does not support ARCore camera tracking required for PlantGrowth AR.", true, scale, theme);
        UIButtonVisual unsupBtn = UIKitBuilder.CreateStickerButton("UnderstandBtn", unsupFace, theme, scale, theme.brickRed, theme.brickDark, Color.white, "I UNDERSTAND", null, 320f, 144f, theme.brickRed);
        unsupBtn.Label.fontStyle = FontStyles.UpperCase;

        // 4. Fullscreen Dark Roast App Exited Screen (ignores overlay VLG so it fills 100%)
        GameObject exited = UIKitBuilder.CreateChild("AppExitedScreen", overlay.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(LayoutElement));
        exited.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(exited.GetComponent<RectTransform>());
        var exBg = exited.GetComponent<Image>();
        exBg.color = theme.darkRoast;
        exBg.raycastTarget = true;

        var exVlg = exited.AddComponent<VerticalLayoutGroup>();
        exVlg.padding = new RectOffset(96, 96, 96, 96);
        exVlg.spacing = 36f;
        exVlg.childAlignment = TextAnchor.MiddleCenter;
        exVlg.childControlWidth = true;
        exVlg.childControlHeight = true;
        exVlg.childForceExpandWidth = true;
        exVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup exIconRow = UIKitBuilder.CreateHRow("IconRow", exited.transform, 0f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("WarnIcon", exIconRow.transform, theme.iconWarning, theme.honeyGold, 112f);
        TMP_Text exTitle = UIKitBuilder.CreateLabel("Title", exited.transform, theme.fontDisplay, theme.titleSize, theme.ivory, TextAlignmentOptions.Center, "App Closed", true, scale, theme);
        TMP_Text exBody = UIKitBuilder.CreateLabel("Body", exited.transform, theme.fontRegular, theme.bodySize, theme.sandWash, TextAlignmentOptions.Center, "Camera permission is required to run PlantGrowth AR.", true, scale, theme);

        HorizontalLayoutGroup exBtnRow = UIKitBuilder.CreateHRow("ReopenRow", exited.transform, 0f, TextAnchor.MiddleCenter, controlW: true, controlH: true, expandW: false, expandH: false);
        UIButtonVisual reopenBtn = UIKitBuilder.CreateStickerButton("ReopenBtn", exBtnRow.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "REOPEN", null, 360f, 148f, theme.chestnut);
        reopenBtn.FaceRect.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(64, 64, 8, 8);
        reopenBtn.Label.fontStyle = FontStyles.UpperCase;
        reopenBtn.SetAutoFitWidth(true, 360f);

        permCard.SetActive(false);
        deniedCard.SetActive(false);
        unsupCard.SetActive(false);
        exited.SetActive(false);
        overlay.SetActive(false);

        view.WireCore(coord, overlay, scrimCg, scrimImg);
        view.WirePermissionCard(permCard, permRect, permCg, permTitle, permBody, allowBtn, dontAllowBtn);
        view.WireDeniedCard(deniedCard, deniedRect, deniedCg, deniedTitle, deniedBody, deniedBtn);
        view.WireUnsupportedCard(unsupCard, unsupRect, unsupCg, unsupTitle, unsupBody, unsupBtn);
        view.WireAppExitedScreen(exited, exited.GetComponent<CanvasGroup>(), exTitle, exBody, reopenBtn);
        return host;
    }

    // =========================================================================
    // VIEW 16a — CONFIRM DIALOG
    // =========================================================================
    private static GameObject BuildConfirmDialog(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_ConfirmDialog", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ConfirmDialogView>();

        GameObject overlay = CreateScrimRoot("OverlayRoot", host.transform, theme.modalScrim, out CanvasGroup scrimCg, out Image scrimImg);
        var overlayVlg = overlay.AddComponent<VerticalLayoutGroup>();
        overlayVlg.padding = new RectOffset(74, 74, 74, 74);
        overlayVlg.childAlignment = TextAnchor.MiddleCenter;
        overlayVlg.childControlWidth = true;
        overlayVlg.childControlHeight = true;
        overlayVlg.childForceExpandWidth = true;
        overlayVlg.childForceExpandHeight = false;

        GameObject card = BuildModalCard(overlay.transform, "ConfirmCard", theme, theme.ivory, theme.taupe, theme.taupe,
            out RectTransform face, out RectTransform cardRect, out CanvasGroup cardCg);

        TMP_Text title = UIKitBuilder.CreateLabel("Title", face, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "Confirm Action?", true, scale, theme);
        TMP_Text body = UIKitBuilder.CreateLabel("Body", face, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "This action cannot be undone.", true, scale, theme);

        HorizontalLayoutGroup btns = UIKitBuilder.CreateHRow("Buttons", face, 24f, TextAnchor.MiddleCenter, expandW: true);
        UIButtonVisual cancelBtn = UIKitBuilder.CreateStickerButton("CancelBtn", btns.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "CANCEL", null, 200f, 144f, theme.taupe);
        cancelBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        cancelBtn.Label.fontStyle = FontStyles.UpperCase;

        UIButtonVisual confirmBtn = UIKitBuilder.CreateStickerButton("ConfirmBtn", btns.transform, theme, scale, theme.brickRed, theme.brickDark, Color.white, "CONFIRM", null, 200f, 144f, theme.brickRed);
        confirmBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        confirmBtn.Label.fontStyle = FontStyles.UpperCase;

        overlay.SetActive(false);
        view.Wire(coord, overlay, scrimCg, scrimImg, cardRect, cardCg, title, body, cancelBtn, confirmBtn);
        return host;
    }

    // =========================================================================
    // VIEW 16b — CELEBRATION MODAL
    // =========================================================================
    private static GameObject BuildCelebrationModal(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_CelebrationModal", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<CelebrationModalView>();

        Color32 celScrim = new(38, 24, 15, 184); // #26180F @ 72%
        GameObject overlay = CreateScrimRoot("OverlayRoot", host.transform, celScrim, out CanvasGroup scrimCg, out Image scrimImg);
        var overlayVlg = overlay.AddComponent<VerticalLayoutGroup>();
        overlayVlg.padding = new RectOffset(74, 74, 74, 74);
        overlayVlg.childAlignment = TextAnchor.MiddleCenter;
        overlayVlg.childControlWidth = true;
        overlayVlg.childControlHeight = true;
        overlayVlg.childForceExpandWidth = true;
        overlayVlg.childForceExpandHeight = false;

        GameObject card = BuildModalCard(overlay.transform, "CelebrationCard", theme, theme.ivory, theme.walnut, theme.chestnut,
            out RectTransform face, out RectTransform cardRect, out CanvasGroup cardCg, padV: 64);
        face.GetComponent<VerticalLayoutGroup>().spacing = 36f;

        // 354×354 uPx FX Stage (Sunburst, Shockwave Ring, 12 Confetti, Gold Medallion, 2 Sparkles)
        GameObject stageWrap = UIKitBuilder.CreateChild("FxStageWrap", face, typeof(RectTransform), typeof(LayoutElement));
        var swLe = stageWrap.GetComponent<LayoutElement>();
        swLe.minHeight = swLe.preferredHeight = 354f;

        GameObject stage = UIKitBuilder.CreateChild("FxStage", stageWrap.transform, typeof(RectTransform));
        var stRect = stage.GetComponent<RectTransform>();
        stRect.anchorMin = stRect.anchorMax = new Vector2(0.5f, 0.5f);
        stRect.pivot = new Vector2(0.5f, 0.5f);
        stRect.sizeDelta = new Vector2(354f, 354f);

        // 1. Rotating 8-ray sunburst
        GameObject raysObj = UIKitBuilder.CreateChild("SunburstRays", stage.transform, typeof(RawImage));
        var raysRect = raysObj.GetComponent<RectTransform>();
        raysRect.anchorMin = raysRect.anchorMax = new Vector2(0.5f, 0.5f);
        raysRect.sizeDelta = new Vector2(460f, 460f);
        var raysRaw = raysObj.GetComponent<RawImage>();
        raysRaw.raycastTarget = false;

        // 2. Shockwave ring burst
        GameObject ringObj = UIKitBuilder.CreateChild("RingBurst", stage.transform, typeof(Image));
        var ringRect = ringObj.GetComponent<RectTransform>();
        ringRect.anchorMin = ringRect.anchorMax = new Vector2(0.5f, 0.5f);
        ringRect.sizeDelta = new Vector2(280f, 280f);
        var ringImg = ringObj.GetComponent<Image>();
        ringImg.sprite = theme.circleRingSprite;
        ringImg.preserveAspect = true;
        ringImg.color = new Color(theme.starGold.r / 255f, theme.starGold.g / 255f, theme.starGold.b / 255f, 0f);
        ringImg.raycastTarget = false;

        // 3. 12 deterministic Earth/Botanical confetti chips
        Color32[] palette = { theme.starGold, theme.moss, theme.chestnut, theme.sienna, theme.slateBlue, theme.caramel };
        var confettiRects = new RectTransform[CelebrationModalView.ConfettiCount];
        var confettiGroups = new CanvasGroup[CelebrationModalView.ConfettiCount];
        for (int i = 0; i < CelebrationModalView.ConfettiCount; i++)
        {
            GameObject chip = UIKitBuilder.CreateChild($"Confetti_{i}", stage.transform, typeof(Image), typeof(CanvasGroup));
            var cRect = chip.GetComponent<RectTransform>();
            cRect.anchorMin = cRect.anchorMax = new Vector2(0.5f, 0.5f);
            cRect.sizeDelta = (i % 3 == 0) ? new Vector2(24f, 24f) : new Vector2(30f, 16f);
            var cImg = chip.GetComponent<Image>();
            cImg.sprite = (i % 3 == 0) ? theme.circleSprite : theme.pillSprite;
            cImg.preserveAspect = true;
            cImg.color = palette[i % palette.Length];
            cImg.raycastTarget = false;

            confettiRects[i] = cRect;
            confettiGroups[i] = chip.GetComponent<CanvasGroup>();
            confettiGroups[i].alpha = 0f;
        }

        // 4. Twisting 236×236 gold medallion
        GameObject medObj = UIKitBuilder.CreateChild("Medallion", stage.transform, typeof(RectTransform), typeof(CanvasGroup));
        var medRect = medObj.GetComponent<RectTransform>();
        medRect.anchorMin = medRect.anchorMax = new Vector2(0.5f, 0.5f);
        medRect.sizeDelta = new Vector2(236f, 236f);
        var medCg = medObj.GetComponent<CanvasGroup>();

        GameObject medLip = UIKitBuilder.CreateChild("Lip", medObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(medLip.GetComponent<RectTransform>(), 0f, -12f, 0f, 12f);
        var mlImg = medLip.GetComponent<Image>();
        mlImg.sprite = theme.circleSprite; mlImg.preserveAspect = true; mlImg.color = theme.starStroke; mlImg.raycastTarget = false;

        GameObject medFace = UIKitBuilder.CreateChild("Face", medObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(medFace.GetComponent<RectTransform>());
        var mfImg = medFace.GetComponent<Image>();
        mfImg.sprite = theme.circleSprite; mfImg.preserveAspect = true; mfImg.color = theme.honeyTint; mfImg.raycastTarget = false;

        GameObject medRing = UIKitBuilder.CreateChild("Border", medObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(medRing.GetComponent<RectTransform>());
        var mrImg = medRing.GetComponent<Image>();
        mrImg.sprite = theme.circleRingSprite; mrImg.preserveAspect = true; mrImg.color = theme.honeyGold; mrImg.raycastTarget = false;

        // Baked multi-color trophy hero — keep Color.white!
        Image badgeIcon = UIKitBuilder.CreateIconGlyph("BadgeIcon", medObj.transform, theme.iconTrophyHero, Color.white, 136f);
        badgeIcon.rectTransform.anchorMin = badgeIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        badgeIcon.rectTransform.anchoredPosition = new Vector2(0f, 4f);

        // 5. Two twinkling corner sparkles
        var sparkleRects = new RectTransform[2];
        var sparkleGroups = new CanvasGroup[2];
        Vector2[] spPos = { new(-124f, 114f), new(128f, -92f) };
        float[] spSize = { 56f, 48f };
        for (int i = 0; i < 2; i++)
        {
            GameObject sp = UIKitBuilder.CreateChild($"Sparkle_{i}", stage.transform, typeof(Image), typeof(CanvasGroup));
            var spRect = sp.GetComponent<RectTransform>();
            spRect.anchorMin = spRect.anchorMax = new Vector2(0.5f, 0.5f);
            spRect.anchoredPosition = spPos[i];
            spRect.sizeDelta = new Vector2(spSize[i], spSize[i]);
            var spImg = sp.GetComponent<Image>();
            spImg.sprite = theme.iconSparkles;
            spImg.preserveAspect = true;
            spImg.color = theme.starGold;
            spImg.raycastTarget = false;

            sparkleRects[i] = spRect;
            sparkleGroups[i] = sp.GetComponent<CanvasGroup>();
        }

        // Copy block (wrapped for staggered fade-slide)
        GameObject copyWrap = UIKitBuilder.CreateVCol("CopyWrap", face, 14f, TextAnchor.MiddleCenter).gameObject;
        var copyCg = copyWrap.AddComponent<CanvasGroup>();
        TMP_Text title = UIKitBuilder.CreateLabel("Title", copyWrap.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Center, "Milestone Unlocked!", true, scale, theme);
        TMP_Text subtitle = UIKitBuilder.CreateLabel("Subtitle", copyWrap.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Badge Celebration dialog triggers at Quiz mastery, 5/5 Parts, or 6/6 Conditions.", true, scale, theme);

        // CTA wrap (wrapped for staggered fade-slide)
        GameObject ctaWrap = UIKitBuilder.CreateVCol("CtaWrap", face, 0f, TextAnchor.MiddleCenter).gameObject;
        var ctaCg = ctaWrap.AddComponent<CanvasGroup>();
        UIButtonVisual awesomeBtn = UIKitBuilder.CreateStickerButton("AwesomeBtn", ctaWrap.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "AWESOME!", null, 360f, 152f, theme.chestnut);
        awesomeBtn.Label.fontStyle = FontStyles.UpperCase;

        overlay.SetActive(false);

        view.WireCore(coord, overlay, scrimCg, scrimImg, cardRect, cardCg);
        view.WireFxStage(raysRaw, raysRect, ringRect, ringImg, medRect, medCg, badgeIcon, sparkleRects, sparkleGroups, confettiRects, confettiGroups);
        view.WireCopyAndCta(copyWrap.GetComponent<RectTransform>(), copyCg, title, subtitle, ctaWrap.GetComponent<RectTransform>(), ctaCg, awesomeBtn);
        return host;
    }

    private static GameObject CreateScrimRoot(string name, Transform parent, Color scrimColor, out CanvasGroup cg, out Image img)
    {
        GameObject obj = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(obj.GetComponent<RectTransform>());
        img = obj.GetComponent<Image>();
        img.color = scrimColor;
        img.raycastTarget = true; // Blocking scrim strictly intercepts clicks behind modal
        cg = obj.GetComponent<CanvasGroup>();
        return obj;
    }

    private static GameObject BuildModalCard(
        Transform parent, string name, UITheme theme, Color faceColor, Color lipColor, Color borderColor,
        out RectTransform faceRect, out RectTransform cardRect, out CanvasGroup cardGroup, int padV = 52)
    {
        GameObject card = UIKitBuilder.CreateStickerCard(name, parent, theme, faceColor, lipColor, borderColor, out faceRect, out _, 14f);
        card.AddComponent<LayoutElement>().flexibleHeight = 0f;
        cardRect = card.GetComponent<RectTransform>();
        cardGroup = card.AddComponent<CanvasGroup>();

        var vlg = faceRect.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(52, 52, padV, padV);
        vlg.spacing = 28f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        return card;
    }

    private static GameObject SaveModulePrefab(GameObject obj, string assetPath)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, assetPath);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    private static void WireRootHudFromModules(
        Transform safe,
        GameObject scanPrefab, GameObject hotspotPrefab, GameObject activePrefab,
        GameObject partsPrefab, GameObject condPrefab, GameObject galleryPrefab,
        GameObject quizPrefab, GameObject progressPrefab, GameObject tabPrefab,
        GameObject comparePrefab, GameObject helpPrefab,
        GameObject systemPrefab, GameObject confirmPrefab, GameObject celPrefab,
        GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio,
        OutsideTapDismissController dismiss, PlantARViewportController viewport,
        PlantARDevShortcuts devShortcuts)
    {
        // Exact 15-layer SafeArea sibling z-order:
        // SystemModalLayer, ConfirmDialog, and CelebrationModal sit ABOVE all screens & Help,
        // while ToastOverlay remains topmost so feedback toasts are always readable.
        GameObject scan = (GameObject)PrefabUtility.InstantiatePrefab(scanPrefab, safe);
        GameObject hotspot = (GameObject)PrefabUtility.InstantiatePrefab(hotspotPrefab, safe);
        GameObject active = (GameObject)PrefabUtility.InstantiatePrefab(activePrefab, safe);
        GameObject parts = (GameObject)PrefabUtility.InstantiatePrefab(partsPrefab, safe);
        GameObject cond = (GameObject)PrefabUtility.InstantiatePrefab(condPrefab, safe);
        GameObject gallery = (GameObject)PrefabUtility.InstantiatePrefab(galleryPrefab, safe);
        GameObject quiz = (GameObject)PrefabUtility.InstantiatePrefab(quizPrefab, safe);
        GameObject progress = (GameObject)PrefabUtility.InstantiatePrefab(progressPrefab, safe);
        GameObject tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, safe);
        GameObject compare = (GameObject)PrefabUtility.InstantiatePrefab(comparePrefab, safe);
        GameObject help = (GameObject)PrefabUtility.InstantiatePrefab(helpPrefab, safe);
        GameObject system = (GameObject)PrefabUtility.InstantiatePrefab(systemPrefab, safe);
        GameObject confirm = (GameObject)PrefabUtility.InstantiatePrefab(confirmPrefab, safe);
        GameObject cel = (GameObject)PrefabUtility.InstantiatePrefab(celPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        var partsFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/PartsFab") as RectTransform;
        var condFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/ConditionsFab") as RectTransform;
        var tabBarView = tab.GetComponent<BottomTabBarView>();
        var quizView = quiz.GetComponent<QuizScreenView>();
        var progressView = progress.GetComponent<ProgressScreenView>();

        BindField(scan.GetComponent<ScanOverlayView>(), "coordinator", coord);
        BindField(tabBarView, "coordinator", coord);
        BindField(help.GetComponent<HelpScreenView>(), "coordinator", coord);
        BindField(toast.GetComponent<ToastOverlayView>(), "coordinator", coord);

        hotspot.GetComponent<HotspotLayerView>().BindRuntimeServices(coord, viewport, dismiss);
        active.GetComponent<ActiveARHudView>().BindRuntimeCoordinator(coord);
        active.GetComponent<ZoomSliderDrawerView>().BindRuntimeServices(coord, dismiss);
        parts.GetComponent<PartsSheetView>().BindRuntimeServices(coord, dismiss, partsFabRect);
        cond.GetComponent<ConditionsSheetView>().BindRuntimeServices(coord, dismiss, condFabRect);
        gallery.GetComponent<GalleryScreenView>().BindRuntimeCoordinator(coord);
        compare.GetComponent<ComparisonScreenView>().BindRuntimeCoordinator(coord);
        quizView.BindRuntimeServices(coord, tabBarView);
        progressView.BindRuntimeCoordinator(coord);

        system.GetComponent<SystemModalLayerView>().BindRuntimeCoordinator(coord);
        confirm.GetComponent<ConfirmDialogView>().BindRuntimeCoordinator(coord);
        cel.GetComponent<CelebrationModalView>().BindRuntimeCoordinator(coord);
        devShortcuts?.Wire(coord, quizView, progressView);

        foreach (UIAccordionItem acc in help.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
        foreach (UIAccordionItem acc in active.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
        foreach (UIAccordionItem acc in parts.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
    }

    private static void BindField(Object target, string propertyName, Object value)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireIntoScene(UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        BeanImageTracker tracker = roots.SelectMany(r => r.GetComponentsInChildren<BeanImageTracker>(true)).Single();

        if (Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Length == 0)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        foreach (GameObject oldHud in roots.Where(r => r.GetComponent<PlantARHudCoordinator>() != null).ToArray())
            Object.DestroyImmediate(oldHud);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.name = "PlantARHudCanvas";

        var coord = instance.GetComponent<PlantARHudCoordinator>();
        var results = instance.GetComponent<ExperimentResultManager>();
        var progress = instance.GetComponent<PlayerProgressStore>();
        var audio = instance.GetComponent<UIAudioPlayer>();
        coord.Wire(theme, text, tracker, results, audio, progress);
        coord.SetScaleConfig(scale);
        audio.Wire(instance.GetComponent<AudioSource>(), sounds);

        EditorUtility.SetDirty(instance);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void VerifyPhase6Instance(UITheme theme)
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);

        try
        {
            var canvas = instance.GetComponent<Canvas>();
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var store = instance.GetComponent<PlayerProgressStore>();
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var sys = instance.GetComponentInChildren<SystemModalLayerView>(true);
            var confirm = instance.GetComponentInChildren<ConfirmDialogView>(true);
            var cel = instance.GetComponentInChildren<CelebrationModalView>(true);
            var quiz = instance.GetComponentInChildren<QuizScreenView>(true);
            var progress = instance.GetComponentInChildren<ProgressScreenView>(true);

            Invoke(store, "Awake");
            Invoke(coord, "Awake");
            Invoke(quiz, "Awake");
            Invoke(progress, "Awake");
            Invoke(sys, "Awake");
            Invoke(confirm, "Awake");
            Invoke(cel, "Awake");

            Invoke(coord, "OnEnable");
            Invoke(quiz, "OnEnable");
            Invoke(progress, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(sys, "OnEnable");
            Invoke(confirm, "OnEnable");
            Invoke(cel, "OnEnable");

            // Confirm clean startup state (only ScanOverlay visible, no modals open)
            if (sys.Root.activeSelf || confirm.Root.activeSelf || cel.Root.activeSelf)
                throw new InvalidOperationException("[Phase6] System/Confirm/Celebration overlays must start inactive.");

            // Rule #4 check: TrackingLost must NOT activate SystemModalLayer blocking scrim
            coord.SetSystemState(SystemSubState.TrackingLost);
            if (sys.Root.activeSelf)
                throw new InvalidOperationException("[Phase6 Rule#4] TrackingLost must NEVER activate SystemModalLayer blocking scrim!");
            coord.SetSystemState(SystemSubState.None);

            // Seed 1 result & open Progress behind modals to verify scrim interception
            results.RestoreResults(new List<ExperimentResult>
            {
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout", 35f, 56f, 100f, theme.moss, "Healthy.")
            });
            coord.SetActiveTab(AppTab.Progress);
            progress.RefreshView(animate: false);

            // ---- Check 1: Permission Request ----
            coord.SetSystemState(SystemSubState.PermissionRequest);
            UIValidationHarness.AssertButtonsRaycastable(canvas, sys.AllowButton, sys.DontAllowButton);
            AssertButtonBlocked(canvas, progress.ResetAllButton, sys.Root);
            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_system_permission_request.png", theme.parchment);

            // ---- Check 2: Permission Denied ----
            sys.DontAllowButton.onClick.Invoke();
            if (coord.SystemState != SystemSubState.PermissionDenied)
                throw new InvalidOperationException("[Phase6] Don't Allow must transition to PermissionDenied.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, sys.DeniedUnderstandButton);
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_system_permission_denied.png", theme.parchment);

            // ---- Check 3: AR Unsupported ----
            coord.SetSystemState(SystemSubState.Unsupported);
            UIValidationHarness.AssertButtonsRaycastable(canvas, sys.UnsupportedUnderstandButton);
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_system_ar_unsupported.png", theme.parchment);

            // ---- Check 4: App Exited ----
            sys.UnsupportedUnderstandButton.onClick.Invoke();
            if (coord.SystemState != SystemSubState.AppExited)
                throw new InvalidOperationException("[Phase6] I understand must transition to AppExited.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, sys.ReopenButton);
            string p4 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_system_app_exited.png", theme.darkRoast);

            // Reopen clears blocking system state
            sys.ReopenButton.onClick.Invoke();
            if (coord.SystemState != SystemSubState.None || sys.Root.activeSelf)
                throw new InvalidOperationException("[Phase6] Reopen must clear AppExited and hide SystemModalLayer.");

            // ---- Check 5: Global ConfirmDialog (callback execution + scrim interception) ----
            bool confirmed = false;
            coord.RequestConfirmation(new ConfirmDialogRequest
            {
                Title = coord.Text.quiz.exitTitle,
                Body = coord.Text.quiz.exitBody,
                ConfirmLabel = coord.Text.quiz.exitConfirm,
                CancelLabel = coord.Text.dialogs.cancel,
                IsDestructive = true,
                OnConfirm = () => confirmed = true
            });
            if (!confirm.IsOpen)
                throw new InvalidOperationException("[Phase6] ConfirmDialog did not open on RequestConfirmation.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, confirm.CancelButton, confirm.ConfirmButton);
            AssertButtonBlocked(canvas, progress.ResetAllButton, confirm.Root);
            string p5 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_modal_confirm_dialog.png", theme.parchment);

            confirm.ConfirmButton.onClick.Invoke();
            if (!confirmed || confirm.IsOpen)
                throw new InvalidOperationException("[Phase6] ConfirmDialog Confirm button must invoke OnConfirm and close.");

            // ---- Check 6: Global CelebrationModal ----
            cel.Show(new CelebrationRequest
            {
                Title = coord.Text.celebrations.quizMasteryTitle,
                Subtitle = UITextCatalog.SafeFormat(coord.Text.celebrations.quizMasterySubtitleFormat, QuizScreenView.GetTotalQuestionCount(), QuizScreenView.GetTotalQuestionCount(), "18s"),
                ButtonLabel = coord.Text.celebrations.awesomeBtn,
                BadgeIcon = theme.iconTrophyHero
            });
            if (!cel.IsOpen)
                throw new InvalidOperationException("[Phase6] CelebrationModal did not open.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, cel.AwesomeButton);
            string p6 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_modal_celebration.png", theme.parchment);

            cel.HideImmediate();

            Debug.Log($"[Phase6 Gate] PASS — 6 Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}\n  - {p4}\n  - {p5}\n  - {p6}");
            EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p1));
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    private static void AssertButtonBlocked(Canvas canvas, Button underlyingButton, GameObject expectedBlockerRoot)
    {
        if (underlyingButton == null || expectedBlockerRoot == null) return;

        GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
        EventSystem es = EventSystem.current ?? Object.FindAnyObjectByType<EventSystem>();
        GameObject tempEs = null;
        if (es == null)
        {
            tempEs = new GameObject("__TempVerifyES", typeof(EventSystem));
            es = tempEs.GetComponent<EventSystem>();
        }

        RenderMode prevMode = canvas.renderMode;
        Camera prevCam = canvas.worldCamera;
        float prevPlane = canvas.planeDistance;
        var camObj = new GameObject("__BlockCam", typeof(Camera));
        var cam = camObj.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camObj.transform.position = new Vector3(0f, 0f, -10f);
        var rt = new RenderTexture(1280, 2772, 24, RenderTextureFormat.ARGB32);

        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            var corners = new Vector3[4];
            ((RectTransform)underlyingButton.transform).GetWorldCorners(corners);
            Vector2 center = (corners[0] + corners[2]) * 0.5f;
            var pointer = new PointerEventData(es)
            {
                position = RectTransformUtility.WorldToScreenPoint(cam, center)
            };
            var hits = new List<RaycastResult>();
            raycaster.Raycast(pointer, hits);

            if (hits.Count == 0 || !hits[0].gameObject.transform.IsChildOf(expectedBlockerRoot.transform))
            {
                string hitName = hits.Count > 0 ? hits[0].gameObject.name : "<none>";
                throw new InvalidOperationException(
                    $"[Phase6 Scrim] Expected '{expectedBlockerRoot.name}' to block '{underlyingButton.name}', but hit '{hitName}'.");
            }
        }
        finally
        {
            cam.targetTexture = null;
            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCam;
            canvas.planeDistance = prevPlane;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camObj);
            if (tempEs != null) Object.DestroyImmediate(tempEs);
        }
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }
}
```

---

## Step 6.7 — Create `PlantGrowthUIViewPreviewMenu.cs` (Edit-Mode Preview Switcher)

Create `Assets/Scripts/Editor/PlantGrowthUI/PlantGrowthUIViewPreviewMenu.cs` and paste the complete script. This gives you a one-click **`PlantGrowth → UI → Preview View → ...`** menu in the Unity Editor to inspect any single screen or modal cleanly in Edit Mode, and always reset back to the clean `ScanOverlay` startup state before saving the scene:

```csharp
using System;
using System.Collections.Generic;
using System.Reflection;
using PlantGrowth;
using PlantGrowth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Edit-Mode screen preview switcher (PlantGrowth -> UI -> Preview View -> ...).
/// Always run "00 - Reset Startup (ScanOverlay)" before saving AR_BeanTracking.unity.
/// </summary>
public static class PlantGrowthUIViewPreviewMenu
{
    private const string MenuRoot = "PlantGrowth/UI/Preview View/";

    [MenuItem(MenuRoot + "00 - Reset Startup (ScanOverlay)", priority = 0)]
    public static void PreviewStartup() => RunPreview(canvas => ResetCanvasToStartup(canvas));

    [MenuItem(MenuRoot + "01 - Scan (Detecting)", priority = 10)]
    public static void PreviewScanDetecting() => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        canvas.GetComponentInChildren<ScanOverlayView>(true)?.SetDetectingState(true);
    });

    [MenuItem(MenuRoot + "06 - Gallery (Filled)", priority = 20)]
    public static void PreviewGallery() => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        SeedSampleResults(coord, count: 3);
        ResetCanvasToStartup(canvas);
        coord.OpenSheet(HudSheet.Gallery);
    });

    [MenuItem(MenuRoot + "07 - Comparison", priority = 21)]
    public static void PreviewComparison() => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        SeedSampleResults(coord, count: 2);
        ResetCanvasToStartup(canvas);
        var res = coord.ResultsManager.Results;
        coord.OpenComparison(res[0].Id, res[1].Id);
    });

    [MenuItem(MenuRoot + "08 - Quiz Confirm", priority = 30)]
    public static void PreviewQuizConfirm() => PreviewQuizStage(QuizStage.Confirm);

    [MenuItem(MenuRoot + "09 - Quiz Review", priority = 31)]
    public static void PreviewQuizReview() => PreviewQuizStage(QuizStage.Review);

    [MenuItem(MenuRoot + "10 - Quiz Playing", priority = 32)]
    public static void PreviewQuizPlaying() => PreviewQuizStage(QuizStage.Playing, answerCorrectly: false);

    [MenuItem(MenuRoot + "10b - Quiz Feedback (Correct)", priority = 33)]
    public static void PreviewQuizFeedback() => PreviewQuizStage(QuizStage.Playing, answerCorrectly: true);

    [MenuItem(MenuRoot + "11 - Quiz Out of Lives", priority = 34)]
    public static void PreviewQuizOutOfLives() => PreviewQuizStage(QuizStage.OutOfLives);

    [MenuItem(MenuRoot + "12 - Quiz Summary", priority = 35)]
    public static void PreviewQuizSummary() => PreviewQuizStage(QuizStage.Summary);

    [MenuItem(MenuRoot + "13 - Progress (0%)", priority = 40)]
    public static void PreviewProgress0() => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        coord.Progress?.ResetPillar(ProgressPillar.All, coord.ResultsManager);
        ResetCanvasToStartup(canvas);
        coord.SetActiveTab(AppTab.Progress);
        canvas.GetComponentInChildren<ProgressScreenView>(true)?.RefreshView(animate: false);
    });

    [MenuItem(MenuRoot + "13b - Progress (100%)", priority = 41)]
    public static void PreviewProgress100() => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        SeedSampleResults(coord, count: 6);
        string[] parts = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
        foreach (string id in parts) coord.Progress?.MarkPartExplored(id, out _, out _);
        int totalQ = QuizScreenView.GetTotalQuestionCount();
        coord.Progress?.RecordQuizCompletion(2270, totalQ, totalQ, 18, 3, true);
        ResetCanvasToStartup(canvas);
        coord.SetActiveTab(AppTab.Progress);
        canvas.GetComponentInChildren<ProgressScreenView>(true)?.RefreshView(animate: false);
    });

    [MenuItem(MenuRoot + "14 - Help Guide", priority = 50)]
    public static void PreviewHelp() => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        canvas.GetComponent<PlantARHudCoordinator>().OpenSheet(HudSheet.Help);
    });

    [MenuItem(MenuRoot + "15a - System Permission Request", priority = 60)]
    public static void PreviewPermRequest() => PreviewSystem(SystemSubState.PermissionRequest);

    [MenuItem(MenuRoot + "15b - System Permission Denied", priority = 61)]
    public static void PreviewPermDenied() => PreviewSystem(SystemSubState.PermissionDenied);

    [MenuItem(MenuRoot + "15c - System AR Unsupported", priority = 62)]
    public static void PreviewUnsupported() => PreviewSystem(SystemSubState.Unsupported);

    [MenuItem(MenuRoot + "15d - System App Exited", priority = 63)]
    public static void PreviewAppExited() => PreviewSystem(SystemSubState.AppExited);

    [MenuItem(MenuRoot + "16a - Confirm Dialog", priority = 70)]
    public static void PreviewConfirmDialog() => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        canvas.GetComponentInChildren<ConfirmDialogView>(true)?.Show(new ConfirmDialogRequest
        {
            Title = coord.Text.quiz.exitTitle,
            Body = coord.Text.quiz.exitBody,
            ConfirmLabel = coord.Text.quiz.exitConfirm,
            CancelLabel = coord.Text.dialogs.cancel,
            IsDestructive = true
        });
    });

    [MenuItem(MenuRoot + "16b - Celebration Modal", priority = 71)]
    public static void PreviewCelebrationModal() => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        canvas.GetComponentInChildren<CelebrationModalView>(true)?.Show(new CelebrationRequest
        {
            Title = coord.Text.celebrations.quizMasteryTitle,
            Subtitle = UITextCatalog.SafeFormat(
                coord.Text.celebrations.quizMasterySubtitleFormat,
                QuizScreenView.GetTotalQuestionCount(),
                QuizScreenView.GetTotalQuestionCount(),
                "18s"),
            ButtonLabel = coord.Text.celebrations.awesomeBtn,
            BadgeIcon = coord.Theme != null ? coord.Theme.iconTrophyHero : null
        });
    });

    public static void ResetCanvasToStartup(GameObject canvasObj)
    {
        if (canvasObj == null) return;
        var coord = canvasObj.GetComponent<PlantARHudCoordinator>();
        if (coord == null) return;

        // Ensure all view listeners are wired cleanly in Edit Mode without entering Play Mode
        Invoke(coord, "Awake");
        Invoke(coord, "OnEnable");
        foreach (MonoBehaviour mb in canvasObj.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null || mb == coord) continue;
            string ns = mb.GetType().Namespace ?? string.Empty;
            if (ns == "PlantGrowth.UI" && mb.GetType().Name.EndsWith("View"))
                Invoke(mb, "OnEnable");
        }

        canvasObj.GetComponentInChildren<ConfirmDialogView>(true)?.HideImmediate();
        canvasObj.GetComponentInChildren<CelebrationModalView>(true)?.HideImmediate();
        canvasObj.GetComponentInChildren<ToastOverlayView>(true)?.HideImmediate();
        canvasObj.GetComponentInChildren<ScanOverlayView>(true)?.SetDetectingState(false);

        coord.SetSystemState(SystemSubState.None);
        coord.CloseSheet();
        coord.SetActiveTab(AppTab.ARLab);

        var scanRoot = canvasObj.transform.Find("SafeArea/Screen_ScanOverlay/VisualRoot")?.gameObject
                    ?? canvasObj.transform.Find("SafeArea/Screen_ScanOverlay")?.gameObject;
        if (scanRoot != null) scanRoot.SetActive(true);
    }

    private static void PreviewQuizStage(QuizStage stage, bool answerCorrectly = false) => RunPreview(canvas =>
    {
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        SeedSampleResults(coord, count: 1);
        ResetCanvasToStartup(canvas);
        coord.SetActiveTab(AppTab.Quiz);
        canvas.GetComponentInChildren<QuizScreenView>(true)?.EnterStageForVerification(stage, answerCorrectly);
    });

    private static void PreviewSystem(SystemSubState state) => RunPreview(canvas =>
    {
        ResetCanvasToStartup(canvas);
        var coord = canvas.GetComponent<PlantARHudCoordinator>();
        coord.SetSystemState(state);
        canvas.GetComponentInChildren<SystemModalLayerView>(true)?.ShowStateForPreview(state);
    });

    private static void SeedSampleResults(PlantARHudCoordinator coord, int count)
    {
        if (coord?.ResultsManager == null) return;
        UITheme theme = coord.Theme;
        Color32 moss = theme != null ? theme.moss : new Color32(74, 124, 56, 255);
        Color32 pale = theme != null ? theme.leafPale : new Color32(244, 232, 171, 255);
        var all = new List<ExperimentResult>
        {
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, moss, "Thriving sprout."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, pale, "Etiolated shoot."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18f, 0f, null, null, "Stunted root."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed."),
            ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 10f, 5, 0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed.")
        };
        coord.ResultsManager.RestoreResults(all.GetRange(0, Mathf.Clamp(count, 0, all.Count)));
    }

    private static void RunPreview(Action<GameObject> action)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[Preview View] Switch to Edit Mode before using the preview switcher.");
            return;
        }

        PlantARHudCoordinator coord = Object.FindAnyObjectByType<PlantARHudCoordinator>(FindObjectsInactive.Include);
        if (coord == null)
        {
            Debug.LogError("[Preview View] No PlantARHudCanvas found in the open scene. Open AR_BeanTracking.unity first.");
            return;
        }

        action(coord.gameObject);
        Canvas.ForceUpdateCanvases();
        EditorSceneManager.MarkSceneDirty(coord.gameObject.scene);
        SceneView.RepaintAll();
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }
}
```

---

## Step 6.8 — Run Phase 6 Verification Gate, Preview Switcher & Live Play Mode Smoke Test

### 1. Automated Verification Gate (Edit Mode)
1. Wait for Unity to finish compiling (**0** errors in Console).
2. Click **`PlantGrowth → UI → Phase 6 - Build and Verify Gate`**.
3. Confirm Console prints **`[Phase6 Gate] PASS`** and inspect all **6** `1280×2772` PNGs in `Tools/VerificationCaptures/` side-by-side with `plant_growth_design_system_preview.html`:
   - **`phase6_system_permission_request.png`:** Dark blocking scrim (`#26180F @ 68%`), content-fitted Ivory card (`taupe` border & lip), camera icon, `"Camera Permission Required"`, equal-width `DON'T ALLOW` (secondary) & `ALLOW` (Chestnut primary).
   - **`phase6_system_permission_denied.png`:** Blocking scrim, content-fitted Ivory card, red warning icon, `"Camera Access Denied"`, Settings guidance copy, Brick Red `I UNDERSTAND` button.
   - **`phase6_system_ar_unsupported.png`:** Blocking scrim, content-fitted Ivory card, honey-dark warning icon, `"AR Not Supported"`, Brick Red `I UNDERSTAND` button.
   - **`phase6_system_app_exited.png`:** Fullscreen Dark Roast (`#26180F`) background, gold warning icon, Ivory `"App Closed"`, Sand Wash subtitle, content-fitted Chestnut `REOPEN` button.
   - **`phase6_modal_confirm_dialog.png`:** Blocking scrim, content-fitted Ivory card (`taupe` border & lip), `"Leave Quiz Session?"`, `"Your current quiz progress will be lost."`, equal-width `CANCEL` & Brick Red `EXIT QUIZ`.
   - **`phase6_modal_celebration.png`:** Deeper scrim (`#26180F @ 72%`), content-fitted Ivory card (`chestnut` border, `walnut` lip), rotating 8-ray sunburst, shockwave ring, 12 scattered Earth/Botanical confetti chips, gold medallion with un-tinted `iconTrophyHero`, 2 corner sparkles, `"Quiz Mastery Badge!"`, and Chestnut `AWESOME!` button.

### 2. Editor Preview Switcher Check
1. Test `PlantGrowth → UI → Preview View → 16b - Celebration Modal` and `15a - System Permission Request` in Edit Mode.
2. Always click **`PlantGrowth → UI → Preview View → 00 - Reset Startup (ScanOverlay)`**, then **Save** [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) so the app always boots cleanly onto `ScanOverlay`.

### 3. Live Play Mode Smoke Test (Shortcuts + Organic Flows)
Press **Play** in Unity Editor and verify:
1. **`F1`:** Toast appears and full hotkey cheat-sheet prints in Console.
2. **`F2` (Quiz Perfect Run → Mastery Celebration):** Confirm `Quiz: Summary` opens immediately, 3 arched golden stars pop with chimes (`0.12/0.38/0.64s`), score rolls up (`1.16s`–`1.74s`) with rising ticks + landing chime, Best Score & CTAs reveal (`1.42s` / `1.82s`), and at **`2.35s`** the real `CelebrationModal` pops in with elastic bounce, rotating sunburst, confetti burst, and fanfare (no double fanfare!). Click `AWESOME!` to dismiss.
   - *Cancellation test:* Press `F2` again and switch to `AR Lab` before `2.35s` — verify **no** delayed celebration pops up.
3. **`F3` (Out of Lives):** Confirm 3 arched cracked hearts wobble in sync with descending notes and `BottomTabBar` is visible.
4. **`F4` (Exit Quiz Confirm):** Confirm Active Quiz opens with `"Leave Quiz Session?"` `ConfirmDialog` on top; press **`Escape`** or `CANCEL` to stay inside Quiz, or press `F4` → `EXIT QUIZ` to confirm returning cleanly to `Review`.
5. **`F5` & `F6` (Parts & Gallery Celebrations):** Confirm `All 5 Parts Explored!` and `Gallery Complete (6/6)!` pop with full confetti + fanfare.
6. **`F7` (System Modal Cycle):** Step through `PermissionRequest → PermissionDenied → Unsupported → AppExited → None`. Verify underlying tab bar clicks are blocked while open.
7. **`F8` (Non-Blocking `TrackingLost`):** Confirm `SystemModalLayer` stays **inactive** (Rule #4) — `BottomTabBar` and `Help` remain clickable!
8. **`F9` (All Milestones Mastered):** Confirm Progress opens at `100%`, golden Liquid Trophy waves rise smoothly, and Celebration modal pops.
9. **`F10` / `Shift + F10` (Confirm Dialog & Hard Reset):** Confirm `F10` opens `"Reset All Progress?"` dialog; confirm `Shift + F10` resets everything cleanly to `0%` (`SoftLocked` reset buttons).
10. **`F11` (Active AR Jump to Day 5):** When a plant is tracking, verify `F11` immediately enables the Save shutter so you can test the flash & Snap-to-Gallery fly-in in one keypress.

Once all 3 checks above pass cleanly, Phase 6 is complete — proceed to **Phase 7 (Multi-Scale, Audio, Runtime & Device QA Sign-Off)**!
