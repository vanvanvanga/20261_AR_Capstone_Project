using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Interactive anatomical pin projected over the 3D mung bean specimen (View 2).</summary>
    [DisallowMultipleComponent]
    public sealed class UIHotspotPin : MonoBehaviour
    {
        [SerializeField] private string partId;
        [SerializeField] private Button button;
        [SerializeField] private Image ringImage;
        [SerializeField] private Image dotImage;
        [SerializeField] private GameObject nameTagRoot;
        [SerializeField] private TMP_Text nameTagLabel;
        [SerializeField] private Color dotColor = Color.white;

        public string PartId => partId;
        public Button Button => button;

        public void Wire(
            string id,
            Color pinDotColor,
            Button targetBtn,
            Image ring,
            Image dot,
            GameObject tagRoot,
            TMP_Text tagText)
        {
            partId = id;
            dotColor = pinDotColor;
            button = targetBtn;
            ringImage = ring;
            dotImage = dot;
            nameTagRoot = tagRoot;
            nameTagLabel = tagText;
            if (dotImage != null)
                dotImage.color = dotColor;
        }

        public void SetState(bool discovered, bool selected, string displayName, UITheme theme)
        {
            if (ringImage != null && theme != null)
                ringImage.color = discovered ? (Color)theme.moss : (Color)theme.espresso;
            if (dotImage != null)
                dotImage.color = dotColor;

            transform.localScale = selected ? new Vector3(1.25f, 1.25f, 1f) : Vector3.one;

            if (nameTagRoot != null)
                nameTagRoot.SetActive(selected);
            if (nameTagLabel != null && !string.IsNullOrEmpty(displayName))
                nameTagLabel.text = displayName;
        }
    }
}