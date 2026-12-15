using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Manages visual states (normal, selected, disabled, badge) for reusable UI buttons.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class UIButtonVisual : MonoBehaviour
    {
        private const float DisabledAlpha = 0.42f;

        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image border;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject badgeRoot;
        [SerializeField] private TMP_Text badgeLabel;
        [SerializeField] private CanvasGroup canvasGroup;

        [SerializeField] private Color normalBg = Color.white;
        [SerializeField] private Color normalFg = Color.black;
        [SerializeField] private Color selectedBg = Color.white;
        [SerializeField] private Color selectedFg = Color.black;
        private Color? customBorderColor;
        private bool isSelected;

        public Button Button => button;
        public Image Background => background;
        public Image Border => border;
        public Image Icon => icon;
        public TMP_Text Label => label;
        public CanvasGroup CanvasGroup => canvasGroup;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
        }

        public void Wire(Button targetButton, Image bgImage, Image borderImage, Image iconImage,
            TMP_Text labelText, GameObject badge, TMP_Text badgeText, CanvasGroup group)
        {
            button = targetButton;
            background = bgImage;
            border = borderImage;
            icon = iconImage;
            label = labelText;
            badgeRoot = badge;
            badgeLabel = badgeText;
            canvasGroup = group;
        }

        public void ConfigureColors(Color normalBackground, Color normalForeground,
            Color selectedBackground, Color selectedForeground, Color? borderColor = null)
        {
            normalBg = normalBackground;
            normalFg = normalForeground;
            selectedBg = selectedBackground;
            selectedFg = selectedForeground;
            customBorderColor = borderColor;
            ApplySelectionVisual();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            ApplySelectionVisual();
        }

        public void SetInteractable(bool interactable)
        {
            if (button != null)
            {
                button.interactable = interactable;
                var colors = button.colors;
                colors.disabledColor = Color.white;
                button.colors = colors;
            }

            if (canvasGroup != null)
            {
                canvasGroup.alpha = interactable ? 1f : DisabledAlpha;
                canvasGroup.interactable = interactable;
                canvasGroup.blocksRaycasts = interactable;
            }
        }

        public void SetLabel(string text)
        {
            if (label != null)
                label.text = text ?? string.Empty;
        }

        public void SetIcon(Sprite sprite)
        {
            if (icon == null)
                return;

            icon.sprite = sprite;
            icon.gameObject.SetActive(sprite != null);
        }

        public void SetBadge(string text, bool visible)
        {
            if (badgeLabel != null)
                badgeLabel.text = text ?? string.Empty;
            if (badgeRoot != null)
                badgeRoot.SetActive(visible);
        }

        private void ApplySelectionVisual()
        {
            Color bg = isSelected ? selectedBg : normalBg;
            Color fg = isSelected ? selectedFg : normalFg;

            if (background != null)
                background.color = bg;
            if (icon != null)
                icon.color = fg;
            if (label != null)
                label.color = fg;
            if (border != null)
                border.color = customBorderColor ?? (isSelected ? selectedFg : new Color(fg.r, fg.g, fg.b, 0.22f));
        }
    }
}
