using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PlantGrowth.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Phase 1 editor tool that imports TMP Essentials, generates crisp SDF sprites/icons, builds UITheme, and authors base UI prefabs.</summary>
public static class BuildUIFoundation
{
    private const string UiRoot = "Assets/UI/PlantGrowth";
    private const string FontsFolder = UiRoot + "/Fonts";
    private const string SpritesFolder = UiRoot + "/Sprites";
    private const string IconsFolder = UiRoot + "/Icons";
    private const string PrefabsFolder = "Assets/Prefabs/UI/PlantGrowth";
    private const string ThemePath = UiRoot + "/PlantGrowthUITheme.asset";
    private const string TmpSettingsPath = "Assets/TextMesh Pro/Resources/TMP Settings.asset";
    private const string TmpPackageRelative = "Data/Resources/PackageManager/BuiltInPackages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

    [MenuItem("PlantGrowth/UI/Phase 1 - Build UI Foundation")]
    public static void BuildAll()
    {
        EnsureFolders();
        EnsureTmpEssentialsImported();

        GenerateShapeSprites();
        GenerateIconSprites();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ConfigureShapeImporters();
        ConfigureIconImporters();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var (regular, semiBold, bold) = ResolveFonts();
        UITheme theme = CreateOrUpdateTheme(regular, semiBold, bold);
        BuildPrefabs(theme);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        VerifyFoundation();
        Debug.Log("[BuildUIFoundation] Phase 1 UI foundation built successfully.");
    }

