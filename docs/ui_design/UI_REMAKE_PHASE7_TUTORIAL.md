# UI Remake Tutorial — Phase 7: Full Multi-Scale, Audio, Runtime & Device QA Sign-Off

> [!NOTE]
> **Prerequisites:** Phase 0 through Phase 6 complete ([UI_REMAKE_PHASE0_1_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE0_1_TUTORIAL.md), [UI_REMAKE_PHASE2_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE2_TUTORIAL.md), [UI_REMAKE_PHASE3_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE3_TUTORIAL.md), [UI_REMAKE_PHASE4_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE4_TUTORIAL.md), [UI_REMAKE_PHASE5_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE5_TUTORIAL.md), [UI_REMAKE_PHASE6_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE6_TUTORIAL.md)), with `PlantGrowth → UI → Phase 6 - Build and Verify Gate` passing and all **15** modular prefabs in `Assets/Prefabs/UI/PlantGrowth/Screens/` assembled inside `PlantARHudCanvas.prefab` in exact 15-layer `SafeArea` z-order.  
> **Target Specs:** [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md) (`Views 0–16`, §3.1 Audio, §3.3 Motion), [UI_ANIMATIONS.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_ANIMATIONS.md), [UI_FEEDBACK.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_FEEDBACK.md) · **Master Plan:** [UI_REMAKE_PLAN.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PLAN.md).

---

## Phase 7 Deliverables Checklist (Final Sign-Off Criteria)

- [ ] **D7.1 `UIValidationHarness.cs` Resolution & Safe-Area Profile Extensions:**
  - Extends [UIValidationHarness.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/UIValidationHarness.cs) with `ScreenProfile` (`1280×2772 Full`, `1280×2772 Notched + 3-Btn Nav`, `1080×2340 Notched`, `720×1280 Compact`), `ApplySafeAreaProfile(...)`, `RunInOffscreenCanvas(...)` (evaluating containment, raycast, scrim-blocking, and touch-target checks inside the exact simulated resolution & cutout rather than the Editor Game View), `AssertButtonBlockedInActiveCanvas(...)`, `CaptureActiveCanvasToPng(...)`, and `AuditMinTouchTargets(...)` (`>= 96 uPx` floor).
  - Keeps all existing Phase 1–6 helper signatures (`AssertChildrenInsideContainer`, `AssertButtonsRaycastable`, `CaptureCanvasToPng`, `RunPhase1SandboxGate`) untouched.
- [ ] **D7.2 Complete 17-View × 3-Scale × 4-Profile Matrix Suite (`Phase7QASignOffSuite.cs`):**
  - `Assets/Scripts/Editor/PlantGrowthUI/Phase7QASignOffSuite.cs` audits all **204** matrix cells (`Views 0–16` × `0.85× / 1.00× / 1.25×` `baseFontSize` (`37.4 / 44.0 / 55.0 uPx`) × 4 screen/notch profiles).
  - Enforces containment, raycast clickability, **Rule #1** `BottomTabBar` visibility matrix, **Rule #2** `SoftLocked` / `HardDisabled` contracts, **Rule #3** outside-tap pass-through on `Parts`/`Zoom`/`Conditions`, **Rule #4** non-blocking `TrackingLost` vs blocking `SystemModalLayer` scrims, and `>= 96 uPx` touch-target floor.
  - Saves representative visual PNGs (plus an optional full 204-PNG archive menu) under `Tools/VerificationCaptures/Phase7/`, runs `Phase7AudioAudit.RunAudioAuditInternal()`, audits `AR_BeanTracking.unity` scene hygiene, and writes `Tools/VerificationCaptures/Phase7/PHASE7_QA_REPORT.md`.
- [ ] **D7.3 Complete 15-Cue Audio & PCM Buffer Audit (`Phase7AudioAudit.cs`):**
  - `Assets/Scripts/Editor/PlantGrowthUI/Phase7AudioAudit.cs` validates `PlantGrowthUISounds.asset` integrity, all **15** `UISoundCue` override slots (custom `AudioClip` + `volumeScale`/`pitchScale` when `useCustomAudioOverrides = true`, clean fallback when `false`), and every pre-synthesized `44.1 kHz` mono PCM buffer inside `UIAudioPlayer` (`snapClip`, `correctClip`, `wrongClip`, `starEarnedClips[0..2]`, `starEmptyClip`, `tickClips[0..7]`, `tickLandingClip`, `outOfLivesClip`, `celebrationClip`), including dual-window RMS verification of the 4-layer DSLR `cameraSnap` (`0–45ms` Curtain 1 + Thump & `55–125ms` Curtain 2 + `880 Hz` ping).
