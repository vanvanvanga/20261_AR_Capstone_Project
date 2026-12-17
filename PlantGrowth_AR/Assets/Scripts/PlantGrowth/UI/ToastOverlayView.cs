using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Top-anchored Dark Roast feedback toast notification matching #26180F border and ivory text.</summary>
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

        private void OnToastRequested(string message)
        {
            if (string.IsNullOrEmpty(message) || pillRoot == null)
                return;

            ApplyPalette();
            if (messageLabel != null)
                messageLabel.text = message;
            coordinator?.Audio?.PlayToastShow();

            if (toastCoroutine != null)
                StopCoroutine(toastCoroutine);

            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                pillRoot.SetActive(true);
                if (pillGroup != null)
                    pillGroup.alpha = 1f;
                return;
            }

            toastCoroutine = StartCoroutine(ShowToastRoutine());
        }

        private void ApplyPalette()
        {
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            Color darkRoast = theme != null ? (Color)theme.darkRoast : new Color32(38, 24, 15, 255);
            Color ivory = theme != null ? (Color)theme.ivory : new Color32(255, 253, 249, 255);

            if (background != null)
                background.color = darkRoast;
            if (border != null)
                border.color = darkRoast;
            if (messageLabel != null)
                messageLabel.color = ivory;
        }

        private IEnumerator ShowToastRoutine()
        {
            pillRoot.SetActive(true);
            CanvasGroup group = pillGroup != null ? pillGroup : UITransitionHelper.EnsureCanvasGroup(pillRoot);
            if (group != null)
                group.alpha = 0f;

            Vector2 endPos = hasBaseAnchoredPos ? baseAnchoredPos : (pillRect != null ? pillRect.anchoredPosition : Vector2.zero);
            Vector2 startPos = endPos + new Vector2(0f, 36f);
            float inDur = 0.22f;
            float elapsed = 0f;
            while (elapsed < inDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / inDur);
                float eased = 1f - Mathf.Pow(1f - t, 3f);
                if (group != null)
                    group.alpha = eased;
                if (pillRect != null)
                    pillRect.anchoredPosition = Vector2.LerpUnclamped(startPos, endPos, eased);
                yield return null;
            }

            if (group != null)
                group.alpha = 1f;
            if (pillRect != null)
                pillRect.anchoredPosition = endPos;

            float wait = 0f;
            while (wait < holdSeconds)
            {
                wait += Time.unscaledDeltaTime;
                yield return null;
            }

            float outDur = 0.20f;
            elapsed = 0f;
            while (elapsed < outDur)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / outDur);
                if (group != null)
                    group.alpha = 1f - t;
                yield return null;
            }

            if (group != null)
                group.alpha = 0f;
            pillRoot.SetActive(false);
            toastCoroutine = null;
        }
    }
}
