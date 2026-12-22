using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Manages visual states (normal, selected, disabled, badge) and tactile Duolingo-style key-press motion
    /// for reusable UI sticker buttons and borderless tap controls.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Button))]
    public sealed class UIButtonVisual : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ILayoutElement
    {
        public enum PressStyle
        {
            None,
            StickerLip,
            BorderlessTap
        }

        private const float DisabledAlpha = 0.60f;
        private const float PressDuration = 0.09f;
        private const float StickerPressDipPx = 6f;
        private const float BorderlessDipPx = 4.5f;
        private const float BorderlessScale = 0.98f;

        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image border;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject badgeRoot;
        [SerializeField] private TMP_Text badgeLabel;
        [SerializeField] private CanvasGroup canvasGroup;

        [Header("Flat-Sticker Lip Motion (Optional)")]
        [SerializeField] private RectTransform faceRect;
        [SerializeField] private Image lipImage;
        [SerializeField] private PressStyle pressStyle = PressStyle.None;
        [Header("Content-Adaptive Width (Optional)")]
        [SerializeField] private bool autoFitWidth;
        [SerializeField] private float autoFitMinWidth = 96f;
        [SerializeField] private Color normalBg = Color.white;
        [SerializeField] private Color normalFg = Color.black;
        [SerializeField] private Color selectedBg = Color.white;
        [SerializeField] private Color selectedFg = Color.black;
        [SerializeField] private bool useCustomDisabledPalette;
        [SerializeField] private Color disabledBg = new Color32(227, 214, 198, 255);
        [SerializeField] private Color disabledFg = new Color32(156, 139, 122, 255);
        [SerializeField] private bool hasCustomBorderColor;
        [SerializeField] private Color customBorderColor = Color.clear;
        [SerializeField] private bool hasCustomLipColor;
        [SerializeField] private Color customLipColor = Color.clear;
        private bool isSelected;
        private InteractionState interactionState = InteractionState.Enabled;
        public InteractionState CurrentState => interactionState;
        private bool restCaptured;
        private Vector2 restFacePos;
        private Vector3 restScale = Vector3.one;
        private Coroutine pressRoutine;

        public Button Button => button;
        public Image Background => background;
        public Image Border => border;
        public Image Icon => icon;
        public TMP_Text Label => label;
        public CanvasGroup CanvasGroup => canvasGroup;
        public RectTransform FaceRect => faceRect;
        public Image LipImage => lipImage;

        private void Awake()
        {
            if (button == null)
                button = GetComponent<Button>();
            if (canvasGroup == null)
                canvasGroup = GetComponent<CanvasGroup>();
            CaptureRestPose();
        }

        private void OnDisable()
        {
            if (pressRoutine != null)
            {
                StopCoroutine(pressRoutine);
                pressRoutine = null;
            }
            ApplyImmediatePress(false);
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
            CaptureRestPose();
        }

        public void WireSticker(RectTransform targetFace, Image targetLip, PressStyle style, Color? lipColor = null)
        {
            faceRect = targetFace;
            lipImage = targetLip;
            pressStyle = style;
            hasCustomLipColor = lipColor.HasValue;
            if (lipColor.HasValue)
                customLipColor = lipColor.Value;
            CaptureRestPose();
            ApplySelectionVisual();
        }

        public void SetAutoFitWidth(bool enabled, float minWidthPx = 96f)
        {
            autoFitWidth = enabled;
            autoFitMinWidth = Mathf.Max(0f, minWidthPx);
        }

        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() { }
        public float minWidth => autoFitWidth ? autoFitMinWidth : -1f;
        public float preferredWidth => autoFitWidth && faceRect != null
            ? Mathf.Max(autoFitMinWidth, LayoutUtility.GetPreferredWidth(faceRect))
            : -1f;
        public float flexibleWidth => autoFitWidth ? 0f : -1f;
        public float minHeight => -1f;
        public float preferredHeight => -1f;
        public float flexibleHeight => -1f;
        public int layoutPriority => autoFitWidth ? 2 : 0;

        public void ConfigureColors(Color normalBackground, Color normalForeground,
    Color selectedBackground, Color selectedForeground, Color? borderColor = null, Color? lipColor = null)
        {
            normalBg = normalBackground;
            normalFg = normalForeground;
            selectedBg = selectedBackground;
            selectedFg = selectedForeground;
            hasCustomBorderColor = borderColor.HasValue;
            if (borderColor.HasValue)
                customBorderColor = borderColor.Value;
            if (lipColor.HasValue)
            {
                hasCustomLipColor = true;
                customLipColor = lipColor.Value;
            }
            ApplySelectionVisual();
        }

        public void ConfigureDisabledColors(Color disabledBackground, Color disabledForeground)
        {
            useCustomDisabledPalette = true;
            disabledBg = disabledBackground;
            disabledFg = disabledForeground;
            ApplySelectionVisual();
        }

        public void SetSelected(bool selected)
        {
            isSelected = selected;
            ApplySelectionVisual();
        }

        public void SetInteractable(bool interactable)
        {
            SetState(interactable ? InteractionState.Enabled : InteractionState.HardDisabled);
        }

        public void SetState(InteractionState nextState)
        {
            interactionState = nextState;
            bool allowClick = nextState != InteractionState.HardDisabled;
            bool fullVisual = nextState == InteractionState.Enabled;

            if (button != null)
            {
                button.interactable = allowClick;
                var colors = button.colors;
                colors.disabledColor = Color.white;
                button.colors = colors;
            }

            if (canvasGroup != null)
            {
                // Keep flat-sticker buttons opaque when using a custom disabled palette so Border
                // never double-blends over Lip underneath.
                bool useOpaqueDisabledPalette = useCustomDisabledPalette && lipImage != null;
                canvasGroup.alpha = (fullVisual || useOpaqueDisabledPalette) ? 1f : DisabledAlpha;
                canvasGroup.interactable = allowClick;
                canvasGroup.blocksRaycasts = allowClick;
            }

            if (!fullVisual)
                AnimatePress(false);

            ApplySelectionVisual();
        }
        public enum InteractionState
        {
            Enabled,
            SoftLocked,   // Looks muted (0.6 alpha + disabled palette) AND stays clickable so onClick can show guidance toasts.
            HardDisabled  // Looks muted AND blocks raycasts + button click events.
        }

        public void SetLabel(string text)
        {
            if (label != null)
            {
                label.text = text ?? string.Empty;
                label.gameObject.SetActive(!string.IsNullOrEmpty(text));
            }
        }

        public void SetIcon(Sprite sprite)
        {
            if (icon == null)
                return;

            icon.sprite = sprite;
            icon.gameObject.SetActive(sprite != null);
        }

        public RectTransform BadgeRect => badgeRoot != null ? badgeRoot.transform as RectTransform : null;
        public bool BadgeVisible => badgeRoot != null && badgeRoot.activeSelf;
        public float maxWidth => -1f;
        public float maxHeight => -1f;

        /// <summary>
        /// Shows/hides the count badge. <paramref name="showCheck"/> swaps the numeric label for the \u2713 sprite
        /// (complete milestone); <paramref name="badgeColor"/> optionally recolours the badge pill.
        /// </summary>
        public void SetBadge(string text, bool visible, bool showCheck = false, Color? badgeColor = null)
        {
            if (badgeLabel != null)
            {
                badgeLabel.text = showCheck ? string.Empty : (text ?? string.Empty);
                badgeLabel.gameObject.SetActive(!showCheck);
            }

            if (badgeRoot != null)
            {
                Transform check = badgeRoot.transform.Find("CheckGlyph");
                if (check != null)
                    check.gameObject.SetActive(showCheck);

                if (badgeColor.HasValue)
                {
                    Transform pillFill = badgeRoot.transform.Find("PillFill");
                    if (pillFill != null && pillFill.TryGetComponent(out Image fillImg))
                        fillImg.color = badgeColor.Value;
                    else if (badgeRoot.TryGetComponent(out Image pill))
                        pill.color = badgeColor.Value;
                }

                badgeRoot.SetActive(visible);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (interactionState != InteractionState.Enabled || pressStyle == PressStyle.None)
                return;
            AnimatePress(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (pressStyle == PressStyle.None)
                return;
            AnimatePress(false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (pressStyle == PressStyle.None)
                return;
            AnimatePress(false);
        }

        private void CaptureRestPose()
        {
            if (restCaptured)
                return;
            restCaptured = true;
            restScale = transform.localScale;
            if (faceRect != null)
                restFacePos = faceRect.anchoredPosition;
        }

        private void AnimatePress(bool pressed)
        {
            CaptureRestPose();
            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                ApplyImmediatePress(pressed);
                return;
            }

            if (pressRoutine != null)
                StopCoroutine(pressRoutine);
            pressRoutine = StartCoroutine(PressRoutine(pressed));
        }

        private void ApplyImmediatePress(bool pressed)
        {
            if (!restCaptured)
                return;

            if (pressStyle == PressStyle.StickerLip)
            {
                RectTransform target = faceRect != null ? faceRect : (transform as RectTransform);
                if (target != null)
                {
                    if (faceRect != null)
                        target.anchoredPosition = restFacePos + (pressed ? new Vector2(0f, -StickerPressDipPx) : Vector2.zero);
                    else
                        transform.localScale = pressed ? restScale * BorderlessScale : restScale;
                }
            }
            else if (pressStyle == PressStyle.BorderlessTap)
            {
                transform.localScale = pressed ? restScale * BorderlessScale : restScale;
                if (faceRect != null)
                    faceRect.anchoredPosition = restFacePos + (pressed ? new Vector2(0f, -BorderlessDipPx) : Vector2.zero);
            }
        }

        private IEnumerator PressRoutine(bool pressed)
        {
            Vector2 startFace = faceRect != null ? faceRect.anchoredPosition : Vector2.zero;
            Vector2 targetFace = restFacePos;
            if (pressed)
            {
                if (pressStyle == PressStyle.StickerLip && faceRect != null)
                    targetFace += new Vector2(0f, -StickerPressDipPx);
                else if (pressStyle == PressStyle.BorderlessTap && faceRect != null)
                    targetFace += new Vector2(0f, -BorderlessDipPx);
            }

            Vector3 startScale = transform.localScale;
            Vector3 targetScale = pressed && (pressStyle == PressStyle.BorderlessTap || (pressStyle == PressStyle.StickerLip && faceRect == null))
                ? restScale * BorderlessScale
                : restScale;

            float elapsed = 0f;
            while (elapsed < PressDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / PressDuration);
                if (faceRect != null)
                    faceRect.anchoredPosition = Vector2.Lerp(startFace, targetFace, t);
                transform.localScale = Vector3.Lerp(startScale, targetScale, t);
                yield return null;
            }

            if (faceRect != null)
                faceRect.anchoredPosition = targetFace;
            transform.localScale = targetScale;
            pressRoutine = null;
        }

        private void ApplySelectionVisual()
        {
            bool mutedDisabled = interactionState != InteractionState.Enabled && useCustomDisabledPalette;
            Color bg = mutedDisabled ? disabledBg : (isSelected ? selectedBg : normalBg);
            Color fg = mutedDisabled ? disabledFg : (isSelected ? selectedFg : normalFg);

            if (background != null)
                background.color = bg;
            if (icon != null)
                icon.color = fg;
            if (label != null)
                label.color = fg;
            if (border != null)
            {
                bool explicitlyTransparent = hasCustomBorderColor && customBorderColor.a <= 0.001f;
                border.color = explicitlyTransparent
                    ? Color.clear
                    : (mutedDisabled
                        ? disabledFg
                        : (hasCustomBorderColor ? customBorderColor : (isSelected ? selectedFg : new Color(fg.r, fg.g, fg.b, 0.22f))));
            }
            if (lipImage != null && hasCustomLipColor)
                lipImage.color = mutedDisabled ? disabledFg : customLipColor;
        }
    }
}
