using UnityEngine;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Which preview keyframe family drives a screen show/hide (UI_DESIGN_SPEC Section 1.5, rows 16–21).
    /// </summary>
    public enum ScreenTransition
    {
        /// <summary>No animation: plain SetActive.</summary>
        Instant,
        /// <summary>tabCrossfadeIn / Out: opacity 0 ↔ 1, 0.24s.</summary>
        Crossfade,
        /// <summary>screenSlideInRight: +102 uPx → 0 with fade, 0.26s (show only).</summary>
        SlideInRight,
        /// <summary>screenSlideInLeft: -102 uPx → 0 with fade, 0.26s (show only).</summary>
        SlideInLeft,
        /// <summary>screenFadeScaleOut: fade + scale 1 → 0.97, 0.24s (hide only).</summary>
        FadeScaleOut,
        /// <summary>screenSlideOutRight: 0 → +102 uPx with fade + scale 0.97, 0.24s (hide only).</summary>
        SlideOutRight,
        /// <summary>quizSlideScaleInRight: +126 uPx → 0 with fade + scale 0.95 → 1, 0.28s (show only).</summary>
        QuizSlideScaleInRight,
        /// <summary>quizSlideScaleOutLeft: 0 → -74 uPx with fade + scale 1 → 0.94, 0.24s (hide only).</summary>
        QuizSlideScaleOutLeft,
        /// <summary>quizSlideScaleInLeft: -126 uPx → 0 with fade + scale 0.95 → 1, 0.28s (show only).</summary>
        QuizSlideScaleInLeft,
        /// <summary>quizSlideScaleOutRight: 0 → +102 uPx with fade + scale 1 → 0.94, 0.24s (hide only).</summary>
        QuizSlideScaleOutRight
    }

    /// <summary>
    /// Shared screen router. Views keep a persistent host (the view component never lives on the toggled root)
    /// and call <see cref="SetVisible"/> instead of <c>root.SetActive</c> so Crossfade / Slide pairs from
    /// <see cref="UITransitionHelper"/> run on a host that stays alive during hide transitions.
    /// </summary>
    public static class UIScreenRouter
    {
        public const float CrossfadeDuration = 0.24f;
        public const float SlideInDuration = 0.26f;
        public const float SlideOutDuration = 0.24f;
        public const float SlideShiftUPx = 102f;
        public const float SlideOutScale = 0.97f;

        public const float QuizSlideInDuration = 0.28f;
        public const float QuizSlideOutDuration = 0.24f;
        public const float QuizSlideInShiftUPx = 126f;
        public const float QuizSlideOutLeftUPx = 74f;
        public const float QuizSlideOutRightUPx = 102f;
        public const float QuizInScale = 0.95f;
        public const float QuizOutScale = 0.94f;

        public static bool IsTransitioning(GameObject root)
        {
            return root != null && root.TryGetComponent(out UIScreenRouteState s) && s.Running != null;
        }

        public static void SetVisible(MonoBehaviour host, GameObject root, bool visible, ScreenTransition kind = ScreenTransition.Crossfade)
        {
            if (root == null)
                return;

            UIScreenRouteState state = root.TryGetComponent(out UIScreenRouteState existing) && existing != null
                ? existing
                : root.AddComponent<UIScreenRouteState>();
            bool animate = Application.isPlaying && host != null && host.isActiveAndEnabled && kind != ScreenTransition.Instant;

            // Idempotent: repeated StateChanged events must not restart a transition already heading the same way.
            if (state.HasTarget && state.Target == visible &&
                (state.Running != null || root.activeSelf == visible))
                return;

            state.HasTarget = true;
            state.Target = visible;

            CancelRunning(state, root);

            CanvasGroup group = UITransitionHelper.EnsureCanvasGroup(root);
            var rect = root.transform as RectTransform;
            if (!state.HasBaseAnchoredPos && rect != null)
            {
                state.BaseAnchoredPos = rect.anchoredPosition;
                state.HasBaseAnchoredPos = true;
            }

            if (!animate)
            {
                if (rect != null)
                {
                    rect.anchoredPosition = state.HasBaseAnchoredPos ? state.BaseAnchoredPos : Vector2.zero;
                    rect.localScale = Vector3.one;
                }
                group.alpha = 1f;
                group.blocksRaycasts = true;
                if (root.activeSelf != visible)
                    root.SetActive(visible);
                return;
            }

            if (visible)
            {
                if (root.activeSelf && group.alpha >= 0.999f)
                    return;

                group.blocksRaycasts = true;
                state.RunningHost = host;
                switch (kind)
                {
                    case ScreenTransition.SlideInRight:
                        state.Running = UITransitionHelper.SlideScalePair(host, null, group,
                            0f, 1f, SlideShiftUPx, 1f, SlideInDuration, () => state.Running = null);
                        break;
                    case ScreenTransition.SlideInLeft:
                        state.Running = UITransitionHelper.SlideScalePair(host, null, group,
                            0f, 1f, -SlideShiftUPx, 1f, SlideInDuration, () => state.Running = null);
                        break;
                    case ScreenTransition.QuizSlideScaleInRight:
                        state.Running = UITransitionHelper.SlideScalePair(host, null, group,
                            0f, 1f, QuizSlideInShiftUPx, QuizInScale, QuizSlideInDuration, () => state.Running = null);
                        break;
                    case ScreenTransition.QuizSlideScaleInLeft:
                        state.Running = UITransitionHelper.SlideScalePair(host, null, group,
                            0f, 1f, -QuizSlideInShiftUPx, QuizInScale, QuizSlideInDuration, () => state.Running = null);
                        break;
                    default:
                        state.Running = UITransitionHelper.SlideScalePair(host, null, group,
                            0f, 1f, 0f, 1f, CrossfadeDuration, () => state.Running = null);
                        break;
                }
            }
            else
            {
                if (!root.activeSelf)
                    return;

                group.blocksRaycasts = false;
                state.RunningHost = host;
                switch (kind)
                {
                    case ScreenTransition.SlideOutRight:
                        state.Running = UITransitionHelper.SlideScalePair(host, group, null,
                            SlideShiftUPx, SlideOutScale, 0f, 1f, SlideOutDuration, () => state.Running = null);
                        break;
                    case ScreenTransition.FadeScaleOut:
                        state.Running = UITransitionHelper.SlideScalePair(host, group, null,
                            0f, SlideOutScale, 0f, 1f, SlideOutDuration, () => state.Running = null);
                        break;
                    case ScreenTransition.QuizSlideScaleOutLeft:
                        state.Running = UITransitionHelper.SlideScalePair(host, group, null,
                            -QuizSlideOutLeftUPx, QuizOutScale, 0f, 1f, QuizSlideOutDuration, () => state.Running = null);
                        break;
                    case ScreenTransition.QuizSlideScaleOutRight:
                        state.Running = UITransitionHelper.SlideScalePair(host, group, null,
                            QuizSlideOutRightUPx, QuizOutScale, 0f, 1f, QuizSlideOutDuration, () => state.Running = null);
                        break;
                    default:
                        state.Running = UITransitionHelper.SlideScalePair(host, group, null,
                            0f, 1f, 0f, 1f, CrossfadeDuration, () => state.Running = null);
                        break;
                }
            }
        }

        private static void CancelRunning(UIScreenRouteState state, GameObject root)
        {
            if (state.Running != null && state.RunningHost != null)
                state.RunningHost.StopCoroutine(state.Running);
            state.Running = null;
            state.RunningHost = null;

            if (root.transform is RectTransform rect)
            {
                rect.anchoredPosition = state.HasBaseAnchoredPos ? state.BaseAnchoredPos : Vector2.zero;
                rect.localScale = Vector3.one;
            }
        }
    }
}
