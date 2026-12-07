using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ModularMovement
{
    // Shows which text field is selected/editing and keeps desktop typing separate from controller navigation.
    [DisallowMultipleComponent, RequireComponent(typeof(InputField))]
    public sealed class MenuTextField : MonoBehaviour
    {
        [SerializeField] private Graphic focusOutline;
        [SerializeField] private Text typingHint;
        private InputField field;
        private bool wasEditing;
        private int editingSinceFrame=-1;
        public bool IsEditing=>field!=null && field.isFocused;
        public bool CanConfirmWithController=>IsEditing && editingSinceFrame>=0 && editingSinceFrame<Time.frameCount;
        private void Awake()=>field=GetComponent<InputField>();
        private void OnEnable()
        {
            if(field==null) field=GetComponent<InputField>();
            field.shouldActivateOnSelect=MenuPlatform.IsMobile;
            field.onEndEdit.AddListener(EditingEnded);
        }
        private void LateUpdate()
        {
            bool editing=IsEditing;
            if(editing && !wasEditing) editingSinceFrame=Time.frameCount;
            wasEditing=editing;
            bool selected=EventSystem.current!=null && EventSystem.current.currentSelectedGameObject==gameObject;
            bool visible=field.IsInteractable() && (selected || editing);
            if(focusOutline!=null) focusOutline.gameObject.SetActive(visible);
            if(typingHint!=null)
            {
                typingHint.gameObject.SetActive(false);
            }
        }
        private void EditingEnded(string value)
        {
            wasEditing=false; editingSinceFrame=-1;
            if((Keyboard.current!=null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current!=null && Gamepad.current.buttonEast.wasPressedThisFrame)) MenuInputMode.ConsumeBack();
        }
        public void FinishEditing(bool consumeBack)
        {
            if(!IsEditing) return;
            if(consumeBack) MenuInputMode.ConsumeBack();
            field.DeactivateInputField();
        }
        private void OnDisable()
        {
            if(field!=null) field.onEndEdit.RemoveListener(EditingEnded);
            wasEditing=false; editingSinceFrame=-1;
            if(focusOutline!=null) focusOutline.gameObject.SetActive(false);
            if(typingHint!=null) typingHint.gameObject.SetActive(false);
        }
    }
}