- [ ] **D7.4 End-to-End Play Mode & State Regression Runner (`Phase7PlayModeRegressionRunner.cs` + `Phase7PlayModeLauncher.cs`):**
  - `Assets/Scripts/PlantGrowth/UI/Core/Phase7PlayModeRegressionRunner.cs` (strictly under `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, zero Release footprint) + `Assets/Scripts/Editor/PlantGrowthUI/Phase7PlayModeLauncher.cs` executing **9** live Play Mode regressions (`R1`–`R9`), backing up and restoring `plantgrowth_progress.json` in `finally`, and writing `Tools/VerificationCaptures/Phase7/PHASE7_PLAYMODE_REPORT.md`.
- [ ] **D7.5 Pre-Flight Hygiene, Scale Config Decision & Pending Feedback Triage:**
  - Explicit handling of `UIScaleConfig.UseScriptFontScaleOverride` (`true` @ `1.5f` vs pure spec `1.0×` JSON baseline), confirmation of `0` missing scripts / `0` legacy `GrowthUICanvas` objects in `AR_BeanTracking.unity`, and conscious keep/defer decision on the two open items in [UI_FEEDBACK.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_FEEDBACK.md).
- [ ] **D7.6 Interactive Human Audio & Motion Sign-Off (Play Mode):**
  - Human ear verification of every synthesized SFX cue (plus optional custom `.wav`/`.ogg` override test) and visual verification of one-shot animations and timer cancellation guards per [UI_ANIMATIONS.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_ANIMATIONS.md).
- [ ] **D7.7 Android Build Configuration & Hardware QA (`1280×2772`):**
  - Verified Android Player/XR settings (`com.ar26104.plantgrowth`, Min SDK `26`, IL2CPP `ARM64`, Portrait lock, ARCore active, Development Build **OFF** for final Release APK), `adb install` + `adb logcat` verification, and 12-point physical marker (`MungBean_Target`) walkthrough on a `1280×2772` Android device.
- [ ] **D7.8 Final Capstone Sign-Off Table:**
  - Clean `AR_BeanTracking.unity` saved in `00 - Reset Startup (ScanOverlay)` state with all automated reports, visual captures, audio audit, Play Mode regressions, and Android hardware checks signed off.

> [!IMPORTANT]
> **No Gameplay or Scene Rebuilds Needed:** Phase 7 is strictly a **QA, Verification, Audio Audit, Regression, and Device Sign-Off** phase. The only runtime script added (`Phase7PlayModeRegressionRunner.cs`) is stripped completely from Release builds via `#if UNITY_EDITOR || DEVELOPMENT_BUILD`.

---

## Step 7.1 — Pre-Flight Hygiene & `UIScaleConfig` Scale Note

Before adding the Phase 7 scripts, check these three items:

1. **Zero Console Errors & Clean Startup Scene:**
   - Open [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) in Unity Editor.
   - Click **`PlantGrowth → UI → Preview View → 00 - Reset Startup (ScanOverlay)`** and save the scene (`Ctrl+S`).
   - Confirm Console has **0** red errors.
2. **Understand `UIScaleConfig.UseScriptFontScaleOverride` (Critical Before Interpreting `0.85× / 1.00× / 1.25×`!):**
   - Open [UIScaleConfig.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Core/UIScaleConfig.cs) lines 22–23 and [PlantUIScaleConfig.json](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Resources/PlantUIScaleConfig.json):
     - Currently `UseScriptFontScaleOverride = true` and `ScriptFontScaleOverride = 1.5f` (added during Phase 3 for larger readability on phone screens), while `PlantGrowthUIScaleConfig.asset` & `PlantUIScaleConfig.json` store `baseFontSize = 44`, `globalScaleMultiplier = 1.0`.
     - When Phase 7 tests `baseFontSize` at **`0.85×` (`37.4 uPx`), `1.00×` (`44.0 uPx`), and `1.25×` (`55.0 uPx`)**:
       - With `UseScriptFontScaleOverride = true` (`1.5f`), the **effective** scale tested is `1.275× / 1.50× / 1.875×` (very tough stress test on `720×1280 Compact`!).
       - With `UseScriptFontScaleOverride = false`, the **effective** scale tested matches the pure spec `0.85× / 1.00× / 1.25×` (driven by `globalScaleMultiplier` in `PlantGrowthUIScaleConfig.asset` / `PlantUIScaleConfig.json`).
   - **Recommended before running Step 7.6:** Decide whether your shipping app uses the `1.5×` multiplier or `1.0×`:
     - If shipping **`1.5×`**, keep it as-is for the stress run, and optionally sync `globalScaleMultiplier = 1.5` in `PlantUIScaleConfig.json` + `PlantGrowthUIScaleConfig.asset` and flip `UseScriptFontScaleOverride = false` so Designers can tweak scale without editing C#.
     - If shipping **spec `1.0×`**, set `UseScriptFontScaleOverride = false` and `globalScaleMultiplier = 1.0`.
   - `Phase7QASignOffSuite` logs the active `EffectiveGlobalMultiplier` at the top of `PHASE7_QA_REPORT.md` and restores `scale.baseFontSize` in `finally` so it never dirties your asset.
3. **Check `PlantGrowthUISounds.asset` & `BeanAnchor.prefab`:**
   - Confirm `Assets/UI/PlantGrowth/PlantGrowthUISounds.asset` and `Assets/Prefabs/BeanAnchor.prefab` exist.

---

## Step 7.2 — Extend `UIValidationHarness.cs` for Multi-Resolution & Safe-Area Profiles

Open [UIValidationHarness.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/UIValidationHarness.cs) and insert the following block directly **above** `RunPhase1SandboxGate()` (right after `CaptureCanvasToPng(...)`, around line 189). All existing Phase 1–6 methods stay completely unchanged.

```csharp
    // =========================================================================
    // PHASE 7 — MULTI-RESOLUTION, SAFE-AREA CUTOUT & TOUCH-TARGET EXTENSIONS
    // =========================================================================

    public readonly struct ScreenProfile
    {
        public readonly string Name;
        public readonly int Width;
        public readonly int Height;
        public readonly float TopInsetPx;
        public readonly float BottomInsetPx;
        public readonly float LeftInsetPx;
        public readonly float RightInsetPx;

        public ScreenProfile(string name, int width, int height, float topPx, float bottomPx, float leftPx = 0f, float rightPx = 0f)
        {
            Name = name;
            Width = width;
            Height = height;
            TopInsetPx = topPx;
            BottomInsetPx = bottomPx;
            LeftInsetPx = leftPx;
            RightInsetPx = rightPx;
        }

        public override string ToString() => $"{Name} ({Width}x{Height}, T:{TopInsetPx} B:{BottomInsetPx} L:{LeftInsetPx} R:{RightInsetPx})";
    }

    public static readonly ScreenProfile[] DefaultProfiles =
    {
        new("1280x2772_Full",      1280, 2772,   0f,   0f, 0f, 0f),
        new("1280x2772_Notch3Btn", 1280, 2772, 126f, 148f, 0f, 0f),
        new("1080x2340_Notch",     1080, 2340, 108f,  84f, 0f, 0f),
        new("720x1280_Compact",     720, 1280,  48f,  72f, 0f, 0f)
    };

    /// <summary>
    /// Overrides the temporary instance's SafeArea child to match a simulated device cutout/nav profile.
    /// Disables UnityEngine.UI.SafeArea on the instance so [ExecuteAlways] won't revert anchors to Editor Screen.safeArea.
    /// </summary>
    public static void ApplySafeAreaProfile(GameObject canvasRoot, ScreenProfile profile)
    {
        if (canvasRoot == null) return;
        Transform safeTf = canvasRoot.transform.Find("SafeArea");
        if (safeTf is not RectTransform safeRt) return;

        var safeComp = safeTf.GetComponent<SafeArea>();
        if (safeComp != null)
            safeComp.enabled = false;

        float w = Mathf.Max(1f, profile.Width);
        float h = Mathf.Max(1f, profile.Height);
        safeRt.anchorMin = new Vector2(profile.LeftInsetPx / w, profile.BottomInsetPx / h);
        safeRt.anchorMax = new Vector2(1f - profile.RightInsetPx / w, 1f - profile.TopInsetPx / h);
        safeRt.offsetMin = Vector2.zero;
        safeRt.offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Runs an entire batch of layout, raycast, scrim-block, and capture checks inside ONE reusable
    /// offscreen ScreenSpaceCamera canvas sized precisely to the given ScreenProfile.
    /// </summary>
    public static void RunInOffscreenCanvas(Canvas canvas, ScreenProfile profile, Action<Camera> body)
    {
        RenderMode prevMode = canvas.renderMode;
        Camera prevCam = canvas.worldCamera;
        float prevPlaneDist = canvas.planeDistance;

        var camObj = new GameObject("__QaOffscreenCam", typeof(Camera));
        var cam = camObj.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camObj.transform.position = new Vector3(0f, 0f, -10f);

        var rt = new RenderTexture(profile.Width, profile.Height, 24, RenderTextureFormat.ARGB32);

        try
        {
            ApplySafeAreaProfile(canvas.gameObject, profile);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            cam.targetTexture = rt;

            RefreshDynamicHudPositions(canvas);
            cam.Render();

            body?.Invoke(cam);
        }
        finally
        {
            if (cam != null) cam.targetTexture = null;
            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCam;
            canvas.planeDistance = prevPlaneDist;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camObj);
        }
    }

    public static void RefreshDynamicHudPositions(Canvas canvas)
    {
        Canvas.ForceUpdateCanvases();
        foreach (ActiveARHudView hud in canvas.GetComponentsInChildren<ActiveARHudView>(true))
            hud.RefreshFabColumnPosition();
        foreach (ConditionsSheetView cs in canvas.GetComponentsInChildren<ConditionsSheetView>(true))
            cs.AlignToFab();
        foreach (PartsSheetView ps in canvas.GetComponentsInChildren<PartsSheetView>(true))
            ps.AlignToFab();
        Canvas.ForceUpdateCanvases();
    }

    public static void AssertButtonsRaycastableInActiveCanvas(Canvas canvas, Camera offscreenCam, params Button[] buttons)
    {
        GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>()
            ?? throw new InvalidOperationException("Canvas missing GraphicRaycaster.");
        EventSystem es = EventSystem.current ?? Object.FindAnyObjectByType<EventSystem>()
            ?? throw new InvalidOperationException("No EventSystem found for raycast audit.");

        RefreshDynamicHudPositions(canvas);
        offscreenCam.Render();

        var corners = new Vector3[4];
        var hits = new List<RaycastResult>();
        var pointerData = new PointerEventData(es);

        foreach (Button btn in buttons)
        {
            if (btn == null || !btn.gameObject.activeInHierarchy || !btn.interactable) continue;
            ((RectTransform)btn.transform).GetWorldCorners(corners);
            Vector2 centerWorld = (corners[0] + corners[2]) * 0.5f;
            pointerData.position = RectTransformUtility.WorldToScreenPoint(offscreenCam, centerWorld);

            hits.Clear();
            raycaster.Raycast(pointerData, hits);
            if (hits.Count == 0)
                throw new InvalidOperationException($"[Raycast] No raycast hit on '{btn.name}'.");

            GameObject topHit = hits[0].gameObject;
            if (!topHit.transform.IsChildOf(btn.transform))
                throw new InvalidOperationException($"[Raycast] '{btn.name}' blocked by '{topHit.name}'.");
        }
    }

    public static void AssertButtonBlockedInActiveCanvas(
        Canvas canvas,
        Camera offscreenCam,
        Button underlyingButton,
        GameObject expectedBlockerRoot)
    {
        if (underlyingButton == null || expectedBlockerRoot == null) return;

        GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>()
            ?? throw new InvalidOperationException("Canvas missing GraphicRaycaster.");
        EventSystem es = EventSystem.current ?? Object.FindAnyObjectByType<EventSystem>()
            ?? throw new InvalidOperationException("No EventSystem found for scrim block audit.");

        RefreshDynamicHudPositions(canvas);
        offscreenCam.Render();

        var corners = new Vector3[4];
        ((RectTransform)underlyingButton.transform).GetWorldCorners(corners);
        Vector2 centerWorld = (corners[0] + corners[2]) * 0.5f;
        var pointerData = new PointerEventData(es)
        {
            position = RectTransformUtility.WorldToScreenPoint(offscreenCam, centerWorld)
        };

        var hits = new List<RaycastResult>();
        raycaster.Raycast(pointerData, hits);
        if (hits.Count == 0 || !hits[0].gameObject.transform.IsChildOf(expectedBlockerRoot.transform))
        {
            string hitName = hits.Count > 0 ? hits[0].gameObject.name : "<none>";
            throw new InvalidOperationException(
                $"[Scrim] Expected '{expectedBlockerRoot.name}' to block '{underlyingButton.name}', but hit '{hitName}'.");
        }
    }

    public static string CaptureActiveCanvasToPng(
        Canvas canvas,
        Camera offscreenCam,
        string subFolder,
        string fileName,
        Color clearColor,
        int width,
        int height)
    {
        string folder = string.IsNullOrEmpty(subFolder) ? CaptureFolder : Path.Combine(CaptureFolder, subFolder);
        Directory.CreateDirectory(folder);
        string outPath = Path.Combine(folder, fileName);

        RenderTexture rt = offscreenCam.targetTexture;
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        try
        {
            offscreenCam.backgroundColor = clearColor;
            RefreshDynamicHudPositions(canvas);
            offscreenCam.Render();

            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            Object.DestroyImmediate(tex);
        }

        return outPath;
    }

    /// <summary>Checks that active interactive buttons meet the >= 96 uPx accessibility floor in canvas units.</summary>
    public static List<string> AuditMinTouchTargets(Canvas canvas, float minPx = 96f, params Button[] buttons)
    {
        var warnings = new List<string>();
        Canvas.ForceUpdateCanvases();

        foreach (Button btn in buttons)
        {
            if (btn == null || !btn.gameObject.activeInHierarchy) continue;
            var rt = btn.transform as RectTransform;
            if (rt == null) continue;

            float w = rt.rect.width;
            float h = rt.rect.height;
            float minDim = Mathf.Min(w, h);
            if (minDim < minPx - 0.5f)
            {
                warnings.Add($"'{btn.name}' size {w:0.#}x{h:0.#} uPx (< {minPx:0} uPx floor)");
            }
        }
        return warnings;
    }
```

> [!TIP]
> Notice why `RunInOffscreenCanvas` disables `UnityEngine.UI.SafeArea` strictly on the **temporary instantiated prefab** inside the QA harness: `SafeArea` is marked `[ExecuteAlways]`, so without disabling it during simulation it would snap back to your desktop monitor's `Screen.safeArea` on the next layout tick. Your scene and prefab stay untouched.

---

## Step 7.3 — Create `Phase7AudioAudit.cs` (All 15 `UISoundCatalog` Slots + Procedural PCM Check)

Create `Assets/Scripts/Editor/PlantGrowthUI/Phase7AudioAudit.cs` and paste the complete script:

```csharp
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using PlantGrowth.UI;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Phase 7 automated audio audit:
/// 1) Verifies PlantGrowthUISounds.asset has all 15 UISoundCue slots sanitized and uniquely named.
/// 2) Mathematically verifies every pre-synthesized 44.1 kHz mono PCM buffer in UIAudioPlayer
///    (zero NaN/Inf, no clipping, audible RMS, plus dual-window energy on the 4-layer DSLR cameraSnap).
/// 3) Verifies custom AudioClip override & fallback toggling across all 15 UISoundCue enum values.
/// </summary>
public static class Phase7AudioAudit
{
    private const string SoundCatalogPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const int ExpectedSampleRate = 44100;
    private const int ExpectedCueCount = 15;

    [MenuItem("PlantGrowth/UI/Phase 7 - Verify Audio & 15-Slot Catalog", priority = 702)]
    public static void RunAudioAuditMenu()
    {
        bool ok = RunAudioAuditInternal(out string report);
        if (ok)
            Debug.Log($"[Phase7 Audio Audit] PASS\n{report}");
        else
            Debug.LogError($"[Phase7 Audio Audit] FAIL\n{report}");
    }

    public static bool RunAudioAuditInternal(out string markdownReport)
    {
        var sb = new StringBuilder();
        var failures = new List<string>();
        int passed = 0;

        sb.AppendLine("## Audio & 15-Slot `UISoundCatalog` Audit");
        sb.AppendLine();

        // 1. Validate asset catalog & enum coverage
        UISoundCatalog catalog = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundCatalogPath);
        if (catalog == null)
        {
            failures.Add($"Missing UISoundCatalog asset at `{SoundCatalogPath}`.");
            sb.AppendLine($"- **FAIL:** Missing `{SoundCatalogPath}`.");
            markdownReport = sb.ToString();
            return false;
        }

        Array cues = Enum.GetValues(typeof(UISoundCue));
        if (cues.Length != ExpectedCueCount)
            failures.Add($"Expected {ExpectedCueCount} UISoundCue values, found {cues.Length}.");
        else
            passed++;

        if (catalog.masterVolume <= 0f || catalog.masterVolume > 1f)
            failures.Add($"Invalid masterVolume: {catalog.masterVolume:0.###}");
        else
            passed++;

        var seenNames = new HashSet<string>(StringComparer.Ordinal);
        int customAssignedCount = 0;
        foreach (UISoundCue cue in cues)
        {
            string resName = UISoundCatalog.GetResourceCueName(cue);
            if (string.IsNullOrWhiteSpace(resName) || !seenNames.Add(resName))
                failures.Add($"Duplicate or empty resource cue name for `{cue}`: `{resName}`.");

            SoundCueSlot slot = catalog.GetSlot(cue);
            if (slot.volumeScale <= 0f || slot.volumeScale > 2f)
                failures.Add($"Slot `{cue}` volumeScale out of range: {slot.volumeScale:0.###}");
            if (slot.pitchScale < 0.5f || slot.pitchScale > 1.5f)
                failures.Add($"Slot `{cue}` pitchScale out of range: {slot.pitchScale:0.###}");
            if (slot.customClip != null)
                customAssignedCount++;
        }
        sb.AppendLine($"- Catalog asset: `{SoundCatalogPath}` (`masterVolume = {catalog.masterVolume:0.00}`, `useCustomAudioOverrides = {catalog.useCustomAudioOverrides}`, `{customAssignedCount}/15` custom clips assigned).");

        // 2. Verify all 15 UISoundCue override & disable toggle behaviors on an isolated clone
        UISoundCatalog tempCatalog = ScriptableObject.CreateInstance<UISoundCatalog>();
        AudioClip dummyClip = AudioClip.Create("__Phase7DummyCue", 1024, 1, ExpectedSampleRate, false);
        try
        {
            int overrideChecks = 0;
            foreach (UISoundCue cue in cues)
            {
                tempCatalog.SetSlot(cue, new SoundCueSlot
                {
                    customClip = dummyClip,
                    volumeScale = 1.25f,
                    pitchScale = 1.15f
                });

                tempCatalog.useCustomAudioOverrides = true;
                if (!tempCatalog.TryGetCustomClip(cue, out AudioClip resolved, out float vol, out float pitch) ||
                    resolved != dummyClip ||
                    !Mathf.Approximately(vol, 1.25f) ||
                    !Mathf.Approximately(pitch, 1.15f))
                {
                    failures.Add($"Override lookup failed for `{cue}` when `useCustomAudioOverrides = true`.");
                    continue;
                }

                tempCatalog.useCustomAudioOverrides = false;
                if (tempCatalog.TryGetCustomClip(cue, out _, out _, out _))
                {
                    failures.Add($"Override leak for `{cue}` when `useCustomAudioOverrides = false`.");
                    continue;
                }
                overrideChecks++;
            }
            sb.AppendLine($"- Custom override toggle matrix: `{overrideChecks}/{ExpectedCueCount}` slots passed.");
            if (overrideChecks == ExpectedCueCount) passed++;
        }
        finally
        {
            Object.DestroyImmediate(dummyClip);
            Object.DestroyImmediate(tempCatalog);
        }

        // 3. Instantiate temporary UIAudioPlayer & mathematically verify all procedural PCM buffers
        var host = new GameObject("__Phase7AudioAuditHost", typeof(AudioSource), typeof(UIAudioPlayer));
        try
        {
            var src = host.GetComponent<AudioSource>();
            var player = host.GetComponent<UIAudioPlayer>();
            player.Wire(src, catalog);
            typeof(UIAudioPlayer).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(player, null);

            sb.AppendLine();
            sb.AppendLine("| Procedural Clip | Duration (s) | Peak | RMS | Result |");
            sb.AppendLine("| --- | ---: | ---: | ---: | :---: |");

            AuditSingleField(player, "snapClip", 0.20f, 0.30f, sb, failures, ref passed, verifyDslrDualWindow: true);
            AuditSingleField(player, "correctClip", 0.28f, 0.36f, sb, failures, ref passed);
            AuditSingleField(player, "wrongClip", 0.26f, 0.34f, sb, failures, ref passed);
            AuditArrayField(player, "starEarnedClips", 3, 0.26f, 0.34f, sb, failures, ref passed);
            AuditSingleField(player, "starEmptyClip", 0.10f, 0.18f, sb, failures, ref passed);
            AuditArrayField(player, "tickClips", 8, 0.05f, 0.12f, sb, failures, ref passed);
            AuditSingleField(player, "tickLandingClip", 0.20f, 0.28f, sb, failures, ref passed);
            AuditSingleField(player, "outOfLivesClip", 0.90f, 1.05f, sb, failures, ref passed);
            AuditSingleField(player, "celebrationClip", 0.62f, 0.75f, sb, failures, ref passed);
        }
        finally
        {
            typeof(UIAudioPlayer).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(host.GetComponent<UIAudioPlayer>(), null);
            Object.DestroyImmediate(host);
        }

        sb.AppendLine();
        if (failures.Count == 0)
        {
            sb.AppendLine($"**Audio Result:** PASS (`{passed}` checks passed, `0` failures).");
            markdownReport = sb.ToString();
            return true;
        }

        sb.AppendLine($"**Audio Result:** FAIL (`{failures.Count}` issue(s)):");
        foreach (string f in failures)
            sb.AppendLine($"- {f}");
        markdownReport = sb.ToString();
        return false;
    }

    private static void AuditSingleField(
        UIAudioPlayer player,
        string fieldName,
        float minDur,
        float maxDur,
        StringBuilder sb,
        List<string> failures,
        ref int passed,
        bool verifyDslrDualWindow = false)
    {
        FieldInfo fi = typeof(UIAudioPlayer).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        var clip = fi?.GetValue(player) as AudioClip;
        VerifyClip(fieldName, clip, minDur, maxDur, sb, failures, ref passed, verifyDslrDualWindow);
    }

    private static void AuditArrayField(
        UIAudioPlayer player,
        string fieldName,
        int expectedLength,
        float minDur,
        float maxDur,
        StringBuilder sb,
        List<string> failures,
        ref int passed)
    {
        FieldInfo fi = typeof(UIAudioPlayer).GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        var clips = fi?.GetValue(player) as AudioClip[];
        if (clips == null || clips.Length != expectedLength)
        {
            failures.Add($"`{fieldName}` expected length {expectedLength}, got {(clips == null ? "null" : clips.Length.ToString())}.");
            sb.AppendLine($"| `{fieldName}` | — | — | — | FAIL |");
            return;
        }

        for (int i = 0; i < clips.Length; i++)
            VerifyClip($"{fieldName}[{i}]", clips[i], minDur, maxDur, sb, failures, ref passed, false);
    }

    private static void VerifyClip(
        string label,
        AudioClip clip,
        float minDur,
        float maxDur,
        StringBuilder sb,
        List<string> failures,
        ref int passed,
        bool verifyDslrDualWindow)
    {
        if (clip == null || clip.samples <= 0)
        {
            failures.Add($"`{label}` is null or empty.");
            sb.AppendLine($"| `{label}` | — | — | — | FAIL |");
            return;
        }

        bool ok = true;
        if (clip.frequency != ExpectedSampleRate || clip.channels != 1)
        {
            failures.Add($"`{label}` format mismatch: {clip.frequency} Hz, {clip.channels} ch (expected {ExpectedSampleRate} Hz mono).");
            ok = false;
        }

        float dur = clip.length;
        if (dur < minDur || dur > maxDur)
        {
            failures.Add($"`{label}` duration {dur:0.000}s outside expected [{minDur:0.00}s, {maxDur:0.00}s].");
            ok = false;
        }

        var data = new float[clip.samples];
        clip.GetData(data, 0);

        float peak = 0f;
        double sumSq = 0d;
        for (int i = 0; i < data.Length; i++)
        {
            float s = data[i];
            if (float.IsNaN(s) || float.IsInfinity(s))
            {
                failures.Add($"`{label}` contains NaN/Infinity at sample {i}.");
                ok = false;
                break;
            }
            float abs = Mathf.Abs(s);
            if (abs > peak) peak = abs;
            sumSq += s * s;
        }
        float rms = Mathf.Sqrt((float)(sumSq / data.Length));

        if (peak > 0.96f)
        {
            failures.Add($"`{label}` clips/exceeds 0.96 peak ({peak:0.000}).");
            ok = false;
        }
        if (rms < 0.002f)
        {
            failures.Add($"`{label}` is effectively silent (RMS {rms:0.0000}).");
            ok = false;
        }

        if (verifyDslrDualWindow)
        {
            float w1Rms = ComputeWindowRms(data, ExpectedSampleRate, 0.000f, 0.045f); // Curtain 1 + Sine Thump
            float w2Rms = ComputeWindowRms(data, ExpectedSampleRate, 0.055f, 0.125f); // Curtain 2 + 880 Hz Ping
            if (w1Rms < 0.005f || w2Rms < 0.003f)
            {
                failures.Add($"`snapClip` 4-layer DSLR dual-window energy too low (W1:{w1Rms:0.0000}, W2:{w2Rms:0.0000}).");
                ok = false;
            }
        }

        sb.AppendLine($"| `{label}` | {dur:0.000} | {peak:0.000} | {rms:0.0000} | {(ok ? "PASS" : "FAIL")} |");
        if (ok) passed++;
    }

    private static float ComputeWindowRms(float[] samples, int sampleRate, float startSec, float endSec)
    {
        int start = Mathf.Clamp(Mathf.RoundToInt(startSec * sampleRate), 0, samples.Length - 1);
        int end = Mathf.Clamp(Mathf.RoundToInt(endSec * sampleRate), start + 1, samples.Length);
        double sumSq = 0d;
        for (int i = start; i < end; i++)
            sumSq += samples[i] * samples[i];
        return Mathf.Sqrt((float)(sumSq / Mathf.Max(1, end - start)));
    }
}
```

---

## Step 7.4 — Create `Phase7QASignOffSuite.cs` (17 Views × 3 Scales × 4 Screen Profiles + Report)

Create `Assets/Scripts/Editor/PlantGrowthUI/Phase7QASignOffSuite.cs` and paste the complete script:

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using PlantGrowth;
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Phase 7 full QA matrix runner:
/// - Scene hygiene audit (0 missing scripts, 0 legacy GrowthUICanvas, 1 coordinator).
/// - Audits ALL 17 views (Views 0-16) x 3 baseFontSize scales (0.85x, 1.00x, 1.25x)
///   x 4 resolution/safe-area profiles = 204 cells.
/// - Enforces containment, raycast clickability, Rule #1 BottomTabBar visibility,
///   Rule #2 SoftLocked/HardDisabled, Rule #3 outside-tap pass-through, Rule #4 TrackingLost
///   non-blocking vs blocking SystemModalLayer scrims, and >= 96 uPx touch-target floor.
/// - Executes Phase7AudioAudit and writes Tools/VerificationCaptures/Phase7/PHASE7_QA_REPORT.md.
/// </summary>
public static class Phase7QASignOffSuite
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";
    private const string BeanAnchorPath = "Assets/Prefabs/BeanAnchor.prefab";
    private const string CaptureSubFolder = "Phase7";
    private const string ReportFileName = "PHASE7_QA_REPORT.md";

    private readonly struct ScalePreset
    {
        public readonly string Label;
        public readonly float Factor;
        public ScalePreset(string label, float factor) { Label = label; Factor = factor; }
    }

    private static readonly ScalePreset[] ScalePresets =
    {
        new("085x", 0.85f),
        new("100x", 1.00f),
        new("125x", 1.25f)
    };

    private static readonly HashSet<string> StressCaptureViews = new(StringComparer.Ordinal)
    {
        "02_active_ar",
        "03_parts_popover",
        "05_conditions_popover",
        "06_gallery",
        "07_comparison",
        "10_quiz_playing",
        "12_quiz_summary",
        "13_progress",
        "16_global_modals"
    };

    [MenuItem("PlantGrowth/UI/Phase 7 - Run Full QA Sign-Off Suite", priority = 700)]
    public static void RunFullQASignOffSuite() => ExecuteSuite(captureEveryCell: false);

    [MenuItem("PlantGrowth/UI/Phase 7 - Capture Full 204-PNG Matrix (Slow)", priority = 701)]
    public static void RunExhaustive204PngMatrix() => ExecuteSuite(captureEveryCell: true);

    private static void ExecuteSuite(bool captureEveryCell)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 7 QA Sign-Off Suite in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject beanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BeanAnchorPath)
            ?? throw new InvalidOperationException($"Missing {BeanAnchorPath}");

        float originalBaseFontSize = scale.baseFontSize;
        float refBaseFont = Mathf.Max(1f, scale.referenceBaseFontSize);

        var sb = new StringBuilder();
        var cellFailures = new List<string>();
        var touchWarnings = new HashSet<string>(StringComparer.Ordinal);
        int totalCells = 0;
        int passedCells = 0;
        int savedPngs = 0;

        string outFolder = Path.Combine(UIValidationHarness.CaptureFolder, CaptureSubFolder);
        Directory.CreateDirectory(outFolder);

        sb.AppendLine("# PlantGrowth AR — Phase 7 Automated QA Report");
        sb.AppendLine();
        sb.AppendLine($"- **Generated:** `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`");
        sb.AppendLine($"- **Mode:** `{(captureEveryCell ? "Exhaustive 204-PNG Matrix" : "Full 204-Cell Audit + Representative Visual PNGs")}`");
        sb.AppendLine($"- **Active `UIScaleConfig.UseScriptFontScaleOverride`:** `{UIScaleConfig.UseScriptFontScaleOverride}` (`EffectiveGlobalMultiplier = {scale.EffectiveGlobalMultiplier:0.00}×`)");
        sb.AppendLine($"- **Baseline `referenceBaseFontSize`:** `{refBaseFont:0.0} uPx` (tested at `0.85× / 1.00× / 1.25×` = `{refBaseFont * 0.85f:0.0} / {refBaseFont:0.0} / {refBaseFont * 1.25f:0.0} uPx`)");
        sb.AppendLine();

        // 1. Scene Hygiene Audit
        bool hygieneOk = AuditSceneHygiene(sb);

        // 2. 17-View x 3-Scale x 4-Profile Matrix
        sb.AppendLine("## 17-View × 3-Scale × 4-Profile Matrix Results");
        sb.AppendLine();
        sb.AppendLine("| Scale | Profile | Passed / 17 | Status |");
        sb.AppendLine("| --- | --- | :---: | :---: |");

        GameObject tempEventSystem = null;
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            tempEventSystem = new GameObject("__Phase7TempES", typeof(EventSystem));

        try
        {
            foreach (ScalePreset preset in ScalePresets)
            {
                scale.baseFontSize = Mathf.Clamp(refBaseFont * preset.Factor, 24f, 80f);
                theme.ApplyScaleConfig(scale);
                scale.NotifyChanged();

                foreach (UIValidationHarness.ScreenProfile profile in UIValidationHarness.DefaultProfiles)
                {
                    int profilePassed = 0;
                    var profileFails = new List<string>();

                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);
                    GameObject mockBean = (GameObject)PrefabUtility.InstantiatePrefab(beanPrefab);

                    try
                    {
                        var canvas = instance.GetComponent<Canvas>();
                        var coord = instance.GetComponent<PlantARHudCoordinator>();
                        var results = instance.GetComponent<ExperimentResultManager>();
                        var store = instance.GetComponent<PlayerProgressStore>();
                        var scan = instance.GetComponentInChildren<ScanOverlayView>(true);
                        var hotspot = instance.GetComponentInChildren<HotspotLayerView>(true);
                        var active = instance.GetComponentInChildren<ActiveARHudView>(true);
                        var zoom = instance.GetComponentInChildren<ZoomSliderDrawerView>(true);
                        var parts = instance.GetComponentInChildren<PartsSheetView>(true);
                        var cond = instance.GetComponentInChildren<ConditionsSheetView>(true);
                        var gallery = instance.GetComponentInChildren<GalleryScreenView>(true);
                        var compare = instance.GetComponentInChildren<ComparisonScreenView>(true);
                        var quiz = instance.GetComponentInChildren<QuizScreenView>(true);
                        var progress = instance.GetComponentInChildren<ProgressScreenView>(true);
                        var help = instance.GetComponentInChildren<HelpScreenView>(true);
                        var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
                        var sys = instance.GetComponentInChildren<SystemModalLayerView>(true);
                        var confirm = instance.GetComponentInChildren<ConfirmDialogView>(true);
                        var cel = instance.GetComponentInChildren<CelebrationModalView>(true);
                        var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

                        var mockPlant = mockBean.GetComponent<PlantGrowthController>()
                            ?? throw new InvalidOperationException("BeanAnchor.prefab missing PlantGrowthController.");
                        var timeline = mockBean.GetComponentInChildren<GrowthTimeline>(true)
                            ?? throw new InvalidOperationException("BeanAnchor.prefab missing GrowthTimeline.");

                        Invoke(timeline, "Awake");
                        Invoke(mockPlant, "Start");
                        mockPlant.SetTrackingAvailable(true);
                        mockPlant.SetObservationProgress(0.42f);

                        Invoke(store, "Awake");
                        Invoke(coord, "Awake");
                        Invoke(hotspot, "Awake");
                        Invoke(active, "Awake");
                        Invoke(zoom, "Awake");
                        Invoke(parts, "Awake");
                        Invoke(cond, "Awake");
                        Invoke(gallery, "Awake");
                        Invoke(compare, "Awake");
                        Invoke(quiz, "Awake");
                        Invoke(progress, "Awake");
                        Invoke(help, "Awake");
                        Invoke(sys, "Awake");
                        Invoke(confirm, "Awake");
                        Invoke(cel, "Awake");
                        Invoke(toast, "Awake");

                        Invoke(coord, "OnEnable");
                        Invoke(scan, "OnEnable");
                        Invoke(hotspot, "OnEnable");
                        Invoke(active, "OnEnable");
                        Invoke(zoom, "OnEnable");
                        Invoke(parts, "OnEnable");
                        Invoke(cond, "OnEnable");
                        Invoke(gallery, "OnEnable");
                        Invoke(compare, "OnEnable");
                        Invoke(quiz, "OnEnable");
                        Invoke(progress, "OnEnable");
                        Invoke(help, "OnEnable");
                        Invoke(tabBar, "OnEnable");
                        Invoke(sys, "OnEnable");
                        Invoke(confirm, "OnEnable");
                        Invoke(cel, "OnEnable");
                        Invoke(toast, "OnEnable");

                        foreach (UIScaledElement el in instance.GetComponentsInChildren<UIScaledElement>(true))
                            el.ApplyScale();

                        var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject
                            ?? throw new InvalidOperationException("BottomTabBar missing TabBarRoot.");
                        var activeVisual = active.transform.Find("VisualRoot")?.gameObject
                            ?? throw new InvalidOperationException("ActiveARHud missing VisualRoot.");

                        UIValidationHarness.RunInOffscreenCanvas(canvas, profile, cam =>
                        {
                            bool ShouldCapture(string viewId)
                            {
                                if (captureEveryCell) return true;
                                if (preset.Label == "100x" && profile.Name == "1280x2772_Notch3Btn") return true;
                                if (StressCaptureViews.Contains(viewId))
                                {
                                    if (profile.Name == "1280x2772_Notch3Btn" && (preset.Label == "085x" || preset.Label == "125x"))
                                        return true;
                                    if (preset.Label == "100x" && (profile.Name == "1080x2340_Notch" || profile.Name == "720x1280_Compact"))
                                        return true;
                                }
                                return false;
                            }

                            void RunViewCheck(string viewId, Action check, Color clearColor)
                            {
                                totalCells++;
                                string cellKey = $"{preset.Label} | {profile.Name} | {viewId}";
                                try
                                {
                                    check();
                                    if (ShouldCapture(viewId))
                                    {
                                        string pngName = $"{preset.Label}_{profile.Name}_{viewId}.png";
                                        UIValidationHarness.CaptureActiveCanvasToPng(
                                            canvas, cam, CaptureSubFolder, pngName, clearColor, profile.Width, profile.Height);
                                        savedPngs++;
                                    }
                                    passedCells++;
                                    profilePassed++;
                                }
                                catch (Exception ex)
                                {
                                    string msg = $"`{cellKey}`: {ex.Message}";
                                    profileFails.Add(msg);
                                    cellFailures.Add(msg);
                                }
                            }

                            void CheckTouchFloor(string viewId, params Button[] buttons)
                            {
                                foreach (string w in UIValidationHarness.AuditMinTouchTargets(canvas, 96f, buttons))
                                    touchWarnings.Add($"{preset.Label}/{profile.Name}/{viewId}: {w}");
                            }

                            // Cache common Active AR references
                            var scanHelpBtn = scan.transform.Find("VisualRoot/HelpBtn")?.GetComponent<Button>();
                            var helpBtn = activeVisual.transform.Find("HelpBtn")?.GetComponent<Button>();
                            var partsFab = activeVisual.transform.Find("FabColumnAnchor/PartsFab")?.GetComponent<Button>();
                            var zoomFab = activeVisual.transform.Find("FabColumnAnchor/ZoomFab")?.GetComponent<Button>();
                            var condFab = activeVisual.transform.Find("FabColumnAnchor/ConditionsFab")?.GetComponent<Button>();
                            var pbFace = (RectTransform)activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard/Face");
                            var pbRow = (RectTransform)pbFace.Find("PlaybackBlock/PlaybackRow");
                            var savePrompt = (RectTransform)pbFace.Find("SaveReadyPrompt");
                            var saveBar = (RectTransform)pbFace.Find("SaveBar");
                            var playBtn = pbRow.Find("PlayPauseBtn")?.GetComponent<Button>();
                            var speedBtn = pbRow.Find("SpeedBtn")?.GetComponent<Button>();
                            var replayBtn = saveBar.Find("ReplayBtn")?.GetComponent<Button>();
                            var galleryBtn = saveBar.Find("CenterActions/GalleryBtn")?.GetComponent<Button>();
                            var saveShutterBtn = saveBar.Find("CenterActions/SaveShutterBtn")?.GetComponent<Button>();
                            var toggleHotspotsBtn = saveBar.Find("CenterActions/ToggleHotspotsBtn")?.GetComponent<Button>();
                            var tabAr = tabBarRoot.transform.Find("TabAR")?.GetComponent<Button>();
                            var tabProg = tabBarRoot.transform.Find("TabProgress")?.GetComponent<Button>();

                            // View 0 — Global Shell & Toast
                            RunViewCheck("00_toast_shell", () =>
                            {
                                store.ResetPillar(ProgressPillar.All, results);
                                coord.SetSystemState(SystemSubState.None);
                                coord.CloseSheet();
                                coord.SetActiveTab(AppTab.ARLab);
                                Assert(tabBarRoot.activeSelf == false, "BottomTabBar must be hidden on Scan (View 0).");
                                coord.ShowToast(coord.Text.toasts.saveOneToUnlockQuiz);
                                Assert(toast.IsShowing, "Toast did not appear.");
                                var pillRt = (RectTransform)toast.transform.Find("ToastPill");
                                var msgRt = (RectTransform)toast.transform.Find("ToastPill/Message");
                                UIValidationHarness.AssertChildrenInsideContainer(pillRt, msgRt);
                            }, theme.darkRoast);
                            toast.HideImmediate();

                            // View 1 — Scan Screen (Detecting)
                            RunViewCheck("01_scan", () =>
                            {
                                scan.SetDetectingState(true);
                                Assert(!tabBarRoot.activeSelf, "BottomTabBar must be hidden on Scan.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, scanHelpBtn);
                                CheckTouchFloor("01_scan", scanHelpBtn);
                            }, theme.darkRoast);

                            // Attach mock AR plant for Views 2–5
                            SetTracking(coord, mockPlant, true);
                            mockPlant.SetObservationProgress(0.42f);
                            BroadcastNow(coord);

                            // View 2 — Active AR Workspace (Day 2 + Day 5 + Rule #4 TrackingLost + Hotspot)
                            RunViewCheck("02_active_ar", () =>
                            {
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Active AR.");
                                UIValidationHarness.AssertChildrenInsideContainer(pbFace, pbRow, saveBar);
                                UIValidationHarness.AssertChildrenInsideContainer(pbFace,
                                    (RectTransform)replayBtn.transform,
                                    (RectTransform)galleryBtn.transform,
                                    (RectTransform)saveShutterBtn.transform,
                                    (RectTransform)toggleHotspotsBtn.transform);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam,
                                    helpBtn, partsFab, zoomFab, condFab,
                                    playBtn, speedBtn, replayBtn, galleryBtn, saveShutterBtn, toggleHotspotsBtn);
                                CheckTouchFloor("02_active_ar",
                                    helpBtn, partsFab, zoomFab, condFab,
                                    playBtn, speedBtn, replayBtn, galleryBtn, saveShutterBtn, toggleHotspotsBtn);

                                // Day 5 SaveReadyPrompt containment
                                mockPlant.SetObservationProgress(1f);
                                BroadcastNow(coord);
                                Assert(savePrompt.gameObject.activeSelf, "SaveReadyPrompt must appear at Day 5 unsaved.");
                                UIValidationHarness.AssertChildrenInsideContainer(pbFace, savePrompt, saveBar);

                                // Rule #4: TrackingLost must stay non-blocking
                                coord.SetSystemState(SystemSubState.TrackingLost);
                                Assert(!sys.Root.activeSelf, "Rule #4 violated: TrackingLost activated SystemModalLayer.");
                                var pbCg = activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard")?.GetComponent<CanvasGroup>();
                                Assert(pbCg != null && Mathf.Abs(pbCg.alpha - 0.40f) < 0.03f, "PlaybackAndSaveCard must dim to 0.40 during TrackingLost.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, helpBtn, tabAr, tabProg);
                                coord.SetSystemState(SystemSubState.None);

                                // Hotspot Callout check
                                hotspot.SelectPinForPreview("Cotyledons");
                                toast.HideImmediate();
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, hotspot.CalloutCloseButton);
                                hotspot.CloseCallout();

                                // Leave Day 2 for clean PNG
                                mockPlant.SetObservationProgress(0.42f);
                                BroadcastNow(coord);
                            }, theme.darkRoast);

                            // View 3 — Parts Collection Popover (Rule #3 sibling pass-through)
                            RunViewCheck("03_parts_popover", () =>
                            {
                                coord.ExplorePart("SeedCoat");
                                coord.ExplorePart("Root");
                                toast.HideImmediate();
                                coord.OpenSheet(HudSheet.Parts);
                                parts.SetPartExpandedForPreview("SeedCoat", true);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must stay visible on Parts popover.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, helpBtn, playBtn, toggleHotspotsBtn);
                            }, theme.darkRoast);
                            coord.CloseSheet();

                            // View 4 — Zoom Inline Slider Drawer
                            RunViewCheck("04_zoom_drawer", () =>
                            {
                                zoom.SetZoomImmediate(1.8f);
                                zoom.OpenDrawer(animate: false);
                                Assert(zoom.IsOpen && zoom.ReadoutLabel.text == "1.8×", "Zoom drawer did not open at 1.8×.");
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must stay visible on Zoom drawer.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, helpBtn, playBtn);
                            }, theme.darkRoast);
                            zoom.CloseDrawer(animate: false);

                            // View 5 — Conditions Popover
                            RunViewCheck("05_conditions_popover", () =>
                            {
                                coord.OpenSheet(HudSheet.Conditions);
                                cond.SetSlidersForTest(2, 0);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must stay visible on Conditions popover.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, cond.CancelButton, cond.DoneButton, toggleHotspotsBtn);
                                CheckTouchFloor("05_conditions_popover", cond.CancelButton, cond.DoneButton);
                            }, theme.darkRoast);
                            cond.CancelButton.onClick.Invoke();

                            // Seed 4 mock results for Views 6–12
                            List<ExperimentResult> mockResults = BuildMockResults(theme);
                            results.RestoreResults(mockResults);
                            store.SyncSavedResults(results.Results);

                            // View 6 — Gallery
                            RunViewCheck("06_gallery", () =>
                            {
                                coord.OpenSheet(HudSheet.Gallery);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Gallery.");
                                MethodInfo shortClick = typeof(GalleryScreenView).GetMethod("OnSlotShortClicked", BindingFlags.Instance | BindingFlags.NonPublic);
                                shortClick?.Invoke(gallery, new object[] { 0 });
                                shortClick?.Invoke(gallery, new object[] { 1 });
                                var contentRt = gallery.transform.Find("VisualRoot/GalleryScroll/Viewport/Content") as RectTransform;
                                UIValidationHarness.AssertChildrenInsideContainer(contentRt, gallery.GetSlot(0).slotRect, gallery.GetSlot(1).slotRect);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, gallery.BackButton, gallery.EditButton, gallery.CompareButton);
                                CheckTouchFloor("06_gallery", gallery.BackButton, gallery.EditButton, gallery.CompareButton);
                            }, theme.parchment);

                            // View 7 — Comparison (BottomTabBar MUST hide)
                            RunViewCheck("07_comparison", () =>
                            {
                                coord.OpenComparison(mockResults[0].Id, mockResults[1].Id);
                                Assert(!tabBarRoot.activeSelf, "BottomTabBar must be hidden on Comparison.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, compare.BackButton, compare.TakeawayButton);
                                compare.TakeawayButton.onClick.Invoke();
                                Assert(compare.IsTakeawayRevealed && compare.RevealedBodyText.Contains("Adequate Water + Adequate Light"),
                                    "Comparison takeaway must reveal full Water + Light names.");
                                CheckTouchFloor("07_comparison", compare.BackButton, compare.TakeawayButton);
                            }, theme.parchment);

                            // View 8 — Quiz Confirm
                            coord.CloseSheet();
                            coord.SetActiveTab(AppTab.Quiz);
                            RunViewCheck("08_quiz_confirm", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.Confirm);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Quiz:Confirm.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.StartButton, quiz.NotNowButton);
                                CheckTouchFloor("08_quiz_confirm", quiz.StartButton, quiz.NotNowButton);
                            }, theme.parchment);

                            // View 9 — Quiz Review
                            int totalQ = QuizScreenView.GetTotalQuestionCount();
                            store.RecordQuizCompletion(980, Mathf.Max(1, totalQ - 1), totalQ, 28, 2, false);
                            RunViewCheck("09_quiz_review", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.Review);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Quiz:Review.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.ReviewTryAgainButton, quiz.ReviewBackButton);
                                CheckTouchFloor("09_quiz_review", quiz.ReviewTryAgainButton, quiz.ReviewBackButton);
                            }, theme.parchment);

                            // View 10 — Quiz Playing (BottomTabBar MUST hide) + Feedback HardDisabled check
                            RunViewCheck("10_quiz_playing", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: false);
                                Assert(!tabBarRoot.activeSelf, "BottomTabBar MUST be hidden on Quiz:Playing.");
                                var playBtns = new List<Button> { quiz.ExitButton };
                                playBtns.AddRange(quiz.OptionButtons);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, playBtns.ToArray());
                                CheckTouchFloor("10_quiz_playing", playBtns.ToArray());

                                quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: true);
                                foreach (Button ob in quiz.OptionButtons)
                                    Assert(!ob.interactable, "Answered quiz options must be HardDisabled.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.FeedbackNextButton);

                                // Reset to unanswered for screenshot
                                quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: false);
                            }, theme.parchment);

                            // View 11 — Quiz Out of Lives
                            RunViewCheck("11_quiz_out_of_lives", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.OutOfLives);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Quiz:OutOfLives.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.OutOfLivesTryAgainButton, quiz.OutOfLivesBackButton);
                            }, theme.parchment);

                            // View 12 — Quiz Summary
                            RunViewCheck("12_quiz_summary", () =>
                            {
                                quiz.EnterStageForVerification(QuizStage.Summary);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Quiz:Summary.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, quiz.SummaryTryAgainButton, quiz.SummaryBackButton);
                            }, theme.parchment);

                            // View 13 — Progress (100% mastered)
                            RunViewCheck("13_progress", () =>
                            {
                                results.RestoreResults(BuildFullSixResults(theme));
                                string[] allParts = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
                                foreach (string id in allParts) store.MarkPartExplored(id, out _, out _);
                                store.RecordQuizCompletion(2270, totalQ, totalQ, 18, 3, true);
                                coord.SetActiveTab(AppTab.Progress);
                                progress.RefreshView(animate: false);
                                Assert(tabBarRoot.activeSelf, "BottomTabBar must be visible on Progress.");
                                Assert(progress.OverallPercent == 100, $"Expected 100% progress, got {progress.OverallPercent}%.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, progress.ResetAllButton);
                                CheckTouchFloor("13_progress", progress.ResetAllButton);
                            }, theme.parchment);

                            // View 14 — Help Guide (BottomTabBar MUST hide)
                            RunViewCheck("14_help", () =>
                            {
                                coord.OpenSheet(HudSheet.Help);
                                Assert(!tabBarRoot.activeSelf, "BottomTabBar must be hidden on Help.");
                                Transform helpVisual = help.transform.Find("VisualRoot");
                                var helpBack = helpVisual.Find("TopBar/BackBtn")?.GetComponent<Button>();
                                var helpScroll = helpVisual.Find("HelpScroll")?.GetComponent<ScrollRect>();
                                Assert(helpScroll != null && helpScroll.viewport != null && helpScroll.content != null && helpScroll.GetComponent<Image>().raycastTarget,
                                    "HelpScroll must have viewport, content, and raycastable clear Image.");
                                var step0Hdr = helpScroll.content.Find("HelpStep_0/Face/Header_0")?.GetComponent<Button>();
                                UIValidationHarness.AssertChildrenInsideContainer((RectTransform)helpScroll.content,
                                    (RectTransform)helpScroll.content.Find("ReferenceMarkerCard"),
                                    (RectTransform)helpScroll.content.Find("HelpStep_0"));
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, helpBack, step0Hdr);
                            }, theme.parchment);
                            coord.CloseSheet();

                            // View 15 — System Blocking States (PermissionRequest, Denied, Unsupported, AppExited)
                            RunViewCheck("15_system_modals", () =>
                            {
                                coord.SetActiveTab(AppTab.Progress);
                                progress.RefreshView(animate: false);

                                coord.SetSystemState(SystemSubState.PermissionRequest);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, sys.AllowButton, sys.DontAllowButton);
                                UIValidationHarness.AssertButtonBlockedInActiveCanvas(canvas, cam, progress.ResetAllButton, sys.Root);

                                coord.SetSystemState(SystemSubState.PermissionDenied);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, sys.DeniedUnderstandButton);

                                coord.SetSystemState(SystemSubState.Unsupported);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, sys.UnsupportedUnderstandButton);

                                coord.SetSystemState(SystemSubState.AppExited);
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, sys.ReopenButton);

                                // Return to PermissionRequest for clean visual capture
                                coord.SetSystemState(SystemSubState.PermissionRequest);
                            }, theme.parchment);
                            coord.SetSystemState(SystemSubState.None);

                            // View 16 — Global Modals (ConfirmDialog + CelebrationModal)
                            RunViewCheck("16_global_modals", () =>
                            {
                                coord.RequestConfirmation(new ConfirmDialogRequest
                                {
                                    Title = coord.Text.quiz.exitTitle,
                                    Body = coord.Text.quiz.exitBody,
                                    ConfirmLabel = coord.Text.quiz.exitConfirm,
                                    CancelLabel = coord.Text.dialogs.cancel,
                                    IsDestructive = true
                                });
                                Assert(confirm.IsOpen, "ConfirmDialog did not open.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, confirm.CancelButton, confirm.ConfirmButton);
                                UIValidationHarness.AssertButtonBlockedInActiveCanvas(canvas, cam, progress.ResetAllButton, confirm.Root);
                                confirm.HideImmediate();

                                cel.Show(new CelebrationRequest
                                {
                                    Title = coord.Text.celebrations.quizMasteryTitle,
                                    Subtitle = UITextCatalog.SafeFormat(coord.Text.celebrations.quizMasterySubtitleFormat, totalQ, totalQ, "18s"),
                                    ButtonLabel = coord.Text.celebrations.awesomeBtn,
                                    BadgeIcon = theme.iconTrophyHero
                                });
                                Assert(cel.IsOpen, "CelebrationModal did not open.");
                                UIValidationHarness.AssertButtonsRaycastableInActiveCanvas(canvas, cam, cel.AwesomeButton);
                                UIValidationHarness.AssertButtonBlockedInActiveCanvas(canvas, cam, progress.ResetAllButton, cel.Root);
                            }, theme.parchment);
                            cel.HideImmediate();
                        });
                    }
                    finally
                    {
                        Object.DestroyImmediate(mockBean);
                        Object.DestroyImmediate(instance);
                    }

                    string status = profileFails.Count == 0 ? "PASS" : "FAIL";
                    sb.AppendLine($"| `{preset.Label}` | `{profile.Name}` | `{profilePassed}/17` | **{status}** |");
                }
            }
        }
        finally
        {
            scale.baseFontSize = originalBaseFontSize;
            theme.ApplyScaleConfig(scale);
            scale.NotifyChanged();
            if (tempEventSystem != null)
                Object.DestroyImmediate(tempEventSystem);
        }

        sb.AppendLine();
        sb.AppendLine($"**Matrix Summary:** `{passedCells}/{totalCells}` cells passed (`{cellFailures.Count}` failed, `{savedPngs}` PNGs written to `Tools/VerificationCaptures/{CaptureSubFolder}/`).");
        sb.AppendLine();

        if (cellFailures.Count > 0)
        {
            sb.AppendLine("### Matrix Failures");
            foreach (string f in cellFailures)
                sb.AppendLine($"- {f}");
            sb.AppendLine();
        }

        if (touchWarnings.Count > 0)
        {
            sb.AppendLine($"### Touch-Target Floor Warnings (`< 96 uPx`, `{touchWarnings.Count}` unique)");
            foreach (string w in touchWarnings.Take(50))
                sb.AppendLine($"- {w}");
            if (touchWarnings.Count > 50)
                sb.AppendLine($"- ...and {touchWarnings.Count - 50} more.");
            sb.AppendLine();
        }

        // 3. Audio Audit
        bool audioOk = Phase7AudioAudit.RunAudioAuditInternal(out string audioReport);
        sb.AppendLine(audioReport);

        string reportPath = Path.Combine(outFolder, ReportFileName);
        File.WriteAllText(reportPath, sb.ToString());

        bool allOk = hygieneOk && cellFailures.Count == 0 && audioOk;
        string summary = $"[Phase7 QA Suite] {(allOk ? "PASS" : "FAIL")} — {passedCells}/{totalCells} matrix cells passed, Audio: {(audioOk ? "PASS" : "FAIL")}, Hygiene: {(hygieneOk ? "PASS" : "FAIL")}, PNGs: {savedPngs}, Report: {reportPath}";
        if (allOk)
            Debug.Log(summary);
        else
            Debug.LogError(summary);

        EditorUtility.RevealInFinder(Path.GetFullPath(reportPath));
    }

    private static bool AuditSceneHygiene(StringBuilder sb)
    {
        sb.AppendLine("## Scene Hygiene Audit (`AR_BeanTracking.unity`)");
        sb.AppendLine();

        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        var issues = new List<string>();

        int missingScripts = 0;
        int legacyCanvasCount = 0;
        int coordCount = 0;

        foreach (GameObject root in roots)
        {
            foreach (Transform tf in root.GetComponentsInChildren<Transform>(true))
            {
                missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tf.gameObject);
                if (tf.gameObject.name == "GrowthUICanvas") legacyCanvasCount++;
                if (tf.GetComponent<PlantARHudCoordinator>() != null) coordCount++;
            }
        }

        if (missingScripts > 0) issues.Add($"Found {missingScripts} missing script reference(s).");
        if (legacyCanvasCount > 0) issues.Add($"Found {legacyCanvasCount} legacy `GrowthUICanvas` object(s).");
        if (coordCount != 1) issues.Add($"Expected exactly 1 `PlantARHudCoordinator`, found {coordCount}.");

        sb.AppendLine($"- Missing scripts: `{missingScripts}`");
        sb.AppendLine($"- Legacy `GrowthUICanvas` objects: `{legacyCanvasCount}`");
        sb.AppendLine($"- `PlantARHudCoordinator` count: `{coordCount}`");

        if (issues.Count == 0)
        {
            sb.AppendLine("- **Hygiene Result:** PASS");
            sb.AppendLine();
            return true;
        }

        foreach (string i in issues) sb.AppendLine($"- **FAIL:** {i}");
        sb.AppendLine();
        return false;
    }

    private static void SetTracking(PlantARHudCoordinator coord, PlantGrowthController plant, bool tracking)
    {
        typeof(PlantARHudCoordinator)
            .GetMethod("OnGrowthSelectionChanged", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.Invoke(coord, new object[] { plant, tracking });
    }

    private static void BroadcastNow(PlantARHudCoordinator coord)
    {
        typeof(PlantARHudCoordinator)
            .GetMethod("BroadcastIfChanged", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.Invoke(coord, new object[] { true });
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }

    private static List<ExperimentResult> BuildMockResults(UITheme theme) => new()
    {
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, theme.moss, "Healthy sprout."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, theme.leafPale, "Etiolated shoot."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.5f, 2, "Radicle Emergence", 18.0f, 0f, null, null, "Stunted root."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0.0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant seed.")
    };

    private static List<ExperimentResult> BuildFullSixResults(UITheme theme) => new()
    {
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, theme.moss, "Healthy."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1.0f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, theme.leafPale, "Etiolated."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18.0f, 0f, null, null, "Stunted."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 10f, 5, 0.6f, 2, "Radicle Emergence", 18.0f, 0f, null, null, "Stunted."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0.0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant."),
        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 10f, 5, 0.0f, 0, "Seed at Rest", 0f, 0f, null, null, "Dormant.")
    };
}
```

---

## Step 7.5 — Create End-to-End Play Mode Regression Runner (`R1`–`R9`)

### 7.5a — Create `Phase7PlayModeRegressionRunner.cs`

Create `Assets/Scripts/PlantGrowth/UI/Core/Phase7PlayModeRegressionRunner.cs` and paste the complete script (compiled strictly out of Release builds via `#if UNITY_EDITOR || DEVELOPMENT_BUILD`):

