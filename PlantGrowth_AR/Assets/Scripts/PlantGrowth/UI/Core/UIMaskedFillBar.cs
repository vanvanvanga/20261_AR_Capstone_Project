using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Rounded horizontal progress bar backed by a UI Mask so fill ends never pinch at low values.</summary>
    [DisallowMultipleComponent]
    public sealed class UIMaskedFillBar : MonoBehaviour
    {
        [SerializeField] private Image trackImage;
        [SerializeField] private Image fillImage;
        [SerializeField] private RectTransform fillRect;

        public Image TrackImage => trackImage;
        public Image FillImage => fillImage;
        public RectTransform FillRect => fillRect;

        public void Wire(Image track, Image fill, RectTransform fillTransform)
        {
            trackImage = track;
            fillImage = fill;
            fillRect = fillTransform;
        }

        public void SetProgress(float normalized)
        {
            float clamped = Mathf.Clamp01(normalized);
            if (fillRect != null)
            {
                fillRect.anchorMin = Vector2.zero;
                fillRect.anchorMax = new Vector2(clamped, 1f);
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
            }
            if (fillImage != null)
                fillImage.enabled = clamped > 0.001f;
        }

        public void SetColors(Color trackColor, Color fillColor)
        {
            if (trackImage != null)
                trackImage.color = trackColor;
            if (fillImage != null)
                fillImage.color = fillColor;
        }
    }
}
