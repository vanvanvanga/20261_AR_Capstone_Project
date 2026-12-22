using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Reusable collapsible accordion component measuring dynamic content height before tweening LayoutElement.preferredHeight.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIAccordionItem : MonoBehaviour
    {
        [SerializeField] private Button headerButton;
        [SerializeField] private RectTransform chevronRect;
        [SerializeField] private LayoutElement bodyLayout;
        [SerializeField] private CanvasGroup bodyGroup;
        [SerializeField] private RectTransform measureRoot;
        [SerializeField] private UIAudioPlayer audioPlayer;
        [SerializeField] private bool expanded = true;
        [SerializeField] private float fallbackWidth = 900f;
        [SerializeField] private float extraBottomPadding = 8f;

        private Coroutine animCoroutine;

        public bool IsExpanded => expanded;
        public event Action<bool> Toggled;

        public void Wire(
            Button header,
            RectTransform chevron,
            LayoutElement layout,
            CanvasGroup group,
            UIAudioPlayer audio = null,
            bool startExpanded = true,
            float widthFallback = 900f)
        {
            headerButton = header;
            chevronRect = chevron;
            bodyLayout = layout;
            bodyGroup = group;
            measureRoot = layout != null ? layout.transform as RectTransform : null;
            audioPlayer = audio;
            expanded = startExpanded;
            fallbackWidth = Mathf.Max(200f, widthFallback);
            ApplyState(animate: false);
        }

        private void Awake() => ApplyState(animate: false);

        private void OnEnable()
        {
            if (headerButton != null)
                headerButton.onClick.AddListener(Toggle);
            ApplyState(animate: false);
        }

        private void OnDisable()
        {
            if (headerButton != null)
                headerButton.onClick.RemoveListener(Toggle);
        }

        public void Toggle() => SetExpanded(!expanded, playAudio: true, animate: true);

        public void SetExpanded(bool open, bool playAudio = false, bool animate = true)
        {
            if (expanded == open)
                return;

            expanded = open;
            if (playAudio)
                audioPlayer?.PlayAccordionToggle();
            ApplyState(animate);
            Toggled?.Invoke(expanded);
        }

        public void RefreshExpandedHeight()
        {
            ApplyState(animate: false);
        }

        private void ApplyState(bool animate)
        {
            // Activate body BEFORE measuring so UIScaledElement.OnEnable applies scaled font sizes first.
            if (expanded && bodyGroup != null && !bodyGroup.gameObject.activeSelf)
                bodyGroup.gameObject.SetActive(true);

            float targetH = expanded ? MeasureContentHeight() : 0f;
            if (chevronRect != null)
                chevronRect.localRotation = Quaternion.Euler(0f, 0f, expanded ? 180f : 0f);

            if (animCoroutine != null)
                StopCoroutine(animCoroutine);

            if (!animate || !Application.isPlaying || !isActiveAndEnabled)
            {
                if (bodyLayout != null)
                    bodyLayout.preferredHeight = targetH;
                if (bodyGroup != null)
                {
                    bodyGroup.alpha = expanded ? 1f : 0f;
                    bodyGroup.gameObject.SetActive(expanded);
                }
                RebuildEnclosingScrollContent();
                return;
            }

            float fromH = bodyLayout != null ? bodyLayout.preferredHeight : 0f;
            animCoroutine = UITransitionHelper.AnimatePreferredHeight(
                this, bodyLayout, bodyGroup, fromH, targetH, expanded, 0.24f, RebuildEnclosingScrollContent);
        }

        private void RebuildEnclosingScrollContent()
        {
            ScrollRect sr = GetComponentInParent<ScrollRect>();
            if (sr != null && sr.content != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(sr.content);
                return;
            }

            if (transform.parent is RectTransform parentRect)
                LayoutRebuilder.MarkLayoutForRebuild(parentRect);
        }

        private float MeasureContentHeight()
        {
            RectTransform target = measureRoot != null
                ? measureRoot
                : (bodyLayout != null ? bodyLayout.transform as RectTransform : null);
            if (target == null)
                return 0f;

            float width = UITransitionHelper.ParentInnerWidth(target);
            if (width <= 200f)
                width = fallbackWidth;

            float measured = UITransitionHelper.MeasureStackedHeight(target, width);
            if (measured > 1f)
                return measured + extraBottomPadding;

            TMP_Text tmp = target.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null && !string.IsNullOrEmpty(tmp.text))
            {
                tmp.ForceMeshUpdate();
                return Mathf.Ceil(tmp.GetPreferredValues(tmp.text, width, 0f).y) + extraBottomPadding;
            }

            return 96f;
        }
    }
}