```csharp
#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace PlantGrowth.UI
{
    /// <summary>
    /// End-to-end live Play Mode regression suite (R1–R9).
    /// Backs up and restores plantgrowth_progress.json in finally so user save data stays intact.
    /// Completely compiled out of Release builds.
    /// </summary>
    public sealed class Phase7PlayModeRegressionRunner : MonoBehaviour
    {
        public const string EditorPrefAutoRunKey = "PlantGrowth_RunPhase7Regressions";
        private const string ProgressFileName = "plantgrowth_progress.json";
        private const string ReportPath = "Tools/VerificationCaptures/Phase7/PHASE7_PLAYMODE_REPORT.md";

#if UNITY_EDITOR
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoLaunchIfRequested()
        {
            if (!EditorPrefs.GetBool(EditorPrefAutoRunKey, false))
                return;

            EditorPrefs.DeleteKey(EditorPrefAutoRunKey);
            Launch();
        }
#endif

        public static void Launch()
        {
            if (FindAnyObjectByType<Phase7PlayModeRegressionRunner>() != null)
                return;
            var go = new GameObject("__Phase7RegressionRunner");
            DontDestroyOnLoad(go);
            go.AddComponent<Phase7PlayModeRegressionRunner>();
        }

        private IEnumerator Start()
        {
            // Give scene Awake/Start 2 frames to settle.
            yield return null;
            yield return null;

            string savePath = Path.Combine(Application.persistentDataPath, ProgressFileName);
            bool hadSaveBackup = File.Exists(savePath);
            string backupContent = hadSaveBackup ? File.ReadAllText(savePath) : null;

            var sb = new StringBuilder();
            var failures = new List<string>();
            int passed = 0;

            sb.AppendLine("# PlantGrowth AR — Phase 7 Play Mode Regression Report");
            sb.AppendLine();
            sb.AppendLine($"- **Executed:** `{DateTime.Now:yyyy-MM-dd HH:mm:ss}`");
            sb.AppendLine();
            sb.AppendLine("| ID | Regression | Status | Details |");
            sb.AppendLine("| --- | --- | :---: | --- |");

            GameObject mockBean = null;
            PlantARHudCoordinator coord = FindAnyObjectByType<PlantARHudCoordinator>(FindObjectsInactive.Include);

            try
            {
                if (coord == null)
                    throw new InvalidOperationException("No PlantARHudCoordinator found in active Play Mode scene.");

                ExperimentResultManager results = coord.ResultsManager;
                PlayerProgressStore store = coord.Progress;
                var scan = coord.GetComponentInChildren<ScanOverlayView>(true);
                var active = coord.GetComponentInChildren<ActiveARHudView>(true);
                var hotspot = coord.GetComponentInChildren<HotspotLayerView>(true);
                var cond = coord.GetComponentInChildren<ConditionsSheetView>(true);
                var gallery = coord.GetComponentInChildren<GalleryScreenView>(true);
                var compare = coord.GetComponentInChildren<ComparisonScreenView>(true);
                var quiz = coord.GetComponentInChildren<QuizScreenView>(true);
                var progress = coord.GetComponentInChildren<ProgressScreenView>(true);
                var tabBar = coord.GetComponentInChildren<BottomTabBarView>(true);
                var sys = coord.GetComponentInChildren<SystemModalLayerView>(true);
                var confirm = coord.GetComponentInChildren<ConfirmDialogView>(true);
                var cel = coord.GetComponentInChildren<CelebrationModalView>(true);
                var toast = coord.GetComponentInChildren<ToastOverlayView>(true);

                GameObject tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject;
                GameObject scanVisual = scan.transform.Find("VisualRoot")?.gameObject;
                GameObject activeVisual = active.transform.Find("VisualRoot")?.gameObject;

                // Helper to record each regression cleanly
                void Record(string id, string title, bool ok, string detail)
                {
                    sb.AppendLine($"| `{id}` | {title} | **{(ok ? "PASS" : "FAIL")}** | {detail} |");
                    if (ok) passed++;
                    else failures.Add($"`{id}` ({title}): {detail}");
                }

                // R1 — Clean Startup State
                try
                {
                    bool legacyExists = GameObject.Find("GrowthUICanvas") != null;
                    bool ok = !legacyExists &&
                              scanVisual != null && scanVisual.activeSelf &&
                              (activeVisual == null || !activeVisual.activeSelf) &&
                              (tabBarRoot == null || !tabBarRoot.activeSelf) &&
                              !sys.Root.activeSelf && !confirm.Root.activeSelf && !cel.Root.activeSelf;
                    Record("R1", "Startup hygiene (ScanOverlay only, 0 modals, 0 legacy)", ok, ok ? "Clean startup confirmed." : "Unexpected active layer or GrowthUICanvas found.");
                }
                catch (Exception ex) { Record("R1", "Startup hygiene", false, ex.Message); }

                // Reset state cleanly for R2–R9
                store.ResetPillar(ProgressPillar.All, results);
                yield return null;

                // R2 — Rule #2 SoftLocked Toast Feedback
                try
                {
                    var quizTabBtn = tabBarRoot.transform.Find("TabQuiz")?.GetComponent<UIButtonVisual>();
                    quizTabBtn.Button.onClick.Invoke();
                    bool okQuizToast = toast.IsShowing && toast.CurrentMessage == coord.Text.toasts.saveOneToUnlockQuiz;
                    toast.HideImmediate();
                    Record("R2", "Rule #2 SoftLocked Quiz tap emits toast", okQuizToast, okQuizToast ? toast.CurrentMessage : $"Got '{toast.CurrentMessage}'");
                }
                catch (Exception ex) { Record("R2", "Rule #2 SoftLocked toast", false, ex.Message); }

                // Spawn temporary BeanAnchor for R3–R5
                PlantGrowthController mockPlant = null;
#if UNITY_EDITOR
                GameObject beanPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BeanAnchor.prefab");
                if (beanPrefab != null)
                {
                    mockBean = Instantiate(beanPrefab);
                    mockPlant = mockBean.GetComponent<PlantGrowthController>();
                    mockPlant.SetTrackingAvailable(true);
                    mockPlant.SetObservationProgress(0.42f);
                    InvokeTracking(coord, mockPlant, true);
                }
#endif
                yield return null;

                // R3 — Playback, Speed Cycle, Playing SoftLocks & Conditions Draft Cancel/Done
                if (mockPlant != null)
                {
                    try
                    {
                        var partsFabVis = activeVisual.transform.Find("FabColumnAnchor/PartsFab")?.GetComponent<UIButtonVisual>();
                        var condFabVis = activeVisual.transform.Find("FabColumnAnchor/ConditionsFab")?.GetComponent<UIButtonVisual>();

                        coord.SetSpeed(1f);
                        coord.CycleSpeed();
                        bool speedOk = Mathf.Approximately(coord.CurrentSnapshot.PlaybackSpeed, 2f);

                        coord.TogglePlayPauseOrReplay(); // Playing
                        yield return null;
                        bool lockedWhilePlaying = partsFabVis.CurrentState == UIButtonVisual.InteractionState.SoftLocked &&
                                                  condFabVis.CurrentState == UIButtonVisual.InteractionState.SoftLocked;

                        coord.TogglePlayPauseOrReplay(); // Pause
                        yield return null;

                        float preProgress = mockPlant.ObservationProgress;
                        coord.OpenSheet(HudSheet.Conditions);
                        cond.SetSlidersForTest(2, 0);
                        bool draftIsolated = mockPlant.Condition == WaterCondition.AdequateWater &&
                                             mockPlant.Light == LightCondition.AdequateLight &&
                                             Mathf.Abs(mockPlant.ObservationProgress - preProgress) < 0.01f;
                        cond.CancelButton.onClick.Invoke();

                        coord.OpenSheet(HudSheet.Conditions);
                        cond.SetSlidersForTest(2, 0);
                        cond.DoneButton.onClick.Invoke();
                        bool doneCommitted = mockPlant.Condition == WaterCondition.ExcessWater &&
                                             mockPlant.Light == LightCondition.NoLight &&
                                             mockPlant.ObservationProgress < 0.02f;

                        // Restore Adequate for R4
                        coord.SetWaterCondition(WaterCondition.AdequateWater);
                        coord.SetLightCondition(LightCondition.AdequateLight);

                        bool ok = speedOk && lockedWhilePlaying && draftIsolated && doneCommitted;
                        Record("R3", "Playback speed, FAB SoftLock, Conditions Cancel/Done", ok,
                            $"speed={speedOk}, locked={lockedWhilePlaying}, draft={draftIsolated}, done={doneCommitted}");
                    }
                    catch (Exception ex) { Record("R3", "Playback & Conditions", false, ex.Message); }
                }
                else
                {
                    Record("R3", "Playback & Conditions", false, "Could not load Assets/Prefabs/BeanAnchor.prefab.");
                }

                // R4 — Day 5 Save Shutter & Live Snap-to-Gallery Choreography
                if (mockPlant != null)
                {
                    bool ok = false;
                    string detail = "";
                    try
                    {
                        mockPlant.SetObservationProgress(1f);
                        yield return null;
                        var saveBtn = activeVisual.transform.Find("BottomDockAboveTabBar/PlaybackAndSaveCard/Face/SaveBar/CenterActions/SaveShutterBtn")?.GetComponent<Button>();
                        saveBtn.onClick.Invoke();
                    }
                    catch (Exception ex) { detail = ex.Message; }

                    float waitElapsed = 0f;
                    while (active.IsSnapInFlight && waitElapsed < 3.5f)
                    {
                        waitElapsed += Time.unscaledDeltaTime;
                        yield return null;
                    }
                    yield return null;

                    ok = !active.IsSnapInFlight && results.Results.Count == 1;
                    if (string.IsNullOrEmpty(detail))
                        detail = $"inFlight={active.IsSnapInFlight}, saved={results.Results.Count}, waited={waitElapsed:0.00}s";
                    Record("R4", "Day 5 Snap-to-Gallery fly-in saves result", ok, detail);
                }

                // R5 — 5/5 Hotspots Delayed Celebration Until Callout Closes
                try
                {
                    coord.ExplorePart("SeedCoat");
                    coord.ExplorePart("Root");
                    coord.ExplorePart("LateralRoots");
                    coord.ExplorePart("Hypocotyl");
                    toast.HideImmediate();
                    hotspot.SelectPinForPreview("Cotyledons");
                    yield return null;
                    bool heldWhileOpen = !cel.IsOpen;
                    hotspot.CalloutCloseButton.onClick.Invoke();
                    yield return null;
                    bool firedOnClose = cel.IsOpen && cel.CurrentTitle == coord.Text.celebrations.allPartsTitle;
                    cel.HideImmediate();
                    bool ok = heldWhileOpen && firedOnClose;
                    Record("R5", "5/5 Hotspots delays celebration until callout close", ok, $"held={heldWhileOpen}, fired={firedOnClose}");
                }
                catch (Exception ex) { Record("R5", "Hotspot delayed celebration", false, ex.Message); }

                // R6 — Gallery Selection, Compare Takeaway & Long-Press Single Delete
                try
                {
                    UITheme t = coord.Theme;
                    results.RestoreResults(new List<ExperimentResult>
                    {
                        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, t.moss, "Healthy."),
                        ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 73.7f, 40f, t.leafPale, "Etiolated.")
                    });
                    store.SyncSavedResults(results.Results);
                    coord.OpenSheet(HudSheet.Gallery);
                    yield return null;
                    bool tabOnGallery = tabBarRoot.activeSelf;

                    coord.OpenComparison(results.Results[0].Id, results.Results[1].Id);
                    yield return null;
                    bool tabHiddenOnCompare = !tabBarRoot.activeSelf;
                    compare.TakeawayButton.onClick.Invoke();
                    bool fullNames = compare.RevealedBodyText.Contains("Adequate Water + Adequate Light") &&
                                     compare.RevealedBodyText.Contains("Adequate Water + No Light");

                    coord.OpenSheet(HudSheet.Gallery);
                    yield return null;
                    gallery.TriggerLongPressForTest(0);
                    bool deleteConfirmOpen = confirm.IsOpen;
                    confirm.CancelButton.onClick.Invoke();

                    bool ok = tabOnGallery && tabHiddenOnCompare && fullNames && deleteConfirmOpen;
                    Record("R6", "Gallery, Compare full labels & long-press confirm", ok,
                        $"tabGal={tabOnGallery}, tabCmpHidden={tabHiddenOnCompare}, fullNames={fullNames}, delDlg={deleteConfirmOpen}");
                }
                catch (Exception ex) { Record("R6", "Gallery & Compare", false, ex.Message); }

                // R7 — Quiz Exit Confirm, HardDisabled Feedback, 2.35s Cancellation & Live Mastery Celebration
                bool r7Ok = false;
                string r7Detail = "";
                try
                {
                    quiz.TriggerDebugExitConfirm();
                    yield return null;
                    bool exitDlg = confirm.IsOpen && !tabBarRoot.activeSelf;
                    confirm.CancelButton.onClick.Invoke();
                    yield return null;

                    int correctIdx = quiz.CurrentQuestionCorrectIndex;
                    quiz.OptionButtons[correctIdx].onClick.Invoke();
                    yield return null;
                    bool feedbackOk = quiz.IsAnswered && !quiz.OptionButtons[0].interactable;

                    // Test 2.35s timer cancellation when leaving Summary early
                    quiz.TriggerDebugPerfectQuizSummary();
                    yield return new WaitForSecondsRealtime(0.40f);
                    coord.SetActiveTab(AppTab.ARLab);
                    yield return new WaitForSecondsRealtime(2.30f);
                    bool cancelledCleanly = !cel.IsOpen;

                    // Test live 2.35s mastery celebration when staying on Summary
                    quiz.TriggerDebugPerfectQuizSummary();
                    yield return new WaitForSecondsRealtime(2.70f);
                    bool firedAt235 = cel.IsOpen && cel.CurrentTitle == coord.Text.celebrations.quizMasteryTitle;
                    cel.HideImmediate();

                    r7Ok = exitDlg && feedbackOk && cancelledCleanly && firedAt235;
                    r7Detail = $"exitDlg={exitDlg}, hardDisabled={feedbackOk}, cancelled={cancelledCleanly}, mastery235={firedAt235}";
                }
                catch (Exception ex) { r7Detail = ex.Message; }
                Record("R7", "Quiz confirm, HardDisabled & 2.35s timer cancel/fire", r7Ok, r7Detail);

                // R8 — Progress 100%, Disk Persistence & Reset All Confirm
                try
                {
                    progress.TriggerDebugAllMilestonesAchieved();
                    yield return null;
                    bool pct100 = progress.OverallPercent == 100;
                    cel.HideImmediate();
                    bool jsonExists = File.Exists(savePath) && new FileInfo(savePath).Length > 10;

                    progress.ResetAllButton.onClick.Invoke();
                    yield return null;
                    bool confirmOpen = confirm.IsOpen;
                    confirm.ConfirmButton.onClick.Invoke();
                    yield return null;
                    bool resetClean = progress.OverallPercent == 0 && results.Results.Count == 0 && store.ExploredPartCount == 0;

                    bool ok = pct100 && jsonExists && confirmOpen && resetClean;
                    Record("R8", "Progress 100%, JSON persistence & Reset All confirm", ok,
                        $"pct100={pct100}, json={jsonExists}, dlg={confirmOpen}, reset={resetClean}");
                }
                catch (Exception ex) { Record("R8", "Progress & persistence", false, ex.Message); }

                // R9 — Rule #4 TrackingLost Non-Blocking & Blocking System State Cycle
                try
                {
                    coord.SetSystemState(SystemSubState.TrackingLost);
                    yield return null;
                    bool lostNonBlocking = !sys.Root.activeSelf;

                    coord.SetSystemState(SystemSubState.PermissionRequest);
                    yield return null;
                    bool reqBlocks = sys.Root.activeSelf;

                    sys.DontAllowButton.onClick.Invoke();
                    yield return null;
                    bool deniedOk = coord.SystemState == SystemSubState.PermissionDenied && sys.Root.activeSelf;

                    coord.SetSystemState(SystemSubState.Unsupported);
                    yield return null;
                    sys.UnsupportedUnderstandButton.onClick.Invoke();
                    yield return null;
                    bool exitedOk = coord.SystemState == SystemSubState.AppExited && sys.Root.activeSelf;

                    sys.ReopenButton.onClick.Invoke();
                    yield return null;
                    bool reopenOk = coord.SystemState == SystemSubState.None && !sys.Root.activeSelf;

                    bool ok = lostNonBlocking && reqBlocks && deniedOk && exitedOk && reopenOk;
                    Record("R9", "Rule #4 TrackingLost & SystemModal cycle", ok,
                        $"lostNonBlk={lostNonBlocking}, req={reqBlocks}, denied={deniedOk}, exited={exitedOk}, reopen={reopenOk}");
                }
                catch (Exception ex) { Record("R9", "System modal cycle", false, ex.Message); }
            }
            finally
            {
                if (mockBean != null) Destroy(mockBean);
                if (coord != null)
                {
                    InvokeTracking(coord, null, false);
                    coord.SetSystemState(SystemSubState.None);
                    coord.CloseSheet();
                    coord.SetActiveTab(AppTab.ARLab);
                }

                // Restore original user save file
                if (hadSaveBackup)
                    File.WriteAllText(savePath, backupContent);
                else if (File.Exists(savePath))
                    File.Delete(savePath);

                Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
                sb.AppendLine();
                sb.AppendLine($"**Summary:** `{passed}/9` regressions passed (`{failures.Count}` failed).");
                if (failures.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("### Failures");
                    foreach (string f in failures) sb.AppendLine($"- {f}");
                }
                File.WriteAllText(ReportPath, sb.ToString());

                if (failures.Count == 0)
                    Debug.Log($"[Phase7 PlayMode Regressions] PASS ({passed}/9) — Report: {ReportPath}");
                else
                    Debug.LogError($"[Phase7 PlayMode Regressions] FAIL ({passed}/9 passed, {failures.Count} failed) — Report: {ReportPath}");

                Destroy(gameObject);
            }
        }

        private static void InvokeTracking(PlantARHudCoordinator coord, PlantGrowthController plant, bool tracking)
        {
            typeof(PlantARHudCoordinator)
                .GetMethod("OnGrowthSelectionChanged", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(coord, new object[] { plant, tracking });
        }
    }
}
#endif
```

