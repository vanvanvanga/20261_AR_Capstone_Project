using TMPro;
using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>Central design tokens (colors, typography, spacing, shape sprites, and icons) for the Plant Growth AR UI.</summary>
    [CreateAssetMenu(menuName = "PlantGrowth/UI Theme", fileName = "PlantGrowthUITheme")]
    public sealed class UITheme : ScriptableObject
    {
        [Header("AR Frosted HUD Palette")]
        public Color32 hudSurface = new(16, 28, 22, 204);
        public Color32 hudSurfaceElevated = new(24, 42, 33, 232);
        public Color32 hudBorder = new(255, 255, 255, 36);
        public Color32 hudInk = new(244, 250, 245, 255);
        public Color32 hudMuted = new(168, 194, 177, 255);
        public Color32 hudTrack = new(255, 255, 255, 46);

        [Header("Light Modal Palette (Compare / Quiz)")]
        public Color32 modalBackdrop = new(10, 20, 15, 184);
        public Color32 modalCanvas = new(238, 244, 239, 255);
        public Color32 modalSurface = new(255, 255, 255, 255);
        public Color32 modalSurfaceSubtle = new(243, 247, 244, 255);
        public Color32 modalBorder = new(213, 227, 216, 255);
        public Color32 modalInk = new(19, 34, 25, 255);
        public Color32 modalMuted = new(76, 99, 85, 255);

        [Header("Semantic Accents — Growth / Primary")]
        public Color32 emerald = new(34, 160, 107, 255);
        public Color32 emeraldDark = new(22, 107, 71, 255);
        public Color32 emeraldTint = new(220, 252, 231, 255);

        [Header("Semantic Accents — Water")]
        public Color32 waterAccent = new(14, 165, 233, 255);
        public Color32 waterDark = new(3, 105, 161, 255);
        public Color32 waterTint = new(224, 242, 254, 255);

        [Header("Semantic Accents — Light")]
        public Color32 lightAccent = new(245, 158, 11, 255);
        public Color32 lightDark = new(180, 83, 9, 255);
        public Color32 lightTint = new(254, 243, 199, 255);

        [Header("Semantic Accents — Quiz & Comparison")]
        public Color32 quizAccent = new(99, 102, 241, 255);
        public Color32 quizDark = new(67, 56, 202, 255);
        public Color32 quizTint = new(238, 242, 255, 255);
        public Color32 compareTeal = new(13, 148, 136, 255);
        public Color32 compareTealTint = new(204, 251, 241, 255);

        [Header("Semantic Accents — Status")]
        public Color32 warning = new(245, 158, 11, 255);
        public Color32 warningTint = new(254, 243, 199, 255);
        public Color32 danger = new(220, 38, 38, 255);
        public Color32 dangerTint = new(254, 226, 226, 255);

        [Header("Typography")]
        public TMP_FontAsset fontRegular;
        public TMP_FontAsset fontSemiBold;
        public TMP_FontAsset fontBold;
        public float titleSize = 44f;
        public float headingSize = 34f;
        public float bodySize = 28f;
        public float labelSize = 24f;
        public float captionSize = 21f;

        [Header("Layout Metrics")]
        public float minTouchTarget = 96f;
        public float cardPadding = 24f;
        public float elementGap = 12f;

        [Header("Shape Sprites")]
        public Sprite cardSprite;
        public Sprite cardOutlineSprite;
        public Sprite pillSprite;
        public Sprite barTrackSprite;
        public Sprite barFillSprite;
        public Sprite circleSprite;
        public Sprite circleRingSprite;

        [Header("Icon Sprites")]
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

        public bool HasAllRequiredAssets(out string missing)
        {
            var fields = new (string name, Object value)[]
            {
                (nameof(fontRegular), fontRegular),
                (nameof(fontSemiBold), fontSemiBold),
                (nameof(fontBold), fontBold),
                (nameof(cardSprite), cardSprite),
                (nameof(cardOutlineSprite), cardOutlineSprite),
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
