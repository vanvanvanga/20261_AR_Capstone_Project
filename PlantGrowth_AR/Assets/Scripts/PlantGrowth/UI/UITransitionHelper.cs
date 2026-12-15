using System.Collections;
using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>Lightweight unscaled-time coroutine transitions for drawers, modals, and attention pulses.</summary>
    public static class UITransitionHelper
    {
        public static Coroutine Fade(MonoBehaviour host, CanvasGroup group, float from, float to, float duration,
            bool deactivateOnZero = false)
        {
            if (host == null || group == null)
                return null;

            return host.StartCoroutine(FadeRoutine(group, from, to, Mathf.Max(0.01f, duration), deactivateOnZero));
        }

        public static Coroutine SlideAnchored(MonoBehaviour host, RectTransform rect, Vector2 from, Vector2 to, float duration)
        {
            if (host == null || rect == null)
                return null;

            return host.StartCoroutine(SlideRoutine(rect, from, to, Mathf.Max(0.01f, duration)));
        }

        public static Coroutine PulseScale(MonoBehaviour host, RectTransform rect, float minScale, float maxScale, float period)
        {
            if (host == null || rect == null)
                return null;

            return host.StartCoroutine(PulseRoutine(rect, minScale, maxScale, Mathf.Max(0.2f, period)));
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

        private static float EaseOutCubic(float t)
        {
            float inv = 1f - t;
            return 1f - inv * inv * inv;
        }
    }
}
