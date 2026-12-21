# PlantGrowth AR — Visual Design System & UI Wireframes

> **Grounded in the current Unity UI architecture:** [`UITheme.cs`](Assets/Scripts/PlantGrowth/UI/UITheme.cs), [`PlantARHudCoordinator.cs`](Assets/Scripts/PlantGrowth/UI/PlantARHudCoordinator.cs), [`BuildUIFoundation.cs`](Assets/Scripts/Editor/PlantGrowthUI/BuildUIFoundation.cs), [`BuildPhase2Hud.cs`](Assets/Scripts/Editor/PlantGrowthUI/BuildPhase2Hud.cs), [`BuildPhase3ViewportTools.cs`](Assets/Scripts/Editor/PlantGrowthUI/BuildPhase3ViewportTools.cs), [`BuildPhase4Modals.cs`](Assets/Scripts/Editor/PlantGrowthUI/BuildPhase4Modals.cs), [`PlantHotspots.cs`](Assets/Scripts/PlantGrowth/PlantHotspots.cs), and [`PlantQuiz.json`](Assets/Resources/PlantQuiz.json).

---

## 1. Design Architecture & AR Viewport Budget

**PlantGrowth AR** is an educational augmented-reality laboratory for exploring mung bean (*Vigna radiata*) germination across Water and Light conditions. Its visual system is engineered around two constraints:

1. **Portrait AR Viewport Preservation (`1080 × 1920`)**
   - `Canvas` uses **Screen Space – Overlay** (`sortingOrder = 10`).
   - `CanvasScaler` uses `Scale With Screen Size` at reference resolution **`1080 × 1920`** (`MatchWidthOrHeight = 0.5`).
   - 4-edge `SafeArea` (`Top | Right | Bottom | Left`) keeps all chrome clear of notches, status bars, and gesture navigation bars.
   - **Clear AR Viewport Budget:** Combined top HUD (`ActiveHudTop`) + bottom dock (`PlaybackDock`) + vertical safe margins must remain **`≤ 672px` (`≤ 35%` of `1920px`)**, guaranteeing **`≥ 65%` unobstructed live camera viewport** for inspecting the 3D seedling, anatomy pins, and pinch/drag gestures.
2. **Dual-Surface Environmental Strategy**
   - **AR Frosted HUD (Dark Botanical Glass):** High-opacity deep forest surfaces (`#101C16` @ 80%, `#182A21` @ 91%) with subtle crisp 1.5px white hairlines (`#FFFFFF` @ 14%) ensure legible HUD overlays regardless of whether the physical camera points at a bright white desk or dark wood table.
   - **Reading Modals (Botanical Daylight):** Full-screen analytical modals (`Compare Results`, `Quiz`) and centered reference guides (`AR Guide`) switch to a calm, high-legibility light sage canvas (`#EEF4EF`) and pure white cards (`#FFFFFF`) optimized for extended reading, bar comparison, and quiz feedback.

---

## 2. Typography System (Font)

### 2.1 Font Family & Asset Stack

| Platform | Primary Family | Weights Used | Fallback Stack | Asset / Implementation |
|---|---|---|---|---|
| **Unity (TextMeshPro)** | **Plus Jakarta Sans** (`SDFAA`, 64pt, 8px padding, 1024×1024 dynamic atlas) | Regular (`400`), SemiBold (`600`), Bold (`700`) | `LiberationSans SDF` (`Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset`) | `UITheme.fontRegular`, `fontSemiBold`, `fontBold` via `BuildUIFoundation.ResolveFonts()` |
| **Web / Wireframe Preview** | `Plus Jakarta Sans` (local if installed) | `400`, `600`, `700` | `'Inter', system-ui, -apple-system, 'Segoe UI', sans-serif` | System sans stack + `tabular-nums` for telemetry |

### 2.2 Type Scale (`1080 × 1920` Reference `px` & Logical Mobile `sp` at `360dp`)

> Unity `1080px` width maps at a `3:1` ratio to a `360dp` logical mobile width (`sp ≈ Unity px / 3`), while interactive HUD labels and modals are tuned so body/label sizes remain comfortably readable at arm's length in AR.

