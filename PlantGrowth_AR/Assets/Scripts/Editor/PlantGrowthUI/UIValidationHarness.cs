using System;
using System.Collections.Generic;
using System.IO;
using PlantGrowth.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Automated UI layout containment, raycast clickability, and 1280x2772 offscreen PNG capture harness.</summary>
public static class UIValidationHarness
{
    public const string CaptureFolder = "Tools/VerificationCaptures";

    public static void AssertChildrenInsideContainer(RectTransform container, params RectTransform[] children)
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(container);

        var parentCorners = new Vector3[4];
        var childCorners = new Vector3[4];
        container.GetWorldCorners(parentCorners);
        float pMinX = parentCorners[0].x - 1f, pMinY = parentCorners[0].y - 1f;
        float pMaxX = parentCorners[2].x + 1f, pMaxY = parentCorners[2].y + 1f;

        foreach (RectTransform child in children)
        {
            if (child == null || !child.gameObject.activeInHierarchy) continue;
            child.GetWorldCorners(childCorners);
            if (childCorners[0].x < pMinX || childCorners[0].y < pMinY ||
                childCorners[2].x > pMaxX || childCorners[2].y > pMaxY)
            {
                throw new InvalidOperationException(
                    $"[Containment] '{child.name}' escapes container '{container.name}'.");
            }
        }
    }

    public static void AssertButtonsRaycastable(Canvas canvas, params Button[] buttons)
    {
        AssertButtonsRaycastable(canvas, 1280, 2772, buttons);
    }

    public static void AssertButtonsRaycastable(Canvas canvas, int width, int height, params Button[] buttons)
    {
        GraphicRaycaster raycaster = canvas.GetComponent<GraphicRaycaster>()
            ?? throw new InvalidOperationException("Canvas missing GraphicRaycaster.");
        EventSystem es = EventSystem.current ?? Object.FindAnyObjectByType<EventSystem>();
        if (es == null)
            throw new InvalidOperationException("No EventSystem found for raycast audit.");

        bool setupOffscreen = !Application.isPlaying && canvas.renderMode == RenderMode.ScreenSpaceOverlay;
        RenderMode prevMode = canvas.renderMode;
        Camera prevCam = canvas.worldCamera;
        float prevPlaneDist = canvas.planeDistance;
        GameObject camObj = null;
        Camera cam = null;
        RenderTexture rt = null;

        try
        {
            if (setupOffscreen)
            {
                camObj = new GameObject("__RaycastCam", typeof(Camera));
                cam = camObj.GetComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.clear;
                cam.orthographic = true;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                camObj.transform.position = new Vector3(0f, 0f, -10f);

                rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 5f;
                cam.targetTexture = rt;
                Canvas.ForceUpdateCanvases();

                foreach (ActiveARHudView hud in canvas.GetComponentsInChildren<ActiveARHudView>(true))
                    hud.RefreshFabColumnPosition();
                foreach (ConditionsSheetView cs in canvas.GetComponentsInChildren<ConditionsSheetView>(true))
                    cs.AlignToFab();
                foreach (PartsSheetView ps in canvas.GetComponentsInChildren<PartsSheetView>(true))
                    ps.AlignToFab();
                Canvas.ForceUpdateCanvases();

                cam.Render();
            }
            else
            {
                Canvas.ForceUpdateCanvases();
            }

            var corners = new Vector3[4];
            var hits = new List<RaycastResult>();
            var pointerData = new PointerEventData(es);

            foreach (Button btn in buttons)
            {
                if (btn == null || !btn.gameObject.activeInHierarchy || !btn.interactable) continue;
                ((RectTransform)btn.transform).GetWorldCorners(corners);
                Vector2 centerWorld = (corners[0] + corners[2]) * 0.5f;
                pointerData.position = canvas.renderMode == RenderMode.ScreenSpaceOverlay
                    ? centerWorld
                    : RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, centerWorld);

                hits.Clear();
                raycaster.Raycast(pointerData, hits);
                if (hits.Count == 0)
                    throw new InvalidOperationException($"[Raycast] No raycast hit on '{btn.name}'.");

                GameObject topHit = hits[0].gameObject;
                if (!topHit.transform.IsChildOf(btn.transform))
                    throw new InvalidOperationException($"[Raycast] '{btn.name}' blocked by '{topHit.name}'.");
            }
        }
        finally
        {
            if (setupOffscreen)
            {
                if (cam != null) cam.targetTexture = null;
                canvas.renderMode = prevMode;
                canvas.worldCamera = prevCam;
                canvas.planeDistance = prevPlaneDist;
                if (rt != null) Object.DestroyImmediate(rt);
                if (camObj != null) Object.DestroyImmediate(camObj);
            }
        }
    }

    public static string CaptureCanvasToPng(Canvas canvas, string fileName, Color clearColor, int width = 1280, int height = 2772)
    {
        Directory.CreateDirectory(CaptureFolder);
        string outPath = Path.Combine(CaptureFolder, fileName);

        RenderMode prevMode = canvas.renderMode;
        Camera prevCam = canvas.worldCamera;
        float prevPlaneDist = canvas.planeDistance;

        var camObj = new GameObject("__CaptureCam", typeof(Camera));
        var cam = camObj.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = clearColor;
        cam.orthographic = true;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100f;
        camObj.transform.position = new Vector3(0f, 0f, -10f);

        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        try
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();

            foreach (ActiveARHudView hud in canvas.GetComponentsInChildren<ActiveARHudView>(true))
                hud.RefreshFabColumnPosition();
            foreach (ConditionsSheetView cs in canvas.GetComponentsInChildren<ConditionsSheetView>(true))
                cs.AlignToFab();
            foreach (PartsSheetView ps in canvas.GetComponentsInChildren<PartsSheetView>(true))
                ps.AlignToFab();
            Canvas.ForceUpdateCanvases();

            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            cam.targetTexture = null;
            canvas.renderMode = prevMode;
            canvas.worldCamera = prevCam;
            canvas.planeDistance = prevPlaneDist;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camObj);
        }

        return outPath;
    }

    [MenuItem("PlantGrowth/UI/Phase 1 - Run Sandbox Gate")]
    public static void RunPhase1SandboxGate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Run Phase 1 Sandbox Gate in Edit Mode.");

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>("Assets/UI/PlantGrowth/PlantGrowthUITheme.asset")
            ?? throw new InvalidOperationException("Missing PlantGrowthUITheme.asset.");
        UIScaleConfig scale = AssetDatabase.LoadAssetAtPath<UIScaleConfig>("Assets/UI/PlantGrowth/PlantGrowthUIScaleConfig.asset")
            ?? throw new InvalidOperationException("Missing PlantGrowthUIScaleConfig.asset.");

        GameObject tempEventSystem = null;
        if (Object.FindAnyObjectByType<EventSystem>() == null)
            tempEventSystem = new GameObject("__TempEventSystem", typeof(EventSystem));

        var canvasObj = new GameObject(
            "__Phase1_SandboxCanvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        try
        {
            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 2772f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            // 1. Centered 4-corner Framing Reticle (must render inward: ┌ ┐ └ ┘)
            GameObject reticle = UIKitBuilder.CreateChild("FramingReticle", canvasObj.transform, typeof(RectTransform));
            var reticleRect = reticle.GetComponent<RectTransform>();
            reticleRect.anchorMin = new Vector2(0.5f, 0.64f);
            reticleRect.anchorMax = new Vector2(0.5f, 0.64f);
            reticleRect.pivot = new Vector2(0.5f, 0.5f);
            reticleRect.sizeDelta = new Vector2(720f, 720f);

            UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(0f, 1f));
            UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(1f, 1f));
            UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(0f, 0f));
            UIKitBuilder.CreateCornerBracket(reticle.transform, theme, new Vector2(1f, 0f));

            // 2. Ivory StickerCard holding 3-state buttons + dynamic UIAccordionItem
            GameObject card = UIKitBuilder.CreateStickerCard(
                "SandboxCard",
                canvasObj.transform,
                theme,
                theme.ivory,
                theme.sandstoneLip,
                theme.sandstone,
                out RectTransform cardFace,
                out _);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.14f);
            cardRect.anchorMax = new Vector2(0.5f, 0.14f);
            cardRect.pivot = new Vector2(0.5f, 0f);
            cardRect.sizeDelta = new Vector2(1160f, 0f);
            card.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var faceVlg = cardFace.gameObject.AddComponent<VerticalLayoutGroup>();
            faceVlg.padding = new RectOffset(32, 32, 28, 28);
            faceVlg.spacing = 24f;
            faceVlg.childControlWidth = true;
            faceVlg.childControlHeight = true;
            faceVlg.childForceExpandWidth = true;
            faceVlg.childForceExpandHeight = false;

            UIKitBuilder.CreateLabel(
                "Title",
                cardFace,
                theme.fontDisplay,
                theme.headingSize,
                theme.chestnut,
                TMPro.TextAlignmentOptions.Left,
                "Phase 1 Sandbox Gate",
                wrap: false,
                scale: scale,
                theme: theme);

            // 2a. Three buttons testing Enabled / SoftLocked / HardDisabled
            HorizontalLayoutGroup btnRow = UIKitBuilder.CreateHRow("ButtonsRow", cardFace, 20f, TextAnchor.MiddleCenter, expandW: true);

            UIButtonVisual enabledBtn = UIKitBuilder.CreateStickerButton(
                "EnabledBtn", btnRow.transform, theme, scale,
                theme.chestnut, theme.walnut, Color.white, "Enabled", theme.iconCheck);
            UIButtonVisual softLockedBtn = UIKitBuilder.CreateStickerButton(
                "SoftLockedBtn", btnRow.transform, theme, scale,
                theme.chestnut, theme.walnut, Color.white, "SoftLocked", theme.iconLock);
            UIButtonVisual hardDisabledBtn = UIKitBuilder.CreateStickerButton(
                "HardDisabledBtn", btnRow.transform, theme, scale,
                theme.chestnut, theme.walnut, Color.white, "HardDisabled", theme.iconClose);

            enabledBtn.SetState(UIButtonVisual.InteractionState.Enabled);
            softLockedBtn.SetState(UIButtonVisual.InteractionState.SoftLocked);
            hardDisabledBtn.SetState(UIButtonVisual.InteractionState.HardDisabled);

            bool enabledClicked = false;
            bool softLockedClicked = false;
            enabledBtn.Button.onClick.AddListener(() => enabledClicked = true);
            softLockedBtn.Button.onClick.AddListener(() => softLockedClicked = true);

            // 2b. UIAccordionItem test row
            GameObject accRoot = UIKitBuilder.CreateChild("AccordionRow", cardFace, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(UIAccordionItem));
            var accVlg = accRoot.GetComponent<VerticalLayoutGroup>();
            accVlg.spacing = 10f;
            accVlg.childControlWidth = true;
            accVlg.childControlHeight = true;
            accVlg.childForceExpandWidth = true;
            accVlg.childForceExpandHeight = false;

            GameObject accHdr = UIKitBuilder.CreateChild("Header", accRoot.transform, typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            var hdrHitImg = accHdr.GetComponent<Image>();
            hdrHitImg.color = Color.clear;
            hdrHitImg.canvasRenderer.cullTransparentMesh = false;
            UIKitBuilder.ConfigureNoNavButton(accHdr.GetComponent<Button>(), hdrHitImg);
            accHdr.GetComponent<LayoutElement>().minHeight = 64f;

            var hdrHlg = accHdr.GetComponent<HorizontalLayoutGroup>();
            hdrHlg.spacing = 12f;
            hdrHlg.childAlignment = TextAnchor.MiddleLeft;
            hdrHlg.childControlWidth = true;
            hdrHlg.childControlHeight = true;
            hdrHlg.childForceExpandWidth = false;
            hdrHlg.childForceExpandHeight = false;

            var hdrLabel = UIKitBuilder.CreateLabel("HeaderLabel", accHdr.transform, theme.fontBold, theme.labelSize, theme.espresso, TMPro.TextAlignmentOptions.Left, "Accordion Header", false, scale, theme);
            hdrLabel.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            GameObject chevObj = UIKitBuilder.CreateChild("Chevron", accHdr.transform, typeof(Image), typeof(LayoutElement));
            var chevLe = chevObj.GetComponent<LayoutElement>();
            chevLe.minWidth = chevLe.preferredWidth = 34f;
            chevLe.minHeight = chevLe.preferredHeight = 34f;
            var chevImg = chevObj.GetComponent<Image>();
            chevImg.sprite = theme.iconChevronDown;
            chevImg.preserveAspect = true;
            chevImg.color = theme.umber;
            chevImg.raycastTarget = false;

            GameObject accBody = UIKitBuilder.CreateChild("Body", accRoot.transform, typeof(RectMask2D), typeof(LayoutElement), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            var accBodyLe = accBody.GetComponent<LayoutElement>();
            var accBodyGroup = accBody.GetComponent<CanvasGroup>();
            var accBodyVlg = accBody.GetComponent<VerticalLayoutGroup>();
            accBodyVlg.childControlWidth = true;
            accBodyVlg.childControlHeight = true;
            accBodyVlg.childForceExpandWidth = true;
            accBodyVlg.childForceExpandHeight = false;

            UIKitBuilder.CreateLabel(
                "BodyText",
                accBody.transform,
                theme.fontRegular,
                theme.bodySize,
                theme.umber,
                TMPro.TextAlignmentOptions.TopLeft,
                "Dynamic accordion content measured at runtime so text never clips across 0.85x-1.25x baseFontSize presets.",
                wrap: true,
                scale: scale,
                theme: theme);

            var accordion = accRoot.GetComponent<UIAccordionItem>();
            accordion.Wire(accHdr.GetComponent<Button>(), chevObj.GetComponent<RectTransform>(), accBodyLe, accBodyGroup, startExpanded: true, widthFallback: 1096f);

            // 3. Automated assertions
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);

            // Accordion expand/collapse height check
            accordion.SetExpanded(false, playAudio: false, animate: false);
            if (!Mathf.Approximately(accBodyLe.preferredHeight, 0f))
                throw new InvalidOperationException($"[Accordion] Expected collapsed height 0, got {accBodyLe.preferredHeight:0.0}.");
            accordion.SetExpanded(true, playAudio: false, animate: false);
            if (accBodyLe.preferredHeight <= 20f)
                throw new InvalidOperationException($"[Accordion] Expected expanded height > 20, got {accBodyLe.preferredHeight:0.0}.");

            LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);

            // 3-state button behavior check
            enabledBtn.Button.onClick.Invoke();
            softLockedBtn.Button.onClick.Invoke();
            if (!enabledClicked || !softLockedClicked)
                throw new InvalidOperationException("[StickerButton] Enabled and SoftLocked buttons must both fire onClick.");
            if (hardDisabledBtn.Button.interactable || hardDisabledBtn.CanvasGroup.blocksRaycasts)
                throw new InvalidOperationException("[StickerButton] HardDisabled button must disable interactable and blocksRaycasts.");

            // Containment & Raycast audits
            AssertChildrenInsideContainer(
                cardFace,
                enabledBtn.GetComponent<RectTransform>(),
                softLockedBtn.GetComponent<RectTransform>(),
                hardDisabledBtn.GetComponent<RectTransform>(),
                accRoot.GetComponent<RectTransform>());

            AssertButtonsRaycastable(canvas, enabledBtn.Button, softLockedBtn.Button, accHdr.GetComponent<Button>());

            // 4. Offscreen 1280x2772 PNG capture
            string pngPath = CaptureCanvasToPng(canvas, "phase1_sandbox.png", theme.darkRoast);
            Debug.Log($"[Phase1 Sandbox Gate] PASS — containment, raycast, 3-state buttons, accordion, and PNG verified: {pngPath}");
        }
        finally
        {
            Object.DestroyImmediate(canvasObj);
            if (tempEventSystem != null)
                Object.DestroyImmediate(tempEventSystem);
        }
    }
}