using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Unscaled-time coroutine animation & screen transition utilities matching UI_ANIMATIONS.md.</summary>
    public static class UITransitionHelper
    {
        public static CanvasGroup EnsureCanvasGroup(GameObject go)
        {
            if (go == null)
                return null;
            return go.TryGetComponent(out CanvasGroup cg) && cg != null ? cg : go.AddComponent<CanvasGroup>();
        }

        public static Coroutine Fade(MonoBehaviour host, CanvasGroup group, float from, float to, float duration,
            bool deactivateOnZero = false)
        {
            if (group == null)
                return null;

            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                group.gameObject.SetActive(!deactivateOnZero || to > 0.001f);
                group.alpha = to;
                return null;
            }

            return host.StartCoroutine(FadeRoutine(group, from, to, Mathf.Max(0.01f, duration), deactivateOnZero));
        }

        public static Coroutine SlideAnchored(MonoBehaviour host, RectTransform rect, Vector2 from, Vector2 to, float duration)
        {
            if (rect == null)
                return null;

            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                rect.anchoredPosition = to;
                return null;
            }

            return host.StartCoroutine(SlideRoutine(rect, from, to, Mathf.Max(0.01f, duration)));
        }

        public static Coroutine PopIn(MonoBehaviour host, RectTransform rect, CanvasGroup group,
            float startScale = 0.92f, float duration = 0.20f)
        {
            if (rect == null && group == null)
                return null;

            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                if (group != null)
                {
                    group.gameObject.SetActive(true);
                    group.alpha = 1f;
                }
                if (rect != null)
                    rect.localScale = Vector3.one;
                return null;
            }

            return host.StartCoroutine(PopInRoutine(rect, group, startScale, Mathf.Max(0.01f, duration)));
        }

        public static Coroutine PopOut(MonoBehaviour host, RectTransform rect, CanvasGroup group,
            float endScale = 0.92f, float duration = 0.17f, bool deactivate = true)
        {
            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                if (group != null)
                {
                    group.alpha = 0f;
                    if (deactivate)
                        group.gameObject.SetActive(false);
                }
                return null;
            }

            return host.StartCoroutine(PopOutRoutine(rect, group, endScale, Mathf.Max(0.01f, duration), deactivate));
        }

        public static Coroutine PopOvershoot(MonoBehaviour host, RectTransform rect, CanvasGroup group,
            float startScale = 0.45f, float peakScale = 1.15f, float duration = 0.46f, float delay = 0f,
            float startRotationDeg = 0f, Vector2? startOffset = null)
        {
            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                if (group != null)
                {
                    group.gameObject.SetActive(true);
                    group.alpha = 1f;
                }
                if (rect != null)
                {
                    rect.localScale = Vector3.one;
                    rect.localRotation = Quaternion.identity;
                }
                return null;
            }

            return host.StartCoroutine(PopOvershootRoutine(rect, group, startScale, peakScale,
                Mathf.Max(0.01f, duration), Mathf.Max(0f, delay), startRotationDeg, startOffset ?? Vector2.zero));
        }

        public static Coroutine FadeSlideUp(MonoBehaviour host, RectTransform rect, CanvasGroup group,
            float offsetY = 42f, float startScale = 0.96f, float duration = 0.36f, float delay = 0f)
        {
            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                if (group != null)
                    group.alpha = 1f;
                if (rect != null)
                    rect.localScale = Vector3.one;
                return null;
            }

            return host.StartCoroutine(FadeSlideUpRoutine(rect, group, offsetY, startScale, Mathf.Max(0.01f, duration), Mathf.Max(0f, delay)));
        }

        public static Coroutine MaskRevealUp(MonoBehaviour host, RectTransform contentRect, CanvasGroup group,
            float offsetY = 48f, float duration = 0.48f, float delay = 0.12f)
        {
            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                if (group != null)
                    group.alpha = 1f;
                return null;
            }

            return host.StartCoroutine(FadeSlideUpRoutine(contentRect, group, offsetY, 1f, Mathf.Max(0.01f, duration), Mathf.Max(0f, delay)));
        }

        public static Coroutine ScaleYFromZero(MonoBehaviour host, RectTransform rect, float duration = 0.64f, float delay = 0f)
        {
            if (rect == null)
                return null;

            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                rect.localScale = Vector3.one;
                return null;
            }

            return host.StartCoroutine(ScaleYRoutine(rect, Mathf.Max(0.01f, duration), Mathf.Max(0f, delay)));
        }

        public static Coroutine SpinZCCW(MonoBehaviour host, RectTransform rect, float duration = 0.48f)
        {
            if (rect == null)
                return null;

            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                rect.localRotation = Quaternion.identity;
                return null;
            }

            return host.StartCoroutine(SpinZCCWRoutine(rect, Mathf.Max(0.05f, duration)));
        }

        public static Coroutine ShakeHorizontal(MonoBehaviour host, RectTransform rect, float amplitude = 16f, float duration = 0.38f)
        {
            if (rect == null || host == null || !Application.isPlaying || !host.isActiveAndEnabled)
                return null;

            return host.StartCoroutine(ShakeRoutine(rect, amplitude, Mathf.Max(0.05f, duration)));
        }

        public static Coroutine CountUpInt(MonoBehaviour host, TMP_Text label, int targetValue,
            float duration = 0.58f, float delay = 1.16f, Action<float> onTick = null, Action onComplete = null)
        {
            if (label == null)
                return null;

            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled || targetValue <= 0)
            {
                label.text = targetValue.ToString();
                onComplete?.Invoke();
                return null;
            }

            return host.StartCoroutine(CountUpRoutine(label, targetValue, Mathf.Max(0.05f, duration), Mathf.Max(0f, delay), onTick, onComplete));
        }

        public static Coroutine AnimatePreferredHeight(MonoBehaviour host, LayoutElement layout, CanvasGroup contentGroup,
    float fromH, float toH, bool expanding, float duration = 0.24f, Action onTick = null)
        {
            if (layout == null)
                return null;

            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                layout.preferredHeight = toH;
                if (contentGroup != null)
                {
                    contentGroup.alpha = expanding ? 1f : 0f;
                    contentGroup.gameObject.SetActive(expanding);
                }
                onTick?.Invoke();
                return null;
            }

            return host.StartCoroutine(PreferredHeightRoutine(layout, contentGroup, fromH, toH, expanding, Mathf.Max(0.01f, duration), onTick));
        }

        public static Coroutine PulseScale(MonoBehaviour host, RectTransform rect, float minScale, float maxScale, float period)
        {
            if (rect == null || host == null || !Application.isPlaying || !host.isActiveAndEnabled)
                return null;

            return host.StartCoroutine(PulseRoutine(rect, minScale, maxScale, Mathf.Max(0.2f, period)));
        }

        public static Coroutine FlyRectToTarget(MonoBehaviour host, RectTransform movingRect, CanvasGroup movingGroup,
            Vector3 targetWorldPos, float duration = 0.50f, Action onComplete = null)
        {
            if (movingRect == null || host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                onComplete?.Invoke();
                return null;
            }

            return host.StartCoroutine(FlyToTargetRoutine(movingRect, movingGroup, targetWorldPos, Mathf.Max(0.05f, duration), onComplete));
        }

        public static Coroutine CrossfadePair(MonoBehaviour host, CanvasGroup outgoing, CanvasGroup incoming,
            float duration = 0.24f, Action onComplete = null)
        {
            return SlideScalePair(host, outgoing, incoming, 0f, 1f, 0f, 1f, duration, onComplete);
        }

        public static Coroutine SlideScalePair(MonoBehaviour host, CanvasGroup outgoing, CanvasGroup incoming,
            float outShiftX, float outEndScale, float inStartOffsetX, float inStartScale,
            float duration = 0.26f, Action onComplete = null)
        {
            if (incoming == null && outgoing == null)
            {
                onComplete?.Invoke();
                return null;
            }

            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                if (outgoing != null)
                {
                    outgoing.alpha = 0f;
                    outgoing.gameObject.SetActive(false);
                    var oRect = outgoing.transform as RectTransform;
                    if (oRect != null)
                    {
                        oRect.anchoredPosition = Vector2.zero;
                        oRect.localScale = Vector3.one;
                    }
                }
                if (incoming != null)
                {
                    incoming.gameObject.SetActive(true);
                    incoming.alpha = 1f;
                    var iRect = incoming.transform as RectTransform;
                    if (iRect != null)
                    {
                        iRect.anchoredPosition = Vector2.zero;
                        iRect.localScale = Vector3.one;
                    }
                }
                onComplete?.Invoke();
                return null;
            }

            return host.StartCoroutine(SlideScalePairRoutine(outgoing, incoming, outShiftX, outEndScale,
                inStartOffsetX, inStartScale, Mathf.Max(0.01f, duration), onComplete));
        }

        private static IEnumerator FadeRoutine(CanvasGroup group, float from, float to, float duration, bool deactivateOnZero)
        {
            group.gameObject.SetActive(true);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                group.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }

            group.alpha = to;
            if (deactivateOnZero && to <= 0.001f)
                group.gameObject.SetActive(false);
        }

        private static IEnumerator SlideRoutine(RectTransform rect, Vector2 from, Vector2 to, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                rect.anchoredPosition = Vector2.LerpUnclamped(from, to, t);
                yield return null;
            }

            rect.anchoredPosition = to;
        }

        private static IEnumerator PopInRoutine(RectTransform rect, CanvasGroup group, float startScale, float duration)
        {
            if (group != null)
            {
                group.gameObject.SetActive(true);
                group.alpha = 0f;
            }
            if (rect != null)
                rect.localScale = new Vector3(startScale, startScale, 1f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                if (group != null)
                    group.alpha = t;
                if (rect != null)
                {
                    float s = Mathf.LerpUnclamped(startScale, 1f, t);
                    rect.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }

            if (group != null)
                group.alpha = 1f;
            if (rect != null)
                rect.localScale = Vector3.one;
        }

        private static IEnumerator PopOutRoutine(RectTransform rect, CanvasGroup group, float endScale, float duration, bool deactivate)
        {
            Vector3 startScale = rect != null ? rect.localScale : Vector3.one;
            float startAlpha = group != null ? group.alpha : 1f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = t * t;
                if (group != null)
                    group.alpha = Mathf.Lerp(startAlpha, 0f, eased);
                if (rect != null)
                    rect.localScale = Vector3.Lerp(startScale, new Vector3(endScale, endScale, 1f), eased);
                yield return null;
            }

            if (group != null)
            {
                group.alpha = 0f;
                if (deactivate)
                    group.gameObject.SetActive(false);
            }
            if (rect != null)
                rect.localScale = Vector3.one;
        }

        private static IEnumerator PopOvershootRoutine(RectTransform rect, CanvasGroup group,
            float startScale, float peakScale, float duration, float delay, float startRotDeg, Vector2 startOffset)
        {
            if (group != null)
            {
                group.gameObject.SetActive(true);
                group.alpha = 0f;
            }
            Vector2 endPos = rect != null ? rect.anchoredPosition : Vector2.zero;
            if (rect != null)
            {
                rect.localScale = new Vector3(startScale, startScale, 1f);
                rect.localRotation = Quaternion.Euler(0f, 0f, startRotDeg);
                rect.anchoredPosition = endPos + startOffset;
            }

            if (delay > 0f)
                yield return WaitUnscaled(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                if (group != null)
                    group.alpha = Mathf.Clamp01(u * 2.2f);
                if (rect != null)
                {
                    float s = u < 0.68f
                        ? Mathf.Lerp(startScale, peakScale, EaseOutCubic(u / 0.68f))
                        : Mathf.Lerp(peakScale, 1f, EaseOutCubic((u - 0.68f) / 0.32f));
                    rect.localScale = new Vector3(s, s, 1f);
                    rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(startRotDeg, 0f, EaseOutCubic(u)));
                    rect.anchoredPosition = Vector2.Lerp(endPos + startOffset, endPos, EaseOutCubic(u));
                }
                yield return null;
            }

            if (group != null)
                group.alpha = 1f;
            if (rect != null)
            {
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
                rect.anchoredPosition = endPos;
            }
        }

        private static IEnumerator FadeSlideUpRoutine(RectTransform rect, CanvasGroup group,
            float offsetY, float startScale, float duration, float delay)
        {
            Vector2 endPos = rect != null ? rect.anchoredPosition : Vector2.zero;
            if (group != null)
                group.alpha = 0f;
            if (rect != null)
            {
                rect.anchoredPosition = endPos + new Vector2(0f, -offsetY);
                rect.localScale = new Vector3(startScale, startScale, 1f);
            }

            if (delay > 0f)
                yield return WaitUnscaled(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                if (group != null)
                    group.alpha = t;
                if (rect != null)
                {
                    rect.anchoredPosition = Vector2.Lerp(endPos + new Vector2(0f, -offsetY), endPos, t);
                    float s = Mathf.Lerp(startScale, 1f, t);
                    rect.localScale = new Vector3(s, s, 1f);
                }
                yield return null;
            }

            if (group != null)
                group.alpha = 1f;
            if (rect != null)
            {
                rect.anchoredPosition = endPos;
                rect.localScale = Vector3.one;
            }
        }

        private static IEnumerator ScaleYRoutine(RectTransform rect, float duration, float delay)
        {
            rect.localScale = new Vector3(1f, 0f, 1f);
            if (delay > 0f)
                yield return WaitUnscaled(delay);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                rect.localScale = new Vector3(1f, t, 1f);
                yield return null;
            }

            rect.localScale = Vector3.one;
        }

        private static IEnumerator SpinZCCWRoutine(RectTransform rect, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float angle = u < 0.72f
                    ? Mathf.Lerp(0f, 376f, EaseOutCubic(u / 0.72f))
                    : Mathf.Lerp(376f, 360f, EaseOutCubic((u - 0.72f) / 0.28f));
                rect.localRotation = Quaternion.Euler(0f, 0f, angle);
                yield return null;
            }

            rect.localRotation = Quaternion.identity;
        }

        private static IEnumerator ShakeRoutine(RectTransform rect, float amplitude, float duration)
        {
            Vector2 origin = rect.anchoredPosition;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float damper = 1f - u;
                float x = Mathf.Sin(u * Mathf.PI * 6f) * amplitude * damper;
                rect.anchoredPosition = origin + new Vector2(x, 0f);
                yield return null;
            }

            rect.anchoredPosition = origin;
        }

        private static IEnumerator CountUpRoutine(TMP_Text label, int target, float duration, float delay,
            Action<float> onTick, Action onComplete)
        {
            label.text = "0";
            if (delay > 0f)
                yield return WaitUnscaled(delay);

            float elapsed = 0f;
            int lastShown = -1;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = EaseOutCubic(u);
                int val = Mathf.RoundToInt(target * eased);
                if (val != lastShown)
                {
                    lastShown = val;
                    label.text = val.ToString();
                    onTick?.Invoke(u);
                }
                yield return null;
            }

            label.text = target.ToString();
            onComplete?.Invoke();
        }

        private static IEnumerator PreferredHeightRoutine(LayoutElement layout, CanvasGroup contentGroup,
    float fromH, float toH, bool expanding, float duration, Action onTick)
        {
            if (expanding && contentGroup != null)
                contentGroup.gameObject.SetActive(true);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                layout.preferredHeight = Mathf.Lerp(fromH, toH, t);
                if (contentGroup != null)
                    contentGroup.alpha = expanding ? t : (1f - t);
                onTick?.Invoke();
                yield return null;
            }

            layout.preferredHeight = toH;
            if (contentGroup != null)
            {
                contentGroup.alpha = expanding ? 1f : 0f;
                if (!expanding)
                    contentGroup.gameObject.SetActive(false);
            }
            onTick?.Invoke();
        }

        private static IEnumerator PulseRoutine(RectTransform rect, float minScale, float maxScale, float period)
        {
            float elapsed = 0f;
            while (rect != null && rect.gameObject.activeInHierarchy)
            {
                elapsed += Time.unscaledDeltaTime;
                float wave = 0.5f - 0.5f * Mathf.Cos(elapsed / period * Mathf.PI * 2f);
                float scale = Mathf.Lerp(minScale, maxScale, wave);
                rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }
        }

        private static IEnumerator FlyToTargetRoutine(RectTransform movingRect, CanvasGroup movingGroup,
            Vector3 targetWorldPos, float duration, Action onComplete)
        {
            Vector3 startPos = movingRect.position;
            Vector3 startScale = movingRect.localScale;
            Vector3 endScale = new Vector3(0.08f, 0.08f, 1f);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = EaseInOutCubic(Mathf.Clamp01(elapsed / duration));
                movingRect.position = Vector3.Lerp(startPos, targetWorldPos, t);
                movingRect.localScale = Vector3.Lerp(startScale, endScale, t);
                if (movingGroup != null)
                    movingGroup.alpha = Mathf.Lerp(1f, 0.2f, t * t);
                yield return null;
            }

            onComplete?.Invoke();
        }

        private static IEnumerator WaitUnscaled(float seconds)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static IEnumerator SlideScalePairRoutine(CanvasGroup outgoing, CanvasGroup incoming,
            float outShiftX, float outEndScale, float inStartOffsetX, float inStartScale,
            float duration, Action onComplete)
        {
            RectTransform outRect = outgoing != null ? outgoing.transform as RectTransform : null;
            RectTransform inRect = incoming != null ? incoming.transform as RectTransform : null;
            Vector2 outBase = outRect != null ? outRect.anchoredPosition : Vector2.zero;
            Vector2 inBase = inRect != null ? inRect.anchoredPosition : Vector2.zero;

            if (incoming != null)
            {
                incoming.gameObject.SetActive(true);
                incoming.alpha = 0f;
            }
            if (inRect != null)
            {
                inRect.anchoredPosition = inBase + new Vector2(inStartOffsetX, 0f);
                inRect.localScale = new Vector3(inStartScale, inStartScale, 1f);
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                float eased = EaseOutCubic(u);

                if (outgoing != null)
                    outgoing.alpha = 1f - eased;
                if (outRect != null)
                {
                    outRect.anchoredPosition = outBase + new Vector2(Mathf.Lerp(0f, outShiftX, eased), 0f);
                    float s = Mathf.Lerp(1f, outEndScale, eased);
                    outRect.localScale = new Vector3(s, s, 1f);
                }

                if (incoming != null)
                    incoming.alpha = eased;
                if (inRect != null)
                {
                    inRect.anchoredPosition = inBase + new Vector2(Mathf.Lerp(inStartOffsetX, 0f, eased), 0f);
                    float s = Mathf.Lerp(inStartScale, 1f, eased);
                    inRect.localScale = new Vector3(s, s, 1f);
                }

                yield return null;
            }

            if (outgoing != null)
            {
                outgoing.alpha = 0f;
                outgoing.gameObject.SetActive(false);
            }
            if (outRect != null)
            {
                outRect.anchoredPosition = outBase;
                outRect.localScale = Vector3.one;
            }
            if (incoming != null)
                incoming.alpha = 1f;
            if (inRect != null)
            {
                inRect.anchoredPosition = inBase;
                inRect.localScale = Vector3.one;
            }

            onComplete?.Invoke();
        }

        /// <summary>
        /// Measures the real height of an accordion body (a VerticalLayoutGroup stack of TMP labels / elements)
        /// at the width it will occupy, so the tween target never clips text at any baseFontSize preset.
        /// Works while the body is collapsed / inactive by using <paramref name="fallbackWidth"/>.
        /// </summary>
        public static float MeasureStackedHeight(RectTransform body, float fallbackWidth = 0f)
        {
            if (body == null)
                return 0f;

            float width = body.rect.width > 200f ? body.rect.width : fallbackWidth;
            if (width <= 1f)
                return 0f;

            var vlg = body.GetComponent<VerticalLayoutGroup>();
            float spacing = vlg != null ? vlg.spacing : 0f;
            float padding = vlg != null ? vlg.padding.vertical : 0f;
            float innerWidth = vlg != null ? Mathf.Max(1f, width - vlg.padding.horizontal) : Mathf.Max(1f, width);

            float total = padding;
            int counted = 0;
            for (int i = 0; i < body.childCount; i++)
            {
                var child = body.GetChild(i) as RectTransform;
                if (child == null)
                    continue;

                var le = child.GetComponent<LayoutElement>();
                if (le != null && le.ignoreLayout)
                    continue;

                float h;
                var tmp = child.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    tmp.ForceMeshUpdate();
                    h = tmp.GetPreferredValues(tmp.text, innerWidth, 0f).y;
                }
                else if (child.GetComponent<VerticalLayoutGroup>() != null && (le == null || le.preferredHeight <= 0f))
                {
                    h = MeasureStackedHeight(child, innerWidth);
                }
                else
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(child);
                    h = LayoutUtility.GetPreferredHeight(child);
                }

                if (le != null && le.minHeight > h)
                    h = le.minHeight;

                total += h;
                counted++;
            }

            if (counted > 1)
                total += spacing * (counted - 1);
            return Mathf.Ceil(total);
        }

        /// <summary>
        /// Convenience: reads the Rect of <paramref name="body"/>'s parent (minus its own padding) when the body has not
        /// been laid out yet. Used as <c>fallbackWidth</c> for <see cref="MeasureStackedHeight"/>.
        /// </summary>
        public static float ParentInnerWidth(RectTransform body)
        {
            if (body == null || body.parent is not RectTransform parent)
                return 0f;

            var pv = parent.GetComponent<VerticalLayoutGroup>();
            float w = parent.rect.width;
            return pv != null ? w - pv.padding.horizontal : w;
        }

        /// <summary>arCatchBump: scale 1 → 1.16 (45%) → 0.96 (75%) → 1, 0.34s.</summary>
        public static Coroutine CatchBump(MonoBehaviour host, RectTransform rect, float duration = 0.34f)
        {
            if (rect == null || host == null || !Application.isPlaying || !host.isActiveAndEnabled)
                return null;

            return host.StartCoroutine(KeyframeScaleRoutine(rect, duration,
                new[] { 0f, 0.45f, 0.75f, 1f }, new[] { 1f, 1.16f, 0.96f, 1f }));
        }

        /// <summary>arBadgePop: scale 0.55 → 1.38 (55%) → 1, 0.36s.</summary>
        public static Coroutine BadgePop(MonoBehaviour host, RectTransform rect, float duration = 0.36f)
        {
            if (rect == null || host == null || !Application.isPlaying || !host.isActiveAndEnabled)
                return null;

            return host.StartCoroutine(KeyframeScaleRoutine(rect, duration,
                new[] { 0f, 0.55f, 1f }, new[] { 0.55f, 1.38f, 1f }));
        }

        /// <summary>snapFlashOut: full-screen overlay alpha peak → 0, ease-out (0.16s).</summary>
        public static Coroutine FlashOut(MonoBehaviour host, Graphic overlay, float peakAlpha = 0.72f, float duration = 0.16f)
        {
            if (overlay == null)
                return null;

            if (host == null || !Application.isPlaying || !host.isActiveAndEnabled)
            {
                overlay.gameObject.SetActive(false);
                return null;
            }

            return host.StartCoroutine(FlashOutRoutine(overlay, peakAlpha, Mathf.Max(0.02f, duration)));
        }

        private static IEnumerator FlashOutRoutine(Graphic overlay, float peakAlpha, float duration)
        {
            overlay.gameObject.SetActive(true);
            Color c = overlay.color;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = EaseOutCubic(Mathf.Clamp01(elapsed / duration));
                c.a = Mathf.Lerp(peakAlpha, 0f, t);
                overlay.color = c;
                yield return null;
            }

            c.a = 0f;
            overlay.color = c;
            overlay.gameObject.SetActive(false);
        }

        private static IEnumerator KeyframeScaleRoutine(RectTransform rect, float duration, float[] times, float[] scales)
        {
            Vector3 rest = Vector3.one;
            float elapsed = 0f;
            while (elapsed < duration && rect != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float u = Mathf.Clamp01(elapsed / duration);
                int seg = 0;
                while (seg < times.Length - 2 && u > times[seg + 1])
                    seg++;
                float segT = Mathf.InverseLerp(times[seg], times[seg + 1], u);
                float s = Mathf.LerpUnclamped(scales[seg], scales[seg + 1], EaseOutCubic(Mathf.Clamp01(segT)));
                rect.localScale = new Vector3(s, s, 1f) * rest.x;
                yield return null;
            }

            if (rect != null)
                rect.localScale = rest;
        }

        public static float EaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }

        public static float EaseInOutCubic(float t)
        {
            return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
        }
    }
}
