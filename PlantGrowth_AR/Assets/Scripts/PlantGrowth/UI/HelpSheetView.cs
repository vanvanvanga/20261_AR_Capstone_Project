using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Quick Lab Guide modal showing the mung bean marker preview, AR gestures, and experiment workflow.</summary>
    [DisallowMultipleComponent]
    public sealed class HelpSheetView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private Button backdropButton;
        [SerializeField] private UIButtonVisual closeButton;
        [SerializeField] private UIButtonVisual gotItButton;
        [SerializeField] private RawImage markerPreview;

        private bool wasOpen;
        private Coroutine popCoroutine;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            Button backdrop,
            UIButtonVisual close,
            UIButtonVisual gotIt,
            RawImage preview)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            backdropButton = backdrop;
            closeButton = close;
            gotItButton = gotIt;
            markerPreview = preview;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            backdropButton?.onClick.AddListener(Close);
            closeButton?.Button.onClick.AddListener(Close);
            gotItButton?.Button.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backdropButton?.onClick.RemoveListener(Close);
            closeButton?.Button.onClick.RemoveListener(Close);
            gotItButton?.Button.onClick.RemoveListener(Close);
            StopAnim();
            wasOpen = false;
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.ActiveSheet == HudSheet.Help;
            if (root != null)
                root.SetActive(open);

            if (open && !wasOpen && root != null)
            {
                StopAnim();
                var cardRect = root.transform.Find("HelpCard") as RectTransform ?? root.transform as RectTransform;
                popCoroutine = UITransitionHelper.PopIn(this, cardRect, UITransitionHelper.EnsureCanvasGroup(root), 0.95f, 0.18f);
            }
            else if (!open)
            {
                StopAnim();
            }

            wasOpen = open;
        }

        private void StopAnim()
        {
            if (popCoroutine != null)
            {
                StopCoroutine(popCoroutine);
                popCoroutine = null;
            }
        }

        private void Close() => coordinator?.CloseSheet();
    }
}
