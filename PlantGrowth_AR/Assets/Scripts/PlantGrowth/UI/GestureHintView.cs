using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>First-use floating gesture hint pill that auto-dismisses after 8 seconds or on first interaction.</summary>
    [DisallowMultipleComponent]
    public sealed class GestureHintView : MonoBehaviour
    {
        private const float AutoDismissSeconds = 8f;

        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private PlantARViewportController viewportController;
        [SerializeField] private PlantHotspotsView hotspotsView;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Button dismissButton;

        private bool dismissed;
        private bool isShowing;
        private Coroutine hintCoroutine;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            PlantARViewportController viewport,
            PlantHotspotsView hotspots,
            GameObject visualRoot,
            CanvasGroup group,
            Button dismiss)
        {
            coordinator = hudCoordinator;
            viewportController = viewport;
            hotspotsView = hotspots;
            root = visualRoot;
            canvasGroup = group;
            dismissButton = dismiss;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            if (viewportController != null)
                viewportController.FirstGesturePerformed += Dismiss;
            if (hotspotsView != null)
                hotspotsView.FirstHotspotSelected += Dismiss;
            dismissButton?.onClick.AddListener(Dismiss);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            if (viewportController != null)
                viewportController.FirstGesturePerformed -= Dismiss;
            if (hotspotsView != null)
                hotspotsView.FirstHotspotSelected -= Dismiss;
            dismissButton?.onClick.RemoveListener(Dismiss);

            StopHintRoutine();
            isShowing = false;
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool shouldShow = snapshot.HasPlant && snapshot.IsTracking && snapshot.ActiveSheet == HudSheet.None && !dismissed;
            if (shouldShow && !isShowing)
            {
                ShowHint();
            }
            else if (!shouldShow && isShowing)
            {
                HideImmediately();
            }
            else if (!shouldShow && root != null && root.activeSelf)
            {
                root.SetActive(false);
            }
        }

        private void ShowHint()
        {
            if (root == null || canvasGroup == null)
                return;

            StopHintRoutine();
            isShowing = true;
            root.SetActive(true);
            canvasGroup.alpha = 0f;
            hintCoroutine = StartCoroutine(HintLifecycleRoutine());
        }

        private IEnumerator HintLifecycleRoutine()
        {
            yield return UITransitionHelper.Fade(this, canvasGroup, 0f, 1f, 0.25f);
            yield return new WaitForSecondsRealtime(AutoDismissSeconds);
            dismissed = true;
            isShowing = false;
            yield return UITransitionHelper.Fade(this, canvasGroup, canvasGroup.alpha, 0f, 0.35f, deactivateOnZero: true);
            hintCoroutine = null;
        }

        private void Dismiss()
        {
            if (dismissed)
                return;

            dismissed = true;
            if (!isShowing || root == null || canvasGroup == null)
            {
                HideImmediately();
                return;
            }

            StopHintRoutine();
            isShowing = false;
            hintCoroutine = StartCoroutine(DismissFadeRoutine());
        }

        private IEnumerator DismissFadeRoutine()
        {
            yield return UITransitionHelper.Fade(this, canvasGroup, canvasGroup.alpha, 0f, 0.2f, deactivateOnZero: true);
            hintCoroutine = null;
        }

        private void HideImmediately()
        {
            StopHintRoutine();
            isShowing = false;
            if (canvasGroup != null)
                canvasGroup.alpha = 0f;
            if (root != null)
                root.SetActive(false);
        }

        private void StopHintRoutine()
        {
            if (hintCoroutine != null)
            {
                StopCoroutine(hintCoroutine);
                hintCoroutine = null;
            }
        }
    }
}
