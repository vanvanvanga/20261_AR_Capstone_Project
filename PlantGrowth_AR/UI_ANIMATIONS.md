# PlantGrowth AR — UI Motion, Micro-Interactions & Audio Specification

Complete inventory of animations, transitions, physics curves, one-shot guards, and Web Audio feedback cues implemented in the interactive design system preview (`plant_growth_design_system_preview.html`).

---

## 1. Motion Principles & Global Transitions
- **Flat-Sticker Physicality:** Matches the Duolingo flat-sticker system (`12px` corners, `2px` border + `4px` bottom lip, zero blur/gradients/drop shadows). Buttons compress downward on press (`translateY`) instead of glowing or blurring.
- **One-Shot Animation Gating:** Modal pop-ins, tab crossfades, trophy liquid rise, score ticks, and quiz result choreography run only on state entry (never replayed on slider drags or in-place DOM updates).
- **Clean Timer & rAF Cancellation:** Delayed timers (`quizCelebrationTimer`, `quizScoreTickTimer`, `tabCrossfadeTimer`) and animation loops (`quizScoreTickRaf`, `playRaf`) cancel cleanly on screen switches, quiz retries, and demo resets.
- **Global Control Transition:** `.ar-phone button, .ar-phone summary` share `transition: transform 120ms ease, background-color 150ms ease, border-color 150ms ease, color 150ms ease, opacity 150ms ease`.

---

## 2. Tab & Navigation Transitions

| Name / Class | Trigger | Keyframes / Effect | Duration & Easing | Implementation Notes |
| --- | --- | --- | --- | --- |
| `.tab-crossfade-in` (`@keyframes tabCrossfadeIn`) | Switching between top-level tabs (`AR Lab` ↔ `Quiz` ↔ `Progress`) via bottom tab bar or screen switcher | Incoming `#phone-screen-stage` wrapper fades `opacity: 0 → 1` | `0.24s ease-out both` | Persistent `renderBottomTabBar` stays anchored below `#phone-screen-stage` |
| `.tab-crossfade-out` (`@keyframes tabCrossfadeOut`) | Simultaneous outgoing snapshot during tab switch | Ghost snapshot (`#tab-crossfade-ghost`) fades `opacity: 1 → 0` underneath incoming tab | `0.24s ease-out forwards` | Strips `id="..."` attributes from ghost markup; auto-removes after `260ms` via `tabCrossfadeTimer` |

---

## 3. Button Press & Interactive Micro-Interactions

| Name / Class | Scope | Visual Effect | Duration & Easing | Implementation Notes |
| --- | --- | --- | --- | --- |
| `.duo-btn-primary:active`, `.duo-btn-secondary:active`, `.duo-btn-danger:active` | Modal, Quiz CTA, Reset All, Empty Collection buttons | Compresses sticker lip downward: `transform: translateY(2px); border-bottom-width: 2px;` | `120ms ease` | Tactile mechanical key press feel |
| `.ar-btn-press:active` | `24` chunky bordered buttons & sticker cards across AR Lab, Collection (`[data-toggle-card]`, header actions, Compare), Comparison (Back, spoiler Takeaway card), Quiz (Back, 2×2 answer tiles), Progress (Celebrate), Help (Back) | `transform: translateY(2px); border-bottom-width: 2px !important;` | `120ms ease` | Replay button separates outer `absolute` centering wrapper from inner `.ar-btn-press` button |
| `.ar-tap-press:active` | Lighter borderless controls: Bottom Tab Bar (`[data-nav]`), pin callout close, Reset pillar links, Parts/Help accordion headers, System Nav (`◁ ○ □` uses `active:scale-90`) | `transform: translateY(1.5px) scale(0.98)` | `120ms ease` | Subtle tactile feedback without border lip shifts |
| `.ar-restart-spin` (`@keyframes arRestartSpinCCW`) | Tapping Replay (`data-action="restart-exp"`) | Arrow icon rotates `0° → -376° → -360°` (counter-clockwise with slight overshoot settle) | `0.48s cubic-bezier(0.22, 1.15, 0.36, 1) both` | Gated by one-shot `state.animateRestartSpin` |
| `.ar-pulse` (`@keyframes arPulse`) | Scan screen marker lock state (`state.scanDetecting`) | Dot pulses `scale(1) opacity(0.82) ↔ scale(1.18) opacity(0.35)` | `1.8s ease-in-out infinite` | Indicates live ARCore marker detection |
| `.ar-fab-pulse` (`@keyframes fabGlow`) | Idle Parts FAB (`0/5` explored) & Snap Save shutter when `canSaveCurrent()` | Chestnut ring ripple `0 0 0 0 rgba(143,79,32,0.48) → 0 0 0 7px rgba(143,79,32,0)` | `2.0s ease-in-out infinite` | High-Fi mode only (disabled in Wireframe); Save shutter triggers `playCameraSnapSound()` and **Snap-to-Collection Fly-In** |
| **Snap Fly-In & Count Update** (`@keyframes snapFlashOut`, `snapFlyIntoCollection`, `arCatchBump`, `arBadgePop`) | Tapping Save (`act === 'snap-save'`) when `canSaveCurrent()` | Warm Ivory shutter flash (`0.16s`) + flying screen snapshot shrinks (`scale 1 → 0.08`) into `#ar-collection-btn` (`0.5s cubic-bezier(0.32, 0, 0.2, 1)`), followed by button catch-bump (`0.34s`) & count badge pop (`0.36s`) | `0.5s` fly + `0.36s` badge pop | `state.savedIds` updates after the `500ms` fly finishes; guarded by `snapInFlight` + `clearSnapAnim()` |

