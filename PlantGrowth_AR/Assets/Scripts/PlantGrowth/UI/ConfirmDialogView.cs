using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Centered sticker confirmation modal used for delete single/multi and progress pillar resets.</summary>
    [DisallowMultipleComponent]
    public sealed class ConfirmDialogView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private Button backdropButton;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;
        [SerializeField] private UIButtonVisual cancelButton;
        [SerializeField] private UIButtonVisual confirmButton;

        private Action pendingConfirmAction;
        private Coroutine animCoroutine;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject modalRoot,
            Button backdrop,
            RectTransform card,
            CanvasGroup group,
            TMP_Text title,
            TMP_Text body,
            UIButtonVisual cancel,
            UIButtonVisual confirm)
        {
            coordinator = hudCoordinator;
            root = modalRoot;
            backdropButton = backdrop;
            cardRect = card;
            cardGroup = group;
            titleLabel = title;
            bodyLabel = body;
            cancelButton = cancel;
            confirmButton = confirm;
        }

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
                coordinator.ConfirmRequested += OnConfirmRequested;

            backdropButton?.onClick.AddListener(Close);
            cancelButton?.Button?.onClick.AddListener(Close);
            confirmButton?.Button?.onClick.AddListener(OnConfirmClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.ConfirmRequested -= OnConfirmRequested;

            backdropButton?.onClick.RemoveListener(Close);
            cancelButton?.Button?.onClick.RemoveListener(Close);
            confirmButton?.Button?.onClick.RemoveListener(OnConfirmClicked);
        }

        private void OnConfirmRequested(ConfirmDialogRequest request)
        {
            if (request == null || root == null)
                return;

            pendingConfirmAction = request.OnConfirm;
            if (titleLabel != null)
                titleLabel.text = request.Title ?? string.Empty;
            if (bodyLabel != null)
                bodyLabel.text = request.Body ?? string.Empty;

            UITextCatalog text = coordinator != null ? coordinator.Text : null;
            cancelButton?.SetLabel(string.IsNullOrEmpty(request.CancelLabel)
                ? (text != null ? text.dialogs.cancel : "Cancel")
                : request.CancelLabel);
            confirmButton?.SetLabel(string.IsNullOrEmpty(request.ConfirmLabel)
                ? (text != null ? text.dialogs.resetConfirm : "Confirm")
                : request.ConfirmLabel);

            UITheme theme = coordinator != null ? coordinator.Theme : null;
            if (confirmButton != null && theme != null)
            {
                if (request.IsDestructive)
                {
                    confirmButton.ConfigureColors(theme.brickRed, Color.white, theme.brickDark, Color.white, theme.brickDark);
                    confirmButton.WireSticker(confirmButton.FaceRect, confirmButton.LipImage, UIButtonVisual.PressStyle.StickerLip, theme.brickDark);
                }
                else
                {
                    confirmButton.ConfigureColors(theme.chestnut, Color.white, theme.walnut, Color.white, theme.walnut);
                    confirmButton.WireSticker(confirmButton.FaceRect, confirmButton.LipImage, UIButtonVisual.PressStyle.StickerLip, theme.walnut);
                }
            }

            if (animCoroutine != null)
                StopCoroutine(animCoroutine);

            root.SetActive(true);
            coordinator?.Audio?.PlayModalOpen();
            animCoroutine = UITransitionHelper.PopIn(this, cardRect, cardGroup, 0.90f, 0.24f);
        }

        private void OnConfirmClicked()
        {
            Action callback = pendingConfirmAction;
            pendingConfirmAction = null;
            HideImmediatelyOrAnimate();
            callback?.Invoke();
        }

        private void Close()
        {
            pendingConfirmAction = null;
            HideImmediatelyOrAnimate();
        }

        private void HideImmediatelyOrAnimate()
        {
            if (root == null || !root.activeSelf)
                return;

            if (animCoroutine != null)
                StopCoroutine(animCoroutine);

            if (!Application.isPlaying || !isActiveAndEnabled)
            {
                root.SetActive(false);
                return;
            }

            animCoroutine = StartCoroutine(CloseRoutine());
        }

        private System.Collections.IEnumerator CloseRoutine()
        {
            yield return UITransitionHelper.PopOut(this, cardRect, cardGroup, 0.92f, 0.16f, deactivate: false);
            root.SetActive(false);
            animCoroutine = null;
        }
    }
}