| Role | Token (`UITheme`) | Unity Ref Size | Logical Mobile (`÷3` / scaled) | Weight | Line Height | Tracking | Usage in PlantGrowth AR |
|---|---|---|---|---|---|---|---|
| **Hero Score** | *(Modal Hero)* | `54px` | `18sp` (display `28sp`) | Bold `700` | `1.10` | `-0.02em` | Quiz summary final score (`10 / 10`) |
| **Title** | `titleSize` | `44px` (mod: `38px` / `34px` / `32px`) | `14.7sp`–`22sp` | Bold `700` | `1.15` | `-0.015em` | `Compare Results` (`38px`), `QuizTitle` (`34px`), `Plant Growth AR` (`32px`) |
| **Heading** | `headingSize` | `34px` (mod: `30px`–`32px`) | `11.3sp`–`17sp` | Bold `700` | `1.20` | `-0.01em` | `StageTitle` (`30px`), `SheetTitle` (`34px`), `HelpTitle` (`34px`), `QuestionLabel` (`30px`), `StatusTitle` (`34px`) |
| **Body** | `bodySize` | `28px` (mod: `25px`–`26px`) | `9.3sp`–`14sp` | SemiBold `600` / Regular `400` | `1.35` | `0` | Primary pill CTA labels (`Play`, `Done`, `Got It`), `WaterHeading`/`LightHeading`, `PartTitle` (`28px`), `ConclusionHeading` |
| **Label** | `labelSize` | `24px` (mod: `22px`–`23px`) | `8sp`–`12sp` | SemiBold `600` / Regular `400` | `1.35` | `+0.005em` | `UI_OptionChip`, `DayBadge` (`Day 0`), `ConditionSummaryPill` (`22px`), `BiologyStatusLabel` (`24px`), `FeedbackBody`, `PartDescription` (`23px`) |
| **Caption** | `captionSize` | `21px` (mod: `20px`) | `7sp`–`12sp` (web min `12px`) | Regular `400` / SemiBold `600` | `1.40` | `+0.01em` | `StageSubtitle` (`21px`), `TimerLabel` (`22px`), `GestureHint` (`21px`), `ResetHint` (`21px`), Footer `Disclaimer` (`20px`) |
| **Micro Tick** | *(Scrubber Axis)* | `17px` | `10sp`–`12sp` | Regular `400` | `1.20` | `+0.02em` | Timeline stage markers below scrubber (`Seed`, `Radicle`, `Root`, `Sprout`) |

### 2.3 Numeral & Telemetry Rule
- Always enforce **tabular numerals** (`<mspace=0.6em>` in TMP or `font-variant-numeric: tabular-nums;` in CSS) on live changing values so text never jitters horizontally during playback or scrubbing:
  - Timer readout: `0:00 / 0:30`
  - Biology status: `Day 0  ·  Growth 0%`
  - Zoom readout: `2.0×`
  - Comparison measurements: `35.2 mm`, `73.7 mm`, `40%`, `100%`
  - Quiz counters: `Question 1 of 10`, `Score 0`, `10 / 10`

---

## 3. Color Palette & WCAG 2.1 Contrast System

### 3.1 Color Tokens (from `UITheme.cs` & `PlantHotspots.cs`)

#### A. AR Frosted HUD Palette (Dark Botanical Glass)
| Token | RGB / Alpha | Hex (with Alpha) | Visual Role |
|---|---|---|---|
| `hudSurface` | `rgb(16, 28, 22)` @ `204/255` (`80%`) | `#101C16CC` | Base HUD cards (`ScanHeader`, `ScanGuideCard`, `HeaderBar`, `DockCard`, default chips) |
| `hudSurfaceElevated` | `rgb(24, 42, 33)` @ `232/255` (`91%`) | `#182A21E8` | Elevated bars, `ConditionSheet`, `ZoomExpandedTray`, `HotspotCalloutCard`, `UI_IconButton`, `GestureHint` |
| `hudBorder` | `rgb(255, 255, 255)` @ `36/255` (`14%`) | `#FFFFFF24` | 1.5px glass card outline & button ring |
| `hudInk` | `rgb(244, 250, 245)` @ `100%` | `#F4FAF5` | Primary text & icon tint on dark glass |
| `hudMuted` | `rgb(168, 194, 177)` @ `100%` | `#A8C2B1` | Secondary labels, subtitles, timers, stage ticks |
| `hudTrack` | `rgb(255, 255, 255)` @ `46/255` (`18%`) | `#FFFFFF2E` | Scrubber & zoom slider inactive bar track |

