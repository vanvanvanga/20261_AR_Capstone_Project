# UI Enhancement TODOs

- [WAITING FOR QA] On devices with top bar, on screens that don't need the camera like Quiz and Progress, the camera feed is still appearing behind the screen container
- [DONE] Make the part description popup (that appears when the user clicks on a hotspot) always on a higher layer than/appear over the playback bar and day narration box, if overlap
- [WAITING FOR FILE ADD] Allow dev to replace current sounds with .mp4 / .wav sounds in a folder
  - Supported cue filenames (drop e.g. <name>.wav or <name>.mp3 into Assets/Resources/Audio/): cameraSnap, quizCorrect, quizIncorrect, quizStarEarned1, quizStarEarned2, quizStarEarned3, quizStarEmpty, scoreTick, scoreLanding, outOfLives, celebrationFanfare, buttonPress, modalOpen, accordionToggle, toastShow.
- [WAITING FOR QA] Add sound effect for button (i.e. any elements that are "clickable") click
- [DONE] Resolve warnings:
  - Assets\Scripts\PlantGrowth\UI\Core\Phase7PlayModeRegressionRunner.cs(1,21): warning UAC0009: DEVELOPMENT_BUILD preprocessor directive has been deprecated. Please use one of the managed code variant directives (such as DEBUG, UNITY_ENABLE_CHECKS or UNITY_INCLUDE_INSTRUMENTATION) if different code paths are desired for different managed code variants. Checking for development build is possible at runtime using Debug.isDebugBuild. See the Conditional Compilation manual page for more details.
  - Assets\Scripts\PlantGrowth\UI\Core\PlantARDevShortcuts.cs(4,21): warning UAC0009: DEVELOPMENT_BUILD preprocessor directive has been deprecated. Please use one of the managed code variant directives (such as DEBUG, UNITY_ENABLE_CHECKS or UNITY_INCLUDE_INSTRUMENTATION) if different code paths are desired for different managed code variants. Checking for development build is possible at runtime using Debug.isDebugBuild. See the Conditional Compilation manual page for more details.
  - Assets\Scripts\PlantGrowth\UI\Core\PlantARDevShortcuts.cs(28,21): warning UAC0009: DEVELOPMENT_BUILD preprocessor directive has been deprecated. Please use one of the managed code variant directives (such as DEBUG, UNITY_ENABLE_CHECKS or UNITY_INCLUDE_INSTRUMENTATION) if different code paths are desired for different managed code variants. Checking for development build is possible at runtime using Debug.isDebugBuild. See the Conditional Compilation manual page for more details.
  - Assets\Scripts\PlantGrowth\UI\Core\UIScreenRouteState.cs(9,26): warning UAC1001: Field 'Running' type 'UnityEngine.Coroutine' is skipped by serialization (missing the [Serializable] attribute). Refer to the Serialization rules analyzer reference. (https://docs.unity3d.com/6000.6/Documentation/Manual/script-serialization-analyzer.html#uac1001)

- [WAITING FOR FILES ADD] Replace the inside of MarkerGhostCard with the actual marker image.
- [WAITING FOR FILES ADD] Add actual images to the placeholders in Help screen

> [!info] Step-by-Step Guide
>
> **Step 1 — Prepare the Images**
>
> - Marker image: Already exists at Assets/Markers/mungbean_target.jpg (800×800 square, matching MarkerGhostCard's 354×354 frame).
> - Help screen images: Create the folder Assets/Resources/Help/ and add 4 images (.png or .jpg, recommended 16:9 such as 1280×720 or 1920×1080):
>   - Assets/Resources/Help/help_step_1.png — 1. Scan the Marker Card
>   - Assets/Resources/Help/help_step_2.png — 2. Explore 3D Parts & Zoom
>   - Assets/Resources/Help/help_step_3.png — 3. Test Conditions & Save (Snap)
>   - Assets/Resources/Help/help_step_4.png — 4. Compare & Take Quiz
> - Recommended Unity Import Settings for the 4 Help images (select them in the Project window):
>   - Texture Type: Default (works with RawImage + Texture2D)
>   - Non-Power of 2: None
>   - Generate Mip Maps: Unchecked (keeps UI screenshots sharp)
>   - Click Apply.
>   - (Any step without an image yet will automatically keep showing the dashed placeholder box; dropping the file in later will automatically switch that step to the real image at runtime even without rebuilding prefabs.)
>
> **Step 2 — Rebuild the Prefabs in Order (Important!)**
>
> - In Unity Editor, run PlantGrowth -> UI -> Phase 2 - Build and Verify Gate.
>   - Rebuilds Screen_ScanOverlay.prefab and Screen_Help.prefab and opens Tools/VerificationCaptures/phase2_help_screen.png (and phase2_scan_idle.png) so you can verify both visually.
> - Immediately run PlantGrowth -> UI -> Phase 6 - Build and Verify Gate.
>   - Do not skip this step: Phase 2's gate writes a 4-module PlantARHudCanvas.prefab into AR_BeanTracking.unity. Running Phase 6 reassembles the full 15-layer PlantARHudCanvas.prefab (using your newly rebuilt Screen_ScanOverlay.prefab and Screen_Help.prefab) and re-wires AR_BeanTracking.unity.
> - (Optional) Run PlantGrowth -> UI -> Phase 7 - Run Full QA Sign-Off Suite to confirm all views still pass layout & raycast checks.

- [WAITING FOR QA] Rename Conditions to Observation across all screens
- [WAITING FOR QA] Make the "Last Attempt" and "Best Score" boxes on the Welcome Back view (Quiz screen) of equal widths

- [ALREADY IN PLACE] Reset all progress to 0 for actual installed (non-development build) app
- [DONE] Add an animated gesture hint/onboarding tooltip on Active AR screen to show the user how to rotate and zoom that:
  - Appears after 1st successful marker scan
  - Appears after 5s of inactivity on 2nd & 3rd successful marker scan
  - Gets dismissed when the user taps the screen in the framing guide area

- [WAITING FOR QA] Ensure hotspots are initialized at the right locations and actually follow and stay on the right part as the model's rotated

- [WAITING FOR QA] Allow seeking of progress on the playback bar only if current condition has been played through manually before.

- [PENDING] Gesture hints have background filled brown in actual app, even though it appears without background in Play mode

- Improve gestures: Allow moving the model, make clearer how rotate works, set base model size bigger

- Hide day narration box if overall progress if reset to 0.

<!-- ffmpeg -y -c:v libvpx -i "PlantGrowth_AR\Assets\Resources\Videos\swipe.webm" -vf "format=rgba,scale=256:256:flags=lanczos,tile=8x5:color=0x00000000" -frames:v 1 "PlantGrowth_AR\Assets\Resources\Videos\swipe_sheet.png"

ffmpeg -y -c:v libvpx -i "PlantGrowth_AR\Assets\Resources\Videos\spread.webm" -vf "format=rgba,scale=256:256:flags=lanczos,tile=8x5:color=0x00000000" -frames:v 1 "PlantGrowth_AR\Assets\Resources\Videos\spread_sheet.png" -->