    [MenuItem("PlantGrowth/UI/Phase 1 - Verify Foundation")]
    public static void VerifyFoundation()
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath) == null)
            throw new InvalidOperationException($"Missing TMP Settings at {TmpSettingsPath}.");

        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
        if (theme == null)
            throw new InvalidOperationException($"Missing UITheme at {ThemePath}.");

        if (!theme.HasAllRequiredAssets(out string missing))
            throw new InvalidOperationException($"UITheme is missing required asset: {missing}");

        VerifyFontAsset(theme.fontRegular, nameof(theme.fontRegular));
        VerifyFontAsset(theme.fontSemiBold, nameof(theme.fontSemiBold));
        VerifyFontAsset(theme.fontBold, nameof(theme.fontBold));

        string[] prefabNames =
        {
            "UI_GlassCard",
            "UI_LightCard",
            "UI_IconButton",
            "UI_ActionPillButton",
            "UI_OptionChip",
            "UI_MaskedProgressBar",
            "UI_BadgePill"
        };

        foreach (string name in prefabNames)
        {
            string path = $"{PrefabsFolder}/{name}.prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new InvalidOperationException($"Missing prefab at {path}");

            Text[] legacyTexts = prefab.GetComponentsInChildren<Text>(true);
            if (legacyTexts.Length > 0)
                throw new InvalidOperationException($"Prefab {name} still contains legacy UnityEngine.UI.Text.");

            if (name is "UI_IconButton" or "UI_ActionPillButton" or "UI_OptionChip")
            {
                UIButtonVisual visual = prefab.GetComponent<UIButtonVisual>();
                if (visual == null || visual.Button == null || visual.Background == null || visual.CanvasGroup == null)
                    throw new InvalidOperationException($"Prefab {name} has incomplete UIButtonVisual wiring.");

                RectTransform rect = prefab.GetComponent<RectTransform>();
                LayoutElement layout = prefab.GetComponent<LayoutElement>();
                float minW = Mathf.Max(rect != null ? rect.sizeDelta.x : 0f, layout != null ? layout.minWidth : 0f);
                float minH = Mathf.Max(rect != null ? rect.sizeDelta.y : 0f, layout != null ? layout.minHeight : 0f);
                if (minW < theme.minTouchTarget || minH < theme.minTouchTarget)
                    throw new InvalidOperationException($"Prefab {name} touch target ({minW}x{minH}) is below {theme.minTouchTarget}.");
            }

            if (name == "UI_MaskedProgressBar")
            {
                UIMaskedFillBar bar = prefab.GetComponent<UIMaskedFillBar>();
                Mask mask = prefab.GetComponent<Mask>();
                if (bar == null || mask == null || bar.TrackImage == null || bar.FillImage == null || bar.FillRect == null)
                    throw new InvalidOperationException("UI_MaskedProgressBar has incomplete wiring.");
            }
        }

        Debug.Log("[VerifyFoundation] PASS: UITheme, TMP fonts, 7 shapes, 22 icons, and 7 base prefabs verified.");
    }

    private static void VerifyFontAsset(TMP_FontAsset fontAsset, string fieldName)
    {
        if (fontAsset == null || fontAsset.material == null || fontAsset.atlasTexture == null)
            throw new InvalidOperationException($"Font asset {fieldName} has missing material or atlas texture.");
    }

    private static void EnsureFolders()
    {
        EnsureFolder("Assets", "UI");
        EnsureFolder("Assets/UI", "PlantGrowth");
        EnsureFolder(UiRoot, "Sprites");
        EnsureFolder(UiRoot, "Icons");
        EnsureFolder("Assets", "Prefabs");
        EnsureFolder("Assets/Prefabs", "UI");
        EnsureFolder("Assets/Prefabs/UI", "PlantGrowth");
    }

    private static void EnsureFolder(string parent, string name)
    {
        string combined = $"{parent}/{name}";
        if (!AssetDatabase.IsValidFolder(combined))
            AssetDatabase.CreateFolder(parent, name);
    }

    private static void EnsureTmpEssentialsImported()
    {
        if (AssetDatabase.LoadAssetAtPath<TMP_Settings>(TmpSettingsPath) != null)
            return;

        string editorDir = Path.GetDirectoryName(EditorApplication.applicationPath);
        string packagePath = Path.GetFullPath(Path.Combine(editorDir ?? string.Empty, TmpPackageRelative));
        if (!File.Exists(packagePath))
            throw new FileNotFoundException("Could not find TMP Essential Resources.unitypackage", packagePath);

        UnityEditor.AssetPackage.Package.Import(packagePath, false);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
    }

    private static (TMP_FontAsset regular, TMP_FontAsset semiBold, TMP_FontAsset bold) ResolveFonts()
    {
        TMP_FontAsset liberation = FindLiberationSans();
        if (liberation == null)
            throw new InvalidOperationException("Could not locate LiberationSans SDF after TMP Essentials import.");

        TMP_FontAsset regular = TryBuildFontAsset("PlusJakartaSans-Regular", liberation) ?? liberation;
        TMP_FontAsset semiBold = TryBuildFontAsset("PlusJakartaSans-SemiBold", liberation) ?? regular;
        TMP_FontAsset bold = TryBuildFontAsset("PlusJakartaSans-Bold", liberation) ?? semiBold;
        return (regular, semiBold, bold);
    }

    private static TMP_FontAsset FindLiberationSans()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        string[] guids = AssetDatabase.FindAssets("LiberationSans SDF t:TMP_FontAsset");
        foreach (string guid in guids)
        {
            TMP_FontAsset asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null)
                return asset;
        }
        return null;
    }

    private static TMP_FontAsset TryBuildFontAsset(string fontBaseName, TMP_FontAsset fallback)
    {
        string ttfPath = $"{FontsFolder}/{fontBaseName}.ttf";
        Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
        if (sourceFont == null)
            return null;

        string sdfPath = $"{FontsFolder}/{fontBaseName} SDF.asset";
        TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
        if (existing != null && existing.material != null && existing.atlasTexture != null)
            return existing;

        if (existing != null)
            AssetDatabase.DeleteAsset(sdfPath);

        TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
            sourceFont,
            64,
            8,
            GlyphRenderMode.SDFAA,
            1024,
            1024,
            AtlasPopulationMode.Dynamic);
        if (fontAsset == null)
            return null;

        fontAsset.name = $"{fontBaseName} SDF";
        if (fallback != null)
            fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };

        AssetDatabase.CreateAsset(fontAsset, sdfPath);
        if (fontAsset.material != null)
        {
            fontAsset.material.name = $"{fontBaseName} SDF Material";
            AssetDatabase.AddObjectToAsset(fontAsset.material, sdfPath);
        }
        if (fontAsset.atlasTexture != null)
        {
            fontAsset.atlasTexture.name = $"{fontBaseName} SDF Atlas";
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, sdfPath);
        }
        EditorUtility.SetDirty(fontAsset);
        AssetDatabase.SaveAssets();
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(sdfPath);
    }

    private static void GenerateShapeSprites()
    {
        WriteSdfPng($"{SpritesFolder}/Surface_Card_24.png", 128, 128, (px, py) =>
            SdRoundedRectPx(px, py, 128f, 128f, 24f, 1.5f), supersample: 4);

        WriteSdfPng($"{SpritesFolder}/Surface_CardOutline_24.png", 128, 128, (px, py) =>
        {
            float d = SdRoundedRectPx(px, py, 128f, 128f, 24f, 1.5f);
            return Mathf.Abs(d + 1.25f) - 1.25f;
        }, supersample: 4);

        WriteSdfPng($"{SpritesFolder}/Surface_Pill.png", 128, 128, (px, py) =>
            Vector2.Distance(new Vector2(px, py), new Vector2(64f, 64f)) - 62.5f, supersample: 4);

        WriteSdfPng($"{SpritesFolder}/Surface_BarTrack.png", 64, 32, (px, py) =>
            SdRoundedRectPx(px, py, 64f, 32f, 15f, 1f), supersample: 4);

        WriteSolidPng($"{SpritesFolder}/Surface_BarFill.png", 16, 16, Color.white);

        WriteSdfPng($"{SpritesFolder}/Surface_Circle.png", 128, 128, (px, py) =>
            Vector2.Distance(new Vector2(px, py), new Vector2(64f, 64f)) - 61f, supersample: 4);

        WriteSdfPng($"{SpritesFolder}/Surface_CircleRing.png", 128, 128, (px, py) =>
        {
            float r = Vector2.Distance(new Vector2(px, py), new Vector2(64f, 64f));
            return Mathf.Abs(r - 57f) - 4f;
        }, supersample: 4);
    }

    private static void ConfigureShapeImporters()
    {
        ConfigureSpriteImporter($"{SpritesFolder}/Surface_Card_24.png", new Vector4(32, 32, 32, 32));
        ConfigureSpriteImporter($"{SpritesFolder}/Surface_CardOutline_24.png", new Vector4(32, 32, 32, 32));
        ConfigureSpriteImporter($"{SpritesFolder}/Surface_Pill.png", new Vector4(63, 63, 63, 63));
        ConfigureSpriteImporter($"{SpritesFolder}/Surface_BarTrack.png", new Vector4(15, 15, 15, 15));
        ConfigureSpriteImporter($"{SpritesFolder}/Surface_BarFill.png", Vector4.zero);
        ConfigureSpriteImporter($"{SpritesFolder}/Surface_Circle.png", Vector4.zero);
        ConfigureSpriteImporter($"{SpritesFolder}/Surface_CircleRing.png", Vector4.zero);
    }

    private static void GenerateIconSprites()
    {
        var icons = new Dictionary<string, Func<Vector2, float>>
        {
            ["Icon_Leaf"] = SdfLeaf,
            ["Icon_WaterDrop"] = SdfWaterDrop,
            ["Icon_WaterOff"] = SdfWaterOff,
            ["Icon_WaterExcess"] = SdfWaterExcess,
            ["Icon_Sun"] = SdfSun,
            ["Icon_Moon"] = SdfMoon,
            ["Icon_Play"] = SdfPlay,
            ["Icon_Pause"] = SdfPause,
            ["Icon_Replay"] = SdfReplay,
            ["Icon_Reset"] = SdfReset,
            ["Icon_Save"] = SdfSave,
            ["Icon_Compare"] = SdfCompare,
            ["Icon_Quiz"] = SdfQuiz,
            ["Icon_Hotspot"] = SdfHotspot,
            ["Icon_Zoom"] = SdfZoom,
            ["Icon_Help"] = SdfHelp,
            ["Icon_Check"] = SdfCheck,
            ["Icon_Close"] = SdfClose,
            ["Icon_ChevronDown"] = SdfChevronDown,
            ["Icon_Warning"] = SdfWarning,
            ["Icon_RotateGesture"] = SdfRotateGesture,
            ["Icon_PinchGesture"] = SdfPinchGesture
        };

        foreach (var kvp in icons)
        {
            Func<Vector2, float> sdf = kvp.Value;
            WriteSdfPng($"{IconsFolder}/{kvp.Key}.png", 96, 96, (px, py) =>
            {
                Vector2 p = new((px - 48f) / 48f, (py - 48f) / 48f);
                return sdf(p) * 48f;
            }, supersample: 4);
        }
    }

    private static void ConfigureIconImporters()
    {
        foreach (string file in Directory.GetFiles(IconsFolder, "*.png"))
            ConfigureSpriteImporter(file.Replace('\\', '/'), Vector4.zero);
    }

    private static void ConfigureSpriteImporter(string assetPath, Vector4 border)
    {
        var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer == null)
            return;

        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite)
        {
            importer.textureType = TextureImporterType.Sprite;
            changed = true;
        }
        if (importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.spriteImportMode = SpriteImportMode.Single;
            changed = true;
        }
        if (importer.spriteBorder != border)
        {
            importer.spriteBorder = border;
            changed = true;
        }
        if (importer.mipmapEnabled)
        {
            importer.mipmapEnabled = false;
            changed = true;
        }
        if (importer.wrapMode != TextureWrapMode.Clamp)
        {
            importer.wrapMode = TextureWrapMode.Clamp;
            changed = true;
        }
        if (importer.filterMode != FilterMode.Bilinear)
        {
            importer.filterMode = FilterMode.Bilinear;
            changed = true;
        }
        if (!importer.alphaIsTransparency)
        {
            importer.alphaIsTransparency = true;
            changed = true;
        }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            changed = true;
        }

        if (changed)
            importer.SaveAndReimport();
    }

    private static UITheme CreateOrUpdateTheme(TMP_FontAsset regular, TMP_FontAsset semiBold, TMP_FontAsset bold)
    {
        UITheme theme = AssetDatabase.LoadAssetAtPath<UITheme>(ThemePath);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<UITheme>();
            AssetDatabase.CreateAsset(theme, ThemePath);
        }

        theme.fontRegular = regular;
        theme.fontSemiBold = semiBold;
        theme.fontBold = bold;

        theme.cardSprite = LoadSprite($"{SpritesFolder}/Surface_Card_24.png");
        theme.cardOutlineSprite = LoadSprite($"{SpritesFolder}/Surface_CardOutline_24.png");
        theme.pillSprite = LoadSprite($"{SpritesFolder}/Surface_Pill.png");
        theme.barTrackSprite = LoadSprite($"{SpritesFolder}/Surface_BarTrack.png");
        theme.barFillSprite = LoadSprite($"{SpritesFolder}/Surface_BarFill.png");
        theme.circleSprite = LoadSprite($"{SpritesFolder}/Surface_Circle.png");
        theme.circleRingSprite = LoadSprite($"{SpritesFolder}/Surface_CircleRing.png");

        theme.iconLeaf = LoadSprite($"{IconsFolder}/Icon_Leaf.png");
        theme.iconWaterDrop = LoadSprite($"{IconsFolder}/Icon_WaterDrop.png");
        theme.iconWaterOff = LoadSprite($"{IconsFolder}/Icon_WaterOff.png");
        theme.iconWaterExcess = LoadSprite($"{IconsFolder}/Icon_WaterExcess.png");
        theme.iconSun = LoadSprite($"{IconsFolder}/Icon_Sun.png");
        theme.iconMoon = LoadSprite($"{IconsFolder}/Icon_Moon.png");
        theme.iconPlay = LoadSprite($"{IconsFolder}/Icon_Play.png");
        theme.iconPause = LoadSprite($"{IconsFolder}/Icon_Pause.png");
        theme.iconReplay = LoadSprite($"{IconsFolder}/Icon_Replay.png");
        theme.iconReset = LoadSprite($"{IconsFolder}/Icon_Reset.png");
        theme.iconSave = LoadSprite($"{IconsFolder}/Icon_Save.png");
        theme.iconCompare = LoadSprite($"{IconsFolder}/Icon_Compare.png");
        theme.iconQuiz = LoadSprite($"{IconsFolder}/Icon_Quiz.png");
        theme.iconHotspot = LoadSprite($"{IconsFolder}/Icon_Hotspot.png");
        theme.iconZoom = LoadSprite($"{IconsFolder}/Icon_Zoom.png");
        theme.iconHelp = LoadSprite($"{IconsFolder}/Icon_Help.png");
        theme.iconCheck = LoadSprite($"{IconsFolder}/Icon_Check.png");
        theme.iconClose = LoadSprite($"{IconsFolder}/Icon_Close.png");
        theme.iconChevronDown = LoadSprite($"{IconsFolder}/Icon_ChevronDown.png");
        theme.iconWarning = LoadSprite($"{IconsFolder}/Icon_Warning.png");
        theme.iconRotateGesture = LoadSprite($"{IconsFolder}/Icon_RotateGesture.png");
        theme.iconPinchGesture = LoadSprite($"{IconsFolder}/Icon_PinchGesture.png");

        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        return theme;
    }

    private static void BuildPrefabs(UITheme theme)
    {
        BuildCardPrefab("UI_GlassCard", theme, theme.hudSurface, theme.hudBorder);
        BuildCardPrefab("UI_LightCard", theme, theme.modalSurface, theme.modalBorder);
        BuildIconButtonPrefab(theme);
        BuildActionPillButtonPrefab(theme);
        BuildOptionChipPrefab(theme);
        BuildMaskedProgressBarPrefab(theme);
        BuildBadgePillPrefab(theme);
    }

    private static void BuildCardPrefab(string name, UITheme theme, Color fill, Color borderColor)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(VerticalLayoutGroup));
        try
        {
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(400f, 200f);

            var bg = root.GetComponent<Image>();
            bg.sprite = theme.cardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = fill;

            var layout = root.GetComponent<VerticalLayoutGroup>();
            int pad = Mathf.RoundToInt(theme.cardPadding);
            layout.padding = new RectOffset(pad, pad, pad, pad);
            layout.spacing = theme.elementGap;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var borderObj = CreateChild("Border", root.transform, typeof(Image), typeof(LayoutElement));
            StretchFull(borderObj.GetComponent<RectTransform>());
            var borderImg = borderObj.GetComponent<Image>();
            borderImg.sprite = theme.cardOutlineSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = borderColor;
            borderImg.raycastTarget = false;
            borderObj.GetComponent<LayoutElement>().ignoreLayout = true;

            SavePrefab(root, name);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildIconButtonPrefab(UITheme theme)
    {
        var root = new GameObject("UI_IconButton", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(LayoutElement), typeof(UIButtonVisual));
        try
        {
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(theme.minTouchTarget, theme.minTouchTarget);

            var layoutElement = root.GetComponent<LayoutElement>();
            layoutElement.minWidth = theme.minTouchTarget;
            layoutElement.minHeight = theme.minTouchTarget;
            layoutElement.preferredWidth = theme.minTouchTarget;
            layoutElement.preferredHeight = theme.minTouchTarget;

            var bg = root.GetComponent<Image>();
            bg.sprite = theme.pillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = theme.hudSurfaceElevated;

            var button = root.GetComponent<Button>();
            ConfigureButtonTransitions(button, bg);

            var borderObj = CreateChild("Border", root.transform, typeof(Image));
            StretchFull(borderObj.GetComponent<RectTransform>());
            var borderImg = borderObj.GetComponent<Image>();
            borderImg.sprite = theme.circleRingSprite;
            borderImg.type = Image.Type.Simple;
            borderImg.color = theme.hudBorder;
            borderImg.raycastTarget = false;

            var iconObj = CreateChild("Icon", root.transform, typeof(Image));
            var iconRect = iconObj.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(42f, 42f);
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = theme.iconHelp;
            iconImg.preserveAspect = true;
            iconImg.color = theme.hudInk;
            iconImg.raycastTarget = false;

            var (badgeObj, badgeTmp) = CreateBadgeChild(root.transform, theme);
            badgeObj.SetActive(false);

            var visual = root.GetComponent<UIButtonVisual>();
            visual.Wire(button, bg, borderImg, iconImg, null, badgeObj, badgeTmp, root.GetComponent<CanvasGroup>());
            visual.ConfigureColors(theme.hudSurfaceElevated, theme.hudInk, theme.emerald, Color.white, theme.hudBorder);

            SavePrefab(root, "UI_IconButton");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildActionPillButtonPrefab(UITheme theme)
    {
        var root = new GameObject("UI_ActionPillButton", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(UIButtonVisual));
        try
        {
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(240f, theme.minTouchTarget);

            var le = root.GetComponent<LayoutElement>();
            le.minWidth = theme.minTouchTarget;
            le.minHeight = theme.minTouchTarget;
            le.preferredHeight = theme.minTouchTarget;

            var bg = root.GetComponent<Image>();
            bg.sprite = theme.pillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = theme.emerald;

            var button = root.GetComponent<Button>();
            ConfigureButtonTransitions(button, bg);

            var hlg = root.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(28, 28, 16, 16);
            hlg.spacing = 12f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var iconObj = CreateChild("Icon", root.transform, typeof(Image), typeof(LayoutElement));
            var iconLe = iconObj.GetComponent<LayoutElement>();
            iconLe.minWidth = 34f;
            iconLe.minHeight = 34f;
            iconLe.preferredWidth = 34f;
            iconLe.preferredHeight = 34f;
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = theme.iconPlay;
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            iconImg.raycastTarget = false;

            var labelObj = CreateChild("Label", root.transform, typeof(TextMeshProUGUI));
            var tmp = labelObj.GetComponent<TextMeshProUGUI>();
            tmp.font = theme.fontSemiBold;
            tmp.fontSize = theme.bodySize;
            tmp.color = Color.white;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = "Action";
            tmp.raycastTarget = false;

            var (badgeObj, badgeTmp) = CreateBadgeChild(root.transform, theme);
            var badgeLe = badgeObj.AddComponent<LayoutElement>();
            badgeLe.ignoreLayout = true;
            badgeObj.SetActive(false);

            var visual = root.GetComponent<UIButtonVisual>();
            visual.Wire(button, bg, null, iconImg, tmp, badgeObj, badgeTmp, root.GetComponent<CanvasGroup>());
            visual.ConfigureColors(theme.emerald, Color.white, theme.emeraldDark, Color.white);

            SavePrefab(root, "UI_ActionPillButton");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildOptionChipPrefab(UITheme theme)
    {
        var root = new GameObject("UI_OptionChip", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button), typeof(HorizontalLayoutGroup), typeof(LayoutElement), typeof(UIButtonVisual));
        try
        {
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(220f, theme.minTouchTarget);

            var le = root.GetComponent<LayoutElement>();
            le.minWidth = theme.minTouchTarget;
            le.minHeight = theme.minTouchTarget;
            le.preferredHeight = theme.minTouchTarget;
            le.flexibleWidth = 1f;

            var bg = root.GetComponent<Image>();
            bg.sprite = theme.cardSprite;
            bg.type = Image.Type.Sliced;
            bg.color = theme.hudSurface;

            var button = root.GetComponent<Button>();
            ConfigureButtonTransitions(button, bg);

            var hlg = root.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(20, 20, 14, 14);
            hlg.spacing = 10f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var borderObj = CreateChild("Border", root.transform, typeof(Image), typeof(LayoutElement));
            StretchFull(borderObj.GetComponent<RectTransform>());
            var borderImg = borderObj.GetComponent<Image>();
            borderImg.sprite = theme.cardOutlineSprite;
            borderImg.type = Image.Type.Sliced;
            borderImg.color = theme.hudBorder;
            borderImg.raycastTarget = false;
            borderObj.GetComponent<LayoutElement>().ignoreLayout = true;

            var iconObj = CreateChild("Icon", root.transform, typeof(Image), typeof(LayoutElement));
            var iconLe = iconObj.GetComponent<LayoutElement>();
            iconLe.minWidth = 32f;
            iconLe.minHeight = 32f;
            iconLe.preferredWidth = 32f;
            iconLe.preferredHeight = 32f;
            var iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = theme.iconWaterDrop;
            iconImg.preserveAspect = true;
            iconImg.color = theme.hudInk;
            iconImg.raycastTarget = false;

            var labelObj = CreateChild("Label", root.transform, typeof(TextMeshProUGUI));
            var tmp = labelObj.GetComponent<TextMeshProUGUI>();
            tmp.font = theme.fontSemiBold;
            tmp.fontSize = theme.labelSize;
            tmp.color = theme.hudInk;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = "Option";
            tmp.raycastTarget = false;

            var visual = root.GetComponent<UIButtonVisual>();
            visual.Wire(button, bg, borderImg, iconImg, tmp, null, null, root.GetComponent<CanvasGroup>());
            visual.ConfigureColors(theme.hudSurface, theme.hudInk, theme.waterTint, theme.waterDark);

            SavePrefab(root, "UI_OptionChip");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildMaskedProgressBarPrefab(UITheme theme)
    {
        var root = new GameObject("UI_MaskedProgressBar", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(LayoutElement), typeof(UIMaskedFillBar));
        try
        {
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(360f, 22f);

            var le = root.GetComponent<LayoutElement>();
            le.minHeight = 18f;
            le.preferredHeight = 22f;
            le.flexibleWidth = 1f;

            var track = root.GetComponent<Image>();
            track.sprite = theme.barTrackSprite;
            track.type = Image.Type.Sliced;
            track.color = theme.hudTrack;
            track.raycastTarget = false;

            var mask = root.GetComponent<Mask>();
            mask.showMaskGraphic = true;

            var fillObj = CreateChild("Fill", root.transform, typeof(Image));
            var fillRect = fillObj.GetComponent<RectTransform>();
            StretchFull(fillRect);
            var fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = theme.barFillSprite;
            fillImg.type = Image.Type.Simple;
            fillImg.color = theme.emerald;
            fillImg.raycastTarget = false;

            var bar = root.GetComponent<UIMaskedFillBar>();
            bar.Wire(track, fillImg, fillRect);
            bar.SetProgress(0.5f);

            SavePrefab(root, "UI_MaskedProgressBar");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildBadgePillPrefab(UITheme theme)
    {
        var root = new GameObject("UI_BadgePill", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        try
        {
            var rect = root.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160f, 48f);

            var bg = root.GetComponent<Image>();
            bg.sprite = theme.pillSprite;
            bg.type = Image.Type.Sliced;
            bg.color = theme.emeraldTint;
            bg.raycastTarget = false;

            var hlg = root.GetComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(18, 18, 8, 8);
            hlg.spacing = 8f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var fitter = root.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var dotObj = CreateChild("Dot", root.transform, typeof(Image), typeof(LayoutElement));
            var dotLe = dotObj.GetComponent<LayoutElement>();
            dotLe.minWidth = 14f;
            dotLe.minHeight = 14f;
            dotLe.preferredWidth = 14f;
            dotLe.preferredHeight = 14f;
            var dotImg = dotObj.GetComponent<Image>();
            dotImg.sprite = theme.circleSprite;
            dotImg.color = theme.emerald;
            dotImg.raycastTarget = false;

            var labelObj = CreateChild("Label", root.transform, typeof(TextMeshProUGUI));
            var tmp = labelObj.GetComponent<TextMeshProUGUI>();
            tmp.font = theme.fontSemiBold;
            tmp.fontSize = theme.labelSize;
            tmp.color = theme.emeraldDark;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.text = "Day 0";
            tmp.raycastTarget = false;

            SavePrefab(root, "UI_BadgePill");
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static (GameObject badgeObj, TMP_Text badgeTmp) CreateBadgeChild(Transform parent, UITheme theme)
    {
        var badgeObj = CreateChild("Badge", parent, typeof(Image));
        var rect = badgeObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(4f, 4f);
        rect.sizeDelta = new Vector2(36f, 36f);

        var bg = badgeObj.GetComponent<Image>();
        bg.sprite = theme.pillSprite;
        bg.type = Image.Type.Sliced;
        bg.color = theme.emerald;
        bg.raycastTarget = false;

        var labelObj = CreateChild("Label", badgeObj.transform, typeof(TextMeshProUGUI));
        StretchFull(labelObj.GetComponent<RectTransform>());
        var tmp = labelObj.GetComponent<TextMeshProUGUI>();
        tmp.font = theme.fontBold;
        tmp.fontSize = 20f;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.text = "2";
        tmp.raycastTarget = false;

        return (badgeObj, tmp);
    }

    private static void ConfigureButtonTransitions(Button button, Graphic target)
    {
        button.targetGraphic = target;
        ColorBlock colors = ColorBlock.defaultColorBlock;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.95f, 0.98f, 0.95f, 1f);
        colors.pressedColor = new Color(0.84f, 0.90f, 0.86f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = Color.white;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private static GameObject CreateChild(string name, Transform parent, params Type[] components)
    {
        var go = new GameObject(name, components);
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void SavePrefab(GameObject root, string name)
    {
        string path = $"{PrefabsFolder}/{name}.prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
    }

    private static Sprite LoadSprite(string assetPath) =>
        AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

    // ------------------------------------------------------------------
    // 4x SSAA Signed Distance Field PNG Rasterization
    // ------------------------------------------------------------------

    private static void WriteSolidPng(string assetPath, int width, int height, Color color)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color32 c = color;
        var pixels = new Color32[width * height];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = c;
        texture.SetPixels32(pixels);
        texture.Apply(false);
        File.WriteAllBytes(assetPath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    private static void WriteSdfPng(string assetPath, int width, int height, Func<float, float, float> signedDistPx, int supersample)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        var pixels = new Color32[width * height];
        float invSs = 1f / supersample;
        float norm = 1f / (supersample * supersample);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float coverage = 0f;
                for (int sy = 0; sy < supersample; sy++)
                {
                    float py = y + (sy + 0.5f) * invSs;
                    for (int sx = 0; sx < supersample; sx++)
                    {
                        float px = x + (sx + 0.5f) * invSs;
                        float d = signedDistPx(px, py);
                        coverage += Mathf.Clamp01(0.5f - d);
                    }
                }
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(coverage * norm) * 255f);
                pixels[y * width + x] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false);
        File.WriteAllBytes(assetPath, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
    }

    private static float SdRoundedRectPx(float px, float py, float width, float height, float radius, float inset)
    {
        Vector2 center = new(width * 0.5f, height * 0.5f);
        Vector2 halfExtents = new(width * 0.5f - inset, height * 0.5f - inset);
        Vector2 p = new(Mathf.Abs(px - center.x), Mathf.Abs(py - center.y));
        Vector2 q = p - (halfExtents - new Vector2(radius, radius));
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + Vector2.Max(q, Vector2.zero).magnitude - radius;
    }

    // ------------------------------------------------------------------
    // SDF Icon Definitions (p in [-1, 1], returns normalized distance; * 48 = px)
    // ------------------------------------------------------------------

    private const float Stroke = 0.075f;

    private static float SdfLeaf(Vector2 p)
    {
        // Angled leaf blade + short stem + subtracted central vein.
        Vector2 q = Rotate(p - new Vector2(0.04f, 0.04f), -0.65f);
        float c1 = Vector2.Distance(q, new Vector2(0f, -0.52f)) - 0.88f;
        float c2 = Vector2.Distance(q, new Vector2(0f, 0.52f)) - 0.88f;
        float blade = Mathf.Max(c1, c2);
        float stem = SdSegment(p, new Vector2(-0.60f, -0.62f), new Vector2(-0.18f, -0.20f)) - 0.055f;
        float vein = SdSegment(q, new Vector2(-0.42f, 0f), new Vector2(0.45f, 0f)) - 0.032f;
        return Mathf.Min(Mathf.Max(blade, -vein), stem);
    }

    private static float SdfWaterDrop(Vector2 p)
    {
        float circle = Vector2.Distance(p, new Vector2(0f, -0.18f)) - 0.44f;
        float tip = SdTriangle(p, new Vector2(0f, 0.68f), new Vector2(-0.415f, -0.02f), new Vector2(0.415f, -0.02f)) - 0.02f;
        return Mathf.Min(circle, tip);
    }

    private static float SdfWaterOff(Vector2 p)
    {
        float drop = SdfWaterDrop(p);
        float slashCut = SdSegment(p, new Vector2(-0.72f, 0.72f), new Vector2(0.72f, -0.72f)) - 0.14f;
        float slash = SdSegment(p, new Vector2(-0.68f, 0.68f), new Vector2(0.68f, -0.68f)) - Stroke;
        return Mathf.Min(Mathf.Max(drop, -slashCut), slash);
    }

    private static float SdfWaterExcess(Vector2 p)
    {
        float drop = SdfWaterDrop((p - new Vector2(0f, 0.14f)) / 0.78f) * 0.78f;
        float wave1 = Mathf.Abs(p.y + 0.42f - 0.05f * Mathf.Sin(p.x * 6f)) - 0.055f;
        wave1 = Mathf.Max(wave1, Mathf.Abs(p.x) - 0.62f);
        float wave2 = Mathf.Abs(p.y + 0.64f - 0.05f * Mathf.Sin(p.x * 6f)) - 0.055f;
        wave2 = Mathf.Max(wave2, Mathf.Abs(p.x) - 0.50f);
        return Mathf.Min(drop, Mathf.Min(wave1, wave2));
    }

    private static float SdfSun(Vector2 p)
    {
        float core = Vector2.Distance(p, Vector2.zero) - 0.30f;
        float rays = 10f;
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 0.25f;
            Vector2 dir = new(Mathf.Cos(a), Mathf.Sin(a));
            rays = Mathf.Min(rays, SdSegment(p, dir * 0.48f, dir * 0.68f) - 0.06f);
        }
        return Mathf.Min(core, rays);
    }

    private static float SdfMoon(Vector2 p)
    {
        float outer = Vector2.Distance(p, new Vector2(-0.04f, 0f)) - 0.58f;
        float inner = Vector2.Distance(p, new Vector2(0.28f, 0.22f)) - 0.48f;
        return Mathf.Max(outer, -inner);
    }

    private static float SdfPlay(Vector2 p)
    {
        return SdTriangle(p, new Vector2(-0.34f, 0.50f), new Vector2(-0.34f, -0.50f), new Vector2(0.52f, 0f)) - 0.07f;
    }

    private static float SdfPause(Vector2 p)
    {
        float left = SdRoundedBox(p - new Vector2(-0.26f, 0f), new Vector2(0.14f, 0.48f), 0.06f);
        float right = SdRoundedBox(p - new Vector2(0.26f, 0f), new Vector2(0.14f, 0.48f), 0.06f);
        return Mathf.Min(left, right);
    }

    private static float SdfReplay(Vector2 p)
    {
        // Clockwise open ring ending in an arrow at top-right.
        float ring = Mathf.Abs(p.magnitude - 0.48f) - Stroke;
        float angle = Mathf.Atan2(p.y, p.x); // -pi .. pi
        // Leave gap in upper-right quadrant [0.25 .. 1.05] rad.
        float inGap = (angle > 0.15f && angle < 0.95f) ? 0.5f : -1f;
        float arc = Mathf.Max(ring, inGap);
        float head = SdTriangle(p, new Vector2(0.46f, 0.28f), new Vector2(0.22f, 0.56f), new Vector2(0.62f, 0.58f)) - 0.03f;
        return Mathf.Min(arc, head);
    }

    private static float SdfReset(Vector2 p)
    {
        // Counter-clockwise arc arrow + center dot.
        float ring = Mathf.Abs(p.magnitude - 0.48f) - Stroke;
        float angle = Mathf.Atan2(p.y, p.x);
        float inGap = (angle > 2.2f || angle < -2.35f) ? 0.5f : -1f;
        float arc = Mathf.Max(ring, inGap);
        float head = SdTriangle(p, new Vector2(-0.48f, 0.24f), new Vector2(-0.22f, 0.52f), new Vector2(-0.62f, 0.56f)) - 0.03f;
        float dot = Vector2.Distance(p, Vector2.zero) - 0.12f;
        return Mathf.Min(Mathf.Min(arc, head), dot);
    }

    private static float SdfSave(Vector2 p)
    {
        // Tray + downward arrow.
        float left = SdSegment(p, new Vector2(-0.54f, -0.14f), new Vector2(-0.54f, -0.52f)) - Stroke;
        float bottom = SdSegment(p, new Vector2(-0.54f, -0.52f), new Vector2(0.54f, -0.52f)) - Stroke;
        float right = SdSegment(p, new Vector2(0.54f, -0.52f), new Vector2(0.54f, -0.14f)) - Stroke;
        float shaft = SdSegment(p, new Vector2(0f, 0.60f), new Vector2(0f, -0.14f)) - Stroke;
        float arrowL = SdSegment(p, new Vector2(-0.26f, 0.12f), new Vector2(0f, -0.18f)) - Stroke;
        float arrowR = SdSegment(p, new Vector2(0.26f, 0.12f), new Vector2(0f, -0.18f)) - Stroke;
        return Mathf.Min(Mathf.Min(left, bottom), Mathf.Min(right, Mathf.Min(shaft, Mathf.Min(arrowL, arrowR))));
    }

    private static float SdfCompare(Vector2 p)
    {
        float b1 = SdRoundedBox(p - new Vector2(-0.38f, -0.14f), new Vector2(0.11f, 0.36f), 0.04f);
        float b2 = SdRoundedBox(p - new Vector2(0f, 0.06f), new Vector2(0.11f, 0.56f), 0.04f);
        float b3 = SdRoundedBox(p - new Vector2(0.38f, -0.04f), new Vector2(0.11f, 0.46f), 0.04f);
        float baseLine = SdSegment(p, new Vector2(-0.62f, -0.60f), new Vector2(0.62f, -0.60f)) - 0.055f;
        return Mathf.Min(Mathf.Min(b1, b2), Mathf.Min(b3, baseLine));
    }

    private static float SdfQuiz(Vector2 p)
    {
        float box = Mathf.Abs(SdRoundedBox(p, new Vector2(0.58f, 0.58f), 0.16f)) - 0.06f;
        float question = SdfQuestionGlyph(p * 1.15f) / 1.15f;
        return Mathf.Min(box, question);
    }

    private static float SdfHotspot(Vector2 p)
    {
        float ring = Mathf.Abs(Vector2.Distance(p, new Vector2(0f, 0.14f)) - 0.38f) - Stroke;
        float pinTip = SdSegment(p, new Vector2(0f, -0.24f), new Vector2(0f, -0.64f)) - Stroke;
        float dot = Vector2.Distance(p, new Vector2(0f, 0.14f)) - 0.14f;
        return Mathf.Min(ring, Mathf.Min(pinTip, dot));
    }

    private static float SdfZoom(Vector2 p)
    {
        float ring = Mathf.Abs(Vector2.Distance(p, new Vector2(-0.14f, 0.14f)) - 0.38f) - Stroke;
        float handle = SdSegment(p, new Vector2(0.14f, -0.14f), new Vector2(0.56f, -0.56f)) - 0.09f;
        return Mathf.Min(ring, handle);
    }

    private static float SdfHelp(Vector2 p)
    {
        float ring = Mathf.Abs(p.magnitude - 0.62f) - 0.065f;
        float question = SdfQuestionGlyph(p * 1.15f) / 1.15f;
        return Mathf.Min(ring, question);
    }

    private static float SdfQuestionGlyph(Vector2 p)
    {
        float ring = Mathf.Abs(Vector2.Distance(p, new Vector2(0f, 0.22f)) - 0.20f) - 0.06f;
        float mask = Mathf.Max(p.x < 0f && p.y < 0.20f ? 1f : -1f, ring);
        float stem = SdSegment(p, new Vector2(0f, 0.02f), new Vector2(0f, -0.14f)) - 0.06f;
        float dot = Vector2.Distance(p, new Vector2(0f, -0.36f)) - 0.075f;
        return Mathf.Min(Mathf.Min(mask, stem), dot);
    }

    private static float SdfCheck(Vector2 p)
    {
        float a = SdSegment(p, new Vector2(-0.48f, -0.02f), new Vector2(-0.12f, -0.38f)) - 0.09f;
        float b = SdSegment(p, new Vector2(-0.12f, -0.38f), new Vector2(0.52f, 0.36f)) - 0.09f;
        return Mathf.Min(a, b);
    }

    private static float SdfClose(Vector2 p)
    {
        float a = SdSegment(p, new Vector2(-0.44f, -0.44f), new Vector2(0.44f, 0.44f)) - 0.085f;
        float b = SdSegment(p, new Vector2(-0.44f, 0.44f), new Vector2(0.44f, -0.44f)) - 0.085f;
        return Mathf.Min(a, b);
    }

    private static float SdfChevronDown(Vector2 p)
    {
        float a = SdSegment(p, new Vector2(-0.44f, 0.20f), new Vector2(0f, -0.24f)) - 0.085f;
        float b = SdSegment(p, new Vector2(0f, -0.24f), new Vector2(0.44f, 0.20f)) - 0.085f;
        return Mathf.Min(a, b);
    }

    private static float SdfWarning(Vector2 p)
    {
        float outer = SdTriangle(p, new Vector2(0f, 0.58f), new Vector2(-0.62f, -0.48f), new Vector2(0.62f, -0.48f)) - 0.07f;
        float inner = SdTriangle(p, new Vector2(0f, 0.36f), new Vector2(-0.42f, -0.34f), new Vector2(0.42f, -0.34f)) - 0.03f;
        float outline = Mathf.Max(outer, -inner);
        float bar = SdSegment(p, new Vector2(0f, 0.18f), new Vector2(0f, -0.08f)) - 0.06f;
        float dot = Vector2.Distance(p, new Vector2(0f, -0.24f)) - 0.065f;
        return Mathf.Min(outline, Mathf.Min(bar, dot));
    }

    private static float SdfRotateGesture(Vector2 p)
    {
        // Elliptical orbit arc + arrowhead.
        Vector2 ep = new(p.x, p.y * 1.6f);
        float ellipse = Mathf.Abs(ep.magnitude - 0.62f) / 1.6f - 0.065f;
        if (p.y > 0.16f)
            ellipse = 0.5f;
        float arrow = SdTriangle(p, new Vector2(0.18f, -0.38f), new Vector2(0.46f, -0.52f), new Vector2(0.42f, -0.20f)) - 0.02f;
        float axis = SdSegment(p, new Vector2(0f, 0.56f), new Vector2(0f, -0.10f)) - 0.06f;
        return Mathf.Min(Mathf.Min(ellipse, arrow), axis);
    }

    private static float SdfPinchGesture(Vector2 p)
    {
        float shaft = SdSegment(p, new Vector2(-0.52f, -0.52f), new Vector2(0.52f, 0.52f)) - 0.06f;
        float tr1 = SdSegment(p, new Vector2(0.54f, 0.54f), new Vector2(0.20f, 0.54f)) - 0.06f;
        float tr2 = SdSegment(p, new Vector2(0.54f, 0.54f), new Vector2(0.54f, 0.20f)) - 0.06f;
        float bl1 = SdSegment(p, new Vector2(-0.54f, -0.54f), new Vector2(-0.20f, -0.54f)) - 0.06f;
        float bl2 = SdSegment(p, new Vector2(-0.54f, -0.54f), new Vector2(-0.54f, -0.20f)) - 0.06f;
        return Mathf.Min(shaft, Mathf.Min(Mathf.Min(tr1, tr2), Mathf.Min(bl1, bl2)));
    }

    private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 pa = p - a;
        Vector2 ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude;
    }

    private static float SdRoundedBox(Vector2 p, Vector2 halfSize, float radius)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (halfSize - new Vector2(radius, radius));
        return Vector2.Max(q, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
    }

    private static float SdTriangle(Vector2 p, Vector2 p0, Vector2 p1, Vector2 p2)
    {
        Vector2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
        Vector2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
        Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
        Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
        Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
        float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
        Vector2 d = Vector2.Min(
            Vector2.Min(new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                        new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
            new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
        return -Mathf.Sqrt(d.x) * Mathf.Sign(d.y);
    }

    private static Vector2 Rotate(Vector2 v, float radians)
    {
        float c = Mathf.Cos(radians);
        float s = Mathf.Sin(radians);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
}
