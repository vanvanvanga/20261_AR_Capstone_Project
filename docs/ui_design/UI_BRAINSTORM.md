# UI Brainstorm

## 1. User research

**Target User Group:** Teenagers (ages 13–18, middle & high school students) using mobile AR for interactive biology learning.

### User Needs & Requirements

- **Hands-on, visual learning:** Prefer interactive 3D manipulation and visual cause-and-effect over passive textbook reading.
- **Fast time-to-value:** Expect immediate engagement on launch with zero sign-up friction or lengthy tutorials.
- **Respect & autonomy:** Want to feel treated like young adults—given control to test variables, scrub timelines, and explore at their own pace.
- **Skimmable, trustworthy content:** Need bite-sized explanations with clear headings and credible scientific cues (e.g., real anatomy terms and transparent simulation disclaimers).
- **Immediate feedback & progress cues:** Motivated by instant confirmation (visual growth changes, exploration counters `X/5`, quiz explanations, side-by-side results).
- **Effortless mobile ergonomics:** Expect one-handed thumb access and familiar touch gestures (tap, drag, pinch-to-zoom) suitable for short 3–5 minute classroom or desk sessions.

### Pain Points

- **Low patience & skipped onboarding:** High tech confidence leads teens to dismiss help overlays and abandon flows that feel slow or complicated.
- **Childish or patronizing tone ("cringe" factor):** Cartoonish graphics, infantilizing language ("kids"), or forced slang immediately hurts credibility.
- **Cognitive overload & walls of text:** Dense paragraphs, academic jargon, or cluttered HUD overlays obscuring the AR camera view cause quick disengagement.
- **AR tracking frustration:** Marker loss, drifting models, or unclear scanning feedback without clear recovery prompts lead teens to blame the app and quit.
- **Physical fatigue ("gorilla arm"):** Holding a phone up for long periods causes arm strain if sessions aren't compact or pausable.
- **Hidden navigation & vague labels:** Abstract icons without labels or deeply nested menus cause navigation errors despite digital-native confidence.

### Commonly Advised Design Guidelines

- **Adopt a clean, mature aesthetic:** Use modern, high-contrast UI (dark frosted HUD over camera, clean daylight reading sheets) rather than childish themes or gimmicky animations.
- **Keep copy concise & scannable:** Use plain, respectful language, short 1–2 sentence descriptions, clear hierarchy, and literal button labels.
- **Use progressive disclosure & diegetic cues:** Keep the AR viewport uncluttered (≥ 65% clear view); reveal deeper anatomy details on demand via anchored hotspot pins and expandable sheets.
- **Design for thumb reach & familiar gestures:** Place primary playback/action controls in the bottom dock with generous touch targets, relying on standard tap, 1-finger drag, and 2-finger pinch.
- **Optimize for short micro-sessions:** Structure experiments and quizzes into quick, self-contained 3–5 minute loops with pause/reset support to reduce physical strain.
- **Guide scanning & recover gracefully:** Provide a clear scan reticle + marker preview upfront and non-condescending, actionable tracking-lost banners that preserve experiment state.
- **Deliver instant, meaningful feedback:** Pair every action (condition change, save, quiz answer) with immediate visual or simulation feedback explaining _why_ an outcome happened.

## 2. Objectives

### Onboarding & AR First-Run

- **Time to First Spawn:** `≥ 85%` of teens lock onto the mung bean marker and spawn the 3D seedling within `≤ 15 seconds` without opening Help (measured via session telemetry / usability timing).
- **First-Session Scan Success:** `≥ 90%` achieve a stable marker lock on their first attempt in normal classroom or desk lighting.

### Experiment Engagement & Discovery

- **Observation Completion Rate:** `≥ 80%` of users complete at least one full 30-second (`Day 0–5`) growth run via Play or timeline scrubbing.
- **Condition Testing & Comparison:** `≥ 70%` test at least two Water/Light conditions, and `≥ 60%` save two runs and open **Compare Results**.
- **Anatomy Hotspot Exploration:** Users explore an average of `≥ 4 / 5` plant anatomy pins per session (`≥ 75%` discover pins without verbal prompting).

### Learning Effectiveness

- **Quiz Completion & Score:** `≥ 75%` of users who launch the 10-question germination quiz complete it, scoring an average of `≥ 75%` (`≥ 7.5 / 10`)—or demonstrating a `≥ +20%` pre-to-post knowledge gain in classroom trials.

