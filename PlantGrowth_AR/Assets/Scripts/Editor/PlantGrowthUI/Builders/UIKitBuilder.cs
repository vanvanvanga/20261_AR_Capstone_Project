using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Safe modular UI creation primitives aligned strictly with UI_DESIGN_SPEC.md (1280x2772 baseline).</summary>
public static class UIKitBuilder
{
    public static GameObject CreateChild(string name, Transform parent, params System.Type[] components)
    {
        var go = new GameObject(name, components);
        go.transform.SetParent(parent, false);
        return go;
    }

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

    public static void ConfigureNoNavButton(Button button, Graphic target)
    {
        if (button == null) return;
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        if (target != null) button.targetGraphic = target;
    }

    public static HorizontalLayoutGroup CreateHRow(
        string name, Transform parent, float spacing, TextAnchor align = TextAnchor.MiddleLeft,
        bool controlW = true, bool controlH = true, bool expandW = false, bool expandH = false,
        RectOffset padding = null)
    {
        GameObject go = CreateChild(name, parent, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var hlg = go.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = spacing;
        hlg.childAlignment = align;
        hlg.childControlWidth = controlW;
        hlg.childControlHeight = controlH;
        hlg.childForceExpandWidth = expandW;
        hlg.childForceExpandHeight = expandH;
        if (padding != null) hlg.padding = padding;
        return hlg;
    }

    public static VerticalLayoutGroup CreateVCol(
        string name, Transform parent, float spacing, TextAnchor align = TextAnchor.UpperLeft,
        bool controlW = true, bool controlH = true, bool expandW = true, bool expandH = false,
        RectOffset padding = null)
    {
        GameObject go = CreateChild(name, parent, typeof(RectTransform), typeof(VerticalLayoutGroup));
        var vlg = go.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = spacing;
        vlg.childAlignment = align;
        vlg.childControlWidth = controlW;
        vlg.childControlHeight = controlH;
        vlg.childForceExpandWidth = expandW;
        vlg.childForceExpandHeight = expandH;
        if (padding != null) vlg.padding = padding;
        return vlg;
    }

    public static TextMeshProUGUI CreateLabel(
        string name, Transform parent, TMP_FontAsset font, float size, Color color,
        TextAlignmentOptions align, string text = "", bool wrap = true, UIScaleConfig scale = null, UITheme theme = null)
    {
        GameObject go = CreateChild(name, parent, typeof(TextMeshProUGUI));
        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.font = font;
        tmp.fontSize = size;
        tmp.color = color;
        tmp.alignment = align;
        tmp.text = text ?? string.Empty;
        tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        tmp.raycastTarget = false;
        if (scale != null && theme != null)
            AttachScaled(go, scale, InferTextRole(size, theme));
        return tmp;
    }

    public static GameObject CreateStickerCard(
    string name, Transform parent, UITheme theme, Color faceColor, Color lipColor, Color borderColor,
    out RectTransform faceRect, out Image borderImg, float lipPx = -1f)
    {
        float lip = lipPx >= 0f ? lipPx : theme.stickerLipPx;
        GameObject root = CreateChild(name, parent, typeof(RectTransform), typeof(VerticalLayoutGroup));
        var vlg = root.GetComponent<VerticalLayoutGroup>();
        vlg.padding = new RectOffset(0, 0, 0, Mathf.RoundToInt(lip));
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = true;

        if (lip > 0.01f)
        {
            GameObject lipObj = CreateChild("Lip", root.transform, typeof(Image), typeof(LayoutElement));
            StretchFull(lipObj.GetComponent<RectTransform>());
            lipObj.GetComponent<LayoutElement>().ignoreLayout = true;
            var lipImg = lipObj.GetComponent<Image>();
            lipImg.sprite = theme.cardSprite;
            lipImg.type = Image.Type.Sliced;
            lipImg.color = lipColor;
            lipImg.raycastTarget = false;
        }

        GameObject faceObj = CreateChild("Face", root.transform, typeof(RectTransform));
        faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect);

        float fillInset = borderColor.a > 0.01f ? 3f : 0f;
        GameObject fillObj = CreateChild("Fill", faceObj.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(fillObj.GetComponent<RectTransform>(), fillInset, fillInset, fillInset, fillInset);
        fillObj.GetComponent<LayoutElement>().ignoreLayout = true;
        var faceBg = fillObj.GetComponent<Image>();
        faceBg.sprite = theme.cardSprite;
        faceBg.type = Image.Type.Sliced;
        faceBg.color = faceColor;

        GameObject borderObj = CreateChild("Border", faceObj.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(borderObj.GetComponent<RectTransform>());
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = borderColor;
        borderImg.raycastTarget = false;
        return root;
    }

    public static UIButtonVisual CreateStickerButton(
        string name, Transform parent, UITheme theme, UIScaleConfig scale,
        Color faceColor, Color lipColor, Color textColor, string labelText,
        Sprite iconSprite = null, float minWidth = 96f, float height = 108f, Color? borderColor = null)
    {
        float safeH = Mathf.Max(theme.minTouchTarget, height);
        float lip = Mathf.Max(8f, theme.stickerLipPx);
        GameObject root = CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(Mathf.Max(theme.minTouchTarget, minWidth), safeH);

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;

        var le = root.GetComponent<LayoutElement>();
        le.minWidth = Mathf.Max(theme.minTouchTarget, minWidth);
        le.minHeight = safeH;
        le.preferredHeight = safeH;

        GameObject lipObj = CreateChild("Lip", root.transform, typeof(Image));
        StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite;
        lipImg.type = Image.Type.Sliced;
        lipImg.color = lipColor;
        lipImg.raycastTarget = false;

        GameObject faceObj = CreateChild("Face", root.transform, typeof(RectTransform), typeof(HorizontalLayoutGroup));
        RectTransform faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect, 0f, lip, 0f, 0f);

        GameObject fillObj = CreateChild("Fill", faceObj.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(fillObj.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
        fillObj.GetComponent<LayoutElement>().ignoreLayout = true;
        var faceBg = fillObj.GetComponent<Image>();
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

        GameObject borderObj = CreateChild("Border", faceObj.transform, typeof(Image), typeof(LayoutElement));
        StretchFull(borderObj.GetComponent<RectTransform>());
        borderObj.GetComponent<LayoutElement>().ignoreLayout = true;
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = borderColor ?? lipColor;
        borderImg.raycastTarget = false;

        Image iconImg = null;
        if (iconSprite != null)
        {
            GameObject iconObj = CreateChild("Icon", faceObj.transform, typeof(Image), typeof(LayoutElement));
            var iconLe = iconObj.GetComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = 38f;
            iconLe.minHeight = iconLe.preferredHeight = 38f;
            iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.color = textColor;
            iconImg.raycastTarget = false;
        }

        TMP_Text tmp = CreateLabel("Label", faceObj.transform, theme.fontBold, theme.labelSize, textColor, TextAlignmentOptions.Center, labelText, false, scale, theme);
        tmp.gameObject.SetActive(!string.IsNullOrEmpty(labelText));
        Button button = root.GetComponent<Button>();
        ConfigureNoNavButton(button, hitImg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(button, faceBg, borderImg, iconImg, tmp, null, null, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(faceColor, textColor, faceColor, textColor, borderColor ?? lipColor);
        visual.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
        visual.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, lipColor);
        AttachScaled(root, scale, UIScaleRole.StickerButton, safeH / Mathf.Max(1f, theme.buttonHeightPx));
        return visual;
    }

    public static ScrollRect CreateScrollArea(string name, Transform parent, float spacing, out RectTransform content)
    {
        GameObject scrollObj = CreateChild(name, parent, typeof(Image), typeof(ScrollRect), typeof(LayoutElement));
        var le = scrollObj.GetComponent<LayoutElement>();
        le.minHeight = 0f;
        le.preferredHeight = 0f;
        le.flexibleHeight = 1f;
        var hit = scrollObj.GetComponent<Image>();
        hit.color = Color.clear;
        hit.canvasRenderer.cullTransparentMesh = false;

        GameObject viewport = CreateChild("Viewport", scrollObj.transform, typeof(RectTransform), typeof(RectMask2D));
        var vpRect = viewport.GetComponent<RectTransform>();
        StretchFull(vpRect);

        VerticalLayoutGroup contentVlg = CreateVCol("Content", viewport.transform, spacing);
        content = contentVlg.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(0f, 0f);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Subtle auto-hiding vertical scrollbar (appears only when content overflows viewport)
        GameObject sbObj = CreateChild("VerticalScrollbar", scrollObj.transform, typeof(RectTransform), typeof(Scrollbar));
        var sbRect = sbObj.GetComponent<RectTransform>();
        sbRect.anchorMin = new Vector2(1f, 0f);
        sbRect.anchorMax = new Vector2(1f, 1f);
        sbRect.pivot = new Vector2(1f, 0.5f);
        sbRect.anchoredPosition = new Vector2(-2f, 0f);
        sbRect.sizeDelta = new Vector2(10f, -16f);

        GameObject slidingArea = CreateChild("SlidingArea", sbObj.transform, typeof(RectTransform));
        StretchFull(slidingArea.GetComponent<RectTransform>());

        GameObject handleObj = CreateChild("Handle", slidingArea.transform, typeof(Image));
        var handleRect = handleObj.GetComponent<RectTransform>();
        StretchFull(handleRect);
        var handleImg = handleObj.GetComponent<Image>();
        handleImg.color = new Color(0.72f, 0.65f, 0.57f, 0.80f); // Warm taupe handle

        var sb = sbObj.GetComponent<Scrollbar>();
        sb.direction = Scrollbar.Direction.BottomToTop;
        sb.handleRect = handleRect;
        sb.targetGraphic = handleImg;
        sb.transition = Selectable.Transition.None;
        sb.navigation = new Navigation { mode = Navigation.Mode.None };

        var sr = scrollObj.GetComponent<ScrollRect>();
        sr.horizontal = false;
        sr.vertical = true;
        sr.movementType = ScrollRect.MovementType.Elastic;
        sr.elasticity = 0.1f;
        sr.inertia = true;
        sr.decelerationRate = 0.135f;
        sr.scrollSensitivity = 64f;
        sr.viewport = vpRect;
        sr.content = content;
        sr.verticalScrollbar = sb;
        sr.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return sr;
    }

    public static GameObject CreateHeaderDivider(Transform header, UITheme theme)
    {
        GameObject div = CreateChild("BottomDivider", header, typeof(Image), typeof(LayoutElement));
        div.GetComponent<LayoutElement>().ignoreLayout = true;
        var r = div.GetComponent<RectTransform>();
        r.anchorMin = new Vector2(0f, 0f);
        r.anchorMax = new Vector2(1f, 0f);
        r.pivot = new Vector2(0.5f, 0f);
        r.anchoredPosition = Vector2.zero;
        r.sizeDelta = new Vector2(0f, 4f);
        var img = div.GetComponent<Image>();
        img.color = theme.sandstone;
        img.raycastTarget = false;
        return div;
    }

    /// <summary>
    /// Creates an inward-facing L corner bracket using Unity UI Y-up coordinates (0 = bottom, 1 = top).
    /// Pass cornerAnchor = (0,1) Top-Left, (1,1) Top-Right, (0,0) Bottom-Left, (1,0) Bottom-Right.
    /// </summary>
    public static void CreateCornerBracket(Transform parent, UITheme theme, Vector2 cornerAnchor, float legLen = 84f, float thickness = 14f)
    {
        GameObject corner = CreateChild($"Corner_{cornerAnchor.x:0}_{cornerAnchor.y:0}", parent, typeof(RectTransform));
        var cr = corner.GetComponent<RectTransform>();
        cr.anchorMin = cornerAnchor;
        cr.anchorMax = cornerAnchor;
        cr.pivot = cornerAnchor;
        cr.anchoredPosition = Vector2.zero;
        cr.sizeDelta = new Vector2(legLen, legLen);

        void MakeBar(string barName, Vector2 size)
        {
            GameObject bar = CreateChild(barName, corner.transform, typeof(Image));
            var r = bar.GetComponent<RectTransform>();
            r.anchorMin = cornerAnchor;
            r.anchorMax = cornerAnchor;
            r.pivot = cornerAnchor;
            r.anchoredPosition = Vector2.zero;
            r.sizeDelta = size;
            var img = bar.GetComponent<Image>();
            img.sprite = theme.pillSprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 6f; // shrinks pill cap radius to match 14 uPx thickness (or set img.sprite = null for sharp corners)
            img.color = theme.chestnut;
            img.raycastTarget = false;
        }

        MakeBar("H", new Vector2(legLen, thickness));
        MakeBar("V", new Vector2(thickness, legLen));
    }

    public static Image CreateIconGlyph(string name, Transform parent, Sprite sprite, Color color, float size)
    {
        GameObject go = CreateChild(name, parent, typeof(Image), typeof(LayoutElement));
        var rect = go.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(size, size);
        var le = go.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = size;
        le.minHeight = le.preferredHeight = size;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;

        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static UIButtonVisual CreateRoundedFab(
        string name, Transform parent, UITheme theme, UIScaleConfig scale,
        Color faceColor, Color lipColor, Color iconColor, Sprite iconSprite,
        float size = 132f, Color? borderColor = null)
    {
        float safeSize = Mathf.Max(theme.minTouchTarget, size);
        float lip = Mathf.Max(10f, theme.stickerLipPx);
        Color effectiveBorder = borderColor ?? lipColor;

        GameObject root = CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(safeSize, safeSize);

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;

        var le = root.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = safeSize;
        le.minHeight = le.preferredHeight = safeSize;

        GameObject lipObj = CreateChild("Lip", root.transform, typeof(Image));
        StretchFull(lipObj.GetComponent<RectTransform>());
        var lipImg = lipObj.GetComponent<Image>();
        lipImg.sprite = theme.cardSprite;
        lipImg.type = Image.Type.Sliced;
        lipImg.color = lipColor;
        lipImg.raycastTarget = false;

        GameObject faceObj = CreateChild("Face", root.transform, typeof(RectTransform));
        RectTransform faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect, 0f, lip, 0f, 0f);

        GameObject fillObj = CreateChild("Fill", faceObj.transform, typeof(Image));
        StretchFull(fillObj.GetComponent<RectTransform>(), 3f, 3f, 3f, 3f);
        var faceBg = fillObj.GetComponent<Image>();
        faceBg.sprite = theme.cardSprite;
        faceBg.type = Image.Type.Sliced;
        faceBg.color = faceColor;
        faceBg.raycastTarget = false;

        GameObject borderObj = CreateChild("Border", faceObj.transform, typeof(Image));
        StretchFull(borderObj.GetComponent<RectTransform>());
        var borderImg = borderObj.GetComponent<Image>();
        borderImg.sprite = theme.cardOutlineSprite;
        borderImg.type = Image.Type.Sliced;
        borderImg.color = effectiveBorder;
        borderImg.raycastTarget = false;

        GameObject iconObj = CreateChild("Icon", faceObj.transform, typeof(Image));
        var iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0.5f, 0.5f);
        iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        float iconPx = Mathf.Round(safeSize * 0.44f);
        iconRect.sizeDelta = new Vector2(iconPx, iconPx);
        var iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.preserveAspect = true;
        iconImg.color = iconColor;
        iconImg.raycastTarget = false;

        Button button = root.GetComponent<Button>();
        ConfigureNoNavButton(button, hitImg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(button, faceBg, borderImg, iconImg, null, null, null, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(faceColor, iconColor, faceColor, iconColor, effectiveBorder);
        visual.ConfigureDisabledColors(theme.disabledBg, theme.disabledInk);
        visual.WireSticker(faceRect, lipImg, UIButtonVisual.PressStyle.StickerLip, lipColor);
        AttachScaled(root, scale, UIScaleRole.FabButton, safeSize / Mathf.Max(1f, theme.fabSizePx));
        return visual;
    }

    public static UIButtonVisual CreateBorderlessIconButton(
    string name, Transform parent, UITheme theme, Sprite iconSprite, Color iconColor,
    float hitSize = 118f, float iconSize = 68f)
    {
        float safeHit = Mathf.Max(theme.minTouchTarget, hitSize);
        GameObject root = CreateChild(name, parent, typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        root.GetComponent<RectTransform>().sizeDelta = new Vector2(safeHit, safeHit);

        var hitImg = root.GetComponent<Image>();
        hitImg.color = Color.clear;
        hitImg.canvasRenderer.cullTransparentMesh = false;

        var le = root.GetComponent<LayoutElement>();
        le.minWidth = le.preferredWidth = safeHit;
        le.minHeight = le.preferredHeight = safeHit;
        le.flexibleWidth = 0f;
        le.flexibleHeight = 0f;

        GameObject faceObj = CreateChild("Face", root.transform, typeof(RectTransform));
        RectTransform faceRect = faceObj.GetComponent<RectTransform>();
        StretchFull(faceRect);

        GameObject iconObj = CreateChild("Icon", faceObj.transform, typeof(Image));
        var iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(0.5f, 0.5f);
        iconRect.sizeDelta = new Vector2(iconSize, iconSize);
        var iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = iconSprite;
        iconImg.preserveAspect = true;
        iconImg.color = iconColor;
        iconImg.raycastTarget = false;

        Button button = root.GetComponent<Button>();
        ConfigureNoNavButton(button, hitImg);

        var visual = root.GetComponent<UIButtonVisual>();
        visual.Wire(button, null, null, iconImg, null, null, null, root.GetComponent<CanvasGroup>());
        visual.ConfigureColors(Color.clear, iconColor, Color.clear, iconColor, Color.clear);
        visual.ConfigureDisabledColors(Color.clear, theme.disabledInk);
        visual.WireSticker(faceRect, null, UIButtonVisual.PressStyle.BorderlessTap, null);
        return visual;
    }

    public static RectTransform AttachBadgePill(
    UIButtonVisual visual, UITheme theme, UIScaleConfig scale,
    Color pillColor, Color inkColor, float offsetX = -18f, float offsetY = -4f)
    {
        GameObject badge = CreateChild("BadgePill", visual.transform, typeof(Image), typeof(LayoutElement));
        badge.transform.SetAsLastSibling();
        badge.GetComponent<LayoutElement>().ignoreLayout = true;
        var rect = badge.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(offsetX, offsetY);
        rect.sizeDelta = new Vector2(62f, 56f);

        var bg = badge.GetComponent<Image>();
        bg.sprite = theme.pillSprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 2.4f;
        bg.color = pillColor;
        bg.raycastTarget = false;

        // Draw colored pill fill on top of Halo via child Fill, OR keep Halo behind by putting Halo as sibling:
        // Move Halo behind BadgePill's own Graphic by making BadgePill transparent and putting Fill inside:
        bg.color = Color.clear;
        GameObject fill = CreateChild("PillFill", badge.transform, typeof(Image));
        StretchFull(fill.GetComponent<RectTransform>());
        var fillImg = fill.GetComponent<Image>();
        fillImg.sprite = theme.pillSprite;
        fillImg.type = Image.Type.Sliced;
        fillImg.pixelsPerUnitMultiplier = 2.4f;
        fillImg.color = pillColor;
        fillImg.raycastTarget = false;

        TMP_Text countLabel = CreateLabel("Count", badge.transform, theme.fontBold, theme.microSize, inkColor, TextAlignmentOptions.Center, "0", false, scale, theme);
        StretchFull(countLabel.rectTransform, 4f, 0f, 4f, 0f);

        GameObject checkObj = CreateChild("CheckGlyph", badge.transform, typeof(Image));
        var checkRect = checkObj.GetComponent<RectTransform>();
        checkRect.anchorMin = checkRect.anchorMax = new Vector2(0.5f, 0.5f);
        checkRect.sizeDelta = new Vector2(30f, 30f);
        var checkImg = checkObj.GetComponent<Image>();
        checkImg.sprite = theme.iconCheck;
        checkImg.preserveAspect = true;
        checkImg.color = inkColor;
        checkImg.raycastTarget = false;
        checkObj.SetActive(false);

        badge.SetActive(false);

        visual.Wire(
            visual.Button,
            visual.Background,
            visual.Border,
            visual.Icon,
            visual.Label,
            badge,
            countLabel,
            visual.CanvasGroup);
        return rect;
    }
    public static UIAttentionRing AttachAttentionRing(UIButtonVisual visual, UITheme theme, Color ringColor)
    {
        GameObject ringObj = CreateChild("AttentionRing", visual.transform, typeof(Image), typeof(LayoutElement), typeof(UIAttentionRing));
        ringObj.transform.SetAsFirstSibling();
        ringObj.GetComponent<LayoutElement>().ignoreLayout = true;

        var ringRect = ringObj.GetComponent<RectTransform>();
        StretchFull(ringRect);

        var ringImg = ringObj.GetComponent<Image>();
        ringImg.sprite = theme.cardOutlineSprite;
        ringImg.type = Image.Type.Sliced;
        Color initial = ringColor;
        initial.a = 0f;
        ringImg.color = initial;
        ringImg.raycastTarget = false;

        var attention = ringObj.GetComponent<UIAttentionRing>();
        attention.Wire(ringRect, ringImg);
        return attention;
    }

    public static GameObject CreateRightPointerTriangle(
    string name, Transform parent, UITheme theme, Color fillColor, Color borderColor,
    Vector2 anchor, Vector2 anchoredPos, float size = 40f)
    {
        // Surface_CardOutline_24 has an exact 8.0 uPx stroke from x = -9.5 to x = -1.5 inside the card's right edge (x = 0).
        const float borderStroke = 8f;
        const float outerEdgeX = -1.5f;
        float fillShift = borderStroke * 1.41421356f; // 11.314 uPx horizontal shift => exact 8.0 uPx perpendicular border
        float clipWidth = size + 16f;
        float clipHeight = size * 1.8f;

        GameObject holder = CreateChild(name, parent, typeof(RectTransform), typeof(LayoutElement));
        holder.transform.SetAsLastSibling();
        holder.GetComponent<LayoutElement>().ignoreLayout = true;
        var hRect = holder.GetComponent<RectTransform>();
        hRect.anchorMin = hRect.anchorMax = anchor;
        hRect.pivot = new Vector2(0f, 0.5f);
        hRect.anchoredPosition = anchoredPos;
        hRect.sizeDelta = Vector2.zero;

        // 1. Outer Chestnut diamond clipped strictly to x >= -2 so its left half never enters the card interior.
        GameObject outerClip = CreateChild("OuterClip", holder.transform, typeof(RectTransform), typeof(RectMask2D));
        var ocRect = outerClip.GetComponent<RectTransform>();
        ocRect.anchorMin = ocRect.anchorMax = new Vector2(0f, 0.5f);
        ocRect.pivot = new Vector2(0f, 0.5f);
        ocRect.anchoredPosition = new Vector2(-2f, 0f);
        ocRect.sizeDelta = new Vector2(clipWidth, clipHeight);

        GameObject borderDiamond = CreateChild("BorderDiamond", outerClip.transform, typeof(Image));
        var bdRect = borderDiamond.GetComponent<RectTransform>();
        bdRect.anchorMin = bdRect.anchorMax = new Vector2(0f, 0.5f);
        bdRect.pivot = new Vector2(0.5f, 0.5f);
        bdRect.anchoredPosition = new Vector2(outerEdgeX - (-2f), 0f); // card-local x = -1.5
        bdRect.sizeDelta = new Vector2(size, size);
        bdRect.localRotation = Quaternion.Euler(0f, 0f, -45f);
        var bdImg = borderDiamond.GetComponent<Image>();
        bdImg.color = borderColor;
        bdImg.raycastTarget = false;

        // 2. Inner Ivory diamond shifted left by 8*sqrt(2) and clipped at x >= -11 (just inside inner border edge -9.5)
        //    so it seamlessly carves the modal's vertical right border along exact 45-degree miter lines.
        GameObject fillClip = CreateChild("FillClip", holder.transform, typeof(RectTransform), typeof(RectMask2D));
        var fcRect = fillClip.GetComponent<RectTransform>();
        fcRect.anchorMin = fcRect.anchorMax = new Vector2(0f, 0.5f);
        fcRect.pivot = new Vector2(0f, 0.5f);
        fcRect.anchoredPosition = new Vector2(-11f, 0f);
        fcRect.sizeDelta = new Vector2(clipWidth + 12f, clipHeight);

        GameObject fillDiamond = CreateChild("FillDiamond", fillClip.transform, typeof(Image));
        var fdRect = fillDiamond.GetComponent<RectTransform>();
        fdRect.anchorMin = fdRect.anchorMax = new Vector2(0f, 0.5f);
        fdRect.pivot = new Vector2(0.5f, 0.5f);
        fdRect.anchoredPosition = new Vector2((outerEdgeX - fillShift) - (-11f), 0f); // card-local x = -12.814
        fdRect.sizeDelta = new Vector2(size, size);
        fdRect.localRotation = Quaternion.Euler(0f, 0f, -45f);
        var fdImg = fillDiamond.GetComponent<Image>();
        fdImg.color = fillColor;
        fdImg.raycastTarget = false;

        return holder;
    }
    /// <summary>
    /// Creates a behind-bar dashed horizontal rule (used for MetricsComparisonCard top/mid gridlines).
    /// Non-raycastable and anchored horizontally inside the plot area.
    /// </summary>
    public static GameObject CreateDashedHorizontalRule(
        string name, Transform parent, Color color, float anchorY,
        float heightPx = 6f, int dashCount = 18, float dashRatio = 0.55f)
    {
        GameObject rule = CreateChild(name, parent, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        rule.GetComponent<LayoutElement>().ignoreLayout = true;

        var rect = rule.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, anchorY);
        rect.anchorMax = new Vector2(1f, anchorY);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, heightPx);

        int count = Mathf.Max(4, dashCount);
        float fillWeight = Mathf.Clamp(dashRatio, 0.2f, 0.85f);
        float gapWeight = 1f - fillWeight;

        var hlg = rule.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 0f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;

        for (int i = 0; i < count; i++)
        {
            GameObject dash = CreateChild($"D_{i}", rule.transform, typeof(Image), typeof(LayoutElement));
            var dLe = dash.GetComponent<LayoutElement>();
            dLe.flexibleWidth = fillWeight;
            dLe.minHeight = heightPx;
            var dImg = dash.GetComponent<Image>();
            dImg.color = color;
            dImg.raycastTarget = false;

            if (i < count - 1)
            {
                GameObject gap = CreateChild($"G_{i}", rule.transform, typeof(RectTransform), typeof(LayoutElement));
                gap.GetComponent<LayoutElement>().flexibleWidth = gapWeight;
            }
        }

        return rule;
    }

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

        // Surface_Pill is a 128×128 circle (63px border), so PPU = 128 / heightPx gives an exact 50% capsule radius.
        float pillPpu = 128f / Mathf.Max(12f, heightPx);

        var trackImg = trackObj.GetComponent<Image>();
        trackImg.sprite = theme.pillSprite;
        trackImg.type = Image.Type.Sliced;
        trackImg.pixelsPerUnitMultiplier = pillPpu;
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
        fillImg.sprite = theme.pillSprite;
        fillImg.type = Image.Type.Sliced;
        fillImg.pixelsPerUnitMultiplier = pillPpu;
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
            sImg.pixelsPerUnitMultiplier = 128f / Mathf.Max(8f, highlightHeightPx);
            sImg.color = highlightColor.Value;
            sImg.raycastTarget = false;
        }

        var bar = trackObj.GetComponent<UIMaskedFillBar>();
        bar.Wire(trackImg, fillImg, fillRect);
        return bar;
    }
    public static UIScaledElement AttachScaled(GameObject go, UIScaleConfig config, UIScaleRole role, float mult = 1f)
    {
        if (go == null || config == null) return null;
        UIScaledElement el = go.TryGetComponent(out UIScaledElement existing) && existing != null
            ? existing
            : go.AddComponent<UIScaledElement>();
        el.Configure(config, role, mult, false);
        return el;
    }

    private static UIScaleRole InferTextRole(float size, UITheme theme)
    {
        if (size >= theme.displayScoreSize - 4f) return UIScaleRole.DisplayScore;
        if (size >= theme.displaySize - 2f) return UIScaleRole.Display;
        if (size >= theme.titleSize - 2f) return UIScaleRole.Title;
        if (size >= theme.headingSize - 2f) return UIScaleRole.Heading;
        if (size >= theme.bodySize - 1f) return UIScaleRole.Body;
        if (size >= theme.labelSize - 1f) return UIScaleRole.Label;
        return size >= theme.captionSize - 1f ? UIScaleRole.Caption : UIScaleRole.Micro;
    }
}

// Stream DOPING DANCE by STEAKA