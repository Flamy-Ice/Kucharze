using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ModularMovement
{
    // Outlines the selected controller option without changing mouse hover or checkbox state colors.
    [DisallowMultipleComponent, RequireComponent(typeof(Selectable))]
    public sealed class MenuControlFocus : MonoBehaviour
    {
        [SerializeField] private Graphic focusOutline;
        private Selectable control;
        private void Awake() => control=GetComponent<Selectable>();
        private void LateUpdate()
        {
            if(focusOutline!=null) focusOutline.gameObject.SetActive(control.IsInteractable() && MenuInputMode.UsingNavigation
                && EventSystem.current!=null && EventSystem.current.currentSelectedGameObject==gameObject);
        }
        private void OnDisable() { if(focusOutline!=null) focusOutline.gameObject.SetActive(false); }
    }
}