### Usability, Ergonomics & Teen Sentiment

- **System Usability Scale (SUS):** Achieve a post-session SUS score of `≥ 75 / 100`.
- **Touch Ergonomics & Fatigue:** Maintain a `≤ 5%` mis-tap rate on bottom-dock controls and hotspot pins (`96×96px` hit targets), with `≥ 80%` reporting comfortable arm posture during 3–5 minute sessions.
- **Visual Appeal & Tone:** Average `≥ 4.0 / 5.0` teen survey rating on modern visual polish ("respectful and engaging, not childish") and explanation clarity.

### AR Reliability & Visual Performance

- **Tracking-Loss Recovery:** `≥ 90%` of tracking-loss events resume within `≤ 5 seconds` of showing the warning banner, with `0` unintended resets of experiment progress or saved results.
- **Readability & Viewport Budget:** `100%` WCAG 2.1 AA legibility across bright and dim camera feeds, while keeping `≥ 65%` of the viewport unobstructed across portrait Android aspect ratios (`16:9`–`20:9`).

## 3. User journey

### Screen Map

- **Core AR Views:** `Scan`, `Active AR (HUD)`
- **Expandable FAB Modals / Controls:** `Environment Conditions`, `Parts (Part Collection)`, `Zoom`
- **Full-Screen Flows:** `Conditions Collection`, `Comparison`, `Quiz`, `Overall Progress`, `Help`
- **System & Feedback States:** `Camera Permission / Unsupported Device`, `Tracking Lost`, `Inline Hotspot Callout`, `Badge Celebration`, `Confirmation Dialogs & Toasts`

### Core Journey Flow

1. **First-Run Permission Check:** App requests camera permission on first launch (with exit pop-up on denial or unsupported hardware).
2. **Launch & Scan:** Opens on `Scan` to frame and detect the mung bean marker; top-right `Help` opens the guide anytime.
3. **Enter Active AR:** Marker detection overlays `Active AR (HUD)` on the live camera feed with the 3D seedling.
4. **Experiment Loop:** User manipulates the 3D bean (rotate, pan, zoom), plays/scrubs growth, taps hotspots to collect parts, and adjusts Water/Light in `Environment Conditions`.
5. **First Snap (Unlock Gate):** Finishing a growth run and tapping **Save (Snap)** stores the condition snapshot and unlocks `Conditions Collection` and `Quiz`.
6. **Collect, Compare & Master:** User snaps Water × Light runs (`6/6`), compares any 2 in `Comparison`, discovers all `5/5` parts, completes Duolingo-style `Quiz` sessions for stars/badges, and manages milestones in `Overall Progress`.

## 4. Screen description

### 1. Scan

- **UI Elements:** Full-screen camera feed; 4-corner square framing guide with a low-opacity target marker preview inside; short prompt underneath that swaps to a detecting indicator while recognizing a marker; top-right `Help` button.
- **Transition:** Auto-transitions to `Active AR (HUD)` on marker detection.

### 2. Active AR (HUD)

- **AR Viewport:** 3D mung bean anchored to marker with rotate/pan/zoom gestures and stage-based hotspot pins (clickable regardless of discovered state).
- **Top Chrome:** Top-right `Help` button (same position as `Scan`).
- **Collapsible Status Strip (above Playback Bar):** Displays current `Stage`, `Day`, and `Condition`; collapsible.
- **Playback Bar (above Save Bar):** Seekable growth timeline, `Play/Pause` (Autoplay), `Restart`, and `Playback Speed` toggle; directly drives the 3D growth state.
- **Camera-Style Save Bar (bottom, 3 controls):**
  - **Center — `Save` (Snap):** Camera-shutter-style button enabled only when the current condition has finished growing and has not yet been saved; greyed out when disabled; pulses with a short prompt when a new savable condition is discovered; confirms saves with a toast.
  - **Side 1 — `Conditions Collection`:** Gallery-style button showing a thumbnail of the latest snapped state (or fallback icon); unlocked after the first save.
  - **Side 2 — `View/Hide Hotspots`:** Toggles hotspot pin visibility on the 3D model.