---

## 4. Modals, Drawers, Popovers & Zoom Slider

| Name / Class | Target Surfaces | Animation & Anchor | Duration & Easing | Implementation Notes |
| --- | --- | --- | --- | --- |
| `.modal-scrim-in` (`@keyframes modalScrimFade`) | System Permission, Confirm Dialog, Celebration Badge overlays | `opacity: 0 → 1` | `0.18s ease-out both` | Diffed via `prevOpenModals` so sliders/buttons inside don't re-fade |
| `.modal-pop-in` (`@keyframes modalPopIn`) | Confirm & System modals; Conditions FAB panel (`right bottom`); Parts FAB panel (`right top`); Pin Callout (`left center`); Zoom Slider (`center ${aboveOffset + 20}px`) | `opacity: 0, scale(0.92) → opacity: 1, scale(1)` | `0.20s cubic-bezier(0.22, 1.15, 0.36, 1) both` | Track remains rock-solid while dragging Zoom or sliders; Parts & Conditions modals commit/dismiss on any outside touch (`#phone-root`) while allowing outside buttons (Hotspots, Play, Save, etc.) to execute immediately in one tap (`commitAndCloseFabModals()`) |
| `.modal-pop-out` (`@keyframes modalPopOut`) | Closing Zoom Slider by tapping anchored `[ 🔍 ]` thumb | `opacity: 1, scale(1) → opacity: 0, scale(0.92)` anchored at `center ${aboveOffset + 20}px` | `0.17s ease-in forwards` | Uses `dataset.closing` guard + `170ms` unmount timeout in `finishZoom` |

