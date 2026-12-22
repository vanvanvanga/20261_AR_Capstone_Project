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
/// Builds modular Phase 6 prefabs (Screen_SystemModalLayer, Screen_ConfirmDialog, Screen_CelebrationModal),
/// reassembles PlantARHudCanvas.prefab in exact 15-layer SafeArea z-order preserving all Phase 2–5 bindings,
/// mounts PlantARDevShortcuts, re-wires AR_BeanTracking.unity cleanly (startup: ScanOverlay only),
/// and executes the automated 6-capture Phase 6 Verification Gate.
/// </summary>
public static class BuildPhase6SystemModals
{
    private const string ScenePath = "Assets/Scenes/Main/AR_BeanTracking.unity";
    private const string ThemePath = "Assets/UI/PlantGrowth/PlantGrowthUITheme.asset";
    private const string TextPath = "Assets/UI/PlantGrowth/PlantGrowthUIText.asset";
    private const string ScalePath = "Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset";
    private const string SoundPath = "Assets/UI/PlantGrowth/PlantGrowthUISounds.asset";
    private const string ScreensFolder = "Assets/Prefabs/UI/PlantGrowth/Screens";
    private const string RootCanvasPrefabPath = "Assets/Prefabs/UI/PlantGrowth/PlantARHudCanvas.prefab";

    [MenuItem("PlantGrowth/UI/Phase 6 - Build and Verify Gate")]
    public static void BuildAndVerifyPhase6()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 6 Build & Verify in Edit Mode.");

