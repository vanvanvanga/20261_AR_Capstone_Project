using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Global two-action confirmation modal (View 16a) subscribing to PlantARHudCoordinator.ConfirmRequested.
    /// Serves Quiz Exit confirmation, Gallery single/multi delete, and Progress pillar/full reset.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ConfirmDialogView : MonoBehaviour
    {
        [Header("Core & Scrim")]
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup scrimGroup;
        [SerializeField] private Image scrimImage;

        [Header("Card & Copy")]
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text bodyLabel;

        [Header("Actions")]
        [SerializeField] private UIButtonVisual cancelButton;
        [SerializeField] private UIButtonVisual confirmButton;

        private ConfirmDialogRequest pendingRequest;
        private Coroutine scrimAnim;
        private Coroutine cardAnim;

        public GameObject Root => root;
        public bool IsOpen => root != null && root.activeSelf;
        public Button CancelButton => cancelButton != null ? cancelButton.Button : null;
        public Button ConfirmButton => confirmButton != null ? confirmButton.Button : null;
        public string CurrentTitle => titleLabel != null ? titleLabel.text : string.Empty;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject modalRoot,
            CanvasGroup scrimCg,
            Image scrimImg,
            RectTransform dialogRect,
            CanvasGroup dialogGroup,
            TMP_Text title,
            TMP_Text body,
            UIButtonVisual cancelBtn,
            UIButtonVisual confirmBtn)
        {
            coordinator = hudCoordinator;
            root = modalRoot;
            scrimGroup = scrimCg;
            scrimImage = scrimImg;
            cardRect = dialogRect;
            cardGroup = dialogGroup;
            titleLabel = title;
            bodyLabel = body;
            cancelButton = cancelBtn;
            confirmButton = confirmBtn;
        }

        public void BindRuntimeCoordinator(PlantARHudCoordinator hudCoordinator) => coordinator = hudCoordinator;

        private void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
                coordinator.ConfirmRequested += Show;

            cancelButton?.Button?.onClick.AddListener(OnCancelClicked);
            confirmButton?.Button?.onClick.AddListener(OnConfirmClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.ConfirmRequested -= Show;

            cancelButton?.Button?.onClick.RemoveListener(OnCancelClicked);
            confirmButton?.Button?.onClick.RemoveListener(OnConfirmClicked);
            StopAnims();
            pendingRequest = null;
        }

        private void Update()
        {
            if (!Application.isPlaying || !IsOpen)
                return;

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                OnCancelClicked();
        }

        public void Show(ConfirmDialogRequest request)
        {
            if (request == null || root == null)
                return;

            pendingRequest = request;
            UITheme theme = coordinator != null ? coordinator.Theme : null;
            string defaultCancel = coordinator != null ? coordinator.Text.dialogs.cancel : "Cancel";

            if (scrimImage != null && theme != null)
                scrimImage.color = theme.modalScrim;

            if (titleLabel != null)
                titleLabel.text = request.Title ?? string.Empty;
            if (bodyLabel != null)
                bodyLabel.text = request.Body ?? string.Empty;

            if (cancelButton != null)
            {
                string cancelText = string.IsNullOrWhiteSpace(request.CancelLabel) ? defaultCancel : request.CancelLabel;
                cancelButton.SetLabel(cancelText.ToUpperInvariant());
            }

            if (confirmButton != null && theme != null)
            {
                string confirmText = string.IsNullOrWhiteSpace(request.ConfirmLabel) ? "CONFIRM" : request.ConfirmLabel;
                confirmButton.SetLabel(confirmText.ToUpperInvariant());

                if (request.IsDestructive)
                {
                    confirmButton.ConfigureColors(theme.brickRed, Color.white, theme.brickRed, Color.white, theme.brickRed, theme.brickDark);
                }
                else
                {
                    confirmButton.ConfigureColors(theme.chestnut, Color.white, theme.chestnut, Color.white, theme.chestnut, theme.walnut);
                }
                confirmButton.SetState(UIButtonVisual.InteractionState.Enabled);
            }

            root.SetActive(true);
            RebuildLayout();
            StopAnims();

            if (Application.isPlaying && isActiveAndEnabled)
            {
                coordinator?.Audio?.PlayModalOpen();
                if (scrimGroup != null)
                    scrimAnim = UITransitionHelper.Fade(this, scrimGroup, 0f, 1f, 0.18f);
                cardAnim = UITransitionHelper.PopIn(this, cardRect, cardGroup, 0.92f, 0.20f);
            }
            else
            {
                if (scrimGroup != null) scrimGroup.alpha = 1f;
                if (cardGroup != null) cardGroup.alpha = 1f;
                if (cardRect != null) cardRect.localScale = Vector3.one;
            }
        }

        public void HideImmediate()
        {
            StopAnims();
            pendingRequest = null;
            if (root != null)
                root.SetActive(false);
        }

        private void OnCancelClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
            HideImmediate();
        }

        private void OnConfirmClicked()
        {
            coordinator?.Audio?.PlayButtonPress();
            Action action = pendingRequest?.OnConfirm;
            HideImmediate();
            action?.Invoke();
        }

        private void RebuildLayout()
        {
            if (root == null || !root.activeInHierarchy) return;
            Canvas.ForceUpdateCanvases();
            if (root.transform is RectTransform rt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
            if (cardRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
        }

        private void StopAnims()
        {
            if (scrimAnim != null) { StopCoroutine(scrimAnim); scrimAnim = null; }
            if (cardAnim != null) { StopCoroutine(cardAnim); cardAnim = null; }
        }
    }
}