#### B. Daylight Modal Palette (Compare / Quiz / Help)
| Token | RGB / Alpha | Hex | Visual Role |
|---|---|---|---|
| `modalBackdrop` | `rgb(10, 20, 15)` @ `184/255` (`72%`) | `#0A140FB8` | Scrim behind `ConditionSheet`, `HelpSheet`, `PickerOverlay`, `ConfirmOverlay` |
| `modalCanvas` | `rgb(238, 244, 239)` | `#EEF4EF` | Full-screen background for Compare & Quiz modals |
| `modalSurface` | `rgb(255, 255, 255)` | `#FFFFFF` | `UI_LightCard`, option cards, summary cards, selector chips |
| `modalSurfaceSubtle` | `rgb(243, 247, 244)` | `#F3F7F4` | Subtle modal close button & secondary surface |
| `modalBorder` | `rgb(213, 227, 216)` | `#D5E3D8` | 1.5px light card border & inactive quiz segments |
| `modalInk` | `rgb(19, 34, 25)` | `#132219` | Primary headings & body text on light modals |
| `modalMuted` | `rgb(76, 99, 85)` | `#4C6355` | Secondary captions, disclaimers, muted icons |

#### C. Semantic Accents & Biology Data Series
| Category | Token | Hex | Role |
|---|---|---|---|
| **Growth / Primary** | `emerald` / `emeraldDark` / `emeraldTint` | `#22A06B` / `#166B47` / `#DCFCE7` | Primary Play CTA, progress fill, tracking dot, Series A bars, `Done`/`Got It` buttons, Correct feedback |
| **Water** | `waterAccent` / `waterDark` / `waterTint` | `#0EA5E9` / `#0369A1` / `#E0F2FE` | Water condition heading, water icon, selected water chip tint/ink, pinch gesture icon |
| **Light** | `lightAccent` / `lightDark` / `lightTint` | `#F59E0B` / `#B45309` / `#FEF3C7` | Light condition heading, sun/moon icon, selected light chip tint/ink |
| **Quiz** | `quizAccent` / `quizDark` / `quizTint` | `#6366F1` / `#4338CA` / `#EEF2FF` | Quiz Next/Retry CTAs, score badge, score hero card |
| **Compare Series B** | `compareTeal` / `compareTealTint` | `#0D9488` / `#CCFBF1` | Experiment B badge, bars, and summary card accent |
| **Status** | `warning` / `warningTint` | `#F59E0B` / `#FEF3C7` | `TrackingLostBanner` background (`warningTint`) with `lightDark` (`#B45309`) ink |
| **Status (Danger)** | `danger` / `dangerTint` | `#DC2626` / `#FEE2E2` | Clear Results, Incorrect quiz answer, Exit confirmation |
| **Anatomy Pins** | Seed Coat / Radicle / Lateral Roots / Hypocotyl / Cotyledons | `#B7791F` / `#C05621` / `#805AD5` / `#2B6CB0` / `#2F855A` | Color-coded `UIHotspotPin` fill dots & callout dot indicators |

---

### 3.2 Verified WCAG 2.1 Contrast Audit

All ratios below were computed against the exact `UITheme.cs` sRGB values, including **worst-case alpha compositing of the frosted HUD over a pure white (`#FFFFFF`) AR camera feed**:

