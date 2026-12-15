using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Individual pulsing anatomy hotspot pin on the AR viewport with floating name tag and discovered check.</summary>
    [DisallowMultipleComponent]
    public sealed class UIHotspotPin : MonoBehaviour
    {
        private const float SelectedScale = 1.25f;

        [SerializeField] private RectTransform rootRect;
        [SerializeField] private Button button;
        [SerializeField] private RectTransform pulseHaloRect;
        [SerializeField] private Image pulseHaloImage;
        [SerializeField] private RectTransform markerRect;
        [SerializeField] private Image fillImage;
        [SerializeField] private GameObject discoveredBadge;
        [SerializeField] private RectTransform nameTagRect;
        [SerializeField] private TMP_Text nameTagLabel;

        private Color pinColor = Color.white;
        private bool isSelected;

        public RectTransform RootRect => rootRect;
        public Button Button => button;

        public void Wire(
            RectTransform root,
            Button pinButton,
            RectTransform haloRect,
            Image haloImage,
            RectTransform marker,
            Image fill,
            GameObject badge,
            RectTransform tagRect,
            TMP_Text tagLabel)
        {
            rootRect = root;
            button = pinButton;
            pulseHaloRect = haloRect;
            pulseHaloImage = haloImage;
            markerRect = marker;
            fillImage = fill;
            discoveredBadge = badge;
            nameTagRect = tagRect;
            nameTagLabel = tagLabel;
        }

        public void Configure(string partName, Color color)
        {
            pinColor = color;
            if (fillImage != null)
                fillImage.color = color;
            if (pulseHaloImage != null)
                pulseHaloImage.color = new Color(color.r, color.g, color.b, 0.45f);
            SetName(partName);
        }

        public void SetName(string partName)
        {
            if (nameTagLabel != null)
                nameTagLabel.text = partName ?? string.Empty;
            if (nameTagRect != null && nameTagRect.gameObject.activeInHierarchy)
                LayoutRebuilder.ForceRebuildLayoutImmediate(nameTagRect);
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            if (markerRect != null)
                markerRect.localScale = Vector3.one * (selected ? SelectedScale : 1f);
            if (pulseHaloRect != null)
                pulseHaloRect.gameObject.SetActive(!selected);
            if (nameTagRect != null)
            {
                nameTagRect.gameObject.SetActive(selected);
                if (selected)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(nameTagRect);
            }
            if (selected && rootRect != null)
                rootRect.SetAsLastSibling();
        }

        public void SetDiscovered(bool discovered)
        {
            if (discoveredBadge != null)
                discoveredBadge.SetActive(discovered);
        }

        public void UpdatePulse(float unscaledTime)
        {
            if (isSelected || pulseHaloRect == null || !pulseHaloRect.gameObject.activeSelf)
                return;

            float wave = 0.5f - 0.5f * Mathf.Cos(unscaledTime * 3.0f);
            float scale = Mathf.Lerp(1.0f, 1.40f, wave);
            pulseHaloRect.localScale = new Vector3(scale, scale, 1f);
            if (pulseHaloImage != null)
            {
                Color c = pinColor;
                c.a = Mathf.Lerp(0.55f, 0.10f, wave);
                pulseHaloImage.color = c;
            }
        }

        public void PlaceTag(Vector2 localPos, float maxX)
        {
            if (nameTagRect == null)
                return;

            float width = nameTagRect.sizeDelta.x;
            float offset = 36f;
            bool flipLeft = localPos.x + offset + width > maxX - 12f;
            nameTagRect.pivot = new Vector2(flipLeft ? 1f : 0f, 0.5f);
            nameTagRect.anchoredPosition = new Vector2(flipLeft ? -offset : offset, 0f);
        }
    }
}