### 7.5b — Create `Phase7PlayModeLauncher.cs`

Create `Assets/Scripts/Editor/PlantGrowthUI/Phase7PlayModeLauncher.cs` and paste:

```csharp
using PlantGrowth.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>One-click Editor menu that enters Play Mode (if needed) and runs Phase7PlayModeRegressionRunner.</summary>
public static class Phase7PlayModeLauncher
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";

    [MenuItem("PlantGrowth/UI/Phase 7 - Run Play Mode Regressions", priority = 703)]
    public static void LaunchRegressions()
    {
        if (EditorApplication.isPlaying)
        {
            Phase7PlayModeRegressionRunner.Launch();
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        EditorPrefs.SetBool(Phase7PlayModeRegressionRunner.EditorPrefAutoRunKey, true);
        EditorApplication.isPlaying = true;
    }
}
```

---

## Step 7.6 — Run All Automated Phase 7 Gates & Inspect Reports

Wait for Unity to finish compiling (**0** Console errors), then run these three commands in order:

1. **Audio & 15-Slot Catalog Audit (Edit Mode):**
   - Click **`PlantGrowth → UI → Phase 7 - Verify Audio & 15-Slot Catalog`**.
   - Confirm Console prints **`[Phase7 Audio Audit] PASS`** with all **15/15** override slots verified and dual-window energy passing on `snapClip`.
