using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Unbranded AR scan overlay: Chestnut 4-corner framing reticle with gentle pulse,
    /// bottom Ivory idle prompt / Sand Wash detecting pill, and persistent top-right Honey Help button.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EarthScanOverlayView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup reticleGroup;
        [SerializeField] private GameObject idlePromptCard;
        [SerializeField] private TMP_Text idlePromptLabel;
        [SerializeField] private GameObject detectingPill;
        [SerializeField] private RectTransform detectingDot;
        [SerializeField] private TMP_Text detectingLabel;
        [SerializeField] private UIButtonVisual helpButton;

        private bool detectingActive;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject overlayRoot,
            CanvasGroup reticle,
            GameObject idleCard,
            TMP_Text idleText,
            GameObject detecting,
            RectTransform pulseDot,
            TMP_Text detectingText,
            UIButtonVisual helpBtn)
        {
            coordinator = hudCoordinator;
            root = overlayRoot;
            reticleGroup = reticle;
            idlePromptCard = idleCard;
            idlePromptLabel = idleText;
            detectingPill = detecting;
            detectingDot = pulseDot;
            detectingLabel = detectingText;
            helpButton = helpBtn;
        }

        private void OnEnable()
        {
            if (coordinator != null)
            {
                coordinator.StateChanged += OnStateChanged;
                OnStateChanged(coordinator.CurrentSnapshot);
            }

            helpButton?.Button?.onClick.AddListener(OnHelpClicked);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            helpButton?.Button?.onClick.RemoveListener(OnHelpClicked);
        }

        private void Update()
        {
            if (root == null || !root.activeInHierarchy)
                return;

            float t = Time.unscaledTime;
            if (reticleGroup != null)
                reticleGroup.alpha = 0.72f + 0.28f * (0.5f + 0.5f * Mathf.Sin(t * 2.4f));

            if (detectingDot != null && detectingDot.gameObject.activeInHierarchy)
            {
                float s = 0.85f + 0.30f * (0.5f + 0.5f * Mathf.Sin(t * 5.2f));
                detectingDot.localScale = new Vector3(s, s, 1f);
            }
        }

        public void SetDetectingState(bool detecting)
        {
            detectingActive = detecting;
            ApplyPromptState();
        }

        private void OnHelpClicked() => coordinator?.OpenSheet(HudSheet.Help);

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool visible = snapshot.ActiveTab == AppTab.ARLab &&
                           !snapshot.HasPlant &&
                           snapshot.SystemState == SystemSubState.None &&
                           snapshot.ActiveSheet == HudSheet.None;

            if (root != null && root.activeSelf != visible)
                root.SetActive(visible);

            if (!visible || coordinator == null)
                return;

            UITextCatalog.ScanText scan = coordinator.Text.scan;
            if (idlePromptLabel != null)
                idlePromptLabel.text = scan.idlePrompt;
            if (detectingLabel != null)
                detectingLabel.text = scan.detecting;

            ApplyPromptState();
        }

        private void ApplyPromptState()
        {
            if (idlePromptCard != null)
                idlePromptCard.SetActive(!detectingActive);
            if (detectingPill != null)
                detectingPill.SetActive(detectingActive);
        }
    }
}
