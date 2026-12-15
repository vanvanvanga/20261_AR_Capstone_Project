using System.Collections;
using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>Lightweight unscaled-time coroutine transitions for drawers, modals, and attention pulses.</summary>
    public static class UITransitionHelper
    {
        public static CanvasGroup EnsureCanvasGroup(GameObject go)
        {
            if (go == null)
                return null;
            return go.GetComponent<CanvasGroup>() ?? go.AddComponent<CanvasGroup>();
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
            float startScale = 0.95f, float duration = 0.18f)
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

        public static Coroutine PulseScale(MonoBehaviour host, RectTransform rect, float minScale, float maxScale, float period)
        {
            if (rect == null || host == null || !Application.isPlaying || !host.isActiveAndEnabled)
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
