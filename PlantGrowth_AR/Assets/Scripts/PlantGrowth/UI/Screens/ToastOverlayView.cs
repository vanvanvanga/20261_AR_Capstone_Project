using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Top-anchored Dark Roast feedback toast (#26180F fill + matching #26180F border, non-blocking).</summary>
    [DisallowMultipleComponent]
    public sealed class ToastOverlayView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject pillRoot;
        [SerializeField] private RectTransform pillRect;
        [SerializeField] private CanvasGroup pillGroup;
        [SerializeField] private Image background;
        [SerializeField] private Image border;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private float holdSeconds = 2.2f;

        private Coroutine toastCoroutine;
        private Vector2 baseAnchoredPos = new(0f, -140f);
        private bool hasBaseAnchoredPos;

        public string CurrentMessage => messageLabel != null ? messageLabel.text : string.Empty;
        public bool IsShowing => pillRoot != null && pillRoot.activeSelf;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject root,
            RectTransform rect,
            CanvasGroup group,
            Image bg,
            Image borderImg,
            TMP_Text label)
        {
            coordinator = hudCoordinator;
            pillRoot = root;
            pillRect = rect;
            pillGroup = group;
            background = bg;
            border = borderImg;
            messageLabel = label;
        }

        private void Awake()
        {
            if (pillRect != null && !hasBaseAnchoredPos)
            {
                baseAnchoredPos = pillRect.anchoredPosition;
                hasBaseAnchoredPos = true;
            }
            if (pillRoot != null)
                pillRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
                coordinator.ToastRequested += OnToastRequested;
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.ToastRequested -= OnToastRequested;

            if (toastCoroutine != null)
            {
                StopCoroutine(toastCoroutine);
                toastCoroutine = null;
            }
            if (pillRoot != null)
                pillRoot.SetActive(false);
        }

        public void HideImmediate()
        {
            if (toastCoroutine != null)
            {
                StopCoroutine(toastCoroutine);
                toastCoroutine = null;
            }
            if (pillRoot != null)
                pillRoot.SetActive(false);
        }

        private void OnToastRequested(string message)
        {
            if (string.IsNullOrEmpty(message) || pillRoot == null)
                return;

            ApplyPalette();
            if (messageLabel != null)
            {
                messageLabel.text = message;
                const float maxTextWidth = 1040f;
                Vector2 unwrapped = messageLabel.GetPreferredValues(message);
                var labelLe = messageLabel.GetComponent<LayoutElement>();
                if (unwrapped.x > maxTextWidth)
                {
                    messageLabel.textWrappingMode = TextWrappingModes.Normal;
                    if (labelLe != null) labelLe.preferredWidth = maxTextWidth;
                }
                else
                {
                    messageLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    if (labelLe != null) labelLe.preferredWidth = -1f;
                }
                messageLabel.ForceMeshUpdate();
            }

            coordinator?.Audio?.PlayToastShow();

            if (toastCoroutine != null)
                StopCoroutine(toastCoroutine);

            pillRoot.SetActive(true);
            if (pillRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(pillRect);

            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                if (pillGroup != null) pillGroup.alpha = 1f;
                return;
            }

            toastCoroutine = StartCoroutine(ShowToastRoutine());
        }
        private void ApplyPalette()
        {
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            Color darkRoast = theme != null ? (Color)theme.darkRoast : new Color32(38, 24, 15, 255);
            Color ivory = theme != null ? (Color)theme.ivory : new Color32(255, 253, 249, 255);

            if (background != null) background.color = darkRoast;
            if (border != null) border.color = darkRoast;
            if (messageLabel != null) messageLabel.color = ivory;
        }

        private IEnumerator ShowToastRoutine()
        {
            pillRoot.SetActive(true);
            CanvasGroup group = pillGroup != null ? pillGroup : UITransitionHelper.EnsureCanvasGroup(pillRoot);
            if (group != null) group.alpha = 0f;

            Vector2 endPos = hasBaseAnchoredPos ? baseAnchoredPos : (pillRect != null ? pillRect.anchoredPosition : Vector2.zero);
            Vector2 startPos = endPos + new Vector2(0f, 36f);

            const float fadeIn = 0.22f;
            float t = 0f;
            while (t < fadeIn)
            {
                t += Time.unscaledDeltaTime;
                float u = UITransitionHelper.EaseOutCubic(Mathf.Clamp01(t / fadeIn));
                if (group != null) group.alpha = u;
                if (pillRect != null) pillRect.anchoredPosition = Vector2.Lerp(startPos, endPos, u);
                yield return null;
            }

            if (group != null) group.alpha = 1f;
            if (pillRect != null) pillRect.anchoredPosition = endPos;

            float hold = 0f;
            while (hold < holdSeconds)
            {
                hold += Time.unscaledDeltaTime;
                yield return null;
            }

            const float fadeOut = 0.20f;
            float outT = 0f;
            while (outT < fadeOut)
            {
                outT += Time.unscaledDeltaTime;
                if (group != null) group.alpha = 1f - Mathf.Clamp01(outT / fadeOut);
                yield return null;
            }

            if (pillRect != null) pillRect.anchoredPosition = endPos;
            pillRoot.SetActive(false);
            toastCoroutine = null;
        }
    }
}