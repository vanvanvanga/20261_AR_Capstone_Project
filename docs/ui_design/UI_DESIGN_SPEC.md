# PlantGrowth AR — UI Design Specification (`UI_DESIGN_SPEC.md`)

> [!NOTE]
> **Status:** **Complete & Ready for Review** (Steps 1–4 Complete — awaiting approval before resuming Unity Phase 6 refinements).  
> **Sources of Truth:** [plant_growth_design_system_preview.html](file:///C:/Users/Nguy%E1%BB%85n%20H%E1%BB%93ng%20V%C3%A2n/.gemini/antigravity/brain/c40b037d-6401-4458-890e-9ba5de67c347/plant_growth_design_system_preview.html) (commit `52395a9`), [UI_ANIMATIONS.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_ANIMATIONS.md), and [design_spec_plan.md](file:///C:/Users/Nguy%E1%BB%85n%20H%E1%BB%93ng%20V%C3%A2n/.gemini/antigravity/brain/c40b037d-6401-4458-890e-9ba5de67c347/design_spec_plan.md).

## Table of Contents
- [Section 1 — Global Token, Proportional Conversion & Motion Ledger](#section-1--global-token-proportional-conversion--motion-ledger)
- [Section 2 — Screen-by-Screen Component Ledger (Views 0–16)](#section-2--screen-by-screen-component-ledger-views-016)
  - [View 0 — Global Shell, Safe-Area Chrome, Bottom Tab Bar & Toast](#view-0--global-shell-safe-area-chrome-bottom-tab-bar--toast)
  - [View 1 — Scan Screen (`scan`)](#view-1--scan-screen-scan)
  - [View 2 — Active AR Workspace (`active`)](#view-2--active-ar-workspace-active)
  - [View 3 — Parts Collection FAB Popover (`parts`)](#view-3--parts-collection-fab-popover-parts)
  - [View 4 — Zoom FAB Inline Slider Drawer (`zoom`)](#view-4--zoom-fab-inline-slider-drawer-zoom)
  - [View 5 — Environment Conditions FAB Popover (`conditions`)](#view-5--environment-conditions-fab-popover-conditions)
  - [View 6 — Gallery Screen (`collection`)](#view-6--gallery-screen-collection)
  - [View 7 — Comparison Screen (`compare`)](#view-7--comparison-screen-compare)
  - [Views 8–12 — Quiz Flow (All 5 States Under Unified `"Mung Bean Quiz"` Header)](#views-812--quiz-flow-all-5-states-under-unified-mung-bean-quiz-header)
  - [View 13 — Overall Progress (`progress`)](#view-13--overall-progress-progress)
  - [View 14 — AR Guide & Help (`help`)](#view-14--ar-guide--help-help)
  - [View 15 — System States (`system`)](#view-15--system-states-system)
  - [View 16 — Global Modals (`confirm` & `celebration`)](#view-16--global-modals-confirm--celebration)
- [Section 3 — Audio, Copy Keys & Animation Cross-Verification](#section-3--audio-copy-keys--animation-cross-verification)
- [Section 4 — Unity Handoff & Approval Checklist](#section-4--unity-handoff--approval-checklist)

---

## Section 1 — Global Token, Proportional Conversion & Motion Ledger

### 1.1 Device Viewport & Proportional Scale Formula

- **HTML Preview Shell (Line 573):** `.ar-phone` container uses `w-full max-w-[360px] border-[6px] rounded-[38px]` with `style="aspect-ratio: 1280 / 2772;"`.
  - Subtracting the `6px` left + `6px` right frame border leaves an exact inner CSS viewport of **`348px × 753.7px`** (exact `1280 : 2772` portrait ratio = `0.4618 : 1`).
- **Unity `1280 × 2772` Canvas Baseline (`CanvasScaler` Match Width `0`):**
  - Exact proportional conversion factor:
    $$k = \frac{1280}{348} \approx 3.67816\times$$
  - Standard device-pixel formula used throughout this specification:
    $$\text{uPx} = \operatorname{roundEven}(\text{cssPx} \times 3.67816)$$
- **Relative Font Scaling Unit (`em`) & `UIScaleConfig` Formula:**
  - **`1.00 em = baseFontSize`**, anchored to the `12px` CSS body baseline (`12 × 3.67816 = 44.14` → **`44 uPx`** at `1280w`).
  - Every `em` multiplier equals `cssPx / 12`. At runtime or in the Unity Editor:
    $$\text{scaledUPx} = \operatorname{roundEven}(\text{baseFontSize} \times \text{em} \times \text{globalScaleMultiplier})$$
  - **Touch-Target Accessibility Floor:** All interactive button hit-boxes enforce a hard minimum **`>= 96 uPx`** (`max(96, scaledDimension)`), even if `baseFontSize` is scaled down below `44 uPx`.

---

### 1.2 Earth / Botanical Color Token Ledger

All color tokens extracted verbatim from `.ar-phone` CSS variables (lines `34–47`), component utility classes (lines `84–143`), inline SVG fills, and status badges in `plant_growth_design_system_preview.html`:

| Token Group | Preview CSS Token / Usage | Hex | `Color32` (RGBA) | Planned `UITheme` Field | UI Role |
| --- | --- | --- | --- | --- | --- |
| **Canvases & Surfaces** | `--color-parchment` | `#FAF6F0` | `250, 246, 240, 255` | `parchment` | Full-screen canvas backgrounds (Gallery, Comparison, Quiz, Progress, Help) |
| | `--color-ivory` | `#FFFDF9` | `255, 253, 249, 255` | `ivory` | Sticker cards, HUD chrome, drawers, inactive 2×2 quiz tiles, secondary CTA fill |
| | `--color-sand-wash` | `#F3E2CE` | `243, 226, 206, 255` | `sandWash` | Active bottom tab pill fill, selected Gallery card tint, Progress hero card, Best Score card, Replay pill |
| | `--color-dark-roast` | `#26180F` | `38, 24, 15, 255` | `darkRoast` | Top Toast pill (border matches `#26180F` fill), Zoom readout badge, App Exited full screen |
| | Scrim overlay (`rgba(38,24,15,0.68)`) | `#26180F` @ `68%` | `38, 24, 15, 173` | `modalScrim` | Fullscreen dimmer behind Confirm, Celebration, and System modals |
| **Ink & Borders** | `--color-espresso` | `#3B2A1E` | `59, 42, 30, 255` | `espresso` | Primary text, card headings, Back/Help glyphs (`13.46:1` on Ivory) |
| | `--color-umber` | `#705A47` | `112, 90, 71, 255` | `umber` | Secondary body copy, sublabels, inactive nav text, `No Light` glyph (`6.37:1`) |
| | `--color-taupe` | `#B8A592` | `184, 165, 146, 255` | `taupe` | Outlined secondary button border & lip, `.duo-pill` border, locked borders, slider rails |
| | `--color-sandstone` | `#E3D6C6` | `227, 214, 198, 255` | `sandstone` | Default `.duo-card` `2px` border, progress tracks, dividers, disabled button fill |
| | Sticker card bottom lip | `#D2C0AA` | `210, 192, 170, 255` | `sandstoneLip` | `.duo-card` `4px` bottom lip (`border-bottom-color`) |
| | Disabled / locked ink | `#9C8B7A` | `156, 139, 122, 255` | `mutedStone` / `disabledInk` | Disabled CTA text, locked slot labels/icons (`opacity 0.6` when disabled) |
| **Primary Chestnut** | `--color-chestnut` | `#8F4F20` | `143, 79, 32, 255` | `chestnut` | Primary CTA fill/border, section `duo-display` headings, Quiz progress bar fill, Save shutter, Framing reticle |
| | `--color-walnut` | `#683714` | `104, 55, 20, 255` | `walnut` | `.duo-btn-primary` `4px` bottom lip, active bottom tab text ink |
| | `--color-caramel` | `#D99B66` | `217, 155, 102, 255` | `caramel` | Quiz/Progress bar inner highlight stripe, Dark Roast badge stroke, Celebration accent rays |
| **Botanical Moss** | `--color-moss` | `#4A7C38` | `74, 124, 56, 255` | `moss` | `.duo-btn-secondary` text ink, Parts FAB, Speed pill, CheckFilled badge, Healthy leaf |
| | `--color-moss-dark` | `#365E27` | `54, 94, 39, 255` | `mossDark` | Moss text/headings on light, Correct feedback drawer title/lip |
| | `--color-moss-wash` | `#E5F2DC` | `229, 242, 220, 255` | `mossWash` | Correct feedback drawer bg, Parts FAB idle fill, Takeaway highlight surface |
| **Comparison, Accents & Status** | Series A / Conditions Accent | `#B8531E` / `#8A3A10` / `#FFF5EC` | `184,83,30` / `138,58,16` / `255,245,236` | `sienna` / `siennaDark` / `siennaTint` | Comparison Condition A card/bars/code title, Conditions FAB, Root pin, Dormant Seed badge |
| | Series B / Water Accent | `#2B7A9E` / `#1B5A78` / `#E0F1F8` | `43,122,158` / `27,90,120` / `224,241,248` | `slateBlue` / `slateBlueDark` / `slateBlueTint` | Comparison Condition B card/bars/code title, Water glyphs (`Excess` fill matches `#1B5A78` border), Zoom FAB, Toggle Hotspots icon, Hypocotyl pin |
| | Light / Help / Gallery Accent | `#E5A000` / `#9E6300` / `#FEF3D1` | `229,160,0` / `158,99,0` / `254,243,209` | `honeyGold` / `honeyDark` / `honeyTint` | Help FAB, Gallery button icon, `Adequate Light` Sun glyph, Seed Coat pin, Liquid Trophy fill |
| | Quiz Result Stars | `#F2B705` / `#B87B00` / `#FFF2BD` | `242,183,5` / `184,123,0` / `255,242,189` | `starGold` / `starStroke` / `starHighlight` | Earned `52/62/52px` rounded stars, stroke, and top-left highlight streak |
| | Danger / Lives | `#C93B33` / `#A12A24` / `#FDE4E1` | `201,59,51` / `161,42,36` / `253,228,225` | `brickRed` / `brickDark` / `brickTint` | `.duo-btn-danger`, Quiz life hearts, Incorrect drawer, CloseFilled badge, Multi-delete mode, Reset actions |
| | Leaf Condition Variants | `#F4E8AB` / `#B88914` & `#C46326` | `244,232,171` / `184,137,20` & `196,99,38` | `leafPale` / `leafPaleStroke` & `leafStunted` | `Etiolated (No Light)` yellow leaf & stroke; `Stunted (Excess Water)` warm orange leaf |

---

### 1.3 Typography Classes, Fonts & CSS-to-`uPx`/`em` Scale Ledger

#### A. Font Assets (`@font-face` Lines `12–32`)
| CSS Variable | Preview Font Stack | Static `.ttf` Asset in Unity | `UITheme` Field |
| --- | --- | --- | --- |
| `--font-feather` | `'Nunito', ui-rounded, system-ui, sans-serif` (700–900) | `Nunito-Black.ttf` (900), `Nunito-ExtraBold.ttf` (800), `Nunito-Bold.ttf` (700) | `fontDisplay`, `fontBold` |
| `--font-duolingo-sans` | `'Nunito Sans', 'Nunito', system-ui, sans-serif` (500, 700–800) | `NunitoSans-Medium.ttf` (500), `NunitoSans-Bold.ttf` (700), `NunitoSans-ExtraBold.ttf` (800) | `fontRegular`, `fontSemiBold` |

#### B. Core Typography Utility Classes (Lines `62–83`, `144–146`)
| Class | Font & Weight | Line Height | Letter Spacing | Transform / Features |
| --- | --- | --- | --- | --- |
| `.duo-display` | `Nunito` (`900`) | `1.2` | `-0.02em` | Display headlines, score numbers, bold condition codes |
| `.duo-heading` | `Nunito Sans` (`700`) | `1.25` | `0` | Subheadings, card titles, active quiz question/answers |
| `.duo-body` | `Nunito Sans` (`500`) | `1.28` | `0` | Stage narrations, explanations, descriptions, subtitles |
| `.duo-nav-label` | `Nunito Sans` (`700`) | `1.33` | `+0.053em` (`5.3` TMP char spacing) | Uppercase CTA buttons & bottom tab labels |
| `.ar-tabular` | Inherited bold/medium | Inherited | Tabular fixed advance (`<mspace=0.6em>`) | Day counters, zoom `1.0×–3.0×`, `X/5` & `X/6` badges, scores, timers |

#### C. CSS Font Size → Unity `1280w` uPx (`× 3.678`) → Relative `em` (`baseFontSize = 44 uPx`)
| CSS Size / Tailwind Utility | Exact CSS `px` | `1280w` uPx (`roundEven`) | `em` Multiplier (`cssPx / 12`) | `UIScaleConfig` Tier | Typical Components |
| --- | --- | --- | --- | --- | --- |
| `text-[9px]` | `9px` | `34 uPx` | `0.75 em` | `microEm` | Micro notch/bar chart value labels, badge counters |
| `text-[10px]` | `10px` | `36 uPx` | `0.83 em` | `microEm` / `captionEm` | Bottom nav labels, small pill badges, condition sublabels |
| `text-[11px]` | `11px` | `40 uPx` | `0.92 em` | `captionEm` | Narration descriptions, help step captions, toast copy, slider headers |
| `text-xs` (`12px`) | `12px` | **`44 uPx`** (`1.00 em`) | **`1.00 em` (Baseline)** | `bodyEm` (Base) | Body copy, list labels, quiz chips, feedback explanations, button labels |
| `text-[13px]` | `13px` | `48 uPx` | `1.08 em` | `labelEm` | Sticker CTA labels, narration stage title, modal subtitles |
| `text-sm` (`14px`) | `14px` | `52 uPx` | `1.17 em` | `labelEm` / `headingEm` | Section bar titles, active quiz option tiles, takeaway prompt |
| `text-[15px]` | `15px` | `56 uPx` | `1.25 em` | `headingEm` | Card headers, modal titles, feedback drawer bold title |
| `text-base` (`16px`) | `16px` | `58 uPx` | `1.33 em` | `headingEm` | Primary modal headings, Help card title |
| `text-lg` (`18px`) | `18px` | `66 uPx` | `1.50 em` | `titleEm` | Screen header titles (`Gallery`, `Comparison`, `Mung Bean Quiz`, `Overall Progress`), Active Quiz question |
| `text-xl` (`20px`) | `20px` | `74 uPx` | `1.67 em` | `titleEm` / `displayEm` | Quiz confirm/review/summary hero titles, comparison codes |
| `text-2xl` (`24px`) | `24px` | `88 uPx` | `2.00 em` | `displayEm` | Overall Completion `%` display, Quiz Review score value |
| `text-4xl` (`36px`) | `36px` | `132 uPx` | `3.00 em` | `displayScoreEm` | Quiz Results large animated final score (`#quiz-result-score`) |

---

### 1.4 Flat-Sticker Surfaces, Borders, Lips, Radii & Spacing Conversion Ledger

#### A. Surface & Button Rules (Lines `56–61`, `84–143`, `147–163`)
- **`.duo-card`:** Background `#FFFDF9` (`ivory`), `2px` border `#E3D6C6` (`sandstone`), `4px` bottom lip `#D2C0AA` (`sandstoneLip`), `12px` corner radius (`44 uPx` = `1.00 em`).
- **`.duo-btn-primary`:** Background `#8F4F20` (`chestnut`), ink `#FFFFFF`, `2px` border `#8F4F20`, `4px` bottom lip `#683714` (`walnut`), `12px` corner radius, `.duo-nav-label`, `min-height: 44px` (`162 uPx`, floor `>= 96 uPx`).
- **`.duo-btn-secondary`:** Background `#FFFDF9` (`ivory`), ink `#4A7C38` (`moss`), `2px` border & `4px` bottom lip `#B8A592` (`taupe`), `12px` corner radius, `.duo-nav-label`, `min-height: 44px`.
- **`.duo-btn-danger`:** Background `#C93B33` (`brickRed`), ink `#FFFFFF`, `2px` border `#C93B33`, `4px` bottom lip `#A12A24` (`brickDark`), `12px` corner radius, `.duo-nav-label`, `min-height: 44px`.
- **`.duo-pill`:** `12px` radius, `2px` border `#B8A592` (or token-overridden per state).
- **Press Depths:** `.duo-btn-*:active` & `.ar-btn-press:active` shift `translateY(+2px)` (`+8 uPx` downward) and shrink exposed bottom lip `4px → 2px` (`14 → 8 uPx`); `.ar-tap-press:active` shifts `translateY(+1.5px) scale(0.98)` (`+6 uPx` downward, `0.98` uniform scale).
- **Focus & Scroll:** `:focus-visible` uses `2px solid #8F4F20` outline (`offset 2px`); `.ar-scroll` scrollbar `4px` thumb `rgba(128,128,128,0.35)`.

#### B. Spacing & Geometry Conversion Table
| CSS Value | Exact `CSS px` | `1280w` uPx (`roundEven`) | `em` (`÷ 12`) | Common Usage |
| --- | --- | --- | --- | --- |
| Border `1px` / `1.5px` | `1px` / `1.5px` | `4 uPx` / `6 uPx` | `0.08 em` / `0.13 em` | Thin dividers, inner bar highlight thickness |
| Border `2px` / Press `2px` | `2px` | `8 uPx` | `0.17 em` | Standard flat-sticker border width & downward lip press travel |
| Lip `4px` / Gap `4px` | `4px` | `14 uPx` | `0.33 em` | Standard `4px` sticker bottom lip, `gap-1` tight spacing, scrollbar width |
| Radius `6px` / Margin `6px` | `6px` | `22 uPx` | `0.50 em` | Phone shell outer frame bezel (`6px`), small chip radius, `gap-1.5` |
| Spacing `8px` (`p-2`, `gap-2`) | `8px` | `30 uPx` | `0.67 em` | Compact card/pill padding, small badge rounding |
| Gap `10px` (`gap-2.5`) | `10px` | `36 uPx` | `0.83 em` | Form/list row spacing, FAB column gap |
| Radius `12px` (`p-3`, `gap-3`) | `12px` | **`44 uPx`** (`1.00 em`) | **`1.00 em`** | Universal `.duo-card` / button corner radius, standard card padding & spacing |
| Spacing `14px` | `14px` | `52 uPx` | `1.17 em` | Comparison/quiz comfortable inner padding |
| Spacing `16px` (`p-4`, `gap-4`) | `16px` | `58 uPx` | `1.33 em` | Screen horizontal gutter (`px-4`), grid gaps (`gap-4`), primary card padding |
| Spacing `20px` (`px-5`) | `20px` | `74 uPx` | `1.67 em` | Active Quiz generous horizontal margin (`px-5`) |
| Icon `24px` (`w-6 h-6`) | `24px` | `88 uPx` | `2.00 em` | Action icons (`checkFilled`, `closeFilled`, camera shutter, comparison leaf header) |
| FAB / Touch `40px` / `44px` | `40px` / `44px` | `148 uPx` / `162 uPx` | `3.33 em` / `3.67 em` | Right-column FAB diameter (`40px`→`148 uPx`), CTA `min-height` (`44px`→`162 uPx`), comparison leaf hero (`40px`) |
| Hero Icon `48px` | `48px` | `176 uPx` | `4.00 em` | Unboxed `QuizHero` / `TrophyHero` icons |
| Star/Heart Side `52px` & Center `62px` | `52px` / `62px` | `192 uPx` / `228 uPx` | `4.33 em` / `5.17 em` | Arched Summary stars & Out-of-Lives cracked hearts |

---

### 1.5 Complete CSS Transition & `@keyframes` Motion Ledger (Lines `52–501`)

All 41 `@keyframes` blocks plus CSS transitions and accordion rules extracted verbatim from `plant_growth_design_system_preview.html` (CSS motion `px` scaled by `3.678×` for Unity):

| # | Class / Keyframe | Keyframes & Transform / Property Spec (CSS → `1280w uPx`) | Duration & Delay | Easing Curve | Unity Implementation Mapping |
| --- | --- | --- | --- | --- | --- |
| **G1** | `.ar-phone button, summary` | `transform` `120ms`, `background-color`/`border-color`/`color`/`opacity` `150ms` | `0.12s` / `0.15s` | `ease` | `UIButtonVisual` press lerp + state color update |
| **G2** | `.duo-btn-*:active` / `.ar-btn-press:active` | `translateY(2px)` (`-8 uPx` Y) + `border-bottom-width: 2px` (`14 → 8 uPx`) | `0.12s` | `ease` | `UIButtonVisual.PressStyle.StickerLip` (`Face` dips down `-8 uPx`) |
| **G3** | `.ar-tap-press:active` | `translateY(1.5px) scale(0.98)` (`-6 uPx` Y, `0.98` scale) | `0.12s` | `ease` | `UIButtonVisual.PressStyle.BorderlessTap` |
| **G4** | `.ar-accordion-body` / `.is-open` | `grid-template-rows: 0fr ↔ 1fr` + `opacity: 0 ↔ 1` | `0.24s` rows, `0.20s` alpha | `cubic-bezier(0.22, 1, 0.36, 1)` | Dynamic `TMP_Text.ForceMeshUpdate` + `AnimatePreferredHeight` + chevron `0° ↔ 180°` |
| **1** | `arPulse` (`.ar-pulse`) | `0%,100%`: `scale(1) op(0.82)` → `50%`: `scale(1.18) op(0.35)` | `1.8s` loop | `ease-in-out infinite` | `Update()` sine pulse on Scan detecting / Marker status dot |
| **2** | `fabGlow` (`.ar-fab-pulse`) | `box-shadow`: Chestnut ring `0 → 7px` (`0 → 26 uPx`), `alpha 0.48 → 0` | `2.0s` loop | `ease-in-out infinite` | Expanding hollow `circleRingSprite` child on `0/5` Parts & ready Save Shutter |
| **3** | `quizStarPop` (`.quiz-star-pop`) | `0%`: `op(0) scale(0.25) rot(-28°) y(+8px/+30 uPx)` → `65%`: `op(1) scale(1.22) rot(+8°) y(-2px/-8 uPx)` → `100%`: rest | `0.48s` (`0.12/0.38/0.64s` delays) | `cubic-bezier(0.22, 1.4, 0.36, 1)` | `UITransitionHelper.PopOvershoot` |
| **4** | `quizSummaryReveal` (`.quiz-reveal`, `.quiz-actions-in`, `.cel-text-in`) | `0%`: `op(0) y(+8px)` (`-30 uPx`) → `100%`: `op(1) y(0)` | `0.34s` (reveal `@1.16s`, actions `@1.82s`, cel `@0.24/0.38s`) | `ease-out both` | `UITransitionHelper.FadeSlideUp` |
| **5** | `quizFadeScaleIn` (`.quiz-scale-in`) | `0%`: `op(0) scale(0.84) y(+8px)` → `70%`: `op(1) scale(1.03)` → `100%`: rest | `0.38s` | `cubic-bezier(0.22, 1.25, 0.36, 1)` | `UITransitionHelper.PopOvershoot` / `FadeSlideUp` |
| **6** | `quizHeroIconPop` (`.quiz-hero-pop`) | `0%`: `op(0) scale(0.45) y(+10px/+36 uPx) rot(-8°)` → `68%`: `scale(1.12) y(-2px) rot(+3°)` → `100%`: rest | `0.46s` (`0.06s` delay) | `cubic-bezier(0.22, 1.35, 0.36, 1)` | `UITransitionHelper.PopOvershoot` |
| **7** | `quizStaggerIn` (`.quiz-stagger-in`) | `0%`: `op(0) y(+12px/-44 uPx) scale(0.96)` → `100%`: rest | `0.36s` staggered | `cubic-bezier(0.22, 1.15, 0.36, 1)` | `UITransitionHelper.FadeSlideUp` |
| **8** | `quizQuestionMaskReveal` (`.quiz-question-mask`) | `0%`: `op(0) clip(bottom 100%) y(+16px/-58 uPx)` → `20%`: `op(1)` → `100%`: `clip(0%) y(0)` | `0.48s` (`0.12s` delay) | `cubic-bezier(0.22, 1, 0.36, 1)` | `RectMask2D` + `UITransitionHelper.MaskRevealUp` |
| **9** | `quizOptionFadeSlide` (`.quiz-opt-slide-in`) | `0%`: `op(0) y(+18px/-66 uPx)` → `100%`: `op(1) y(0)` | `0.38s` (`0.30s + i*0.08s`) | `cubic-bezier(0.22, 1.08, 0.36, 1)` | Wrapper `FadeSlideUp` (`0.30s + i*0.08s`) |
| **10** | `compareRevealIn` (`.compare-reveal-in`) | `0%`: `op(0) y(+16px/-58 uPx) scale(0.96)` → `100%`: rest | `0.52s` (`0.18/0.38/0.60/1.48s`) | `cubic-bezier(0.22, 1, 0.36, 1)` | Slow `FadeSlideUp` (`0.52s`) |
| **11** | `compareBarGrow` (`.compare-bar-grow`) | `transform-origin: bottom`; `0%`: `op(0) scaleY(0)` → `15%`: `op(1)` → `100%`: `scaleY(1)` | `0.64s` (`0.86/0.94s + i*0.14s`) | `cubic-bezier(0.22, 1.06, 0.36, 1)` | Bottom-pivot `ScaleYFromZero` |
| **12** | `compareBarValIn` (`.compare-bar-val-in`) | `0%`: `op(0) y(+6px/-22 uPx)` → `100%`: `op(1) y(0)` | `0.30s` (`1.18s+`) | `ease-out both` | Delayed `FadeSlideUp` on numeric labels |
| **13** | `quizHeartEmptyPop` (`.quiz-heart-pop`) | `0%`: `op(0) scale(0.45) rot(-14°) y(-4px)` → `60%`: `scale(1.14) rot(+6°)` → `82%`: `scale(0.96) rot(-4°)` → `100%`: rest | `0.42s` (`0.12/0.36/0.60s`) | `cubic-bezier(0.22, 1.3, 0.36, 1)` | `PopOvershoot` wobble on broken hearts |
| **14** | `quizFeedbackPopUp` (`.quiz-feedback-pop`) | `0%`: `op(0) translateY(100%)` → `72%`: `op(1) translateY(-4px/+14 uPx)` → `100%`: `0` | `0.32s` | `cubic-bezier(0.22, 1.18, 0.36, 1)` | `SlideAnchored` + overshoot settle |
| **15** | `quizErrorShake` (`.quiz-error-shake`) | `x`: `0 → -6px → +6px → -4px → +4px → -2px → 0` (`±22 uPx`) | `0.38s` | `ease-in-out both` | `UITransitionHelper.ShakeHorizontal(22f, 0.38f)` |
| **16–17** | `tabCrossfadeIn` / `Out` | `opacity: 0 ↔ 1` | `0.24s` | `ease-out` | `UIScreenRouter` / `CrossfadePair` |
| **18–21** | `screenSlideInRight` / `FadeScaleOut` / `SlideInLeft` / `SlideOutRight` | Slide `±28px` (`±102 uPx`) + outgoing `scale(1 → 0.97)` | `0.26s` in / `0.24s` out | `cubic-bezier(0.22, 1, 0.36, 1)` / `ease-out` | `UITransitionHelper.SlideScalePair` (`102f`) |
| **22–25** | `quizSlideScaleInRight` / `OutLeft` / `InLeft` / `OutRight` | In `±34px` (`±126 uPx`) `scale(0.95 → 1)`; Out `∓20/28px` (`74/102 uPx`) `scale(1 → 0.94)` | `0.28s` in / `0.24s` out | `cubic-bezier(0.22, 1.08, 0.36, 1)` / `ease-out` | `UITransitionHelper.SlideScalePair` |
| **26** | `trophyWaveDrift` (`.trophy-wave-front` / `-back`) | `translateX(0 → -40px)` (`-148 uPx`) tiled horizontal drift | `2.6s` front, `3.8s` reverse back | `linear infinite` | Counter-scrolling `RawImage.uvRect` inside trophy mask |
| **27** | `trophyLiquidRise` (`.trophy-liquid-rise`) | `translateY(68px → --trophy-y)` (`250 uPx → target`) | `0.72s` | `cubic-bezier(0.22, 1, 0.36, 1)` | Masked trophy liquid vertical rise coroutine |
| **28** | `modalScrimFade` (`.modal-scrim-in`) | `opacity: 0 → 1` | `0.18s` | `ease-out both` | `UITransitionHelper.Fade` on `modalScrim` |
| **29** | `modalPopIn` (`.modal-pop-in`) | `0%`: `op(0) scale(0.92)` → `100%`: `op(1) scale(1)` (anchored per modal pivot) | `0.20s` | `cubic-bezier(0.22, 1.15, 0.36, 1)` | `UITransitionHelper.PopIn` |
| **30** | `arRestartSpinCCW` (`.ar-restart-spin`) | `rotate(0° → -376° → -360°)` (`+Z` CCW in Unity UI) | `0.48s` | `cubic-bezier(0.22, 1.15, 0.36, 1)` | `UITransitionHelper.SpinZCCW` |
| **31** | `modalPopOut` (`.modal-pop-out`) | `0%`: `op(1) scale(1)` → `100%`: `op(0) scale(0.92)` | `0.17s` | `ease-in forwards` | `UITransitionHelper.PopOut` |
| **32** | `celCardPop` (`.cel-card-pop`) | `0%`: `op(0) scale(0.72) y(+22px)` → `62%`: `scale(1.05) y(-4px)` → `82%`: `scale(0.98) y(+1px)` → `100%`: rest | `0.46s` | `cubic-bezier(0.22, 1.35, 0.36, 1)` | `CelebrationModalView` elastic card entrance |
| **33** | `celBadgePop` (`.cel-badge-pop`) | `0%`: `op(0) scale(0.2) rot(-24°)` → `58%`: `scale(1.18) rot(+8°)` → `80%`: `scale(0.95) rot(-4°)` → `100%`: rest | `0.56s` (`0.12s` delay) | `cubic-bezier(0.22, 1.35, 0.36, 1)` | `PopOvershoot` on gold medallion |
| **34** | `celRingBurst` (`.cel-ring-burst`) | `opacity: 0.9 → 0`, `scale(0.45 → 1.55)` | `0.72s` (`0.14s` delay) | `ease-out both` | Single expanding shockwave ring coroutine |
| **35** | `celRaysSpin` (`.cel-rays-spin`) | `rotate(0° → 360°)` (`25.7°/s`) | `14s` loop | `linear infinite` | Continuous `raysRect` Z rotation |
| **36** | `celSparkleTwinkle` (`.cel-sparkle-twinkle`) | `0%,100%`: `scale(0.75) op(0.55)` → `50%`: `scale(1.15) op(1)` | `1.6s` loop | `ease-in-out infinite` | Oscillating corner sparkle loop |
| **37** | `celConfettiBurst` (`.cel-confetti`) | Burst `0 → (--cx, --cy)` `scale(0.3 → 1.05) op(1)` → fall `cy+14px` `rot+45°` `scale(0.7) op(0)` | `0.95s` (`--cd` stagger `0.15–0.25s`) | `cubic-bezier(0.16, 1, 0.3, 1)` | Deterministic vector burst + gravity drop |
| **38** | `snapFlashOut` (`.snap-flash-out`) | Warm Ivory overlay `opacity: 0.72 → 0` | `0.16s` | `ease-out forwards` | Fullscreen Ivory flash overlay coroutine |
| **39** | `snapFlyIntoCollection` (`.snap-fly-card`) | `0%`: `scale(1) r=16px` → `24%`: `y(-6px) scale(0.84) r=22px` → `100%`: `(dx, dy) scale(0.08) op(0.12) r=28px` | `0.50s` | `cubic-bezier(0.32, 0, 0.2, 1)` | Screenshot thumbnail `FlyRectToTarget` into Gallery btn |
| **40** | `arCatchBump` (`.ar-catch-bump`) | `0%,100%`: `scale(1)` → `45%`: `scale(1.16)` → `75%`: `scale(0.96)` | `0.34s` | `cubic-bezier(0.22, 1.35, 0.36, 1)` | Gallery button catch-bump after fly completes |
| **41** | `arBadgePop` (`.ar-badge-pop`) | `0%`: `scale(0.55)` → `55%`: `scale(1.38)` → `100%`: `scale(1)` | `0.36s` | `cubic-bezier(0.22, 1.4, 0.36, 1)` | Gallery count badge overshoot pop |

---

## Section 2 — Screen-by-Screen Component Ledger (Views 0–16)

Every component across all 17 views is documented using `k = 3.67816×` (`348px → 1280px`) and `1.00 em = 12px CSS = 44 uPx` (hard touch-target minimum `>= 96 uPx`).

---

### View 0 — Global Shell, Safe-Area Chrome, Bottom Tab Bar & Toast
Sources: `renderSystemStatusBar` (1630–1664), `renderSystemNavBar` (1666–1683), `renderBottomTabBar` (1583–1608), `renderPhone` (1685–1790).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Proportional Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `PhoneRoot` (`#phone-root`) | Root full-height flex column hosting status bar, stage, tab bar, overlays, system nav | `w-full h-full`, inner viewport `348×753.7px` → `1280×2772 uPx` | Inherits `.ar-phone` Nunito Sans `font-medium` | Pointer capture listener closes & commits open FAB modals on outside tap | `—` |
| `StatusBarChrome` | Top safe-area inset (`9:41`, cutout punch-hole or notch, signal/Wi-Fi/battery) | `top-0 inset-x-0 h-[34px] px-5 z-40` → `126 uPx` tall, `74 uPx` H-pad (`2.86 / 1.67 em`); punch-hole `15×15px` (`56 uPx`) @ `top:9px`, notch `112×22px` (`412×80 uPx`) | Ink `#3B2A1E` light bg / `#FFFDF9` dark AR or App Exited | `pointer-events-none`; mapped in Unity via `Screen.safeArea` top inset | `—` |
| `ScreenStageHost` (`#phone-screen-stage`) | Main screen flex container between top status bar and bottom tab bar | `relative flex-1 flex flex-col overflow-hidden` | Transparent host | Hosts `#tab-crossfade-ghost` + incoming layer (`tabCrossfade`, `screenPush/Pop`, `quizPush/Pop`) | `—` |
| `BottomTabBar` | Persistent 3-tab root switcher; visible on `active`, `conditions`, `parts`, `zoom`, `system`, `collection`, `progress`, and non-playing `quiz`; hidden on `scan`, `compare`, `help`, `quiz:playing` | `z-30 grid-cols-3 gap-1.5 px-2` (`22 uPx` gap, `30 uPx` H-pad); `py-1.5` (`22 uPx`) with Nav ON or `pt-1.5 pb-3` (`22/44 uPx`) with Nav OFF | Bg `#FFFDF9`; top `2px` (`8 uPx`) `#E3D6C6` border | Anchored static across tab crossfades (`0.24s ease-out`) | `—` |
| `BottomTabButton[0..2]` (`[data-nav]`) | Tabs: `AR Lab` (`active`, `leaf`), `Quiz` (`quiz`, `quiz`, locked if `savedCount == 0`), `Progress` (`progress`, `trophy`) | Flex column centered, `gap-0.5` (`8 uPx`), `py-1`, `min-h-[44px]` (`162 uPx`, `3.67 em`); icon `14px` (`52 uPx`), lock glyph `10px` (`36 uPx`) | Active: bg `#F3E2CE`, `2px #8F4F20`, ink `#683714`; Inactive: transparent, ink `#705A47`; Locked: bg `#F3ECE2`, ink `#9C8B7A`, `op 0.6`; `.duo-nav-label text-xs` (`44 uPx`) | `.ar-tap-press` (`+6 uPx` down, `0.98` scale); locked Quiz tap triggers toast | Optional `buttonPress`; `toastShow` on locked |
| `ToastOverlayPill` | Top floating notification for status, lock errors, save & discovery progress | `top-[88px] inset-x-0 z-50 px-4` (`top 324 uPx`); pill `px-3.5 py-1.5` (`52×22 uPx`) | Bg `#26180F`, `2px` `#26180F` border, `r=12px` (`44 uPx`), `#FFFDF9` `text-xs font-bold` (`44 uPx`) | Fade/slide in (`0.22s`), hold `2.2s`, fade out (`0.20s`), interruptible | Optional `toastShow` |
| `GestureNavPill` | Home gesture indicator when 3-button nav bar is OFF | `bottom-1.5` (`22 uPx`), centered `w-24 h-1` (`354×4 uPx`) | Pill `#3B2A1E` @ `35%` (or `#FFFDF9` @ `45%` on dark AR) | Hardware/OS provided in Unity (`SafeArea` bottom inset) | `—` |
| `SystemNavBar3Btn` | Android 3-button soft nav preview toggle (`Back`, `Home`, `Recents`) | `h-[40px] px-6 z-40 grid-cols-3` (`148 uPx` tall, `88 uPx` H-pad); SVGs `15/15/14px` (`56/52 uPx`) | Bg `#171412`, top `1px #2E2620`, ink `#EAE3DC` | `active:scale-90 transition`; handled by Android OS `SafeArea` in Unity | `—` |

---

### View 1 — Scan Screen (`scan`)
Sources: `renderFramingReticle` (1610–1628), `renderArWorkspace` when `isScan` (1843–1873). Unbranded camera view (no app title).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Proportional Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `ScanWorkspaceRoot` | Full camera feed stage with safe top inset | `flex-1 justify-between px-2.5 pb-2.5 pt-[38px]` (`36 uPx` sides/bot, `140 uPx` top) | Live ARCore camera feed (preview simulates Luma presets) | Static | `—` |
| `ScanHelpButton` (`[data-action="open-help"]`) | Opens `AR Guide & Help` screen (`HudSheet.Help`) | Top bar right-aligned `w-9 h-9` (`132×132 uPx` touch target); `help` icon `16px` (`58 uPx`) | Bg `#FEF3D1`, `2px #E5A000`, `4px` bottom lip, ink `#9E6300`, `r=12px` (`44 uPx`) | `.ar-btn-press` (`+8 uPx` Y, lip `4→2px`) | Optional `buttonPress` |
| `FramingReticleBox` | 4-corner marker alignment guide centered in AR viewport | Centered `w-36 h-36` (`530×530 uPx`, `12.0 em`); 4 corners `w-7 h-7` (`102×102 uPx`) | `4px` (`14 uPx`) L-strokes `#8F4F20` (`chestnut`), `r=12px` (`44 uPx`) | Gentle alpha breathe on Unity camera scan | `—` |
| `MarkerGhostCard` | Sample marker silhouette inside reticle prior to detection | Centered inside reticle `w-24 h-24` (`354×354 uPx`); `leaf` `26px` (`96 uPx`) + label | Bg `#FFFDF9`, `2px dashed #B8A592`, `r=12px`, leaf `#4A7C38`, `"Marker"` `.duo-nav-label text-xs` (`44 uPx`) | Swaps out on marker lock | `—` |
| `ScanIdlePromptCard` | Default instruction prompt below reticle (`!scanDetecting`) | `gap-3` (`44 uPx`) below reticle, `px-3 py-1.5` (`44×22 uPx`) | Bg `#FFFDF9`, `2px #E3D6C6`, `3px` lip `#D2C0AA`, `.duo-body text-xs` (`44 uPx`) `#705A47` | Visible while `scanDetecting == false` | `—` |
| `ScanDetectingPill` | Active lock indicator (`scanDetecting == true`, replaces idle prompt) | `gap-3` below reticle, `px-3 py-1.5`, `gap-1.5` (`22 uPx`), dot `w-2.5 h-2.5` (`36 uPx`) | Bg `#F3E2CE`, `2px #8F4F20`, `#683714` `text-xs font-bold` (`44 uPx`), dot `#8F4F20` | Dot runs `.ar-pulse` (`1.8s` loop) | `—` |

---

### View 2 — Active AR Workspace (`active`)
Sources: `renderArWorkspace` (1819–2062).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Proportional Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `ArTopStatusPill` | Live marker detection indicator (`Marker detected` vs `Marker not detected`) | Top-left bar, `px-2.5 py-1` (`36×14 uPx`), `gap-1.5`, dot `w-2.5 h-2.5` (`36 uPx`) | Ivory `#FFFDF9` card (`2px #E3D6C6`, `3px` lip `#D2C0AA`), ink `#3B2A1E` `text-xs font-bold`; dot `#4A7C38` (detected) / `#E5A000` (lost) | Subtle dot pulse while tracking | `—` |
| `ArTopHelpButton` | Persistent Help trigger (`open-help`) | Top-right bar `w-9 h-9` (`132×132 uPx`), `help` `16px` (`58 uPx`) | Bg `#FEF3D1`, `2px #E5A000`, `4px` lip, ink `#9E6300` | `.ar-btn-press` | Optional `buttonPress` |
| `Seedling3DStage` (`#ar-seedling-wrap`) | Centered AR specimen / 3D growth model scaled by `ZoomScale` (`1.0×–3.0×`) | `inset-0 pb-[110px]` (`404 uPx` bottom clearance) | 3D bean growth meshes (`SeedCoat`, `Root`, `LateralRoots`, `Hypocotyl`, `Cotyledons`) | Continuous growth interpolation + 1-finger orbit + 2-finger pinch zoom | `—` |
| `HotspotPinsOverlay` (`#ar-hotspots-pins`) | 5 growth-gated anatomical pins projected in screen space synced to `zoom` | `w-60 h-64` (`882×942 uPx`) centered over seedling; each `[data-pin]` hit box `w-7 h-7` (`102×102 uPx`), outer ring `w-4 h-4` (`58 uPx`), inner dot `w-2.5 h-2.5` (`36 uPx`) | White ring `#FFF` `2px` stroke (`#4A7C38` discovered / `#3B2A1E` undiscovered); dot `#F59E0B` SeedCoat, `#B8531E` Root, `#8F4F20` Lateral, `#2B7A9E` Hypocotyl, `#4A7C38` Cotyledons | `transform: scale(1.25)` when selected; `NameTag` & discovery toast (`X/5`); fires `All 5 Parts` celebration only after last callout closes | `toastShow` on 1st tap; triggers Celebration after close if `5/5` |
| `PinCalloutCard` | Left-anchored detail card for tapped hotspot (`selectedPin != null`) | `left-3 w-48 p-2.5 space-y-1` (`44 / 706 uPx`), dynamic `top: clamp(14%, 44%, py*0.55%)`; close `11px`, body `max-h-16` (`236 uPx` scroll) | Bg `#FFFDF9`, `2px #8F4F20`, `4px` lip, `r=12px`; title `#8F4F20` `.duo-heading text-xs`; body `#705A47` `.duo-body text-xs` | `.modal-pop-in` (`0.20s`, `left center` origin); close `.ar-tap-press` | Flushes `celebrationFanfare` on last part close |
| `FabColumnAnchor` (`#zoom-fab-anchor`) | Right-edge vertical FAB stack; Zoom stays fixed at `top:0` while Parts/Conditions shift outward if Zoom drawer opens | Right edge aligned (`z-30`), `w-10` (`148 uPx`), default spacing `±48px` (`±176 uPx`) | Container transparent | Re-anchors Parts/Conditions smoothly around Zoom drawer | `—` |
| `PartsFabButton` | Opens `Parts` popover (`toggle-parts-modal`); disabled/greyed while playing | `w-10 h-10` (`148×148 uPx`), `top: -48px`, `partsStack` `18px` (`66 uPx`); badge `-top-1.5 -right-1.5 min-w-[18px] h-4` (`66×58 uPx`) | Closed `#E5F2DC`/`#4A7C38`/`#365E27`; Open `#4A7C38`/`#365E27`/`#FFF`; Playing disabled `#E3D6C6`/`#9C8B7A` `op 0.6`; Badge `#4A7C38` (`#8F4F20` + `✓` at `5/5`) | `.ar-btn-press`; `.ar-fab-pulse` (`2.0s` loop) when `0/5` explored | Toast `"Pause playback first"` when playing |
| `ZoomFabButton` | Expands stationary-thumb inline Zoom slider (`toggle-zoom-fab`) | `w-10 h-10` (`148×148 uPx`), `top: 0`, `zoomPlus` `16px` (`58 uPx`) | Bg `#E0F1F8`, `2px #2B7A9E`, `4px` lip, ink `#1B5A78` | `.ar-btn-press`; swaps in-place with `#zoom-inplace-track` | Optional `buttonPress` |
| `ConditionsFabButton` | Opens `Environment Conditions` popover (`toggle-cond-modal`); greyed while playing | `w-10 h-10` (`148×148 uPx`), `top: +48px`, `sliders` `16px` (`58 uPx`) | Closed `#FDE6D4`/`#B8531E`/`#8A3A10`; Open `#B8531E`/`#8A3A10`/`#FFF`; Playing disabled `#E3D6C6`/`#9C8B7A` `op 0.6` | `.ar-btn-press` | Toast `"Pause playback first"` when playing |
| `NarrationAccordionCard` | Stage summary & description; **expanded by default** (`statusCollapsed = false`) | Bottom stack top (`px-3 py-2`), header `gap-2`, glyphs `14×14px` (`52 uPx`), chevron `13px` (`48 uPx`) | `.duo-card` (`#FFFDF9`, `2px #E3D6C6`, `3px` lip `#D2C0AA`), title `#3B2A1E` `.duo-heading text-xs ar-tabular`, desc `#705A47` `.duo-body text-xs` | `.ar-btn-press` tap; chevron `0°↔180°`; body `.ar-accordion-body` (`0.24s`) | Optional `accordionToggle` |
| `PlaybackAndSaveCard` | Main bottom AR transport & snap card above BottomTabBar | `duo-card p-2.5 space-y-1.5` (`36 uPx` pad, `22 uPx` gap) | Bg `#FFFDF9`, `2px #E3D6C6`, `3px` lip `#D2C0AA` | Opacity `0.4` + non-interactive when Tracking Lost | `—` |
| `PlayPauseButton` | Plays/pauses timeline (`toggle-play`); reliable mid-animation | `w-7 h-7` (`102×102 uPx` min touch >=96), icon `11px` (`40 uPx`) | Bg `#8F4F20`, `3px #683714` lip, ink `#FFFFFF`, `r=12px` | `.ar-btn-press`; never recreated during playback updates | Optional `buttonPress` |
| `TimelineScrubber` & `DayNotches` | Continuous scrub bar `0..1` + `"Day"` label (`w-7`) & 5 tick marks `0–4` (`w-px h-1`, numerals) | Scrubber `flex-1 h-1.5` (`22 uPx`), ticks `text-xs ar-tabular` (`44 uPx`) | Accent `#8F4F20`, notch/text `#705A47` | Pauses playback on scrub drag; updates DOM/slider without rebuild | `—` |
| `SpeedCycleButton` | Cycles `0.5× → 1× → 2×` (`cycle-speed`) | `w-7 py-0.5` (`102 uPx` hit width), `text-xs font-bold ar-tabular` | Bg `#E5F2DC`, `2px #4A7C38`, `3px` lip, ink `#365E27` | `.ar-btn-press` + speed toast | `toastShow` |
| `SaveReadyPrompt` | Inline hint rendered only when `canSaveCurrent()` (`Day 5`, not yet collected) | `flex justify-center gap-1`, inline `camera` `12px` (`44 uPx`) | `text-xs font-bold` `#8F4F20`, camera glyph `#8F4F20` | Conditionally mounted at `savable == true` | `—` |
| `SaveBar.ReplayButton` | Far-left borderless reset to Day 0 aligned vertically under `PlayPauseButton`; greyed at Day 0 | `absolute left-0` `w-8 h-8` (`118×118 uPx`), `reset` `17px` (`62 uPx`) | Borderless transparent, ink `#8F4F20` (`#9C8B7A op 0.5` when disabled) | `.ar-tap-press` + `.ar-restart-spin` (`0° → -376° → -360°`, `0.48s`) | Toast `"Restarted to Day 0"` |
| `SaveBar.GalleryButton` (`#ar-collection-btn`) | Opens Gallery (`open-collection`); borderless with count badge (`✓` at `6`); greyed if `0` saved or playing | Centered row `gap-3`, `w-10 h-10` (`148 uPx`), `gallery` `20px` (`74 uPx`), badge `min-w-[18px] h-4` (`66×58 uPx`) | Borderless transparent, ink `#9E6300` (`#9C8B7A` disabled); badge `#4A7C38` (`#8F4F20` at `6/6`) | `.ar-tap-press`; receives `.ar-catch-bump` (`0.34s`) + `.ar-badge-pop` (`0.36s`) on snap completion | Toast `"Save 1 condition first"` / `"Pause playback first"` if disabled |
| `SaveBar.SaveShutterButton` | Collects current condition (`snap-save`); disabled unless `Day 5` & unsaved | Center of SaveBar `w-11 h-11 rounded-[12px]` (`162×162 uPx`), `camera` `17px` (`62 uPx`) | Ready: `#8F4F20`, `2px #8F4F20`, `4px #683714` lip, `#FFF`; Locked: `#E3D6C6`, `2px #B8A592`, `#9C8B7A op 0.6` | `.ar-fab-pulse` (`2.0s`); `.ar-btn-press`; triggers Warm Ivory `.snap-flash-out` (`0.16s`) + `.snap-fly-card` (`0.50s`) to Gallery | **`playCameraSnapSound()`** (`cameraSnap`) + toast `"Condition Saved (X/6)"` + `6/6` Celebration |
| `SaveBar.ToggleHotspotsButton` | Shows/hides 3D hotspot pins (`toggle-hotspots`); swaps `hotspot` ↔ `hotspotOff` icon only | Centered row right of Save shutter `w-10 h-10` (`148 uPx`), icon `20px` (`74 uPx`) | Borderless transparent (`border:none`), constant ink `#2B7A9E` | `.ar-tap-press` | Toast `"Hotspots Visible"` / `"Hotspots Hidden"` |

---

### View 3 — Parts Collection FAB Popover (`parts`)
Sources: `renderPartsFabModal` (2128–2162), `bindPhoneEvents` (3061–3085).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Proportional Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `PartsModalCard` (`#ar-parts-modal`) | Right-anchored drawer listing all 5 plant parts (no top-right Close button; outside tap closes & passes through) | `right-12 w-56 max-h-56` (`right 176 uPx`, width `824 uPx`, maxH `824 uPx` scroll), `top: partsTop - 10px`, `p-2.5 space-y-1.5` | Bg `#FFFDF9`, `2px #8F4F20`, `4px` lip, `r=12px` | `.modal-pop-in` (`0.20s`, `transform-origin: right top`) | `—` |
| `PartsTriangleConnector` | Visual tail pointing horizontally to `PartsFabButton` | `absolute -right-[7px] top-[24px] w-3 h-3 rotate-45` (`44×44 uPx` diamond) | Bg `#FFFDF9`, top & right `2px solid #8F4F20` | Moves with popover | `—` |
| `PartsHeaderTitle` | Discovery progress header | Top of drawer scroll container | `"Parts (X/5)"`, `.duo-display text-sm` (`52 uPx`), `#8F4F20` | Updates immediately on pin explore | `—` |
| `PartsDiscoveredRow[0..4]` | Independent accordion button per discovered part (`[data-part-acc]`) | `rounded-[12px] p-2`, dot `w-2.5 h-2.5` (`36 uPx`), title `text-xs duo-heading`, chevron `12px` (`44 uPx`), desc `.duo-body text-xs pt-1.5` | Bg `#FFFDF9`, `2px #E3D6C6`, part-colored dot, title `#3B2A1E`, desc `#705A47` | `.ar-tap-press`, `.ar-accordion-body` (`0.24s`), chevron `0°↔180°` | Optional `accordionToggle` |
| `PartsUndiscoveredRow[0..4]` | Locked placeholder for unexplored parts | `rounded-[12px] p-2` | Transparent/Ivory, `2px dashed #B8A592`, `"Undiscovered Part"` `.duo-body text-xs` `#705A47` | Non-interactive | `—` |

---

### View 4 — Zoom FAB Inline Slider Drawer (`zoom`)
Sources: `renderZoomFabSlider` (2164–2190).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Proportional Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `ZoomInplaceTrack` (`#zoom-inplace-track`) | Anchored vertical zoom slider `[1.0×..3.0×]` whose track shifts around the stationary `[🔍+]` thumb | `absolute -left-0.5 w-11 h-36` (`162×530 uPx`), `top: -aboveOffset`, `touch-none` | Bg `#FFFDF9`, `2px #2B7A9E`, `4px` bottom lip, `r=12px` | `.modal-pop-in` (`0.20s`) / `.modal-pop-out` (`0.17s`), `transform-origin: center (aboveOffset + 20)px` | `—` |
| `ZoomEndLabels` (`3.0×` / `1.0×`) | Top and bottom zoom bound indicators | `top-1` & `bottom-1 inset-x-0` (`14 uPx` inset) | `text-xs font-bold ar-tabular` (`44 uPx`), `#705A47` | Static | `—` |
| `ZoomVerticalRailAndFill` | Visual vertical slider bar behind thumb | `left-1/2 -translate-x-1/2 top-6 bottom-6 w-2` (`top/bot 88 uPx`, `w=30 uPx`) | Track `#E3D6C6`, active bottom-anchored fill `#2B7A9E`, `r=12px` | Smooth height update during drag | `—` |
| `ZoomStationaryThumb` (`#zoom-inplace-thumb`) | Draggable icon thumb matching initial Zoom FAB coordinates | `w-10 h-10` (`148×148 uPx`), `top: 20 + (1 - norm)*64`, `zoom` `15px` (`56 uPx`) | Bg `#2B7A9E`, `2px #1B5A78`, ink `#FFFFFF`, `r=12px` | Tap on thumb closes drawer (`modal-pop-out`); vertical drag adjusts zoom `1.0×–3.0×` | Optional `buttonPress` on close tap |
| `ZoomReadoutBadge` (`#zoom-inplace-badge`) | Live tabular zoom multiplier pill beside thumb | `right-12 px-2 py-0.5` (`176 uPx` left of thumb, `30×8 uPx` pad) | Bg `#26180F`, `2px #D99B66`, `#FFFDF9` `text-xs font-bold ar-tabular` | Updates continuously without rebuilding track | `—` |

---

### View 5 — Environment Conditions FAB Popover (`conditions`)
Sources: `renderConditionsFabModal` (2064–2126).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Proportional Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `ConditionsModalCard` (`#ar-cond-modal`) | Right-anchored drawer editing Water & Light presets (no top-right Done; snapshots pre-open state for Cancel; outside tap auto-commits) | `right-12 w-56 p-3 space-y-2.5` (`right 176 uPx`, width `824 uPx`), `bottom: -condTop` | Bg `#FFFDF9`, `2px #8F4F20`, `4px` lip, `r=12px` | `.modal-pop-in` (`0.20s`, `transform-origin: right bottom`) | `—` |
| `ConditionsTriangleConnector` | Tail pointing toward `ConditionsFabButton` | `absolute -right-[7px] bottom-[14px] w-3 h-3 rotate-45` (`44×44 uPx`) | Bg `#FFFDF9`, top & right `2px #8F4F20` | Moves with modal | `—` |
| `ConditionsHeaderAndNotice` | Title `"Conditions"` + warning `"Changing resets timeline to Day 0."` | Top block `space-y-0.5` | Title `.duo-display text-sm #8F4F20`; Notice `.duo-body text-xs #705A47` | Static | `—` |
| `WaterNotchedSlider` (`#cond-water-track`) | Label `"Water: None / Adequate / Excess"` + 3-notch (`0/50/100%`) track (no notch text) + draggable icon thumb | Track `h-7`, rail `h-2` (`30 uPx`), notches `w-1.5 h-3` (`22×44 uPx`), thumb `w-7 h-7` (`102 uPx`) with `14px` Water glyph | Label prefix `#1B5A78`; rail `#E3D6C6`, fill `#2B7A9E`, notches `#B8A592`, thumb `#FFFDF9` `2px #3B2A1E` (`Excess` drop fill matches `#0284C7` stroke) | Snap drag or tap on track resets simulation timeline to Day 0 | `—` |
| `LightNotchedSlider` (`#cond-light-track`) | Label `"Light: No Light / Adequate"` + 2-notch (`0/100%`) track (no notch text) + icon thumb | Same track geometry (`h-7`, `2` notches `0/100%`) | Label prefix `#9E6300`; fill `#E5A000`, notches `#B8A592`, thumb `#FFFDF9` `2px #3B2A1E`, Sun/Moon glyph `14px` | Snap drag or tap resets timeline to Day 0 | `—` |
| `ConditionsActionsRow` | Bottom `Cancel` (restores snapshot) + `Done` (commits & closes) | `pt-0.5 flex gap-2`, equal-width `flex-1 py-2` | `Cancel`: `.duo-btn-secondary`; `Done`: `.duo-btn-primary` | `.duo-btn-*:active` (`+8 uPx` lip dip) | Optional `buttonPress` |

---

### View 6 — Gallery Screen (`collection`)
Sources: `renderCollectionScreen` (2192–2293).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Proportional Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `GalleryScreenRoot` | Fullscreen collection canvas below status bar | `flex-1 pt-[34px] overflow-hidden`, body `p-3 space-y-3` | Canvas bg `#FAF6F0`, primary ink `#3B2A1E` | Pushed from AR (`screen-push-in` `0.26s`), popped on Back (`screen-pop-out`) | `—` |
| `GalleryTopBar` | Normal: `Back` + `"Gallery"` + `"Edit..."`; Delete mode: `Cancel` + `"Delete Conditions"` + `All/None` + `Delete (N)` | `px-3 py-2.5 min-h-[52px] border-b-2` (`192 uPx` minH); Back `w-8 h-8` (`118 uPx`), `back` `14px` (`52 uPx`) | Bottom border `#E3D6C6`; `"Gallery"` `text-base duo-display #8F4F20`; `"Edit..."` green `#4A7C38` on Ivory (greyed `#E3D6C6/#9C8B7A op 0.6` when `0` saved); `"Delete Conditions"` `#C93B33`; `Delete (N)` `.duo-btn-danger` greyed at `0` | `.ar-btn-press` on active header buttons | Optional `buttonPress` |
| `GalleryHintAndCompareRow` | Top-of-body hint (`"X/6 collected · Pick 2 to compare"` or `"{N} selected to delete"`) + `Compare` CTA | `flex justify-between gap-2`; Compare `px-3 py-1.5 gap-1.5` (`13px` `compare` icon) | Hint `.duo-body text-xs #705A47 ar-tabular`; Compare `#8F4F20`/`#683714` lip `#FFF` when `2` picked, else greyed `#E3D6C6/#9C8B7A op 0.6` | `.quiz-stagger-in` (`0.06s` delay) + `.ar-btn-press` | Optional `buttonPress` |
| `GalleryGrid` (`grid-cols-2 gap-3`) | 6-slot (`2×3`) experiment grid | `grid-cols-2 gap-3` (`44 uPx` gap); slot min height `min-h-[88px]` (`324 uPx`) | — | Staggered `.quiz-scale-in` (`0.12s + idx * 0.055s`) | `—` |
| `GallerySavedCard` (`[data-toggle-card]`) | Saved condition tile; tap selects for Compare (max 2) or Delete; **`550ms` long-press** opens single delete confirm | `.duo-card p-2.5 space-y-1.5`; Leaf badge `w-7 h-7` (`102 uPx`, `14px` `leaf`); selection check circle `w-5 h-5` (`74 uPx`, `11px` `check`); condition pill `px-2 py-1 gap-2` | Unselected `#FFFDF9`/`#E3D6C6`; Selected `#F3E2CE`/`#8F4F20` (Compare) or `#FDE4E1`/`#C93B33` (Delete); Leaf badge shaded by `health`; code `text-xs duo-heading`; health label `.duo-body text-xs #705A47` | `.ar-btn-press`; long-press triggers `ConfirmDialog` | `toastShow` on delete |
| `GalleryLockedSlot[i]` | Empty uncollected slot | `min-h-[88px] p-2.5 gap-1`, `lock` `14px` (`52 uPx`) | `2px dashed #B8A592`, `#9C8B7A`, `"Locked Slot"` `text-xs font-bold` | `.quiz-scale-in` staggered | `—` |
| `GalleryEmptyStateCard` | Full-width onboarding card when `savedCount == 0` | `duo-card p-5 text-center space-y-3` | `border-style: dashed; border-color: #B8A592`; CTA `Back to AR Lab` `.duo-btn-primary` | `.quiz-scale-in` (`0.08s`) | Optional `buttonPress` |

---

### View 7 — Comparison Screen (`compare`)
Sources: `renderCompareScreen` (2295–2458).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Proportional Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `CompareTopBar` | Back to Gallery + `"Comparison"` title | `px-3 py-2.5 min-h-[52px] gap-2 border-b-2`, Back `w-8 h-8` (`118 uPx`) | Parchment `#FAF6F0`, border `#E3D6C6`, Back `#4A7C38` on Ivory, title `text-base duo-display #8F4F20` | Screen transition push from Gallery / pop back | `—` |
| `ConditionCompareCard[A/B]` | Side-by-side summary cards for `A` (`#B8531E` Sienna) & `B` (`#2B7A9E` Slate-Blue) | `grid-cols-2 gap-2.5`, `.duo-card p-2.5 space-y-1.5`; top `LeafHero` **`40×40px`** (`148×148 uPx`, centered); bold pill `px-3 py-0.5`; Water/Light glyph+text rows | Pill bg `#FFF5EC` (`A`) / `#EEF7FB` (`B`), `2px` border & bold `.duo-display text-sm` ink `#B8531E` (`A`) / `#2B7A9E` (`B`); Leaf hero shaded by `leafColor` with specular shine & vein | `.compare-reveal-in` slow entrance (`0.52s` at `0.18s` `A`, `0.38s` `B`) | `—` |
| `MetricsComparisonCard` | Grouped bar chart comparing `Growth (%)`, `Root (mm)`, `Stem (mm)`, `Open (%)` | `duo-card p-3 space-y-2.5`; legend swatches `w-3 h-3 rounded-[4px]` (`44 uPx`); plot area `h-28` (`412 uPx`), bars `w-4 rounded-t-[8px]` (`58 uPx`, `max 82px` → `302 uPx`) | Title `.duo-heading text-xs`; legend codes color-matched (`#B8531E` / `#2B7A9E` `font-extrabold`); horizontal top/mid `border-dashed #E3D6C6`, solid baseline; zero bar `#E3D6C6` (`3px` stub) | Card `@0.60s`; bars `.compare-bar-grow` `scaleY(0→1)` `0.64s` (`0.86/0.94s + idx*0.14s`); numbers `.compare-bar-val-in` (`1.18/1.26s + idx*0.14s`) | `—` |
| `TakeawaySpoilerCard` (`[data-action="toggle-compare-takeaway"]`) | Entire card is interactive spoiler button toggling blurred preview vs revealed scientific takeaway | Outer `.compare-reveal-in` (`@1.48s`) wrapping full-width `p-3 space-y-1.5`; CTA pill `px-3 py-1.5 gap-1.5` (`13px` `eye`) | Bg `#E5F2DC`, border `#4A7C38` (`2px dashed` hidden / `solid` revealed, `4px` bottom lip); blurred preview `blur-[5px] op 0.45` behind Moss CTA `"Tap to reveal takeaway"` (`3px #365E27` lip); revealed shows `eyeOff` + `"Hide"` | `.ar-btn-press` on entire card surface (`+8 uPx` dip) | Optional `buttonPress` |

---

### Views 8–12 — Quiz Flow (All 5 States Under Unified `"Mung Bean Quiz"` Header)
Sources: `renderQuizScreen` (2531–2795), `renderQuizResultStar` (2460–2477), `renderQuizHeroIcon` (2479–2529). Note: Unified `#FAF6F0` `quizTitleBar` (`min-h-[52px]`, `"Mung Bean Quiz"` `#8F4F20`) appears at top of all 5 quiz stages; `BottomTabBar` hides only on `stage === 'playing'`.

| Stage / Component | Role / Function & State Logic | Position & Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| **V8 Confirm:** `QuizHeroIcon` & Card | First-time onboarding before Quiz starts | Centered `px-5 py-4`, `.duo-card p-5 space-y-3`, unboxed SVG **`48×48px`** (`176×176 uPx`) | Clipboard `#8F4F20` / `#683714`, Ivory lines `#FFFDF9`, Moss check badge `#4A7C38` | `.quiz-hero-pop` (`0.46s` `@0.06s`) | `—` |
| **V8 Confirm:** Copy, Chips & CTAs | Title `"Ready for the Quiz?"`, 3 chips (`3 Lives`, `N Qs`, `Timed`), `Start Quiz`, `Not Now` | Chips `px-2.5 py-1 gap-1` (`11px` icons); `Start Quiz` `w-full py-2.5` (`.duo-btn-primary`), `Not Now` `w-full py-2` (`.duo-btn-secondary`) | Chips `#FDE4E1`/`#C93B33`, `#E5F2DC`/`#4A7C38`, `#F3E2CE`/`#8F4F20` | Text `@0.18s`; chips `.quiz-scale-in` `@0.28/0.36/0.44s`; CTAs `.quiz-stagger-in` `@0.52/0.60s` | `—` |
| **V9 Review:** `TrophyHero`, Attempt/Best Cards & CTAs | Returning landing screen (`quizConfirmedOnce == true`) | Unboxed SVG **`48×48px`** (`176 uPx`); `grid-cols-2 gap-2.5` stat cards (`Last Attempt` + `Best Score`) + 2-col CTAs (`Try Again` + `Back to AR`) | `Last Attempt`: `#FFFDF9`, `sparkles` `12px`, `text-xl` (`74 uPx`) score, `check`/`clock` meta (no stars, no `"pts"`); `Best Score`: `#F3E2CE`, `2px #8F4F20`, `#683714` `"Personal Best"` | Hero `@0.06s`, text `@0.18s`, cards `@0.28/0.38s`, CTAs `@0.48/0.56s` | `—` |
| **V10 Playing:** Header Bar (`Back`, `ProgressBar`, `3 Hearts`) | Exit-confirm trigger, question progress fill, remaining lives | `px-5 pt-3 pb-1.5 gap-2.5`; Back `w-8 h-8` (`118 uPx`), bar `h-3.5` (`52 uPx`), stripe `h-1` (`14 uPx`), hearts `15px` (`56 uPx`) | Track `#E3D6C6`, fill `#8F4F20`, highlight `#D99B66`; hearts `#C93B33` / `#B8A592` | Bar `width` `0.30s`; Back opens Confirm exit modal | `—` |
| **V10 Playing:** Question & `2×2` Answer Tiles | Large question prompt + 4 answer buttons (no A/B/C/D tags) | Body `px-5 py-3` (`pb-44` when answered); Question `text-lg duo-display` (`66 uPx`); `grid-cols-2 gap-3`, tile `min-h-[92px] p-3` (`338 uPx`) `text-sm duo-heading` (`52 uPx`) | Tiles: Ivory `#FFFDF9`, `2px #E3D6C6`, `4px` lip; Correct: `#E5F2DC`/`#4A7C38`/`#365E27`; Wrong: `#FDE4E1`/`#C93B33`/`#A12A24`; Other `op 0.55` | Question `.quiz-question-mask` (`0.48s` `@0.12s`); tile wrappers `.quiz-opt-slide-in` (`0.30s + i*0.08s`); wrong button `.quiz-error-shake` (`±22 uPx`, `0.38s`) | **`playQuizFeedbackSound(isCorrect)`** (`quizCorrect` / `quizIncorrect`) |
| **V10 Playing:** Bottom Feedback Drawer | Slide-up answer feedback + Continue/Finish/See Result CTA | `absolute inset-x-0 bottom-0 z-30 px-5 py-3.5` (`pb-6` nav off) `rounded-t-[16px]`; icon `22px` (`80 uPx`), heart `15px`, title `text-base duo-display`, CTA `py-2.5 text-sm` | Correct: `#E5F2DC` / `2px top #4A7C38`, `#365E27`, CTA `#4A7C38`/`#365E27`; Wrong: `#FDE4E1` / `2px top #C93B33`, `#A12A24`, `.duo-btn-danger` | `.quiz-feedback-pop` (`0.32s` overshoot settle) | Triggered alongside option tap |
| **V11 Out of Lives:** Cracked Hearts, Message & CTAs | Failed run screen at `lives == 0` | `px-5 py-4` card (`border #C93B33`); 3 arched cracked hearts **`52 / 62 / 52px`** (`192/228/192 uPx`, center `-translate-y-1.5`) | Hearts `#C93B33`/`#9E2620` lip + `#FFFDF9` crack; `.duo-btn-primary` `Try Again`, `.duo-btn-secondary` `Back to AR` | Hearts `.quiz-heart-pop` (`0.12/0.36/0.60s`); copy `@0.94s`; CTAs `@1.12/1.22s` | **`playQuizOutOfLivesSound()`** (`outOfLives`, `0.12/0.36/0.60s`) |
| **V12 Summary:** Stars, Animated Score, Best Box & Celebration | Quiz completion review; triggers Mastery Celebration on `100%` | `#F3E2CE` card (`2px #8F4F20`); 3 arched stars **`52 / 62 / 52px`** (`192/228/192 uPx`); score `text-4xl` (`132 uPx`); `Best Score` card; 2-col CTAs | Stars `#F2B705`/`#B87B00`/`#9E6300` lip + `#FFF2BD` streak (empty `#E3D6C6`/`#B8A592`); score `#683714` (no `"pts"`); Best Score `#FFFDF9` / `#4A7C38` value | Stars `.quiz-star-pop` (`0.12/0.38/0.64s`) → reveal (`1.16s`) + `580ms` score tick → Best (`1.42s`) → CTAs (`1.82s`) → Mastery Celebration (`2.35s` on `100%`) | **`playQuizStarSequence(stars)`** (`0.12/0.38/0.64s`) + **`playScoreTickBlip`** (`1.16→1.74s`) + `celebrationFanfare` (`2.35s`) |

---

### View 13 — Overall Progress (`progress`)
Sources: `renderProgressTrophy` (2797–2838), `renderProgressScreen` (2840–2907).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `ProgressTopBar` | `"Overall Progress"` title + `Celebrate` celebration preview trigger | `px-3 py-2.5 min-h-[52px] border-b-2`; Celebrate `px-2.5 py-1 gap-1` (`12px` `sparkles`) | `#FAF6F0`, border `#E3D6C6`, title `text-base duo-display #8F4F20`, Celebrate ink `#4A7C38` on Ivory `border #B8A592` `3px` lip | `.ar-btn-press` on Celebrate | Triggers Celebration (`celebrationFanfare`) |
| `HeroTrophyCard` & `LiquidTrophySvg` | Overall completion `%` (`(condPct + partsPct + quizPct)/3`) + animated golden liquid fill inside clipped trophy vessel | `duo-card p-3 flex gap-3`; Trophy **`74×74px`** (`272×272 uPx`); title `text-xs uppercase`, `%` `text-2xl duo-display ar-tabular` (`88 uPx`), sub `.duo-body text-xs` | Card `#F3E2CE`, `2px #8F4F20`; Cup `#F3ECE2`, waves `#D98F00` / `#F2B705`, meniscus `#FFE082`, stroke `#683714`, handles `#8F4F20`, specular `#FFFDF9 op 0.72` | `.trophy-liquid-rise` (`0.72s`, `68px → fillY`) + continuous `.trophy-wave-front` (`2.6s`) & `.trophy-wave-back` (`3.8s reverse`) | `—` |
| `ProgressPillarCard[0..2]` | 3 pillars: `Conditions Collected (X/6)`, `Plant Parts Explored (X/5)`, `Quiz Mastery (bestCorrect/total)` | `duo-card p-3 space-y-2`; icon box `w-8 h-8` (`118 uPx`, `16px` icon); check `w-4 h-4`; bar `h-3` (`44 uPx`); right-aligned `Reset <id>` | Chestnut `#8F4F20`/`#F3E2CE`, Moss `#4A7C38`/`#E5F2DC`, Honey `#E5A000`/`#FEF3D1`; track `#E3D6C6`; Reset link `#A12A24` (`#9C8B7A op 0.6` at `0%`) | Progress `transition-all duration-300`; `.ar-tap-press` on active Reset links | Reset prompts `ConfirmDialog` |
| `ResetAllProgressButton` | Clears all 3 pillars (`Conditions`, `Parts`, `QuizConfirmedOnce = false`) via Confirm modal | `w-full py-2`, `trash` `12px` (`44 uPx`) | `.duo-btn-danger` (`#C93B33` / `#A12A24` lip); greyed `#E3D6C6/#9C8B7A op 0.6` at `0%` | `.duo-btn-danger:active` | Opens Confirm modal; `"Progress Reset"` toast on confirm |

---

### View 14 — AR Guide & Help (`help`)
Sources: `renderHelpScreen` (2909–2960).

| Component ID & Hierarchy | Role / Function & State Logic | Position & Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `HelpTopBar` | Back to AR + `"AR Guide & Help"` | `px-3 py-2.5 min-h-[52px] gap-2 border-b-2`, Back `w-8 h-8` | Border `#E3D6C6`, Back `#4A7C38` on Ivory, title `text-base duo-display #8F4F20` | `.ar-btn-press` | Optional `buttonPress` |
| `ReferenceMarkerCard` | Companion marker summary | `duo-card p-2.5 gap-2.5`; badge `w-12 h-12` (`176 uPx`, `22px` `leaf`) | Badge `#E5F2DC` `2px #4A7C38`, title `#3B2A1E`, sub `#705A47` | Static card | `—` |
| `HelpAccordionStep[0..3]` | 4 independent expandable guide steps (`Scan`, `Explore & Zoom`, `Conditions & Snap`, `Compare & Quiz`) | `duo-card p-2.5`; step badge `w-6 h-6` (`88 uPx`, `13px` icon), `13px` chevron; inner `pl-8` (`118 uPx`) copy + `h-28` (`112px` → `412 uPx`) `16:9` placeholder (`gallery` `20px`) | Badge `#F3E2CE` `2px #8F4F20` `#683714`; Placeholder bg `#F3ECE2`, `2px dashed #B8A592`, icon `#8F4F20`, label `#3B2A1E`, caption `text-[11px]` `#9C8B7A` | `.ar-tap-press` header, chevron `0°↔180°`, `.ar-accordion-body` (`0.24s`) | Optional `accordionToggle` |

---

### View 15 — System States (`system`)
Sources: `renderArWorkspace` tracking lost (1881–1885), `renderSystemPopups` (2962–2996).

| Sub-State / Component | Role / Function & State Logic | Position & Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `TrackingLostReticleBanner` | Centered AR framing reticle + warning card when marker leaves camera frame (`bottom stack` dims `op 0.4`) | Centered in AR stage, `px-3 py-1.5 gap-1.5`, `warn` `14px` (`52 uPx`) | Bg `#FEF3D1`, ink `#9E6300`, `2px #E5A000`, `4px` lip | Reticle static; auto-dismisses on re-detection | `—` |
| `PermissionRequestModal` | Pre-OS camera access dialog (`Allow` / `Don't Allow`) | Scrim `inset-0 z-40 p-4`; `.duo-card p-4 space-y-3`; equal buttons `py-2` | Scrim `rgba(38,24,15,0.68)`, card `#B8A592` border, `Allow` `.duo-btn-primary`, `Don't Allow` `.duo-btn-secondary` | `.modal-scrim-in` (`0.18s`) + `.modal-pop-in` (`0.20s`) | Optional `modalOpen` |
| `PermissionDeniedModal` & `ARUnsupportedModal` | Blocking Settings guidance / ARCore unsupported alert (`I understand` → `appExited`) | Same centered modal card, full-width `w-full py-2` CTA | CTA `.duo-btn-danger` (`#C93B33` / `#A12A24`) | `.modal-scrim-in` + `.modal-pop-in` | `—` |
| `AppExitedScreen` | Fullscreen fallback after dismissing denied/unsupported blocking alert (`Reopen Preview`) | `inset-0 z-40 p-4 gap-3 text-center` | Full bg `#26180F` (`Dark Roast`), title `#FFFDF9`, body `#F3E2CE`, button `.duo-btn-primary` | Static full-screen view | `—` |

---

### View 16 — Global Modals (`confirm` & `celebration`)
Sources: `renderConfirmModal` (2998–3010), `renderCelebrationModal` (3012–3056).

| Modal / Component | Role / Function & State Logic | Position & Geometry (`CSS` / `1280w uPx` / `em`) | Style Tokens | Animation & Micro-Interaction | Sound Effect |
| --- | --- | --- | --- | --- | --- |
| `ConfirmDialog` | Two-action confirmation (single/multi Gallery delete, Reset Pillar/All, Exit Quiz) | Scrim `inset-0 z-50 p-4`; `.duo-card p-4 space-y-3`; `Cancel` + `Confirm` `flex-1 py-2` | Scrim `rgba(38,24,15,0.68)`, card `border #B8A592`, `Cancel` `.duo-btn-secondary`, `Confirm` `.duo-btn-danger` | `.modal-scrim-in` (`0.18s`) + `.modal-pop-in` (`0.20s`) | `toastShow` after confirm action |
| `CelebrationModalCard` | Milestone celebration (`5/5 Parts`, `6/6 Conditions`, `Quiz Mastery 100%`, or Progress preview) | Scrim `inset-0 z-50 p-4`; `.duo-card p-5 space-y-3 text-center` | Scrim `rgba(38,24,15,0.72)`, card `border #8F4F20` | `.modal-scrim-in` + `.cel-card-pop` (`0.46s` elastic) | **`playCelebrationFanfare()`** (`celebrationFanfare`) on entry |
| `CelebrationFxStage` | 8-ray rotating sunburst + shockwave ring + 10 vector confetti chips + gold medallion + 2 sparkles | `w-24 h-24` (`354×354 uPx`) stage; medallion `w-16 h-16` (`236×236 uPx`), `trophy` `30px` (`110 uPx`); sparkles `14px`/`12px` | Rays `#FFE082`/`#F3E2CE`; Ring `3px #F2B705`; Medallion `#FEF3D1`, `3px #E5A000`, `5px #B87B00` lip, `#B87B00` trophy; Confetti `#F2B705`, `#4A7C38`, `#8F4F20`, `#B8531E`, `#2B7A9E`, `#D99B66` | `.cel-rays-spin` (`14s`), `.cel-ring-burst` (`0.72s`), 10× `.cel-confetti` (`0.95s`), `.cel-badge-pop` (`0.56s`), 2× `.cel-sparkle-twinkle` (`1.6s`) | Synced to `celebrationFanfare` |
| `CelebrationCopyAndCta` | Milestone title, description, and `"Awesome!"` dismiss CTA | Title/subtitle block + `w-full py-2` CTA | Title `text-base duo-display #8F4F20`, sub `#705A47`, CTA `.duo-btn-primary` | Title `.cel-text-in` `@0.24s`; CTA `.cel-text-in` `@0.38s` | Optional `buttonPress` |

---

## Section 3 — Audio, Copy Keys & Animation Cross-Verification

### 3.1 Master Audio Cue & `UISoundCatalog` Cross-Verification Ledger

Verified verbatim against `plant_growth_design_system_preview.html` (lines `1077–1394`) and `UI_ANIMATIONS.md`. Notice the procedural `cameraSnap` specification here captures the exact 4-layer Web Audio synthesis (superseding the earlier B5→E6 approximation).

| `UISoundCatalog` Slot ID | Preview JS Function & Lines | Exact Procedural Synthesis Spec (`44.1 kHz` Fallback) | Custom `AudioClip` Override Rule (`Play*`) |
| --- | --- | --- | --- |
| `cameraSnap` | `playCameraSnapSound` (`1334–1394`) | **4-layer DSLR mechanical shutter:** (1) `45ms` exponential white-noise burst (`exp(-i/(len*0.28))`), bandpass `2200 Hz` (`Q=1.4`), `peak 0.24`, decay `42ms` @ `0.00s`; (2) `45ms` noise burst, bandpass `3200 Hz` (`Q=1.4`), `peak 0.18`, decay `42ms` @ `+0.055s`; (3) `sine` body thump `180 → 70 Hz` (`0.03s`, `peak 0.15`, decay `32ms`) @ `0.00s`; (4) `triangle` confirmation ping `880 Hz` A5 (`peak 0.07`, decay `55ms`) @ `+0.060s` | Play `soundCatalog.cameraSnap.customClip` if `useCustomAudioOverrides && customClip != null` (with `volumeScale` & `pitchScale`), else PCM clip |
| `quizCorrect` | `playQuizFeedbackSound(true)` (`1260–1296`) | 3-note ascending `triangle` triad (`peak 0.16`): `523.25 Hz` C5 (`0.00s`, `0.14s`), `659.25 Hz` E5 (`0.07s`, `0.14s`), `783.99 Hz` G5 (`0.14s`, `0.22s`), `10ms` linear attack, exponential decay | Play `soundCatalog.quizCorrect.customClip` if assigned, else PCM clip |
| `quizIncorrect` | `playQuizFeedbackSound(false)` (`1260–1296`) | 2-note descending `triangle` boop (`peak 0.15`): `311.13 Hz` Eb4 (`0.00s`, `0.16s`), `233.08 Hz` Bb3 (`0.11s`, `0.16s`), `10ms` linear attack, exponential decay | Play `soundCatalog.quizIncorrect.customClip` if assigned, else PCM clip |
| `quizStarEarned1`..`3` | `playQuizStarSequence` (`1143–1199`) | Scheduled at `[0.12s, 0.38s, 0.64s]`: `triangle` fundamental `[523.25, 659.25, 783.99 Hz]` (`dur 0.26 / 0.26 / 0.36s`, `peak 0.17`) + `sine` octave shimmer `[1046.50, 1318.50, 1567.98 Hz]` @ `+0.015s` (`dur 0.22s`, `peak 0.065`) | Play per-star `quizStarEarned1`/`2`/`3.customClip` if assigned, else PCM clip |
| `quizStarEmpty` | `playQuizStarSequence` (`1183–1194`) | Muted `sine` `220 Hz` (`dur 0.07s`, `peak 0.05`) at star index `>= earnedStars` (`0.12 / 0.38 / 0.64s`) | Play `quizStarEmpty.customClip` if assigned, else PCM clip |
| `scoreTick` | `playScoreTickBlip(t, false)` (`1077–1141`) | Starts `@1.16s`, `580ms` cubic ease-out `1 - (1 - t)^3`; `triangle` rising pitch `680 + t * 360 Hz` (`dur 0.028s`, `peak 0.06`), throttled `>= 48ms` on integer value changes | Play `scoreTick.customClip` if assigned, else PCM clip |
| `scoreLanding` | `playScoreTickBlip(1, true)` (`1088–1136`) | Final chime `triangle` `1174.66 Hz` D6 (`dur 0.075s`, `peak 0.08`) at score tick end (`~1.74s`) | Play `scoreLanding.customClip` if assigned, else PCM clip |
| `outOfLives` | `playQuizOutOfLivesSound` (`1220–1249`) | 3 descending `triangle` notes (`peak 0.12`): `392.00 Hz` G4 (`0.12s`, `0.22s`), `329.63 Hz` E4 (`0.36s`, `0.22s`), `261.63 Hz` C4 (`0.60s`, `0.32s`) | Play `outOfLives.customClip` if assigned, else PCM clip |
| `celebrationFanfare` | `playCelebrationFanfare` (`1298–1332`) | 7-note chordal fanfare: C5 (`0.00s`, `0.14s`, `0.15` tri), E5 (`0.08s`, `0.14s`, `0.15` tri), G5 (`0.16s`, `0.16s`, `0.15` tri), G4 (`0.25s`, `0.46s`, `0.09` tri), C6 (`0.25s`, `0.50s`, `0.16` tri), E6 (`0.25s`, `0.48s`, `0.08` sine), G6 (`0.32s`, `0.44s`, `0.07` sine) | Play `celebrationFanfare.customClip` if assigned, else PCM clip |
| `buttonPress`, `modalOpen`, `accordionToggle`, `toastShow` | _Optional polish hooks_ | Silent (`null` procedural fallback) unless custom `.wav`/`.ogg`/`.mp3` clips are dropped into `PlantGrowthUISounds.asset` | Play only if `useCustomAudioOverrides && slot.customClip != null` |

---

### 3.2 `PlantUIText.json` & `UITextCatalog` Copy Parity Matrix

Verified against [PlantUIText.json](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Resources/PlantUIText.json) (`lines 1–249`) and all toast / dialog / celebration strings in `plant_growth_design_system_preview.html`:

| JSON Section (`PlantUIText.json`) | Key Coverage Verified | Preview Source Parity | Reconciliation Action (Phase 6) |
| --- | --- | --- | --- |
| `tabs` | `arLab`, `quiz`, `progress` | 100% verbatim match (`"AR Lab"`, `"Quiz"`, `"Progress"`) | None |
| `scan` | `detecting`, `idlePrompt`, `markerDetected`, `markerLost`, `trackingLostBanner` | 100% verbatim match | None |
| `arHud` | `dayLabel`, `daySummaryFormat`, `dayStageFormat`, `saveReadyPrefix`/`Suffix`, `partsTitleFormat`, `undiscoveredPart`, tooltips | 100% verbatim match | None |
| `stages` & `parts` | All 5 stages (lit/dark) + 5 plant parts + `"Radicle"` early name | Matches stage & part descriptions cleanly | None |
| `conditions` | `modalTitle`, `waterPrefix`, `lightPrefix`, `cancel`, `done`, levels | **Minor delta:** Preview `2084` says `"Changing resets timeline to Day 0."`; `2091` says `"None"` for `NoWater` | Align `resetNotice` & `"None"` display if desired |
| `gallery` | `title`, `deleteTitle`, `edit`, `cancel`, `all`, `none`, `deleteCountFormat`, `empty*`, `progressHintFormat`, health labels | 100% verbatim match | None |
| `comparison` | `title`, `metricsTitle`, metrics + units, `takeawayTitle`, `hide`, `tapToReveal` | **Minor delta:** Preview `2442` formats full combo condition labels inside `{1}` / `{3}`, not stage names | Pass Water+Light label in `ComparisonScreenView` |
| `quiz` | All 29 keys across Confirm, Review, Playing, Feedback Drawer, Exit Confirm, Out of Lives, Summary | 100% verbatim match (no `pts`, `-1 [heart]`) | None |
| `progress` & `help` | Progress hero/pillars/resets + Help title, Marker card, `placeholderCaption`, 4 steps | 100% verbatim match | None |
| `system` & `dialogs` | Permissions, Denied, Unsupported, Delete single/multi, Reset confirmations | **Intentional:** `appClosedBody` / `reopenBtn` keep production phrasing (`"Reopen"`) over preview simulator (`"Reopen Preview"`) | Keep production copy |
| `toasts` (15) & `celebrations` (4) | All 15 toasts (`3197–3779`) & 4 celebrations (`1213, 1487, 3452, 3554`) | 100% verbatim match | None |

---

### 3.3 Animation, One-Shot Guard & Timer Cancellation Cross-Verification

Verified against [UI_ANIMATIONS.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_ANIMATIONS.md) (`lines 1–110`) and preview JS choreography:

- **Keyframe Completeness:** All **41 `@keyframes`** (Section 1.5) + global `:active` press / `.ar-accordion-body` transitions account for every motion described in `UI_ANIMATIONS.md` Sections 1–7 (`0` omitted curves).
- **16 One-Shot Animation Guards (prevent re-triggering on slider drag / in-place updates):**
  - `modalAnim`: `confirm`, `celebration`, `system`, `cond`, `parts`, `zoom`, `pin` (diffed against `prevOpenModals`).
  - View transitions/FX: `animateRestartSpin`, `animateCollectionBadgePop`, `animateCollectionIntro`, `animateCompareIntro`, `animateProgressTrophy`.
  - Quiz choreography: `quizAnimateIntro`, `quizAnimateQuestion`, `quizAnimateFeedback`, `quizAnimateSummary`, `quizAnimateOutOfLives`.
- **5 Active Timer / Loop Cancellation Hooks (must cancel cleanly on tab switch, back nav, retry, or reset):**
  - `clearQuizCelebrationTimer` (prevents delayed `2350ms` celebration firing after leaving Summary)
  - `clearQuizScoreTick` (cancels `1160ms` delay + `580ms` count-up `rAF` & audio blips)
  - `clearSnapAnim` (cancels flash + `500ms` fly-in + badge/bump timers if screen leaves Active AR)
  - `tabCrossfadeTimer` (`300ms` outgoing ghost cleanup)
  - `stopPlaybackLoop` (cancels playback `rAF` / timeline coroutine cleanly without blocking `Play/Pause`)
- **Unity Parity Fixes Logged for Phase 6 Refinement Pass:**
  1. Update `QuizScreenView` delayed mastery celebration wait from `2.25s` → **`2.35s`** (`line 1216`).
  2. Update `UIAudioPlayer.BuildCameraSnapClip()` to exact 4-layer DSLR shutter synthesis (`line 1334`).
  3. Hold Gallery count increment in `ActiveARHudView` until after the `500ms` snap fly-in completes, then play catch-bump (`0.34s`) + badge pop (`0.36s`).
  4. Use dual opposite-scrolling wave layers inside the Progress trophy mask (`2.6s` front / `3.8s` reverse back) + `0.72s` liquid rise (`68px → fillY`).

---

## Section 4 — Unity Handoff & Approval Checklist

### 4.1 Proportional & Config Baseline
- **Reference Canvas:** `CanvasScaler` set to `Scale With Screen Size`, **`1280 × 2772 uPx`**, `Screen Match Mode = Match Width Or Height`, `Match = 0.0` (width-locked).
- **Exact Scale Factor:** HTML inner frame (`348 × 753.7 px`) maps to `1280 × 2772 uPx` at **`k = 3.67816×`**.
- **Relative Typography & Sizing (`UIScaleConfig` / `PlantUIScaleConfig.json`):** `1.00 em = baseFontSize = 44 uPx` (CSS `12px` body baseline); all font roles, card paddings, radii, `3–4dp` bottom lips (`11 uPx` / `15 uPx`), and icon sizes scale proportionally from `baseFontSize / 44f`, while all interactive controls enforce the hard **`>= 96 uPx`** touch-target floor.
- **Editable Asset Catalogs:**
  - Copy strings -> `UITextCatalog` / `Assets/Resources/PlantUIText.json`
  - Sound effects -> `UISoundCatalog` (procedural `AudioClip.Create` fallbacks + inspector `AudioClip` override slots)
  - Proportions & fonts -> `UIScaleConfig` / `PlantUIScaleConfig.json`

### 4.2 Consolidated 10-Item Unity Phase 6 Parity Checklist
| # | Parity Item | Target Component / Area | Verification Criterion |
| :---: | :--- | :--- | :--- |
| 1 | **Custom `256×256` SVG-Exported Sprites** | `Assets/UI/Sprites/` | Replace coarse procedural icons on Active AR HUD, Parts, Conditions, Gallery, Comparison, Quiz, and Progress with crisp pre-rendered PNG sprites matching `Plant_Growth_AR` preview vectors (`~15–20` SVG sprites). |
| 2 | **Rounded `SaveShutterButton` & Complete Badges** | `ActiveARHudView` | `SaveShutterButton` uses `12px` (`44 uPx`) rounded corners (matching `btn-save-snap`) rather than a pure circle, and renders `✓` badges for already-captured/completed milestones. |
| 3 | **Stationary-Thumb `Zoom` Track Offset** | `ZoomControlOverlay` | Expanding `Zoom` shifts track Y dynamically so the active zoom thumb lands **centered over the Zoom FAB**, keeping the thumb stationary across open/close without moving the FAB. |
| 4 | **`2.35s` Quiz Mastery Celebration Delay** | `QuizScreenView` | Delayed mastery unlocked modal fires at **`2.35s`** (`2350ms`), strictly after the `0–3` star cascade (`0.50s` + `0.26s` steps), score roll (`0.42s + 0.56s`), and card slide (`1.38s`). |
| 5 | **Unified `"Mung Bean Quiz"` Top Header** | `QuizScreenView` (States `8–12`) | All 5 quiz states (`confirm`, `return`, `active`, `results`, `outOfLives`) share one persistent `"Mung Bean Quiz"` header (no `"Tap to select 1 answer"` subtitle in `active`, back button left, compact 3-heart pill right when `active`). |
| 6 | **4-Layer DSLR `cameraSnap` Audio Cue** | `UIAudioPlayer` | `BuildCameraSnapClip()` synthesizes dual `2200 Hz` (`0.00s`) + `3200 Hz` (`+0.055s`) `Q=1.4` bandpass noise bursts, `180→70 Hz` sine thump, and `880 Hz` A5 triangle ping (overridable via `UISoundCatalog`). |
| 7 | **Post-Fly Gallery Increment & Catch-Bump** | `ActiveARHudView` | Snapshot fly-in runs `500ms`; Gallery count increments only **after** flight lands, triggering target catch-bump (`0.34s`) and badge pop (`0.36s`). |
| 8 | **Dual Counter-Scrolling Trophy Waves** | `ProgressScreenView` | Trophy liquid fill uses dual overlapping wave layers scrolling in opposite directions (`2.6s` front, `3.8s` reverse back) clipped inside the trophy mask plus `0.72s` vertical fill ease (`68px → fillY`). |
| 9 | **Full Water + Light Label in Comparison Takeaway** | `CompareScreenView` / `PlantUIText.json` | Takeaway summary string interpolates full water and light condition names (e.g., `"Adequate Water + Adequate Light"`) alongside combo abbreviation on reveal. |
| 10 | **Dynamic Measured Accordion Heights** | `ActiveARHudView` & `PartsPopover` | Stage Narration card and Part Collection item descriptions measure actual preferred text height via `LayoutRebuilder` before tweening `preferredHeight`/`max-height`, eliminating clipped lines on long text or resized `baseFontSize`. |

### 4.3 Sign-Off
- **User Review Requested:** Confirm [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md) and the Phase 6 parity targets in [unity_ui_implementation_plan.md](file:///C:/Users/Nguy%E1%BB%85n%20H%E1%BB%93ng%20V%C3%A2n/.gemini/antigravity/brain/c40b037d-6401-4458-890e-9ba5de67c347/unity_ui_implementation_plan.md) before proceeding with Unity Phase 6 refinements.
