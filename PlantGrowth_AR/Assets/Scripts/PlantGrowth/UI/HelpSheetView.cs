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
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            if (root != null)
                root.SetActive(snapshot.ActiveSheet == HudSheet.Help);
        }

        private void Close() => coordinator?.CloseSheet();
    }
}
