using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Right-anchored Parts Collection popover (View 3) with dynamic discovered accordions,
    /// dashed undiscovered slots, and OutsideTapDismissController pass-through (no blocking scrim).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PartsSheetView : MonoBehaviour
    {
        [Serializable]
        public sealed class PartRowRefs
        {
            public string partId;
            public GameObject discoveredCard;
            public UIAccordionItem accordion;
            public TMP_Text titleLabel;
            public TMP_Text bodyLabel;
            public GameObject undiscoveredCard;
            public TMP_Text undiscoveredLabel;
        }

        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private OutsideTapDismissController outsideDismiss;
        [SerializeField] private RectTransform toggleFabRect;
        [SerializeField] private GameObject cardRoot;
        [SerializeField] private RectTransform pointerTriangleRect;
        [SerializeField] private RectTransform cardRect;
        [SerializeField] private CanvasGroup cardGroup;
        [SerializeField] private TMP_Text headerTitleLabel;
        [SerializeField] private PartRowRefs[] rows = new PartRowRefs[5];

        private bool wasOpen;
        private Coroutine popCoroutine;

        public RectTransform CardRect => cardRect;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            OutsideTapDismissController dismissController,
            RectTransform fabRect,
            GameObject root,
            RectTransform rect,
            CanvasGroup group,
            TMP_Text header,
            PartRowRefs[] rowRefs)
        {
            coordinator = hudCoordinator;
            outsideDismiss = dismissController;
            toggleFabRect = fabRect;
            cardRoot = root;
            cardRect = rect;
            cardGroup = group;
            headerTitleLabel = header;
            rows = rowRefs ?? Array.Empty<PartRowRefs>();
        }

        public void BindRuntimeServices(
            PlantARHudCoordinator hudCoordinator,
            OutsideTapDismissController dismissController,
            RectTransform fabRect)
        {
            coordinator = hudCoordinator;
            outsideDismiss = dismissController;
            toggleFabRect = fabRect;
        }

        private void Awake()
        {
            if (cardRoot != null)
                cardRoot.SetActive(false);
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }
            if (outsideDismiss != null && cardRect != null)
                outsideDismiss.Register(cardRect, () => wasOpen, OnOutsideTap);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;
            if (outsideDismiss != null && cardRect != null)
                outsideDismiss.Unregister(cardRect);

            if (popCoroutine != null)
            {
                StopCoroutine(popCoroutine);
                popCoroutine = null;
            }
            wasOpen = false;
            if (cardRoot != null)
                cardRoot.SetActive(false);
        }

        private void OnOutsideTap()
        {
            if (!wasOpen || coordinator == null)
                return;

            // Ignore taps directly inside PartsFab so the FAB button toggles cleanly without close-then-reopen.
            if (toggleFabRect != null && UnityEngine.InputSystem.Pointer.current != null &&
                RectTransformUtility.RectangleContainsScreenPoint(
                    toggleFabRect,
                    UnityEngine.InputSystem.Pointer.current.position.ReadValue(),
                    ResolveEventCamera()))
                return;

            coordinator.CloseSheet();
        }

        public void SetPointerTriangle(RectTransform pointer) => pointerTriangleRect = pointer;

        public void SetPartExpandedForPreview(string partId, bool expanded)
        {
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] != null && rows[i].partId == partId && rows[i].accordion != null)
                {
                    rows[i].accordion.SetExpanded(expanded, playAudio: false, animate: false);
                    break;
                }
            }
        }

        private void LateUpdate()
        {
            if (wasOpen && cardRoot != null && cardRoot.activeInHierarchy)
                AlignToFab();
        }

        public void AlignToFab()
        {
            if (cardRoot == null || !cardRoot.activeInHierarchy || cardRect == null || toggleFabRect == null)
                return;

            var hostRect = transform as RectTransform;
            if (hostRect == null)
                return;

            if (cardRect.rect.height <= 1f)
                LayoutRebuilder.ForceRebuildLayoutImmediate(cardRect);
            Rect hr = hostRect.rect;
            if (hr.height <= 1f)
                return;

            var fabCorners = new Vector3[4];
            toggleFabRect.GetWorldCorners(fabCorners);
            Vector3 fabBottomLeft = hostRect.InverseTransformPoint(fabCorners[0]);
            Vector3 fabTopLeft = hostRect.InverseTransformPoint(fabCorners[1]);
            float fabLeftX = fabBottomLeft.x;
            float fabCenterY = (fabBottomLeft.y + fabTopLeft.y) * 0.5f;

            // Place modal's right edge 27 uPx left of PartsFab so the seamless diamond pointer tip meets the button.
            const float pointerGap = 27f;
            float rightOffset = (fabLeftX - pointerGap) - hr.xMax;

            float cardH = cardRect.rect.height > 1f ? cardRect.rect.height : cardRect.sizeDelta.y;
            float halfCardH = cardH * 0.5f;

            float anchorBaseY = Mathf.Lerp(hr.yMin, hr.yMax, cardRect.anchorMin.y);
            // Anchor modal slightly below PartsFab so the pointer sits cleanly near the top-right edge.
            float desiredCenterY = fabCenterY - halfCardH * 0.45f;
            float minCenterY = hr.yMin + 260f + halfCardH;
            float maxCenterY = hr.yMax - 180f - halfCardH;
            float clampedCenterY = Mathf.Clamp(desiredCenterY, minCenterY, Mathf.Max(minCenterY, maxCenterY));

            cardRect.anchoredPosition = new Vector2(rightOffset, clampedCenterY - anchorBaseY);

            if (pointerTriangleRect != null)
            {
                float cardBottomY = clampedCenterY - halfCardH;
                float localYFromBottom = Mathf.Clamp(fabCenterY - cardBottomY, 72f, Mathf.Max(72f, cardH - 72f));
                pointerTriangleRect.anchoredPosition = new Vector2(0f, localYFromBottom);
            }
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Parts && !snapshot.ShowBlockingSystemScrim;
            if (!open)
            {
                wasOpen = false;
                if (popCoroutine != null)
                {
                    StopCoroutine(popCoroutine);
                    popCoroutine = null;
                }
                if (cardRoot != null && cardRoot.activeSelf)
                    cardRoot.SetActive(false);
                return;
            }

            bool justOpened = !wasOpen;
            wasOpen = true;

            if (cardRoot != null && !cardRoot.activeSelf)
                cardRoot.SetActive(true);

            BindRows(snapshot);

            AlignToFab();

            if (justOpened)
            {
                ScrollRect sr = cardRoot != null ? cardRoot.GetComponentInChildren<ScrollRect>(true) : null;
                if (sr != null)
                {
                    if (sr.scrollSensitivity < 32f) sr.scrollSensitivity = 64f;
                    if (sr.content != null) LayoutRebuilder.ForceRebuildLayoutImmediate(sr.content);
                    sr.verticalNormalizedPosition = 1f;
                }

                if (popCoroutine != null) StopCoroutine(popCoroutine);
                if (Application.isPlaying && isActiveAndEnabled)
                    popCoroutine = UITransitionHelper.PopIn(this, cardRect, cardGroup, 0.92f, 0.20f);
                else
                {
                    if (cardGroup != null) cardGroup.alpha = 1f;
                    if (cardRect != null) cardRect.localScale = Vector3.one;
                }
            }
        }

        private void BindRows(PlantARHudSnapshot snapshot)
        {
            if (coordinator == null)
                return;

            if (headerTitleLabel != null)
                headerTitleLabel.text = UITextCatalog.SafeFormat(coordinator.Text.arHud.partsTitleFormat, snapshot.ExploredPartCount);

            PlayerProgressStore progress = coordinator.Progress;
            string undiscoveredText = coordinator.Text.arHud.undiscoveredPart;

            for (int i = 0; i < rows.Length; i++)
            {
                PartRowRefs row = rows[i];
                if (row == null) continue;

                bool discovered = progress != null && progress.IsPartExplored(row.partId);
                if (row.discoveredCard != null && row.discoveredCard.activeSelf != discovered)
                    row.discoveredCard.SetActive(discovered);
                if (row.undiscoveredCard != null && row.undiscoveredCard.activeSelf == discovered)
                    row.undiscoveredCard.SetActive(!discovered);

                if (discovered)
                {
                    if (row.titleLabel != null)
                        row.titleLabel.text = coordinator.Text.GetPartName(row.partId);
                    if (row.bodyLabel != null)
                        row.bodyLabel.text = coordinator.Text.GetPartDescription(row.partId);
                    row.accordion?.RefreshExpandedHeight();
                }
                else if (row.undiscoveredLabel != null)
                {
                    row.undiscoveredLabel.text = undiscoveredText;
                }
            }
        }

        private Camera ResolveEventCamera()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                return null;
            return canvas.worldCamera;
        }
    }
}

