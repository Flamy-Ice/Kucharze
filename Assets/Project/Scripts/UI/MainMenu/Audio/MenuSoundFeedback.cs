using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ModularMovement
{
    // Sends control interactions to the optional menu sound player without owning any clips.
    [DisallowMultipleComponent, RequireComponent(typeof(Selectable))]
    public sealed class MenuSoundFeedback : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler,
        ISelectHandler, ISubmitHandler
    {
        [SerializeField, Tooltip("Uses the start click for an action that opens Play or starts a connection.")]
        private bool startClick;
        private Selectable control;
        private Button button;
        private Toggle toggle;
        private Dropdown dropdown;

        private void Awake()
        {
            control = GetComponent<Selectable>();
            button = GetComponent<Button>();
            toggle = GetComponent<Toggle>();
            dropdown = GetComponent<Dropdown>();
        }

        private void OnEnable()
        {
            if (button != null) button.onClick.AddListener(PlayAcceptedClick);
            if (toggle != null) toggle.onValueChanged.AddListener(OnToggle);
            if (dropdown != null) dropdown.onValueChanged.AddListener(OnDropdown);
        }

        private bool Available => control != null && control.IsActive() && control.IsInteractable();
        private void PlayClick()
        {
            if (control != null && control.IsInteractable()) PlayAcceptedClick();
        }

        // Unity has already accepted the button press. Its action may close the panel or disable the button.
        private void PlayAcceptedClick()
        {
            var sounds = MenuUISounds.Instance;
            if (sounds == null) MenuAudioSettings.Instance?.PlayButtonClick();
            else if (startClick) sounds.PlayStartClick();
            else sounds.PlayClick();
        }
        private void OnToggle(bool value) => PlayClick();
        private void OnDropdown(int value) => PlayClick();

        public void OnPointerEnter(PointerEventData eventData)
        {
            MenuInputMode.UsePointer();
            PlayHover();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (dropdown != null && eventData.button == PointerEventData.InputButton.Left) PlayClick();
        }

        public void OnSelect(BaseEventData eventData)
        {
            if (MenuInputMode.UsingNavigation) PlayHover();
        }

        private void PlayHover()
        {
            if (button == null || MenuPlatform.IsMobile || !Available) return;
            var sounds = MenuUISounds.Instance;
            if (sounds != null) sounds.PlayHover();
            else MenuAudioSettings.Instance?.PlayButtonHover();
        }

        public void OnSubmit(BaseEventData eventData) { if (dropdown != null) PlayClick(); }

        private void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(PlayAcceptedClick);
            if (toggle != null) toggle.onValueChanged.RemoveListener(OnToggle);
            if (dropdown != null) dropdown.onValueChanged.RemoveListener(OnDropdown);
        }
    }
}
