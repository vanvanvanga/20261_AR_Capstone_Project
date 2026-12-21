# UI Remake Tutorial — Phase 2: Global Shell (`View 0`), Scan (`View 1`), & Help (`View 14`)

> [!NOTE]
> **Prerequisites:** Phase 0 and Phase 1 complete (`UI_REMAKE_PHASE0_1_TUTORIAL.md`), Core scripts inside `Assets/Scripts/PlantGrowth/UI/Core/`, `UIKitBuilder.cs` in `Assets/Scripts/Editor/PlantGrowthUI/Builders/`, and `UIValidationHarness.cs` passing the Phase 1 Sandbox Gate.  
> **Target Spec:** [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md) (`Views 0, 1, 14`) · **Master Plan:** [UI_REMAKE_PLAN.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PLAN.md).

---

## Phase 2 Deliverables Checklist (Must Pass Before Starting Phase 3)

- [ ] **D2.1 Extended `UIKitBuilder.cs`:** Adds `CreateIconGlyph` (`flexibleWidth = flexibleHeight = 0f` to avoid HLG stretch) and `CreateRoundedFab` (rounded `12px` / `44 uPx` tactile sticker square matching the design system, `>= 96 uPx`).
- [ ] **D2.2 Global Shell (`View 0`):**
  - `BottomTabBarView.cs` + `Widget_BottomTabBar.prefab`: strictly hidden on `Scan`, `Compare`, `Help`, and `Quiz: Playing`; shows `SoftLocked` (`InteractionState.SoftLocked`) on the `Quiz` tab when `0` conditions are saved while remaining clickable so tapping it displays `"Save 1 condition first to unlock Quiz"`.
  - `ToastOverlayView.cs` + `Widget_ToastOverlay.prefab`: Dark Roast (`#26180F`) fill and matching `#26180F` border, `raycastTarget = false`, base position preserved across rapid repeated toasts.
- [ ] **D2.3 Scan Overlay (`View 1`):** `ScanOverlayView.cs` + `Screen_ScanOverlay.prefab` — unbranded AR view with `530×530` inward Chestnut reticle (`┌ ┐ └ ┘`), centered dashed `MarkerGhostCard`, `IdlePromptCard` / pulsing `DetectingPill`, and top-right Honey Help FAB (`HelpBtn`).
- [ ] **D2.4 AR Guide & Help (`View 14`):** `HelpScreenView.cs` + `Screen_Help.prefab` — Parchment canvas, header (`Back` FAB + `"AR Guide & Help"` + sandstone divider), raycastable vertical `ScrollRect`, `ReferenceMarkerCard` displaying `Assets/Markers/mungbean_target.jpg`, and 4 independent `UIAccordionItem` guide steps with `16:9` dashed placeholders and right-aligned `^`/`v` chevrons.
- [ ] **D2.5 Root Canvas & Scene Integration:** Assembles `PlantARHudCanvas.prefab` (`1280×2772`, `Match Width = 0`, `SafeArea`, `OutsideTapDismissController`, coordinator/store/audio) with the 4 nested modular prefabs and wires `BeanImageTracker` inside [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) (saving cleanly with only `ScanOverlay` active at startup).
- [ ] **D2.6 Phase 2 Verification Gate Passed:** Running `PlantGrowth → UI → Phase 2 - Build & Verify Gate` logs `[Phase2 Gate] PASS` with **0** Console errors, containment + raycast checks passing on Scan, Help, and BottomTabBar, and 3 verified PNG screenshots (`phase2_scan_idle.png`, `phase2_scan_detecting.png`, `phase2_help_screen.png`).
- [ ] **D2.7 Live Play Mode Smoke Test:** Entering Play Mode lets you tap `Help` from Scan, scroll smoothly, expand/collapse all 4 Help accordion steps, and tap `Back` to return cleanly to Scan.

---

## Step 2.1 — Extend `UIKitBuilder.cs` with `CreateIconGlyph` & `CreateRoundedFab`

Open [UIKitBuilder.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/Builders/UIKitBuilder.cs) and add these two reusable factory methods right above `AttachScaled(...)`:

```csharp
    public static Image CreateIconGlyph(string name, Transform parent, Sprite sprite, Color color, float size)
    {
        GameObject go = CreateChild(name, parent, typeof(Image), typeof(LayoutElement));
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(size, size);
        var le = go.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = size;
        le.minHeight = le.preferredHeight = size;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static UIButtonVisual CreateRoundedFab(
        string name, Transform parent, UITheme theme, UIScaleConfig scale,
        Color faceColor, Color lipColor, Color iconColor, Sprite iconSprite,
        float size = 132f, Color? borderColor = null)
    {
        float safeSize = Mathf.Max(theme.minTouchTarget, size);
        float lip = Mathf.Max(10f, theme.stickerLipPx);
        Color effectiveBorder = borderColor ?? lipColor;

        GameObject root = CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(safeSize, safeSize);

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;

        var le = root.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = safeSize;
        le.minHeight = le.preferredHeight = safeSize;

        GameObject lipObj = CreateChild("Lip", root.transform, typeof(Image));
        StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite;
        lipImg.type = Image.Type.Sliced;
        lipImg.color = lipColor;
        lipImg.raycastTarget = false;

        GameObject faceObj = CreateChild("Face", root.transform, typeof(Image));
        RectTransform faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect, 0f, lip, 0f, 0f);
        var faceBg = faceObj.GetComponent<Image>();
        faceBg.sprite = theme.cardSprite;
        faceBg.type = Image.Type.Sliced;
        faceBg.color = faceColor;
        faceBg.raycastTarget = false;

        GameObject borderObj = CreateChild("Border", faceObj.transform, typeof(Image));
        StretchFull(borderObj.GetComponent<RectTransform>());
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = effectiveBorder;
        borderImg.raycastTarget = false;

        GameObject iconObj = CreateChild("Icon", faceObj.transform, typeof(Image));
        var iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        float iconPx = Mathf.Round(safeSize * 0.44f);
        iconRect.sizeDelta = new Vector2(iconPx, iconPx);
        var iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.preserveAspect = true;
        iconImg.color = iconColor;
        iconImg.raycastTarget = false;

        Button button = root.GetComponent<Button>();
        ConfigureNoNavButton(button, hitImg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(button, faceBg, borderImg, iconImg, null, null, null, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(faceColor, iconColor, faceColor, iconColor, effectiveBorder);
        visual.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
        visual.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, lipColor);
        AttachScaled(root, scale, UIScaleRole.FabButton, safeSize / Mathf.Max(1f, theme.fabSizePx));
        return visual;
    }
```

