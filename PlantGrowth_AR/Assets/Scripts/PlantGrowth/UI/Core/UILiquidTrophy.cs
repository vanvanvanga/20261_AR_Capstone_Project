using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Animated golden liquid trophy (View 13) matching renderProgressTrophy in UI_DESIGN_SPEC.md.
    /// Uses theme.iconTrophyLiquidMask as the vessel Mask, dual counter-scrolling tileable wave RawImages
    /// (2.6s front, 3.8s reverse back), a 0.72s ease-out cubic vertical liquid rise, and an anti-aliased
    /// procedural 80×80-aligned frame overlay (handles, vessel outline, specular streak).
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class UILiquidTrophy : MonoBehaviour
    {
        private const int WaveTexSize = 256;
        private const int OverlayTexSize = 256;
        private const float FrontPeriodSec = 2.6f;
        private const float BackPeriodSec = 3.8f;
        private const float RiseDurationSec = 0.72f;
        private const float EmptyFillY = 70f;
        private const float FullFillY = 7f;
        private const float WaveCrestOffsetSvg = 4f;

        [SerializeField] private Image vesselMaskImage;
        [SerializeField] private RectTransform liquidRiseRect;
        [SerializeField] private RawImage waveBackImage;
        [SerializeField] private RawImage waveFrontImage;
        [SerializeField] private RawImage frameOverlayImage;
        [SerializeField] private float vesselSizePx = 272f;

        private Texture2D waveBackTex;
        private Texture2D waveFrontTex;
        private Texture2D overlayTex;

        private float currentProgress01;
        private float currentFillY = EmptyFillY;
        private float frontUvX;
        private float backUvX;
        private Coroutine riseRoutine;

        public float CurrentProgress01 => currentProgress01;

        public void Wire(
            Image maskImg,
            RectTransform riseRect,
            RawImage backWave,
            RawImage frontWave,
            RawImage overlayImg,
            float sizePx = 272f)
        {
            vesselMaskImage = maskImg;
            liquidRiseRect = riseRect;
            waveBackImage = backWave;
            waveFrontImage = frontWave;
            frameOverlayImage = overlayImg;
            vesselSizePx = Mathf.Max(64f, sizePx);

            EnsureTextures();
            ApplyFillY(ComputeFillY(currentProgress01));
        }

        private void OnEnable()
        {
            EnsureTextures();
            ApplyFillY(currentFillY);
        }

        private void OnDestroy()
        {
            ReleaseTexture(ref waveBackTex);
            ReleaseTexture(ref waveFrontTex);
            ReleaseTexture(ref overlayTex);
        }

        private void Update()
        {
            EnsureTextures();

            float dt = Application.isPlaying ? Time.unscaledDeltaTime : 0f;
            if (dt > 0f)
            {
                // Front drifts left→right (+u), Back counter-scrolls right→left (-u)
                frontUvX = Mathf.Repeat(frontUvX + dt / FrontPeriodSec, 1f);
                backUvX = Mathf.Repeat(backUvX - dt / BackPeriodSec, 1f);
            }

            if (waveFrontImage != null)
                waveFrontImage.uvRect = new Rect(frontUvX, 0f, 1.35f, 1f);
            if (waveBackImage != null)
                waveBackImage.uvRect = new Rect(backUvX, 0f, 1.35f, 1f);
        }

        public void SetProgress(float normalized, bool animateRise)
        {
            EnsureTextures();
            currentProgress01 = Mathf.Clamp01(normalized);
            float targetY = ComputeFillY(currentProgress01);

            if (riseRoutine != null)
            {
                StopCoroutine(riseRoutine);
                riseRoutine = null;
            }

            if (animateRise && Application.isPlaying && isActiveAndEnabled)
            {
                riseRoutine = StartCoroutine(RiseRoutine(68f, targetY, RiseDurationSec));
            }
            else
            {
                ApplyFillY(targetY);
            }
        }

        public void CancelAnimation()
        {
            if (riseRoutine != null)
            {
                StopCoroutine(riseRoutine);
                riseRoutine = null;
            }
            ApplyFillY(ComputeFillY(currentProgress01));
        }

        private static float ComputeFillY(float progress01)
        {
            float pct = Mathf.Clamp01(progress01) * 100f;
            if (pct <= 0.01f) return EmptyFillY;
            if (pct >= 99.99f) return FullFillY;
            return 66f - (pct / 100f) * 54f;
        }

        private void ApplyFillY(float svgFillY)
        {
            currentFillY = svgFillY;
            if (liquidRiseRect == null)
                return;

            // Align SVG crest coordinate (y = svgFillY) inside top-anchored liquidRiseRect over the 80×80 viewBox.
            float pxPerSvgUnit = vesselSizePx / 80f;
            float offsetPx = -(svgFillY - WaveCrestOffsetSvg) * pxPerSvgUnit;
            liquidRiseRect.anchoredPosition = new Vector2(0f, offsetPx);
        }

        private IEnumerator RiseRoutine(float startSvgY, float targetSvgY, float duration)
        {
            ApplyFillY(startSvgY);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - Mathf.Pow(1f - u, 3f); // ease-out cubic
                ApplyFillY(Mathf.Lerp(startSvgY, targetSvgY, eased));
                yield return null;
            }
            ApplyFillY(targetSvgY);
            riseRoutine = null;
        }

        private void EnsureTextures()
        {
            if (waveBackTex == null)
                waveBackTex = BuildWaveTexture(
                    "TrophyWaveBack",
                    new Color32(217, 143, 0, 255),   // #D98F00
                    meniscusColor: new Color32(0, 0, 0, 0),
                    includeMeniscus: false,
                    includeBubbles: false,
                    phaseRad: 1.4f,
                    crestTopY: 0.90f,
                    amplitude: 0.032f);

            if (waveFrontTex == null)
                waveFrontTex = BuildWaveTexture(
                    "TrophyWaveFront",
                    new Color32(242, 183, 5, 255),   // #F2B705
                    meniscusColor: new Color32(255, 224, 130, 255), // #FFE082
                    includeMeniscus: true,
                    includeBubbles: true,
                    phaseRad: 0f,
                    crestTopY: 0.89f,
                    amplitude: 0.034f);

            if (overlayTex == null)
                overlayTex = BuildFrameOverlayTexture();

            if (waveBackImage != null && waveBackImage.texture != waveBackTex)
                waveBackImage.texture = waveBackTex;
            if (waveFrontImage != null && waveFrontImage.texture != waveFrontTex)
                waveFrontImage.texture = waveFrontTex;
            if (frameOverlayImage != null && frameOverlayImage.texture != overlayTex)
                frameOverlayImage.texture = overlayTex;
        }

        private static Texture2D BuildWaveTexture(
            string texName,
            Color32 fillColor,
            Color32 meniscusColor,
            bool includeMeniscus,
            bool includeBubbles,
            float phaseRad,
            float crestTopY,
            float amplitude)
        {
            var tex = new Texture2D(WaveTexSize, WaveTexSize, TextureFormat.RGBA32, false)
            {
                name = texName,
                hideFlags = HideFlags.HideAndDontSave,
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[WaveTexSize * WaveTexSize];
            Color32 bubbleCol = new(255, 246, 209, 217); // #FFF6D1 @ 85%
            Vector3[] bubbles = includeBubbles
                ? new[]
                {
                    new Vector3(0.28f, 0.72f, 0.022f),
                    new Vector3(0.56f, 0.66f, 0.016f),
                    new Vector3(0.80f, 0.71f, 0.020f)
                }
                : System.Array.Empty<Vector3>();

            for (int y = 0; y < WaveTexSize; y++)
            {
                float v = (y + 0.5f) / WaveTexSize;
                for (int x = 0; x < WaveTexSize; x++)
                {
                    float u = (x + 0.5f) / WaveTexSize;
                    float crestV = crestTopY + Mathf.Sin(u * Mathf.PI * 4f + phaseRad) * amplitude;
                    float distBelow = crestV - v;

                    float alpha = Mathf.Clamp01((distBelow * WaveTexSize + 0.5f) / 1.5f);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * WaveTexSize + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color c = fillColor;
                    if (includeMeniscus)
                    {
                        float meniscusBand = 5.5f / WaveTexSize;
                        if (distBelow >= 0f && distBelow <= meniscusBand)
                        {
                            float mt = 1f - Mathf.Clamp01(Mathf.Abs(distBelow - meniscusBand * 0.45f) / (meniscusBand * 0.65f));
                            c = Color.Lerp(c, meniscusColor, mt);
                        }
                    }

                    if (includeBubbles)
                    {
                        for (int b = 0; b < bubbles.Length; b++)
                        {
                            float dx = u - bubbles[b].x;
                            float dy = v - bubbles[b].y;
                            float d = Mathf.Sqrt(dx * dx + dy * dy);
                            float bAlpha = Mathf.Clamp01((bubbles[b].z - d) * WaveTexSize + 0.5f);
                            if (bAlpha > 0f)
                                c = Color.Lerp(c, bubbleCol, bAlpha * (bubbleCol.a / 255f));
                        }
                    }

                    c.a = alpha;
                    pixels[y * WaveTexSize + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        /// <summary>
        /// Renders the 80×80 SVG vessel handles (#8F4F20), outline (#683714), and glossy highlight (#FFFDF9 @ 0.72)
        /// into an anti-aliased RGBA texture aligned pixel-for-pixel over Icon_TrophyLiquidMask.
        /// </summary>
        private static Texture2D BuildFrameOverlayTexture()
        {
            var tex = new Texture2D(OverlayTexSize, OverlayTexSize, TextureFormat.RGBA32, false)
            {
                name = "TrophyFrameOverlay",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color[OverlayTexSize * OverlayTexSize];
            Color handleCol = new Color32(143, 79, 32, 255);    // #8F4F20
            Color strokeCol = new Color32(104, 55, 20, 255);    // #683714
            Color specCol = new Color32(255, 253, 249, 184);    // #FFFDF9 @ 0.72

            // Exact polylines matching the SVG 80×80 viewBox paths from export_preview_icons.py / UI_DESIGN_SPEC.
            Vector2[] leftHandle = BuildLeftHandle();
            Vector2[] rightHandle = MirrorX(leftHandle, 80f);
            Vector2[] vessel = BuildVesselOutline();
            Vector2[] specular = BuildSpecularHighlight();

            float aaWidth = 80f / OverlayTexSize * 1.15f;

            for (int py = 0; py < OverlayTexSize; py++)
            {
                // Flip Y so SVG y=0 sits at the top edge of the texture.
                float sy = (1f - (py + 0.5f) / OverlayTexSize) * 80f;
                for (int px = 0; px < OverlayTexSize; px++)
                {
                    float sx = (px + 0.5f) / OverlayTexSize * 80f;
                    var p = new Vector2(sx, sy);

                    Color outCol = Color.clear;

                    // 1. Handles (stroke 4.0)
                    float dHandle = Mathf.Min(DistToPolyline(p, leftHandle, false), DistToPolyline(p, rightHandle, false));
                    float aHandle = Mathf.Clamp01((2.0f - dHandle) / aaWidth + 0.5f);
                    outCol = BlendOver(outCol, new Color(handleCol.r, handleCol.g, handleCol.b, aHandle));

                    // 2. Vessel outline (stroke 3.2)
                    float dVessel = DistToPolyline(p, vessel, true);
                    float aVessel = Mathf.Clamp01((1.6f - dVessel) / aaWidth + 0.5f);
                    outCol = BlendOver(outCol, new Color(strokeCol.r, strokeCol.g, strokeCol.b, aVessel));

                    // 3. Inner glossy specular streak (stroke 2.6, 0.72 alpha)
                    float dSpec = DistToPolyline(p, specular, false);
                    float aSpec = Mathf.Clamp01((1.3f - dSpec) / aaWidth + 0.5f) * specCol.a;
                    outCol = BlendOver(outCol, new Color(specCol.r, specCol.g, specCol.b, aSpec));

                    pixels[py * OverlayTexSize + px] = outCol;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Vector2[] BuildLeftHandle()
        {
            var pts = new System.Collections.Generic.List<Vector2>(20)
            {
                new(18f, 15f),
                new(11f, 15f)
            };
            AddCubic(pts, new Vector2(11f, 15f), new Vector2(8.5f, 15f), new Vector2(7f, 17f), new Vector2(7f, 19.5f), 6);
            pts.Add(new Vector2(7f, 26.5f));
            AddCubic(pts, new Vector2(7f, 26.5f), new Vector2(7f, 31.5f), new Vector2(11.5f, 34.5f), new Vector2(18f, 34.5f), 8);
            return pts.ToArray();
        }

        private static Vector2[] BuildVesselOutline()
        {
            var pts = new System.Collections.Generic.List<Vector2>(48)
            {
                new(18f, 10f),
                new(62f, 10f),
                new(62f, 27f)
            };
            AddCubic(pts, new Vector2(62f, 27f), new Vector2(62f, 39f), new Vector2(51f, 45f), new Vector2(45f, 47f), 10);
            pts.Add(new Vector2(45f, 56f));
            pts.Add(new Vector2(55f, 61f));
            AddCubic(pts, new Vector2(55f, 61f), new Vector2(56.5f, 61.8f), new Vector2(57f, 63f), new Vector2(57f, 64.5f), 4);
            pts.Add(new Vector2(57f, 67f));
            pts.Add(new Vector2(23f, 67f));
            pts.Add(new Vector2(23f, 64.5f));
            AddCubic(pts, new Vector2(23f, 64.5f), new Vector2(23f, 63f), new Vector2(23.5f, 61.8f), new Vector2(25f, 61f), 4);
            pts.Add(new Vector2(35f, 56f));
            pts.Add(new Vector2(35f, 47f));
            AddCubic(pts, new Vector2(35f, 47f), new Vector2(29f, 45f), new Vector2(18f, 39f), new Vector2(18f, 27f), 10);
            return pts.ToArray();
        }

        private static Vector2[] BuildSpecularHighlight()
        {
            var pts = new System.Collections.Generic.List<Vector2>(12)
            {
                new(23f, 15f),
                new(23f, 26.5f)
            };
            AddCubic(pts, new Vector2(23f, 26.5f), new Vector2(23f, 32.5f), new Vector2(26f, 37f), new Vector2(30f, 40f), 8);
            return pts.ToArray();
        }

        private static void AddCubic(System.Collections.Generic.List<Vector2> dst, Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, int steps)
        {
            for (int i = 1; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                dst.Add(u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3);
            }
        }

        private static Vector2[] MirrorX(Vector2[] src, float width)
        {
            var dst = new Vector2[src.Length];
            for (int i = 0; i < src.Length; i++)
                dst[i] = new Vector2(width - src[i].x, src[i].y);
            return dst;
        }

        private static float DistToPolyline(Vector2 p, Vector2[] pts, bool closed)
        {
            float best = float.MaxValue;
            int count = closed ? pts.Length : pts.Length - 1;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = pts[i];
                Vector2 b = pts[(i + 1) % pts.Length];
                Vector2 ab = b - a;
                float denom = Vector2.Dot(ab, ab);
                float t = denom > 0.00001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / denom) : 0f;
                float d = Vector2.Distance(p, a + ab * t);
                if (d < best) best = d;
            }
            return best;
        }

        private static Color BlendOver(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0.0001f) return Color.clear;
            return new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) / a,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) / a,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) / a,
                a);
        }

        private static void ReleaseTexture(ref Texture2D tex)
        {
            if (tex == null) return;
            if (Application.isPlaying)
                Destroy(tex);
            else
                DestroyImmediate(tex);
            tex = null;
        }
    }
}