| Foreground | Background | Computed Ratio | WCAG 2.1 Grade | Notes |
|---|---|---:|---|---|
| `hudInk` `#F4FAF5` | `hudSurface` (over `#FFFFFF` camera) | **8.79 : 1** | **AAA** | Solid `#101C16` reaches **16.54 : 1** |
| `hudMuted` `#A8C2B1` | `hudSurface` (over `#FFFFFF` camera) | **4.88 : 1** | **AA (Normal)** | Solid `#101C16` reaches **9.18 : 1** |
| `hudMuted` `#A8C2B1` | `hudSurfaceElevated` (over `#FFFFFF`) | **6.02 : 1** | **AA (Normal)** | Safe across all camera brightnesses |
| `modalInk` `#132219` | `modalSurface` `#FFFFFF` | **16.53 : 1** | **AAA** | Maximum reading comfort |
| `modalInk` `#132219` | `modalCanvas` `#EEF4EF` | **14.81 : 1** | **AAA** | Modal headers & empty states |
| `modalMuted` `#4C6355` | `modalSurface` `#FFFFFF` | **6.52 : 1** | **AA (Normal)** | Disclaimers & muted captions |
| `modalMuted` `#4C6355` | `modalCanvas` `#EEF4EF` | **5.84 : 1** | **AA (Normal)** | Saved count & quiz meta |
| `emeraldDark` `#166B47` | `emeraldTint` `#DCFCE7` | **5.92 : 1** | **AA (Normal)** | `DayBadge`, Experiment A badge, Correct feedback |
| `waterDark` `#0369A1` | `waterTint` `#E0F2FE` | **5.17 : 1** | **AA (Normal)** | Selected Water option chips |
| `lightDark` `#B45309` | `lightTint` `#FEF3C7` | **4.51 : 1** | **AA (Normal)** | Selected Light chips & `TrackingLostBanner` |
| `quizDark` `#4338CA` | `quizTint` `#EEF2FF` | **7.07 : 1** | **AAA** | Quiz score hero card |
| `#FFFFFF` | `emeraldDark` `#166B47` | **6.51 : 1** | **AA (Normal)** | Toast banner & pressed/active CTA state |
| `#FFFFFF` | `quizAccent` `#6366F1` | **4.47 : 1** | **AA Large** | Passes `>= 3:1` for `28px` bold button text |
| `lightAccent` `#F59E0B` | `hudSurfaceElevated` (over `#FFFFFF`) | **5.34 : 1** | **AA (Normal)** | `LightHeading` & sun icon on dark glass |
| `waterAccent` `#0EA5E9` | `hudSurfaceElevated` (over `#FFFFFF`) | **4.14 : 1** | **AA Large** | Passes `28px` SemiBold heading (`>= 3:1`) |

#### 4 Recommended WCAG Accessibility Refinements (Optional Polish for `UITheme.cs`)
1. **HUD Emerald Text (`"Edit"`, `"Explored 1/5"`)**: `emerald` (`#22A06B`) on `hudSurfaceElevated` over white yields **3.45 : 1** (AA Large only). Introducing `emeraldHudText = #4ADE80` raises contrast to **6.58 : 1 (AA Normal)**.
2. **Primary Filled Emerald CTA (`#FFFFFF` on `emerald` `#22A06B`)**: Yields **3.33 : 1** (passes AA Large for `28px` SemiBold buttons, short of 4.5:1 for smaller labels). Deepening the fill to `#1B8558` achieves **4.55 : 1 (AA Normal)** while keeping the vibrant botanical emerald hue.
3. **Compare Series B Badge (`compareTeal` `#0D9488` on `compareTealTint` `#CCFBF1`)**: Yields **3.32 : 1**. Pairing `compareTealTint` `#CCFBF1` with `compareTealDark` `#115E59` for badge text reaches **6.73 : 1 (AA Normal)** while keeping `#0D9488` for chart bars (`>= 3:1` non-text UI graphics).
4. **Danger Pill Text (`danger` `#DC2626` on `dangerTint` `#FEE2E2`)**: Yields **3.95 : 1**. Using `dangerDark` `#B91C1C` on `#FEE2E2` lifts text contrast to **5.16 : 1 (AA Normal)**.