### 4.1 Milestone / Badge Unlocked Celebration Choreography (`renderCelebrationModal`, `playCelebrationFanfare`)
Triggers once on `modalAnim.celebration` (Quiz Mastery Badge `4/4`, All 5 Parts Explored, Collection Complete `6/6`, or Progress Celebrate preview):
- **Elastic Sticker Card (`.cel-card-pop` / `@keyframes celCardPop`):** Pops in from `scale(0.72) translateY(22px)` → `scale(1.05) translateY(-4px)` → `scale(0.98)` → `scale(1)` (`0.46s cubic-bezier(0.22, 1.35, 0.36, 1)`).
- **Sunburst Halo & Shockwave (`.cel-rays-spin`, `.cel-ring-burst`):** 8-ray flat SVG sunburst rotates continuously (`14s linear infinite`) while a circular ring bursts outward (`scale(0.45 → 1.55)`, `opacity: 0.9 → 0`, `0.72s` at `0.14s` delay).
- **Flat-Vector Confetti Burst (`.cel-confetti` / `@keyframes celConfettiBurst`):** `10` Earth/Botanical chips radiate outward along per-particle `--cx`, `--cy`, `--cr`, `--cd` vectors and settle slightly downward (`0.95s` staggered `0.15s–0.25s`).
- **Twisting Golden Medallion & Twinkles (`.cel-badge-pop`, `.cel-sparkle-twinkle`):** Chunky gold trophy medallion (`#FEF3D1`, `3px` `#E5A000`, `5px` `#B87B00` lip) pops and twists (`scale(0.2) rotate(-24deg) → scale(1.18) rotate(8deg) → scale(1)`, `0.56s` at `0.12s` delay), flanked by two twinkling corner sparkles (`1.6s ease-in-out infinite`).
- **Staggered Copy & CTA (`.cel-text-in`):** Title/subtitle reveal at `0.24s`; **Awesome!** button reveals at `0.38s`.
- **Fanfare Audio (`playCelebrationFanfare`):** Ascending `triangle` fanfare (`523.25 Hz` C5 → `659.25 Hz` E5 → `783.99 Hz` G5 at `0.00s`, `0.08s`, `0.16s`) resolving into a warm major chord (`392.00 Hz` G4 + `1046.50 Hz` C6 + `1318.51 Hz` E6 at `0.25s`) topped with a `1567.98 Hz` G6 shimmer at `0.32s`.

---

## 5. Collapsibles & Accordions

- **Shared Smooth CSS Grid Accordion (`.ar-accordion-body` / `.ar-accordion-body.is-open` / `.ar-accordion-inner`):**
  - Animates `grid-template-rows: 0fr ↔ 1fr` and `opacity: 0 ↔ 1` over `0.24s cubic-bezier(0.22, 1, 0.36, 1)` (`opacity 0.2s ease`), paired with rotating chevrons (`transition-transform duration-200`, `0deg ↔ 180deg`).
  - All toggles update DOM classes in-place inside `bindPhoneEvents()` without tearing down `#phone-frame`, preserving smooth collapse transitions:
    1. **AR Lab Stage Details / Narration (`#ar-status-body`, `data-action="toggle-status-strip"`):** Updates `#ar-status-title` (`Day X` ↔ `Day X · Stage Title`) and toggles `.is-open`.
    2. **Parts Collection Modal (`[data-part-acc]`, `state.openPartIds`):** Independently expands/collapses each discovered plant part's anatomical description.
    3. **Help Guide (`[data-help-acc]`, `state.openHelpSteps`):** Independently expands/collapses steps 1–4.

---

## 6. Quiz Choreography & Web Audio Cues

### 6.1 Active Question Feedback (`stage === 'playing'`)
- **Bottom Feedback Pop-Up (`.quiz-feedback-pop` / `@keyframes quizFeedbackPopUp`):** Drawer slides upward from `translateY(100%)` to `-4px` overshoot and settles at `0` (`0.32s cubic-bezier(0.22, 1.18, 0.36, 1)`), gated by `state.quizAnimateFeedback`.
- **Incorrect Tile Error Shake (`.quiz-error-shake` / `@keyframes quizErrorShake`):** Horizontal shake (`0 → -6px → +6px → -4px → +4px → -2px → 0`, `0.38s ease-in-out`) on the wrong selected option tile.
- **Feedback Audio (`playQuizFeedbackSound` via `AudioContext` `triangle` waves):**
  - **Correct:** 3-note ascending major triad (`523.25 Hz` C5 → `659.25 Hz` E5 → `783.99 Hz` G5 at `0s`, `0.07s`, `0.14s`).
  - **Incorrect:** 2-note descending soft boop (`311.13 Hz` Eb4 → `233.08 Hz` Bb3 at `0s`, `0.11s`).

### 6.2 Results View Sequence (`stage === 'summary'`, `enterQuizSummary`)

