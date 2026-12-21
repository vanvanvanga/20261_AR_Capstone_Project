using TMPro;
using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>Central design tokens (Earth/Botanical flat-sticker colors, typography, spacing, shape sprites, and icons) for the Plant Growth AR UI.</summary>
    [CreateAssetMenu(menuName = "PlantGrowth/UI Theme", fileName = "PlantGrowthUITheme")]
    public sealed class UITheme : ScriptableObject
    {
        [Header("Earth Surfaces & Canvases")]
        public Color32 parchment = new(250, 246, 240, 255);      // #FAF6F0
        public Color32 ivory = new(255, 253, 249, 255);          // #FFFDF9
        public Color32 sandWash = new(243, 226, 206, 255);       // #F3E2CE
        public Color32 darkRoast = new(38, 24, 15, 255);         // #26180F
        public Color32 modalScrim = new(38, 24, 15, 173);        // #26180F @ 68%

        [Header("Earth Ink & Borders")]
        public Color32 espresso = new(59, 42, 30, 255);          // #3B2A1E
        public Color32 umber = new(112, 90, 71, 255);            // #705A47
        public Color32 taupe = new(184, 165, 146, 255);          // #B8A592
        public Color32 sandstone = new(227, 214, 198, 255);      // #E3D6C6
        public Color32 sandstoneLip = new(210, 192, 170, 255);   // #D2C0AA
        public Color32 mutedStone = new(156, 139, 122, 255);     // #9C8B7A
        public Color32 disabledBg = new(227, 214, 198, 255);     // #E3D6C6
        public Color32 disabledInk = new(156, 139, 122, 255);    // #9C8B7A

        [Header("Primary Chestnut & Secondary Moss")]
        public Color32 chestnut = new(143, 79, 32, 255);         // #8F4F20
        public Color32 walnut = new(104, 55, 20, 255);           // #683714
        public Color32 caramel = new(217, 155, 102, 255);        // #D99B66
        public Color32 moss = new(74, 124, 56, 255);             // #4A7C38
        public Color32 mossDark = new(54, 94, 39, 255);          // #365E27
        public Color32 mossWash = new(229, 242, 220, 255);       // #E5F2DC

        [Header("Comparison, Accents & Condition States")]
        public Color32 sienna = new(184, 83, 30, 255);           // #B8531E
        public Color32 siennaDark = new(138, 58, 16, 255);       // #8A3A10
        public Color32 siennaTint = new(255, 245, 236, 255);     // #FFF5EC
        public Color32 slateBlue = new(43, 122, 158, 255);       // #2B7A9E
        public Color32 slateBlueDark = new(27, 90, 120, 255);    // #1B5A78
        public Color32 slateBlueTint = new(224, 241, 248, 255);  // #E0F1F8
        public Color32 honeyGold = new(229, 160, 0, 255);        // #E5A000
        public Color32 honeyDark = new(158, 99, 0, 255);         // #9E6300
        public Color32 honeyTint = new(254, 243, 209, 255);      // #FEF3D1
        public Color32 starGold = new(242, 183, 5, 255);         // #F2B705
        public Color32 starStroke = new(184, 123, 0, 255);       // #B87B00
        public Color32 starHighlight = new(255, 242, 189, 255);  // #FFF2BD
        public Color32 brickRed = new(201, 59, 51, 255);         // #C93B33
        public Color32 brickDark = new(161, 42, 36, 255);        // #A12A24
        public Color32 brickTint = new(253, 228, 225, 255);      // #FDE4E1
        public Color32 leafPale = new(244, 232, 171, 255);       // #F4E8AB
        public Color32 leafPaleStroke = new(184, 137, 20, 255);  // #B88914
        public Color32 leafStunted = new(196, 99, 38, 255);      // #C46326

        [Header("Legacy Compatible Aliases (Mapped to Earth Tokens)")]
        public Color32 hudSurface = new(255, 253, 249, 255);
        public Color32 hudSurfaceElevated = new(255, 253, 249, 255);
        public Color32 hudBorder = new(227, 214, 198, 255);
        public Color32 hudInk = new(59, 42, 30, 255);
        public Color32 hudMuted = new(112, 90, 71, 255);
        public Color32 hudTrack = new(227, 214, 198, 255);

        public Color32 modalBackdrop = new(38, 24, 15, 173);
        public Color32 modalCanvas = new(250, 246, 240, 255);
        public Color32 modalSurface = new(255, 253, 249, 255);
        public Color32 modalSurfaceSubtle = new(243, 236, 226, 255);
        public Color32 modalBorder = new(227, 214, 198, 255);
        public Color32 modalInk = new(59, 42, 30, 255);
        public Color32 modalMuted = new(112, 90, 71, 255);

        public Color32 emerald = new(74, 124, 56, 255);
        public Color32 emeraldDark = new(54, 94, 39, 255);
        public Color32 emeraldTint = new(229, 242, 220, 255);

        public Color32 waterAccent = new(43, 122, 158, 255);
        public Color32 waterDark = new(27, 90, 120, 255);
        public Color32 waterTint = new(224, 241, 248, 255);

        public Color32 lightAccent = new(229, 160, 0, 255);
        public Color32 lightDark = new(158, 99, 0, 255);
        public Color32 lightTint = new(254, 243, 209, 255);

        public Color32 quizAccent = new(143, 79, 32, 255);
        public Color32 quizDark = new(104, 55, 20, 255);
        public Color32 quizTint = new(243, 226, 206, 255);
        public Color32 compareTeal = new(43, 122, 158, 255);
        public Color32 compareTealTint = new(224, 241, 248, 255);

        public Color32 warning = new(229, 160, 0, 255);
        public Color32 warningTint = new(254, 243, 209, 255);
        public Color32 danger = new(201, 59, 51, 255);
        public Color32 dangerTint = new(253, 228, 225, 255);

        [Header("Typography (1280×2772 Baseline)")]
        public TMP_FontAsset fontDisplay;
        public TMP_FontAsset fontRegular;
        public TMP_FontAsset fontSemiBold;
        public TMP_FontAsset fontBold;
        public float displayScoreSize = 108f;
        public float displaySize = 54f;
        public float titleSize = 48f;
        public float headingSize = 40f;
        public float bodySize = 36f;
        public float labelSize = 34f;
        public float captionSize = 30f;
        public float microSize = 24f;

        [Header("Layout Metrics")]
        public float minTouchTarget = 96f;
        public float cardPadding = 28f;
        public float elementGap = 16f;
        public float borderWidthPx = 6f;
        public float stickerLipPx = 10f;
        public float cornerRadiusPx = 30f;
        public float iconSmallPx = 34f;
        public float iconMediumPx = 48f;
        public float iconHeroPx = 136f;
        public float buttonHeightPx = 104f;
        public float fabSizePx = 104f;
        public float tabBarHeightPx = 136f;

        /// <summary>Recomputes all typography and proportional layout tokens from a UIScaleConfig.</summary>
        public void ApplyScaleConfig(UIScaleConfig config)
        {
            if (config == null)
                return;

            float floor = config.EffectiveMinTouchTarget;
            minTouchTarget = floor;

            displayScoreSize = config.EvaluateFontPx(config.displayScoreEm);
            displaySize = config.EvaluateFontPx(config.displayEm);
            titleSize = config.EvaluateFontPx(config.titleEm);
            headingSize = config.EvaluateFontPx(config.headingEm);
            bodySize = config.EvaluateFontPx(config.bodyEm);
            labelSize = config.EvaluateFontPx(config.labelEm);
            captionSize = config.EvaluateFontPx(config.captionEm);
            microSize = config.EvaluateFontPx(config.microEm);

            cardPadding = config.EvaluateLayoutPx(config.cardPaddingEm, 8f);
            elementGap = config.EvaluateLayoutPx(config.elementGapEm, 4f);
            borderWidthPx = config.EvaluateLayoutPx(config.borderWidthEm, 4f);
            stickerLipPx = config.EvaluateLayoutPx(config.stickerLipEm, 6f);
            cornerRadiusPx = config.EvaluateLayoutPx(config.cornerRadiusEm, 12f);
            iconSmallPx = config.EvaluateLayoutPx(config.iconSmallEm, 16f);
            iconMediumPx = config.EvaluateLayoutPx(config.iconMediumEm, 20f);
            iconHeroPx = config.EvaluateLayoutPx(config.iconHeroEm, 48f);
            buttonHeightPx = config.EvaluateLayoutPx(config.buttonHeightEm, floor);
            fabSizePx = config.EvaluateLayoutPx(config.fabSizeEm, floor);
            tabBarHeightPx = config.EvaluateLayoutPx(config.tabBarHeightEm, floor);
        }

        [Header("Shape Sprites")]
        public Sprite cardSprite;
        public Sprite cardOutlineSprite;
        public Sprite cardDashedSprite;
        public Sprite triangleRightSprite;
        public Sprite pillSprite;
        public Sprite barTrackSprite;
        public Sprite barFillSprite;
        public Sprite circleSprite;
        public Sprite circleRingSprite;

        [Header("Icon Sprites (Existing + New)")]
        public Sprite iconLeaf;
        public Sprite iconWaterDrop;
        public Sprite iconWaterOff;
        public Sprite iconWaterExcess;
        public Sprite iconSun;
        public Sprite iconMoon;
        public Sprite iconPlay;
        public Sprite iconPause;
        public Sprite iconReplay;
        public Sprite iconReset;
        public Sprite iconSave;
        public Sprite iconCompare;
        public Sprite iconQuiz;
        public Sprite iconHotspot;
        public Sprite iconZoom;
        public Sprite iconHelp;
        public Sprite iconCheck;
        public Sprite iconClose;
        public Sprite iconChevronDown;
        public Sprite iconWarning;
        public Sprite iconRotateGesture;
        public Sprite iconPinchGesture;

        public Sprite iconZoomPlus;
        public Sprite iconHotspotOff;
        public Sprite iconPartsStack;
        public Sprite iconSliders;
        public Sprite iconCamera;
        public Sprite iconGallery;
        public Sprite iconTrophy;
        public Sprite iconTrophyHero;
        public Sprite iconTrophyLiquidMask;
        public Sprite iconQuizHero;
        public Sprite iconStarEarned;
        public Sprite iconStarEmpty;
        public Sprite iconHeartFull;
        public Sprite iconHeartEmpty;
        public Sprite iconHeartBroken;
        public Sprite iconCheckFilled;
        public Sprite iconCloseFilled;
        public Sprite iconLeafHeroFilled;
        public Sprite iconClock;
        public Sprite iconSparkles;
        public Sprite iconLock;
        public Sprite iconTrash;
        public Sprite iconSelectAll;
        public Sprite iconBroom;
        public Sprite iconBack;
        public Sprite iconEye;
        public Sprite iconEyeOff;

        public bool HasAllRequiredAssets(out string missing)
        {
            var fields = new (string name, Object value)[]
            {
                (nameof(fontDisplay), fontDisplay),
                (nameof(fontRegular), fontRegular),
                (nameof(fontSemiBold), fontSemiBold),
                (nameof(fontBold), fontBold),
                (nameof(cardSprite), cardSprite),
                (nameof(cardOutlineSprite), cardOutlineSprite),
                (nameof(cardDashedSprite), cardDashedSprite),
                (nameof(triangleRightSprite), triangleRightSprite),
                (nameof(pillSprite), pillSprite),
                (nameof(barTrackSprite), barTrackSprite),
                (nameof(barFillSprite), barFillSprite),
                (nameof(circleSprite), circleSprite),
                (nameof(circleRingSprite), circleRingSprite),
                (nameof(iconLeaf), iconLeaf),
                (nameof(iconWaterDrop), iconWaterDrop),
                (nameof(iconWaterOff), iconWaterOff),
                (nameof(iconWaterExcess), iconWaterExcess),
                (nameof(iconSun), iconSun),
                (nameof(iconMoon), iconMoon),
                (nameof(iconPlay), iconPlay),
                (nameof(iconPause), iconPause),
                (nameof(iconReplay), iconReplay),
                (nameof(iconReset), iconReset),
                (nameof(iconSave), iconSave),
                (nameof(iconCompare), iconCompare),
                (nameof(iconQuiz), iconQuiz),
                (nameof(iconHotspot), iconHotspot),
                (nameof(iconZoom), iconZoom),
                (nameof(iconHelp), iconHelp),
                (nameof(iconCheck), iconCheck),
                (nameof(iconClose), iconClose),
                (nameof(iconChevronDown), iconChevronDown),
                (nameof(iconWarning), iconWarning),
                (nameof(iconRotateGesture), iconRotateGesture),
                (nameof(iconPinchGesture), iconPinchGesture),
                (nameof(iconZoomPlus), iconZoomPlus),
                (nameof(iconHotspotOff), iconHotspotOff),
                (nameof(iconPartsStack), iconPartsStack),
                (nameof(iconSliders), iconSliders),
                (nameof(iconCamera), iconCamera),
                (nameof(iconGallery), iconGallery),
                (nameof(iconTrophy), iconTrophy),
                (nameof(iconTrophyHero), iconTrophyHero),
                (nameof(iconTrophyLiquidMask), iconTrophyLiquidMask),
                (nameof(iconQuizHero), iconQuizHero),
                (nameof(iconStarEarned), iconStarEarned),
                (nameof(iconStarEmpty), iconStarEmpty),
                (nameof(iconHeartFull), iconHeartFull),
                (nameof(iconHeartEmpty), iconHeartEmpty),
                (nameof(iconHeartBroken), iconHeartBroken),
                (nameof(iconCheckFilled), iconCheckFilled),
                (nameof(iconCloseFilled), iconCloseFilled),
                (nameof(iconLeafHeroFilled), iconLeafHeroFilled),
                (nameof(iconClock), iconClock),
                (nameof(iconSparkles), iconSparkles),
                (nameof(iconLock), iconLock),
                (nameof(iconTrash), iconTrash),
                (nameof(iconSelectAll), iconSelectAll),
                (nameof(iconBroom), iconBroom),
                (nameof(iconBack), iconBack),
                (nameof(iconEye), iconEye),
                (nameof(iconEyeOff), iconEyeOff)
            };

            foreach (var (name, value) in fields)
            {
                if (value == null)
                {
                    missing = name;
                    return false;
                }
            }

            missing = string.Empty;
            return true;
        }
    }
}
