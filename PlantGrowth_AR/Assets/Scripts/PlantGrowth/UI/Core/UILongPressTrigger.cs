using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Distinguishes a quick tap (ShortClicked) from a sustained press (LongPressed, default 0.55s unscaled)
    /// without fighting parent ScrollRect drags.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UILongPressTrigger : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private float holdSeconds = 0.55f;
        [SerializeField] private float moveCancelThresholdPx = 18f;

        private bool pressing;
        private bool longPressFired;
        private float downTime;
        private Vector2 downPos;

        public bool LongPressConsumed => longPressFired;
        public event Action ShortClicked;
        public event Action LongPressed;

        private void OnDisable()
        {
            pressing = false;
            longPressFired = false;
        }

        private void Update()
        {
            if (!pressing || longPressFired)
                return;

            if (Time.unscaledTime - downTime >= holdSeconds)
            {
                longPressFired = true;
                pressing = false;
                LongPressed?.Invoke();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pressing = true;
            longPressFired = false;
            downTime = Time.unscaledTime;
            downPos = eventData != null ? eventData.position : Vector2.zero;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!pressing)
                return;

            pressing = false;
            if (!longPressFired)
            {
                Vector2 upPos = eventData != null ? eventData.position : downPos;
                if ((upPos - downPos).sqrMagnitude <= moveCancelThresholdPx * moveCancelThresholdPx * 4f)
                    ShortClicked?.Invoke();
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            pressing = false;
        }
    }
}
