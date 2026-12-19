using UnityEngine;
using UnityEngine.EventSystems;

namespace PlantGrowth.UI
{
    /// <summary>Pauses playback immediately on scrubber pointer-down before Unity Slider fires OnValueChanged.</summary>
    [DisallowMultipleComponent]
    public sealed class TimelineScrubListener : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private ActiveARHudView owner;

        private void Awake()
        {
            if (owner == null)
                owner = GetComponentInParent<ActiveARHudView>();
        }

        public void Bind(ActiveARHudView view) => owner = view;

        public void OnPointerDown(PointerEventData eventData) => owner?.OnScrubBegin();
    }
}