---

## 4. Spacing, Layout Grid, Radii & Touch Ergonomics

### 4.1 Spacing Scale (`4px` / `8px` Grid in `1080 × 1920` Reference `px`)

| Token | Value | Application |
|---|---|---|
| `space-1` | `4px` | Title/subtitle tight vertical stack (`TitleColumn`, `StageInfo`) |
| `space-2` | `8px` | Micro badge dot gap, feedback header, metric header row |
| `space-2.5` | `10px` | Tight horizontal/vertical control gaps (`StatusRow`, `WaterRow`, `LightRow`, `ActiveHudTop` stack) |
| `space-3` (`elementGap`) | `12px` | Standard button row & card header gap (`ControlsRow`, `SelectorRow`, `SummaryRow`) |
| `space-4` | `16px` | Modal section vertical rhythm, bottom sheet outer horizontal inset |
| `space-4.5` | `18px` | Comparison card stack, scan guide internal padding |
| `space-5` | `20px` | Top safe-area inset (`-20px`), `OptionChip` horizontal padding (`20px`) |
| `space-6` (`cardPadding`) | `24px` | Standard `UI_GlassCard` / `UI_LightCard` padding, HUD left/right/bottom safe-area margin |
| `space-7` | `28px` | Modal & bottom-sheet container padding (`ConditionSheet`, `HelpSheet`, `ComparisonModal`, `QuizModal`) |
| `space-8` | `32px` | Modal scroll bottom clearance, `PlaceholderCard` padding |

### 4.2 Touch Targets & Ergonomics (`minTouchTarget = 96px`)
- Every interactive button (`UI_IconButton`, `UI_ActionPillButton`, `UI_OptionChip`, `UI_HotspotPin`, `SelectorChip`, `QuizOptionCard`) enforces **`minWidth >= 96px`** and **`minHeight >= 96px`** in `1080 × 1920` reference space (~`32–48dp` physical touch zone depending on device DPI, verified by `BuildPhase2Hud.VerifyPhase2()`).
- **Timeline Scrubber (`TimelineScrubber`)**: `72px` tall transparent hit area housing a `16px` visual track + `44px` circular thumb handle.
- **Hotspot Pins (`UI_HotspotPin`)**: `38px` visual white-ringed dot (`26px` colored core + `56px` pulse halo) centered inside a `96 × 96px` transparent hit target.

### 4.3 Corner Radii & 9-Slice Shape Primitives (`BuildUIFoundation.cs`)
| Sprite | Radius | Border / Size | Used By |
|---|---|---|---|
| `Surface_Card_24` | `24px` (9-slice `32px` border) | `128 × 128px` | `UI_GlassCard`, `UI_LightCard`, `UI_OptionChip`, `TrackingLostBanner`, `QuizOptionCard` |
| `Surface_CardOutline_24` | `24px` (1.5px stroke) | `128 × 128px` | Non-raycast `Border` overlay on cards & chips |
| `Surface_Pill` | Full capsule (`999px`) | `128 × 128px` | `UI_IconButton`, `UI_ActionPillButton`, `UI_BadgePill`, `ConditionSummaryPill`, `ToastBanner`, `GestureHint`, `NameTag` |
| `Surface_BarTrack` | `15px` capsule | `64 × 32px` | `UI_MaskedProgressBar`, `ZoomSlider` track, Quiz segmented bar |
| `Surface_Circle` | `50%` | `128 × 128px` | `PulseDot`, `TrackingDot`, `Thumb`, `LeafSwatch`, `UIHotspotPin` marker |
| `Surface_CircleRing` | `50%` (4px stroke) | `128 × 128px` | `UI_IconButton` border ring, `UIHotspotPin` pulse halo |