2. **Full 204-Cell Matrix QA Suite (Edit Mode):**
   - Click **`PlantGrowth → UI → Phase 7 - Run Full QA Sign-Off Suite`**.
   - Confirm Console prints **`[Phase7 QA Suite] PASS — 204/204 matrix cells passed`**.
   - Open `Tools/VerificationCaptures/Phase7/PHASE7_QA_REPORT.md` and inspect the saved PNGs across:
     - All **17 views** at `100x` + `1280x2772_Notch3Btn`.
     - Stress views (`ActiveAR`, `Parts`, `Conditions`, `Gallery`, `Comparison`, `QuizPlaying`, `QuizSummary`, `Progress`, `GlobalModals`) at **`085x`** & **`125x`** and on **`1080x2340_Notch`** & **`720x1280_Compact`**.
   - *(Optional)* Run **`PlantGrowth → UI → Phase 7 - Capture Full 204-PNG Matrix (Slow)`** if you want a complete capstone screenshot archive of all 204 cells.
3. **End-to-End Play Mode Regressions (`R1`–`R9`):**
   - Click **`PlantGrowth → UI → Phase 7 - Run Play Mode Regressions`**.
   - Wait ~8 seconds while Unity plays through `R1`–`R9` automatically (including the live Snap-to-Gallery fly-in and `2.35s` Quiz Mastery Celebration cancel + fire checks).
   - Confirm Console prints **`[Phase7 PlayMode Regressions] PASS (9/9)`** and inspect `Tools/VerificationCaptures/Phase7/PHASE7_PLAYMODE_REPORT.md`.
   - Exit Play Mode cleanly.