---

## Step 2.2 — Create `BottomTabBarView.cs` (`View 0`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/BottomTabBarView.cs`:

```csharp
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
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            arLabTab?.Button?.onClick.AddListener(OnArLabClicked);
            quizTab?.Button?.onClick.AddListener(OnQuizClicked);
            progressTab?.Button?.onClick.AddListener(OnProgressClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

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

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool visible = snapshot.ShowBottomTabBar && !(hiddenForActiveQuiz && snapshot.ActiveTab == AppTab.Quiz);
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
            Color lockedBg = new Color32(243, 236, 226, 255);
            Color lockedFg = theme != null ? (Color)theme.mutedStone : new Color32(156, 139, 122, 255);

            ConfigureTab(arLabTab, tabs.arLab, snapshot.ActiveTab == AppTab.ARLab, activeBg, activeFg, activeBorder, inactiveBg, inactiveFg);
            ConfigureTab(progressTab, tabs.progress, snapshot.ActiveTab == AppTab.Progress, activeBg, activeFg, activeBorder, inactiveBg, inactiveFg);

            bool quizUnlocked = snapshot.SavedResultCount > 0;
            if (quizLockIcon != null && quizLockIcon.activeSelf == quizUnlocked)
                quizLockIcon.SetActive(!quizUnlocked);

            if (quizTab != null)
            {
                quizTab.SetLabel(tabs.quiz);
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
            tab.SetLabel(label);
            tab.ConfigureColors(inactiveBg, inactiveFg, activeBg, activeFg, selected ? activeBorder : Color.clear);
            tab.SetSelected(selected);
            tab.SetState(UIButtonVisual.InteractionState.Enabled);
        }
    }
}
```

---

## Step 2.3 — Create `ToastOverlayView.cs` (`View 0`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/ToastOverlayView.cs`:

```csharp
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Top-anchored Dark Roast feedback toast (#26180F fill + matching #26180F border, non-blocking).</summary>
    [DisallowMultipleComponent]
    public sealed class ToastOverlayView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject pillRoot;
        [SerializeField] private RectTransform pillRect;
        [SerializeField] private CanvasGroup pillGroup;
        [SerializeField] private Image background;
        [SerializeField] private Image border;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private float holdSeconds = 2.2f;

        private Coroutine toastCoroutine;
        private Vector2 baseAnchoredPos = new(0f, -140f);
        private bool hasBaseAnchoredPos;

        public string CurrentMessage => messageLabel != null ? messageLabel.text : string.Empty;
        public bool IsShowing => pillRoot != null && pillRoot.activeSelf;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject root,
            RectTransform rect,
            CanvasGroup group,
            Image bg,
            Image borderImg,
            TMP_Text label)
        {
            coordinator = hudCoordinator;
            pillRoot = root;
            pillRect = rect;
            pillGroup = group;
            background = bg;
            border = borderImg;
            messageLabel = label;
        }

        private void Awake()
        {
            if (pillRect != null && !hasBaseAnchoredPos)
            {
                baseAnchoredPos = pillRect.anchoredPosition;
                hasBaseAnchoredPos = true;
            }
            if (pillRoot != null)
                pillRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
                coordinator.ToastRequested += OnToastRequested;
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.ToastRequested -= OnToastRequested;

            if (toastCoroutine != null)
            {
                StopCoroutine(toastCoroutine);
                toastCoroutine = null;
            }
            if (pillRoot != null)
                pillRoot.SetActive(false);
        }

        private void OnToastRequested(string message)
        {
            if (string.IsNullOrEmpty(message) || pillRoot == null)
                return;

            ApplyPalette();
            if (messageLabel != null)
                messageLabel.text = message;
            coordinator?.Audio?.PlayToastShow();

            if (toastCoroutine != null)
                StopCoroutine(toastCoroutine);

            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                pillRoot.SetActive(true);
                if (pillGroup != null) pillGroup.alpha = 1f;
                return;
            }

            toastCoroutine = StartCoroutine(ShowToastRoutine());
        }

        private void ApplyPalette()
        {
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            Color darkRoast = theme != null ? (Color)theme.darkRoast : new Color32(38, 24, 15, 255);
            Color ivory = theme != null ? (Color)theme.ivory : new Color32(255, 253, 249, 255);

            if (background != null) background.color = darkRoast;
            if (border != null) border.color = darkRoast;
            if (messageLabel != null) messageLabel.color = ivory;
        }

        private IEnumerator ShowToastRoutine()
        {
            pillRoot.SetActive(true);
            CanvasGroup group = pillGroup != null ? pillGroup : UITransitionHelper.EnsureCanvasGroup(pillRoot);
            if (group != null) group.alpha = 0f;

            Vector2 endPos = hasBaseAnchoredPos ? baseAnchoredPos : (pillRect != null ? pillRect.anchoredPosition : Vector2.zero);
            Vector2 startPos = endPos + new Vector2(0f, 36f);

            const float fadeIn = 0.22f;
            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                float u = UITransitionHelper.EaseOutCubic(Mathf.Clamp01(t / fadeIn));
                if (group != null) group.alpha = u;
                if (pillRect != null) pillRect.anchoredPosition = Vector2.Lerp(startPos, endPos, u);
                yield return null;
            }

            if (group != null) group.alpha = 1f;
            if (pillRect != null) pillRect.anchoredPosition = endPos;

            float hold = 0f;
            while (hold < holdSeconds)
            {
                hold += Time.unscaledDeltaTime;
                yield return null;
            }

            const float fadeOut = 0.20f;
            float outT = 0f;
            while (outT < fadeOut)
            {
                outT += Time.unscaledDeltaTime;
                if (group != null) group.alpha = 1f - Mathf.Clamp01(outT / fadeOut);
                yield return null;
            }

            if (pillRect != null) pillRect.anchoredPosition = endPos;
            pillRoot.SetActive(false);
            toastCoroutine = null;
        }
    }
}
```

