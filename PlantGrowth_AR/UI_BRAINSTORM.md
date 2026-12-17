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

Screens: Scan, Active AR (HUD), Environment Conditions (modal), Parts (modal), Zoom (modal) Collection, Comparison, Quiz, Help

- On launch, the user is presented with the Scan screen, used to scan for the marker.
- The Help icon is placed on the top right of the Scan screen. Pressing it opens the Help screen.
- After marker is detected, the Active AR HUD appears on top of the scan screen.
- The user views the AR bean model on the scan screen, explore hotspots, play back the growth, and set environment conditions.
- After the first "save state" the user does, the Conditions Collection and Quiz buttons become available/enabled.
- On the Active AR HUD, the user explore parts and snaps different "Conditions" of the tree to fill the collection, as well as answer all quiz questions correctly to get a badge.

## 4. Screen description

- The Scan screen has:
  - A top right "Help" button, which opens the Help screen.
- The HUD has:
  - The AR bean model projected on top of the marker. User can rotate, pan, etc. the model. Hotspots appear as the model goes through stages of growth.
  - A 2-button bar ("Save bar") at the bottom, like that of a camera app. The "Save" button in the middle (like a camera "snap" button) saves the current conditions to the Conditions Collection screen, and becomes available if the bean in the current condition has finished growing and the current condition has not been explored before. Next to one side of the Save button is the Conditions Collection button, which has a thumbnail preview of the most recently snapped state (or an icon if that is not possible), like that of a camera app's button to open the photo gallery. Next to the other side is the View/Hide hotspots button.
  - Above the Save bar is the Playback bar. It has a seekable timeline of the plant's growth, Autoplay button, Restart button, Playback speed button. Interacting with this bar affects the AR bean model.
  - A "Parts" button, being a floating action button. Pressing this opens the "Part Collection" modal, which shows how many parts of the bean has been explored, their descriptions. The button icon has a small number which shows how many parts have been explored and whether all parts have been explored by a small number, like a typical app icon's notification indicator.
  - A "Zoom" button, also a floating action button. Pressing this opens the "Zoom" modal, which allows users to control the model zoom level more quickly.
  - An "Environment Conditions" buttons, also a floating action button. Pressing this opens the "Environment Conditions" modal, which allows the user to set the water and light condition.
- On the Environment Conditions modal: Each of these should be a slider, with the slided icon on the slider indicating what's being changed (water or light), and "snap" to pre-defined levels, (e.g. for water: no water, adequate, excessive).

- The Conditions Collection screen: Has a list of saved "conditions", and a "Compare" button on top right. Selecting 2 conditions enables the Compare button, which opens the Comparison screen, which compares those 2 conditions. The Comparison screen has a go back button that goes back to the previous Conditions Collection screen. The Conditions Collection screen has a go back button that goes back to the Snap screen.

- The Help screen:
  - List what to do, step by step, with an illustrative figure for each. Each step's description is enclosed in an accordion/"details" component.