### 4.4 SafeArea Z-Order Stack (Back → Front)
1. `HotspotLayer` (sibling `0` — behind all HUD chrome & sheets)
2. `ScanOverlay` (active only when `!HasPlant`)
3. `ActiveHudTop` (active when `HasPlant`)
4. `ViewportToolsBar` (`Parts 0/5` + `ZoomTogglePill` + `ZoomExpandedTray`, anchored at `bottom: 336..432px`)
5. `PlaybackDock` (anchored at `bottom: 24px`, with floating `ToastBanner` above)
6. `GestureHint` (auto-fading pill below top header at `top: -238px`)
7. `ConditionSheet` (bottom sheet + `modalBackdrop` scrim)
8. `HelpSheet` (centered modal + `modalBackdrop` scrim)
9. `ModalHost` (`ComparisonModal` & `QuizModal` full-screen daylight overlays)

---

## 5. Navigation Flow & Screen Wireframes

### 5.1 Screen State Flow

```mermaid
flowchart LR
    Scan["1. Scan Overlay<br/>(!HasPlant)"] -->|"Marker MungBean_Target detected"| Active["2. Active AR HUD<br/>(Top Header + Playback Dock)"]
    Active -->|"Marker lost"| Lost["4. Tracking Lost<br/>(Amber Banner + Locked Dock)"]
    Lost -->|"Marker reacquired"| Active
    Active -->|"Tap Parts 0/5 or Zoom 2.0x"| Tools["3. Hotspots & Zoom Tools<br/>(5 Pins + Callout + Zoom Tray)"]
    Active -->|"Tap ConditionSummaryPill"| Cond["5. Conditions Sheet<br/>(Water x Light)"]
    Active -->|"Tap Compare icon"| Comp["6. Compare Modal<br/>(Experiment A vs B)"]
    Active -->|"Tap Quiz icon"| Quiz["7. Quiz Modal<br/>(10 Questions + Summary)"]
    Active -->|"Tap Help icon"| Help["8. Help Sheet<br/>(Mung Bean AR Guide)"]
    Scan -->|"Tap Compare / Quiz / Help"| Help
```

---

### 5.2 Screen Wireframes (`1080 × 1920` Portrait)

#### Screen 1 — Scan Overlay (`ScanOverlayView`)
```text
+--------------------------------------------------+  SafeArea (24px side margin)
| [24px]                                           |
| +----------------------------------------------+ |  top: 20px, height: 136px
| | [Leaf]  Plant Growth AR      [Cmp][Quiz][?]  | |  UI_GlassCard (hudSurface)
| |         Mung Bean Lab                        | |  3x 96x96px UI_IconButton
| +----------------------------------------------+ |
|                                                  |
|                                                  |
|                 +--------------+                 |
|                 | ┌          ┐ |                 |  380x380px ScanReticle
|                 |              | |                 |  Center AR Camera Zone
|                 | └          ┘ |                 |  (Live Camera Feed)
|                 +--------------+                 |
|                                                  |
|                                                  |
| +----------------------------------------------+ |  bottom: 24px, height: 180px
| | +--------+  (*) Ready to Scan                | |  ScanGuideCard (UI_GlassCard)
| | | Marker |  Point your camera at the mung    | |  128x128px rounded preview
| | |Preview |  bean marker card to start.       | |
| | +--------+                                   | |
| +----------------------------------------------+ |
+--------------------------------------------------+
```

#### Screen 2 — Active AR HUD (`ARHudHeaderView` + `PlaybackDockView`)
```text
+--------------------------------------------------+
| +----------------------------------------------+ |  top: 20px (ActiveHudTop)
| | (*) Seed Hydration  [• Day 0]  [Cmp][Qz][?]  | |  HeaderBar (UI_GlassCard)
| |     The seed absorbs water and begins...     | |  TrackingDot + BadgePill
| +----------------------------------------------+ |
| | (drop) Adequate Water · (sun) Adequate  Edit v |  ConditionSummaryPill (62px)
| +----------------------------------------------+ |
|                                                  |
|                                                  |
|          >= 65% CLEAR AR VIEWPORT                |  Unobstructed 3D Mung Bean
|          (Combined chrome <= 672px / 35%)        |  Seedling + Drag/Pinch Zone
|                                                  |
|                                                  |
|      [ ToastBanner: "Result Saved" ] (floating)  |  ignoreLayout (56px pill)
| +----------------------------------------------+ |  bottom: 24px (PlaybackDock)
| | Day 0  ·  Growth 0%            0:00 / 0:30   | |  tabular-nums readout
| | (O)=====|=======|===========|=============== | |  72px TimelineScrubber
| |  Seed    Radicle    Root         Sprout      | |  4 stage ticks (5s,10s,20s)
| | [ 1x ]  [Reset]  [  > Play  ]  [  Save  ]    | |  96px tall ControlsRow
| +----------------------------------------------+ |
+--------------------------------------------------+
```