        BuildUIFoundation.VerifyFoundation();

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath)
            ?? throw new InvalidOperationException($"Missing {ThemePath}");
        UITextCatalog text = AssetDatabase.LoadAssetAtPath<UITextCatalog>(TextPath)
            ?? throw new InvalidOperationException($"Missing {TextPath}");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>(ScalePath)
            ?? throw new InvalidOperationException($"Missing {ScalePath}");
        UISoundCatalog sounds = AssetDatabase.LoadAssetAtPath<UISoundCatalog>(SoundPath)
            ?? throw new InvalidOperationException($"Missing {SoundPath}");

        // Require all 12 Phase 2–5 modular prefabs.
        GameObject scanPrefab = RequirePrefab(ScreensFolder + "/Screen_ScanOverlay.prefab");
        GameObject hotspotPrefab = RequirePrefab(ScreensFolder + "/Screen_HotspotLayer.prefab");
        GameObject activePrefab = RequirePrefab(ScreensFolder + "/Screen_ActiveARHud.prefab");
        GameObject partsPrefab = RequirePrefab(ScreensFolder + "/Screen_PartsSheet.prefab");
        GameObject condPrefab = RequirePrefab(ScreensFolder + "/Screen_ConditionsSheet.prefab");
        GameObject galleryPrefab = RequirePrefab(ScreensFolder + "/Screen_Gallery.prefab");
        GameObject quizPrefab = RequirePrefab(ScreensFolder + "/Screen_Quiz.prefab");
        GameObject progressPrefab = RequirePrefab(ScreensFolder + "/Screen_Progress.prefab");
        GameObject tabPrefab = RequirePrefab(ScreensFolder + "/Widget_BottomTabBar.prefab");
        GameObject comparePrefab = RequirePrefab(ScreensFolder + "/Screen_Comparison.prefab");
        GameObject helpPrefab = RequirePrefab(ScreensFolder + "/Screen_Help.prefab");
        GameObject toastPrefab = RequirePrefab(ScreensFolder + "/Widget_ToastOverlay.prefab");

        theme.ApplyScaleConfig(scale);

        // 1. Author standalone Phase 6 modular prefabs inside a clean temporary stage canvas.
        GameObject tempCanvas = CreateRootCanvasShell("TempPhase6Stage", theme, text, scale, sounds,
            out Transform safe, out PlantARHudCoordinator coord, out _, out _, out _, out _);
        try
        {
            GameObject systemPrefab = SaveModulePrefab(BuildSystemModalLayer(safe, coord, theme, scale), ScreensFolder + "/Screen_SystemModalLayer.prefab");
            GameObject confirmPrefab = SaveModulePrefab(BuildConfirmDialog(safe, coord, theme, scale), ScreensFolder + "/Screen_ConfirmDialog.prefab");
            GameObject celPrefab = SaveModulePrefab(BuildCelebrationModal(safe, coord, theme, scale), ScreensFolder + "/Screen_CelebrationModal.prefab");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2. Reassemble PlantARHudCanvas.prefab in exact 15-layer z-order inside SafeArea:
            // ScanOverlay -> HotspotLayer -> ActiveARHud -> PartsSheet -> ConditionsSheet -> Gallery
            // -> Quiz -> Progress -> BottomTabBar -> Comparison -> Help
            // -> SystemModalLayer -> ConfirmDialog -> CelebrationModal -> ToastOverlay
            GameObject hudCanvas = CreateRootCanvasShell("PlantARHudCanvas", theme, text, scale, sounds,
                out Transform hudSafe, out PlantARHudCoordinator hudCoord, out UIAudioPlayer hudAudio,
                out OutsideTapDismissController hudDismiss, out PlantARViewportController hudViewport,
                out PlantARDevShortcuts hudShortcuts);
            try
            {
                WireRootHudFromModules(
                    hudSafe,
                    scanPrefab, hotspotPrefab, activePrefab, partsPrefab, condPrefab,
                    galleryPrefab, quizPrefab, progressPrefab, tabPrefab, comparePrefab, helpPrefab,
                    systemPrefab, confirmPrefab, celPrefab, toastPrefab,
                    hudCoord, hudAudio, hudDismiss, hudViewport, hudShortcuts);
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

        // 4. Execute full Phase 6 Verification Gate (6 PNG captures + containment + raycast + scrim/Rule#4 checks).
        VerifyPhase6Instance(theme);
    }

    private static GameObject RequirePrefab(string path) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(path)
        ?? throw new InvalidOperationException($"Missing required prefab at {path}. Run Phase 2–5 Gates first.");

    private static GameObject CreateRootCanvasShell(
        string name, UITheme theme, UITextCatalog text, UIScaleConfig scale, UISoundCatalog sounds,
        out Transform safeTransform, out PlantARHudCoordinator coord, out UIAudioPlayer audioPlayer,
        out OutsideTapDismissController dismiss, out PlantARViewportController viewport,
        out PlantARDevShortcuts devShortcuts)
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
            typeof(OutsideTapDismissController),
            typeof(PlantARDevShortcuts));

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
        devShortcuts = canvasObj.GetComponent<PlantARDevShortcuts>();

        coord.Wire(theme, text, null, results, audioPlayer, progress);
        coord.SetScaleConfig(scale);
        audioPlayer.Wire(audioSource, sounds);
        viewport.Wire(coord);

        GameObject backdropObj = UIKitBuilder.CreateChild("FullScreenBackdrop", canvasObj.transform, typeof(RectTransform), typeof(Image));
        UIKitBuilder.StretchFull(backdropObj.GetComponent<RectTransform>());
        var backdropImg = backdropObj.GetComponent<Image>();
        backdropImg.color = theme.parchment;
        backdropImg.raycastTarget = false;
        backdropObj.SetActive(false);
        coord.SetFullScreenBackdrop(backdropImg);

        GameObject safeObj = UIKitBuilder.CreateChild("SafeArea", canvasObj.transform, typeof(RectTransform), typeof(SafeArea));
        UIKitBuilder.StretchFull(safeObj.GetComponent<RectTransform>());
        var safeArea = safeObj.GetComponent<SafeArea>();
        safeArea.ReferenceOrientation = ScreenOrientation.Portrait;
        safeArea.Edges = SafeArea.SafeAreaMode.Top | SafeArea.SafeAreaMode.Right | SafeArea.SafeAreaMode.Bottom | SafeArea.SafeAreaMode.Left;
        safeTransform = safeObj.transform;
        return canvasObj;
    }

    // =========================================================================
    // VIEW 15 — SYSTEM MODAL LAYER
    // =========================================================================
    private static GameObject BuildSystemModalLayer(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_SystemModalLayer", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<SystemModalLayerView>();

        GameObject overlay = CreateScrimRoot("OverlayRoot", host.transform, theme.modalScrim, out CanvasGroup scrimCg, out Image scrimImg);
        var overlayVlg = overlay.AddComponent<VerticalLayoutGroup>();
        overlayVlg.padding = new RectOffset(74, 74, 74, 74);
        overlayVlg.childAlignment = TextAnchor.MiddleCenter;
        overlayVlg.childControlWidth = true;
        overlayVlg.childControlHeight = true;
        overlayVlg.childForceExpandWidth = true;
        overlayVlg.childForceExpandHeight = false;

        // 1. Permission Request Card
        GameObject permCard = BuildModalCard(overlay.transform, "PermissionRequestCard", theme, theme.ivory, theme.taupe, theme.taupe,
            out RectTransform permFace, out RectTransform permRect, out CanvasGroup permCg);
        HorizontalLayoutGroup permIconRow = UIKitBuilder.CreateHRow("IconRow", permFace, 0f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("CameraIcon", permIconRow.transform, theme.iconCamera, theme.chestnut, 92f);
        TMP_Text permTitle = UIKitBuilder.CreateLabel("Title", permFace, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "Camera Permission Required", true, scale, theme);
        TMP_Text permBody = UIKitBuilder.CreateLabel("Body", permFace, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "PlantGrowth AR needs camera access to detect the mung bean marker card and project the 3D seedling.", true, scale, theme);
        HorizontalLayoutGroup permBtns = UIKitBuilder.CreateHRow("Buttons", permFace, 24f, TextAnchor.MiddleCenter, expandW: true);
        UIButtonVisual dontAllowBtn = UIKitBuilder.CreateStickerButton("DontAllowBtn", permBtns.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "DON'T ALLOW", null, 200f, 162f, theme.taupe);
        dontAllowBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        dontAllowBtn.Label.fontStyle = FontStyles.UpperCase;
        UIButtonVisual allowBtn = UIKitBuilder.CreateStickerButton("AllowBtn", permBtns.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "ALLOW", null, 200f, 162f, theme.chestnut);
        allowBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        allowBtn.Label.fontStyle = FontStyles.UpperCase;

        // 2. Permission Denied Card
        GameObject deniedCard = BuildModalCard(overlay.transform, "PermissionDeniedCard", theme, theme.ivory, theme.taupe, theme.taupe,
            out RectTransform deniedFace, out RectTransform deniedRect, out CanvasGroup deniedCg);
        HorizontalLayoutGroup denIconRow = UIKitBuilder.CreateHRow("IconRow", deniedFace, 0f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("WarnIcon", denIconRow.transform, theme.iconWarning, theme.brickRed, 92f);
        TMP_Text deniedTitle = UIKitBuilder.CreateLabel("Title", deniedFace, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "Camera Access Denied", true, scale, theme);
        TMP_Text deniedBody = UIKitBuilder.CreateLabel("Body", deniedFace, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "To use AR, open Settings → Apps → PlantGrowth AR → Permissions → Camera → Allow while using the app.", true, scale, theme);
        UIButtonVisual deniedBtn = UIKitBuilder.CreateStickerButton("UnderstandBtn", deniedFace, theme, scale, theme.brickRed, theme.brickDark, Color.white, "I UNDERSTAND", null, 320f, 162f, theme.brickRed);
        deniedBtn.Label.fontStyle = FontStyles.UpperCase;

        // 3. AR Unsupported Card
        GameObject unsupCard = BuildModalCard(overlay.transform, "ARUnsupportedCard", theme, theme.ivory, theme.taupe, theme.taupe,
            out RectTransform unsupFace, out RectTransform unsupRect, out CanvasGroup unsupCg);
        HorizontalLayoutGroup unsIconRow = UIKitBuilder.CreateHRow("IconRow", unsupFace, 0f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("WarnIcon", unsIconRow.transform, theme.iconWarning, theme.honeyDark, 92f);
        TMP_Text unsupTitle = UIKitBuilder.CreateLabel("Title", unsupFace, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "AR Not Supported", true, scale, theme);
        TMP_Text unsupBody = UIKitBuilder.CreateLabel("Body", unsupFace, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "This device does not support ARCore camera tracking required for PlantGrowth AR.", true, scale, theme);
        UIButtonVisual unsupBtn = UIKitBuilder.CreateStickerButton("UnderstandBtn", unsupFace, theme, scale, theme.brickRed, theme.brickDark, Color.white, "I UNDERSTAND", null, 320f, 162f, theme.brickRed);
        unsupBtn.Label.fontStyle = FontStyles.UpperCase;

        // 4. Fullscreen Dark Roast App Exited Screen (ignores overlay VLG so it fills 100%)
        GameObject exited = UIKitBuilder.CreateChild("AppExitedScreen", overlay.transform, typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(LayoutElement));
        exited.GetComponent<LayoutElement>().ignoreLayout = true;
        UIKitBuilder.StretchFull(exited.GetComponent<RectTransform>());
        var exBg = exited.GetComponent<Image>();
        exBg.color = theme.darkRoast;
        exBg.raycastTarget = true;

        var exVlg = exited.AddComponent<VerticalLayoutGroup>();
        exVlg.padding = new RectOffset(96, 96, 96, 96);
        exVlg.spacing = 36f;
        exVlg.childAlignment = TextAnchor.MiddleCenter;
        exVlg.childControlWidth = true;
        exVlg.childControlHeight = true;
        exVlg.childForceExpandWidth = true;
        exVlg.childForceExpandHeight = false;

        HorizontalLayoutGroup exIconRow = UIKitBuilder.CreateHRow("IconRow", exited.transform, 0f, TextAnchor.MiddleCenter);
        UIKitBuilder.CreateIconGlyph("WarnIcon", exIconRow.transform, theme.iconWarning, theme.honeyGold, 112f);
        TMP_Text exTitle = UIKitBuilder.CreateLabel("Title", exited.transform, theme.fontDisplay, theme.titleSize, theme.ivory, TextAlignmentOptions.Center, "App Closed", true, scale, theme);
        TMP_Text exBody = UIKitBuilder.CreateLabel("Body", exited.transform, theme.fontRegular, theme.bodySize, theme.sandWash, TextAlignmentOptions.Center, "Camera permission is required to run PlantGrowth AR.", true, scale, theme);

        HorizontalLayoutGroup exBtnRow = UIKitBuilder.CreateHRow("ReopenRow", exited.transform, 0f, TextAnchor.MiddleCenter, controlW: true, controlH: true, expandW: false, expandH: false);
        UIButtonVisual reopenBtn = UIKitBuilder.CreateStickerButton("ReopenBtn", exBtnRow.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "REOPEN", null, 360f, 148f, theme.chestnut);
        reopenBtn.FaceRect.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(64, 64, 8, 8);
        reopenBtn.Label.fontStyle = FontStyles.UpperCase;
        reopenBtn.SetAutoFitWidth(true, 360f);

        permCard.SetActive(false);
        deniedCard.SetActive(false);
        unsupCard.SetActive(false);
        exited.SetActive(false);
        overlay.SetActive(false);

        view.WireCore(coord, overlay, scrimCg, scrimImg);
        view.WirePermissionCard(permCard, permRect, permCg, permTitle, permBody, allowBtn, dontAllowBtn);
        view.WireDeniedCard(deniedCard, deniedRect, deniedCg, deniedTitle, deniedBody, deniedBtn);
        view.WireUnsupportedCard(unsupCard, unsupRect, unsupCg, unsupTitle, unsupBody, unsupBtn);
        view.WireAppExitedScreen(exited, exited.GetComponent<CanvasGroup>(), exTitle, exBody, reopenBtn);
        return host;
    }

    // =========================================================================
    // VIEW 16a — CONFIRM DIALOG
    // =========================================================================
    private static GameObject BuildConfirmDialog(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_ConfirmDialog", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<ConfirmDialogView>();

        GameObject overlay = CreateScrimRoot("OverlayRoot", host.transform, theme.modalScrim, out CanvasGroup scrimCg, out Image scrimImg);
        var overlayVlg = overlay.AddComponent<VerticalLayoutGroup>();
        overlayVlg.padding = new RectOffset(74, 74, 74, 74);
        overlayVlg.childAlignment = TextAnchor.MiddleCenter;
        overlayVlg.childControlWidth = true;
        overlayVlg.childControlHeight = true;
        overlayVlg.childForceExpandWidth = true;
        overlayVlg.childForceExpandHeight = false;

        // AFTER
        GameObject card = BuildModalCard(overlay.transform, "ConfirmCard", theme, theme.ivory, theme.taupe, theme.taupe,
            out RectTransform face, out RectTransform cardRect, out CanvasGroup cardCg, padV: 70); // adjust later if needed
        var faceVlg = face.GetComponent<VerticalLayoutGroup>();
        faceVlg.spacing = 44f; // Distinct gap between Title -> Body -> Buttons (was 28f)

        TMP_Text title = UIKitBuilder.CreateLabel("Title", face, theme.fontDisplay, theme.headingSize, theme.espresso, TextAlignmentOptions.Center, "Confirm Action?", true, scale, theme);
        TMP_Text body = UIKitBuilder.CreateLabel("Body", face, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "This action cannot be undone.", true, scale, theme);

        HorizontalLayoutGroup btns = UIKitBuilder.CreateHRow("Buttons", face, 24f, TextAnchor.MiddleCenter, expandW: true,
            padding: new RectOffset(0, 0, 16, 0)); // Extra breathing room above button row (44 + 16 = 60 uPx total)

        float btnHeight = 162f; // Chunky CTA height matching spec / Continue button feel (was 144f)
        UIButtonVisual cancelBtn = UIKitBuilder.CreateStickerButton("CancelBtn", btns.transform, theme, scale, theme.ivory, theme.taupe, theme.moss, "CANCEL", null, 200f, btnHeight, theme.taupe);
        cancelBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        cancelBtn.Label.fontStyle = FontStyles.UpperCase;

        UIButtonVisual confirmBtn = UIKitBuilder.CreateStickerButton("ConfirmBtn", btns.transform, theme, scale, theme.brickRed, theme.brickDark, Color.white, "CONFIRM", null, 200f, btnHeight, theme.brickRed);
        confirmBtn.GetComponent<LayoutElement>().flexibleWidth = 1f;
        confirmBtn.Label.fontStyle = FontStyles.UpperCase;

        overlay.SetActive(false);
        view.Wire(coord, overlay, scrimCg, scrimImg, cardRect, cardCg, title, body, cancelBtn, confirmBtn);
        return host;
    }

    // =========================================================================
    // VIEW 16b — CELEBRATION MODAL
    // =========================================================================
    private static GameObject BuildCelebrationModal(Transform safe, PlantARHudCoordinator coord, UITheme theme, UIScaleConfig scale)
    {
        GameObject host = UIKitBuilder.CreateChild("Screen_CelebrationModal", safe, typeof(RectTransform));
        UIKitBuilder.StretchFull(host.GetComponent<RectTransform>());
        var view = host.AddComponent<CelebrationModalView>();

        Color32 celScrim = new(38, 24, 15, 184); // #26180F @ 72%
        GameObject overlay = CreateScrimRoot("OverlayRoot", host.transform, celScrim, out CanvasGroup scrimCg, out Image scrimImg);
        var overlayVlg = overlay.AddComponent<VerticalLayoutGroup>();
        overlayVlg.padding = new RectOffset(74, 74, 74, 74);
        overlayVlg.childAlignment = TextAnchor.MiddleCenter;
        overlayVlg.childControlWidth = true;
        overlayVlg.childControlHeight = true;
        overlayVlg.childForceExpandWidth = true;
        overlayVlg.childForceExpandHeight = false;

        GameObject card = BuildModalCard(overlay.transform, "CelebrationCard", theme, theme.ivory, theme.walnut, theme.chestnut,
            out RectTransform face, out RectTransform cardRect, out CanvasGroup cardCg, padV: 88);
        face.GetComponent<VerticalLayoutGroup>().spacing = 36f;

        // 354×354 uPx FX Stage (Sunburst, Shockwave Ring, 12 Confetti, Gold Medallion, 2 Sparkles)
        GameObject stageWrap = UIKitBuilder.CreateChild("FxStageWrap", face, typeof(RectTransform), typeof(LayoutElement));
        var swLe = stageWrap.GetComponent<LayoutElement>();
        swLe.minHeight = swLe.preferredHeight = 354f;

        GameObject stage = UIKitBuilder.CreateChild("FxStage", stageWrap.transform, typeof(RectTransform));
        var stRect = stage.GetComponent<RectTransform>();
        stRect.anchorMin = stRect.anchorMax = new Vector2(0.5f, 0.5f);
        stRect.pivot = new Vector2(0.5f, 0.5f);
        stRect.sizeDelta = new Vector2(354f, 354f);

        // 1. Rotating 8-ray sunburst
        GameObject raysObj = UIKitBuilder.CreateChild("SunburstRays", stage.transform, typeof(RawImage));
        var raysRect = raysObj.GetComponent<RectTransform>();
        raysRect.anchorMin = raysRect.anchorMax = new Vector2(0.5f, 0.5f);
        raysRect.sizeDelta = new Vector2(460f, 460f);
        var raysRaw = raysObj.GetComponent<RawImage>();
        raysRaw.raycastTarget = false;

        // 2. Shockwave ring burst
        GameObject ringObj = UIKitBuilder.CreateChild("RingBurst", stage.transform, typeof(Image));
        var ringRect = ringObj.GetComponent<RectTransform>();
        ringRect.anchorMin = ringRect.anchorMax = new Vector2(0.5f, 0.5f);
        ringRect.sizeDelta = new Vector2(280f, 280f);
        var ringImg = ringObj.GetComponent<Image>();
        ringImg.sprite = theme.circleRingSprite;
        ringImg.preserveAspect = true;
        ringImg.color = new Color(theme.starGold.r / 255f, theme.starGold.g / 255f, theme.starGold.b / 255f, 0f);
        ringImg.raycastTarget = false;

        // 3. 12 deterministic Earth/Botanical confetti chips
        Color32[] palette = { theme.starGold, theme.moss, theme.chestnut, theme.sienna, theme.slateBlue, theme.caramel };
        var confettiRects = new RectTransform[CelebrationModalView.ConfettiCount];
        var confettiGroups = new CanvasGroup[CelebrationModalView.ConfettiCount];
        for (int i = 0; i < CelebrationModalView.ConfettiCount; i++)
        {
            GameObject chip = UIKitBuilder.CreateChild($"Confetti_{i}", stage.transform, typeof(Image), typeof(CanvasGroup));
            var cRect = chip.GetComponent<RectTransform>();
            cRect.anchorMin = cRect.anchorMax = new Vector2(0.5f, 0.5f);
            cRect.sizeDelta = (i % 3 == 0) ? new Vector2(24f, 24f) : new Vector2(30f, 16f);
            var cImg = chip.GetComponent<Image>();
            cImg.sprite = (i % 3 == 0) ? theme.circleSprite : theme.pillSprite;
            cImg.preserveAspect = true;
            cImg.color = palette[i % palette.Length];
            cImg.raycastTarget = false;

            confettiRects[i] = cRect;
            confettiGroups[i] = chip.GetComponent<CanvasGroup>();
            confettiGroups[i].alpha = 0f;
        }

        // 4. Twisting 236×236 gold medallion
        GameObject medObj = UIKitBuilder.CreateChild("Medallion", stage.transform, typeof(RectTransform), typeof(CanvasGroup));
        var medRect = medObj.GetComponent<RectTransform>();
        medRect.anchorMin = medRect.anchorMax = new Vector2(0.5f, 0.5f);
        medRect.sizeDelta = new Vector2(236f, 236f);
        var medCg = medObj.GetComponent<CanvasGroup>();

        GameObject medFace = UIKitBuilder.CreateChild("Face", medObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(medFace.GetComponent<RectTransform>());
        var mfImg = medFace.GetComponent<Image>();
        mfImg.sprite = theme.circleSprite; mfImg.preserveAspect = true; mfImg.color = theme.honeyTint; mfImg.raycastTarget = false;

        GameObject medRing = UIKitBuilder.CreateChild("Border", medObj.transform, typeof(Image));
        UIKitBuilder.StretchFull(medRing.GetComponent<RectTransform>());
        var mrImg = medRing.GetComponent<Image>();
        mrImg.sprite = theme.circleRingSprite; mrImg.preserveAspect = true; mrImg.color = theme.honeyGold; mrImg.raycastTarget = false;

        // Baked multi-color trophy hero — keep Color.white!
        Image badgeIcon = UIKitBuilder.CreateIconGlyph("BadgeIcon", medObj.transform, theme.iconTrophyHero, Color.white, 136f);
        badgeIcon.rectTransform.anchorMin = badgeIcon.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        badgeIcon.rectTransform.anchoredPosition = Vector2.zero;

        // 5. Two twinkling corner sparkles
        var sparkleRects = new RectTransform[2];
        var sparkleGroups = new CanvasGroup[2];
        Vector2[] spPos = { new(-124f, 114f), new(128f, -92f) };
        float[] spSize = { 56f, 48f };
        for (int i = 0; i < 2; i++)
        {
            GameObject sp = UIKitBuilder.CreateChild($"Sparkle_{i}", stage.transform, typeof(Image), typeof(CanvasGroup));
            var spRect = sp.GetComponent<RectTransform>();
            spRect.anchorMin = spRect.anchorMax = new Vector2(0.5f, 0.5f);
            spRect.anchoredPosition = spPos[i];
            spRect.sizeDelta = new Vector2(spSize[i], spSize[i]);
            var spImg = sp.GetComponent<Image>();
            spImg.sprite = theme.iconSparkles;
            spImg.preserveAspect = true;
            spImg.color = theme.starGold;
            spImg.raycastTarget = false;

            sparkleRects[i] = spRect;
            sparkleGroups[i] = sp.GetComponent<CanvasGroup>();
        }

        // Copy block (wrapped for staggered fade-slide)
        GameObject copyWrap = UIKitBuilder.CreateVCol("CopyWrap", face, 14f, TextAnchor.MiddleCenter).gameObject;
        var copyCg = copyWrap.AddComponent<CanvasGroup>();
        TMP_Text title = UIKitBuilder.CreateLabel("Title", copyWrap.transform, theme.fontDisplay, theme.titleSize, theme.chestnut, TextAlignmentOptions.Center, "Milestone Unlocked!", true, scale, theme);
        TMP_Text subtitle = UIKitBuilder.CreateLabel("Subtitle", copyWrap.transform, theme.fontRegular, theme.bodySize, theme.umber, TextAlignmentOptions.Center, "Badge Celebration dialog triggers at Quiz mastery, 5/5 Parts, or 6/6 Conditions.", true, scale, theme);

        // CTA wrap (wrapped for staggered fade-slide)
        GameObject ctaWrap = UIKitBuilder.CreateVCol("CtaWrap", face, 0f, TextAnchor.MiddleCenter,
            padding: new RectOffset(0, 0, 24, 0)).gameObject;
        var ctaCg = ctaWrap.AddComponent<CanvasGroup>();
        UIButtonVisual awesomeBtn = UIKitBuilder.CreateStickerButton("AwesomeBtn", ctaWrap.transform, theme, scale, theme.chestnut, theme.walnut, Color.white, "AWESOME!", null, 360f, 162f, theme.chestnut);
        awesomeBtn.Label.fontStyle = FontStyles.UpperCase;

        overlay.SetActive(false);

        view.WireCore(coord, overlay, scrimCg, scrimImg, cardRect, cardCg);
        view.WireFxStage(raysRaw, raysRect, ringRect, ringImg, medRect, medCg, badgeIcon, sparkleRects, sparkleGroups, confettiRects, confettiGroups);
        view.WireCopyAndCta(copyWrap.GetComponent<RectTransform>(), copyCg, title, subtitle, ctaWrap.GetComponent<RectTransform>(), ctaCg, awesomeBtn);
        return host;
    }

    private static GameObject CreateScrimRoot(string name, Transform parent, Color scrimColor, out CanvasGroup cg, out Image img)
    {
        GameObject obj = UIKitBuilder.CreateChild(name, parent, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        UIKitBuilder.StretchFull(obj.GetComponent<RectTransform>());
        img = obj.GetComponent<Image>();
        img.color = scrimColor;
        img.raycastTarget = true; // Blocking scrim strictly intercepts clicks behind modal
        cg = obj.GetComponent<CanvasGroup>();
        return obj;
    }

    private static GameObject BuildModalCard(
        Transform parent, string name, UITheme theme, Color faceColor, Color lipColor, Color borderColor,
        out RectTransform faceRect, out RectTransform cardRect, out CanvasGroup cardGroup, int padV = 52)
    {
        GameObject card = UIKitBuilder.CreateStickerCard(name, parent, theme, faceColor, lipColor, borderColor, out faceRect, out _, 0f);
        card.AddComponent<LayoutElement>().flexibleHeight = 0f;
        cardRect = card.GetComponent<RectTransform>();
        cardGroup = card.AddComponent<CanvasGroup>();

        var vlg = faceRect.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(52, 52, padV, padV);
        vlg.spacing = 28f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        return card;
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
        GameObject comparePrefab, GameObject helpPrefab,
        GameObject systemPrefab, GameObject confirmPrefab, GameObject celPrefab,
        GameObject toastPrefab,
        PlantARHudCoordinator coord, UIAudioPlayer audio,
        OutsideTapDismissController dismiss, PlantARViewportController viewport,
        PlantARDevShortcuts devShortcuts)
    {
        // Exact 15-layer SafeArea sibling z-order:
        // SystemModalLayer, ConfirmDialog, and CelebrationModal sit ABOVE all screens & Help,
        // while ToastOverlay remains topmost so feedback toasts are always readable.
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
        GameObject system = (GameObject)PrefabUtility.InstantiatePrefab(systemPrefab, safe);
        GameObject confirm = (GameObject)PrefabUtility.InstantiatePrefab(confirmPrefab, safe);
        GameObject cel = (GameObject)PrefabUtility.InstantiatePrefab(celPrefab, safe);
        GameObject toast = (GameObject)PrefabUtility.InstantiatePrefab(toastPrefab, safe);

        var partsFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/PartsFab") as RectTransform;
        var condFabRect = active.transform.Find("VisualRoot/FabColumnAnchor/ConditionsFab") as RectTransform;
        var tabBarView = tab.GetComponent<BottomTabBarView>();
        var quizView = quiz.GetComponent<QuizScreenView>();
        var progressView = progress.GetComponent<ProgressScreenView>();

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
        quizView.BindRuntimeServices(coord, tabBarView);
        progressView.BindRuntimeCoordinator(coord);

        system.GetComponent<SystemModalLayerView>().BindRuntimeCoordinator(coord);
        confirm.GetComponent<ConfirmDialogView>().BindRuntimeCoordinator(coord);
        cel.GetComponent<CelebrationModalView>().BindRuntimeCoordinator(coord);
        devShortcuts?.Wire(coord, quizView, progressView);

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

    private static void VerifyPhase6Instance(UITheme theme)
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
            var tabBar = instance.GetComponentInChildren<BottomTabBarView>(true);
            var sys = instance.GetComponentInChildren<SystemModalLayerView>(true);
            var confirm = instance.GetComponentInChildren<ConfirmDialogView>(true);
            var cel = instance.GetComponentInChildren<CelebrationModalView>(true);
            var quiz = instance.GetComponentInChildren<QuizScreenView>(true);
            var progress = instance.GetComponentInChildren<ProgressScreenView>(true);

            Invoke(store, "Awake");
            Invoke(coord, "Awake");
            Invoke(quiz, "Awake");
            Invoke(progress, "Awake");
            Invoke(sys, "Awake");
            Invoke(confirm, "Awake");
            Invoke(cel, "Awake");

            Invoke(coord, "OnEnable");
            Invoke(quiz, "OnEnable");
            Invoke(progress, "OnEnable");
            Invoke(tabBar, "OnEnable");
            Invoke(sys, "OnEnable");
            Invoke(confirm, "OnEnable");
            Invoke(cel, "OnEnable");

            // Confirm clean startup state (only ScanOverlay visible, no modals open)
            if (sys.Root.activeSelf || confirm.Root.activeSelf || cel.Root.activeSelf)
                throw new InvalidOperationException("[Phase6] System/Confirm/Celebration overlays must start inactive.");

            // Rule #4 check: TrackingLost must NOT activate SystemModalLayer blocking scrim
            coord.SetSystemState(SystemSubState.TrackingLost);
            if (sys.Root.activeSelf)
                throw new InvalidOperationException("[Phase6 Rule#4] TrackingLost must NEVER activate SystemModalLayer blocking scrim!");
            coord.SetSystemState(SystemSubState.None);

            // Seed 1 result & open Progress behind modals to verify scrim interception
            results.RestoreResults(new List<ExperimentResult>
            {
                ExperimentResult.FromSaved(Guid.NewGuid(), WaterCondition.AdequateWater, LightCondition.AdequateLight, 10f, 5, 1f, 4, "Sprout", 35f, 56f, 100f, theme.moss, "Healthy.")
            });
            coord.SetActiveTab(AppTab.Progress);
            progress.RefreshView(animate: false);

            // ---- Check 1: Permission Request ----
            coord.SetSystemState(SystemSubState.PermissionRequest);
            UIValidationHarness.AssertButtonsRaycastable(canvas, sys.AllowButton, sys.DontAllowButton);
            AssertButtonBlocked(canvas, progress.ResetAllButton, sys.Root);
            string p1 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_system_permission_request.png", theme.parchment);

            // ---- Check 2: Permission Denied ----
            sys.DontAllowButton.onClick.Invoke();
            if (coord.SystemState != SystemSubState.PermissionDenied)
                throw new InvalidOperationException("[Phase6] Don't Allow must transition to PermissionDenied.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, sys.DeniedUnderstandButton);
            string p2 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_system_permission_denied.png", theme.parchment);

            // ---- Check 3: AR Unsupported ----
            coord.SetSystemState(SystemSubState.Unsupported);
            UIValidationHarness.AssertButtonsRaycastable(canvas, sys.UnsupportedUnderstandButton);
            string p3 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_system_ar_unsupported.png", theme.parchment);

            // ---- Check 4: App Exited ----
            sys.UnsupportedUnderstandButton.onClick.Invoke();
            if (coord.SystemState != SystemSubState.AppExited)
                throw new InvalidOperationException("[Phase6] I understand must transition to AppExited.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, sys.ReopenButton);
            string p4 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_system_app_exited.png", theme.darkRoast);

            // Reopen clears blocking system state
            sys.ReopenButton.onClick.Invoke();
            if (coord.SystemState != SystemSubState.None || sys.Root.activeSelf)
                throw new InvalidOperationException("[Phase6] Reopen must clear AppExited and hide SystemModalLayer.");

            // ---- Check 5: Global ConfirmDialog (callback execution + scrim interception) ----
            bool confirmed = false;
            coord.RequestConfirmation(new ConfirmDialogRequest
            {
                Title = coord.Text.quiz.exitTitle,
                Body = coord.Text.quiz.exitBody,
                ConfirmLabel = coord.Text.quiz.exitConfirm,
                CancelLabel = coord.Text.dialogs.cancel,
                IsDestructive = true,
                OnConfirm = () => confirmed = true
            });
            if (!confirm.IsOpen)
                throw new InvalidOperationException("[Phase6] ConfirmDialog did not open on RequestConfirmation.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, confirm.CancelButton, confirm.ConfirmButton);
            AssertButtonBlocked(canvas, progress.ResetAllButton, confirm.Root);
            string p5 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_modal_confirm_dialog.png", theme.parchment);

            confirm.ConfirmButton.onClick.Invoke();
            if (!confirmed || confirm.IsOpen)
                throw new InvalidOperationException("[Phase6] ConfirmDialog Confirm button must invoke OnConfirm and close.");

            // ---- Check 6: Global CelebrationModal ----
            cel.Show(new CelebrationRequest
            {
                Title = coord.Text.celebrations.quizMasteryTitle,
                Subtitle = UITextCatalog.SafeFormat(coord.Text.celebrations.quizMasterySubtitleFormat, QuizScreenView.GetTotalQuestionCount(), QuizScreenView.GetTotalQuestionCount(), "18s"),
                ButtonLabel = coord.Text.celebrations.awesomeBtn,
                BadgeIcon = theme.iconTrophyHero
            });
            if (!cel.IsOpen)
                throw new InvalidOperationException("[Phase6] CelebrationModal did not open.");
            UIValidationHarness.AssertButtonsRaycastable(canvas, cel.AwesomeButton);
            string p6 = UIValidationHarness.CaptureCanvasToPng(canvas, "phase6_modal_celebration.png", theme.parchment);

            cel.HideImmediate();

            Debug.Log($"[Phase6 Gate] PASS — 6 Captures saved:\n  - {p1}\n  - {p2}\n  - {p3}\n  - {p4}\n  - {p5}\n  - {p6}");
            EditorUtility.RevealInFinder(System.IO.Path.GetFullPath(p1));
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }

    private static void AssertButtonBlocked(Canvas canvas, Button underlyingButton, GameObject expectedBlockerRoot)
    {
        if (underlyingButton == null || expectedBlockerRoot == null) return;

        GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>();
        EventSystem es = EventSystem.current ?? Object.FindAnyObjectByType<EventSystem>();
        GameObject tempEs = null;
        if (es == null)
        {
            tempEs = new GameObject("__TempVerifyES", typeof(EventSystem));
            es = tempEs.GetComponent<EventSystem>();
        }

        RenderMode prevMode = canvas.renderMode;
        Camera prevCam = canvas.worldCamera;
        float prevPlane = canvas.planeDistance;
        var camObj = new GameObject("__BlockCam", typeof(Camera));
        var cam = camObj.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.clear;
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camObj.transform.position = new Vector3(0f, 0f, -10f);
        var rt = new RenderTexture(1280, 2772, 24, RenderTextureFormat.ARGB32);

        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();

            var corners = new Vector3[4];
            ((RectTransform)underlyingButton.transform).GetWorldCorners(corners);
            Vector2 center = (corners[0] + corners[2]) * 0.5f;
            var pointer = new PointerEventData(es)
            {
                position = RectTransformUtility.WorldToScreenPoint(cam, center)
            };
            var hits = new List<RaycastResult>();
            raycaster.Raycast(pointer, hits);

            if (hits.Count == 0 || !hits[0].gameObject.transform.IsChildOf(expectedBlockerRoot.transform))
            {
                string hitName = hits.Count > 0 ? hits[0].gameObject.name : "<none>";
                throw new InvalidOperationException(
                    $"[Phase6 Scrim] Expected '{expectedBlockerRoot.name}' to block '{underlyingButton.name}', but hit '{hitName}'.");
            }
        }
        finally
        {
            cam.targetTexture = null;
            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCam;
            canvas.planeDistance = prevPlane;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camObj);
            if (tempEs != null) Object.DestroyImmediate(tempEs);
        }
    }

    private static void Invoke(object target, string method)
    {
        if (target == null) return;
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);
    }
}