---

## Step 2.4 — Create `ScanOverlayView.cs` (`View 1`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/ScanOverlayView.cs`:

```csharp
using TMPro;
using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Unbranded AR scan overlay (View 1): inward Chestnut 4-corner framing reticle,
    /// centered MarkerGhostCard, bottom IdlePromptCard / Sand Wash DetectingPill, and top-right Honey Help FAB.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScanOverlayView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup reticleGroup;
        [SerializeField] private GameObject idlePromptCard;
        [SerializeField] private TMP_Text idlePromptLabel;
        [SerializeField] private GameObject detectingPill;
        [SerializeField] private RectTransform detectingDot;
        [SerializeField] private TMP_Text detectingLabel;
        [SerializeField] private UIButtonVisual helpButton;

        private bool detectingActive;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject overlayRoot,
            CanvasGroup reticle,
            GameObject idleCard,
            TMP_Text idleText,
            GameObject detecting,
            RectTransform pulseDot,
            TMP_Text detectingText,
            UIButtonVisual helpBtn)
        {
            coordinator = hudCoordinator;
            root = overlayRoot;
            reticleGroup = reticle;
            idlePromptCard = idleCard;
            idlePromptLabel = idleText;
            detectingPill = detecting;
            detectingDot = pulseDot;
            detectingLabel = detectingText;
            helpButton = helpBtn;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            helpButton?.Button?.onClick.AddListener(OnHelpClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            helpButton?.Button?.onClick.RemoveListener(OnHelpClicked);
        }

        private void Update()
        {
            if (root == null || !root.activeInHierarchy)
                return;

            float t = Time.unscaledTime;
            if (reticleGroup != null)
                reticleGroup.alpha = 0.72f + 0.28f * (0.5f + 0.5f * Mathf.Sin(t * 2.4f));

            if (detectingDot != null && detectingDot.gameObject.activeInHierarchy)
            {
                float s = 0.85f + 0.30f * (0.5f + 0.5f * Mathf.Sin(t * 5.2f));
                detectingDot.localScale = new Vector3(s, s, 1f);
            }
        }

        public void SetDetectingState(bool detecting)
        {
            detectingActive = detecting;
            ApplyPromptState();
        }

        private void OnHelpClicked() => coordinator?.OpenSheet(HudSheet.Help);

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool visible = snapshot.ActiveTab == AppTab.ARLab &&
                           !snapshot.HasPlant &&
                           !snapshot.ShowBlockingSystemScrim &&
                           snapshot.ActiveSheet == HudSheet.None;

            if (root != null && root.activeSelf != visible)
                root.SetActive(visible);

            if (!visible || coordinator == null)
                return;

            UITextCatalog.ScanText scan = coordinator.Text.scan;
            if (idlePromptLabel != null) idlePromptLabel.text = scan.idlePrompt;
            if (detectingLabel != null) detectingLabel.text = scan.detecting;
            ApplyPromptState();
        }

        private void ApplyPromptState()
        {
            if (idlePromptCard != null) idlePromptCard.SetActive(!detectingActive);
            if (detectingPill != null) detectingPill.SetActive(detectingActive);
        }
    }
}
```

---

## Step 2.5 — Create `HelpScreenView.cs` (`View 14`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/HelpScreenView.cs`:

```csharp
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen AR Guide & Help (View 14) with Reference Marker card and 4 independent UIAccordionItem steps,
    /// each housing body instructions and a 16:9 dashed image placeholder frame inside a raycastable ScrollRect.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HelpScreenView : MonoBehaviour
    {
        public const int StepCount = 4;

        [Serializable]
        public sealed class HelpStepRefs
        {
            public UIAccordionItem accordion;
            public TMP_Text titleLabel;
            public TMP_Text bodyLabel;
            public TMP_Text imageTitleLabel;
            public TMP_Text placeholderCaptionLabel;
        }

        [Header("Core & Header")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private UIButtonVisual backButton;
        [SerializeField] private TMP_Text titleLabel;

        [Header("Reference Marker Card")]
        [SerializeField] private RawImage markerPreviewImage;
        [SerializeField] private TMP_Text markerCardTitleLabel;
        [SerializeField] private TMP_Text markerCardSubtitleLabel;

        [Header("Accordion Guide Steps")]
        [SerializeField] private HelpStepRefs[] steps = new HelpStepRefs[StepCount];

        private bool wasOpen;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject screenRoot,
            UIButtonVisual backBtn,
            TMP_Text headerTitle,
            RawImage markerImg,
            TMP_Text markerTitle,
            TMP_Text markerSub,
            HelpStepRefs[] stepRefs)
        {
            coordinator = hudCoordinator;
            root = screenRoot;
            backButton = backBtn;
            titleLabel = headerTitle;
            markerPreviewImage = markerImg;
            markerCardTitleLabel = markerTitle;
            markerCardSubtitleLabel = markerSub;
            steps = stepRefs ?? new HelpStepRefs[StepCount];
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
            backButton?.Button?.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
            backButton?.Button?.onClick.RemoveListener(Close);
        }

        private void Close() => coordinator?.CloseSheet();

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Help && !snapshot.ShowBlockingSystemScrim;
            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.SlideInRight : ScreenTransition.SlideOutRight);

            if (!open)
            {
                wasOpen = false;
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
                BindHelpContent();
        }

        private void BindHelpContent()
        {
            if (coordinator == null)
                return;

            UITextCatalog.HelpText h = coordinator.Text.help;
            if (titleLabel != null) titleLabel.text = h.title;
            if (markerCardTitleLabel != null) markerCardTitleLabel.text = h.markerCardTitle;
            if (markerCardSubtitleLabel != null) markerCardSubtitleLabel.text = h.markerCardSubtitle;

            for (int i = 0; i < steps.Length; i++)
            {
                HelpStepRefs step = steps[i];
                if (step == null) continue;

                UITextCatalog.HelpStepText data = h.steps != null && i < h.steps.Length ? h.steps[i] : null;
                if (data != null)
                {
                    if (step.titleLabel != null) step.titleLabel.text = data.title;
                    if (step.bodyLabel != null) step.bodyLabel.text = data.body;
                    if (step.imageTitleLabel != null) step.imageTitleLabel.text = data.imageLabel;
                }
                if (step.placeholderCaptionLabel != null)
                    step.placeholderCaptionLabel.text = h.placeholderCaption;

                step.accordion?.RefreshExpandedHeight();
            }
        }
    }
}
```

