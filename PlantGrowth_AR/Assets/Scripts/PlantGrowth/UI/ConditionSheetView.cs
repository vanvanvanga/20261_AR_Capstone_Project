using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>Slide-up drawer for changing Water and Light conditions from any playback state.</summary>
    [DisallowMultipleComponent]
    public sealed class ConditionSheetView : MonoBehaviour
    {
        [SerializeField] private PlantARHudCoordinator coordinator;
        [SerializeField] private GameObject root;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private RectTransform sheetCard;
        [SerializeField] private Button backdropButton;
        [SerializeField] private UIButtonVisual closeButton;
        [SerializeField] private UIButtonVisual doneButton;
        [SerializeField] private UIButtonVisual noWaterChip;
        [SerializeField] private UIButtonVisual adequateWaterChip;
        [SerializeField] private UIButtonVisual excessWaterChip;
        [SerializeField] private TMP_Text waterDescription;
        [SerializeField] private UIButtonVisual noLightChip;
        [SerializeField] private UIButtonVisual adequateLightChip;
        [SerializeField] private TMP_Text lightDescription;

        private bool wasOpen;
        private Coroutine fadeCoroutine;
        private Coroutine slideCoroutine;

        public void Wire(
            PlantARHudCoordinator hudCoordinator,
            GameObject visualRoot,
            CanvasGroup group,
            RectTransform card,
            Button backdrop,
            UIButtonVisual close,
            UIButtonVisual done,
            UIButtonVisual noWater,
            UIButtonVisual adequateWater,
            UIButtonVisual excessWater,
            TMP_Text waterDesc,
            UIButtonVisual noLight,
            UIButtonVisual adequateLight,
            TMP_Text lightDesc)
        {
            coordinator = hudCoordinator;
            root = visualRoot;
            canvasGroup = group;
            sheetCard = card;
            backdropButton = backdrop;
            closeButton = close;
            doneButton = done;
            noWaterChip = noWater;
            adequateWaterChip = adequateWater;
            excessWaterChip = excessWater;
            waterDescription = waterDesc;
            noLightChip = noLight;
            adequateLightChip = adequateLight;
            lightDescription = lightDesc;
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
            doneButton?.Button.onClick.AddListener(Close);
            noWaterChip?.Button.onClick.AddListener(SelectNoWater);
            adequateWaterChip?.Button.onClick.AddListener(SelectAdequateWater);
            excessWaterChip?.Button.onClick.AddListener(SelectExcessWater);
            noLightChip?.Button.onClick.AddListener(SelectNoLight);
            adequateLightChip?.Button.onClick.AddListener(SelectAdequateLight);
        }

        private void OnDisable()
        {
            if (coordinator != null)
                coordinator.StateChanged -= OnStateChanged;

            backdropButton?.onClick.RemoveListener(Close);
            closeButton?.Button.onClick.RemoveListener(Close);
            doneButton?.Button.onClick.RemoveListener(Close);
            noWaterChip?.Button.onClick.RemoveListener(SelectNoWater);
            adequateWaterChip?.Button.onClick.RemoveListener(SelectAdequateWater);
            excessWaterChip?.Button.onClick.RemoveListener(SelectExcessWater);
            noLightChip?.Button.onClick.RemoveListener(SelectNoLight);
            adequateLightChip?.Button.onClick.RemoveListener(SelectAdequateLight);
            StopAnimations();
            wasOpen = false;
        }

        private void OnStateChanged(PlantARHudSnapshot snapshot)
        {
            bool open = snapshot.HasPlant && snapshot.ActiveSheet == HudSheet.Conditions;

            if (open && !wasOpen)
            {
                if (root != null)
                    root.SetActive(true);
                PlayOpenTransition();
            }
            else if (!open && wasOpen)
            {
                StopAnimations();
                if (root != null)
                    root.SetActive(false);
            }
            else if (root != null && root.activeSelf != open)
            {
                root.SetActive(open);
            }

            wasOpen = open;
            if (!open)
                return;

            bool canEdit = snapshot.IsTracking;
            if (noWaterChip != null)
            {
                noWaterChip.SetSelected(snapshot.Water == WaterCondition.NoWater);
                noWaterChip.SetInteractable(canEdit);
            }
            if (adequateWaterChip != null)
            {
                adequateWaterChip.SetSelected(snapshot.Water == WaterCondition.AdequateWater);
                adequateWaterChip.SetInteractable(canEdit);
            }
            if (excessWaterChip != null)
            {
                excessWaterChip.SetSelected(snapshot.Water == WaterCondition.ExcessWater);
                excessWaterChip.SetInteractable(canEdit);
            }
            if (waterDescription != null)
            {
                waterDescription.text = snapshot.Water switch
                {
                    WaterCondition.NoWater => "No water: the seed stays dormant and does not germinate.",
                    WaterCondition.ExcessWater => "Excess water: waterlogging reduces oxygen and limits growth.",
                    _ => "Adequate water: supports full hydration and normal germination."
                };
            }

            if (noLightChip != null)
            {
                noLightChip.SetSelected(snapshot.Light == LightCondition.NoLight);
                noLightChip.SetInteractable(canEdit);
            }
            if (adequateLightChip != null)
            {
                adequateLightChip.SetSelected(snapshot.Light == LightCondition.AdequateLight);
                adequateLightChip.SetInteractable(canEdit);
            }
            if (lightDescription != null)
            {
                lightDescription.text = snapshot.Light == LightCondition.NoLight
                    ? "No light: seeds germinate in darkness, growing pale and elongated."
                    : "Adequate light: promotes chlorophyll greening and healthy cotyledons.";
            }
        }

        private void PlayOpenTransition()
        {
            StopAnimations();
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                fadeCoroutine = UITransitionHelper.Fade(this, canvasGroup, 0f, 1f, 0.18f);
            }
            if (sheetCard != null)
            {
                Vector2 target = new(sheetCard.anchoredPosition.x, 0f);
                Vector2 start = target + new Vector2(0f, -64f);
                sheetCard.anchoredPosition = start;
                slideCoroutine = UITransitionHelper.SlideAnchored(this, sheetCard, start, target, 0.22f);
            }
        }

        private void StopAnimations()
        {
            if (fadeCoroutine != null)
            {
                StopCoroutine(fadeCoroutine);
                fadeCoroutine = null;
            }
            if (slideCoroutine != null)
            {
                StopCoroutine(slideCoroutine);
                slideCoroutine = null;
            }
        }

        private void Close() => coordinator?.CloseSheet();
        private void SelectNoWater() => coordinator?.SetWaterCondition(WaterCondition.NoWater);
        private void SelectAdequateWater() => coordinator?.SetWaterCondition(WaterCondition.AdequateWater);
        private void SelectExcessWater() => coordinator?.SetWaterCondition(WaterCondition.ExcessWater);
        private void SelectNoLight() => coordinator?.SetLightCondition(LightCondition.NoLight);
        private void SelectAdequateLight() => coordinator?.SetLightCondition(LightCondition.AdequateLight);
    }
}