| Offset | Element / Cue | Effect & Timing |
| --- | --- | --- |
| `0.12s`, `0.38s`, `0.64s` | **Stars 1–3 (`renderQuizResultStar`, `.quiz-star-pop`)** | Rounded `52px`/`62px`/`52px` gold sticker stars pop with rotation (`scale(0.25) rotate(-28deg) → scale(1.22) rotate(8deg) → scale(1) rotate(0deg)`, `0.48s`) |
| `0.12s`, `0.38s`, `0.64s` | **Per-Star Audio (`playQuizStarSequence`)** | Earned stars play ascending `triangle` chimes (`523.25`, `659.25`, `783.99 Hz`) + octave `sine` shimmer (`1046.5`, `1318.5`, `1567.98 Hz`); unearned slots play a muted `220 Hz` `sine` tap |
| `1.16s` | **Score Card Details (`.quiz-reveal`)** | Score, accuracy (`X/4`), time, and hearts left reveal (`translateY(8px) opacity 0 → 1`, `0.34s ease-out`) |
| `1.16s → 1.74s` | **Score Number Tick (`scheduleQuizScoreTick`, `playScoreTickBlip`)** | `#quiz-result-score` (`text-4xl`) ticks smoothly via `requestAnimationFrame` (`0 → score`, `580ms` cubic ease-out `1 - (1 - t)^3`) with throttled rising `triangle` ticks (`680–1040 Hz` every `≥48ms`) and a `1174.66 Hz` landing chime |
| `1.42s → 1.80s` | **Best Score Card (`.quiz-scale-in`)** | Full-width **Best Score** sticker card scales & fades in (`scale(0.84) translateY(8px) → scale(1.03) → scale(1)`, `0.38s`) |
| `1.82s → 2.16s` | **Action Buttons (`.quiz-actions-in`)** | **Try Again** & **Back to AR** buttons reveal (`0.34s ease-out`) |
| `2.35s` | **Quiz Mastery Badge! Modal (`quizCelebrationTimer`)** | On `4/4` score, triggers the celebration choreography (`cel-card-pop` + sunburst + confetti + `playCelebrationFanfare()`) after all results choreography completes |

### 6.3 Out of Lives Sequence (`stage === 'outOfLives'`, `enterQuizOutOfLives`)

| Offset | Element / Cue | Effect & Timing |
| --- | --- | --- |
| `0.12s`, `0.36s`, `0.60s` | **Empty Hearts 1–3 (`.quiz-heart-pop`) + Audio (`playQuizOutOfLivesSound`)** | `26px` empty hearts pop/wobble (`0.42s`) synced to descending `triangle` notes (`392.00 Hz → 329.63 Hz → 261.63 Hz`) |
| `1.06s → 1.44s` | **Out of Lives Message (`.quiz-scale-in`)** | Heading & question-progress text fade + scale in (`0.38s`) |
| `1.48s → 1.82s` | **Action Buttons (`.quiz-actions-in`)** | **Try Again** & **Back to AR** buttons reveal (`0.34s ease-out`) |

---

## 7. Progress & AR Simulation Motions
- **Overall Completion Liquid Trophy (`renderProgressTrophy`, `.trophy-liquid-rise`, `.trophy-wave-front`, `.trophy-wave-back`):**
  - On switching to Progress (`state.animateProgressTrophy`), clipped golden liquid rises smoothly (`0.72s cubic-bezier(0.22, 1, 0.36, 1)`) from `68px` to `--trophy-y` (`7px` at `100%`, `70px` at `0%`).
  - Two continuous horizontal wave layers (`trophyWaveDrift`, `2.6s` front / `3.8s reverse` back) create a subtle liquid surface motion inside the glass vessel.
- **Progress & Comparison Bars:** Progress pillar fills (`transition-all duration-300`), Quiz top progress bar (`transition-all duration-300`), and Comparison vertical bar heights (`transition-all`).
- **AR Timeline & Zoom (`startPlaybackLoop`, `renderSeedlingSvg`):** `requestAnimationFrame` growth interpolation across Days `0–4` (`0.5× / 1× / 2×` speed), plus `transition-transform duration-150` zoom scaling on `#ar-seedling-svg` synced with zoom-aware hotspot pin coordinates.