---

## Step 2.6 — Create `BuildPhase2ShellAndScreens.cs` (Modular Builders + Phase 2 Gate)

Create `Assets/Scripts/Editor/PlantGrowthUI/Builders/BuildPhase2ShellAndScreens.cs`:

```csharp
using System;
using System.Linq;
using System.Reflection;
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
/// Builds modular Phase 2 prefabs (BottomTabBar, ToastOverlay, ScanOverlay, HelpScreen),
/// assembles PlantARHudCanvas.prefab, wires AR_BeanTracking.unity, and runs the Phase 2 Verification Gate.
/// </summary>
public static class BuildPhase2ShellAndScreens
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string MarkerPath = "Assets/Markers/mungbean_target.jpg";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 2 - Build & Verify Gate")]
    public static void BuildAndVerifyPhase2()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 2 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");
        Texture2D markerTex = AssetDatabase.LoadAssetAtPath<Texture2D>(MarkerPath)
            ?? throw new InvalidOperationException($"Missing {MarkerPath}");

        System.IO.Directory.CreateDirectory(ScreensFolder);
        theme.ApplyScaleConfig(scale);

        // 1. Author standalone modular prefabs inside a clean temporary Stage Canvas
        GameObject tempCanvas = CreateRootCanvasShell("TempStage", theme, text, scale, sounds, out Transform safe, out PlantARHudCoordinator coord, out UIAudioPlayer audio);
        try
        {
            GameObject scanPrefab = SaveModulePrefab(BuildScanOverlay(safe, coord, theme, scale), ScreensFolder + "/Screen_ScanOverlay.prefab");
            GameObject helpPrefab = SaveModulePrefab(BuildHelpScreen(safe, coord, theme, scale, audio, markerTex), ScreensFolder + "/Screen_Help.prefab");
            GameObject tabPrefab = SaveModulePrefab(BuildBottomTabBar(safe, coord, theme, scale), ScreensFolder + "/Widget_BottomTabBar.prefab");
            GameObject toastPrefab = SaveModulePrefab(BuildToastOverlay(safe, coord, theme, scale), ScreensFolder + "/Widget_ToastOverlay.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Assemble PlantARHudCanvas.prefab from nested modular prefabs (Scan -> BottomTabBar -> Help -> Toast)
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds, out Transform hudSafe, out _, out _);
            try
            {
                WireRootHudFromModules(hudSafe, hudCanvas, scanPrefab, tabPrefab, helpPrefab, toastPrefab, coord: hudCanvas.GetComponent<PlantARHudCoordinator>(), audio: hudCanvas.GetComponent<UIAudioPlayer>());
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

        // 3. Wire into AR_BeanTracking.unity cleanly (startup state: ScanOverlay only)
        WireIntoScene(theme, text, scale, sounds);

        // 4. Verify containment, raycasts, SoftLocked Quiz toast, and capture 3 PNG screenshots
        VerifyPhase2Instance(theme);
    }

    private static GameObject CreateRootCanvasShell(
        string name, UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds,
        out Transform safeTransform, out PlantARHudCoordinator coord, out UIAudioPlayer audioPlayer)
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
            typeof(OutsideTapDismissController));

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
        var viewport = canvasObj.GetComponent<PlantARViewportController>();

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

    private static GameObject BuildScanOverlay(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_ScanOverlay", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ScanOverlayView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());

        // 530x530 centered Chestnut framing reticle (144 uPx = 12em @ 1280w -> 530 uPx per spec)
        GameObject reticle = UIKitBuilder.CreateChild("FramingReticle", visual.transform, typeof(RectTransform), typeof(CanvasGroup));
        var retRect = reticle.GetComponent<RectTransform>();
        retRect.anchorMin = retRect.anchorMax = new Vector2(0.5f, 0.56f);
        retRect.sizeDelta = new Vector2(530f, 530f);

        UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(0f, 1f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(1f, 1f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(0f, 0f), 102f, 14f);
        UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(1f, 0f), 102f, 14f);

        // Centered dashed MarkerGhostCard (354x354 uPx)
        GameObject ghost = UIKitBuilder.CreateStickerCard("MarkerGhostCard", reticle.transform, theme, theme.ivory, theme.taupe, theme.taupe, out RectTransform gFace, out Image gBorder, 0f);
        gBorder.sprite = theme.cardDashedSprite;
        var gRect = ghost.GetComponent<RectTransform>();
        gRect.anchorMin = gRect.anchorMax = new Vector2(0.5f, 0.5f);
        gRect.sizeDelta = new Vector2(354f, 354f);
        var gVlg = UIKitBuilder.CreateVCol("Inner", gFace, 16f, TextAnchor.MiddleCenter, expandW: false, padding: new RectOffset(24, 24, 24, 24));
        UIKitBuilder.StretchFull(gVlg.GetComponent<RectTransform>());
        UIKitBuilder.CreateIconGlyph("Leaf", gVlg.transform, theme.iconLeaf, theme.moss, 96f);
        UIKitBuilder.CreateLabel("MarkerText", gVlg.transform, theme.fontBold, theme.bodySize, theme.espresso, TextAlignmentOptions.Center, "Marker", false, scale, theme);

        // Top-right Honey Help FAB (132x132 uPx)
        UIButtonVisual helpBtn = UIKitBuilder.CreateRoundedFab("HelpBtn", visual.transform, theme, scale, theme.honeyTint, theme.honeyGold, theme.honeyDark, theme.iconHelp, 132f);
        var hRect = helpBtn.GetComponent<RectTransform>();
        hRect.anchorMin = hRect.anchorMax = hRect.pivot = new Vector2(1f, 1f);
        hRect.anchoredPosition = new Vector2(-36f, -36f);

        // Bottom Idle Prompt Card (BottomTabBar is hidden on Scan)
        GameObject idleCard = UIKitBuilder.CreateStickerCard("IdlePromptCard", visual.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform iFace, out _, 11f);
        var iRect = idleCard.GetComponent<RectTransform>();
        iRect.anchorMin = iRect.anchorMax = new Vector2(0.5f, 0f);
        iRect.pivot = new Vector2(0.5f, 0f);
        iRect.anchoredPosition = new Vector2(0f, 96f);
        iRect.sizeDelta = new Vector2(960f, 132f);
        var idleTmp = UIKitBuilder.CreateLabel("Label", iFace, theme.fontBold, theme.labelSize, theme.umber, TextAlignmentOptions.Center, "Point camera at mung bean marker card", true, scale, theme);
        UIKitBuilder.StretchFull(idleTmp.rectTransform, 32f, 12f, 32f, 12f);

        // Sand Wash Detecting Pill (swaps with IdlePromptCard)
        GameObject detPill = UIKitBuilder.CreateStickerCard("DetectingPill", visual.transform, theme, theme.sandWash, theme.chestnut, theme.chestnut, out RectTransform dFace, out _, 8f);
        var dRect = detPill.GetComponent<RectTransform>();
        dRect.anchorMin = dRect.anchorMax = new Vector2(0.5f, 0f);
        dRect.pivot = new Vector2(0.5f, 0f);
        dRect.anchoredPosition = new Vector2(0f, 96f);
        dRect.sizeDelta = new Vector2(780f, 112f);
        var dRow = UIKitBuilder.CreateHRow("Inner", dFace, 18f, TextAnchor.MiddleCenter, padding: new RectOffset(28, 28, 12, 12));
        UIKitBuilder.StretchFull(dRow.GetComponent<RectTransform>());
        Image dotImg = UIKitBuilder.CreateIconGlyph("PulseDot", dRow.transform, theme.circleSprite, theme.chestnut, 32f);
        var detTmp = UIKitBuilder.CreateLabel("Label", dRow.transform, theme.fontBold, theme.labelSize, theme.walnut, TextAlignmentOptions.Center, "Detecting mung bean marker...", false, scale, theme);
        detPill.SetActive(false);

        view.Wire(coord, visual, reticle.GetComponent<CanvasGroup>(), idleCard, idleTmp, detPill, dotImg.rectTransform, detTmp, helpBtn);
        return host;
    }

    private static GameObject BuildHelpScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale, UIAudioPlayer audio, Texture2D markerTex)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Help", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var helpView = host.AddComponent<HelpScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;
        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(36, 36, 24, 32);
        vVlg.spacing = 24f;
        vVlg.childControlWidth = true;
        vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true;
        vVlg.childForceExpandHeight = false;

        // Top Bar
        HorizontalLayoutGroup topBar = UIKitBuilder.CreateHRow("TopBar", visual.transform, 20f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 18));
        topBar.gameObject.AddComponent<LayoutElement>().minHeight = 128f;
        UIButtonVisual backBtn = UIKitBuilder.CreateRoundedFab("BackBtn", topBar.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, theme.iconBack, 112f);
        UIKitBuilder.CreateHeaderDivider(topBar.transform, theme);
        var titleTmp = UIKitBuilder.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "AR Guide & Help", false, scale, theme);
        titleTmp.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        // Scrollable Body
        UIKitBuilder.CreateScrollArea("HelpScroll", visual.transform, 22f, out RectTransform content);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 8, 24);

        // Reference Marker Card
        GameObject markerCard = UIKitBuilder.CreateStickerCard("ReferenceMarkerCard", content, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform mFace, out _);
        var mRow = UIKitBuilder.CreateHRow("Row", mFace, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(28, 28, 24, 24));
        UIKitBuilder.StretchFull(mRow.GetComponent<RectTransform>());
        var rawObj = UIKitBuilder.CreateChild("MarkerPreview", mRow.transform, typeof(RawImage), typeof(LayoutElement));
        var rawLe = rawObj.GetComponent<LayoutElement>();
        rawLe.minWidth = rawLe.preferredWidth = 160f;
        rawLe.minHeight = rawLe.preferredHeight = 160f;
        var rawImg = rawObj.GetComponent<RawImage>();
        rawImg.texture = markerTex;
        rawImg.raycastTarget = false;

        VerticalLayoutGroup mTextCol = UIKitBuilder.CreateVCol("Texts", mRow.transform, 8f);
        mTextCol.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var mTitle = UIKitBuilder.CreateLabel("Title", mTextCol.transform, theme.fontBold, theme.headingSize, theme.espresso, TextAlignmentOptions.Left, "Reference Marker Card", true, scale, theme);
        var mSub = UIKitBuilder.CreateLabel("Subtitle", mTextCol.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Left, "Keep flat & well lit for instant tracking.", true, scale, theme);

        // 4 Independent Help Accordion Steps
        Sprite[] stepIcons = { theme.iconZoomPlus, theme.iconPartsStack, theme.iconSliders, theme.iconCompare };
        var steps = new HelpScreenView.HelpStepRefs[HelpScreenView.StepCount];
        for (int i = 0; i < HelpScreenView.StepCount; i++)
        {
            GameObject card = UIKitBuilder.CreateStickerCard($"HelpStep_{i}", content, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform sFace, out _);
            card.AddComponent<UIAccordionItem>();
            var sVlg = sFace.gameObject.AddComponent<VerticalLayoutGroup>();
            sVlg.padding = new RectOffset(28, 28, 20, 20);
            sVlg.spacing = 14f;
            sVlg.childControlWidth = true;
            sVlg.childControlHeight = true;
            sVlg.childForceExpandWidth = true;
            sVlg.childForceExpandHeight = false;

            HorizontalLayoutGroup hdr = UIKitBuilder.CreateHRow($"Header_{i}", sFace, 18f, TextAnchor.MiddleLeft);
            hdr.gameObject.AddComponent<LayoutElement>().minHeight = 96f;
            var hdrHit = hdr.gameObject.AddComponent<Image>();
            hdrHit.color = Color.clear;
            hdrHit.canvasRenderer.cullTransparentMesh = false;
            var hdrBtn = hdr.gameObject.AddComponent<Button>();
            UIKitBuilder.ConfigureNoNavButton(hdrBtn, hdrHit);

            // Small badge box matching spec (88x88 uPx Sand Wash)
            GameObject badge = UIKitBuilder.CreateStickerCard("StepBadge", hdr.transform, theme, theme.sandWash, theme.chestnut, theme.chestnut, out RectTransform bFace, out _, 0f);
            var bLe = badge.AddComponent<LayoutElement>();
            bLe.minWidth = bLe.preferredWidth = 88f;
            bLe.minHeight = bLe.preferredHeight = 88f;
            var bIcon = UIKitBuilder.CreateIconGlyph("Icon", bFace, stepIcons[i], theme.walnut, 46f);
            bIcon.rectTransform.anchorMin = bIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

            var sTitle = UIKitBuilder.CreateLabel("Title", hdr.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, $"Step {i + 1}", true, scale, theme);
            sTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Image chev = UIKitBuilder.CreateIconGlyph("Chevron", hdr.transform, theme.iconChevronDown, theme.umber, 38f);

            GameObject body = UIKitBuilder.CreateChild("Body", sFace, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var bLe2 = body.GetComponent<LayoutElement>();
            var bGroup = body.GetComponent<CanvasGroup>();
            var bVlg = body.GetComponent<VerticalLayoutGroup>();
            bVlg.padding = new RectOffset(106, 0, 4, 8);
            bVlg.spacing = 18f;
            bVlg.childControlWidth = true;
            bVlg.childControlHeight = true;
            bVlg.childForceExpandWidth = true;
            bVlg.childForceExpandHeight = false;

            var bText = UIKitBuilder.CreateLabel("BodyText", body.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.TopLeft, "Step description...", true, scale, theme);

            // 16:9 Dashed Image Placeholder
            GameObject ph = UIKitBuilder.CreateChild("Placeholder16x9", body.transform, typeof(Image), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            var phLe = ph.GetComponent<LayoutElement>();
            phLe.minHeight = phLe.preferredHeight = 412f;
            var phImg = ph.GetComponent<Image>();
            phImg.sprite = theme.cardDashedSprite;
            phImg.type = Image.Type.Sliced;
            phImg.color = theme.taupe;
            phImg.raycastTarget = false;
            var phVlg = ph.GetComponent<VerticalLayoutGroup>();
            phVlg.padding = new RectOffset(24, 24, 24, 24);
            phVlg.spacing = 10f;
            phVlg.childAlignment = TextAnchor.MiddleCenter;
            phVlg.childControlWidth = true;
            phVlg.childControlHeight = true;
            phVlg.childForceExpandWidth = false;
            phVlg.childForceExpandHeight = false;
            UIKitBuilder.CreateIconGlyph("GalleryIcon", ph.transform, theme.iconGallery, theme.chestnut, 72f);
            var imgTitle = UIKitBuilder.CreateLabel("ImageTitle", ph.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Center, "Guide Preview", true, scale, theme);
            var imgCap = UIKitBuilder.CreateLabel("Caption", ph.transform, theme.fontRegular, theme.captionSize, theme.mutedStone, TextAlignmentOptions.Center, "Image Placeholder (16:9)", true, scale, theme);

            var acc = card.GetComponent<UIAccordionItem>();
            acc.Wire(hdrBtn, chev.rectTransform, bLe2, bGroup, audio, startExpanded: i == 0, widthFallback: 1080f);

            steps[i] = new HelpScreenView.HelpStepRefs
            {
                accordion = acc,
                titleLabel = sTitle,
                bodyLabel = bText,
                imageTitleLabel = imgTitle,
                placeholderCaptionLabel = imgCap
            };
        }

        visual.SetActive(false);
        helpView.Wire(coord, visual, backBtn, titleTmp, rawImg, mTitle, mSub, steps);
        return host;
    }

    private static GameObject BuildBottomTabBar(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Widget_BottomTabBar", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<BottomTabBarView>();

        GameObject bar = UIKitBuilder.CreateChild("TabBarRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup));
        var barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 0f);
        barRect.anchorMax = new Vector2(1f, 0f);
        barRect.pivot = new Vector2(0.5f, 0f);
        barRect.anchoredPosition = Vector2.zero;
        barRect.sizeDelta = new Vector2(0f, 152f);
        UIKitBuilder.AttachScaled(bar, scale, UIScaleRole.TabBar);
        bar.GetComponent<Image>().color = theme.ivory;

        GameObject topBorder = UIKitBuilder.CreateChild("TopBorder", bar.transform, typeof(Image), typeof(LayoutElement));
        topBorder.GetComponent<LayoutElement>().ignoreLayout = true;
        var tbRect = topBorder.GetComponent<RectTransform>();
        tbRect.anchorMin = new Vector2(0f, 1f);
        tbRect.anchorMax = new Vector2(1f, 1f);
        tbRect.pivot = new Vector2(0.5f, 1f);
        tbRect.sizeDelta = new Vector2(0f, 6f);
        topBorder.GetComponent<Image>().color = theme.sandstone;
        topBorder.GetComponent<Image>().raycastTarget = false;

        var hlg = bar.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(28, 28, 16, 16);
        hlg.spacing = 22f;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        UIButtonVisual arTab = CreateTabItem("TabAR", bar.transform, theme, scale, "AR Lab", theme.iconLeaf, out _);
        UIButtonVisual quizTab = CreateTabItem("TabQuiz", bar.transform, theme, scale, "Quiz", theme.iconQuiz, out GameObject lockIcon);
        UIButtonVisual progTab = CreateTabItem("TabProgress", bar.transform, theme, scale, "Progress", theme.iconTrophy, out _);

        bar.SetActive(false);
        view.Wire(coord, bar, arTab, quizTab, lockIcon, progTab);
        return host;
    }

    private static UIButtonVisual CreateTabItem(
        string name, Transform parent, UITheme theme, UIScaleConfig scale,
        string label, Sprite iconSprite, out GameObject lockObj)
    {
        GameObject root = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<LayoutElement>().minHeight = theme.minTouchTarget;
        var bg = root.GetComponent<Image>();
        bg.sprite = theme.cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = Color.clear;

        GameObject border = UIKitBuilder.CreateChild("Border", root.transform, typeof(Image));
        UIKitBuilder.StretchFull(border.GetComponent<RectTransform>());
        var bImg = border.GetComponent<Image>();
        bImg.sprite = theme.cardOutlineSprite;
        bImg.type = Image.Type.Sliced;
        bImg.color = Color.clear;
        bImg.raycastTarget = false;

        VerticalLayoutGroup faceVlg = UIKitBuilder.CreateVCol("Face", root.transform, 6f, TextAnchor.MiddleCenter, expandW: false, padding: new RectOffset(8, 8, 8, 8));
        UIKitBuilder.StretchFull(faceVlg.GetComponent<RectTransform>());

        HorizontalLayoutGroup icons = UIKitBuilder.CreateHRow("Icons", faceVlg.transform, 6f, TextAnchor.MiddleCenter);
        Image iconImg = UIKitBuilder.CreateIconGlyph("Icon", icons.transform, iconSprite, theme.umber, 48f);
        Image lockImg = UIKitBuilder.CreateIconGlyph("Lock", icons.transform, theme.iconLock, theme.mutedStone, 32f);
        lockObj = lockImg.gameObject;
        lockObj.SetActive(false);

        TMP_Text tmp = UIKitBuilder.CreateLabel("Label", faceVlg.transform, theme.fontBold, theme.microSize, theme.umber, TextAlignmentOptions.Center, label, false, scale, theme);

        Button btn = root.GetComponent<Button>();
        UIKitBuilder.ConfigureNoNavButton(btn, bg);
        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(btn, bg, bImg, iconImg, tmp, null, null, root.GetComponent<CanvasGroup>());
        visual.WireSticker(faceVlg.GetComponent<RectTransform>(), null, UIButtonVisual.PressStyle.BorderlessTap, null);
        return visual;
    }

    private static GameObject BuildToastOverlay(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Widget_ToastOverlay", safe, typeof(RectTransform), typeof(ToastOverlayView));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());

        GameObject pill = UIKitBuilder.CreateChild("ToastPill", host.transform, typeof(Image), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        var pRect = pill.GetComponent<RectTransform>();
        pRect.anchorMin = pRect.anchorMax = pRect.pivot = new Vector2(0.5f, 1f);
        pRect.anchoredPosition = new Vector2(0f, -140f);
        var bg = pill.GetComponent<Image>();
        bg.sprite = theme.cardSprite;
        bg.type = Image.Type.Sliced;
        bg.color = theme.darkRoast;
        bg.raycastTarget = false;

        GameObject border = UIKitBuilder.CreateChild("Border", pill.transform, typeof(Image), typeof(LayoutElement));
        border.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(border.GetComponent<RectTransform>());
        var bImg = border.GetComponent<Image>();
        bImg.sprite = theme.cardOutlineSprite;
        bImg.type = Image.Type.Sliced;
        bImg.color = theme.darkRoast;
        bImg.raycastTarget = false;

        pill.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(36, 36, 18, 18);
        pill.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        pill.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        TMP_Text label = UIKitBuilder.CreateLabel("Message", pill.transform, theme.fontBold, theme.captionSize, theme.ivory, TextAlignmentOptions.Center, "Toast", false, scale, theme);
        pill.SetActive(false);

        host.GetComponent<ToastOverlayView>().Wire(coord, pill, pRect, pill.GetComponent<CanvasGroup>(), bg, bImg, label);
        return host;
    }

    private static GameObject SaveModulePrefab(GameObject obj, string assetPath)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, assetPath);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    private static void WireRootHudFromModules(
        Transform safe, GameObject canvasObj,
        GameObject scanPrefab, GameObject tabPrefab, GameObject helpPrefab, GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio)
    {
        GameObject scan = (GameObject)PrefabUtility.InstantiatePrefab(scanPrefab, safe);
        GameObject tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, safe);
        GameObject help = (GameObject)PrefabUtility.InstantiatePrefab(helpPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        BindCoordinator(scan.GetComponent<ScanOverlayView>(), coord);
        BindCoordinator(tab.GetComponent<BottomTabBarView>(), coord);
        BindCoordinator(help.GetComponent<HelpScreenView>(), coord);
        BindCoordinator(toast.GetComponent<ToastOverlayView>(), coord);

        foreach (UIAccordionItem acc in help.GetComponentsInChildren<UIAccordionItem>(true))
        {
            var accSo = new SerializedObject(acc);
            accSo.FindProperty("audioPlayer").objectReferenceValue = audio;
            accSo.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void BindCoordinator(Object target, PlantARHudCoordinator coord)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty("coordinator");
        if (prop != null)
        {
            prop.objectReferenceValue = coord;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireIntoScene(UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        BeanImageTracker tracker = roots.SelectMany(r => r.GetComponentsInChildren<BeanImageTracker>(true)).Single();

        EventSystem[] eventSystems = Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include);
        if (eventSystems.Length == 0)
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

    private static void VerifyPhase2Instance(UITheme theme)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        try
        {
            var canvas = instance.GetComponent<Canvas>();
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var progress = instance.GetComponent<PlayerProgressStore>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var scan = instance.GetComponentInChildren<ScanOverlayView>(true);
            var help = instance.GetComponentInChildren<HelpScreenView>(true);
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

            Invoke(progress, "Awake");
            Invoke(coord, "Awake");
            Invoke(help, "Awake");
            Invoke(toast, "Awake");
            Invoke(coord, "OnEnable");
            Invoke(scan, "OnEnable");
            Invoke(help, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(toast, "OnEnable");
            progress.ResetPillar(ProgressPillar.All, results);

            // 1. Scan Idle state: BottomTabBar must stay hidden, HelpBtn raycastable
            var scanHelpBtn = scan.transform.Find("VisualRoot/HelpBtn")?.GetComponent<Button>()
                ?? throw new InvalidOperationException("ScanOverlay missing VisualRoot/HelpBtn.");
            var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject;
            if (tabBarRoot != null && tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase2] BottomTabBar must remain hidden on ScanOverlay.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, scanHelpBtn);
            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase2_scan_idle.png", theme.darkRoast);

            // 2. Scan Detecting state capture
            scan.SetDetectingState(true);
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase2_scan_detecting.png", theme.darkRoast);

            // 3. SoftLocked Quiz tab toast check (tabBar uses SoftLocked so click still emits lock toast)
            var quizBtn = tabBar.transform.Find("TabBarRoot/TabQuiz")?.GetComponent<UIButtonVisual>();
            if (quizBtn == null || quizBtn.CurrentState != UIButtonVisual.InteractionState.SoftLocked)
                throw new InvalidOperationException("[Phase2] Quiz tab must be SoftLocked when 0 conditions are saved.");
            quizBtn.Button.onClick.Invoke();
            if (!toast.IsShowing || toast.CurrentMessage != coord.Text.toasts.saveOneToUnlockQuiz)
                throw new InvalidOperationException($"[Phase2] Locked Quiz tap expected toast '{coord.Text.toasts.saveOneToUnlockQuiz}', got '{toast.CurrentMessage}'.");

            // 4. Help Screen open, ScrollRect/Viewport, Accordion heights, Containment & Raycast
            coord.OpenSheet(HudSheet.Help);
            GameObject helpVisual = help.transform.Find("VisualRoot")?.gameObject
                ?? throw new InvalidOperationException("HelpScreen missing VisualRoot.");
            var helpBack = helpVisual.transform.Find("TopBar/BackBtn")?.GetComponent<Button>()
                ?? throw new InvalidOperationException("HelpScreen missing BackBtn.");
            var helpScroll = helpVisual.transform.Find("HelpScroll")?.GetComponent<ScrollRect>()
                ?? throw new InvalidOperationException("HelpScreen missing HelpScroll.");
            if (helpScroll.viewport == null || helpScroll.content == null || !helpScroll.GetComponent<Image>().raycastTarget)
                throw new InvalidOperationException("[Phase2] HelpScroll must have valid viewport, content, and raycastable clear Image.");

            var firstAccordion = help.GetComponentInChildren<UIAccordionItem>(true);
            if (firstAccordion == null || !firstAccordion.IsExpanded)
                throw new InvalidOperationException("[Phase2] Help Step 0 accordion must start expanded.");

            var step0Hdr = helpScroll.content.Find("HelpStep_0/Face/Header_0")?.GetComponent<Button>();
            UIValidationHarness.AssertChildrenInsideContainer((RectTransform)helpScroll.content,
                (RectTransform)helpScroll.content.Find("ReferenceMarkerCard"),
                (RectTransform)helpScroll.content.Find("HelpStep_0"));
            UIValidationHarness.AssertButtonsRaycastable(canvas, helpBack, step0Hdr);
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase2_help_screen.png", theme.parchment);

            // 5. Closing Help must cleanly restore ScanOverlay (host never self-deactivates)
            helpBack.onClick.Invoke();
            GameObject scanVisual = scan.transform.Find("VisualRoot")?.gameObject;
            if (scanVisual == null || !scanVisual.activeSelf || helpVisual.activeSelf)
                throw new InvalidOperationException("[Phase2] Closing HelpScreen must cleanly restore ScanOverlay/VisualRoot.");

            Debug.Log($"[Phase2 Gate] PASS — Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}");
            EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p3));
        }
        finally
        {
            Object.DestroyImmediate(instance);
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

## Step 2.7 — Run Phase 2 Verification Gate & Visual Inspection
1. Wait for Unity to compile (`0` errors in Console).
2. Click **`PlantGrowth → UI → Phase 2 - Build & Verify Gate`**.
3. Confirm Console prints **`[Phase2 Gate] PASS`**, and inspect all 3 PNGs in `Tools/VerificationCaptures/`:
   - **`phase2_scan_idle.png`:**
     - Framing reticle has **inward-facing** Chestnut corners (`┌ ┐ └ ┘`) surrounding the dashed `MarkerGhostCard`.
     - Honey Help FAB sits in the top-right corner.
     - No BottomTabBar appears on Scan (matching `UI_DESIGN_SPEC.md` View 0).
   - **`phase2_scan_detecting.png`:**
     - Sand Wash `DetectingPill` with pulse dot replaces `IdlePromptCard`.
   - **`phase2_help_screen.png`:**
     - Top bar shows Ivory/Moss `Back` button, Chestnut `"AR Guide & Help"`, and horizontal Sandstone divider.
     - `ReferenceMarkerCard` displays `mungbean_target.jpg`.
     - All 4 Help accordion chevrons sit flush right inside their cards, and Step 0 shows both its body copy and the dashed `16:9` placeholder box cleanly inside the card bounds.

---

## Step 2.8 — Live Play Mode Smoke Test
1. Press **Play** in Unity Editor (with `AR_BeanTracking.unity` open):
   - Verify `ScanOverlay` appears cleanly over the camera feed with the reticle breathing smoothly.
   - Tap **Help (`?`)** -> `HelpScreen` slides in smoothly; scroll up/down with the mouse/touch; tap Steps 0–3 to verify `0.24s` accordion height transitions and chevron flips (`0° ↔ 180°`).
   - Tap **Back (`←`)** -> returns cleanly to `ScanOverlay`.
2. Exit Play Mode and inspect `Tools/VerificationCaptures` (`0` errors in Console).

Once Step 2.7 and Step 2.8 pass cleanly, you are ready for **Phase 3 (Active AR Workspace, Hotspots, & 3 FAB Popovers)**!
