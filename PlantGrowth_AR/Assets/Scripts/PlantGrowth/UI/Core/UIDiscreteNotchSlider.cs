using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Reusable discrete horizontal notched slider (Water 0..2, Light 0..1) supporting tap and drag snapping
    /// with per-step icon and color updates inside an accessible >= 96 uPx hit box.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIDiscreteNotchSlider : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        [SerializeField] private RectTransform trackRect;
        [SerializeField] private RectTransform fillRect;
        [SerializeField] private Image fillImage;
        [SerializeField] private RectTransform thumbRect;
        [SerializeField] private Image thumbIcon;
        [SerializeField, Min(2)] private int notchCount = 3;
        [SerializeField] private int currentIndex;
        [SerializeField] private Sprite[] stepIcons;
        [SerializeField] private Color[] stepIconColors;
        [SerializeField] private UIAudioPlayer audioPlayer;

        private Canvas parentCanvas;

        public void SetAudioPlayer(UIAudioPlayer audio) => audioPlayer = audio;

        public int CurrentIndex => currentIndex;
        public int NotchCount => notchCount;
        public event Action<int> ValueChanged;

        public void Wire(
            RectTransform track,
            RectTransform fill,
            Image fillGraphic,
            RectTransform thumb,
            Image icon,
            int steps)
        {
            trackRect = track;
            fillRect = fill;
            fillImage = fillGraphic;
            thumbRect = thumb;
            thumbIcon = icon;
            notchCount = Mathf.Max(2, steps);
            currentIndex = Mathf.Clamp(currentIndex, 0, notchCount - 1);
            ApplyVisuals();
        }

        public void ConfigureVisuals(Color trackFillColor, Sprite[] iconsPerStep, Color[] colorsPerStep)
        {
            if (fillImage != null)
                fillImage.color = trackFillColor;
            stepIcons = iconsPerStep;
            stepIconColors = colorsPerStep;
            ApplyVisuals();
        }

        public void SetValueWithoutNotify(int index)
        {
            currentIndex = Mathf.Clamp(index, 0, notchCount - 1);
            ApplyVisuals();
        }

        public void SetIndex(int index, bool notify = true)
        {
            int clamped = Mathf.Clamp(index, 0, notchCount - 1);
            if (clamped == currentIndex)
            {
                ApplyVisuals();
                return;
            }

            currentIndex = clamped;
            ApplyVisuals();
            if (notify)
                ValueChanged?.Invoke(currentIndex);
        }

        private void Awake()
        {
            parentCanvas = GetComponentInParent<Canvas>();
            ApplyVisuals();
        }

        public void OnPointerDown(PointerEventData eventData) => UpdateFromPointer(eventData);

        public void OnDrag(PointerEventData eventData) => UpdateFromPointer(eventData);

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (trackRect == null || eventData == null)
                return;

            Camera cam = ResolveEventCamera(eventData);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(trackRect, eventData.position, cam, out Vector2 local))
                return;

            Rect r = trackRect.rect;
            if (r.width <= 1f)
                return;

            float norm = Mathf.Clamp01((local.x - r.xMin) / r.width);
            int snapped = Mathf.RoundToInt(norm * (notchCount - 1));
            if (snapped != currentIndex)
            {
                audioPlayer?.PlayButtonPress();
                SetIndex(snapped, notify: true);
            }
        }

        private Camera ResolveEventCamera(PointerEventData eventData)
        {
            if (eventData.pressEventCamera != null)
                return eventData.pressEventCamera;
            if (parentCanvas == null)
                parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas == null || parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return parentCanvas.worldCamera;
        }

        private void ApplyVisuals()
        {
            float t = notchCount <= 1 ? 0f : currentIndex / (float)(notchCount - 1);

            if (fillRect != null)
            {
                fillRect.anchorMin = new Vector2(0f, 0f);
                fillRect.anchorMax = new Vector2(t, 1f);
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
            }

            if (thumbRect != null)
            {
                thumbRect.anchorMin = new Vector2(t, 0.5f);
                thumbRect.anchorMax = new Vector2(t, 0.5f);
                thumbRect.pivot = new Vector2(0.5f, 0.5f);
                thumbRect.anchoredPosition = Vector2.zero;
            }

            if (thumbIcon != null && stepIcons != null && currentIndex >= 0 && currentIndex < stepIcons.Length)
            {
                thumbIcon.sprite = stepIcons[currentIndex];
                if (stepIconColors != null && currentIndex < stepIconColors.Length)
                    thumbIcon.color = stepIconColors[currentIndex];
            }
        }
    }
}