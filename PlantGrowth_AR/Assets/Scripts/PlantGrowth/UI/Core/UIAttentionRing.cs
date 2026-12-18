using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// fabGlow / .ar-fab-pulse: a hollow ring that expands outward from its host control
    /// (0 → 26 uPx, alpha 0.48 → 0) on a 2.0s ease-in-out loop. Place as the FIRST child of the target
    /// control, stretch-anchored to its silhouette; the component drives offsets + alpha only while Active.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIAttentionRing : MonoBehaviour
    {
        public const float Period = 2.0f;
        public const float MaxSpreadUPx = 26f;
        public const float PeakAlpha = 0.48f;

        [SerializeField] private RectTransform ring;
        [SerializeField] private Graphic ringGraphic;

        private bool active;
        private float time;

        public bool IsActive => active;

        public void Wire(RectTransform ringRect, Graphic graphic)
        {
            ring = ringRect;
            ringGraphic = graphic;
            Apply(0f, 0f);
        }

        public void SetActive(bool on)
        {
            if (active == on)
                return;

            active = on;
            time = 0f;
            if (!on)
                Apply(0f, 0f);
        }

        private void OnDisable()
        {
            time = 0f;
            Apply(0f, 0f);
        }

        private void Update()
        {
            if (!active || ring == null)
                return;

            time += Time.unscaledDeltaTime;
            float phase = Mathf.Repeat(time / Period, 1f);
            // ease-in-out expansion
            float t = phase * phase * (3f - 2f * phase);
            Apply(t * MaxSpreadUPx, PeakAlpha * (1f - t));
        }

        private void Apply(float spread, float alpha)
        {
            if (ring != null)
            {
                ring.offsetMin = new Vector2(-spread, -spread);
                ring.offsetMax = new Vector2(spread, spread);
            }

            if (ringGraphic != null)
            {
                Color c = ringGraphic.color;
                c.a = alpha;
                ringGraphic.color = c;
            }
        }
    }
}
