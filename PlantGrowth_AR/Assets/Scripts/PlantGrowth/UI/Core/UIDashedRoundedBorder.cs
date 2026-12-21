using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Resolution-independent procedural dashed rounded-rectangle outline matching CSS border-2 border-dashed rounded-[12px].
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class UIDashedRoundedBorder : MaskableGraphic
    {
        [SerializeField] private float cornerRadius = 44f;
        [SerializeField] private float thickness = 8f;
        [SerializeField] private float dashLength = 22f;
        [SerializeField] private float gapLength = 16f;
        [SerializeField, Range(4, 16)] private int cornerSegments = 10;

        private readonly List<Vector2> loopPts = new(64);
        private readonly List<float> cumLen = new(64);
        private readonly List<Vector2> dashPts = new(16);

#if UNITY_EDITOR
        protected override void Reset()
        {
            base.Reset();
            raycastTarget = false;
        }
#endif

        public void Configure(Color borderColor, float radiusPx = 44f, float thicknessPx = 8f, float dashPx = 22f, float gapPx = 16f)
        {
            color = borderColor;
            cornerRadius = Mathf.Max(0f, radiusPx);
            thickness = Mathf.Max(1f, thicknessPx);
            dashLength = Mathf.Max(2f, dashPx);
            gapLength = Mathf.Max(2f, gapPx);
            raycastTarget = false;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            if (r.width <= 2f || r.height <= 2f)
                return;

            float halfT = thickness * 0.5f;
            float left = r.xMin + halfT;
            float right = r.xMax - halfT;
            float bottom = r.yMin + halfT;
            float top = r.yMax - halfT;
            if (right <= left || top <= bottom)
                return;

            float maxR = Mathf.Min((right - left) * 0.5f, (top - bottom) * 0.5f);
            float rad = Mathf.Clamp(cornerRadius - halfT, 0f, maxR);
            int segs = Mathf.Clamp(cornerSegments, 4, 16);

            loopPts.Clear();
            AddCornerArc(new Vector2(right - rad, top - rad), rad, 0f, Mathf.PI * 0.5f, segs);          // Top-Right
            AddCornerArc(new Vector2(left + rad, top - rad), rad, Mathf.PI * 0.5f, Mathf.PI, segs);     // Top-Left
            AddCornerArc(new Vector2(left + rad, bottom + rad), rad, Mathf.PI, Mathf.PI * 1.5f, segs);  // Bottom-Left
            AddCornerArc(new Vector2(right - rad, bottom + rad), rad, Mathf.PI * 1.5f, Mathf.PI * 2f, segs); // Bottom-Right
            loopPts.Add(loopPts[0]);

            cumLen.Clear();
            float total = 0f;
            cumLen.Add(0f);
            for (int i = 1; i < loopPts.Count; i++)
            {
                total += Vector2.Distance(loopPts[i - 1], loopPts[i]);
                cumLen.Add(total);
            }
            if (total <= 1f)
                return;

            float targetPeriod = dashLength + gapLength;
            int count = Mathf.Max(4, Mathf.RoundToInt(total / targetPeriod));
            float period = total / count;
            float effDash = period * Mathf.Clamp(dashLength / targetPeriod, 0.25f, 0.85f);
            Color32 col32 = color;

            for (int d = 0; d < count; d++)
            {
                float s0 = d * period;
                float s1 = s0 + effDash;
                BuildDashSamples(s0, s1, total);
                EmitRibbon(vh, dashPts, halfT, col32);
            }
        }

        private void AddCornerArc(Vector2 center, float rad, float startRad, float endRad, int segs)
        {
            for (int i = 0; i <= segs; i++)
            {
                float a = Mathf.Lerp(startRad, endRad, i / (float)segs);
                Vector2 p = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
                if (loopPts.Count == 0 || (p - loopPts[loopPts.Count - 1]).sqrMagnitude > 0.01f)
                    loopPts.Add(p);
            }
        }

        private void BuildDashSamples(float s0, float s1, float total)
        {
            dashPts.Clear();
            float len = s1 - s0;
            int steps = Mathf.Max(1, Mathf.CeilToInt(len / 8f));
            for (int i = 0; i <= steps; i++)
            {
                float s = Mathf.Lerp(s0, s1, i / (float)steps);
                if (s > total) s -= total;
                dashPts.Add(SampleAtDistance(s));
            }
        }

        private Vector2 SampleAtDistance(float dist)
        {
            for (int i = 1; i < cumLen.Count; i++)
            {
                if (dist <= cumLen[i])
                {
                    float segLen = cumLen[i] - cumLen[i - 1];
                    float t = segLen > 0.0001f ? (dist - cumLen[i - 1]) / segLen : 0f;
                    return Vector2.Lerp(loopPts[i - 1], loopPts[i], t);
                }
            }
            return loopPts[loopPts.Count - 1];
        }

        private static void EmitRibbon(VertexHelper vh, List<Vector2> pts, float halfT, Color32 col)
        {
            if (pts.Count < 2)
                return;

            int baseIdx = vh.currentVertCount;
            for (int i = 0; i < pts.Count; i++)
            {
                Vector2 tangent;
                if (i == 0)
                    tangent = (pts[1] - pts[0]).normalized;
                else if (i == pts.Count - 1)
                    tangent = (pts[i] - pts[i - 1]).normalized;
                else
                    tangent = ((pts[i] - pts[i - 1]).normalized + (pts[i + 1] - pts[i]).normalized).normalized;

                Vector2 normal = new Vector2(-tangent.y, tangent.x) * halfT;
                vh.AddVert(pts[i] + normal, col, Vector2.zero);
                vh.AddVert(pts[i] - normal, col, Vector2.zero);

                if (i > 0)
                {
                    int v = baseIdx + (i - 1) * 2;
                    vh.AddTriangle(v, v + 1, v + 3);
                    vh.AddTriangle(v, v + 3, v + 2);
                }
            }
        }
    }
}