#### Screen 3 — Hotspots, Zoom Tray & Gesture Hint (`PlantHotspotsView` + `CompactZoomPillView` + `GestureHintView`)
```text
+--------------------------------------------------+
| [ HeaderBar + ConditionSummaryPill ]             |
|       ( (o) Drag to rotate · Pinch · Tap [x] )   |  GestureHint (top: -238px)
|                                                  |
|              (•) [Cotyledons]                    |  UI_HotspotPin (38px dot /
|           (•)                    (•) [Hypocotyl] |  96px hit target, 5 parts)
|                 [3D Seedling]                    |
|           (•)                                    |
|                                                  |
| +----------------------------------------------+ |  bottom: 446px
| | (•) Seed coat             Explored 1/5  [x]  | |  HotspotCalloutCard
| | The protective outer layer of the seed...    | |  (hudSurfaceElevated)
| +----------------------------------------------+ |
|                            +-------------------+ |  ZoomExpandedTray
|                            | [-] ==(o)== [+] R | |  (590x120px above pill)
|                            +-------------------+ |
| [ (o) Parts 1/5 ]                [ (Q) 2.0x ]    |  ViewportToolsBar (336..432px)
| [ PlaybackDock ]                                 |
+--------------------------------------------------+
```

#### Screen 4 — Tracking Lost State (`ARHudHeaderView` + `PlaybackDockView`)
```text
+--------------------------------------------------+
| [ HeaderBar: (amber) Last Known Stage & Day ]    |
| [ ConditionSummaryPill ]                         |
| +----------------------------------------------+ |  60px warningTint (#FEF3C7)
| | /!\ Marker lost — point back at the mung     | |  lightDark (#B45309) ink
| |     bean card to resume.                     | |  4.51:1 WCAG AA
| +----------------------------------------------+ |
|                                                  |
|               (Camera Searching)                 |
|                                                  |
| +----------------------------------------------+ |  PlaybackDock dimmed
| | Controls Locked (alpha 0.45, non-interact)   | |  Preserves progress & pause
| +----------------------------------------------+ |
+--------------------------------------------------+
```

#### Screen 5 — Experiment Conditions Sheet (`ConditionSheetView`)
```text
+--------------------------------------------------+
|         (dimmed modalBackdrop #0A140FB8)         |
|                                                  |
| +----------------------------------------------+ |  bottom: 0, 16px side margin
| | Experiment Conditions                    [x] | |  hudSurfaceElevated (#182A21E8)
| |                                              | |
| | Water Level (#0EA5E9)                        | |
| | [ No Water ]  [* Adequate *]  [ Excess ]     | |  3x 96px UI_OptionChip
| | Adequate water: supports full hydration...   | |  Dynamic biology helper
| |                                              | |
| | Light Level (#F59E0B)                        | |
| | [ No Light ]         [* Adequate Light *]    | |  2x 96px UI_OptionChip
| | Adequate light: promotes chlorophyll...      | |
| | Changing conditions resets timeline to Day 0.| |  captionSize (21px)
| | [              (v) Done                    ] | |  96px emerald CTA
| +----------------------------------------------+ |
+--------------------------------------------------+
```

