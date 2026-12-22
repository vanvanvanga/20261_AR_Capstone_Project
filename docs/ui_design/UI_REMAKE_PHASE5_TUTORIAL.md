# UI Remake Tutorial — Phase 5: Quiz Flow (`Views 8–12`) & Overall Progress (`View 13`)

> [!NOTE]
> **Prerequisites:** Phase 0, Phase 1, Phase 2, Phase 3, and Phase 4 complete ([UI_REMAKE_PHASE0_1_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE0_1_TUTORIAL.md), [UI_REMAKE_PHASE2_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE2_TUTORIAL.md), [UI_REMAKE_PHASE3_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE3_TUTORIAL.md), [UI_REMAKE_PHASE4_TUTORIAL.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PHASE4_TUTORIAL.md)), with `PlantGrowth → UI → Phase 4 - Build and Verify Gate` passing and all **10** Phase 2–4 modular prefabs present in `Assets/Prefabs/UI/PlantGrowth/Screens/`:
> `Screen_ScanOverlay.prefab`, `Widget_BottomTabBar.prefab`, `Screen_Help.prefab`, `Widget_ToastOverlay.prefab`, `Screen_HotspotLayer.prefab`, `Screen_ActiveARHud.prefab`, `Screen_PartsSheet.prefab`, `Screen_ConditionsSheet.prefab`, `Screen_Gallery.prefab`, `Screen_Comparison.prefab`.  
> **Target Specs:** [UI_DESIGN_SPEC.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_DESIGN_SPEC.md) (`Views 8–13`), [UI_ANIMATIONS.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_ANIMATIONS.md) · **Master Plan:** [UI_REMAKE_PLAN.md](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/UI_REMAKE_PLAN.md).

---

## Phase 5 Deliverables Checklist (Must Pass Before Starting Phase 6)

