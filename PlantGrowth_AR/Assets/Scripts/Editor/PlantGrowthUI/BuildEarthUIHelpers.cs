using System;
using System.Collections.Generic;
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>
/// Shared Earth/Botanical flat-sticker UI factory helpers for Phase 6 editor builders.
/// Produces zero legacy Text components and wires UIButtonVisual with 2-layer Lip/Face dip motion.
/// </summary>
internal static class BuildEarthUIHelpers
{
    public static UIScaleConfig ActiveScaleConfig { get; set; }
    public static UITheme ActiveTheme { get; set; }

    public static UIScaledElement AttachScaled(
        GameObject go,
        UIScaleRole role,
        float customMultiplier = 1f,
        bool scaleNineSlicePpu = false)
    {
        if (ActiveScaleConfig == null || go == null)
            return null;

        UIScaledElement scaled = go.TryGetComponent(out UIScaledElement existing) && existing != null
            ? existing
            : go.AddComponent<UIScaledElement>();
        scaled.Configure(ActiveScaleConfig, role, customMultiplier, scaleNineSlicePpu);
        return scaled;
    }

    public static UIScaleRole InferTextRole(float fontSize, UITheme theme)
    {
        if (theme == null)
            return UIScaleRole.Body;

        UIScaleRole best = UIScaleRole.Body;
        float bestDiff = float.MaxValue;
        void Check(UIScaleRole role, float target)
        {
            float d = Mathf.Abs(fontSize - target);
            if (d < bestDiff)
            {
                bestDiff = d;
                best = role;
            }
        }

        Check(UIScaleRole.DisplayScore, theme.displayScoreSize);
        Check(UIScaleRole.Display, theme.displaySize);
        Check(UIScaleRole.Title, theme.titleSize);
        Check(UIScaleRole.Heading, theme.headingSize);
        Check(UIScaleRole.Body, theme.bodySize);
        Check(UIScaleRole.Label, theme.labelSize);
        Check(UIScaleRole.Caption, theme.captionSize);
        Check(UIScaleRole.Micro, theme.microSize);
        return best;
    }

    public static GameObject CreateChild(string name, Transform parent, params Type[] components)
    {
        var go = new GameObject(name, components);
        go.transform.SetParent(parent, false);
        return go;
    }

    /// <summary>
    /// Creates an always-active, graphic-less sibling host that owns the view component for a screen / modal
    /// whose visual root is toggled with SetActive. A view living on the toggled root would be disabled the
    /// moment it hid itself (OnDisable unsubscribes StateChanged) and could never re-open or run hide transitions.
    /// </summary>
    public static T AddViewHost<T>(GameObject visualRoot) where T : Component
    {
        GameObject host = CreateChild(visualRoot.name + "_View", visualRoot.transform.parent, typeof(RectTransform), typeof(T));
        host.transform.SetSiblingIndex(visualRoot.transform.GetSiblingIndex());
        host.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
        return host.GetComponent<T>();
    }