### Quick Multi-Scale Troubleshooting Guide

| Symptom in `PHASE7_QA_REPORT.md` / PNGs | Likely Cause | Fix |
| --- | --- | --- |
| `125x` overflows or clips cards on `720x1280_Compact` | `UIScaleConfig.UseScriptFontScaleOverride = true` (`1.5f`) stacks with `1.25×` = **`1.875×` effective scale** | Test with `UseScriptFontScaleOverride = false` (`1.0×` spec baseline), or add scroll/wrap room for `1.875×` |
| Touch-target warning `< 96 uPx` on a secondary button | Button `minWidth` / `minHeight` dropped below `96 uPx` at `0.85×` | Enforce `layoutElement.minHeight = Mathf.Max(96f, ...)` in that screen's builder script |
| `Raycast` blocked by `SafeArea` sibling on `720x1280_Compact` | Shorter vertical aspect pushes top bar and bottom dock closer | Ensure `ScrollRect` holds long content or reduce vertical padding / spacing |
| `snapClip` dual-window energy failure | Custom override or modified `BuildCameraSnapClip()` | Restore 4-layer synthesis in [UIAudioPlayer.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Core/UIAudioPlayer.cs) |

---

## Step 7.7 — Human Audio Audition, Motion Check & `UI_FEEDBACK.md` Final Triage