#### Screen 6 — Compare Results Modal (`ComparisonModalView`)
```text
+--------------------------------------------------+  Full-screen modalCanvas (#EEF4EF)
| Compare Results                [Clear]    [x]    |  top: 0..140px header
| 2/6 saved                                        |
+--------------------------------------------------+
| [ (A) Adequate · Light v ] [ (B) Adequate · No v]|  96px SelectorChips
|                                                  |
| +---------------------+  +---------------------+ |  SummaryRow (2-col)
| | [• Experiment A]    |  | [• Experiment B]    | |  emeraldTint / compareTealTint
| | Day 5 · Sprout      |  | Day 5 · Sprout      | |
| | (o) Leaf: Green     |  | (o) Leaf: Pale Yel. | |  Actual CotyledonColor swatch
| +---------------------+  +---------------------+ |
|                                                  |
| +----------------------------------------------+ |  MetricsCard (UI_LightCard)
| | Growth Progress          A 100%  |  B 100%   | |
| | [====================]   [==================]| |
| | Primary Root Length      A 35.2mm|  B 35.2mm | |
| | Hypocotyl Length         A 56.7mm|  B 73.7mm | |  Max-scaled paired bars
| | Cotyledon Opening        A 100%  |  B 40%    | |  (emerald vs compareTeal)
| +----------------------------------------------+ |
|                                                  |
| +----------------------------------------------+ |  ConclusionCard (emeraldTint)
| | What the Results Show                        | |
| | Adequate water with darkness causes...       | |
| +----------------------------------------------+ |
+--------------------------------------------------+
| Results are educational simulation outputs...    |  footer (20px modalMuted)
+--------------------------------------------------+
```
*(Includes Empty State Card when `< 2` results saved, bottom `PickerOverlay` for selecting A/B from up to 6 saved combinations, and `Clear` confirmation overlay.)*

#### Screen 7 — Mung Bean Germination Quiz Modal (`QuizModalView`)
```text
+--------------------------------------------------+  Full-screen modalCanvas (#EEF4EF)
| Mung Bean Germination Quiz                 [x]   |  top: 0..176px header
| Question 1 of 10   Score 0                       |
| [===][===][---][---][---][---][---][---][---][--]|  10-segment progress bar
+--------------------------------------------------+
| +----------------------------------------------+ |  QuestionCard (UI_LightCard)
| | What does a mung bean seed need to take in   | |  30px Bold modalInk
| | first to start germinating?                  | |
| +----------------------------------------------+ |
| | [ A ] Water                                  | |  4x OptionCard (>= 96px tall)
| | [ B ] Sunlight                               | |  Turns emeraldTint or dangerTint
| | [ C ] Soil nutrients                         | |  immediately upon selection
| | [ D ] Carbon dioxide                         | |
| +----------------------------------------------+ |
| +----------------------------------------------+ |  FeedbackCard (emeraldTint)
| | (v) Correct!                                 | |
| | Germination starts with seed hydration...    | |
| +----------------------------------------------+ |
| [                Next Question                 ] |  96px quizAccent (#6366F1) CTA
+--------------------------------------------------+
```
*(On completion, switches to `SummaryView`: `ScoreHeroCard` with `54px` `10 / 10`, `100% Accuracy`, `PerfectBanner`, missed/correct `ReviewList`, and `Try Again` + `Back to AR` dual CTAs.)*

#### Screen 8 — AR Guide / Help Sheet (`HelpSheetView`)
```text
+--------------------------------------------------+
|         (dimmed modalBackdrop #0A140FB8)         |
|                                                  |
|   +------------------------------------------+   |  36px side margin, centered
|   | Mung Bean AR Guide                   [x] |   |  UI_LightCard (#FFFFFF)
|   |                                          |   |
|   | +--------+ 1. Point your camera at the   |   |  112x112px marker preview
|   | | Marker |    mung bean marker card...   |   |
|   | +--------+                               |   |
|   | (rot)  2. Drag with 1 finger to rotate...|   |  emerald icon
|   | (pin)  3. Pinch with 2 fingers (or Zoom).|   |  waterAccent icon
|   | (cmp)  4. Test Water & Light, run Day 5..|   |  lightDark icon
|   |                                          |   |
|   | [              (v) Got It              ] |   |  96px emerald CTA
|   +------------------------------------------+   |
+--------------------------------------------------+
```
