using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PlantGrowth.UI
{
    /// <summary>
    /// Plays the global button-click SFX on any clickable Button via IPointerClickHandler
    /// so it survives onClick.RemoveAllListeners() calls and respects Button.IsInteractable().
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UIClickSoundRelay : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private bool playClickSound = true;

        private UIAudioPlayer audioPlayer;
        private Button button;
        private UILongPressTrigger longPressTrigger;
        private UIAccordionItem accordionOwner;

        public void Bind(UIAudioPlayer audio, Button targetButton)
        {
            audioPlayer = audio;
            button = targetButton != null ? targetButton : GetComponent<Button>();
            longPressTrigger = GetComponent<UILongPressTrigger>();
            accordionOwner = GetComponentInParent<UIAccordionItem>();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!playClickSound || audioPlayer == null || eventData == null)
                return;
            if (eventData.button != PointerEventData.InputButton.Left)
                return;
            if (button != null && !button.IsInteractable())
                return;
            if (longPressTrigger != null && longPressTrigger.LongPressConsumed)
                return;

            // If an accordion header has a dedicated custom AccordionToggle clip, let UIAccordionItem play it alone.
            if (accordionOwner != null && audioPlayer.HasCustomClip(UISoundCue.AccordionToggle))
                return;

            audioPlayer.PlayButtonPress();
        }
    }
}