- [ ] **D5.1 Extended [PlantARHudCoordinator.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Core/PlantARHudCoordinator.cs):** Adds `public bool HasCelebrationListener => CelebrationRequested != null;` (mirroring Phase 4's `HasConfirmDialogListener`) so `ProgressScreenView`'s `Celebrate` button provides toast feedback during Phase 5 and seamlessly triggers the full `CelebrationModalView` once Phase 6 mounts it.
- [ ] **D5.2 Extended [UIKitBuilder.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/Builders/UIKitBuilder.cs):** Adds `CreateMaskedFillBar(...)` producing a rounded `Mask`-clipped `UIMaskedFillBar` with an optional inner top highlight stripe (`Caramel #D99B66` for the Quiz Chestnut progress bar; clean flat fills for Progress pillar bars).
- [ ] **D5.3 Liquid Trophy Widget (`UILiquidTrophy.cs`):** `Assets/Scripts/PlantGrowth/UI/Core/UILiquidTrophy.cs` — `272×272 uPx` vessel masked by `theme.iconTrophyLiquidMask`, procedural tileable dual counter-scrolling golden waves (`WaveBack` `#D98F00` `3.8s` reverse, `WaveFront` `#F2B705` + `#FFE082` meniscus + `#FFF6D1` bubbles `2.6s` forward), `0.72s` ease-out cubic vertical rise (`68 → fillY`), and procedural `80×80`-aligned anti-aliased overlay (`#8F4F20` handles, `#683714` vessel outline, `#FFFDF9 @ 0.72` specular streak) that renders cleanly in both Edit Mode PNG captures and Play Mode.
- [ ] **D5.4 Quiz Flow Screen (`Views 8–12`):** `Assets/Scripts/PlantGrowth/UI/Screens/QuizScreenView.cs` + `Screen_Quiz.prefab` under a unified `"Mung Bean Quiz"` Parchment `#FAF6F0` header (Sandstone bottom divider), loading [PlantQuiz.json](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Resources/PlantQuiz.json) with Fisher-Yates option shuffling and driving `BottomTabBarView.SetHiddenForActiveQuiz(isPlaying)` so `BottomTabBar` hides **strictly** on `QuizStage.Playing`:
  - **`Confirm` (`View 8`):** Unboxed `176×176 uPx` `iconQuizHero` (`Color.white`), `"Ready for the Quiz?"`, 3 chips (`3 Lives`, `{N} Qs`, `Timed`), `Start Quiz` + `Not Now`, staggered choreography (`0.06s`–`0.60s`).
  - **`Review` (`View 9`):** Unboxed `176×176 uPx` `iconTrophyHero` (`Color.white`), `"Welcome Back!"`, equal-width `Last Attempt` (Ivory, no `"pts"`) & `Best Score` (Sand Wash / Chestnut) cards, `Try Again` + `Back to AR`.
  - **`Playing` (`View 10`):** `74 uPx` horizontal margins (`px-5`), `ExitBtn` (opens destructive confirm dialog), chunky `52 uPx` Chestnut progress bar with `14 uPx` Caramel highlight stripe, 3 hearts (`56×56 uPx`), `RectMask2D` `MaskRevealUp` question (`0.48s @ 0.12s`), `2×2` equal-width Ivory sticker tiles (`minHeight 338 uPx`, no A/B/C/D tags, outer `OptionRevealWrap` separated from inner tactile/shaking button, `HardDisabled` once answered with Moss/Brick styling and `0.55` alpha on unselected tiles), slide-up overshoot `FeedbackDrawer` (`0.32s`, baked `iconCheckFilled` / `iconCloseFilled`, `"Correct!"` / `"Not quite · −1 [heart]"` / `"Not quite · Out of lives"`, explanation, full-width `Continue` / `Finish Quiz` / `See Result` CTA), and `PlayQuizFeedback`.
  - **`OutOfLives` (`View 11`):** Brick Red bordered Ivory card, 3 arched cracked hearts (`192/228/192 uPx`, center lifted `+18 uPx`, `0.12/0.36/0.60s` pop synced to `PlayOutOfLivesSequence`), `"Out of Lives"` + progress copy (`@0.94s`), `Try Again` & `Back to AR` (`@1.12/1.22s`).
  - **`Summary` (`View 12`):** Sand Wash card (`Chestnut` border), 3 arched stars (`192/228/192 uPx`, center lifted `+18 uPx`, `0.12/0.38/0.64s` synced to `PlayQuizStarSequence`), `132 uPx` (`displayScoreSize`) animated score roll (`1.16s`, `0.58s` cubic ease-out, `PlayScoreTick` + `PlayScoreLanding`, no `"pts"`), accuracy/time/lives meta, full-width Ivory `Best Score` card (`@1.42s`), `Try Again` & `Back to AR` (`@1.82s`), and **`2.35s`** delayed `TriggerQuizMasteryCelebration` on `100%` accuracy with full timer/audio cancellation on exit/retry/tab-switch.
- [ ] **D5.5 Overall Progress Screen (`View 13`):** `Assets/Scripts/PlantGrowth/UI/Screens/ProgressScreenView.cs` + `Screen_Progress.prefab` — Parchment canvas reserving `BottomTabBar` clearance, `"Overall Progress"` + `Celebrate` top bar, Sand Wash `HeroTrophyCard` with `UILiquidTrophy` + overall `%` + milestone count, 3 mastery pillar cards (`Conditions Collected X/6`, `Plant Parts Explored X/5`, `Quiz Mastery best/total`) with tinted icon badges, complete check circles, animated `UIMaskedFillBar`s, `SoftLocked`-at-0 reset links, and full-width `Reset All Progress` button (`SoftLocked` at `0%`, destructive `ConfirmDialogRequest` when `> 0%`).
- [ ] **D5.6 Modular Builder & 12-Layer Canvas Reassembly (`BuildPhase5QuizProgress.cs`):** Builds `Screen_Quiz.prefab` & `Screen_Progress.prefab`, reassembles `PlantARHudCanvas.prefab` in exact **12-layer** `SafeArea` z-order (`ScanOverlay → HotspotLayer → ActiveARHud → PartsSheet → ConditionsSheet → Gallery → Quiz → Progress → BottomTabBar → Comparison → Help → ToastOverlay`) preserving all Phase 2–4 runtime bindings, and re-wires [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) (startup: `ScanOverlay` only).
- [ ] **D5.7 Automated Phase 5 Verification Gate Passed:** Running `PlantGrowth → UI → Phase 5 - Build and Verify Gate` logs `[Phase5 Gate] PASS` with **0** Console errors, asserts containment, raycast clickability, `BottomTabBar` visibility parity across all 5 Quiz states & Progress, `HardDisabled` answered tiles, `SoftLocked` 0% reset controls, `ConfirmRequested` on exit/reset, `CelebrationRequested` on `Celebrate`, and exports **8** verified `1280×2772` PNGs in `Tools/VerificationCaptures/`.
- [ ] **D5.8 Live Play Mode Smoke Test:** All interactive Quiz, Feedback Drawer, `2.35s` Mastery Celebration, Out-of-Lives, Review, Exit Confirm, Progress Liquid Trophy, Celebrate, and pillar/full Reset flows verified live in Play Mode.

> [!IMPORTANT]
> **Baked-Color vs. Monochrome Icon Rule:** Always keep `Color.white` on baked multi-color icons (`iconQuizHero`, `iconTrophyHero`, `iconStarEarned`, `iconStarEmpty`, `iconHeartBroken`, `iconCheckFilled`, `iconCloseFilled`). Only tint monochrome icons (`iconHeartFull`, `iconHeartEmpty`, `iconQuiz`, `iconClock`, `iconPlay`, `iconBack`, `iconReset`, `iconLeaf`, `iconSparkles`, `iconTrophy`, `iconCheck`, `iconGallery`, `iconHotspot`, `iconTrash`).

---

## Step 5.1 — Extend `PlantARHudCoordinator.cs` with `HasCelebrationListener`

Open [PlantARHudCoordinator.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/PlantGrowth/UI/Core/PlantARHudCoordinator.cs) and add this one-line property directly after line 68 (`public bool HasConfirmDialogListener => ConfirmRequested != null;`):

```csharp
        public bool HasCelebrationListener => CelebrationRequested != null;
```

> [!TIP]
> Just like Phase 4's `HasConfirmDialogListener`, this lets `ProgressScreenView` and `QuizScreenView` fall back to a friendly toast in Phase 5 Play Mode before Phase 6 mounts `CelebrationModalView`, then automatically display the full elastic sunburst Celebration modal once Phase 6 subscribes to `CelebrationRequested`.

---

## Step 5.2 — Extend `UIKitBuilder.cs` with `CreateMaskedFillBar`

Open [UIKitBuilder.cs](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scripts/Editor/PlantGrowthUI/Builders/UIKitBuilder.cs) and paste this helper method directly above `AttachScaled(...)`:

```csharp
    /// <summary>
    /// Creates a rounded horizontal fill bar clipped by a UI Mask (so low percentages never pinch)
    /// with an optional inner top highlight stripe (e.g., Caramel #D99B66 on the Quiz Chestnut bar).
    /// </summary>
    public static UIMaskedFillBar CreateMaskedFillBar(
        string name, Transform parent, UITheme theme, float heightPx,
        Color trackColor, Color fillColor, Color? highlightColor = null, float highlightHeightPx = 14f)
    {
        GameObject trackObj = CreateChild(name, parent, typeof(Image), typeof(Mask), typeof(LayoutElement), typeof(UIMaskedFillBar));
        var le = trackObj.GetComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = heightPx;
        le.flexibleWidth = 1f;

        var trackImg = trackObj.GetComponent<Image>();
        trackImg.sprite = theme.barTrackSprite;
        trackImg.type = Image.Type.Sliced;
        trackImg.pixelsPerUnitMultiplier = Mathf.Clamp(2.2f * (32f / Mathf.Max(12f, heightPx)), 0.75f, 3.0f);
        trackImg.color = trackColor;
        trackImg.raycastTarget = false;

        var mask = trackObj.GetComponent<Mask>();
        mask.showMaskGraphic = true;

        GameObject fillObj = CreateChild("Fill", trackObj.transform, typeof(Image));
        var fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = new Vector2(0.5f, 1f);
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        var fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = theme.barFillSprite;
        fillImg.type = Image.Type.Sliced;
        fillImg.pixelsPerUnitMultiplier = trackImg.pixelsPerUnitMultiplier;
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;

        if (highlightColor.HasValue)
        {
            GameObject stripeObj = CreateChild("HighlightStripe", fillObj.transform, typeof(Image));
            var sRect = stripeObj.GetComponent<RectTransform>();
            sRect.anchorMin = new Vector2(0f, 1f);
            sRect.anchorMax = new Vector2(1f, 1f);
            sRect.pivot = new Vector2(0.5f, 1f);
            sRect.offsetMin = new Vector2(16f, -(highlightHeightPx + 8f));
            sRect.offsetMax = new Vector2(-16f, -8f);

            var sImg = stripeObj.GetComponent<Image>();
            sImg.sprite = theme.pillSprite;
            sImg.type = Image.Type.Sliced;
            sImg.pixelsPerUnitMultiplier = 6f;
            sImg.color = highlightColor.Value;
            sImg.raycastTarget = false;
        }

        var bar = trackObj.GetComponent<UIMaskedFillBar>();
        bar.Wire(trackImg, fillImg, fillRect);
        return bar;
    }
```

---

## Step 5.3 — Create `UILiquidTrophy.cs` (Dual Counter-Scrolling Waves)

Create `Assets/Scripts/PlantGrowth/UI/Core/UILiquidTrophy.cs` and paste the complete script:

```csharp
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Animated golden liquid trophy (View 13) matching renderProgressTrophy in UI_DESIGN_SPEC.md.
    /// Uses theme.iconTrophyLiquidMask as the vessel Mask, dual counter-scrolling tileable wave RawImages
    /// (2.6s front, 3.8s reverse back), a 0.72s ease-out cubic vertical liquid rise, and an anti-aliased
    /// procedural 80×80-aligned frame overlay (handles, vessel outline, specular streak).
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class UILiquidTrophy : MonoBehaviour
    {
        private const int WaveTexSize = 256;
        private const int OverlayTexSize = 256;
        private const float FrontPeriodSec = 2.6f;
        private const float BackPeriodSec = 3.8f;
        private const float RiseDurationSec = 0.72f;
        private const float EmptyFillY = 70f;
        private const float FullFillY = 7f;
        private const float WaveCrestOffsetSvg = 4f;

        [SerializeField] private Image vesselMaskImage;
        [SerializeField] private RectTransform liquidRiseRect;
        [SerializeField] private RawImage waveBackImage;
        [SerializeField] private RawImage waveFrontImage;
        [SerializeField] private RawImage frameOverlayImage;
        [SerializeField] private float vesselSizePx = 272f;

        private Texture2D waveBackTex;
        private Texture2D waveFrontTex;
        private Texture2D overlayTex;

        private float currentProgress01;
        private float currentFillY = EmptyFillY;
        private float frontUvX;
        private float backUvX;
        private Coroutine riseRoutine;

        public float CurrentProgress01 => currentProgress01;

        public void Wire(
            Image maskImg,
            RectTransform riseRect,
            RawImage backWave,
            RawImage frontWave,
            RawImage overlayImg,
            float sizePx = 272f)
        {
            vesselMaskImage = maskImg;
            liquidRiseRect = riseRect;
            waveBackImage = backWave;
            waveFrontImage = frontWave;
            frameOverlayImage = overlayImg;
            vesselSizePx = Mathf.Max(64f, sizePx);

            EnsureTextures();
            ApplyFillY(ComputeFillY(currentProgress01));
        }

        private void OnEnable()
        {
            EnsureTextures();
            ApplyFillY(currentFillY);
        }

        private void OnDestroy()
        {
            ReleaseTexture(ref waveBackTex);
            ReleaseTexture(ref waveFrontTex);
            ReleaseTexture(ref overlayTex);
        }

        private void Update()
        {
            EnsureTextures();

            float dt = Application.isPlaying ? Time.unscaledDeltaTime : 0f;
            if (dt > 0f)
            {
                // Front drifts left→right (+u), Back counter-scrolls right→left (-u)
                frontUvX = Mathf.Repeat(frontUvX + dt / FrontPeriodSec, 1f);
                backUvX = Mathf.Repeat(backUvX - dt / BackPeriodSec, 1f);
            }

            if (waveFrontImage != null)
                waveFrontImage.uvRect = new Rect(frontUvX, 0f, 1.35f, 1f);
            if (waveBackImage != null)
                waveBackImage.uvRect = new Rect(backUvX, 0f, 1.35f, 1f);
        }

        public void SetProgress(float normalized, bool animateRise)
        {
            EnsureTextures();
            currentProgress01 = Mathf.Clamp01(normalized);
            float targetY = ComputeFillY(currentProgress01);

            if (riseRoutine != null)
            {
                StopCoroutine(riseRoutine);
                riseRoutine = null;
            }

            if (animateRise && Application.isPlaying && isActiveAndEnabled)
            {
                riseRoutine = StartCoroutine(RiseRoutine(68f, targetY, RiseDurationSec));
            }
            else
            {
                ApplyFillY(targetY);
            }
        }

        public void CancelAnimation()
        {
            if (riseRoutine != null)
            {
                StopCoroutine(riseRoutine);
                riseRoutine = null;
            }
            ApplyFillY(ComputeFillY(currentProgress01));
        }

        private static float ComputeFillY(float progress01)
        {
            float pct = Mathf.Clamp01(progress01) * 100f;
            if (pct <= 0.01f) return EmptyFillY;
            if (pct >= 99.99f) return FullFillY;
            return 66f - (pct / 100f) * 54f;
        }

        private void ApplyFillY(float svgFillY)
        {
            currentFillY = svgFillY;
            if (liquidRiseRect == null)
                return;

            // Align SVG crest coordinate (y = svgFillY) inside top-anchored liquidRiseRect over the 80×80 viewBox.
            float pxPerSvgUnit = vesselSizePx / 80f;
            float offsetPx = -(svgFillY - WaveCrestOffsetSvg) * pxPerSvgUnit;
            liquidRiseRect.anchoredPosition = new Vector2(0f, offsetPx);
        }

        private IEnumerator RiseRoutine(float startSvgY, float targetSvgY, float duration)
        {
            ApplyFillY(startSvgY);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - u, 3f); // ease-out cubic
                ApplyFillY(Mathf.Lerp(startSvgY, targetSvgY, eased));
                yield return null;
            }
            ApplyFillY(targetSvgY);
            riseRoutine = null;
        }

        private void EnsureTextures()
        {
            if (waveBackTex == null)
                waveBackTex = BuildWaveTexture(
                    "TrophyWaveBack",
                    new Color32(217, 143, 0, 255),   // #D98F00
                    meniscusColor: new Color32(0, 0, 0, 0),
                    includeMeniscus: false,
                    includeBubbles: false,
                    phaseRad: 1.4f,
                    crestTopY: 0.90f,
                    amplitude: 0.032f);

            if (waveFrontTex == null)
                waveFrontTex = BuildWaveTexture(
                    "TrophyWaveFront",
                    new Color32(242, 183, 5, 255),   // #F2B705
                    meniscusColor: new Color32(255, 224, 130, 255), // #FFE082
                    includeMeniscus: true,
                    includeBubbles: true,
                    phaseRad: 0f,
                    crestTopY: 0.89f,
                    amplitude: 0.034f);

            if (overlayTex == null)
                overlayTex = BuildFrameOverlayTexture();

            if (waveBackImage != null && waveBackImage.texture != waveBackTex)
                waveBackImage.texture = waveBackTex;
            if (waveFrontImage != null && waveFrontImage.texture != waveFrontTex)
                waveFrontImage.texture = waveFrontTex;
            if (frameOverlayImage != null && frameOverlayImage.texture != overlayTex)
                frameOverlayImage.texture = overlayTex;
        }

        private static Texture2D BuildWaveTexture(
            string texName,
            Color32 fillColor,
            Color32 meniscusColor,
            bool includeMeniscus,
            bool includeBubbles,
            float phaseRad,
            float crestTopY,
            float amplitude)
        {
            var tex = new Texture2D(WaveTexSize, WaveTexSize, TextureFormat.RGBA32, false)
            {
                name = texName,
                hideFlags = HideFlags.HideAndDontSave,
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[WaveTexSize * WaveTexSize];
            Color32 bubbleCol = new(255, 246, 209, 217); // #FFF6D1 @ 85%
            Vector3[] bubbles = includeBubbles
                ? new[]
                {
                    new Vector3(0.28f, 0.72f, 0.022f),
                    new Vector3(0.56f, 0.66f, 0.016f),
                    new Vector3(0.80f, 0.71f, 0.020f)
                }
                : System.Array.Empty<Vector3>();

            for (int y = 0; y < WaveTexSize; y++)
            {
                float v = (y + 0.5f) / WaveTexSize;
                for (int x = 0; x < WaveTexSize; x++)
                {
                    float u = (x + 0.5f) / WaveTexSize;
                    float crestV = crestTopY + Mathf.Sin(u * Mathf.PI * 4f + phaseRad) * amplitude;
                    float distBelow = crestV - v;

                    float alpha = Mathf.Clamp01((distBelow * WaveTexSize + 0.5f) / 1.5f);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * WaveTexSize + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color c = fillColor;
                    if (includeMeniscus)
                    {
                        float meniscusBand = 5.5f / WaveTexSize;
                        if (distBelow >= 0f && distBelow <= meniscusBand)
                        {
                            float mt = 1f - Mathf.Clamp01(Mathf.Abs(distBelow - meniscusBand * 0.45f) / (meniscusBand * 0.65f));
                            c = Color.Lerp(c, meniscusColor, mt);
                        }
                    }

                    if (includeBubbles)
                    {
                        for (int b = 0; b < bubbles.Length; b++)
                        {
                            float dx = u - bubbles[b].x;
                            float dy = v - bubbles[b].y;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            float bAlpha = Mathf.Clamp01((bubbles[b].z - d) * WaveTexSize + 0.5f);
                            if (bAlpha > 0f)
                                c = Color.Lerp(c, bubbleCol, bAlpha * (bubbleCol.a / 255f));
                        }
                    }

                    c.a = alpha;
                    pixels[y * WaveTexSize + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>
        /// Renders the 80×80 SVG vessel handles (#8F4F20), outline (#683714), and glossy highlight (#FFFDF9 @ 0.72)
        /// into an anti-aliased RGBA texture aligned pixel-for-pixel over Icon_TrophyLiquidMask.
        /// </summary>
        private static Texture2D BuildFrameOverlayTexture()
        {
            var tex = new Texture2D(OverlayTexSize, OverlayTexSize, TextureFormat.RGBA32, false)
            {
                name = "TrophyFrameOverlay",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color[OverlayTexSize * OverlayTexSize];
            Color handleCol = new Color32(143, 79, 32, 255);    // #8F4F20
            Color strokeCol = new Color32(104, 55, 20, 255);    // #683714
            Color specCol = new Color32(255, 253, 249, 184);    // #FFFDF9 @ 0.72

            // Exact polylines matching the SVG 80×80 viewBox paths from export_preview_icons.py / UI_DESIGN_SPEC.
            Vector2[] leftHandle = BuildLeftHandle();
            Vector2[] rightHandle = MirrorX(leftHandle, 80f);
            Vector2[] vessel = BuildVesselOutline();
            Vector2[] specular = BuildSpecularHighlight();

            float aaWidth = 80f / OverlayTexSize * 1.15f;

            for (int py = 0; py < OverlayTexSize; py++)
            {
                // Flip Y so SVG y=0 sits at the top edge of the texture.
                float sy = (1f - (py + 0.5f) / OverlayTexSize) * 80f;
                for (int px = 0; px < OverlayTexSize; px++)
                {
                    float sx = (px + 0.5f) / OverlayTexSize * 80f;
                    var p = new Vector2(sx, sy);

                    Color outCol = Color.clear;

                    // 1. Handles (stroke 4.0)
                    float dHandle = Mathf.Min(DistToPolyline(p, leftHandle, false), DistToPolyline(p, rightHandle, false));
                    float aHandle = Mathf.Clamp01((2.0f - dHandle) / aaWidth + 0.5f);
                    outCol = BlendOver(outCol, new Color(handleCol.r, handleCol.g, handleCol.b, aHandle));

                    // 2. Vessel outline (stroke 3.2)
                    float dVessel = DistToPolyline(p, vessel, true);
                    float aVessel = Mathf.Clamp01((1.6f - dVessel) / aaWidth + 0.5f);
                    outCol = BlendOver(outCol, new Color(strokeCol.r, strokeCol.g, strokeCol.b, aVessel));

                    // 3. Inner glossy specular streak (stroke 2.6, 0.72 alpha)
                    float dSpec = DistToPolyline(p, specular, false);
                    float aSpec = Mathf.Clamp01((1.3f - dSpec) / aaWidth + 0.5f) * specCol.a;
                    outCol = BlendOver(outCol, new Color(specCol.r, specCol.g, specCol.b, aSpec));

                    pixels[py * OverlayTexSize + px] = outCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Vector2[] BuildLeftHandle()
        {
            var pts = new System.Collections.Generic.List<Vector2>(20)
            {
                new(18f, 15f),
                new(11f, 15f)
            };
            AddCubic(pts, new Vector2(11f, 15f), new Vector2(8.5f, 15f), new Vector2(7f, 17f), new Vector2(7f, 19.5f), 6);
            pts.Add(new Vector2(7f, 26.5f));
            AddCubic(pts, new Vector2(7f, 26.5f), new Vector2(7f, 31.5f), new Vector2(11.5f, 34.5f), new Vector2(18f, 34.5f), 8);
            return pts.ToArray();
        }

        private static Vector2[] BuildVesselOutline()
        {
            var pts = new System.Collections.Generic.List<Vector2>(48)
            {
                new(18f, 10f),
                new(62f, 10f),
                new(62f, 27f)
            };
            AddCubic(pts, new Vector2(62f, 27f), new Vector2(62f, 39f), new Vector2(51f, 45f), new Vector2(45f, 47f), 10);
            pts.Add(new Vector2(45f, 56f));
            pts.Add(new Vector2(55f, 61f));
            AddCubic(pts, new Vector2(55f, 61f), new Vector2(56.5f, 61.8f), new Vector2(57f, 63f), new Vector2(57f, 64.5f), 4);
            pts.Add(new Vector2(57f, 67f));
            pts.Add(new Vector2(23f, 67f));
            pts.Add(new Vector2(23f, 64.5f));
            AddCubic(pts, new Vector2(23f, 64.5f), new Vector2(23f, 63f), new Vector2(23.5f, 61.8f), new Vector2(25f, 61f), 4);
            pts.Add(new Vector2(35f, 56f));
            pts.Add(new Vector2(35f, 47f));
            AddCubic(pts, new Vector2(35f, 47f), new Vector2(29f, 45f), new Vector2(18f, 39f), new Vector2(18f, 27f), 10);
            return pts.ToArray();
        }

        private static Vector2[] BuildSpecularHighlight()
        {
            var pts = new System.Collections.Generic.List<Vector2>(12)
            {
                new(23f, 15f),
                new(23f, 26.5f)
            };
            AddCubic(pts, new Vector2(23f, 26.5f), new Vector2(23f, 32.5f), new Vector2(26f, 37f), new Vector2(30f, 40f), 8);
            return pts.ToArray();
        }

        private static void AddCubic(System.Collections.Generic.List<Vector2> dst, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int steps)
        {
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                dst.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
            }
        }

        private static Vector2[] MirrorX(Vector2[] src, float width)
        {
            var dst = new Vector2[src.Length];
            for (int i = 0; i < src.Length; i++)
                dst[i] = new Vector2(width - src[i].x, src[i].y);
            return dst;
        }

        private static float DistToPolyline(Vector2 p, Vector2[] pts, bool closed)
        {
            float best = float.MaxValue;
            int count = closed ? pts.Length : pts.Length - 1;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % pts.Length];
                Vector2 ab = b - a;
                float denom = Vector2.Dot(ab, ab);
                float t = denom > 0.00001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / denom) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) best = d;
            }
            return best;
        }

        private static Color BlendOver(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0.0001f) return Color.clear;
            return new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / a,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / a,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / a,
                a);
        }

        private static void ReleaseTexture(ref Texture2D tex)
        {
            if (tex == null) return;
            if (Application.isPlaying)
                Destroy(tex);
            else
                DestroyImmediate(tex);
            tex = null;
        }
    }
}
```

---

## Step 5.4 — Create `QuizScreenView.cs` (`Views 8–12`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/QuizScreenView.cs` and paste the complete script:

```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full 5-state Quiz flow (Views 8–12) under one persistent "Mung Bean Quiz" Parchment header:
    /// Confirm, Review, Playing (2×2 sticker tiles + slide-up Feedback Drawer), OutOfLives, and Summary.
    /// Automatically hides BottomTabBar strictly while QuizStage == Playing and cancels all timers/audio cleanly.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class QuizScreenView : MonoBehaviour
    {
        public const int MaxLives = 3;
        public const float MasteryCelebrationDelaySec = 2.35f;
        public const float ScoreRollDelaySec = 1.16f;
        public const float ScoreRollDurationSec = 0.58f;

        [Serializable]
        private sealed class QuizQuestionBank
        {
            public string title;
            public QuizQuestionItem[] questions;
        }

        [Serializable]
        private sealed class QuizQuestionItem
        {
            public string question;
            public string[] options;
            public int answer;
            public string explanation;
        }

        private sealed class PreparedQuestion
        {
            public string question;
            public string[] options;
            public int correctIndex;
            public string explanation;
        }

        [Serializable]
        public sealed class OptionTileRefs
        {
            public RectTransform revealWrap;
            public CanvasGroup revealGroup;
            public UIButtonVisual buttonVisual;
            public Image fillImage;
            public Image borderImage;
            public Image lipImage;
            public TMP_Text label;
        }

        [Serializable]
        public sealed class FeedbackDrawerRefs
        {
            public GameObject root;
            public RectTransform rect;
            public CanvasGroup group;
            public Image background;
            public Image topBorder;
            public Image icon;
            public TMP_Text titleLabel;
            public Image inlineHeartIcon;
            public TMP_Text explanationLabel;
            public UIButtonVisual nextButton;
        }

        [Serializable]
        public sealed class HeroBadgeSlotRefs
        {
            public RectTransform rect;
            public CanvasGroup group;
            public Image image;
        }

        [Header("Core & Unified Header")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private BottomTabBarView bottomTabBar;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text headerTitleLabel;

        [Header("Stage 1: Confirm (View 8)")]
        [SerializeField] private GameObject confirmRoot;
        [SerializeField] private RectTransform confirmHeroRect;
        [SerializeField] private CanvasGroup confirmHeroGroup;
        [SerializeField] private RectTransform confirmCopyRect;
        [SerializeField] private CanvasGroup confirmCopyGroup;
        [SerializeField] private TMP_Text confirmTitleLabel;
        [SerializeField] private TMP_Text confirmSubtitleLabel;
        [SerializeField] private RectTransform[] confirmChipRects;
        [SerializeField] private CanvasGroup[] confirmChipGroups;
        [SerializeField] private TMP_Text[] confirmChipLabels;
        [SerializeField] private UIButtonVisual startButton;
        [SerializeField] private RectTransform startWrapRect;
        [SerializeField] private CanvasGroup startWrapGroup;
        [SerializeField] private UIButtonVisual notNowButton;
        [SerializeField] private RectTransform notNowWrapRect;
        [SerializeField] private CanvasGroup notNowWrapGroup;

        [Header("Stage 2: Review (View 9)")]
        [SerializeField] private GameObject reviewRoot;
        [SerializeField] private RectTransform reviewHeroRect;
        [SerializeField] private CanvasGroup reviewHeroGroup;
        [SerializeField] private RectTransform reviewCopyRect;
        [SerializeField] private CanvasGroup reviewCopyGroup;
        [SerializeField] private TMP_Text reviewTitleLabel;
        [SerializeField] private TMP_Text reviewSubtitleLabel;
        [SerializeField] private RectTransform lastAttemptCardRect;
        [SerializeField] private CanvasGroup lastAttemptCardGroup;
        [SerializeField] private TMP_Text lastAttemptHeaderLabel;
        [SerializeField] private TMP_Text lastAttemptScoreLabel;
        [SerializeField] private TMP_Text lastAttemptAccuracyLabel;
        [SerializeField] private TMP_Text lastAttemptTimeLabel;
        [SerializeField] private RectTransform bestScoreCardRect;
        [SerializeField] private CanvasGroup bestScoreCardGroup;
        [SerializeField] private TMP_Text bestScoreHeaderLabel;
        [SerializeField] private TMP_Text bestScoreValueLabel;
        [SerializeField] private TMP_Text bestScoreSubLabel;
        [SerializeField] private UIButtonVisual reviewTryAgainButton;
        [SerializeField] private RectTransform reviewTryWrapRect;
        [SerializeField] private CanvasGroup reviewTryWrapGroup;
        [SerializeField] private UIButtonVisual reviewBackButton;
        [SerializeField] private RectTransform reviewBackWrapRect;
        [SerializeField] private CanvasGroup reviewBackWrapGroup;

        [Header("Stage 3: Playing (View 10)")]
        [SerializeField] private GameObject playingRoot;
        [SerializeField] private ScrollRect playingScroll;
        [SerializeField] private RectTransform playingContent;
        [SerializeField] private UIButtonVisual exitButton;
        [SerializeField] private UIMaskedFillBar progressBar;
        [SerializeField] private Image[] lifeHearts = new Image[MaxLives];
        [SerializeField] private RectTransform questionContentRect;
        [SerializeField] private CanvasGroup questionContentGroup;
        [SerializeField] private TMP_Text questionLabel;
        [SerializeField] private OptionTileRefs[] optionTiles = new OptionTileRefs[4];
        [SerializeField] private FeedbackDrawerRefs feedbackDrawer;

        [Header("Stage 4: Out of Lives (View 11)")]
        [SerializeField] private GameObject outOfLivesRoot;
        [SerializeField] private HeroBadgeSlotRefs[] crackedHearts = new HeroBadgeSlotRefs[MaxLives];
        [SerializeField] private RectTransform outCopyRect;
        [SerializeField] private CanvasGroup outCopyGroup;
        [SerializeField] private TMP_Text outTitleLabel;
        [SerializeField] private TMP_Text outBodyLabel;
        [SerializeField] private UIButtonVisual outTryAgainButton;
        [SerializeField] private RectTransform outTryWrapRect;
        [SerializeField] private CanvasGroup outTryWrapGroup;
        [SerializeField] private UIButtonVisual outBackButton;
        [SerializeField] private RectTransform outBackWrapRect;
        [SerializeField] private CanvasGroup outBackWrapGroup;

        [Header("Stage 5: Summary (View 12)")]
        [SerializeField] private GameObject summaryRoot;
        [SerializeField] private HeroBadgeSlotRefs[] summaryStars = new HeroBadgeSlotRefs[MaxLives];
        [SerializeField] private RectTransform summaryRevealRect;
        [SerializeField] private CanvasGroup summaryRevealGroup;
        [SerializeField] private TMP_Text summaryScoreLabel;
        [SerializeField] private TMP_Text summaryAccuracyLabel;
        [SerializeField] private TMP_Text summaryTimeLabel;
        [SerializeField] private TMP_Text summaryLivesLabel;
        [SerializeField] private RectTransform summaryBestCardRect;
        [SerializeField] private CanvasGroup summaryBestCardGroup;
        [SerializeField] private TMP_Text summaryBestHeaderLabel;
        [SerializeField] private TMP_Text summaryBestValueLabel;
        [SerializeField] private RectTransform summaryActionsRect;
        [SerializeField] private CanvasGroup summaryActionsGroup;
        [SerializeField] private UIButtonVisual summaryTryAgainButton;
        [SerializeField] private UIButtonVisual summaryBackButton;

        private readonly List<PreparedQuestion> sessionQuestions = new(12);
        private readonly List<Coroutine> activeCoroutines = new(24);
        private Coroutine masteryCelebrationRoutine;
        private Coroutine scoreRollRoutine;

        private bool wasOpen;
        private QuizStage currentStage = QuizStage.Confirm;
        private int questionIndex;
        private int livesRemaining = MaxLives;
        private int correctCount;
        private int selectedOptionIndex = -1;
        private float sessionStartUnscaledTime;
        private int lastElapsedSeconds;
        private int lastScore;
        private int lastStars;

        private static QuizQuestionItem[] cachedRawQuestions;

        public QuizStage CurrentStage => currentStage;
        public bool IsAnswered => selectedOptionIndex >= 0;
        public int TotalQuestions => sessionQuestions.Count > 0 ? sessionQuestions.Count : GetTotalQuestionCount();
        public int CurrentQuestionCorrectIndex =>
            questionIndex >= 0 && questionIndex < sessionQuestions.Count ? sessionQuestions[questionIndex].correctIndex : 0;

        public Button StartButton => startButton != null ? startButton.Button : null;
        public Button NotNowButton => notNowButton != null ? notNowButton.Button : null;
        public Button ReviewTryAgainButton => reviewTryAgainButton != null ? reviewTryAgainButton.Button : null;
        public Button ReviewBackButton => reviewBackButton != null ? reviewBackButton.Button : null;
        public Button ExitButton => exitButton != null ? exitButton.Button : null;
        public Button FeedbackNextButton => feedbackDrawer != null && feedbackDrawer.nextButton != null ? feedbackDrawer.nextButton.Button : null;
        public Button OutOfLivesTryAgainButton => outTryAgainButton != null ? outTryAgainButton.Button : null;
        public Button OutOfLivesBackButton => outBackButton != null ? outBackButton.Button : null;
        public Button SummaryTryAgainButton => summaryTryAgainButton != null ? summaryTryAgainButton.Button : null;
        public Button SummaryBackButton => summaryBackButton != null ? summaryBackButton.Button : null;
        public RectTransform PlayingContentRect => playingContent;

        public Button[] OptionButtons
        {
            get
            {
                var btns = new Button[optionTiles != null ? optionTiles.Length : 0];
                for (int i = 0; i < btns.Length; i++)
                    btns[i] = optionTiles[i]?.buttonVisual != null ? optionTiles[i].buttonVisual.Button : null;
                return btns;
            }
        }

        public static int GetTotalQuestionCount()
        {
            QuizQuestionItem[] raw = LoadRawQuestions();
            return raw != null && raw.Length > 0 ? raw.Length : 4;
        }

        public void WireCore(PlantARHudCoordinator hudCoordinator, BottomTabBarView tabBar, GameObject visualRoot, TMP_Text headerTitle)
        {
            coordinator = hudCoordinator;
            bottomTabBar = tabBar;
            root = visualRoot;
            headerTitleLabel = headerTitle;
        }

        public void BindRuntimeServices(PlantARHudCoordinator hudCoordinator, BottomTabBarView tabBar)
        {
            coordinator = hudCoordinator;
            bottomTabBar = tabBar;
        }

        public void WireConfirmStage(
            GameObject stageRoot,
            RectTransform heroRect, CanvasGroup heroGroup,
            RectTransform copyRect, CanvasGroup copyGroup, TMP_Text title, TMP_Text subtitle,
            RectTransform[] chipRects, CanvasGroup[] chipGroups, TMP_Text[] chipLabels,
            UIButtonVisual startBtn, RectTransform startWrap, CanvasGroup startGroup,
            UIButtonVisual notNowBtn, RectTransform notNowWrap, CanvasGroup notNowGroup)
        {
            confirmRoot = stageRoot;
            confirmHeroRect = heroRect;
            confirmHeroGroup = heroGroup;
            confirmCopyRect = copyRect;
            confirmCopyGroup = copyGroup;
            confirmTitleLabel = title;
            confirmSubtitleLabel = subtitle;
            confirmChipRects = chipRects;
            confirmChipGroups = chipGroups;
            confirmChipLabels = chipLabels;
            startButton = startBtn;
            startWrapRect = startWrap;
            startWrapGroup = startGroup;
            notNowButton = notNowBtn;
            notNowWrapRect = notNowWrap;
            notNowWrapGroup = notNowGroup;
        }

        public void WireReviewStage(
            GameObject stageRoot,
            RectTransform heroRect, CanvasGroup heroGroup,
            RectTransform copyRect, CanvasGroup copyGroup, TMP_Text title, TMP_Text subtitle,
            RectTransform lastRect, CanvasGroup lastGroup, TMP_Text lastHdr, TMP_Text lastScoreLbl, TMP_Text lastAcc, TMP_Text lastTime,
            RectTransform bestRect, CanvasGroup bestGroup, TMP_Text bestHdr, TMP_Text bestVal, TMP_Text bestSub,
            UIButtonVisual tryBtn, RectTransform tryWrap, CanvasGroup tryGroup,
            UIButtonVisual backBtn, RectTransform backWrap, CanvasGroup backGroup)
        {
            reviewRoot = stageRoot;
            reviewHeroRect = heroRect;
            reviewHeroGroup = heroGroup;
            reviewCopyRect = copyRect;
            reviewCopyGroup = copyGroup;
            reviewTitleLabel = title;
            reviewSubtitleLabel = subtitle;
            lastAttemptCardRect = lastRect;
            lastAttemptCardGroup = lastGroup;
            lastAttemptHeaderLabel = lastHdr;
            lastAttemptScoreLabel = lastScoreLbl;
            lastAttemptAccuracyLabel = lastAcc;
            lastAttemptTimeLabel = lastTime;
            bestScoreCardRect = bestRect;
            bestScoreCardGroup = bestGroup;
            bestScoreHeaderLabel = bestHdr;
            bestScoreValueLabel = bestVal;
            bestScoreSubLabel = bestSub;
            reviewTryAgainButton = tryBtn;
            reviewTryWrapRect = tryWrap;
            reviewTryWrapGroup = tryGroup;
            reviewBackButton = backBtn;
            reviewBackWrapRect = backWrap;
            reviewBackWrapGroup = backGroup;
        }

        public void WirePlayingStage(
            GameObject stageRoot, ScrollRect scroll, RectTransform content,
            UIButtonVisual exitBtn, UIMaskedFillBar bar, Image[] hearts,
            RectTransform qRect, CanvasGroup qGroup, TMP_Text qLabel,
            OptionTileRefs[] tiles, FeedbackDrawerRefs drawer)
        {
            playingRoot = stageRoot;
            playingScroll = scroll;
            playingContent = content;
            exitButton = exitBtn;
            progressBar = bar;
            lifeHearts = hearts;
            questionContentRect = qRect;
            questionContentGroup = qGroup;
            questionLabel = qLabel;
            optionTiles = tiles;
            feedbackDrawer = drawer;
        }

        public void WireOutOfLivesStage(
            GameObject stageRoot, HeroBadgeSlotRefs[] hearts,
            RectTransform copyRect, CanvasGroup copyGroup, TMP_Text title, TMP_Text body,
            UIButtonVisual tryBtn, RectTransform tryWrap, CanvasGroup tryGroup,
            UIButtonVisual backBtn, RectTransform backWrap, CanvasGroup backGroup)
        {
            outOfLivesRoot = stageRoot;
            crackedHearts = hearts;
            outCopyRect = copyRect;
            outCopyGroup = copyGroup;
            outTitleLabel = title;
            outBodyLabel = body;
            outTryAgainButton = tryBtn;
            outTryWrapRect = tryWrap;
            outTryWrapGroup = tryGroup;
            outBackButton = backBtn;
            outBackWrapRect = backWrap;
            outBackWrapGroup = backGroup;
        }

        public void WireSummaryStage(
            GameObject stageRoot, HeroBadgeSlotRefs[] stars,
            RectTransform revealRect, CanvasGroup revealGroup,
            TMP_Text scoreLbl, TMP_Text accLbl, TMP_Text timeLbl, TMP_Text livesLbl,
            RectTransform bestRect, CanvasGroup bestGroup, TMP_Text bestHdr, TMP_Text bestVal,
            RectTransform actionsRect, CanvasGroup actionsGroup,
            UIButtonVisual tryBtn, UIButtonVisual backBtn)
        {
            summaryRoot = stageRoot;
            summaryStars = stars;
            summaryRevealRect = revealRect;
            summaryRevealGroup = revealGroup;
            summaryScoreLabel = scoreLbl;
            summaryAccuracyLabel = accLbl;
            summaryTimeLabel = timeLbl;
            summaryLivesLabel = livesLbl;
            summaryBestCardRect = bestRect;
            summaryBestCardGroup = bestGroup;
            summaryBestHeaderLabel = bestHdr;
            summaryBestValueLabel = bestVal;
            summaryActionsRect = actionsRect;
            summaryActionsGroup = actionsGroup;
            summaryTryAgainButton = tryBtn;
            summaryBackButton = backBtn;
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            BindButtons(true);
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
            BindButtons(false);
            CancelAllChoreography();
            bottomTabBar?.SetHiddenForActiveQuiz(false);
            wasOpen = false;
        }

        private void BindButtons(bool add)
        {
            void Wire(Button b, UnityEngine.Events.UnityAction a)
            {
                if (b == null) return;
                b.onClick.RemoveListener(a);
                if (add) b.onClick.AddListener(a);
            }

            Wire(startButton?.Button, OnStartOrRetryClicked);
            Wire(notNowButton?.Button, OnBackToArClicked);
            Wire(reviewTryAgainButton?.Button, OnStartOrRetryClicked);
            Wire(reviewBackButton?.Button, OnBackToArClicked);
            Wire(exitButton?.Button, OnExitClicked);
            Wire(feedbackDrawer?.nextButton?.Button, OnFeedbackNextClicked);
            Wire(outTryAgainButton?.Button, OnStartOrRetryClicked);
            Wire(outBackButton?.Button, OnBackToArClicked);
            Wire(summaryTryAgainButton?.Button, OnStartOrRetryClicked);
            Wire(summaryBackButton?.Button, OnBackToArClicked);

            if (optionTiles != null)
            {
                for (int i = 0; i < optionTiles.Length; i++)
                {
                    Button btn = optionTiles[i]?.buttonVisual?.Button;
                    if (btn == null) continue;
                    btn.onClick.RemoveAllListeners();
                    if (add)
                    {
                        int idx = i;
                        btn.onClick.AddListener(() => OnOptionSelected(idx));
                    }
                }
            }
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.Quiz &&
                        snapshot.ActiveSheet == HudSheet.None &&
                        !snapshot.ShowBlockingSystemScrim;

            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.Crossfade : ScreenTransition.Instant);

            if (!open)
            {
                CancelAllChoreography();
                bottomTabBar?.SetHiddenForActiveQuiz(false);
                wasOpen = false;
                return;
            }

            if (headerTitleLabel != null && coordinator != null)
                headerTitleLabel.text = coordinator.Text.quiz.title;

            bool justOpened = !wasOpen;
            wasOpen = true;
            if (justOpened)
            {
                bool confirmedOnce = coordinator != null && coordinator.Progress != null && coordinator.Progress.QuizConfirmedOnce;
                EnterStage(confirmedOnce ? QuizStage.Review : QuizStage.Confirm, animate: true);
            }
            else
            {
                bottomTabBar?.SetHiddenForActiveQuiz(currentStage == QuizStage.Playing);
                if (currentStage == QuizStage.Review)
                    BindReviewStage();
            }
        }

        /// <summary>Deterministic helper for Verification Gate and Edit-Mode captures.</summary>
        public void EnterStageForVerification(QuizStage stage, bool answerCorrectly = false)
        {
            BuildSessionQuestions(shuffleOptions: false);
            if (stage == QuizStage.Playing)
            {
                questionIndex = 0;
                livesRemaining = MaxLives;
                correctCount = 0;
                selectedOptionIndex = -1;
                EnterStage(QuizStage.Playing, animate: false);
                if (answerCorrectly)
                {
                    int target = sessionQuestions[0].correctIndex;
                    OnOptionSelected(target, playAudioAndAnim: false);
                }
            }
            else if (stage == QuizStage.OutOfLives)
            {
                questionIndex = 2;
                livesRemaining = 0;
                EnterStage(QuizStage.OutOfLives, animate: false);
            }
            else if (stage == QuizStage.Summary)
            {
                int total = TotalQuestions;
                correctCount = total;
                livesRemaining = MaxLives;
                lastElapsedSeconds = 24;
                lastScore = ComputeScore(correctCount, livesRemaining, lastElapsedSeconds);
                lastStars = 3;
                EnterStage(QuizStage.Summary, animate: false);
            }
            else
            {
                EnterStage(stage, animate: false);
            }
        }

        private void EnterStage(QuizStage nextStage, bool animate)
        {
            CancelAllChoreography();
            currentStage = nextStage;

            if (confirmRoot != null) confirmRoot.SetActive(nextStage == QuizStage.Confirm);
            if (reviewRoot != null) reviewRoot.SetActive(nextStage == QuizStage.Review);
            if (playingRoot != null) playingRoot.SetActive(nextStage == QuizStage.Playing);
            if (outOfLivesRoot != null) outOfLivesRoot.SetActive(nextStage == QuizStage.OutOfLives);
            if (summaryRoot != null) summaryRoot.SetActive(nextStage == QuizStage.Summary);

            bottomTabBar?.SetHiddenForActiveQuiz(nextStage == QuizStage.Playing);

            switch (nextStage)
            {
                case QuizStage.Confirm:
                    BindConfirmStage();
                    if (animate) RunConfirmIntro(); else SnapConfirmRest();
                    break;
                case QuizStage.Review:
                    BindReviewStage();
                    if (animate) RunReviewIntro(); else SnapReviewRest();
                    break;
                case QuizStage.Playing:
                    BindPlayingQuestion();
                    if (animate) RunQuestionIntro(); else SnapQuestionRest();
                    break;
                case QuizStage.OutOfLives:
                    BindOutOfLivesStage();
                    if (animate)
                    {
                        coordinator?.Audio?.PlayOutOfLivesSequence();
                        RunOutOfLivesIntro();
                    }
                    else
                    {
                        SnapOutOfLivesRest();
                    }
                    break;
                case QuizStage.Summary:
                    BindSummaryStage(animate);
                    if (animate)
                    {
                        coordinator?.Audio?.PlayQuizStarSequence(lastStars);
                        RunSummaryIntro();
                    }
                    else
                    {
                        SnapSummaryRest();
                    }
                    break;
            }
        }

        private void OnStartOrRetryClicked()
        {
            coordinator?.Progress?.SetQuizConfirmedOnce(true);
            BuildSessionQuestions(shuffleOptions: true);
            questionIndex = 0;
            livesRemaining = MaxLives;
            correctCount = 0;
            selectedOptionIndex = -1;
            sessionStartUnscaledTime = Time.unscaledTime;
            EnterStage(QuizStage.Playing, animate: true);
        }

        private void OnBackToArClicked()
        {
            CancelAllChoreography();
            coordinator?.SetActiveTab(AppTab.ARLab);
        }

        private void OnExitClicked()
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            var request = new ConfirmDialogRequest
            {
                Title = q.exitTitle,
                Body = q.exitBody,
                ConfirmLabel = q.exitConfirm,
                CancelLabel = coordinator.Text.dialogs.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    CancelAllChoreography();
                    bool confirmedOnce = coordinator.Progress != null && coordinator.Progress.QuizConfirmedOnce;
                    EnterStage(confirmedOnce ? QuizStage.Review : QuizStage.Confirm, animate: true);
                }
            };

            if (coordinator.HasConfirmDialogListener)
                coordinator.RequestConfirmation(request);
            else
                request.OnConfirm?.Invoke();
        }

        private void OnOptionSelected(int optionIdx) => OnOptionSelected(optionIdx, playAudioAndAnim: true);

        private void OnOptionSelected(int optionIdx, bool playAudioAndAnim)
        {
            if (currentStage != QuizStage.Playing || selectedOptionIndex >= 0)
                return;
            if (questionIndex < 0 || questionIndex >= sessionQuestions.Count)
                return;

            PreparedQuestion q = sessionQuestions[questionIndex];
            selectedOptionIndex = optionIdx;
            bool isCorrect = optionIdx == q.correctIndex;

            if (isCorrect)
                correctCount++;
            else
                livesRemaining = Mathf.Max(0, livesRemaining - 1);

            ApplyAnsweredTileStates(q.correctIndex, optionIdx);
            UpdateHeartsAndProgressBar();
            BindFeedbackDrawer(isCorrect, q.explanation);

            if (playAudioAndAnim && Application.isPlaying && isActiveAndEnabled)
            {
                coordinator?.Audio?.PlayQuizFeedback(isCorrect);
                if (!isCorrect && optionIdx >= 0 && optionIdx < optionTiles.Length && optionTiles[optionIdx]?.buttonVisual != null)
                {
                    Coroutine shake = UITransitionHelper.ShakeHorizontal(
                        this, optionTiles[optionIdx].buttonVisual.transform as RectTransform, 22f, 0.38f);
                    if (shake != null) activeCoroutines.Add(shake);
                }
                if (feedbackDrawer?.rect != null && feedbackDrawer.group != null)
                {
                    float h = Mathf.Max(420f, feedbackDrawer.rect.rect.height);
                    Coroutine pop = StartCoroutine(FeedbackDrawerPopUpRoutine(feedbackDrawer.rect, feedbackDrawer.group, h, 0.32f));
                    activeCoroutines.Add(pop);
                }
            }
            else if (feedbackDrawer?.rect != null && feedbackDrawer.group != null)
            {
                feedbackDrawer.root?.SetActive(true);
                feedbackDrawer.group.alpha = 1f;
                feedbackDrawer.rect.anchoredPosition = Vector2.zero;
            }
        }

        private void OnFeedbackNextClicked()
        {
            if (currentStage != QuizStage.Playing || selectedOptionIndex < 0)
                return;

            if (livesRemaining <= 0)
            {
                coordinator?.Progress?.RecordQuizOutOfLives(correctCount);
                EnterStage(QuizStage.OutOfLives, animate: true);
                return;
            }

            if (questionIndex < sessionQuestions.Count - 1)
            {
                questionIndex++;
                selectedOptionIndex = -1;
                EnterStage(QuizStage.Playing, animate: true);
                return;
            }

            int total = sessionQuestions.Count;
            lastElapsedSeconds = Mathf.Max(4, Mathf.RoundToInt(Time.unscaledTime - sessionStartUnscaledTime));
            lastScore = ComputeScore(correctCount, livesRemaining, lastElapsedSeconds);
            lastStars = ComputeStars(correctCount, total, livesRemaining);
            bool mastery = correctCount >= total && total > 0;

            coordinator?.Progress?.RecordQuizCompletion(lastScore, correctCount, total, lastElapsedSeconds, lastStars, mastery);
            EnterStage(QuizStage.Summary, animate: true);
        }

        private void BindConfirmStage()
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            if (confirmTitleLabel != null) confirmTitleLabel.text = q.confirmTitle;
            if (confirmSubtitleLabel != null) confirmSubtitleLabel.text = q.confirmSubtitle;
            if (confirmChipLabels != null && confirmChipLabels.Length >= 3)
            {
                confirmChipLabels[0].text = UITextCatalog.SafeFormat(q.livesChipFormat, MaxLives);
                confirmChipLabels[1].text = UITextCatalog.SafeFormat(q.questionsChipFormat, GetTotalQuestionCount());
                confirmChipLabels[2].text = q.timedChip;
            }
            if (startButton != null) startButton.SetLabel(q.startQuiz.ToUpperInvariant());
            if (notNowButton != null) notNowButton.SetLabel(q.notNow.ToUpperInvariant());
        }

        private void BindReviewStage()
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            PlayerProgressStore store = coordinator.Progress;
            int total = store != null && store.QuizLastTotal > 0 ? store.QuizLastTotal : GetTotalQuestionCount();
            int lastS = store != null ? store.QuizLastScore : 0;
            int lastC = store != null ? store.QuizLastCorrect : 0;
            int lastSec = store != null ? store.QuizLastSeconds : 0;
            int bestS = store != null ? store.QuizBestScore : 0;

            if (reviewTitleLabel != null) reviewTitleLabel.text = q.reviewTitle;
            if (reviewSubtitleLabel != null) reviewSubtitleLabel.text = q.reviewSubtitle;
            if (lastAttemptHeaderLabel != null) lastAttemptHeaderLabel.text = q.lastAttempt;
            if (lastAttemptScoreLabel != null) lastAttemptScoreLabel.text = lastS.ToString();
            if (lastAttemptAccuracyLabel != null) lastAttemptAccuracyLabel.text = UITextCatalog.SafeFormat(q.accuracyFormat, lastC, total);
            if (lastAttemptTimeLabel != null) lastAttemptTimeLabel.text = UITextCatalog.SafeFormat(q.secondsFormat, lastSec);
            if (bestScoreHeaderLabel != null) bestScoreHeaderLabel.text = q.bestScore;
            if (bestScoreValueLabel != null) bestScoreValueLabel.text = bestS.ToString();
            if (bestScoreSubLabel != null) bestScoreSubLabel.text = q.personalBest;
            if (reviewTryAgainButton != null) reviewTryAgainButton.SetLabel(q.tryAgain.ToUpperInvariant());
            if (reviewBackButton != null) reviewBackButton.SetLabel(q.backToAr.ToUpperInvariant());
        }

        private void BindPlayingQuestion()
        {
            if (sessionQuestions.Count == 0)
                BuildSessionQuestions(shuffleOptions: true);

            PreparedQuestion q = sessionQuestions[Mathf.Clamp(questionIndex, 0, sessionQuestions.Count - 1)];
            UITheme theme = coordinator != null ? coordinator.Theme : null;

            if (questionLabel != null)
                questionLabel.text = q.question;

            if (playingScroll != null && playingScroll.content != null)
            {
                playingScroll.StopMovement();
                Vector2 p = playingScroll.content.anchoredPosition;
                p.y = 0f;
                playingScroll.content.anchoredPosition = p;
            }

            if (feedbackDrawer?.root != null)
                feedbackDrawer.root.SetActive(false);

            UpdateHeartsAndProgressBar();

            if (optionTiles != null && theme != null)
            {
                for (int i = 0; i < optionTiles.Length; i++)
                {
                    OptionTileRefs tile = optionTiles[i];
                    if (tile == null) continue;
                    string optText = i < q.options.Length ? q.options[i] : string.Empty;
                    if (tile.label != null) tile.label.text = optText;
                    if (tile.buttonVisual != null)
                    {
                        tile.buttonVisual.ConfigureColors(theme.ivory, theme.espresso, theme.ivory, theme.espresso, theme.sandstone, theme.sandstoneLip);
                        tile.buttonVisual.ConfigureDisabledColors(theme.ivory, theme.espresso);
                        tile.buttonVisual.SetState(UIButtonVisual.InteractionState.Enabled);
                        if (tile.buttonVisual.CanvasGroup != null)
                            tile.buttonVisual.CanvasGroup.alpha = 1f;
                    }
                    if (tile.fillImage != null) tile.fillImage.color = theme.ivory;
                    if (tile.borderImage != null) tile.borderImage.color = theme.sandstone;
                    if (tile.lipImage != null) tile.lipImage.color = theme.sandstoneLip;
                    if (tile.label != null) tile.label.color = theme.espresso;
                }
            }

            if (playingContent != null && playingContent.rect.width > 200f)
                LayoutRebuilder.ForceRebuildLayoutImmediate(playingContent);
        }

        private void ApplyAnsweredTileStates(int correctIdx, int pickedIdx)
        {
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            if (optionTiles == null || theme == null) return;

            for (int i = 0; i < optionTiles.Length; i++)
            {
                OptionTileRefs tile = optionTiles[i];
                if (tile == null || tile.buttonVisual == null) continue;

                bool isRight = i == correctIdx;
                bool isWrongPicked = i == pickedIdx && pickedIdx != correctIdx;
                bool isOther = !isRight && !isWrongPicked;

                Color fill = isRight ? (Color)theme.mossWash : isWrongPicked ? (Color)theme.brickTint : (Color)theme.ivory;
                Color border = isRight ? (Color)theme.moss : isWrongPicked ? (Color)theme.brickRed : (Color)theme.sandstone;
                Color lip = isRight ? (Color)theme.mossDark : isWrongPicked ? (Color)theme.brickDark : (Color)theme.sandstoneLip;
                Color ink = isRight ? (Color)theme.mossDark : isWrongPicked ? (Color)theme.brickDark : (Color)theme.espresso;

                tile.buttonVisual.ConfigureColors(fill, ink, fill, ink, border, lip);
                tile.buttonVisual.ConfigureDisabledColors(fill, ink);
                tile.buttonVisual.SetState(UIButtonVisual.InteractionState.HardDisabled);

                // Override borders/lips directly because HardDisabled uses disabledFg on lip/border otherwise.
                if (tile.fillImage != null) tile.fillImage.color = fill;
                if (tile.borderImage != null) tile.borderImage.color = border;
                if (tile.lipImage != null) tile.lipImage.color = lip;
                if (tile.label != null) tile.label.color = ink;
                if (tile.buttonVisual.CanvasGroup != null)
                    tile.buttonVisual.CanvasGroup.alpha = isOther ? 0.55f : 1f;
            }
        }

        private void UpdateHeartsAndProgressBar()
        {
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            int total = Mathf.Max(1, sessionQuestions.Count);
            float pct = (questionIndex + (IsAnswered ? 1f : 0.2f)) / total;
            progressBar?.SetProgress(pct);

            if (lifeHearts != null && theme != null)
            {
                for (int i = 0; i < lifeHearts.Length; i++)
                {
                    if (lifeHearts[i] == null) continue;
                    bool alive = i < livesRemaining;
                    lifeHearts[i].sprite = alive ? theme.iconHeartFull : theme.iconHeartEmpty;
                    lifeHearts[i].color = alive ? theme.brickRed : theme.taupe;
                }
            }
        }

        private void BindFeedbackDrawer(bool isCorrect, string explanation)
        {
            if (feedbackDrawer == null || feedbackDrawer.root == null || coordinator == null)
                return;

            UITextCatalog.QuizText q = coordinator.Text.quiz;
            UITheme theme = coordinator.Theme;
            feedbackDrawer.root.SetActive(true);

            if (theme != null)
            {
                if (feedbackDrawer.background != null)
                    feedbackDrawer.background.color = isCorrect ? theme.mossWash : theme.brickTint;
                if (feedbackDrawer.topBorder != null)
                    feedbackDrawer.topBorder.color = isCorrect ? theme.moss : theme.brickRed;
                if (feedbackDrawer.icon != null)
                {
                    // Baked multi-color icons: never tint!
                    feedbackDrawer.icon.sprite = isCorrect ? theme.iconCheckFilled : theme.iconCloseFilled;
                    feedbackDrawer.icon.color = Color.white;
                }
                if (feedbackDrawer.titleLabel != null)
                {
                    feedbackDrawer.titleLabel.color = isCorrect ? theme.mossDark : theme.brickDark;
                    feedbackDrawer.titleLabel.text = isCorrect
                        ? q.correctTitle
                        : (livesRemaining > 0
                            ? UITextCatalog.SafeFormat(q.incorrectMinusLifeFormat, 1)
                            : q.incorrectOutOfLives);
                }
                if (feedbackDrawer.inlineHeartIcon != null)
                {
                    bool showHeart = !isCorrect && livesRemaining > 0;
                    feedbackDrawer.inlineHeartIcon.gameObject.SetActive(showHeart);
                    feedbackDrawer.inlineHeartIcon.color = theme.brickDark;
                }
                if (feedbackDrawer.explanationLabel != null)
                {
                    feedbackDrawer.explanationLabel.color = theme.espresso;
                    feedbackDrawer.explanationLabel.text = explanation ?? string.Empty;
                }
                if (feedbackDrawer.nextButton != null)
                {
                    string cta = livesRemaining <= 0
                        ? q.seeResultBtn
                        : (questionIndex < sessionQuestions.Count - 1 ? q.continueBtn : q.finishBtn);
                    feedbackDrawer.nextButton.SetLabel(cta.ToUpperInvariant());
                    Color face = isCorrect ? (Color)theme.moss : (Color)theme.brickRed;
                    Color lip = isCorrect ? (Color)theme.mossDark : (Color)theme.brickDark;
                    feedbackDrawer.nextButton.ConfigureColors(face, Color.white, face, Color.white, face, lip);
                    feedbackDrawer.nextButton.SetState(UIButtonVisual.InteractionState.Enabled);
                }
            }
        }

        private void BindOutOfLivesStage()
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            int total = TotalQuestions;
            if (outTitleLabel != null) outTitleLabel.text = q.outOfLivesTitle;
            if (outBodyLabel != null)
                outBodyLabel.text = UITextCatalog.SafeFormat(q.outOfLivesBodyFormat, Mathf.Clamp(questionIndex + 1, 1, total), total);
            if (outTryAgainButton != null) outTryAgainButton.SetLabel(q.tryAgain.ToUpperInvariant());
            if (outBackButton != null) outBackButton.SetLabel(q.backToAr.ToUpperInvariant());
        }

        private void BindSummaryStage(bool animate)
        {
            if (coordinator == null) return;
            UITextCatalog.QuizText q = coordinator.Text.quiz;
            UITheme theme = coordinator.Theme;
            int total = Mathf.Max(1, TotalQuestions);
            int bestS = coordinator.Progress != null ? Mathf.Max(coordinator.Progress.QuizBestScore, lastScore) : lastScore;

            if (summaryStars != null && theme != null)
            {
                for (int i = 0; i < summaryStars.Length; i++)
                {
                    if (summaryStars[i]?.image == null) continue;
                    bool earned = (i + 1) <= lastStars;
                    // Baked multi-color star sprites: keep Color.white!
                    summaryStars[i].image.sprite = earned ? theme.iconStarEarned : theme.iconStarEmpty;
                    summaryStars[i].image.color = Color.white;
                }
            }

            if (summaryScoreLabel != null)
                summaryScoreLabel.text = animate ? "0" : lastScore.ToString();
            if (summaryAccuracyLabel != null)
                summaryAccuracyLabel.text = UITextCatalog.SafeFormat(q.accuracyFormat, correctCount, total);
            if (summaryTimeLabel != null)
                summaryTimeLabel.text = UITextCatalog.SafeFormat(q.secondsFormat, lastElapsedSeconds);
            if (summaryLivesLabel != null)
                summaryLivesLabel.text = UITextCatalog.SafeFormat(q.livesLeftFormat, livesRemaining);
            if (summaryBestHeaderLabel != null)
                summaryBestHeaderLabel.text = q.bestScore;
            if (summaryBestValueLabel != null)
                summaryBestValueLabel.text = bestS.ToString();
            if (summaryTryAgainButton != null)
                summaryTryAgainButton.SetLabel(q.tryAgain.ToUpperInvariant());
            if (summaryBackButton != null)
                summaryBackButton.SetLabel(q.backToAr.ToUpperInvariant());
        }

        private void RunConfirmIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapConfirmRest(); return; }
            AddAnim(UITransitionHelper.PopOvershoot(this, confirmHeroRect, confirmHeroGroup, 0.45f, 1.12f, 0.46f, 0.06f, -8f, new Vector2(0f, -36f)));
            AddAnim(UITransitionHelper.FadeSlideUp(this, confirmCopyRect, confirmCopyGroup, 44f, 0.96f, 0.36f, 0.18f));
            if (confirmChipRects != null && confirmChipGroups != null)
            {
                for (int i = 0; i < Mathf.Min(confirmChipRects.Length, confirmChipGroups.Length); i++)
                    AddAnim(UITransitionHelper.FadeSlideUp(this, confirmChipRects[i], confirmChipGroups[i], 30f, 0.84f, 0.38f, 0.28f + i * 0.08f));
            }
            AddAnim(UITransitionHelper.FadeSlideUp(this, startWrapRect, startWrapGroup, 44f, 0.96f, 0.36f, 0.52f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, notNowWrapRect, notNowWrapGroup, 44f, 0.96f, 0.36f, 0.60f));
        }

        private void SnapConfirmRest()
        {
            Snap(confirmHeroRect, confirmHeroGroup);
            Snap(confirmCopyRect, confirmCopyGroup);
            if (confirmChipRects != null && confirmChipGroups != null)
                for (int i = 0; i < Mathf.Min(confirmChipRects.Length, confirmChipGroups.Length); i++)
                    Snap(confirmChipRects[i], confirmChipGroups[i]);
            Snap(startWrapRect, startWrapGroup);
            Snap(notNowWrapRect, notNowWrapGroup);
        }

        private void RunReviewIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapReviewRest(); return; }
            AddAnim(UITransitionHelper.PopOvershoot(this, reviewHeroRect, reviewHeroGroup, 0.45f, 1.12f, 0.46f, 0.06f, -8f, new Vector2(0f, -36f)));
            AddAnim(UITransitionHelper.FadeSlideUp(this, reviewCopyRect, reviewCopyGroup, 44f, 0.96f, 0.36f, 0.18f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, lastAttemptCardRect, lastAttemptCardGroup, 30f, 0.84f, 0.38f, 0.28f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, bestScoreCardRect, bestScoreCardGroup, 30f, 0.84f, 0.38f, 0.38f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, reviewTryWrapRect, reviewTryWrapGroup, 44f, 0.96f, 0.36f, 0.48f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, reviewBackWrapRect, reviewBackWrapGroup, 44f, 0.96f, 0.36f, 0.56f));
        }

        private void SnapReviewRest()
        {
            Snap(reviewHeroRect, reviewHeroGroup);
            Snap(reviewCopyRect, reviewCopyGroup);
            Snap(lastAttemptCardRect, lastAttemptCardGroup);
            Snap(bestScoreCardRect, bestScoreCardGroup);
            Snap(reviewTryWrapRect, reviewTryWrapGroup);
            Snap(reviewBackWrapRect, reviewBackWrapGroup);
        }

        private void RunQuestionIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapQuestionRest(); return; }
            AddAnim(UITransitionHelper.MaskRevealUp(this, questionContentRect, questionContentGroup, 58f, 0.48f, 0.12f));
            if (optionTiles != null)
            {
                for (int i = 0; i < optionTiles.Length; i++)
                {
                    if (optionTiles[i] == null) continue;
                    AddAnim(UITransitionHelper.FadeSlideUp(
                        this, optionTiles[i].revealWrap, optionTiles[i].revealGroup,
                        66f, 1f, 0.38f, 0.30f + i * 0.08f));
                }
            }
        }

        private void SnapQuestionRest()
        {
            Snap(questionContentRect, questionContentGroup);
            if (optionTiles != null)
            {
                for (int i = 0; i < optionTiles.Length; i++)
                {
                    if (optionTiles[i] == null) continue;
                    Snap(optionTiles[i].revealWrap, optionTiles[i].revealGroup);
                }
            }
        }

        private void RunOutOfLivesIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapOutOfLivesRest(); return; }
            float[] delays = { 0.12f, 0.36f, 0.60f };
            if (crackedHearts != null)
            {
                for (int i = 0; i < Mathf.Min(crackedHearts.Length, delays.Length); i++)
                    AddAnim(UITransitionHelper.PopOvershoot(this, crackedHearts[i].rect, crackedHearts[i].group, 0.45f, 1.14f, 0.42f, delays[i], -14f, new Vector2(0f, 14f)));
            }
            AddAnim(UITransitionHelper.FadeSlideUp(this, outCopyRect, outCopyGroup, 44f, 0.96f, 0.36f, 0.94f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, outTryWrapRect, outTryWrapGroup, 44f, 0.96f, 0.36f, 1.12f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, outBackWrapRect, outBackWrapGroup, 44f, 0.96f, 0.36f, 1.22f));
        }

        private void SnapOutOfLivesRest()
        {
            if (crackedHearts != null)
                for (int i = 0; i < crackedHearts.Length; i++)
                    Snap(crackedHearts[i]?.rect, crackedHearts[i]?.group);
            Snap(outCopyRect, outCopyGroup);
            Snap(outTryWrapRect, outTryWrapGroup);
            Snap(outBackWrapRect, outBackWrapGroup);
        }

        private void RunSummaryIntro()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) { SnapSummaryRest(); return; }
            float[] starDelays = { 0.12f, 0.38f, 0.64f };
            if (summaryStars != null)
            {
                for (int i = 0; i < Mathf.Min(summaryStars.Length, starDelays.Length); i++)
                    AddAnim(UITransitionHelper.PopOvershoot(this, summaryStars[i].rect, summaryStars[i].group, 0.25f, 1.22f, 0.48f, starDelays[i], -28f, new Vector2(0f, -30f)));
            }

            AddAnim(UITransitionHelper.FadeSlideUp(this, summaryRevealRect, summaryRevealGroup, 30f, 1f, 0.34f, ScoreRollDelaySec));
            scoreRollRoutine = UITransitionHelper.CountUpInt(
                this,
                summaryScoreLabel,
                lastScore,
                ScoreRollDurationSec,
                ScoreRollDelaySec,
                onTick: u => coordinator?.Audio?.PlayScoreTick(u),
                onComplete: () => coordinator?.Audio?.PlayScoreLanding());

            AddAnim(UITransitionHelper.FadeSlideUp(this, summaryBestCardRect, summaryBestCardGroup, 30f, 0.84f, 0.38f, 1.42f));
            AddAnim(UITransitionHelper.FadeSlideUp(this, summaryActionsRect, summaryActionsGroup, 30f, 1f, 0.34f, 1.82f));

            // Strictly 2.35s delayed Quiz Mastery Celebration for 100% accuracy!
            int total = TotalQuestions;
            if (correctCount >= total && total > 0)
            {
                masteryCelebrationRoutine = StartCoroutine(DelayedMasteryCelebration(total));
            }
        }

        private void SnapSummaryRest()
        {
            if (summaryStars != null)
                for (int i = 0; i < summaryStars.Length; i++)
                    Snap(summaryStars[i]?.rect, summaryStars[i]?.group);
            Snap(summaryRevealRect, summaryRevealGroup);
            Snap(summaryBestCardRect, summaryBestCardGroup);
            Snap(summaryActionsRect, summaryActionsGroup);
            if (summaryScoreLabel != null)
                summaryScoreLabel.text = lastScore.ToString();
        }

        private IEnumerator DelayedMasteryCelebration(int total)
        {
            float elapsed = 0f;
            while (elapsed < MasteryCelebrationDelaySec)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            masteryCelebrationRoutine = null;
            if (currentStage == QuizStage.Summary && coordinator != null)
            {
                string timeTxt = UITextCatalog.SafeFormat(coordinator.Text.quiz.secondsFormat, lastElapsedSeconds);
                if (coordinator.HasCelebrationListener)
                    coordinator.TriggerQuizMasteryCelebration(correctCount, total, timeTxt);
                else
                    coordinator.ShowToast(coordinator.Text.celebrations.quizMasteryTitle);
            }
        }

        private static IEnumerator FeedbackDrawerPopUpRoutine(RectTransform rect, CanvasGroup group, float heightPx, float duration)
        {
            group.alpha = 0f;
            rect.anchoredPosition = new Vector2(0f, -heightPx);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Clamp01(u * 1.9f);
                // 0 -> +14 uPx overshoot @ 72% -> 0 settle
                float y = u < 0.72f
                    ? Mathf.Lerp(-heightPx, 14f, 1f - Mathf.Pow(1f - u / 0.72f, 3f))
                    : Mathf.Lerp(14f, 0f, 1f - Mathf.Pow(1f - (u - 0.72f) / 0.28f, 3f));
                rect.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }
            group.alpha = 1f;
            rect.anchoredPosition = Vector2.zero;
        }

        private void AddAnim(Coroutine c)
        {
            if (c != null) activeCoroutines.Add(c);
        }

        private void CancelAllChoreography()
        {
            for (int i = 0; i < activeCoroutines.Count; i++)
            {
                if (activeCoroutines[i] != null)
                    StopCoroutine(activeCoroutines[i]);
            }
            activeCoroutines.Clear();

            if (scoreRollRoutine != null)
            {
                StopCoroutine(scoreRollRoutine);
                scoreRollRoutine = null;
            }
            if (masteryCelebrationRoutine != null)
            {
                StopCoroutine(masteryCelebrationRoutine);
                masteryCelebrationRoutine = null;
            }
            coordinator?.Audio?.StopScheduledSequences();
        }

        private static void Snap(RectTransform rect, CanvasGroup group)
        {
            if (group != null) group.alpha = 1f;
            if (rect != null)
            {
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
            }
        }

        private static int ComputeScore(int correct, int lives, int seconds) =>
            Mathf.Max(100, correct * 200 + lives * 50 + Mathf.Max(0, 120 - seconds * 2));

        private static int ComputeStars(int correct, int total, int lives)
        {
            if (correct >= total && lives >= MaxLives) return 3;
            if (correct >= Mathf.CeilToInt(total * 0.75f)) return 2;
            return 1;
        }

        private void BuildSessionQuestions(bool shuffleOptions)
        {
            sessionQuestions.Clear();
            QuizQuestionItem[] raw = LoadRawQuestions();
            if (raw == null || raw.Length == 0)
                return;

            for (int i = 0; i < raw.Length; i++)
            {
                QuizQuestionItem item = raw[i];
                if (item == null || item.options == null || item.options.Length < 4)
                    continue;

                var opts = new string[4];
                int[] order = { 0, 1, 2, 3 };
                if (shuffleOptions)
                {
                    for (int k = order.Length - 1; k > 0; k--)
                    {
                        int r = UnityEngine.Random.Range(0, k + 1);
                        (order[k], order[r]) = (order[r], order[k]);
                    }
                }

                int correctMapped = 0;
                for (int j = 0; j < 4; j++)
                {
                    opts[j] = item.options[order[j]];
                    if (order[j] == item.answer)
                        correctMapped = j;
                }

                sessionQuestions.Add(new PreparedQuestion
                {
                    question = item.question,
                    options = opts,
                    correctIndex = correctMapped,
                    explanation = item.explanation
                });
            }
        }

        private static QuizQuestionItem[] LoadRawQuestions()
        {
            if (cachedRawQuestions != null && cachedRawQuestions.Length > 0)
                return cachedRawQuestions;

            TextAsset asset = Resources.Load<TextAsset>("PlantQuiz");
            if (asset != null && !string.IsNullOrWhiteSpace(asset.text))
            {
                QuizQuestionBank bank = JsonUtility.FromJson<QuizQuestionBank>(asset.text);
                if (bank?.questions != null && bank.questions.Length > 0)
                {
                    cachedRawQuestions = bank.questions;
                    return cachedRawQuestions;
                }
            }

            cachedRawQuestions = new[]
            {
                new QuizQuestionItem
                {
                    question = "What does a mung bean seed need to take in first to start germinating?",
                    options = new[] { "Water", "Sunlight", "Soil nutrients", "Carbon dioxide" },
                    answer = 0,
                    explanation = "Germination starts with seed hydration: the seed absorbs water, swells and its coat splits open."
                },
                new QuizQuestionItem
                {
                    question = "Which part is the first to emerge from the seed?",
                    options = new[] { "Radicle (embryonic root)", "Cotyledons", "Hypocotyl", "Lateral roots" },
                    answer = 0,
                    explanation = "The radicle breaks through the seed coat first and grows downward."
                },
                new QuizQuestionItem
                {
                    question = "In the experiment, what happens to the seed with No Water?",
                    options = new[] { "It stays unchanged and does not germinate", "It germinates faster", "It grows a tall pale stem", "It only grows lateral roots" },
                    answer = 0,
                    explanation = "Without water the seed cannot hydrate, so germination never starts."
                },
                new QuizQuestionItem
                {
                    question = "How does a seedling grown with No Light look compared with one grown in light?",
                    options = new[] { "Taller and thinner with a pale yellow stem", "Shorter with dark green leaves", "Exactly the same", "It does not germinate" },
                    answer = 0,
                    explanation = "Seeds can germinate in darkness, but the seedling becomes elongated and pale because it cannot green."
                }
            };
            return cachedRawQuestions;
        }
    }
}
```

---

## Step 5.5 — Create `ProgressScreenView.cs` (`View 13`)

Create `Assets/Scripts/PlantGrowth/UI/Screens/ProgressScreenView.cs` and paste the complete script:

```csharp
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Full-screen Overall Progress dashboard (View 13): Sand Wash hero card with dual counter-scrolling
    /// UILiquidTrophy, 3 mastery pillar cards (Conditions X/6, Parts X/5, Quiz best/total), SoftLocked-at-0
    /// reset links, Celebrate preview CTA, and Reset All Progress confirmation flow.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProgressScreenView : MonoBehaviour
    {
        public const int PillarCount = 3;

        [Serializable]
        public sealed class PillarRefs
        {
            public ProgressPillar pillar;
            public string resetId;
            public Image iconBadgeBg;
            public Image iconBadgeBorder;
            public Image iconGlyph;
            public TMP_Text titleLabel;
            public GameObject completeCheckBadge;
            public TMP_Text ratioLabel;
            public UIMaskedFillBar fillBar;
            public UIButtonVisual resetButton;
        }

        [Header("Core & Top Bar")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private UIButtonVisual celebrateButton;

        [Header("Hero Liquid Trophy Card")]
        [SerializeField] private UILiquidTrophy liquidTrophy;
        [SerializeField] private TMP_Text overallLabel;
        [SerializeField] private TMP_Text overallPercentLabel;
        [SerializeField] private TMP_Text overallSubtitleLabel;

        [Header("3 Mastery Pillars & Reset All")]
        [SerializeField] private PillarRefs[] pillars = new PillarRefs[PillarCount];
        [SerializeField] private UIButtonVisual resetAllButton;

        private readonly Coroutine[] barCoroutines = new Coroutine[PillarCount];
        private readonly float[] currentBarValues = new float[PillarCount];
        private bool wasOpen;
        private int overallPercent;
        private int completedMilestones;

        public int OverallPercent => overallPercent;
        public int CompletedMilestones => completedMilestones;
        public string HeroSubtitleText => overallSubtitleLabel != null ? overallSubtitleLabel.text : string.Empty;
        public Button CelebrateButton => celebrateButton != null ? celebrateButton.Button : null;
        public Button ResetAllButton => resetAllButton != null ? resetAllButton.Button : null;

        public Button GetPillarResetButton(int index) =>
            pillars != null && index >= 0 && index < pillars.Length && pillars[index]?.resetButton != null
                ? pillars[index].resetButton.Button
                : null;

        public void WireCore(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            ScrollRect bodyScroll,
            TMP_Text headerTitle,
            UIButtonVisual celebrateBtn)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            scrollRect = bodyScroll;
            titleLabel = headerTitle;
            celebrateButton = celebrateBtn;
        }

        public void WireHero(UILiquidTrophy trophy, TMP_Text overallLbl, TMP_Text pctLbl, TMP_Text subLbl)
        {
            liquidTrophy = trophy;
            overallLabel = overallLbl;
            overallPercentLabel = pctLbl;
            overallSubtitleLabel = subLbl;
        }

        public void WirePillars(PillarRefs[] pillarRefs, UIButtonVisual resetAllBtn)
        {
            pillars = pillarRefs ?? new PillarRefs[PillarCount];
            resetAllButton = resetAllBtn;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            celebrateButton?.Button?.onClick.AddListener(OnCelebrateClicked);
            resetAllButton?.Button?.onClick.AddListener(OnResetAllClicked);

            if (pillars != null)
            {
                for (int i = 0; i < pillars.Length; i++)
                {
                    Button btn = pillars[i]?.resetButton?.Button;
                    if (btn == null) continue;
                    btn.onClick.RemoveAllListeners();
                    int idx = i;
                    btn.onClick.AddListener(() => OnResetPillarClicked(idx));
                }
            }

            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            celebrateButton?.Button?.onClick.RemoveListener(OnCelebrateClicked);
            resetAllButton?.Button?.onClick.RemoveListener(OnResetAllClicked);
            StopBarCoroutines();
            liquidTrophy?.CancelAnimation();
            wasOpen = false;
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveTab == AppTab.Progress &&
                        snapshot.ActiveSheet == HudSheet.None &&
                        !snapshot.ShowBlockingSystemScrim;

            UIScreenRouter.SetVisible(this, root, open, open ? ScreenTransition.Crossfade : ScreenTransition.Instant);

            if (!open)
            {
                StopBarCoroutines();
                liquidTrophy?.CancelAnimation();
                wasOpen = false;
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;
            RefreshView(animate: justOpened);
        }

        public void RefreshView(bool animate)
        {
            if (coordinator == null) return;
            UITextCatalog.ProgressText p = coordinator.Text.progress;
            UITheme theme = coordinator.Theme;

            int savedCount = coordinator.ResultsManager != null ? coordinator.ResultsManager.Results.Count : 0;
            int partsCount = coordinator.Progress != null ? coordinator.Progress.ExploredPartCount : 0;
            int totalQ = Mathf.Max(1, QuizScreenView.GetTotalQuestionCount());
            int bestCorrect = coordinator.Progress != null ? Mathf.Min(totalQ, coordinator.Progress.QuizBestCorrect) : 0;

            float[] ratios =
            {
                Mathf.Clamp01(savedCount / (float)PlayerProgressStore.TotalConditionSlots),
                Mathf.Clamp01(partsCount / (float)PlayerProgressStore.TotalPlantParts),
                Mathf.Clamp01(bestCorrect / (float)totalQ)
            };
            int[] nums = { savedCount, partsCount, bestCorrect };
            int[] dens = { PlayerProgressStore.TotalConditionSlots, PlayerProgressStore.TotalPlantParts, totalQ };
            string[] titles = { p.pillarConditionsTitle, p.pillarPartsTitle, p.pillarQuizTitle };
            string[] resetLabels = { p.resetConditions, p.resetParts, p.resetQuiz };

            completedMilestones = 0;
            float sum = 0f;
            for (int i = 0; i < PillarCount; i++)
            {
                sum += ratios[i];
                if (nums[i] >= dens[i])
                    completedMilestones++;
            }

            overallPercent = Mathf.RoundToInt((sum / PillarCount) * 100f);

            if (titleLabel != null) titleLabel.text = p.title;
            if (celebrateButton != null) celebrateButton.SetLabel(p.celebrateBtn);
            if (overallLabel != null) overallLabel.text = p.overallLabel.ToUpperInvariant();
            if (overallPercentLabel != null) overallPercentLabel.text = $"{overallPercent}%";
            if (overallSubtitleLabel != null)
            {
                overallSubtitleLabel.text = overallPercent >= 100
                    ? p.allMastered
                    : UITextCatalog.SafeFormat(p.milestonesCountFormat, completedMilestones);
            }

            liquidTrophy?.SetProgress(overallPercent / 100f, animateRise: animate && Application.isPlaying && isActiveAndEnabled);

            if (pillars != null && theme != null)
            {
                Color[] accents = { theme.chestnut, theme.moss, theme.honeyGold };
                Color[] tints = { theme.sandWash, theme.mossWash, theme.honeyTint };
                Color[] inks = { theme.walnut, theme.mossDark, theme.honeyDark };

                for (int i = 0; i < Mathf.Min(pillars.Length, PillarCount); i++)
                {
                    PillarRefs pr = pillars[i];
                    if (pr == null) continue;

                    if (pr.iconBadgeBg != null) pr.iconBadgeBg.color = tints[i];
                    if (pr.iconBadgeBorder != null) pr.iconBadgeBorder.color = accents[i];
                    if (pr.iconGlyph != null) pr.iconGlyph.color = inks[i];
                    if (pr.titleLabel != null) pr.titleLabel.text = titles[i];
                    if (pr.completeCheckBadge != null) pr.completeCheckBadge.SetActive(nums[i] >= dens[i]);
                    if (pr.ratioLabel != null)
                    {
                        pr.ratioLabel.text = UITextCatalog.SafeFormat(p.ratioFormat, nums[i], dens[i]);
                        pr.ratioLabel.color = inks[i];
                    }
                    if (pr.fillBar != null)
                    {
                        pr.fillBar.SetColors(theme.sandstone, accents[i]);
                        AnimateBar(i, pr.fillBar, ratios[i], animate);
                    }
                    if (pr.resetButton != null)
                    {
                        pr.resetButton.SetLabel(resetLabels[i]);
                        bool canReset = ratios[i] > 0.001f;
                        pr.resetButton.ConfigureColors(Color.clear, theme.brickDark, Color.clear, theme.brickDark, Color.clear);
                        pr.resetButton.ConfigureDisabledColors(Color.clear, theme.disabledInk);
                        pr.resetButton.SetState(canReset
                            ? UIButtonVisual.InteractionState.Enabled
                            : UIButtonVisual.InteractionState.SoftLocked);
                    }
                }
            }

            if (resetAllButton != null && theme != null)
            {
                resetAllButton.SetLabel(p.resetAll.ToUpperInvariant());
                bool canResetAll = overallPercent > 0 || savedCount > 0 || partsCount > 0 || bestCorrect > 0;
                resetAllButton.ConfigureColors(theme.brickRed, Color.white, theme.brickRed, Color.white, theme.brickRed, theme.brickDark);
                resetAllButton.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
                resetAllButton.SetState(canResetAll
                    ? UIButtonVisual.InteractionState.Enabled
                    : UIButtonVisual.InteractionState.SoftLocked);
            }

            if (animate && scrollRect != null && scrollRect.content != null)
            {
                scrollRect.StopMovement();
                Vector2 pos = scrollRect.content.anchoredPosition;
                pos.y = 0f;
                scrollRect.content.anchoredPosition = pos;
            }
        }

        private void AnimateBar(int index, UIMaskedFillBar bar, float target, bool animate)
        {
            if (barCoroutines[index] != null)
            {
                StopCoroutine(barCoroutines[index]);
                barCoroutines[index] = null;
            }

            if (!animate || !Application.isPlaying || !isActiveAndEnabled)
            {
                currentBarValues[index] = target;
                bar.SetProgress(target);
                return;
            }

            barCoroutines[index] = StartCoroutine(BarLerpRoutine(index, bar, currentBarValues[index], target, 0.30f));
        }

        private IEnumerator BarLerpRoutine(int index, UIMaskedFillBar bar, float from, float to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float v = Mathf.Lerp(from, to, 1f - Mathf.Pow(1f - u, 3f));
                currentBarValues[index] = v;
                bar.SetProgress(v);
                yield return null;
            }
            currentBarValues[index] = to;
            bar.SetProgress(to);
            barCoroutines[index] = null;
        }

        private void StopBarCoroutines()
        {
            for (int i = 0; i < barCoroutines.Length; i++)
            {
                if (barCoroutines[i] != null)
                {
                    StopCoroutine(barCoroutines[i]);
                    barCoroutines[i] = null;
                }
            }
        }

        private void OnCelebrateClicked()
        {
            if (coordinator == null) return;
            if (coordinator.HasCelebrationListener)
                coordinator.TriggerPreviewCelebration();
            else
            {
                coordinator.Audio?.PlayCelebrationFanfare();
                coordinator.ShowToast(coordinator.Text.celebrations.previewTitle);
            }
        }

        private void OnResetPillarClicked(int index)
        {
            if (coordinator == null || pillars == null || index < 0 || index >= pillars.Length)
                return;
            PillarRefs pr = pillars[index];
            if (pr?.resetButton != null && pr.resetButton.CurrentState == UIButtonVisual.InteractionState.SoftLocked)
            {
                coordinator.ShowToast("Already at 0");
                return;
            }

            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            string pillarLabel = pr.titleLabel != null ? pr.titleLabel.text : pr.pillar.ToString();
            RequestConfirmOrExecute(new ConfirmDialogRequest
            {
                Title = UITextCatalog.SafeFormat(d.resetPillarTitleFormat, pillarLabel),
                Body = d.resetBody,
                ConfirmLabel = d.resetConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    coordinator.ResetProgressPillar(pr.pillar);
                    RefreshView(animate: false);
                }
            });
        }

        private void OnResetAllClicked()
        {
            if (coordinator == null) return;
            if (resetAllButton != null && resetAllButton.CurrentState == UIButtonVisual.InteractionState.SoftLocked)
            {
                coordinator.ShowToast("No progress to reset");
                return;
            }

            UITextCatalog.DialogsText d = coordinator.Text.dialogs;
            RequestConfirmOrExecute(new ConfirmDialogRequest
            {
                Title = UITextCatalog.SafeFormat(d.resetPillarTitleFormat, d.resetAllLabel),
                Body = d.resetBody,
                ConfirmLabel = d.resetConfirm,
                CancelLabel = d.cancel,
                IsDestructive = true,
                OnConfirm = () =>
                {
                    coordinator.ResetProgressPillar(ProgressPillar.All);
                    RefreshView(animate: false);
                }
            });
        }

        private void RequestConfirmOrExecute(ConfirmDialogRequest request)
        {
            if (coordinator == null || request == null) return;
            if (coordinator.HasConfirmDialogListener)
                coordinator.RequestConfirmation(request);
            else
                request.OnConfirm?.Invoke();
        }
    }
}
```

---

## Step 5.6 — Create `BuildPhase5QuizProgress.cs` (Prefab Builder + 12-Layer Canvas + Verification Gate)

Create `Assets/Scripts/Editor/PlantGrowthUI/Builders/BuildPhase5QuizProgress.cs` and paste the complete script:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PlantGrowth;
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
/// Builds modular Phase 5 prefabs (Screen_Quiz, Screen_Progress), reassembles PlantARHudCanvas.prefab
/// in strict 12-layer SafeArea z-order preserving all Phase 2–4 bindings, re-wires AR_BeanTracking.unity,
/// and runs the automated 8-capture Phase 5 Verification Gate.
/// </summary>
public static class BuildPhase5QuizProgress
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 5 - Build and Verify Gate")]
    public static void BuildAndVerifyPhase5()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 5 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");

        // Require all 10 existing Phase 2–4 modular prefabs.
        GameObject scanPrefab = RequirePrefab(ScreensFolder + "/Screen_ScanOverlay.prefab");
        GameObject hotspotPrefab = RequirePrefab(ScreensFolder + "/Screen_HotspotLayer.prefab");
        GameObject activePrefab = RequirePrefab(ScreensFolder + "/Screen_ActiveARHud.prefab");
        GameObject partsPrefab = RequirePrefab(ScreensFolder + "/Screen_PartsSheet.prefab");
        GameObject condPrefab = RequirePrefab(ScreensFolder + "/Screen_ConditionsSheet.prefab");
        GameObject galleryPrefab = RequirePrefab(ScreensFolder + "/Screen_Gallery.prefab");
        GameObject tabPrefab = RequirePrefab(ScreensFolder + "/Widget_BottomTabBar.prefab");
        GameObject comparePrefab = RequirePrefab(ScreensFolder + "/Screen_Comparison.prefab");
        GameObject helpPrefab = RequirePrefab(ScreensFolder + "/Screen_Help.prefab");
        GameObject toastPrefab = RequirePrefab(ScreensFolder + "/Widget_ToastOverlay.prefab");

        theme.ApplyScaleConfig(scale);

        // 1. Author standalone Phase 5 modular prefabs inside a clean temporary stage canvas.
        GameObject tempCanvas = CreateRootCanvasShell("TempPhase5Stage", theme, text, scale, sounds,
            out Transform safe, out PlantARHudCoordinator coord, out _, out _, out _);
        try
        {
            GameObject quizPrefab = SaveModulePrefab(BuildQuizScreen(safe, coord, theme, scale), ScreensFolder + "/Screen_Quiz.prefab");
            GameObject progressPrefab = SaveModulePrefab(BuildProgressScreen(safe, coord, theme, scale), ScreensFolder + "/Screen_Progress.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Reassemble PlantARHudCanvas.prefab in exact 12-layer z-order inside SafeArea:
            // ScanOverlay -> HotspotLayer -> ActiveARHud -> PartsSheet -> ConditionsSheet -> Gallery
            // -> Quiz -> Progress -> BottomTabBar -> Comparison -> Help -> ToastOverlay
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds,
                out Transform hudSafe, out PlantARHudCoordinator hudCoord, out UIAudioPlayer hudAudio,
                out OutsideTapDismissController hudDismiss, out PlantARViewportController hudViewport);
            try
            {
                WireRootHudFromModules(
                    hudSafe,
                    scanPrefab, hotspotPrefab, activePrefab, partsPrefab, condPrefab,
                    galleryPrefab, quizPrefab, progressPrefab, tabPrefab, comparePrefab, helpPrefab, toastPrefab,
                    hudCoord, hudAudio, hudDismiss, hudViewport);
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

        // 3. Re-wire AR_BeanTracking.unity cleanly (startup state: ScanOverlay only).
        WireIntoScene(theme, text, scale, sounds);

        // 4. Execute full Phase 5 Verification Gate (8 PNG captures + containment + raycast + interactive assertions).
        VerifyPhase5Instance(theme);
    }

    private static GameObject RequirePrefab(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(path)
        ?? throw new InvalidOperationException($"Missing required prefab at {path}. Run Phase 2–4 Gates first.");

    private static GameObject CreateRootCanvasShell(
        string name, UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds,
        out Transform safeTransform, out PlantARHudCoordinator coord, out UIAudioPlayer audioPlayer,
        out OutsideTapDismissController dismiss, out PlantARViewportController viewport)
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
        viewport = canvasObj.GetComponent<PlantARViewportController>();
        dismiss = canvasObj.GetComponent<OutsideTapDismissController>();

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

    private static GameObject BuildQuizScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Quiz", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<QuizScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;

        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(0, 0, 20, 0);
        vVlg.spacing = 0f;
        vVlg.childControlWidth = true;
        vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true;
        vVlg.childForceExpandHeight = false;

        // Unified "Mung Bean Quiz" Parchment header across all 5 states.
        HorizontalLayoutGroup topBar = UIKitBuilder.CreateHRow("QuizTopBar", visual.transform, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(44, 44, 16, 22));
        topBar.gameObject.AddComponent<LayoutElement>().minHeight = 160f;
        UIKitBuilder.CreateHeaderDivider(topBar.transform, theme);
        TMP_Text headerTitle = UIKitBuilder.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Mung Bean Quiz", false, scale, theme);
        headerTitle.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject bodyArea = UIKitBuilder.CreateChild("StageHost", visual.transform, typeof(RectTransform), typeof(LayoutElement));
        bodyArea.GetComponent<LayoutElement>().flexibleHeight = 1f;

        float tabClearance = Mathf.Max(Mathf.Round(theme.tabBarHeightPx), 196f) + 20f;

        // ============================================================
        // STAGE 1 — CONFIRM (View 8)
        // ============================================================
        GameObject confirmRoot = CreateStageRoot("Stage_Confirm", bodyArea.transform, 74f, tabClearance);
        GameObject cCard = UIKitBuilder.CreateStickerCard("ConfirmCard", confirmRoot.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform cFace, out _, 14f);
        var cVlg = cFace.gameObject.AddComponent<VerticalLayoutGroup>();
        cVlg.padding = new RectOffset(56, 56, 68, 68);
        cVlg.spacing = 36f;
        cVlg.childAlignment = TextAnchor.MiddleCenter;
        cVlg.childControlWidth = true; cVlg.childControlHeight = true;
        cVlg.childForceExpandWidth = true; cVlg.childForceExpandHeight = false;

        // Unboxed 176×176 iconQuizHero (Color.white — baked multi-color!)
        GameObject cHeroWrap = CreateCenteredBox("HeroIconWrap", cFace, 176f, 176f, out CanvasGroup cHeroGrp);
        Image cHeroImg = UIKitBuilder.CreateIconGlyph("HeroIcon", cHeroWrap.transform, theme.iconQuizHero, Color.white, 176f);
        cHeroImg.rectTransform.anchorMin = cHeroImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        cHeroImg.rectTransform.anchoredPosition = Vector2.zero;

        GameObject cCopy = UIKitBuilder.CreateVCol("Copy", cFace, 14f, TextAnchor.MiddleCenter).gameObject;
        var cCopyGrp = cCopy.AddComponent<CanvasGroup>();
        TMP_Text cTitle = UIKitBuilder.CreateLabel("Title", cCopy.transform, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Center, "Ready for the Quiz?", true, scale, theme);
        TMP_Text cSub = UIKitBuilder.CreateLabel("Subtitle", cCopy.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Test what you observed in your mung bean experiments.", true, scale, theme);

        HorizontalLayoutGroup chipsRow = UIKitBuilder.CreateHRow("ChipsRow", cFace, 18f, TextAnchor.MiddleCenter);
        var chipRects = new RectTransform[3];
        var chipGroups = new CanvasGroup[3];
        var chipLabels = new TMP_Text[3];
        BuildInfoChip(chipsRow.transform, "ChipLives", theme.iconHeartFull, theme.brickTint, theme.brickRed, theme.brickDark, "3 Lives", theme, scale, out chipRects[0], out chipGroups[0], out chipLabels[0]);
        BuildInfoChip(chipsRow.transform, "ChipQs", theme.iconQuiz, theme.mossWash, theme.moss, theme.mossDark, $"{QuizScreenView.GetTotalQuestionCount()} Qs", theme, scale, out chipRects[1], out chipGroups[1], out chipLabels[1]);
        BuildInfoChip(chipsRow.transform, "ChipTimed", theme.iconClock, theme.sandWash, theme.chestnut, theme.walnut, "Timed", theme, scale, out chipRects[2], out chipGroups[2], out chipLabels[2]);

        VerticalLayoutGroup cBtns = UIKitBuilder.CreateVCol("Buttons", cFace, 24f);
        GameObject startWrap = CreateButtonWrap("StartWrap", cBtns.transform, out CanvasGroup startGrp);
        UIButtonVisual startBtn = UIKitBuilder.CreateStickerButton("StartQuizBtn", startWrap.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "START QUIZ", theme.iconPlay, 360f, 152f, theme.chestnut);
        startBtn.Label.fontStyle = FontStyles.UpperCase;

        GameObject notNowWrap = CreateButtonWrap("NotNowWrap", cBtns.transform, out CanvasGroup notNowGrp);
        UIButtonVisual notNowBtn = UIKitBuilder.CreateStickerButton("NotNowBtn", notNowWrap.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "NOT NOW", theme.iconBack, 360f, 138f, theme.taupe);
        notNowBtn.Label.fontStyle = FontStyles.UpperCase;

        // ============================================================
        // STAGE 2 — REVIEW (View 9)
        // ============================================================
        GameObject reviewRoot = CreateStageRoot("Stage_Review", bodyArea.transform, 74f, tabClearance);
        GameObject rCard = UIKitBuilder.CreateStickerCard("ReviewCard", reviewRoot.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform rFace, out _, 14f);
        var rVlg = rFace.gameObject.AddComponent<VerticalLayoutGroup>();
        rVlg.padding = new RectOffset(48, 48, 56, 56);
        rVlg.spacing = 32f;
        rVlg.childAlignment = TextAnchor.MiddleCenter;
        rVlg.childControlWidth = true; rVlg.childControlHeight = true;
        rVlg.childForceExpandWidth = true; rVlg.childForceExpandHeight = false;

        GameObject rHeroWrap = CreateCenteredBox("TrophyHeroWrap", rFace, 176f, 176f, out CanvasGroup rHeroGrp);
        Image rHeroImg = UIKitBuilder.CreateIconGlyph("TrophyHeroIcon", rHeroWrap.transform, theme.iconTrophyHero, Color.white, 176f);
        rHeroImg.rectTransform.anchorMin = rHeroImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rHeroImg.rectTransform.anchoredPosition = Vector2.zero;

        GameObject rCopy = UIKitBuilder.CreateVCol("Copy", rFace, 12f, TextAnchor.MiddleCenter).gameObject;
        var rCopyGrp = rCopy.AddComponent<CanvasGroup>();
        TMP_Text rTitle = UIKitBuilder.CreateLabel("Title", rCopy.transform, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Center, "Welcome Back!", true, scale, theme);
        TMP_Text rSub = UIKitBuilder.CreateLabel("Subtitle", rCopy.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Review your recent attempt. Want to beat your best score?", true, scale, theme);

        HorizontalLayoutGroup statsRow = UIKitBuilder.CreateHRow("StatsRow", rFace, 32f, TextAnchor.MiddleCenter, expandW: true, expandH: true);

        // Last Attempt Card (Ivory)
        GameObject lastCard = UIKitBuilder.CreateStickerCard("LastAttemptCard", statsRow.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform lastFace, out _, 10f);
        var lastGrp = lastCard.AddComponent<CanvasGroup>();
        lastCard.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var lastVlg = lastFace.gameObject.AddComponent<VerticalLayoutGroup>();
        lastVlg.padding = new RectOffset(28, 28, 32, 32); lastVlg.spacing = 14f; lastVlg.childAlignment = TextAnchor.MiddleCenter;
        lastVlg.childControlWidth = true; lastVlg.childControlHeight = true; lastVlg.childForceExpandWidth = true; lastVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup lastHdrRow = UIKitBuilder.CreateHRow("Header", lastFace, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Sparkles", lastHdrRow.transform, theme.iconSparkles, theme.chestnut, 40f);
        TMP_Text lastHdr = UIKitBuilder.CreateLabel("Label", lastHdrRow.transform, theme.fontBold, theme.captionSize, theme.umber, TextAlignmentOptions.Center, "Last Attempt", false, scale, theme);
        TMP_Text lastScoreLbl = UIKitBuilder.CreateLabel("Score", lastFace, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Center, "0", false, scale, theme);
        HorizontalLayoutGroup lastMeta = UIKitBuilder.CreateHRow("Meta", lastFace, 24f, TextAnchor.MiddleCenter);
        HorizontalLayoutGroup lAccRow = UIKitBuilder.CreateHRow("Acc", lastMeta.transform, 8f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Check", lAccRow.transform, theme.iconCheck, theme.moss, 34f);
        TMP_Text lastAcc = UIKitBuilder.CreateLabel("Val", lAccRow.transform, theme.fontBold, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "0/10", false, scale, theme);
        HorizontalLayoutGroup lTimeRow = UIKitBuilder.CreateHRow("Time", lastMeta.transform, 8f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Clock", lTimeRow.transform, theme.iconClock, theme.umber, 34f);
        TMP_Text lastTime = UIKitBuilder.CreateLabel("Val", lTimeRow.transform, theme.fontBold, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "0s", false, scale, theme);

        // Best Score Card (Sand Wash / Chestnut)
        GameObject bestCard = UIKitBuilder.CreateStickerCard("BestScoreCard", statsRow.transform, theme, theme.sandWash, theme.walnut, theme.chestnut, out RectTransform bestFace, out _, 10f);
        var bestGrp = bestCard.AddComponent<CanvasGroup>();
        bestCard.AddComponent<LayoutElement>().flexibleWidth = 1f;
        var bestVlg = bestFace.gameObject.AddComponent<VerticalLayoutGroup>();
        bestVlg.padding = new RectOffset(28, 28, 32, 32); bestVlg.spacing = 14f; bestVlg.childAlignment = TextAnchor.MiddleCenter;
        bestVlg.childControlWidth = true; bestVlg.childControlHeight = true; bestVlg.childForceExpandWidth = true; bestVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup bestHdrRow = UIKitBuilder.CreateHRow("Header", bestFace, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Trophy", bestHdrRow.transform, theme.iconTrophy, theme.walnut, 40f);
        TMP_Text bestHdr = UIKitBuilder.CreateLabel("Label", bestHdrRow.transform, theme.fontBold, theme.captionSize, theme.walnut, TextAlignmentOptions.Center, "Best Score", false, scale, theme);
        TMP_Text bestVal = UIKitBuilder.CreateLabel("Score", bestFace, theme.fontDisplay, theme.titleSize, theme.walnut, TextAlignmentOptions.Center, "0", false, scale, theme);
        TMP_Text bestSub = UIKitBuilder.CreateLabel("Sub", bestFace, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Center, "Personal Best", false, scale, theme);

        HorizontalLayoutGroup rBtns = UIKitBuilder.CreateHRow("Buttons", rFace, 28f, TextAnchor.MiddleCenter, expandW: true);
        GameObject rTryWrap = CreateButtonWrap("TryAgainWrap", rBtns.transform, out CanvasGroup rTryGrp);
        rTryWrap.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual rTryBtn = UIKitBuilder.CreateStickerButton("TryAgainBtn", rTryWrap.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "TRY AGAIN", theme.iconReset, 220f, 144f, theme.chestnut);
        GameObject rBackWrap = CreateButtonWrap("BackWrap", rBtns.transform, out CanvasGroup rBackGrp);
        rBackWrap.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual rBackBtn = UIKitBuilder.CreateStickerButton("BackToArBtn", rBackWrap.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "BACK TO AR", theme.iconLeaf, 220f, 144f, theme.taupe);

        // ============================================================
        // STAGE 3 — PLAYING (View 10, BottomTabBar hidden!)
        // ============================================================
        GameObject playingRoot = UIKitBuilder.CreateChild("Stage_Playing", bodyArea.transform, typeof(RectTransform));
        UIKitBuilder.StretchFull(playingRoot.GetComponent<RectTransform>());
        var pVlg = playingRoot.AddComponent<VerticalLayoutGroup>();
        pVlg.padding = new RectOffset(0, 0, 12, 0);
        pVlg.spacing = 12f;
        pVlg.childControlWidth = true; pVlg.childControlHeight = true;
        pVlg.childForceExpandWidth = true; pVlg.childForceExpandHeight = false;

        // Top Playing Bar: Back + Chunky Chestnut Progress Bar + 3 Hearts (74 uPx side margins)
        HorizontalLayoutGroup pBar = UIKitBuilder.CreateHRow("PlayingTopBar", playingRoot.transform, 32f, TextAnchor.MiddleCenter, padding: new RectOffset(74, 74, 16, 12));
        pBar.gameObject.AddComponent<LayoutElement>().minHeight = 132f;
        UIButtonVisual exitBtn = UIKitBuilder.CreateRoundedFab("ExitBtn", pBar.transform, theme, scale, theme.ivory, theme.taupe, theme.umber, theme.iconBack, 118f);
        UIMaskedFillBar quizBar = UIKitBuilder.CreateMaskedFillBar("QuizProgressBar", pBar.transform, theme, 52f, theme.sandstone, theme.chestnut, theme.caramel, 14f);

        HorizontalLayoutGroup heartsRow = UIKitBuilder.CreateHRow("HeartsRow", pBar.transform, 10f, TextAnchor.MiddleRight);
        var lifeHearts = new Image[QuizScreenView.MaxLives];
        for (int i = 0; i < QuizScreenView.MaxLives; i++)
            lifeHearts[i] = UIKitBuilder.CreateIconGlyph($"Heart_{i}", heartsRow.transform, theme.iconHeartFull, theme.brickRed, 56f);

        // Scrollable Question + 2×2 Sticker Option Tiles (Bottom padding clears FeedbackDrawer when answered)
        ScrollRect playingScroll = UIKitBuilder.CreateScrollArea("PlayingScroll", playingRoot.transform, 48f, out RectTransform pContent);
        pContent.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(74, 74, 72, 540);
        pContent.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;

        // Mask-reveal question container
        GameObject qMask = UIKitBuilder.CreateChild("QuestionMask", pContent, typeof(RectTransform), typeof(RectMask2D), typeof(VerticalLayoutGroup));
        var qmVlg = qMask.GetComponent<VerticalLayoutGroup>();
        qmVlg.childControlWidth = true; qmVlg.childControlHeight = true;
        qmVlg.childForceExpandWidth = true; qmVlg.childForceExpandHeight = false;

        GameObject qContent = UIKitBuilder.CreateChild("QuestionContent", qMask.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        var qContentVlg = qContent.GetComponent<VerticalLayoutGroup>();
        qContentVlg.childControlWidth = true; qContentVlg.childControlHeight = true;
        qContentVlg.childForceExpandWidth = true; qContentVlg.childForceExpandHeight = false;
        TMP_Text qLabel = UIKitBuilder.CreateLabel("QuestionLabel", qContent.transform, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Left, "Question prompt loads from PlantQuiz.json", true, scale, theme);

        // 2×2 Grid (2 HRows × 2 equal-width columns, no A/B/C/D labels!)
        VerticalLayoutGroup tilesGrid = UIKitBuilder.CreateVCol("OptionsGrid", pContent, 44f);
        var tiles = new QuizScreenView.OptionTileRefs[4];
        for (int r = 0; r < 2; r++)
        {
            HorizontalLayoutGroup tRow = UIKitBuilder.CreateHRow($"Row_{r}", tilesGrid.transform, 44f, TextAnchor.UpperCenter, expandW: true, expandH: true);
            for (int c = 0; c < 2; c++)
            {
                int idx = r * 2 + c;
                tiles[idx] = BuildQuizOptionTile(tRow.transform, idx, theme, scale);
            }
        }

        // Slide-up Bottom Feedback Drawer
        var drawer = BuildFeedbackDrawer(playingRoot.transform, theme, scale);

        // ============================================================
        // STAGE 4 — OUT OF LIVES (View 11)
        // ============================================================
        GameObject outRoot = CreateStageRoot("Stage_OutOfLives", bodyArea.transform, 74f, tabClearance);
        GameObject oCard = UIKitBuilder.CreateStickerCard("OutOfLivesCard", outRoot.transform, theme, theme.ivory, theme.brickDark, theme.brickRed, out RectTransform oFace, out _, 14f);
        var oVlg = oFace.gameObject.AddComponent<VerticalLayoutGroup>();
        oVlg.padding = new RectOffset(56, 56, 68, 68);
        oVlg.spacing = 36f; oVlg.childAlignment = TextAnchor.MiddleCenter;
        oVlg.childControlWidth = true; oVlg.childControlHeight = true;
        oVlg.childForceExpandWidth = true; oVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup crackedRow = UIKitBuilder.CreateHRow("CrackedHeartsRow", oFace, 24f, TextAnchor.LowerCenter);
        var crackedHearts = new QuizScreenView.HeroBadgeSlotRefs[QuizScreenView.MaxLives];
        float[] heartSizes = { 192f, 228f, 192f };
        for (int i = 0; i < QuizScreenView.MaxLives; i++)
            crackedHearts[i] = BuildArchedHeroBadge(crackedRow.transform, $"CrackedHeart_{i}", theme.iconHeartBroken, heartSizes[i], i == 1 ? 18f : 0f);

        GameObject oCopy = UIKitBuilder.CreateVCol("Copy", oFace, 14f, TextAnchor.MiddleCenter).gameObject;
        var oCopyGrp = oCopy.AddComponent<CanvasGroup>();
        TMP_Text oTitle = UIKitBuilder.CreateLabel("Title", oCopy.transform, theme.fontDisplay, theme.titleSize, theme.espresso, TextAlignmentOptions.Center, "Out of Lives", true, scale, theme);
        TMP_Text oBody = UIKitBuilder.CreateLabel("Body", oCopy.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "You reached question 3 of 10. Review your notes and try again!", true, scale, theme);

        HorizontalLayoutGroup oBtns = UIKitBuilder.CreateHRow("Buttons", oFace, 28f, TextAnchor.MiddleCenter, expandW: true);
        GameObject oTryWrap = CreateButtonWrap("TryAgainWrap", oBtns.transform, out CanvasGroup oTryGrp);
        oTryWrap.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual oTryBtn = UIKitBuilder.CreateStickerButton("TryAgainBtn", oTryWrap.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "TRY AGAIN", theme.iconReset, 220f, 144f, theme.chestnut);
        GameObject oBackWrap = CreateButtonWrap("BackWrap", oBtns.transform, out CanvasGroup oBackGrp);
        oBackWrap.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual oBackBtn = UIKitBuilder.CreateStickerButton("BackToArBtn", oBackWrap.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "BACK TO AR", theme.iconLeaf, 220f, 144f, theme.taupe);

        // ============================================================
        // STAGE 5 — SUMMARY (View 12)
        // ============================================================
        GameObject sumRoot = CreateStageRoot("Stage_Summary", bodyArea.transform, 74f, tabClearance);
        VerticalLayoutGroup sumCol = UIKitBuilder.CreateVCol("SummaryCol", sumRoot.transform, 32f, TextAnchor.MiddleCenter);

        GameObject sHeroCard = UIKitBuilder.CreateStickerCard("SummaryHeroCard", sumCol.transform, theme, theme.sandWash, theme.walnut, theme.chestnut, out RectTransform sFace, out _, 14f);
        var sVlg = sFace.gameObject.AddComponent<VerticalLayoutGroup>();
        sVlg.padding = new RectOffset(48, 48, 56, 56);
        sVlg.spacing = 24f; sVlg.childAlignment = TextAnchor.MiddleCenter;
        sVlg.childControlWidth = true; sVlg.childControlHeight = true;
        sVlg.childForceExpandWidth = true; sVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup starsRow = UIKitBuilder.CreateHRow("StarsRow", sFace, 24f, TextAnchor.LowerCenter);
        var sumStars = new QuizScreenView.HeroBadgeSlotRefs[QuizScreenView.MaxLives];
        for (int i = 0; i < QuizScreenView.MaxLives; i++)
            sumStars[i] = BuildArchedHeroBadge(starsRow.transform, $"Star_{i}", theme.iconStarEarned, heartSizes[i], i == 1 ? 18f : 0f);

        GameObject sReveal = UIKitBuilder.CreateVCol("ScoreReveal", sFace, 18f, TextAnchor.MiddleCenter).gameObject;
        var sRevealGrp = sReveal.AddComponent<CanvasGroup>();
        TMP_Text sScore = UIKitBuilder.CreateLabel("ScoreLabel", sReveal.transform, theme.fontDisplay, theme.displayScoreSize, theme.walnut, TextAlignmentOptions.Center, "1070", false, scale, theme);

        HorizontalLayoutGroup sMeta = UIKitBuilder.CreateHRow("MetaRow", sReveal.transform, 42f, TextAnchor.MiddleCenter);
        HorizontalLayoutGroup smAcc = UIKitBuilder.CreateHRow("Acc", sMeta.transform, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Check", smAcc.transform, theme.iconCheck, theme.mossDark, 42f);
        TMP_Text sAcc = UIKitBuilder.CreateLabel("Val", smAcc.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "10/10", false, scale, theme);
        HorizontalLayoutGroup smTime = UIKitBuilder.CreateHRow("Time", sMeta.transform, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Clock", smTime.transform, theme.iconClock, theme.umber, 42f);
        TMP_Text sTime = UIKitBuilder.CreateLabel("Val", smTime.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "24s", false, scale, theme);
        HorizontalLayoutGroup smLives = UIKitBuilder.CreateHRow("Lives", sMeta.transform, 10f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Heart", smLives.transform, theme.iconHeartFull, theme.brickRed, 42f);
        TMP_Text sLives = UIKitBuilder.CreateLabel("Val", smLives.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, "3 left", false, scale, theme);

        GameObject sBestCard = UIKitBuilder.CreateStickerCard("SummaryBestCard", sumCol.transform, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform sbFace, out _, 12f);
        var sBestGrp = sBestCard.AddComponent<CanvasGroup>();
        var sbVlg = sbFace.gameObject.AddComponent<VerticalLayoutGroup>();
        sbVlg.padding = new RectOffset(40, 40, 32, 32); sbVlg.spacing = 8f; sbVlg.childAlignment = TextAnchor.MiddleCenter;
        sbVlg.childControlWidth = true; sbVlg.childControlHeight = true; sbVlg.childForceExpandWidth = true; sbVlg.childForceExpandHeight = false;
        HorizontalLayoutGroup sbHdr = UIKitBuilder.CreateHRow("Header", sbFace, 12f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("Trophy", sbHdr.transform, theme.iconTrophy, theme.honeyGold, 42f);
        TMP_Text sBestHdr = UIKitBuilder.CreateLabel("Label", sbHdr.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Best Score", false, scale, theme);
        TMP_Text sBestVal = UIKitBuilder.CreateLabel("Value", sbFace, theme.fontDisplay, theme.titleSize, theme.moss, TextAlignmentOptions.Center, "1070", false, scale, theme);

        HorizontalLayoutGroup sActions = UIKitBuilder.CreateHRow("SummaryActions", sumCol.transform, 28f, TextAnchor.MiddleCenter, expandW: true);
        var sActionsGrp = sActions.gameObject.AddComponent<CanvasGroup>();
        UIButtonVisual sTryBtn = UIKitBuilder.CreateStickerButton("TryAgainBtn", sActions.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "TRY AGAIN", theme.iconReset, 220f, 148f, theme.chestnut);
        sTryBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual sBackBtn = UIKitBuilder.CreateStickerButton("BackToArBtn", sActions.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "BACK TO AR", theme.iconLeaf, 220f, 148f, theme.taupe);
        sBackBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;

        // Wire all stages cleanly.
        reviewRoot.SetActive(false);
        playingRoot.SetActive(false);
        outRoot.SetActive(false);
        sumRoot.SetActive(false);
        visual.SetActive(false);

        view.WireCore(coord, null, visual, headerTitle);
        view.WireConfirmStage(confirmRoot, cHeroWrap.GetComponent<RectTransform>(), cHeroGrp,
            cCopy.GetComponent<RectTransform>(), cCopyGrp, cTitle, cSub, chipRects, chipGroups, chipLabels,
            startBtn, startWrap.GetComponent<RectTransform>(), startGrp,
            notNowBtn, notNowWrap.GetComponent<RectTransform>(), notNowGrp);
        view.WireReviewStage(reviewRoot, rHeroWrap.GetComponent<RectTransform>(), rHeroGrp,
            rCopy.GetComponent<RectTransform>(), rCopyGrp, rTitle, rSub,
            lastCard.GetComponent<RectTransform>(), lastGrp, lastHdr, lastScoreLbl, lastAcc, lastTime,
            bestCard.GetComponent<RectTransform>(), bestGrp, bestHdr, bestVal, bestSub,
            rTryBtn, rTryWrap.GetComponent<RectTransform>(), rTryGrp,
            rBackBtn, rBackWrap.GetComponent<RectTransform>(), rBackGrp);
        view.WirePlayingStage(playingRoot, playingScroll, pContent, exitBtn, quizBar, lifeHearts,
            qContent.GetComponent<RectTransform>(), qContent.GetComponent<CanvasGroup>(), qLabel, tiles, drawer);
        view.WireOutOfLivesStage(outRoot, crackedHearts, oCopy.GetComponent<RectTransform>(), oCopyGrp, oTitle, oBody,
            oTryBtn, oTryWrap.GetComponent<RectTransform>(), oTryGrp,
            oBackBtn, oBackWrap.GetComponent<RectTransform>(), oBackGrp);
        view.WireSummaryStage(sumRoot, sumStars, sReveal.GetComponent<RectTransform>(), sRevealGrp,
            sScore, sAcc, sTime, sLives,
            sBestCard.GetComponent<RectTransform>(), sBestGrp, sBestHdr, sBestVal,
            sActions.GetComponent<RectTransform>(), sActionsGrp, sTryBtn, sBackBtn);
        return host;
    }

    private static GameObject BuildProgressScreen(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_Progress", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ProgressScreenView>();

        GameObject visual = UIKitBuilder.CreateChild("VisualRoot", host.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(visual.GetComponent<RectTransform>());
        visual.GetComponent<Image>().color = theme.parchment;

        float bottomPad = Mathf.Max(Mathf.Round(theme.tabBarHeightPx), 196f) + 20f;
        var vVlg = visual.AddComponent<VerticalLayoutGroup>();
        vVlg.padding = new RectOffset(44, 44, 28, Mathf.RoundToInt(bottomPad));
        vVlg.spacing = 28f;
        vVlg.childControlWidth = true; vVlg.childControlHeight = true;
        vVlg.childForceExpandWidth = true; vVlg.childForceExpandHeight = false;

        // Top Bar: "Overall Progress" + Celebrate button
        HorizontalLayoutGroup topBar = UIKitBuilder.CreateHRow("ProgressTopBar", visual.transform, 24f, TextAnchor.MiddleLeft, padding: new RectOffset(0, 0, 8, 22));
        topBar.gameObject.AddComponent<LayoutElement>().minHeight = 160f;
        UIKitBuilder.CreateHeaderDivider(topBar.transform, theme);
        TMP_Text titleLbl = UIKitBuilder.CreateLabel("Title", topBar.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Left, "Overall Progress", false, scale, theme);
        titleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        UIButtonVisual celBtn = UIKitBuilder.CreateStickerButton("CelebrateBtn", topBar.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "Celebrate", theme.iconSparkles, 128f, 118f, theme.taupe);
        celBtn.FaceRect.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(30, 30, 8, 8);
        celBtn.SetAutoFitWidth(true, 128f);

        // Scrollable Body
        ScrollRect bodyScroll = UIKitBuilder.CreateScrollArea("ProgressScroll", visual.transform, 32f, out RectTransform content);
        content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(4, 4, 8, 36);

        // Sand Wash Hero Liquid Trophy Card
        GameObject heroCard = UIKitBuilder.CreateStickerCard("HeroTrophyCard", content, theme, theme.sandWash, theme.walnut, theme.chestnut, out RectTransform hFace, out _, 12f);
        var hHlg = hFace.gameObject.AddComponent<HorizontalLayoutGroup>();
        hHlg.padding = new RectOffset(44, 44, 40, 40);
        hHlg.spacing = 40f;
        hHlg.childAlignment = TextAnchor.MiddleLeft;
        hHlg.childControlWidth = true; hHlg.childControlHeight = true;
        hHlg.childForceExpandWidth = false; hHlg.childForceExpandHeight = false;

        UILiquidTrophy trophy = BuildLiquidTrophyWidget(hFace, theme, 272f);

        VerticalLayoutGroup heroCopy = UIKitBuilder.CreateVCol("HeroCopy", hFace, 8f, TextAnchor.MiddleLeft);
        heroCopy.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
        TMP_Text overallLbl = UIKitBuilder.CreateLabel("OverallLabel", heroCopy.transform, theme.fontBold, theme.captionSize, theme.walnut, TextAlignmentOptions.Left, "OVERALL COMPLETION", false, scale, theme);
        TMP_Text overallPctLbl = UIKitBuilder.CreateLabel("PercentLabel", heroCopy.transform, theme.fontDisplay, theme.displaySize, theme.chestnut, TextAlignmentOptions.Left, "0%", false, scale, theme);
        TMP_Text overallSubLbl = UIKitBuilder.CreateLabel("SubLabel", heroCopy.transform, theme.fontRegular, theme.captionSize, theme.umber, TextAlignmentOptions.Left, "0/3 milestones completed", true, scale, theme);

        // 3 Mastery Pillar Cards
        var pillars = new ProgressScreenView.PillarRefs[ProgressScreenView.PillarCount];
        pillars[0] = BuildPillarCard(content, "Pillar_Conditions", ProgressPillar.Conditions, "conditions", "Conditions Collected", "Reset conditions", theme.iconGallery, theme.sandWash, theme.chestnut, theme.walnut, theme, scale);
        pillars[1] = BuildPillarCard(content, "Pillar_Parts", ProgressPillar.Parts, "parts", "Plant Parts Explored", "Reset parts", theme.iconHotspot, theme.mossWash, theme.moss, theme.mossDark, theme, scale);
        pillars[2] = BuildPillarCard(content, "Pillar_Quiz", ProgressPillar.Quiz, "quiz", "Quiz Mastery", "Reset quiz", theme.iconTrophy, theme.honeyTint, theme.honeyGold, theme.honeyDark, theme, scale);

        // Full-width Reset All Progress button
        UIButtonVisual resetAllBtn = UIKitBuilder.CreateStickerButton("ResetAllProgressBtn", content, theme, scale, theme.brickRed, theme.brickDark, Color.white, "RESET ALL PROGRESS", theme.iconTrash, 360f, 148f, theme.brickRed);
        resetAllBtn.Label.fontStyle = FontStyles.UpperCase;

        visual.SetActive(false);
        view.WireCore(coord, visual, bodyScroll, titleLbl, celBtn);
        view.WireHero(trophy, overallLbl, overallPctLbl, overallSubLbl);
        view.WirePillars(pillars, resetAllBtn);
        return host;
    }

    private static UILiquidTrophy BuildLiquidTrophyWidget(Transform parent, UITheme theme, float sizePx)
    {
        GameObject root = UIKitBuilder.CreateChild("LiquidTrophy", parent, typeof(RectTransform), typeof(LayoutElement), typeof(UILiquidTrophy));
        var le = root.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = sizePx;
        le.minHeight = le.preferredHeight = sizePx;

        // 1. Cup background & Mask matching exact SVG vessel path (Icon_TrophyLiquidMask)
        GameObject maskObj = UIKitBuilder.CreateChild("VesselMask", root.transform, typeof(Image), typeof(Mask));
        UIKitBuilder.StretchFull(maskObj.GetComponent<RectTransform>());
        var maskImg = maskObj.GetComponent<Image>();
        maskImg.sprite = theme.iconTrophyLiquidMask;
        maskImg.preserveAspect = true;
        maskImg.color = new Color32(243, 236, 226, 255); // #F3ECE2 cup interior
        maskImg.raycastTarget = false;
        maskObj.GetComponent<Mask>().showMaskGraphic = true;

        // 2. Vertically rising liquid holder (tall enough to cover vessel at full 100%)
        GameObject riseObj = UIKitBuilder.CreateChild("LiquidRise", maskObj.transform, typeof(RectTransform));
        var riseRect = riseObj.GetComponent<RectTransform>();
        riseRect.anchorMin = new Vector2(0f, 1f);
        riseRect.anchorMax = new Vector2(1f, 1f);
        riseRect.pivot = new Vector2(0.5f, 1f);
        riseRect.sizeDelta = new Vector2(0f, sizePx * 1.15f);
        riseRect.anchoredPosition = new Vector2(0f, -sizePx * 0.82f);

        GameObject backObj = UIKitBuilder.CreateChild("WaveBack", riseObj.transform, typeof(RawImage));
        UIKitBuilder.StretchFull(backObj.GetComponent<RectTransform>(), 0f, 0f, 0f, -4f);
        var backRaw = backObj.GetComponent<RawImage>();
        backRaw.raycastTarget = false;

        GameObject frontObj = UIKitBuilder.CreateChild("WaveFront", riseObj.transform, typeof(RawImage));
        UIKitBuilder.StretchFull(frontObj.GetComponent<RectTransform>());
        var frontRaw = frontObj.GetComponent<RawImage>();
        frontRaw.raycastTarget = false;

        // 3. Anti-aliased procedural handles + outline + specular streak overlay
        GameObject overlayObj = UIKitBuilder.CreateChild("FrameOverlay", root.transform, typeof(RawImage));
        UIKitBuilder.StretchFull(overlayObj.GetComponent<RectTransform>());
        var overlayRaw = overlayObj.GetComponent<RawImage>();
        overlayRaw.raycastTarget = false;

        var widget = root.GetComponent<UILiquidTrophy>();
        widget.Wire(maskImg, riseRect, backRaw, frontRaw, overlayRaw, sizePx);
        return widget;
    }

    private static ProgressScreenView.PillarRefs BuildPillarCard(
        Transform parent, string name, ProgressPillar pillar, string resetId,
        string defaultTitle, string defaultResetLabel, Sprite iconSprite,
        Color tintColor, Color accentColor, Color inkColor, UITheme theme, UIScaleConfig scale)
    {
        GameObject card = UIKitBuilder.CreateStickerCard(name, parent, theme, theme.ivory, theme.sandstoneLip, theme.sandstone, out RectTransform face, out _, 10f);
        var vlg = face.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(40, 40, 34, 34);
        vlg.spacing = 24f;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

        HorizontalLayoutGroup topRow = UIKitBuilder.CreateHRow("TopRow", face, 22f, TextAnchor.MiddleLeft);
        GameObject badgeObj = UIKitBuilder.CreateChild("IconBadge", topRow.transform, typeof(Image), typeof(LayoutElement));
        var bLe = badgeObj.GetComponent<LayoutElement>();
        bLe.minWidth = bLe.preferredWidth = 118f;
        bLe.minHeight = bLe.preferredHeight = 118f;
        var bBg = badgeObj.GetComponent<Image>();
        bBg.sprite = theme.cardSprite; bBg.type = Image.Type.Sliced; bBg.color = tintColor; bBg.raycastTarget = false;

        GameObject bBorder = UIKitBuilder.CreateChild("Border", badgeObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(bBorder.GetComponent<RectTransform>());
        var bBorderImg = bBorder.GetComponent<Image>();
        bBorderImg.sprite = theme.cardOutlineSprite; bBorderImg.type = Image.Type.Sliced; bBorderImg.color = accentColor; bBorderImg.raycastTarget = false;

        Image iconImg = UIKitBuilder.CreateIconGlyph("Icon", badgeObj.transform, iconSprite, inkColor, 58f);
        iconImg.rectTransform.anchorMin = iconImg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        iconImg.rectTransform.anchoredPosition = Vector2.zero;

        TMP_Text titleLbl = UIKitBuilder.CreateLabel("Title", topRow.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Left, defaultTitle, true, scale, theme);
        titleLbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

        GameObject chkObj = UIKitBuilder.CreateChild("CompleteCheck", topRow.transform, typeof(Image), typeof(LayoutElement));
        var cLe = chkObj.GetComponent<LayoutElement>();
        cLe.minWidth = cLe.preferredWidth = 58f;
        cLe.minHeight = cLe.preferredHeight = 58f;
        var chkBg = chkObj.GetComponent<Image>();
        chkBg.sprite = theme.circleSprite; chkBg.preserveAspect = true; chkBg.color = theme.moss; chkBg.raycastTarget = false;
        Image chkGlyph = UIKitBuilder.CreateIconGlyph("Check", chkObj.transform, theme.iconCheck, Color.white, 34f);
        chkGlyph.rectTransform.anchorMin = chkGlyph.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        chkGlyph.rectTransform.anchoredPosition = Vector2.zero;
        chkObj.SetActive(false);

        TMP_Text ratioLbl = UIKitBuilder.CreateLabel("Ratio", topRow.transform, theme.fontBold, theme.labelSize, inkColor, TextAlignmentOptions.Right, "0 / 6", false, scale, theme);

        UIMaskedFillBar bar = UIKitBuilder.CreateMaskedFillBar("FillBar", face, theme, 44f, theme.sandstone, accentColor);

        HorizontalLayoutGroup resetRow = UIKitBuilder.CreateHRow("ResetRow", face, 0f, TextAnchor.MiddleRight);
        GameObject resetObj = UIKitBuilder.CreateChild("ResetLink", resetRow.transform, typeof(Image), typeof(Button), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(UIButtonVisual));
        var rHit = resetObj.GetComponent<Image>();
        rHit.color = Color.clear; rHit.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(resetObj.GetComponent<Button>(), rHit);
        var rLe = resetObj.GetComponent<LayoutElement>();
        rLe.minHeight = 96f;
        var rHlg = resetObj.GetComponent<HorizontalLayoutGroup>();
        rHlg.padding = new RectOffset(20, 4, 8, 8);
        rHlg.spacing = 12f;
        rHlg.childAlignment = TextAnchor.MiddleRight;
        rHlg.childControlWidth = true; rHlg.childControlHeight = true;
        rHlg.childForceExpandWidth = false; rHlg.childForceExpandHeight = false;
        Image rIcon = UIKitBuilder.CreateIconGlyph("Icon", resetObj.transform, theme.iconReset, theme.brickDark, 38f);
        TMP_Text rLbl = UIKitBuilder.CreateLabel("Label", resetObj.transform, theme.fontBold, theme.captionSize, theme.brickDark, TextAlignmentOptions.Right, defaultResetLabel, false, scale, theme);
        var rVis = resetObj.GetComponent<UIButtonVisual>();
        rVis.Wire(resetObj.GetComponent<Button>(), null, null, rIcon, rLbl, null, null, resetObj.GetComponent<CanvasGroup>());
        rVis.ConfigureColors(Color.clear, theme.brickDark, Color.clear, theme.brickDark, Color.clear);
        rVis.ConfigureDisabledColors(Color.clear, theme.disabledInk);
        rVis.WireSticker(null, null, UIButtonVisual.PressStyle.BorderlessTap, null);

        return new ProgressScreenView.PillarRefs
        {
            pillar = pillar,
            resetId = resetId,
            iconBadgeBg = bBg,
            iconBadgeBorder = bBorderImg,
            iconGlyph = iconImg,
            titleLabel = titleLbl,
            completeCheckBadge = chkObj,
            ratioLabel = ratioLbl,
            fillBar = bar,
            resetButton = rVis
        };
    }

    private static QuizScreenView.OptionTileRefs BuildQuizOptionTile(Transform parent, int index, UITheme theme, UIScaleConfig scale)
    {
        GameObject wrap = UIKitBuilder.CreateChild($"OptionWrap_{index}", parent, typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        var wLe = wrap.GetComponent<LayoutElement>();
        wLe.minHeight = wLe.preferredHeight = 338f;
        wLe.flexibleWidth = 1f;
        var wVlg = wrap.GetComponent<VerticalLayoutGroup>();
        wVlg.childControlWidth = true; wVlg.childControlHeight = true;
        wVlg.childForceExpandWidth = true; wVlg.childForceExpandHeight = true;

        const float lipPx = 14f;
        GameObject btnObj = UIKitBuilder.CreateChild($"OptionTile_{index}", wrap.transform, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(UIButtonVisual));
        var hit = btnObj.GetComponent<Image>();
        hit.color = Color.clear; hit.canvasRenderer.cullTransparentMesh = false;
        UIKitBuilder.ConfigureNoNavButton(btnObj.GetComponent<Button>(), hit);

        GameObject lipObj = UIKitBuilder.CreateChild("Lip", btnObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite; lipImg.type = Image.Type.Sliced; lipImg.color = theme.sandstoneLip; lipImg.raycastTarget = false;

        GameObject faceObj = UIKitBuilder.CreateChild("Face", btnObj.transform, typeof(RectTransform));
        var faceRect = faceObj.GetComponent<RectTransform>();
        UIKitBuilder.StretchFull(faceRect, 0f, lipPx, 0f, 0f);

        GameObject fillObj = UIKitBuilder.CreateChild("Fill", faceObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(fillObj.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
        var fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = theme.cardSprite; fillImg.type = Image.Type.Sliced; fillImg.color = theme.ivory; fillImg.raycastTarget = false;

        GameObject borderObj = UIKitBuilder.CreateChild("Border", faceObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(borderObj.GetComponent<RectTransform>());
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite; borderImg.type = Image.Type.Sliced; borderImg.color = theme.sandstone; borderImg.raycastTarget = false;

        TMP_Text label = UIKitBuilder.CreateLabel("Label", faceObj.transform, theme.fontBold, theme.labelSize, theme.espresso, TextAlignmentOptions.Center, $"Option {index + 1}", true, scale, theme);
        UIKitBuilder.StretchFull(label.rectTransform, 36f, 28f, 36f, 28f);

        var vis = btnObj.GetComponent<UIButtonVisual>();
        vis.Wire(btnObj.GetComponent<Button>(), fillImg, borderImg, null, label, null, null, btnObj.GetComponent<CanvasGroup>());
        vis.ConfigureColors(theme.ivory, theme.espresso, theme.ivory, theme.espresso, theme.sandstone, theme.sandstoneLip);
        vis.ConfigureDisabledColors(theme.ivory, theme.espresso);
        vis.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, theme.sandstoneLip);

        return new QuizScreenView.OptionTileRefs
        {
            revealWrap = wrap.GetComponent<RectTransform>(),
            revealGroup = wrap.GetComponent<CanvasGroup>(),
            buttonVisual = vis,
            fillImage = fillImg,
            borderImage = borderImg,
            lipImage = lipImg,
            label = label
        };
    }

    private static QuizScreenView.FeedbackDrawerRefs BuildFeedbackDrawer(Transform parent, UITheme theme, UIScaleConfig scale)
    {
        GameObject drawer = UIKitBuilder.CreateChild("FeedbackDrawer", parent, typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup), typeof(LayoutElement));
        drawer.GetComponent<LayoutElement>().ignoreLayout = true;
        var rect = drawer.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, 470f);

        var bg = drawer.GetComponent<Image>();
        bg.color = theme.mossWash;

        GameObject topBorderObj = UIKitBuilder.CreateChild("TopBorder", drawer.transform, typeof(Image), typeof(LayoutElement));
        topBorderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        var tbRect = topBorderObj.GetComponent<RectTransform>();
        tbRect.anchorMin = new Vector2(0f, 1f); tbRect.anchorMax = new Vector2(1f, 1f); tbRect.pivot = new Vector2(0.5f, 1f);
        tbRect.sizeDelta = new Vector2(0f, 8f);
        var tbImg = topBorderObj.GetComponent<Image>();
        tbImg.color = theme.moss; tbImg.raycastTarget = false;

        var vlg = drawer.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(74, 74, 48, 64);
        vlg.spacing = 24f;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;

        HorizontalLayoutGroup hdr = UIKitBuilder.CreateHRow("Header", drawer.transform, 20f, TextAnchor.MiddleLeft);
        Image icon = UIKitBuilder.CreateIconGlyph("StatusIcon", hdr.transform, theme.iconCheckFilled, Color.white, 80f);
        TMP_Text title = UIKitBuilder.CreateLabel("Title", hdr.transform, theme.fontDisplay, theme.headingSize, theme.mossDark, TextAlignmentOptions.Left, "Correct!", false, scale, theme);
        Image inlineHeart = UIKitBuilder.CreateIconGlyph("InlineHeart", hdr.transform, theme.iconHeartFull, theme.brickDark, 48f);
        inlineHeart.gameObject.SetActive(false);

        TMP_Text explanation = UIKitBuilder.CreateLabel("Explanation", drawer.transform, theme.fontRegular, theme.bodySize, theme.espresso, TextAlignmentOptions.Left, "Explanation copy appears here.", true, scale, theme);
        explanation.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

        UIButtonVisual nextBtn = UIKitBuilder.CreateStickerButton("FeedbackNextBtn", drawer.transform, theme, scale, theme.moss, theme.mossDark, Color.white, "CONTINUE", null, 360f, 148f, theme.moss);
        nextBtn.Label.fontStyle = FontStyles.UpperCase;

        drawer.SetActive(false);
        return new QuizScreenView.FeedbackDrawerRefs
        {
            root = drawer,
            rect = rect,
            group = drawer.GetComponent<CanvasGroup>(),
            background = bg,
            topBorder = tbImg,
            icon = icon,
            titleLabel = title,
            inlineHeartIcon = inlineHeart,
            explanationLabel = explanation,
            nextButton = nextBtn
        };
    }

    private static QuizScreenView.HeroBadgeSlotRefs BuildArchedHeroBadge(Transform parent, string name, Sprite bakedSprite, float sizePx, float liftYPx)
    {
        GameObject holder = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(LayoutElement));
        var hLe = holder.GetComponent<LayoutElement>();
        hLe.minWidth = hLe.preferredWidth = sizePx;
        hLe.minHeight = hLe.preferredHeight = sizePx + liftYPx;

        GameObject inner = UIKitBuilder.CreateChild("Graphic", holder.transform, typeof(Image), typeof(CanvasGroup));
        var rect = inner.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(sizePx, sizePx);
        rect.anchoredPosition = new Vector2(0f, sizePx * 0.5f + liftYPx);

        // Baked multi-color star/heart sprite: keep Color.white!
        var img = inner.GetComponent<Image>();
        img.sprite = bakedSprite;
        img.preserveAspect = true;
        img.color = Color.white;
        img.raycastTarget = false;

        return new QuizScreenView.HeroBadgeSlotRefs
        {
            rect = rect,
            group = inner.GetComponent<CanvasGroup>(),
            image = img
        };
    }

    private static void BuildInfoChip(
        Transform parent, string name, Sprite iconSprite, Color bg, Color border, Color ink,
        string text, UITheme theme, UIScaleConfig scale,
        out RectTransform rect, out CanvasGroup group, out TMP_Text label)
    {
        GameObject chip = UIKitBuilder.CreateChild(name, parent, typeof(Image), typeof(CanvasGroup), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        rect = chip.GetComponent<RectTransform>();
        group = chip.GetComponent<CanvasGroup>();
        var bgImg = chip.GetComponent<Image>();
        bgImg.sprite = theme.cardSprite; bgImg.type = Image.Type.Sliced; bgImg.color = bg; bgImg.raycastTarget = false;

        GameObject bObj = UIKitBuilder.CreateChild("Border", chip.transform, typeof(Image), typeof(LayoutElement));
        bObj.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(bObj.GetComponent<RectTransform>());
        var bImg = bObj.GetComponent<Image>();
        bImg.sprite = theme.cardOutlineSprite; bImg.type = Image.Type.Sliced; bImg.color = border; bImg.raycastTarget = false;

        var hlg = chip.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(28, 28, 16, 16);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true; hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false; hlg.childForceExpandHeight = false;

        UIKitBuilder.CreateIconGlyph("Icon", chip.transform, iconSprite, ink, 40f);
        label = UIKitBuilder.CreateLabel("Label", chip.transform, theme.fontBold, theme.captionSize, ink, TextAlignmentOptions.Center, text, false, scale, theme);
    }

    private static GameObject CreateStageRoot(string name, Transform parent, float sidePad, float bottomPad)
    {
        GameObject go = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(VerticalLayoutGroup));
        UIKitBuilder.StretchFull(go.GetComponent<RectTransform>());
        var vlg = go.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(Mathf.RoundToInt(sidePad), Mathf.RoundToInt(sidePad), 32, Mathf.RoundToInt(bottomPad));
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        return go;
    }

    private static GameObject CreateCenteredBox(string name, Transform parent, float w, float h, out CanvasGroup group)
    {
        GameObject wrap = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(LayoutElement));
        var le = wrap.GetComponent<LayoutElement>();
        le.minHeight = le.preferredHeight = h;
        GameObject box = UIKitBuilder.CreateChild("Box", wrap.transform, typeof(RectTransform), typeof(CanvasGroup));
        var r = box.GetComponent<RectTransform>();
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.sizeDelta = new Vector2(w, h);
        group = box.GetComponent<CanvasGroup>();
        return box;
    }

    private static GameObject CreateButtonWrap(string name, Transform parent, out CanvasGroup group)
    {
        GameObject wrap = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
        group = wrap.GetComponent<CanvasGroup>();
        var vlg = wrap.GetComponent<VerticalLayoutGroup>();
        vlg.childControlWidth = true; vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true; vlg.childForceExpandHeight = false;
        return wrap;
    }

    private static GameObject SaveModulePrefab(GameObject obj, string assetPath)
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(obj, assetPath);
        Object.DestroyImmediate(obj);
        return prefab;
    }

    private static void WireRootHudFromModules(
        Transform safe,
        GameObject scanPrefab, GameObject hotspotPrefab, GameObject activePrefab,
        GameObject partsPrefab, GameObject condPrefab, GameObject galleryPrefab,
        GameObject quizPrefab, GameObject progressPrefab, GameObject tabPrefab,
        GameObject comparePrefab, GameObject helpPrefab, GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio,
        OutsideTapDismissController dismiss, PlantARViewportController viewport)
    {
        // Exact 12-layer SafeArea sibling z-order:
        // BottomTabBar sits above Gallery/Quiz/Progress and below Comparison/Help/ToastOverlay.
        GameObject scan = (GameObject)PrefabUtility.InstantiatePrefab(scanPrefab, safe);
        GameObject hotspot = (GameObject)PrefabUtility.InstantiatePrefab(hotspotPrefab, safe);
        GameObject active = (GameObject)PrefabUtility.InstantiatePrefab(activePrefab, safe);
        GameObject parts = (GameObject)PrefabUtility.InstantiatePrefab(partsPrefab, safe);
        GameObject cond = (GameObject)PrefabUtility.InstantiatePrefab(condPrefab, safe);
        GameObject gallery = (GameObject)PrefabUtility.InstantiatePrefab(galleryPrefab, safe);
        GameObject quiz = (GameObject)PrefabUtility.InstantiatePrefab(quizPrefab, safe);
        GameObject progress = (GameObject)PrefabUtility.InstantiatePrefab(progressPrefab, safe);
        GameObject tab = (GameObject)PrefabUtility.InstantiatePrefab(tabPrefab, safe);
        GameObject compare = (GameObject)PrefabUtility.InstantiatePrefab(comparePrefab, safe);
        GameObject help = (GameObject)PrefabUtility.InstantiatePrefab(helpPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        var partsFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/PartsFab") as RectTransform;
        var condFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/ConditionsFab") as RectTransform;
        var tabBarView = tab.GetComponent<BottomTabBarView>();

        BindField(scan.GetComponent<ScanOverlayView>(), "coordinator", coord);
        BindField(tabBarView, "coordinator", coord);
        BindField(help.GetComponent<HelpScreenView>(), "coordinator", coord);
        BindField(toast.GetComponent<ToastOverlayView>(), "coordinator", coord);

        hotspot.GetComponent<HotspotLayerView>().BindRuntimeServices(coord, viewport, dismiss);
        active.GetComponent<ActiveARHudView>().BindRuntimeCoordinator(coord);
        active.GetComponent<ZoomSliderDrawerView>().BindRuntimeServices(coord, dismiss);
        parts.GetComponent<PartsSheetView>().BindRuntimeServices(coord, dismiss, partsFabRect);
        cond.GetComponent<ConditionsSheetView>().BindRuntimeServices(coord, dismiss, condFabRect);
        gallery.GetComponent<GalleryScreenView>().BindRuntimeCoordinator(coord);
        compare.GetComponent<ComparisonScreenView>().BindRuntimeCoordinator(coord);
        quiz.GetComponent<QuizScreenView>().BindRuntimeServices(coord, tabBarView);
        progress.GetComponent<ProgressScreenView>().BindRuntimeCoordinator(coord);

        foreach (UIAccordionItem acc in help.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
        foreach (UIAccordionItem acc in active.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
        foreach (UIAccordionItem acc in parts.GetComponentsInChildren<UIAccordionItem>(true))
            BindField(acc, "audioPlayer", audio);
    }

    private static void BindField(Object target, string propertyName, Object value)
    {
        if (target == null) return;
        var so = new SerializedObject(target);
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void WireIntoScene(UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds)
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        GameObject[] roots = scene.GetRootGameObjects();
        BeanImageTracker tracker = roots.SelectMany(r => r.GetComponentsInChildren<BeanImageTracker>(true)).Single();

        if (Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Length == 0)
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

    private static void VerifyPhase5Instance(UITheme theme)
    {
        GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RootCanvasPrefabPath)
            ?? throw new InvalidOperationException($"Missing {RootCanvasPrefabPath}");
        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(hudPrefab);

        try
        {
            var canvas = instance.GetComponent<Canvas>();
            var coord = instance.GetComponent<PlantARHudCoordinator>();
            var results = instance.GetComponent<ExperimentResultManager>();
            var store = instance.GetComponent<PlayerProgressStore>();
            var quiz = instance.GetComponentInChildren<QuizScreenView>(true);
            var progress = instance.GetComponentInChildren<ProgressScreenView>(true);
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var toast = instance.GetComponentInChildren<ToastOverlayView>(true);

            Invoke(store, "Awake");
            Invoke(coord, "Awake");
            Invoke(quiz, "Awake");
            Invoke(progress, "Awake");
            Invoke(toast, "Awake");

            Invoke(coord, "OnEnable");
            Invoke(quiz, "OnEnable");
            Invoke(progress, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(toast, "OnEnable");

            var tabBarRoot = tabBar.transform.Find("TabBarRoot")?.gameObject
                ?? throw new InvalidOperationException("BottomTabBar missing TabBarRoot.");

            // Seed 1 result so Quiz tab is unlocked.
            results.RestoreResults(new List<ExperimentResult>
            {
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout Formation", 35.2f, 56.7f, 100f, new Color32(74, 124, 56, 255), "Healthy.")
            });

            // ---- Check 1: Quiz Confirm (BottomTabBar visible) ----
            coord.SetActiveTab(AppTab.Quiz);
            quiz.EnterStageForVerification(QuizStage.Confirm);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Quiz:Confirm.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.StartButton, quiz.NotNowButton);
            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_confirm.png", theme.parchment);

            // ---- Check 2: Quiz Review (BottomTabBar visible) ----
            store.RecordQuizCompletion(980, 9, QuizScreenView.GetTotalQuestionCount(), 28, 2, false);
            quiz.EnterStageForVerification(QuizStage.Review);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Quiz:Review.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.ReviewTryAgainButton, quiz.ReviewBackButton);
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_review.png", theme.parchment);

            // ---- Check 3: Quiz Playing (BottomTabBar MUST hide!) ----
            quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: false);
            if (tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar MUST be hidden on Quiz:Playing.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.ExitButton, quiz.OptionButtons[0], quiz.OptionButtons[1], quiz.OptionButtons[2], quiz.OptionButtons[3]);

            // Assert Exit raises destructive ConfirmDialogRequest
            ConfirmDialogRequest exitReq = null;
            Action<ConfirmDialogRequest> exitHandler = r => exitReq = r;
            coord.ConfirmRequested += exitHandler;
            try
            {
                quiz.ExitButton.onClick.Invoke();
                if (exitReq == null || !exitReq.IsDestructive)
                    throw new InvalidOperationException("[Phase5] Quiz Exit button must raise destructive ConfirmDialogRequest.");
            }
            finally { coord.ConfirmRequested -= exitHandler; }
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_playing.png", theme.parchment);

            // ---- Check 4: Quiz Feedback Drawer (Correct + tiles HardDisabled!) ----
            quiz.EnterStageForVerification(QuizStage.Playing, answerCorrectly: true);
            if (!quiz.IsAnswered)
                throw new InvalidOperationException("[Phase5] Quiz should be in answered state.");
            foreach (Button ob in quiz.OptionButtons)
            {
                if (ob.interactable)
                    throw new InvalidOperationException("[Phase5] Answered Quiz option tiles must be HardDisabled.");
            }
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.FeedbackNextButton);
            string p4 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_feedback_correct.png", theme.parchment);

            // ---- Check 5: Quiz Out of Lives (BottomTabBar visible) ----
            quiz.EnterStageForVerification(QuizStage.OutOfLives);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Quiz:OutOfLives.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.OutOfLivesTryAgainButton, quiz.OutOfLivesBackButton);
            string p5 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_out_of_lives.png", theme.parchment);

            // ---- Check 6: Quiz Summary (BottomTabBar visible) ----
            quiz.EnterStageForVerification(QuizStage.Summary);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Quiz:Summary.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, quiz.SummaryTryAgainButton, quiz.SummaryBackButton);
            string p6 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_quiz_summary.png", theme.parchment);

            // ---- Check 7: Progress 0% (Reset buttons SoftLocked!) ----
            store.ResetPillar(ProgressPillar.All, results);
            coord.SetActiveTab(AppTab.Progress);
            progress.RefreshView(animate: false);
            if (!tabBarRoot.activeSelf)
                throw new InvalidOperationException("[Phase5] BottomTabBar must be visible on Progress.");
            if (progress.ResetAllButton.GetComponent<UIButtonVisual>().CurrentState != UIButtonVisual.InteractionState.SoftLocked)
                throw new InvalidOperationException("[Phase5] Reset All Progress must be SoftLocked at 0%.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, progress.CelebrateButton, progress.ResetAllButton);

            // Assert Celebrate button raises CelebrationRequested
            CelebrationRequest celReq = null;
            Action<CelebrationRequest> celHandler = r => celReq = r;
            coord.CelebrationRequested += celHandler;
            try
            {
                progress.CelebrateButton.onClick.Invoke();
                if (celReq == null)
                    throw new InvalidOperationException("[Phase5] Progress Celebrate button must invoke CelebrationRequested.");
            }
            finally { coord.CelebrationRequested -= celHandler; }
            string p7 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_progress_0pct.png", theme.parchment);

            // ---- Check 8: Progress 100% (All mastered!) ----
            results.RestoreResults(new List<ExperimentResult>
            {
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout", 35f, 56f, 100f, theme.moss, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.NoLight, 10f, 5, 1f, 4, "Sprout", 35f, 73f, 40f, theme.leafPale, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.AdequateLight, 10f, 5, 0.6f, 2, "Radicle", 18f, 0f, null, null, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.ExcessWater, LightCondition.NoLight, 10f, 5, 0.6f, 2, "Radicle", 18f, 0f, null, null, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.AdequateLight, 10f, 5, 0f, 0, "Dormant", 0f, 0f, null, null, "ok"),
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.NoWater, LightCondition.NoLight, 10f, 5, 0f, 0, "Dormant", 0f, 0f, null, null, "ok")
            });
            string[] partIds = { "SeedCoat", "Root", "LateralRoots", "Hypocotyl", "Cotyledons" };
            foreach (string id in partIds) store.MarkPartExplored(id, out _, out _);
            int totalQ = QuizScreenView.GetTotalQuestionCount();
            store.RecordQuizCompletion(2270, totalQ, totalQ, 18, 3, true);
            progress.RefreshView(animate: false);
            if (progress.OverallPercent != 100 || !progress.HeroSubtitleText.Contains("All milestones mastered"))
                throw new InvalidOperationException($"[Phase5] Expected 100% mastered Progress, got {progress.OverallPercent}% ('{progress.HeroSubtitleText}').");
            string p8 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase5_progress_100pct.png", theme.parchment);

            Debug.Log($"[Phase5 Gate] PASS — 8 Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}\n  - {p4}\n  - {p5}\n  - {p6}\n  - {p7}\n  - {p8}");
            EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p1));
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

## Step 5.7 — Run Phase 5 Verification Gate & Visual Inspection

1. Wait for Unity to finish compiling (**0** errors in Console).
2. Click **`PlantGrowth → UI → Phase 5 - Build and Verify Gate`**.
3. Confirm Console prints **`[Phase5 Gate] PASS`** and inspect all **8** `1280×2772` PNGs in `Tools/VerificationCaptures/` side-by-side with `plant_growth_design_system_preview.html`:
   - **`phase5_quiz_confirm.png`:** Unified Chestnut `"Mung Bean Quiz"` Parchment header, unboxed `176×176` `iconQuizHero` clipboard, `"Ready for the Quiz?"`, 3 color-coded chips (`3 Lives`, `{N} Qs`, `Timed`), Chestnut `"START QUIZ"`, Ivory `"NOT NOW"`, and visible `BottomTabBar`.
   - **`phase5_quiz_review.png`:** Unboxed `176×176` `iconTrophyHero`, `"Welcome Back!"`, equal-width `Last Attempt` (Ivory, **no `"pts"`**) & `Best Score` (Sand Wash / Chestnut), `"TRY AGAIN"` & `"BACK TO AR"`, and visible `BottomTabBar`.
   - **`phase5_quiz_playing.png`:** **`BottomTabBar` hidden**, `74 uPx` horizontal margins, `ExitBtn` left, chunky `52 uPx` Chestnut progress bar with `14 uPx` Caramel inner highlight stripe, 3 red hearts right, crisp question heading, and `2×2` equal-width Ivory sticker tiles (no A/B/C/D labels).
   - **`phase5_quiz_feedback_correct.png`:** Selected tile Moss Wash + Moss border, remaining unselected tiles dimmed to `0.55` alpha (`HardDisabled`), slide-up Moss Wash `FeedbackDrawer` with baked `iconCheckFilled` badge, `"Correct!"`, explanation copy, and Moss `"CONTINUE"` CTA.
   - **`phase5_quiz_out_of_lives.png`:** Brick Red bordered Ivory card, 3 arched cracked hearts (`192/228/192 uPx`, center raised), `"Out of Lives"` + progress text, `"TRY AGAIN"` & `"BACK TO AR"`, and visible `BottomTabBar`.
   - **`phase5_quiz_summary.png`:** Sand Wash card with Chestnut border, 3 arched golden stars (`192/228/192 uPx`, center raised), bold `132 uPx` score (**no `"pts"`**), accuracy/time/lives row, full-width Ivory `"Best Score"` card, `"TRY AGAIN"` & `"BACK TO AR"`, and visible `BottomTabBar`.
   - **`phase5_progress_0pct.png`:** `"Overall Progress"` + `"Celebrate"` header, Sand Wash hero card with empty `LiquidTrophy` (visible handles, outline, glossy highlight streak), `0%`, 3 pillar cards at `0`, muted `SoftLocked` reset links & `"RESET ALL PROGRESS"` button, and visible `BottomTabBar`.
   - **`phase5_progress_100pct.png`:** Full golden wave-filled `LiquidTrophy`, `100%` + `"All milestones mastered!"`, 3 full progress bars with green check circles, active Brick Red reset links & `"RESET ALL PROGRESS"` button, and visible `BottomTabBar`.

---

## Step 5.8 — Live Play Mode Smoke Test

Press **Play** in Unity Editor (with [AR_BeanTracking.unity](file:///D:/20261/__AR_Capstone_Project/PlantGrowth_AR/Assets/Scenes/Main/AR_BeanTracking.unity) open) and verify end-to-end:

1. **Quiz Unlock:** With `0/6` conditions saved, tap the locked `Quiz` tab — confirm the `"Save 1 condition first to unlock Quiz"` toast fires. Save `1` condition, then tap `Quiz`.
2. **Confirm → Playing Transition:** Confirm `"Ready for the Quiz?"` animates in sequentially (`0.06s`–`0.60s`). Tap `START QUIZ` — confirm `BottomTabBar` hides, question mask-reveals (`0.48s`), and 4 option tiles stagger up (`0.30s+`).
3. **Correct & Wrong Feedback + Shake:** Answer one question incorrectly — confirm horizontal shake (`±22 uPx`), red brick styling, heart decrement, descending feedback audio, and red slide-up drawer (`"Not quite · −1 [heart]"`). Answer correctly — confirm ascending triad chime, Moss styling, `HardDisabled` locked tiles, and green slide-up drawer.
4. **Exit Confirmation:** Tap `ExitBtn` mid-quiz — confirm it cleanly returns to `Review` (or opens `ConfirmDialog` once Phase 6 is mounted) with all coroutines/audio cancelled and `BottomTabBar` restored.
5. **Summary Choreography & `2.35s` Celebration:** Complete a perfect run — verify 3 arched stars pop with chimes (`0.12/0.38/0.64s`), score rolls up (`1.16s`–`1.74s`) with rising ticks + landing chime, Best Score & actions reveal (`1.42s` / `1.82s`), and mastery celebration triggers at **`2.35s`**. Leave Summary before `2.35s` on a second run to verify cancellation stops any delayed popup.
6. **Out of Lives:** Deliberately miss 3 questions — verify 3 arched cracked hearts wobble in sync with descending notes (`0.12/0.36/0.60s`) and `BottomTabBar` reappears.
7. **Review Return:** Switch away from Quiz and return — confirm `Review` opens with your `Last Attempt` & `Best Score` persisted via `PlayerProgressStore`.
8. **Progress Liquid Trophy & Resets:** Open the `Progress` tab — confirm liquid waves counter-scroll continuously inside the trophy mask and rise smoothly on entry (`0.72s`). Test `Celebrate`, individual pillar resets (`Reset conditions`, `Reset parts`, `Reset quiz`), and `Reset All Progress`, verifying `0%` reverts reset buttons to `SoftLocked`.

Once Step 5.7 and Step 5.8 pass cleanly, you are ready for **Phase 6 (System States `View 15`, Global Modals `View 16`, & Editor Preview Switcher)**!
