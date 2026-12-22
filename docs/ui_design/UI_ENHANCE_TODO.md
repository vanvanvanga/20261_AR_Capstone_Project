# UI Enhancement TODOs

- [WAITING FOR QA] On devices with top bar, on screens that don't need the camera like Quiz and Progress, the camera feed is still appearing behind the screen container
- [DONE] Make the part description popup (that appears when the user clicks on a hotspot) always on a higher layer than/appear over the playback bar and day narration box, if overlap
- [WAITING FOR FILE ADD] Allow dev to replace current sounds with .mp4 / .wav sounds in a folder
  - Supported cue filenames (drop e.g. <name>.wav or <name>.mp3 into Assets/Resources/Audio/): cameraSnap, quizCorrect, quizIncorrect, quizStarEarned1, quizStarEarned2, quizStarEarned3, quizStarEmpty, scoreTick, scoreLanding, outOfLives, celebrationFanfare, buttonPress, modalOpen, accordionToggle, toastShow.
- [WAITING FOR QA] Add sound effect for button (i.e. any elements that are "clickable") click
- [PENDING] Resolve warnings:
  - Assets\Scripts\PlantGrowth\UI\Core\Phase7PlayModeRegressionRunner.cs(1,21): warning UAC0009: DEVELOPMENT_BUILD preprocessor directive has been deprecated. Please use one of the managed code variant directives (such as DEBUG, UNITY_ENABLE_CHECKS or UNITY_INCLUDE_INSTRUMENTATION) if different code paths are desired for different managed code variants. Checking for development build is possible at runtime using Debug.isDebugBuild. See the Conditional Compilation manual page for more details.
  - Assets\Scripts\PlantGrowth\UI\Core\PlantARDevShortcuts.cs(4,21): warning UAC0009: DEVELOPMENT_BUILD preprocessor directive has been deprecated. Please use one of the managed code variant directives (such as DEBUG, UNITY_ENABLE_CHECKS or UNITY_INCLUDE_INSTRUMENTATION) if different code paths are desired for different managed code variants. Checking for development build is possible at runtime using Debug.isDebugBuild. See the Conditional Compilation manual page for more details.
  - Assets\Scripts\PlantGrowth\UI\Core\PlantARDevShortcuts.cs(28,21): warning UAC0009: DEVELOPMENT_BUILD preprocessor directive has been deprecated. Please use one of the managed code variant directives (such as DEBUG, UNITY_ENABLE_CHECKS or UNITY_INCLUDE_INSTRUMENTATION) if different code paths are desired for different managed code variants. Checking for development build is possible at runtime using Debug.isDebugBuild. See the Conditional Compilation manual page for more details.
  - Assets\Scripts\PlantGrowth\UI\Core\UIScreenRouteState.cs(9,26): warning UAC1001: Field 'Running' type 'UnityEngine.Coroutine' is skipped by serialization (missing the [Serializable] attribute). Refer to the Serialization rules analyzer reference. (https://docs.unity3d.com/6000.6/Documentation/Manual/script-serialization-analyzer.html#uac1001)
- [PENDING] Replace the inside of MarkerGhostCard with the actual marker image.
- [PENDING] Add actual images to the placeholders in Help screen

- [PENDING] Rename Conditions to Observation across all screens
- [PENDING] Make the "Last Attempt" and "Best Score" boxes on the Welcome Back view (Quiz screen) of equal widths