- **Bottom Tab Bar:** Switches between top-level app screens, hosting `Quiz` (unlocked after first save) and `Overall Progress`.
- **Floating Action Buttons (FABs):**
  - **`Parts`:** Shows an icon notification badge with explored count (e.g., `2/5`) and completion indicator; opens `Parts (Part Collection)` modal.
  - **`Zoom`:** Expands into a vertical `1.0×–3.0×` zoom slider.
  - **`Environment Conditions`:** Expands into the `Environment Conditions` modal.
- **Onboarding Attention Cues:** Subtle pulsing animations on buttons draw initial attention without a blocking tutorial.

### 3. Environment Conditions (Modal)

- **Behavior & Styling:** Expands from the `Environment Conditions` FAB sharing its background color (or a lighter shade) and closes when tapping the FAB again.
- **Controls:** Discrete snapping sliders for **Water** (`No Water`, `Adequate`, `Excessive`) and **Light** (`No Light`, `Adequate`), each with a sliding thumb icon showing the active parameter.
- **Feedback:** Displays a short biological effect per level and a reset-to-Day-0 notice when changing conditions; does not mark already-snapped combinations.

### 4. Parts (Part Collection Modal) & Inline Hotspot Callout

- **Inline Hotspot Callout:** All hotspots remain clickable regardless of discovery state; tapping a pin opens a pop-up next to the hotspot showing the part description inside a fixed-width scrollable container (or a short summary if the description is long).
- **`Parts` Modal:** Lists all 5 parts (`Seed coat`, `Radicle / Primary root`, `Lateral roots`, `Hypocotyl`, `Cotyledons`) using empty slots for undiscovered parts and filled slots with descriptions for discovered parts; toggles closed via the `Parts` FAB.

### 5. Zoom (Expandable FAB Slider)

- **Controls & Behavior:** Pressing the `Zoom` FAB once transforms it into the draggable thumb on a vertical `1.0×–3.0×` slider; pressing the FAB again collapses it back to a button.

### 6. Conditions Collection

- **UI Elements:** `X/6` collection progress with locked/empty slots; saved snapshot cards displaying condition tags and a plant icon shaded by plant health color; empty collection prompts the user to collect a new condition (no "empty plant" card state).
- **Actions:** Top-right `Compare` button (enabled when 2 items are selected); delete/clear saved items with confirmation; `Back` returns to `Active AR (HUD)`.

### 7. Comparison

- **UI Elements:** Side-by-side comparison of 2 selected conditions using paired metric bars (`Growth Progress`, `Primary Root Length`, `Hypocotyl Length`, `Cotyledon Opening`), cotyledon leaf color swatches, and a takeaway conclusion (omits separate summary cards and simulation disclaimer).
- **Navigation:** `Back` returns to `Conditions Collection`.

### 8. Quiz

- **Flow:** Opened from the `Quiz` button on the bottom tab bar; follows a Duolingo-style session structure with progress bar, 4-option questions, instant answer explanations, and mid-quiz exit confirmation.
- **Summary View:** Displays a top badge/star rating based on accuracy and completion time, alongside last-attempt metrics (time, correct count, composite score) and best score.

### 9. Overall Progress & Badge Celebration

- **Celebration Dialog:** Triggers when earning the `Quiz` badge or reaching `5/5` parts or `6/6` conditions.
- **Unified Progress Screen:** Tracks all three progression pillars (`Quiz`, `Parts`, `Conditions`) and allows resetting one or all three milestones (with confirmation).

### 10. Help

- **UI Elements:** Top-left `Close / Back` button; reference preview of the mung bean marker card; step-by-step instructions pairing an illustrative figure with a collapsible accordion (`<details>`) per step.

### 11. System States, Dialogs & Feedback

- **Camera Permission & AR Compatibility:** Requests camera permission via pop-up on first launch; denied permission displays a pop-up with detailed Settings navigation steps and quits when dismissed (`"I understand"`); unsupported devices display an incompatibility pop-up that quits on `"I understand"`.
- **Tracking Lost:** Shows a warning prompt/toast centered inside the framing guide and locks interactive controls while preserving experiment progress until tracking resumes.
- **Confirmation Dialogs:** Required for destructive or progress-losing actions (deleting/clearing saved snapshots, resetting achievements, exiting mid-quiz).
- **Status Toasts:** Shown for all meaningful user-triggered actions (e.g., `"Condition Saved"`, `"Already Collected"`), excluding routine navigation or dismissals (`Back`, `Close`, `"I understand"`).