    public static void StretchFull(RectTransform rect, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);
    }

    public static void ConfigureNoNavButton(Button button, Graphic targetGraphic)
    {
        if (button == null)
            return;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        if (targetGraphic != null)
            button.targetGraphic = targetGraphic;
    }

    public static TextMeshProUGUI CreateLabel(
        string name,
        Transform parent,
        TMP_FontAsset font,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment,
        string text = "",
        bool wrap = true)
    {
        GameObject go = CreateChild(name, parent, typeof(TextMeshProUGUI));
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSize = fontSize;
        tmp.color = color;
        tmp.alignment = alignment;
        tmp.text = text ?? string.Empty;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        if (ActiveScaleConfig != null && ActiveTheme != null)
            AttachScaled(go, InferTextRole(fontSize, ActiveTheme));
        return tmp;
    }

    public static GameObject CreateStickerCard(
        string name,
        Transform parent,
        UITheme theme,
        Color faceColor,
        Color lipColor,
        Color borderColor,
        out RectTransform faceRect,
        out Image borderImg,
        float lipPx = -1f)
    {
        return CreateStickerCard(name, parent, theme, faceColor, lipColor, borderColor, out faceRect, out _, out borderImg, lipPx);
    }

    public static GameObject CreateStickerCard(
        string name,
        Transform parent,
        UITheme theme,
        Color faceColor,
        Color lipColor,
        Color borderColor,
        out RectTransform faceRect,
        out Image faceBg,
        out Image borderImg,
        float lipPx = -1f)
    {
        float lip = lipPx >= 0f ? lipPx : theme.stickerLipPx;
        var root = CreateChild(name, parent, typeof(RectTransform), typeof(VerticalLayoutGroup));
        var vlg = root.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(lip));
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        var lipObj = CreateChild("Lip", root.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite;
        lipImg.type = Image.Type.Sliced;
        lipImg.color = lipColor;
        lipImg.raycastTarget = false;
        lipObj.GetComponent<LayoutElement>().ignoreLayout = true;

        var faceObj = CreateChild("Face", root.transform, typeof(Image));
        faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect);
        faceBg = faceObj.GetComponent<Image>();
        faceBg.sprite = theme.cardSprite;
        faceBg.type = Image.Type.Sliced;
        faceBg.color = faceColor;

        var borderObj = CreateChild("Border", faceObj.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(borderObj.GetComponent<RectTransform>());
        borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = borderColor;
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;

        return root;
    }

    public static UIButtonVisual CreateStickerButton(
        string name,
        Transform parent,
        UITheme theme,
        Color faceColor,
        Color lipColor,
        Color textColor,
        string labelText,
        Sprite iconSprite = null,
        float minWidth = 96f,
        float height = 104f,
        Color? selectedFace = null,
        Color? selectedText = null,
        Color? borderColor = null)
    {
        float safeH = Mathf.Max(theme.minTouchTarget, height);
        float lip = Mathf.Max(6f, theme.stickerLipPx);
        var root = CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(Mathf.Max(theme.minTouchTarget, minWidth), safeH);

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;

        var le = root.GetComponent<LayoutElement>();
        le.minWidth = Mathf.Max(theme.minTouchTarget, minWidth);
        le.minHeight = safeH;
        le.preferredHeight = safeH;

        var lipObj = CreateChild("Lip", root.transform, typeof(Image));
        StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite;
        lipImg.type = Image.Type.Sliced;
        lipImg.color = lipColor;
        lipImg.raycastTarget = false;

        var faceObj = CreateChild("Face", root.transform, typeof(Image), typeof(HorizontalLayoutGroup));
        var faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect, 0f, lip, 0f, 0f);
        var faceBg = faceObj.GetComponent<Image>();
        faceBg.sprite = theme.cardSprite;
        faceBg.type = Image.Type.Sliced;
        faceBg.color = faceColor;
        faceBg.raycastTarget = false;

        var hlg = faceObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(24, 24, 8, 8);
        hlg.spacing = 12f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        var borderObj = CreateChild("Border", faceObj.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(borderObj.GetComponent<RectTransform>());
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = borderColor ?? lipColor;
        borderImg.raycastTarget = false;
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;

        Image iconImg = null;
        if (iconSprite != null)
        {
            var iconObj = CreateChild("Icon", faceObj.transform, typeof(Image), typeof(LayoutElement));
            var iconLe = iconObj.GetComponent<LayoutElement>();
            iconLe.minWidth = 36f;
            iconLe.minHeight = 36f;
            iconLe.preferredWidth = 36f;
            iconLe.preferredHeight = 36f;
            iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.color = textColor;
            iconImg.raycastTarget = false;
        }

        var tmp = CreateLabel("Label", faceObj.transform, theme.fontBold, theme.labelSize, textColor, TextAlignmentOptions.Center, labelText, false);
        var button = root.GetComponent<Button>();
        ConfigureNoNavButton(button, hitImg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(button, faceBg, borderImg, iconImg, tmp, null, null, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(faceColor, textColor, selectedFace ?? faceColor, selectedText ?? textColor, borderColor ?? lipColor);
        visual.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
        visual.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, lipColor);
        if (ActiveScaleConfig != null && ActiveTheme != null)
            AttachScaled(root, UIScaleRole.StickerButton, safeH / Mathf.Max(1f, ActiveTheme.buttonHeightPx));
        return visual;
    }

    public static UIButtonVisual CreateRoundedFab(
        string name,
        Transform parent,
        UITheme theme,
        Color faceColor,
        Color lipColor,
        Color iconColor,
        Sprite iconSprite,
        float size = 104f,
        bool withBadge = false,
        Color? borderColor = null)
    {
        UIButtonVisual visual = CreateRoundFab(name, parent, theme, faceColor, lipColor, iconColor, iconSprite, size, withBadge);
        MakeFabRounded(visual, theme);
        if (borderColor.HasValue)
            visual.ConfigureColors(faceColor, iconColor, faceColor, iconColor, borderColor.Value);
        return visual;
    }

    public static GameObject CreateHeaderBottomDivider(Transform header, UITheme theme)
    {
        GameObject divider = CreateChild("BottomDivider", header, typeof(Image), typeof(LayoutElement));
        divider.GetComponent<LayoutElement>().ignoreLayout = true;
        var rect = divider.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, 4f);
        var img = divider.GetComponent<Image>();
        img.color = theme.sandstone;
        img.raycastTarget = false;
        return divider;
    }

    public static UIButtonVisual CreateRoundFab(
        string name,
        Transform parent,
        UITheme theme,
        Color faceColor,
        Color lipColor,
        Color iconColor,
        Sprite iconSprite,
        float size = 104f,
        bool withBadge = false)
    {
        float safeSize = Mathf.Max(theme.minTouchTarget, size);
        float lip = 8f;
        var root = CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(safeSize, safeSize);

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;

        var le = root.GetComponent<LayoutElement>();
        le.minWidth = safeSize;
        le.minHeight = safeSize;
        le.preferredWidth = safeSize;
        le.preferredHeight = safeSize;

        var lipObj = CreateChild("Lip", root.transform, typeof(Image));
        var lipRect = lipObj.GetComponent<RectTransform>();
        StretchFull(lipRect, 0f, 0f, 0f, lip);
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.circleSprite;
        lipImg.color = lipColor;
        lipImg.raycastTarget = false;

        var faceObj = CreateChild("Face", root.transform, typeof(Image));
        var faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect, 0f, lip, 0f, 0f);
        var faceBg = faceObj.GetComponent<Image>();
        faceBg.sprite = theme.circleSprite;
        faceBg.color = faceColor;
        faceBg.raycastTarget = false;

        var borderObj = CreateChild("Border", faceObj.transform, typeof(Image));
        StretchFull(borderObj.GetComponent<RectTransform>());
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.circleRingSprite;
        borderImg.color = lipColor;
        borderImg.raycastTarget = false;

        var iconObj = CreateChild("Icon", faceObj.transform, typeof(Image));
        var iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(44f, 44f);
        var iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.preserveAspect = true;
        iconImg.color = iconColor;
        iconImg.raycastTarget = false;

        GameObject badgeObj = null;
        TMP_Text badgeTmp = null;
        if (withBadge)
            (badgeObj, badgeTmp) = CreateBadgeChild(root.transform, theme, theme.chestnut);

        var button = root.GetComponent<Button>();
        ConfigureNoNavButton(button, hitImg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(button, faceBg, borderImg, iconImg, null, badgeObj, badgeTmp, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(faceColor, iconColor, faceColor, iconColor, lipColor);
        visual.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
        visual.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, lipColor);
        if (ActiveScaleConfig != null && ActiveTheme != null)
            AttachScaled(root, UIScaleRole.FabButton, safeSize / Mathf.Max(1f, ActiveTheme.fabSizePx));
        return visual;
    }

    public static UIButtonVisual CreateBorderlessIconButton(
        string name,
        Transform parent,
        UITheme theme,
        Color iconColor,
        Sprite iconSprite,
        float size = 96f,
        bool withBadge = false)
    {
        float safeSize = Mathf.Max(theme.minTouchTarget, size);
        var root = CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(safeSize, safeSize);

        var bg = root.GetComponent<Image>();
        bg.color = Color.clear;
        bg.canvasRenderer.cullTransparentMesh = false;

        var le = root.GetComponent<LayoutElement>();
        le.minWidth = safeSize;
        le.minHeight = safeSize;
        le.preferredWidth = safeSize;
        le.preferredHeight = safeSize;

        var faceObj = CreateChild("Face", root.transform, typeof(RectTransform));
        var faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect);

        var iconObj = CreateChild("Icon", faceRect, typeof(Image));
        var iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(48f, 48f);
        var iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.preserveAspect = true;
        iconImg.color = iconColor;
        iconImg.raycastTarget = false;

        GameObject badgeObj = null;
        TMP_Text badgeTmp = null;
        if (withBadge)
            (badgeObj, badgeTmp) = CreateBadgeChild(faceRect, theme, theme.honeyDark);

        var button = root.GetComponent<Button>();
        ConfigureNoNavButton(button, bg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(button, bg, null, iconImg, null, badgeObj, badgeTmp, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(Color.clear, iconColor, Color.clear, iconColor, Color.clear);
        visual.ConfigureDisabledColors(Color.clear, theme.disabledInk);
        visual.WireSticker(faceRect, null, UIButtonVisual.PressStyle.BorderlessTap, null);
        return visual;
    }

    public static (GameObject badgeObj, TMP_Text badgeTmp) CreateBadgeChild(Transform parent, UITheme theme, Color bgColor)
    {
        var badgeObj = CreateChild("Badge", parent, typeof(Image));
        var rect = badgeObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(2f, 2f);
        rect.sizeDelta = new Vector2(42f, 34f);

        var bg = badgeObj.GetComponent<Image>();
        bg.sprite = theme.pillSprite;
        bg.type = Image.Type.Sliced;
        bg.color = bgColor;
        bg.raycastTarget = false;

        var tmp = CreateLabel("Label", badgeObj.transform, theme.fontBold, 20f, Color.white, TextAlignmentOptions.Center, "0", false);
        StretchFull(tmp.rectTransform, 4f, 0f, 4f, 0f);

        // Complete-milestone ✓ (sprite, not a font glyph) toggled by UIButtonVisual.SetBadge(..., showCheck: true).
        var checkObj = CreateChild("CheckGlyph", badgeObj.transform, typeof(Image));
        var checkRect = checkObj.GetComponent<RectTransform>();
        checkRect.anchorMin = new Vector2(0.5f, 0.5f);
        checkRect.anchorMax = new Vector2(0.5f, 0.5f);
        checkRect.sizeDelta = new Vector2(24f, 24f);
        var checkImg = checkObj.GetComponent<Image>();
        checkImg.sprite = theme.iconCheck;
        checkImg.preserveAspect = true;
        checkImg.color = Color.white;
        checkImg.raycastTarget = false;
        checkObj.SetActive(false);
        return (badgeObj, tmp);
    }

    /// <summary>Expanding hollow ring (fabGlow, 2.0s loop) as the first child of a FAB so it renders behind the face.</summary>
    public static UIAttentionRing AttachAttentionRing(UIButtonVisual target, UITheme theme, Color color, bool rounded)
    {
        var ringObj = CreateChild("AttentionRing", target.transform, typeof(Image), typeof(UIAttentionRing));
        ringObj.transform.SetAsFirstSibling();
        var rect = ringObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        var img = ringObj.GetComponent<Image>();
        img.sprite = rounded ? theme.cardOutlineSprite : theme.circleRingSprite;
        img.type = rounded ? Image.Type.Sliced : Image.Type.Simple;
        img.color = new Color(color.r, color.g, color.b, 0f);
        img.raycastTarget = false;
        var ring = ringObj.GetComponent<UIAttentionRing>();
        ring.Wire(rect, img);
        return ring;
    }

    /// <summary>Converts a round sticker FAB into the 12px (44 uPx) rounded-square SaveShutter silhouette.</summary>
    public static void MakeFabRounded(UIButtonVisual fab, UITheme theme)
    {
        foreach (string childName in new[] { "Lip", "Face" })
        {
            Transform t = fab.transform.Find(childName);
            if (t == null)
                continue;
            var img = t.GetComponent<Image>();
            img.sprite = theme.cardSprite;
            img.type = Image.Type.Sliced;
        }

        Transform border = fab.transform.Find("Face/Border");
        if (border != null)
        {
            var bi = border.GetComponent<Image>();
            bi.sprite = theme.cardOutlineSprite;
            bi.type = Image.Type.Sliced;
        }
    }

    public static UIMaskedFillBar CreateMaskedBar(
        string name,
        Transform parent,
        UITheme theme,
        Color trackColor,
        Color fillColor,
        float height = 24f,
        Color? highlightColor = null)
    {
        var root = CreateChild(name, parent, typeof(RectTransform), typeof(Image), typeof(Mask), typeof(LayoutElement), typeof(UIMaskedFillBar));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, height);

        var le = root.GetComponent<LayoutElement>();
        le.minHeight = height;
        le.preferredHeight = height;
        le.flexibleWidth = 1f;

        var track = root.GetComponent<Image>();
        track.sprite = theme.barTrackSprite;
        track.type = Image.Type.Sliced;
        track.color = trackColor;
        track.raycastTarget = false;

        root.GetComponent<Mask>().showMaskGraphic = true;

        var fillObj = CreateChild("Fill", root.transform, typeof(Image));
        var fillRect = fillObj.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        var fill = fillObj.GetComponent<Image>();
        fill.sprite = theme.barFillSprite;
        fill.type = Image.Type.Simple;
        fill.color = fillColor;
        fill.raycastTarget = false;

        if (highlightColor.HasValue)
        {
            var hiObj = CreateChild("Highlight", fillObj.transform, typeof(Image));
            var hiRect = hiObj.GetComponent<RectTransform>();
            hiRect.anchorMin = new Vector2(0f, 0.58f);
            hiRect.anchorMax = new Vector2(1f, 0.88f);
            hiRect.offsetMin = new Vector2(10f, 0f);
            hiRect.offsetMax = new Vector2(-10f, 0f);
            var hiImg = hiObj.GetComponent<Image>();
            hiImg.sprite = theme.pillSprite;
            hiImg.type = Image.Type.Sliced;
            hiImg.color = highlightColor.Value;
            hiImg.raycastTarget = false;
        }

        var bar = root.GetComponent<UIMaskedFillBar>();
        bar.Wire(track, fill, fillRect);
        return bar;
    }

    public static Slider CreateNotchedSlider(
        string name,
        Transform parent,
        UITheme theme,
        bool vertical,
        float min,
        float max,
        bool wholeNumbers,
        int notchCount,
        Color fillColor,
        out Image thumbBg,
        out Image thumbBorder,
        out Image thumbIcon)
    {
        var root = CreateChild(name, parent, typeof(RectTransform), typeof(Image), typeof(Slider), typeof(LayoutElement));
        var le = root.GetComponent<LayoutElement>();
        if (vertical)
        {
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(72f, 240f);
            le.minWidth = 72f;
            le.preferredWidth = 72f;
            le.minHeight = 200f;
            le.preferredHeight = 240f;
        }
        else
        {
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(300f, 72f);
            le.minHeight = 72f;
            le.preferredHeight = 72f;
            le.flexibleWidth = 1f;
        }

        var hitArea = root.GetComponent<Image>();
        hitArea.color = Color.clear;
        hitArea.canvasRenderer.cullTransparentMesh = false;

        var trackObj = CreateChild("Track", root.transform, typeof(Image));
        var trackRect = trackObj.GetComponent<RectTransform>();
        if (vertical)
        {
            trackRect.anchorMin = new Vector2(0.5f, 0f);
            trackRect.anchorMax = new Vector2(0.5f, 1f);
            trackRect.sizeDelta = new Vector2(14f, 0f);
            trackRect.offsetMin = new Vector2(-7f, 24f);
            trackRect.offsetMax = new Vector2(7f, -24f);
        }
        else
        {
            trackRect.anchorMin = new Vector2(0f, 0.5f);
            trackRect.anchorMax = new Vector2(1f, 0.5f);
            trackRect.sizeDelta = new Vector2(0f, 14f);
            trackRect.offsetMin = new Vector2(28f, -7f);
            trackRect.offsetMax = new Vector2(-28f, 7f);
        }
        var trackImg = trackObj.GetComponent<Image>();
        trackImg.sprite = theme.pillSprite;
        trackImg.type = Image.Type.Sliced;
        trackImg.color = theme.sandstone;
        trackImg.raycastTarget = false;

        if (notchCount >= 2)
        {
            var notchRoot = CreateChild("Notches", trackObj.transform, typeof(RectTransform));
            StretchFull(notchRoot.GetComponent<RectTransform>());
            for (int i = 0; i < notchCount; i++)
            {
                float t = i / (float)(notchCount - 1);
                var dotObj = CreateChild($"Notch_{i}", notchRoot.transform, typeof(Image));
                var dotRect = dotObj.GetComponent<RectTransform>();
                dotRect.anchorMin = vertical ? new Vector2(0.5f, t) : new Vector2(t, 0.5f);
                dotRect.anchorMax = dotRect.anchorMin;
                dotRect.sizeDelta = new Vector2(16f, 16f);
                var dotImg = dotObj.GetComponent<Image>();
                dotImg.sprite = theme.circleSprite;
                dotImg.color = theme.taupe;
                dotImg.raycastTarget = false;
            }
        }

        var fillArea = CreateChild("Fill Area", root.transform, typeof(RectTransform));
        StretchFull(fillArea.GetComponent<RectTransform>(), vertical ? 0f : 28f, vertical ? 24f : 0f, vertical ? 0f : 28f, vertical ? 24f : 0f);
        var fillObj = CreateChild("Fill", fillArea.transform, typeof(Image));
        var fillRect = fillObj.GetComponent<RectTransform>();
        if (vertical)
        {
            fillRect.anchorMin = new Vector2(0.5f, 0f);
            fillRect.anchorMax = new Vector2(0.5f, 1f);
            fillRect.sizeDelta = new Vector2(14f, 0f);
        }
        else
        {
            fillRect.anchorMin = new Vector2(0f, 0.5f);
            fillRect.anchorMax = new Vector2(1f, 0.5f);
            fillRect.sizeDelta = new Vector2(0f, 14f);
        }
        var fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = theme.pillSprite;
        fillImg.type = Image.Type.Sliced;
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;

        var handleArea = CreateChild("Handle Slide Area", root.transform, typeof(RectTransform));
        StretchFull(handleArea.GetComponent<RectTransform>(), vertical ? 0f : 28f, vertical ? 24f : 0f, vertical ? 0f : 28f, vertical ? 24f : 0f);

        var handleObj = CreateChild("Handle", handleArea.transform, typeof(Image));
        var handleRect = handleObj.GetComponent<RectTransform>();
        handleRect.sizeDelta = new Vector2(60f, 60f);
        thumbBg = handleObj.GetComponent<Image>();
        thumbBg.sprite = theme.circleSprite;
        thumbBg.color = theme.ivory;

        var borderObj = CreateChild("Border", handleObj.transform, typeof(Image));
        StretchFull(borderObj.GetComponent<RectTransform>());
        thumbBorder = borderObj.GetComponent<Image>();
        thumbBorder.sprite = theme.circleRingSprite;
        thumbBorder.color = fillColor;
        thumbBorder.raycastTarget = false;

        var iconObj = CreateChild("Icon", handleObj.transform, typeof(Image));
        var iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(30f, 30f);
        thumbIcon = iconObj.GetComponent<Image>();
        thumbIcon.sprite = vertical ? theme.iconZoomPlus : theme.iconWaterDrop;
        thumbIcon.preserveAspect = true;
        thumbIcon.color = fillColor;
        thumbIcon.raycastTarget = false;

        var slider = root.GetComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        slider.direction = vertical ? Slider.Direction.BottomToTop : Slider.Direction.LeftToRight;
        slider.minValue = min;
        slider.maxValue = max;
        slider.wholeNumbers = wholeNumbers;
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = thumbBg;
        return slider;
    }

    public static GameObject BuildEarthHotspotPinPrefab(UITheme theme, string prefabPath)
    {
        var root = new GameObject("UI_HotspotPin", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIHotspotPin));
        try
        {
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = new Vector2(theme.minTouchTarget, theme.minTouchTarget);

            var hit = root.GetComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = false;

            var btn = root.GetComponent<Button>();
            ConfigureNoNavButton(btn, hit);

            var haloObj = CreateChild("PulseHalo", root.transform, typeof(Image));
            var haloRect = haloObj.GetComponent<RectTransform>();
            haloRect.anchorMin = new Vector2(0.5f, 0.5f);
            haloRect.anchorMax = new Vector2(0.5f, 0.5f);
            haloRect.sizeDelta = new Vector2(60f, 60f);
            var haloImg = haloObj.GetComponent<Image>();
            haloImg.sprite = theme.circleRingSprite;
            haloImg.color = new Color(1f, 1f, 1f, 0.55f);
            haloImg.raycastTarget = false;

            var markerObj = CreateChild("Marker", root.transform, typeof(Image));
            var markerRect = markerObj.GetComponent<RectTransform>();
            markerRect.anchorMin = new Vector2(0.5f, 0.5f);
            markerRect.anchorMax = new Vector2(0.5f, 0.5f);
            markerRect.sizeDelta = new Vector2(42f, 42f);
            var markerImg = markerObj.GetComponent<Image>();
            markerImg.sprite = theme.circleSprite;
            markerImg.color = theme.ivory;
            markerImg.raycastTarget = false;

            var fillObj = CreateChild("Fill", markerObj.transform, typeof(Image));
            var fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0.5f, 0.5f);
            fillRect.anchorMax = new Vector2(0.5f, 0.5f);
            fillRect.sizeDelta = new Vector2(28f, 28f);
            var fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = theme.circleSprite;
            fillImg.color = theme.moss;
            fillImg.raycastTarget = false;

            var badgeObj = CreateChild("DiscoveredBadge", markerObj.transform, typeof(Image));
            var badgeRect = badgeObj.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(1f, 1f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.pivot = new Vector2(0.5f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(-2f, -2f);
            badgeRect.sizeDelta = new Vector2(22f, 22f);
            var badgeBg = badgeObj.GetComponent<Image>();
            badgeBg.sprite = theme.circleSprite;
            badgeBg.color = theme.moss;
            badgeBg.raycastTarget = false;

            var checkObj = CreateChild("Check", badgeObj.transform, typeof(Image));
            var checkRect = checkObj.GetComponent<RectTransform>();
            checkRect.anchorMin = new Vector2(0.5f, 0.5f);
            checkRect.anchorMax = new Vector2(0.5f, 0.5f);
            checkRect.sizeDelta = new Vector2(13f, 13f);
            var checkImg = checkObj.GetComponent<Image>();
            checkImg.sprite = theme.iconCheck;
            checkImg.color = Color.white;
            checkImg.preserveAspect = true;
            checkImg.raycastTarget = false;
            badgeObj.SetActive(false);

            var tagObj = CreateChild("NameTag", root.transform, typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
            var tagRect = tagObj.GetComponent<RectTransform>();
            tagRect.anchorMin = new Vector2(0.5f, 0.5f);
            tagRect.anchorMax = new Vector2(0.5f, 0.5f);
            tagRect.pivot = new Vector2(0f, 0.5f);
            tagRect.anchoredPosition = new Vector2(36f, 0f);
            tagRect.sizeDelta = new Vector2(180f, 52f);

            var tagBg = tagObj.GetComponent<Image>();
            tagBg.sprite = theme.pillSprite;
            tagBg.type = Image.Type.Sliced;
            tagBg.color = theme.ivory;
            tagBg.raycastTarget = false;

            var tagBorder = CreateChild("Border", tagObj.transform, typeof(Image), typeof(LayoutElement));
            StretchFull(tagBorder.GetComponent<RectTransform>());
            var tagBorderImg = tagBorder.GetComponent<Image>();
            tagBorderImg.sprite = theme.cardOutlineSprite;
            tagBorderImg.type = Image.Type.Sliced;
            tagBorderImg.color = theme.sandstone;
            tagBorderImg.raycastTarget = false;
            tagBorder.GetComponent<LayoutElement>().ignoreLayout = true;

            var tagHlg = tagObj.GetComponent<HorizontalLayoutGroup>();
            tagHlg.padding = new RectOffset(18, 18, 8, 8);
            tagHlg.childAlignment = TextAnchor.MiddleCenter;
            tagHlg.childControlWidth = true;
            tagHlg.childControlHeight = true;
            tagHlg.childForceExpandWidth = false;
            tagHlg.childForceExpandHeight = false;

            var csf = tagObj.GetComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var tagTmp = CreateLabel("Label", tagObj.transform, theme.fontBold, theme.captionSize, theme.espresso, TextAlignmentOptions.Center, "Part", false);
            tagObj.SetActive(false);

            var pin = root.GetComponent<UIHotspotPin>();
            pin.Wire(rootRect, btn, haloRect, haloImg, markerRect, fillImg, badgeObj, tagRect, tagTmp);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    public static void AssertNoNullSerializedFields(Object target, params string[] allowedNullNames)
    {
        if (target == null)
            throw new InvalidOperationException("Target object is null.");

        var allowed = new HashSet<string>(allowedNullNames ?? Array.Empty<string>());
        var so = new SerializedObject(target);
        SerializedProperty prop = so.GetIterator();
        bool enterChildren = true;
        while (prop.NextVisible(enterChildren))
        {
            enterChildren = true;
            if (prop.name == "m_Script")
                continue;
            if (prop.propertyType == SerializedPropertyType.ObjectReference)
            {
                if (prop.objectReferenceValue == null && !allowed.Contains(prop.name) && !allowed.Contains(prop.propertyPath))
                    throw new InvalidOperationException($"Null serialized reference '{prop.propertyPath}' on {target.GetType().Name} ({target.name}).");
            }
        }
    }
}