Automated checks confirm PCM math and layout bounds — do a quick 3-minute human ear & motion check in Unity:

1. **Audition Every Procedural Audio Cue:**
   - Select `PlantARHudCanvas` in Hierarchy (or enter Play Mode), right-click the **`UIAudioPlayer`** component header (⋮) and run each **`Audition/...`** item:
     - `Camera Snap` (crisp 4-layer DSLR shutter click + ping)
     - `Quiz Correct` (ascending C5–E5–G5 triad)
     - `Quiz Incorrect` (soft descending Eb4–Bb3 boop)
     - `Out Of Lives` (3 descending G4–E4–C4 notes)
     - `Celebration Fanfare` (7-note chordal fanfare)
   - Use **`F2`**, **`F3`**, **`F5`**, and **`F11` + Save Shutter** in Play Mode to verify exact timing sync (`0.12 / 0.38 / 0.64s` stars, `1.16→1.74s` score tick blips + landing chime, `2.35s` mastery fanfare with **no** double-play).
   - *(Optional Custom Override Test)* Drop any short `.wav`/`.ogg` into `PlantGrowthUISounds.asset → buttonPress.customClip` (`useCustomAudioOverrides = true`), press Play, tap any sticker button, confirm it plays cleanly, then clear it back to `None` if you prefer silence.
