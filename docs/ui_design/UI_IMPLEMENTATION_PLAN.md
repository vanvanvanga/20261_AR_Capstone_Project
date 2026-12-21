# Unity UI Implementation Plan — PlantGrowth AR (`Earth/Botanical Flat-Sticker System`)

> [!NOTE]
> **Current Progress — Phase 6.2 Steps A–D Complete (`Step E` Next):** Phases 1–5 + Phase 6.1 baseline and **Phase 6.2 Steps A, B, C & D are COMPLETE & VERIFIED** in Unity `6000.6.4f1` (`PlantARHudCanvas.prefab` & `AR_BeanTracking.unity` rebuilt with full 17-screen spec alignment, rounded sticker FABs, Earth/Botanical color/border tokens, `UIScaledElement` auto-wiring across labels/buttons/FABs/tab bar, and optional audio polish hooks; `BuildUIFoundation.BuildAll` + `BuildPlantGrowthUI.BuildAll` exited `0`). **Next step to execute: Phase 6.2 Step E (Multi-Scale, Audio Override & Device QA Verification).**

Target Unity project: `PlantGrowth_AR` (`Unity 6000.6.4f1`, URP `17.6.0`, uGUI `2.6.0`, TextMeshPro, AR Foundation `6.6.2` / ARCore `6.6.2`, New Input System `1.20.0`)  
Target preview reference: `PlantGrowthPreviews/plant_growth_design_system_preview.html` (commit `52395a9`) & `UI_ANIMATIONS.md`  
Target device baseline: `1280 × 2772` portrait (`19.5:9`), `CanvasScaler` Scale With Screen Size (`1280 × 2772`, `Match = 0` Width-matched; **`3.678×`** ratio from the preview's `348px` inner CSS viewport), `Screen.safeArea` insets (handling punch-hole/notch + 3-button nav / gesture bar).

---

## 0. Unity vs. Interactive Preview Fidelity Assessment

Overall realistic parity achievable in Unity on a `1280 × 2772` Android device is **~90–95%** visual, proportional, and behavioral fidelity against [plant_growth_design_system_preview.html](file:///C:/Users/Nguy%E1%BB%85n%20H%E1%BB%93ng%20V%C3%A2n/.gemini/antigravity/brain/c40b037d-6401-4458-890e-9ba5de67c347/plant_growth_design_system_preview.html) (up from ~80% with procedural SDF sprites and static flat fills):

| # | UI Dimension | Parity Rating | Why / Unity Gap vs. Solution |
| --- | --- | --- | --- |
| **1** | **Flat-Sticker Palette, Borders & Tactile Lip Press** | **~99%** | Exact sRGB `Color32` mapping + 2-layer `Lip` / `Face` downward dip + `BorderlessTap` motion replicate CSS `border-bottom-width` & `translateY` without blur/shadow artifacts. |
| **2** | **Nunito & Nunito Sans Typography + Tabular Numbers** | **~98%** | Identical `.ttf` SDF `TMP_FontAsset` fonts (`Nunito` 700/800/900, `Nunito Sans` 500/700/800), uppercase tracking, and `<mspace>` tabular counters, driven from `UIScaleConfig`. |
| **3** | **Icons & Multi-Color Vector Illustrations** | **~75% → ~98%** | Simple procedural C# SDF shapes deviate slightly in silhouette/curve weight from hand-crafted SVG icons (`Star`, `Trophy`, `QuizHero`, `Camera`, `LeafHero`). Rasterizing the HTML preview's exact inline SVGs into `256×256` RGBA PNG sprites (or SVG vector import) closes this to ~98%. |
| **4** | **Proportional Layout, Flex/Grid Sizing & Text Wrapping** | **~92%** | Applying the exact **`3.678×` (`1280 / 348`)** scale factor + `UIScaleConfig` `em` multipliers + `pixelsPerUnitMultiplier` on 9-sliced radii + dynamic TMP preferred-height measurement matches nearly identically; minor edge variance occurs only where browser CSS subpixel text wrap differs slightly from TMP kerning. |
| **5** | **Screen Transitions, Staggers, Mask Reveal & Error Shake** | **~97%** | `UIScreenRouter` sibling stages, `RectMask2D` clip reveal, and unscaled-time easing coroutines match the HTML CSS keyframes and JS staggered timers within 1 frame. |
| **6** | **Zoom Drawer Stationary Thumb Anchor** | **~96%** | Computing the drawer's vertical `anchoredPosition` dynamically from `zoomScale` keeps the `[🔍+]` thumb fixed in screen coordinates while sliding the `1.0×–3.0×` track around it. |
| **7** | **Snap-to-Gallery Screenshot Fly-In** | **~94%** | Capturing the AR camera / screen (`ScreenCapture` or camera `RenderTexture`) + Warm Ivory flash (`0.16s`) + flying thumbnail shrinking into `GalleryButton` + catch-bump & badge pop matches DOM cloning closely (depends only on synchronous frame read timing). |
| **8** | **Liquid Trophy Wave Animation** | **~75% → ~95%** | A simple `Image.FillMethod.Vertical` looks flat; upgrading to a trophy `Mask` housing two horizontally scrolling seamless wave `RawImage`s drifting in opposite directions (`2.6s` & `3.8s`) reproduces the fluid HTML animation. |
| **9** | **Takeaway Conclusion Spoiler Blur** | **~88% / ~97%** | Without a custom URP blur shader, a dense Parchment frosted scrim + eye badge gives ~88% match; adding a lightweight Kawase/box blur UI material reaches ~97%. |
| **10** | **AR Viewport & Hardware Safe Area** | **Intentional Upgrade** | Live ARCore camera feed, real 3D bean growth meshes, and physical Android `Screen.safeArea` punch-hole / navigation bar insets supersede the HTML mockup's simulated camera backdrop and toggleable soft nav bar. |

---

## Architecture Overview & Existing Codebase Alignment

Rather than replacing the existing modular Editor-generated UI architecture, extend the current `PlantGrowth.UI` runtime scripts and `BuildUIFoundation` / `BuildPhase*` / `VerifyPhase5UI` pipeline:

- **Existing Core to Evolve:**
  - [UITheme.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UITheme.cs) & [PlantGrowthUITheme.asset](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/UI/PlantGrowth/PlantGrowthUITheme.asset)
  - [PlantARHudState.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/PlantARHudState.cs) & [PlantARHudCoordinator.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/PlantARHudCoordinator.cs)
  - [UITransitionHelper.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UITransitionHelper.cs) & [UIButtonVisual.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UIButtonVisual.cs)
  - [ExperimentResultManager.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/ExperimentResultManager.cs)
  - [PlantQuiz.json](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Resources/PlantQuiz.json) (quiz items) + new **`UITextCatalog.cs` / `PlantGrowthUIText.asset` & `Assets/Resources/PlantUIText.json`** (all non-quiz UI copy, editable directly in Inspector or JSON)
  - [BuildUIFoundation.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/BuildUIFoundation.cs), [BuildPhase2Hud.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/BuildPhase2Hud.cs), [BuildPhase3ViewportTools.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/BuildPhase3ViewportTools.cs), [BuildPhase4Modals.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/BuildPhase4Modals.cs), [VerifyPhase5UI.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/VerifyPhase5UI.cs)

> [!IMPORTANT]
> The current Unity `UITheme.cs` uses the legacy dark-emerald translucent HUD palette (`16,28,22,204` frosted surfaces, `#22A06B` emerald, `#6366F1` indigo quiz). **Phase 1 swaps `UITheme` completely to the Earth/Botanical Flat-Sticker Design System** (solid Warm Parchment / Warm Ivory surfaces, `2px` border + `4px` bottom lip, zero blur/drop shadows/gradients).

---

## Phase 1 — Visual Design System (`UITheme`, Fonts, Flat-Sticker Shapes & Icons)

### 1.1 Color Token Migration in `UITheme.cs`
Replace/expand color fields on `UITheme` (preserving backward-compatible getters only temporarily while migrating views) with exact sRGB `Color32` tokens:

| Token Group | Field | Hex | RGBA (`Color32`) | Role |
| --- | --- | --- | --- | --- |
| **Canvases & Cards** | `parchment` | `#FAF6F0` | `250, 246, 240, 255` | Full-screen backgrounds (Gallery, Compare, Quiz, Progress, Help) |
| | `ivory` | `#FFFDF9` | `255, 253, 249, 255` | Sticker cards, HUD strips, drawers, inactive option tiles |
| | `sandWash` | `#F3E2CE` | `243, 226, 206, 255` | Active tab tint, selected Gallery card, Quiz Results top card, Replay pill |
| | `darkRoast` | `#26180F` | `38, 24, 15, 255` | Toasts (border matches fill), Zoom readout badge, modal scrim (`alpha 173`) |
| **Ink & Borders** | `espresso` | `#3B2A1E` | `59, 42, 30, 255` | Primary ink & headings (`13.46:1` on Ivory) |
| | `umber` | `#705A47` | `112, 90, 71, 255` | Secondary body copy, chevron, notches (`6.37:1`) |
| | `taupe` | `#B8A592` | `184, 165, 146, 255` | Outlined button strokes, slider rails, locked borders |
| | `sandstone` | `#E3D6C6` | `227, 214, 198, 255` | Card strokes, dividers, disabled button fill (`#9C8B7A` ink @ `0.6` alpha) |
| | `mutedStone` | `#9C8B7A` | `156, 139, 122, 255` | Disabled / locked icon & label ink |
| **Primary Chestnut** | `chestnut` | `#8F4F20` | `143, 79, 32, 255` | Primary CTAs, Display section titles, Quiz progress fill, Save shutter |
| | `walnut` | `#683714` | `104, 55, 20, 255` | `4px` primary button bottom lip, active tab ink |
| | `caramel` | `#D99B66` | `217, 155, 102, 255` | Progress highlight stripe, Help spotlight accents |
| **Botanical Moss** | `moss` | `#4A7C38` | `74, 124, 56, 255` | Secondary CTA ink, Parts FAB, Speed pill, Correct circle badge, Healthy leaf |
| | `mossDark` | `#365E27` | `54, 94, 39, 255` | Moss text on light, Correct feedback lip |
| | `mossWash` | `#E5F2DC` | `229, 242, 220, 255` | Correct feedback drawer, Parts FAB idle fill, Takeaway card |
| **Accents & Comparison** | `sienna` / `siennaDark` / `siennaTint` | `#B8531E` / `#8A3A10` / `#FFF5EC` | `184,83,30` / `138,58,16` / `255,245,236` | Comparison Series A, Conditions FAB |
| | `slateBlue` / `slateBlueDark` / `slateBlueTint` | `#2B7A9E` / `#1B5A78` / `#E0F1F8` | `43,122,158` / `27,90,120` / `224,241,248` | Comparison Series B, Water icons, Zoom FAB, Toggle Hotspots icon |
| | `honeyGold` / `honeyDark` / `honeyTint` | `#E5A000` / `#9E6300` / `#FEF3D1` | `229,160,0` / `158,99,0` / `254,243,209` | Help button, Gallery icon, Light icons, Trophy liquid, Celebration medallion |
| | `starGold` / `starStroke` | `#F2B705` / `#B87B00` | `242,183,5` / `184,123,0` | Earned Quiz Results stars (`#FFF2BD` highlight streak) |
| | `brickRed` / `brickDark` / `brickTint` | `#C93B33` / `#A12A24` / `#FDE4E1` | `201,59,51` / `161,42,36` / `253,228,225` | Lives hearts, Incorrect feedback, Multi-delete mode, Reset Danger CTA |
| **Gallery Leaf States** | `leafPale` / `leafPaleStroke` | `#F4E8AB` / `#B88914` | — | Etiolated No Light leaf |
| | `leafStunted` | `#C46326` | — | Excess Water badge color |

### 1.2 Typography Setup (Nunito + Nunito Sans)
- Add `.ttf` files for **Nunito** (`700`, `800`, `900`) and **Nunito Sans** (`500`, `700`) under `Assets/UI/PlantGrowth/Fonts/`.
- Generate SDF `TMP_FontAsset` assets via `BuildUIFoundation.cs` (`fontDisplayNunito`, `fontBodyRegular500`, `fontBodyBold700`).
- **Unity `1280×2772` Scale Mapping** (scaled `~3x` from CSS logical `375–420px` phone width so physical proportions match):
  - Display Headings (`duo-display`, Nunito 900, `-0.02em` character spacing): `56–64f` (Quiz result score `112f`), Card Titles `44–48f`.
  - Section Subheadings / Questions (`duo-heading`, Nunito Sans 700): `42–54f` (Active Quiz question text `54f`, option tiles `40f`).
  - Body / Descriptions (`duo-body`, Nunito Sans 500, `1.2x–1.35x` line height): `38–42f`.
  - Nav / CTA Labels (`duo-nav-label`, Nunito Sans 700, `UPPERCASE`, tracking `+5.3`): `38–42f`.
  - Captions / Counters (`ar-tabular`, fixed advance via `<mspace=0.6em>` or TMP font metric override): `34–38f`.

### 1.3 Flat-Sticker Shapes & Icon Sprite Generation (`BuildUIFoundation.cs`)
- **9-Sliced Sticker Prefabs (Zero Blur / Drop Shadow):**
  - Replace single-layer cards with a **2-part flat-sticker prefab** (`UI_StickerCard`, `UI_StickerButton`, `UI_StickerTile`):
    - **Base / Lip Graphic (`Image` bottom layer):** `Surface_StickerFill_24` (9-sliced rounded `36px` radius at `1280px` width ≈ `12px` logical), tinted to lip color (`#683714`, `#B8A592`, `#D2C0AA`, etc.), stretched `bottom = -LipHeight` (`12px` at `1280w` ≈ `4px` logical).
    - **Face Graphic (`Image` top layer):** Fill + `6px` crisp stroke (`Surface_StickerFace_24`) that shifts downward by `+6px` (`2px` logical) while lip stays anchored—giving identical CSS `:active { translateY(2px); border-bottom-width: 2px; }` key-press physicality without stretching 9-slice borders.
- **New/Updated Crisp Procedural SDF Icons in `BuildUIFoundation.cs` (`128×128` PNGs):**
  - Keep existing `Leaf`, `WaterDrop`, `WaterOff`, `WaterExcess`, `Sun`, `Moon`, `Play`, `Pause`, `Replay`/`Reset`, `Compare`, `Quiz`, `Hotspot`, `Help`, `Check`, `Close`, `ChevronDown`, `Warning`.
  - Add / update sprites required by the final design:
    - `Icon_ZoomPlus` (magnifying glass + `+` inside lens)
    - `Icon_HotspotOff` (hotspot + diagonal slash)
    - `Icon_PartsStack` (two diagonal stacked hotspot icons)
    - `Icon_Sliders` (3 horizontal/vertical slider tracks for Conditions FAB)
    - `Icon_Camera` (shutter icon replacing old `Icon_Save` checkmark/floppy in Save bar & inline prompt)
    - `Icon_Gallery` (framed mountain landscape gallery icon)
    - `Icon_Trophy` (outlined tab icon) + `Icon_TrophyHero` (`48×48` multi-color filled gold trophy, unboxed) + `Icon_TrophyLiquidMask` (vessel fill mask for Progress trophy)
    - `Icon_QuizHero` (`48×48` multi-color filled clipboard + Moss check circle, unboxed)
    - `Icon_StarEarned` & `Icon_StarEmpty` (rounded-corner 5-point stars + lip + highlight streak)
    - `Icon_HeartFull`, `Icon_HeartEmpty`, `Icon_HeartBroken` (filled cracked heart + bottom lip)
    - `Icon_CheckFilled` & `Icon_CloseFilled` (`24×24` solid Moss/Brick circle + thick Ivory check/X)
    - `Icon_LeafHeroFilled` (filled leaf blade + midrib + highlight streak for Comparison cards)
    - `Icon_Clock`, `Icon_Sparkles`, `Icon_Lock`, `Icon_Trash`, `Icon_Back`, `Icon_Eye`, `Icon_EyeOff`.

### 1.4 Editable UI Text Catalog (`UITextCatalog.cs` + `PlantUIText.json`)
Centralize every user-facing string (titles, subtitles, stage narrations, anatomy descriptions, button labels, tooltips, help steps, toasts, confirmation prompts, and celebration messages) outside view scripts so all copy is directly editable in Unity without touching code:
- **JSON Source (`Assets/Resources/PlantUIText.json`):** Mirroring [PlantQuiz.json](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Resources/PlantQuiz.json), store UTF-8 JSON grouped into typed sections:
  - `tabs`: `arLab`, `quiz`, `progress`
  - `scan`: `detecting`, `idlePrompt`, `markerDetected`, `markerLost`, `trackingLostBanner`
  - `arHud`: `dayLabel`, `daySummaryFormat` (`"Day {0}"`), `dayStageFormat` (`"Day {0} · {1}"`), `saveReadyPrompt`, `partsTitleFormat` (`"Parts ({0}/5)"`), `undiscoveredPart`, `restartTooltip`, `alreadyDay0Toast`
  - `stages`: 4/5 growth stage titles & narration descriptions (`Seed Hydration`, `Radicle Emergence`, `Root Development`, `Sprout Formation Lit/Dark`, `Seed at Rest`)
  - `parts`: id-keyed (`SeedCoat`, `Root`, `LateralRoots`, `Hypocotyl`, `Cotyledons`) names, `earlyName` (`"Radicle"`), and anatomical descriptions
  - `conditions`: `modalTitle`, `resetNotice`, `waterPrefix`, `lightPrefix`, `waterLevels` (`"No Water"`, `"Adequate"`, `"Excess"`), `lightLevels` (`"No Light"`, `"Adequate"`), `cancel`, `done`
  - `gallery`: `title`, `edit`, `cancel`, `deleteTitle`, `all`, `none`, `deleteCountFormat`, `emptyTitle`, `emptyBody`, `backToAr`, `progressHintFormat`, `selectedToDeleteFormat`, `compare`, `lockedSlot`, health labels (`Thriving Sprout`, `Etiolated (Pale & Tall)`, `Stunted Root Only`, `Dormant Seed`)
  - `comparison`: `title`, `metricsTitle`, `waterLabels`, `lightLabels`, `metricNames`, `takeawayTitle`, `hide`, `tapToReveal`, `takeawayBodyFormat`
  - `quiz`: `title`, `confirmTitle`, `confirmSubtitle`, `livesChipFormat`, `questionsChipFormat`, `timedChip`, `startQuiz`, `notNow`, `reviewTitle`, `reviewSubtitle`, `lastAttempt`, `bestScore`, `personalBest`, `tryAgain`, `backToAr`, `exitTitle`, `exitBody`, `exitConfirm`, `outOfLivesTitle`, `outOfLivesBodyFormat`, `correctTitle`, `incorrectTitleFormat`, `outOfLivesFeedback`, `continueBtn`, `finishBtn`, `seeResultBtn`
  - `progress`: `title`, `celebrateBtn`, `overallLabel`, `allMastered`, `milestonesCountFormat`, pillar titles & reset labels
  - `help`: `title`, `markerCardTitle`, `markerCardSubtitle`, 4 step items (`title`, `body`, `imagePlaceholderTitle`, `imagePlaceholderCaption`)
  - `system` & `dialogs` & `toasts` & `celebrations`: Camera Permission / Denied / Unsupported / App Closed, delete/reset confirmation copy, status toasts (`Pause playback first`, `Save 1 condition first to unlock Quiz`, `Part Discovered ({0}/5)`, etc.), and milestone celebration titles/subtitles.
- **Editor-Editable ScriptableObject (`Assets/Scripts/PlantGrowth/UI/UITextCatalog.cs` -> `Assets/UI/PlantGrowth/PlantGrowthUIText.asset`):**
  - `[CreateAssetMenu(menuName = "PlantGrowth/UI Text Catalog", fileName = "PlantGrowthUIText")]` containing matching `[Serializable]` section structs with `[TextArea(2, 4)]` attributes on multi-line copy so designers can edit text directly in the **Unity Inspector** OR in `PlantUIText.json`.
  - Include `[ContextMenu("Import from PlantUIText.json")]` & `[ContextMenu("Export to PlantUIText.json")]` helpers (and `Format(template, params object[] args)` safe wrapper) plus `Resources.Load<TextAsset>("PlantUIText")` runtime fallback if no asset is assigned.
  - Wire `[SerializeField] private UITextCatalog textCatalog;` on `PlantARHudCoordinator` (alongside `UITheme`) and expose `coordinator.Text` to every view.

### 1.5 Base Font Size & Relative Scaling Config (`UIScaleConfig.cs` + `PlantUIScaleConfig.json`)
Centralize typography and proportional layout dimensions so adjusting `baseFontSize` cleanly scales related text tiers, spacing, borders, icons, and element heights proportionally on `1280 × 2772`:
- **Config Files:**
  - `Assets/Resources/PlantUIScaleConfig.json` (human-editable JSON loaded at runtime fallback or imported in Editor)
  - `Assets/Scripts/PlantGrowth/UI/UIScaleConfig.cs` (`ScriptableObject` -> `Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset`) with `[ContextMenu("Import from PlantUIScaleConfig.json")]` and `[ContextMenu("Export to PlantUIScaleConfig.json")]`.
- **Root Scale Controls:**
  - `baseFontSize` (default `44f` at `1280w` ≈ `12px × 3.678`, Inspector range `28f–64f`)
  - `referenceBaseFontSize` (`44f`), `globalScaleMultiplier` (`1.0f`), `scaleLayoutWithFont` (`bool = true`), and **`minTouchTargetPx` (`96f` hard minimum floor)** so shrinking fonts never violates mobile touch ergonomics.
- **Relative `em` Typography & Layout Multipliers (all evaluated as `baseFontSize * multiplier * globalScaleMultiplier`):**
  - **Typography Tiers:** `displayScoreEm` (`2.55`), `displayEm` (`1.27`), `titleEm` (`1.09`), `headingEm` (`0.91`), `bodyEm` (`0.82`), `labelEm` (`0.77`), `captionEm` (`0.68`), `microEm` (`0.55`).
  - **Proportional Layout Metrics (when `scaleLayoutWithFont` is enabled):** `cardPaddingEm` (`0.64`), `elementGapEm` (`0.36`), `borderWidthEm` (`0.14`, clamped `>= 4px`), `stickerLipEm` (`0.23`, clamped `>= 6px`), `cornerRadiusEm` (`0.68`), `iconSmallEm` (`0.77`), `iconMediumEm` (`1.09`), `iconHeroEm` (`3.10`), `buttonHeightEm` (`2.36`, clamped `>= minTouchTargetPx`), `fabSizeEm` (`2.36`, clamped `>= minTouchTargetPx`), `tabBarHeightEm` (`3.10`).
- **Propagation Pipeline:**
  - Add `UITheme.ApplyScaleConfig(UIScaleConfig config)` to recompute `UITheme` typography sizes and layout metrics in one call.
  - Add a lightweight `UIScaledElement` helper component (tagged with role enum: `DisplayScore`, `Display`, `Title`, `Heading`, `Body`, `Label`, `Caption`, `Micro`, `CardContainer`, `StickerButton`, `IconGlyph`) that subscribes to `UIScaleConfig` changes on `OnEnable` / Editor `Rebuild`, rescaling TMP `fontSize`, `LayoutElement` dimensions, `LayoutGroup` padding/spacing, and 9-slice `Image.pixelsPerUnitMultiplier` proportionally.

---

## Phase 2 — Audio System (`UIAudioPlayer.cs` + `UISoundCatalog` Custom Overrides)

Keep `UIAudioPlayer` zero-dependency out of the box with crisp procedural PCM synthesis, while allowing custom `.wav` / `.ogg` / `.mp3` `AudioClip` replacements at any time without editing code:

### 2.1 Custom Sound Catalog (`UISoundCatalog.cs` -> `PlantGrowthUISounds.asset`)
- Create `Assets/Scripts/PlantGrowth/UI/UISoundCatalog.cs` (`ScriptableObject` saved at `Assets/UI/PlantGrowth/PlantGrowthUISounds.asset`) referenced via `[SerializeField] private UISoundCatalog soundCatalog;` on `UIAudioPlayer` (plus optional `Assets/Resources/Audio/` drop-in auto-lookup when a slot is empty).
- `[Serializable] public struct SoundCueSlot`: `public AudioClip customClip; [Range(0f, 2f)] public float volumeScale; [Range(0.5f, 1.5f)] public float pitchScale;`.
- Global toggle `bool useCustomAudioOverrides = true;` and `float masterVolume = 0.9f`.
- **Configurable Cue Slots:**
  - Core simulation & quiz cues: `cameraSnap`, `quizCorrect`, `quizIncorrect`, `quizStarEarned1`, `quizStarEarned2`, `quizStarEarned3`, `quizStarEmpty`, `scoreTick`, `scoreLanding`, `outOfLives`, `celebrationFanfare`.
  - Optional tactile micro-cues (silent by default unless user drops a custom clip): `buttonPress`, `modalOpen`, `accordionToggle`, `toastShow`.
- **Playback Resolution Rule:** For every `Play*()` method on `UIAudioPlayer`, check if `soundCatalog != null && soundCatalog.useCustomAudioOverrides && slot.customClip != null`; if so, play `slot.customClip` via `AudioSource.PlayOneShot(clip, masterVolume * slot.volumeScale)` with `pitchScale`! Otherwise seamlessly play the procedural `44.1 kHz` PCM fallback clip. Include `[ContextMenu]` preview/test helpers in Inspector.

### 2.2 Procedural PCM Fallback Specs (`AudioClip.Create`)

| Method / Cue Slot | Stimulus | Synthesis Spec (`44.1 kHz` float PCM) |
| --- | --- | --- |
| `PlayCameraSnap()` / `cameraSnap` | Save / Snap shutter tapped | **4-layer DSLR shutter:** `2200 Hz` (`0.00s`, `peak 0.24`) & `3200 Hz` (`+0.055s`, `peak 0.18`) `Q=1.4` `45ms` bandpass noise bursts + `sine` thump `180 → 70 Hz` (`0.00s`, `30ms`) + `880 Hz` A5 `triangle` ping (`+0.060s`, `55ms` decay) |
| `PlayQuizFeedback(bool)` / `quizCorrect`, `quizIncorrect` | Selecting quiz option | **True:** `triangle` C5 (`523.25 Hz`), E5 (`659.25 Hz` `+70ms`), G5 (`783.99 Hz` `+140ms`). **False:** `triangle` Eb4 (`311.13 Hz`), Bb3 (`233.08 Hz` `+110ms`) |
| `PlayQuizStarSequence(int)` / `quizStarEarned1..3`, `quizStarEmpty` | Entering Quiz Summary | Schedules 3 hits at `0.12s`, `0.38s`, `0.64s`: earned = `triangle` (`523.25`, `659.25`, `783.99 Hz`) + `sine` octave (`1046.5`, `1318.5`, `1567.98 Hz`); unearned = soft `220 Hz` `sine` tap |
| `PlayScoreTick(float)` & `PlayScoreLanding()` / `scoreTick`, `scoreLanding` | Summary score count-up (`1.16s → 1.74s`) | Throttled every `≥ 48ms` rising `triangle` blip (`680 + progress01 * 360 Hz`, `70ms`), ending on `1174.66 Hz` D6 chime |
| `PlayOutOfLivesSequence()` / `outOfLives` | Entering Out of Lives | 3 descending `triangle` notes at `0.12s` (`392.00 Hz` G4), `0.36s` (`329.63 Hz` E4), `0.60s` (`261.63 Hz` C4) |
| `PlayCelebrationFanfare()` / `celebrationFanfare` | Milestone Unlocked dialog opens | `triangle` C5 (`0ms`), E5 (`80ms`), G5 (`160ms`), major chord (`G4 + C6 + E6` at `250ms`), `G6` (`1567.98 Hz` at `320ms`) shimmer |

---

## Phase 3 — Motion, Transitions & Micro-Interaction Engine

Extend [UITransitionHelper.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UITransitionHelper.cs) and [UIButtonVisual.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UIButtonVisual.cs) cleanly using unscaled coroutines (zero third-party tween dependency required):

1. **Sticker Button Press (`UIStickerButton` on `UIButtonVisual`):**
   - Implement `IPointerDownHandler`, `IPointerUpHandler`, `IPointerExitHandler`.
   - **Chunky Bordered (`ar-btn-press`):** Lerp face `RectTransform` `-6px` (`2px` logical) downward over `120ms` while shrinking lip bottom exposure; ignore when `!interactable`.
   - **Borderless (`ar-tap-press`):** Lerp scale `1 → 0.98` and `y -4.5px` over `120ms` (for Replay, Gallery, Toggle Hotspots, Bottom Tabs, Accordions, Close X).
2. **Screen Stage Transitions (`UIScreenRouter`):**
   - Render incoming & outgoing screen containers as siblings under `ScreenStage` (`RectMask2D` clipped):
     - **Tab Crossfade (`AR Lab ↔ Quiz ↔ Progress`):** Simultaneous `CanvasGroup` alpha `0↔1` (`0.24s`), keeping `BottomTabBar` anchored.
     - **Gallery ↔ AR / Compare (`push` / `pop`):** Slide `±84px` (`±28px` logical) + outgoing subtle scale `1 → 0.97` (`0.26s`).
     - **Active Quiz (`quizPush` / `quizPop`):** Scale `0.95 ↔ 1` (`0.94` out) + slide `±102px` (`±34px` logical) over `0.28s`.
3. **One-Shot Choreography Controllers:**
   - **Replay CCW Spin:** Rotate Replay icon Z from `0° → +376° → +360°` (`+Z` is CCW in Unity UI) over `0.48s` (`OutBack` settle).
   - **Attention Ring Pulses:** Radial hollow ring child on Parts (`0/5`) & Save Shutter (`canSaveCurrent`) scaling `1 → 1.35` with alpha `0.48 → 0` over `2.0s` loop.
   - **Modal Pop-In / Pop-Out:** `CanvasGroup` scrim `0 → 1` (`0.18s`), panel `scale 0.92 → 1` (`0.20s` anchored at top-right / bottom-right / left-center / zoom-thumb pivot), Zoom close `1 → 0.92` (`0.17s`) before `SetActive(false)`.
   - **FAB Modal Outside-Tap Pass-Through:** Transparent `RaycastTarget` catch-layer placed **only over the AR viewport behind HUD buttons**, or a global `InputSystem` pointer-down listener checking `RectTransformUtility.RectangleContainsScreenPoint`: commits/closes Conditions & Parts modals while allowing tapped sibling buttons (`Toggle Hotspots`, `Play`, `Save`, pins) to fire in the same tap.
   - **Snap-to-Gallery Fly-In (`SnapFlyEffect`):** Trigger `ScreenCapture.CaptureScreenshotAsTexture()` (or `RenderTexture` of AR camera + UI canvas) -> flash Warm Ivory overlay (`0.16s`) -> shrink captured `RawImage` (`scale 1 → 0.08`) toward `GalleryButton`'s world position (`0.50s` ease-in-out) -> catch-bump `GalleryButton` (`0.34s`) + pop count badge (`0.36s`) and commit result save.
   - **Smooth Grid Accordions (`UIAccordionItem`):** Animate `LayoutElement.preferredHeight` + `CanvasGroup` alpha (`0.24s`) + chevron rotation (`0° ↔ 180°`) without calling full HUD rebuilds.
   - **Question Mask Reveal & Option Fade-Slide:** Question label lives inside a `RectMask2D` (`MaskWrap`); `anchoredPosition.y` animates `-48px → 0` with alpha `0 → 1` (`0.48s` at `0.12s` delay); each 2×2 option lives in an `OptionSlotWrapper` (`CanvasGroup` + offset `RectTransform`) sliding up `+54px → 0` staggered `0.30s + i * 0.08s` (`0.38s`), keeping inner `Button` transforms free for press & horizontal error shake (`±18px`, `0.38s`).
   - **Gallery & Comparison Slow Reveal + Rising Bars:** Gallery cards stagger `scale 0.84 → 1` (`0.12s + i * 0.055s`). Comparison staggers Card A (`0.18s`), Card B (`0.38s`), Metrics box (`0.60s`), `ComparisonBar` `localScale.y` (`0 → 1`, `0.64s`, `pivot = (0.5, 0)` at `0.86s + i * 0.14s` / `0.94s + i * 0.14s`), bar value text (`1.18s+`), and Takeaway wrapper (`1.48s`).
   - **Liquid Trophy (`ProgressTrophyWidget`):** `RectMask2D` or custom `UILiquidTrophy` shader/mask rising `fillY` over `0.72s` + scrolling seamlessly tiled wave `RawImage.uvRect` horizontally front (`2.6s`) & back (`3.8s` reverse).
   - **Celebration Modal Choreography:** Staggered `cel-card-pop`, rotating 8-ray flat sunburst (`RectTransform` Z rotation `25.7°/s`), ring shockwave (`0.72s`), 10 flat-color confetti `Image` pieces driven by deterministic velocity vectors + gravity (`0.95s`), twisting gold medallion (`0.56s`), and corner sparkle twinkles (`1.6s` loop).

---

## Phase 4 — State, Navigation & Persistence Upgrade

### 4.1 Extend `PlantARHudState.cs` & `PlantARHudCoordinator.cs`
- Inject `[SerializeField] private UITextCatalog textCatalog;` on `PlantARHudCoordinator` and source stage titles/descriptions from `textCatalog.stages` instead of hardcoded `StageTitles`/`StageDescriptions` arrays.
- Expand `AppScreen` / `HudSheet` routing to support the 3 top-level tabs (`ARLab`, `Quiz`, `Progress`) + sub-screens (`Scan`, `Gallery`, `Comparison`, `Help`, `SystemPopup`) + non-blocking FAB popovers (`Parts`, `Zoom`, `Conditions`).
- **Mid-Animation Pause Safety (Critical Lesson from Preview):**
  - During `Update()`, `ARHud` updates **only** timeline slider value, stage title/description text, day ticks, and pin visibility in-place—**never** recreating or toggling parent `GameObject`s of the `Play/Pause` button so pointer events always land cleanly mid-playback.
- **Availability & Grey-Out Matrix (`UIButtonVisual.SetInteractable`):**
  - While `PlaybackStatus == Playing`: grey out (`#E3D6C6` bg, `#9C8B7A` ink, `alpha 0.6`, show `"Pause playback first"` toast on tap or block interaction) **Parts FAB**, **Conditions FAB**, **Gallery**, and keep **Save** locked.
  - While `SimulatedDay == 0 && !Playing`: grey out **Replay**.
  - When `!CanSaveCurrentResult`: grey out **Save Shutter**.
  - When `savedCount == 0`: lock **Quiz** bottom tab (`lock` icon + `#9C8B7A` + toast `"Save 1 condition first to unlock Quiz"`) and **Gallery** button.
  - **Gallery:** disable `Compare` until exactly `2` selected; disable `Edit...` at `0` saved; disable `Delete (0)` until `≥ 1` selected.
  - **Progress:** disable each `Reset <pillar>` when `pct == 0` and `Reset All Progress` when `overallPct == 0`.

### 4.2 Persistence (`PlayerProgressStore.cs`) & `ExperimentResultManager.cs`
- Add `RemoveById(string id)` and `RemoveRange(IEnumerable<string> ids)` + `IsSaved(WaterCondition, LightCondition)` to `ExperimentResultManager.cs`.
- Create `PlayerProgressStore` (JSON in `Application.persistentDataPath/plantgrowth_progress.json`) persisting:
  - `exploredParts` (`HashSet<string>`, `SeedCoat`, `Root`, `LateralRoots`, `Hypocotyl`, `Cotyledons`)
  - `savedComboIds` (`List<string>` or serialized `ExperimentResult` records)
  - `quizConfirmedOnce`, `quizLastStats` (`score`, `correct`, `total`, `seconds`, `stars`), `quizBestScore`, `quizBestCorrect`, `quizBadgeEarned`
  - **Reset Quiz Rule:** Resetting the `Quiz` pillar (or `All`) clears `quizConfirmedOnce = false`, `quizLastStats = default`, `quizBestScore = 0`, `quizBestCorrect = 0`, `quizBadgeEarned = false`, returning the user to the **1st-Time Confirm** screen when opening Quiz next.

---

## Phase 5 — Screen-by-Screen Unity View Implementation (`Assets/Scripts/PlantGrowth/UI/`)

Create / refactor dedicated View scripts mirroring the preview HTML 1-to-1, binding **all** displayed copy, button labels, tooltips, narrations, and prompts dynamically from `UITextCatalog` (`PlantUIText.json`):

| # | Screen / Overlay | Unity View Class | Key Hierarchy & Behavior |
| --- | --- | --- | --- |
| **1** | **Scan & System States** | `ScanOverlayView.cs` & `SystemModalView.cs` | Unbranded camera preview with Chestnut 4-corner framing reticle, Ivory prompt card swapping to Sand Wash `"Detecting mung bean marker..."` pill (`arPulse` dot); persistent top-right Honey Help button; `SystemModalView` for Camera Permission, Permission Denied, AR Unsupported, App Exited (`Dark Roast`), and Tracking Lost centered framing banner. |
| **2** | **Active AR HUD** | `ActiveARHudView.cs` (evolves `ARHudHeaderView`, `PlaybackDockView`) | Top-left `"Marker detected"` / `"Marker not detected"` pill + top-right Honey Help button; right-edge anchored FAB column (**Parts** Moss + `partsStack` icon + `X/5` badge, **Zoom** Slate-Blue `zoomPlus` anchoring vertical `1.0×–3.0×` slider track, **Conditions** Sienna sliders); bottom stack: **Narration Box expanded by default** (`Day X · Stage` + Water/Light shaded icons + `180°` chevron + smooth accordion), Playback Bar (`Play/Pause`, Day `0–4` notches with `"Day"` label, Moss Speed pill `0.5×/1×/2×`), inline `"New condition ready! Tap [camera] to collect."` banner, and Save Bar (borderless Replay far-left, centered borderless Honey Gallery + badge, Chestnut Save camera shutter with pulse/fly-in, borderless Slate-Blue Hotspots on/off toggle). |
| **3** | **3D Hotspot Pins & FAB Modals** | `PlantHotspotsView.cs`, `PartsSheetView.cs`, `ConditionSheetView.cs` | `96×96` hit-box pins moving in sync with `PlantZoomControl`; Ivory callout card left-anchored beside tapped pin (`0/5 → 5/5` toast; `All 5 Parts Explored!` celebration queued until last pin callout closes). `PartsSheetView`: 5 expandable accordion cards + dashed `Undiscovered Part` slots + right triangular pointer to Parts FAB. `ConditionSheetView`: `"Changing conditions resets the timeline to Day 0"` header + notched discrete Water (`NoWater/Adequate/Excess`) & Light (`NoLight/Adequate`) icon-thumb tracks (`"Water: ..."`, `"Light: ..."`) + `Cancel` (restores snapshot) / `Done` + outside-tap auto-commit & pass-through. |
| **4** | **Gallery** | `GalleryView.cs` | Parchment canvas, Back button + `Gallery` header + `Edit...` button; top `"X/6 collected · Pick 2 to compare"` row + `Compare` CTA (with `Icon_Compare`, greyed until 2 picked); `2×3` grid of `6` slots (locked slots dashed; saved slots show health-shaded Leaf badge, short code `AA/AN/...`, Water/Light glyphs, health label); `550ms` long-press single delete confirm + multi-select `Delete Conditions` mode (`Cancel`, `All/None`, `Delete (N)`). Staggered reveal on entry. |
| **5** | **Comparison** | `ComparisonView.cs` | Back button -> Gallery; two side-by-side Condition Cards (`A` `#B8531E` vs `B` `#2B7A9E`) each topped with a centered **`40×40` (logical) filled Leaf hero icon**, bold `duo-display` code pill (`colA`/`colB`), Water & Light icon rows; `Metrics Comparison` card with legend swatches+text matching `colA`/`colB`, dashed grid lines, and 4 pairs of animated rising vertical bars (`Growth %`, `Root mm`, `Stem mm`, `Open %`); full-box tactile `ar-btn-press` **Takeaway Conclusion** spoiler card (`Tap to reveal takeaway` blur scrim toggle). |
| **6** | **Quiz Flow (5 Views)** | `QuizScreenView.cs` | Unified `"Mung Bean Quiz"` Parchment top bar across all sub-states. **(a) 1st-Time Confirm:** unboxed `48px` filled `QuizHero` SVG + staggered `"Ready for the Quiz?"`, `3 Lives / N Qs / Timed` chips, `Start Quiz` / `Not Now`. **(b) Return Review:** unboxed `48px` filled `TrophyHero` SVG + staggered `"Welcome Back!"`, `Last Attempt` & `Best Score` side-by-side cards (no `"pts"`, no stars), `Try Again` / `Back to AR`. **(c) Active Question:** generous `px-5` horizontal margins (`60px` at `1280w`), Back exit-confirm + chunky Chestnut progress bar with `#D99B66` highlight stripe + 3 Hearts; large display question with bottom-up mask reveal; `2×2` staggered fade-slide Ivory answer tiles (no A/B/C/D letters, wrong tile shakes); bottom feedback drawer popping up (`checkFilled` / `closeFilled` + bold `duo-display` title `-1 [heart]`, larger body explanation, `Continue`/`Finish Quiz`/`See Result`). **(d) Out of Lives:** arched `52/62/52px` filled cracked hearts + descending audio + staggered copy & buttons. **(e) Results Summary:** arched `52/62/52px` rounded gold stars + chimes → count-up score tick (`112f`) + blips → Best Score scale-in → buttons → delayed `Quiz Mastery Badge!` celebration on `100%`. |
| **7** | **Progress** | `ProgressView.cs` | Top bar matching Quiz (`"Overall Progress"` + `Celebrate` preview button); Sand Wash hero card with animated `LiquidTrophyWidget` + `Overall Completion %`; 3 pillar sticker cards (`Conditions Collected X/6`, `Plant Parts Explored X/5`, `Quiz Mastery best/total`) with chunky progress bars, completion checks, and per-pillar `Reset` buttons + bottom `Reset All Progress` button. |
| **8** | **Help** | `HelpView.cs` | Back button + `"AR Guide & Help"`; Reference Marker card; 4 smooth accordion steps (`Scan`, `Explore & Zoom`, `Conditions & Snap`, `Compare & Quiz`) each containing body text + a `16:9` dashed image placeholder frame (`Gallery` icon + step illustration title + `"Image Placeholder (16:9)"`) ready for real screenshots later. |
| **9** | **Global Overlays & Tab Bar** | `BottomTabBarView.cs`, `ToastOverlayView.cs`, `ConfirmDialogView.cs`, `CelebrationModalView.cs` | Bottom 3-tab bar (`AR LAB`, `QUIZ`, `PROGRESS`, active Sand Wash pill `#F3E2CE`, visible on AR, Quiz Confirm/Review/OutOfLives/Summary, and Progress; hidden during Active Quiz); Top Dark Roast `ToastOverlayView` (border matches `#26180F` fill); modal scrim `ConfirmDialogView`; animated `CelebrationModalView` with rays, ring, confetti, medallion, sparkles & fanfare. |

---

## Phase 6 — Editor Builder Pipeline, Spec-Driven Fidelity Refinements & Verification

### 6.1 Baseline Pipeline (`[DONE]`)
- Core scripts compiled & initial `BuildPlantGrowthUI.BuildAll` + `AR_BeanTracking.unity` scene wiring verified cleanly (`VerifyFoundation`, `PlantARHudCanvas.prefab`, 4 screen resolution profiles, and initial 15 views).

### 6.2 Spec-Driven Refinement Steps (Aligned to `UI_DESIGN_SPEC.md`)
Steps A–E track the remaining proportional, asset, motion, and verification upgrades against [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md):

- **`[DONE]` Step A — Design Specification Gate (`UI_DESIGN_SPEC.md`):**
  - Completed the 17-view proportional component ledger from `plant_growth_design_system_preview.html` (CSS px, `1280w` uPx @ `3.678×`, `em` multipliers, roles, 41 keyframes/transitions, copy matrix, and audio cues) and committed `UI_DESIGN_SPEC.md` (`95c40eb`).
- **`[DONE]` Step B — Exact Vector Assets & Scaling/Audio Configs:**
  - Created [Tools/export_preview_icons.py](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Tools/export_preview_icons.py) and exported **`45/45` `256×256` RGBA PNG sprites** matching the preview's inline SVGs (with `IsHighResIconPresent` protection in `BuildUIFoundation.cs`).
  - Implemented `UIScaleConfig.cs`, `Assets/Resources/PlantUIScaleConfig.json`, `Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset`, `UITheme.ApplyScaleConfig(...)`, and `UIScaledElement.cs` (verified across `0.85×`, `1.0×`, `1.25×` with `>= 96 uPx` touch floor).
  - Implemented `UISoundCatalog.cs`, `Assets/UI/PlantGrowth/PlantGrowthUISounds.asset`, custom `AudioClip` override resolution + Inspector audition in `UIAudioPlayer.cs`, and upgraded `BuildCameraSnapClip()` to exact 4-layer DSLR shutter synthesis (`2200/3200 Hz` bandpass noise bursts + `180→70 Hz` sine thump + `880 Hz` A5 triangle ping).
  - Wired both catalogs onto `PlantARHudCoordinator` & `UIAudioPlayer` and verified `BuildUIFoundation.BuildAll` + `BuildPlantGrowthUI.BuildAll` (`EXIT=0`).
- **`[DONE]` Step C — High-Fidelity Motion & Component Parity Upgrades:**
  - Upgraded **Liquid Trophy** (`ProgressView`) to a masked vessel with two counter-scrolling wave `RawImage`s (`2.6s` front / `3.8s` reverse back) + `0.72s` fill rise (`68px → fillY`).
  - Upgraded **Snap-to-Gallery** (`ActiveARHudView`) to capture live camera/UI frame + Warm Ivory flash (`0.16s`) + shrink-fly (`0.50s`) into `GalleryButton`, holding Gallery count increment until **after** flight lands, then triggering catch-bump (`0.34s`) + badge pop (`0.36s`).
  - Upgraded **SaveShutterButton & Unified Quiz Header** (`ActiveARHudView` & `QuizScreenView` & `BuildEarthUIScreens`): rounded `12px` (`44 uPx`) `SaveShutterButton` + `✓` complete milestone badges; persistent unified `"Mung Bean Quiz"` top header (`SharedTopBar`) across all 5 quiz states (`8–12`); delayed Quiz mastery celebration wait updated from `2.25s` → **`2.35s`**.
  - Upgraded **Zoom Drawer** (`ActiveARHudView`) to compute dynamic vertical track offset from `zoomScale` around the stationary `[🔍+]` FAB thumb without shifting the FAB.
  - Extended **`UIScreenRouter`** (`Crossfade`, `SlideScalePair` Gallery/Compare/Help, `QuizSlideScale*` Quiz sub-panels) with `BaseAnchoredPos` preservation and `TryGetComponent` safety across `ActiveARHudView`, `ProgressView`, `GalleryView`, `ComparisonScreenView`, `HelpScreenView`, and `QuizScreenView`; wired `UIAttentionRing` (`2.0s` pulse) on `0/5` Parts FAB & ready Save Shutter.
  - Upgraded accordions (`ActiveARHudView` Narration, `PartsSheetView`, `HelpScreenView`) to dynamic `UITransitionHelper.MeasureStackedHeight` / `TMP_Text.ForceMeshUpdate` + `PlayAccordionToggle()`; updated `ComparisonScreenView` & `BuildEarthUIScreens.Core` with full Water+Light condition labels in takeaway, dashed horizontal gridlines, bar value fades (`1.18s+`), and `0.52s` staggered reveal timing. Verified via `BuildUIFoundation.BuildAll` + `BuildPlantGrowthUI.BuildAll` (`EXIT=0`).
- **`[DONE]` Step D — 17-Screen Proportional Spec Audit & Rebuild:**
  - Updated [BuildEarthUIHelpers.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/BuildEarthUIHelpers.cs) with build-time `ActiveScaleConfig`/`ActiveTheme` context, `AttachScaled`/`InferTextRole` wiring `UIScaledElement` across labels, sticker buttons, rounded FABs, and `BottomTabBar`, plus `CreateRoundedFab` and `CreateHeaderBottomDivider`.
  - Spec-aligned all 17 views across [BuildEarthUIScreens.Core.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/BuildEarthUIScreens.Core.cs) and [BuildEarthUIScreens.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/BuildEarthUIScreens.cs) (Honey-Tint Help FABs, rounded Parts/Zoom/Conditions/Play/Back FABs with exact fill/lip/icon palettes, Dark Roast Zoom readout pill, Chestnut Parts/Conditions sheets with Moss/Taupe `Cancel` & Chestnut `Done`, Gallery/Comparison/Progress/Help Chestnut titles & sandstone dividers, `140f` Comparison leaf heroes + Moss Wash Takeaway card, `176f` Quiz hero icons + `184/220/184f` stars/cracked hearts + Chestnut/Moss Quiz CTAs, `188×188f` LiquidTrophy + Honey Gold Quiz Pillar + Brick Red Reset All, Honey-Tint TrackingLost banner + Chestnut/BrickRed System & Celebration dialogs, and `-140f` rounded Toast pill preserving `baseAnchoredPos`), and wired optional `PlayToastShow`/`PlayModalOpen` hooks.
  - Rebuilt `PlantARHudCanvas.prefab` & re-wired [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) (keeping `GrowthUICanvas` disabled) and verified `>= 40` `UIScaledElement`s + `BuildPlantGrowthUI.BuildAll` (`EXIT=0`).
- **`[DONE]` Step E — Multi-Scale, Audio Override & Device QA Verification:**
  - Added `UIScaleRole.BottomDockAboveTabBar` in [UIScaledElement.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UIScaledElement.cs) (and attached it to `BottomHudStack`, `IdlePromptCard`, and `DetectingPill` in [BuildEarthUIScreens.Core.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/BuildEarthUIScreens.Core.cs)) after the new `1.25×` matrix caught `BottomTabBar` (`170 uPx`) overlapping `BottomHudStack` (`148 uPx`).
  - Expanded [BuildPlantGrowthUI.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/BuildPlantGrowthUI.cs) and cleaned [VerifyPhase5UI.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/VerifyPhase5UI.cs) to verify **all 12 layout cells** (`0.85×`, `1.00×`, `1.25×` `baseFontSize` × 4 screen/notch profiles `1280×2772`, `1280×2772 Notched + Nav`, `1080×2340`, `720×1280` — `centerClear` `61.8%–71.5%`, touch targets `>= 96 uPx`, zero collapsed/overlapping screens), **all 15 `UISoundCue` slots** (added `SetSlot` in [UISoundCatalog.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/UISoundCatalog.cs) + custom `AudioClip` vs procedural fallback checks), non-silent **PCM synthesis verification** across all `UIAudioPlayer` pre-synthesized clips (including the 4-layer DSLR shutter snap), and end-to-end view checks (`ComparisonScreenView` full `Water + Light` takeaway, `PartsSheetView` / `HelpScreenView` dynamic accordion heights, `QuizScreenView` unified header + Reset-to-Confirm, `ProgressView` `100%` -> `0%`). Both `BuildPlantGrowthUI.BuildAll` and `VerifyPhase5UI.RunFullAudit` exited `0` (`[BuildPlantGrowthUI] PASS`).

### 6.3 Automated QA Suite & Device QA Checklist (`Android` Hardware Next)
1. **Unified Automated Regression Audit (`BuildPlantGrowthUI.VerifyAll()` / `VerifyPhase5UI.RunFullAudit()`):**
   - Runs natively against default `Assembly-CSharp` without adding `.asmdef` boilerplate (`Assets/Scripts/` compiles in `Assembly-CSharp`), covering missing scripts, serialized nulls, `256×256` Foundation sprites, `>= 40` `UIScaledElement` bindings, the `3 × 4` multi-scale safe-area matrix (`>= 96 uPx` touch floor), `15/15` `UISoundCatalog` cue overrides + PCM waveform checks, first-launch Quiz gating, 5-part celebration hold/flush, Gallery toggle/Compare/takeaway/delete, Quiz Confirm -> Review -> Reset, and Progress `100%` -> `0%`.
2. **Device QA Checklist (`Android`, `1280×2772`):**
   - Verify live `Screen.safeArea` clears top camera punch-hole/notch and bottom 3-button / gesture nav bar.
   - Verify live touch comfort & mid-playback **Pause** tap responsiveness across thumb-zone FABs, zoom slider (`1.0×–3.0×`), notched Conditions sliders, and 2×2 quiz tiles under bright and dim classroom camera backgrounds, plus real `ScreenCapture` Snap-to-Gallery flight and 6/6 Celebration fanfare.
