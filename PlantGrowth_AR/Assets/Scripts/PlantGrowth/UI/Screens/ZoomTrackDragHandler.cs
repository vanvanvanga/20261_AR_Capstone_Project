using UnityEngine;
using UnityEngine.EventSystems;

namespace PlantGrowth.UI
{
    /// <summary>Handles vertical dragging and tap-to-close on ZoomInplaceTrack.</summary>
    [DisallowMultipleComponent]
    public sealed class ZoomTrackDragHandler : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float TapDragThresholdPx = 14f;

        [SerializeField] private ZoomSliderDrawerView owner;

        private Vector2 downPos;
        private bool dragged;

        private void Awake()
        {
            if (owner == null)
                owner = GetComponentInParent<ZoomSliderDrawerView>();
        }

        public void Bind(ZoomSliderDrawerView drawer) => owner = drawer;

        public void OnPointerDown(PointerEventData eventData)
        {
            downPos = eventData.position;
            dragged = false;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragged && (eventData.position - downPos).sqrMagnitude >= TapDragThresholdPx * TapDragThresholdPx)
                dragged = true;
            if (dragged)
                owner?.HandleTrackPointerUpdate(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            owner?.HandleTrackTapRelease(dragged);
        }
    }
}