2. **Triage the Two Remaining Notes in [UI_FEEDBACK.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_FEEDBACK.md):**
   - **Pending — Phase 3 Narration Box Overflow:** Decide whether to cap the expanded narration description at 4 lines + internal scroll before the final Android build, or defer as post-capstone polish.
   - **Low Priority — Rename `"Conditions"` to `"Observation"`:** Decide whether to keep `"Conditions"` (matching [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md)) or update strings inside `Assets/Resources/PlantUIText.json`.

---

## Step 7.8 — Release Build Configuration & Android Hardware QA (`1280×2772`)

### 1. Reset Startup Scene & Configure Android Build Settings
1. In Edit Mode, click **`PlantGrowth → UI → Preview View → 00 - Reset Startup (ScanOverlay)`** and save [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) (`Ctrl+S`).
2. Open **`File → Build Profiles`** (or **`Build Settings`**) → **Android**:
   - Confirm **`Assets/Scenes/Main/AR_BeanTracking.unity`** is enabled at **scene index `0`**.
   - **Development Build:**
     - **First pass (optional QA APK):** Enable `Development Build` so `PlantARDevShortcuts` (`F1`–`F11`) work if testing with a USB keyboard.
     - **Final Release APK:** **Uncheck** `Development Build` (strips both `PlantARDevShortcuts` and `Phase7PlayModeRegressionRunner`).
3. Confirm **`Project Settings → Player → Android`**:
   - Package Name: `com.ar26104.plantgrowth`
   - Minimum API Level: **Android 8.0 (API Level 26)** or higher
   - Scripting Backend: **IL2CPP** with **ARM64** enabled
   - Default Orientation: **Portrait** (matching `SafeArea.ReferenceOrientation = Portrait`)
4. Confirm **`Project Settings → XR Plug-in Management → Android`**: **ARCore** is checked.
5. Click **Build** to output `Builds/PlantGrowth_AR_Release.apk`.

### 2. Install & Monitor Live Logs (`adb`)
Run from Windows PowerShell with your `1280×2772` Android phone connected over USB debugging:

```powershell
adb devices
adb install -r "D:\20261\__AR_Capstone_Project\PlantGrowth_AR\Builds\PlantGrowth_AR_Release.apk"
adb logcat -c
adb shell monkey -p com.ar26104.plantgrowth -c android.intent.category.LAUNCHER 1
adb logcat -s Unity ARCore AndroidRuntime:E
```

### 3. Physical Hardware 12-Point Walkthrough (`1280×2772` + Printed `MungBean_Target` Marker)

| # | Device Test Step | Pass Criterion |
| :---: | :--- | :--- |
| 1 | **Cold launch & Camera Permission** | OS camera prompt appears; allowing opens `ScanOverlay` cleanly with **no** `BottomTabBar`. |
| 2 | **Safe-area chrome (notch / punch-hole + nav)** | Top Help FAB and bottom dock/tab bar clear the cutout and both **Gesture pill** & **3-Button nav** modes. |
| 3 | **Marker detection (`MungBean_Target`)** | Point at printed marker: detecting pill pulses, then switches to `ActiveARHud` with 3D seedling anchored cleanly. |
| 4 | **Tracking-lost recovery (Rule #4)** | Cover the marker: amber `TrackingLostReticleBanner` appears, `PlaybackAndSaveCard` dims to `0.40`, `Help` and `BottomTabBar` stay **100% tappable**; uncovering resumes tracking automatically. |
| 5 | **Gestures & stationary Zoom drawer** | 1-finger orbit + 2-finger pinch-zoom feel smooth; tapping Zoom FAB expands drawer around the stationary thumb (`1.0×–3.0×`). |
| 6 | **Conditions draft/commit + Replay** | Adjust Water/Light sliders (`Cancel` discards, `Done` resets to Day 0), cycle `0.5× → 1× → 2×`, verify `Parts`/`Conditions` FABs are `SoftLocked` while playing and emit `"Pause playback first"`. |
| 7 | **DSLR shutter + Snap-to-Gallery fly-in** | At Day 5, tap `SaveShutterBtn`: warm Ivory flash + **4-layer DSLR shutter sound** + live `ScreenCapture` thumbnail flies into `GalleryBtn` → catch-bump + badge pop (`1/6`). |
| 8 | **5/5 Hotspots & delayed celebration** | Tap all 5 pins in `Active AR`; verify `All 5 Parts Explored!` Celebration pops only **after** the 5th callout closes (full confetti, sunburst, fanfare). |
| 9 | **Gallery & Comparison** | Long-press (`550ms`) opens single delete confirm; `Manage...` enters multi-delete mode; selecting 2 cards → `Compare` hides `BottomTabBar`, animates bar pairs, reveals full `Water + Light` takeaway. |
| 10 | **Quiz flow & `2.35s` mastery celebration** | `BottomTabBar` hides during `Playing`; Exit opens confirm; complete perfect quiz → stars, score roll, ticks, and `2.35s` mastery popup fire cleanly; leaving Summary early cancels popup. |
| 11 | **Progress liquid trophy & persistence** | Dual counter-scrolling waves rise smoothly; force-close app from Recents & relaunch → saved conditions, explored parts, and quiz scores persist intact from `plantgrowth_progress.json`. |
| 12 | **Performance & zero crashes** | No `NullReferenceException`, `ARCore` fatal error, or ANR in `adb logcat`; smooth responsive touch with zero frame hitching on modal opens/closes. |

---

## Step 7.9 — Final Phase 7 Sign-Off Table

| Deliverable | Evidence / Artifact | Status |
| --- | --- | :---: |
| **D7.1** `UIValidationHarness.cs` profile extensions | [UIValidationHarness.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/UIValidationHarness.cs) compiles cleanly; Phase 1–6 gates unaffected | ☐ |
| **D7.2** `204`-cell matrix (17 views × 3 scales × 4 profiles) | `Tools/VerificationCaptures/Phase7/PHASE7_QA_REPORT.md` + visual PNG review | ☐ |
| **D7.3** 15-cue `UISoundCatalog` & PCM buffer audit | `[Phase7 Audio Audit] PASS` inside `PHASE7_QA_REPORT.md` | ☐ |
| **D7.4** Live Play Mode regressions (`R1`–`R9`) | `Tools/VerificationCaptures/Phase7/PHASE7_PLAYMODE_REPORT.md` (`9/9 PASS`) | ☐ |
| **D7.5** Scale config & `UI_FEEDBACK.md` decisions logged | `UseScriptFontScaleOverride` & 2 open feedback items documented/resolved | ☐ |
| **D7.6** Human ear & motion check | All `Audition/...` cues + `UI_ANIMATIONS.md` timings checked in Play Mode | ☐ |
| **D7.7** Release APK & `1280×2772` Android hardware QA | 12/12 physical marker checks passed with clean `adb logcat` | ☐ |
| **D7.8** Clean scene startup saved | `AR_BeanTracking.unity` saved in `00 - Reset Startup (ScanOverlay)` state | ☐ |

Once every box above is checked, the **PlantGrowth AR UI Remake (Phases 0–7)** is complete and ready for capstone demo & submission.
