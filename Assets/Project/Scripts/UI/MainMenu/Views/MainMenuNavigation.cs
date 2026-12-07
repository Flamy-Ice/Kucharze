using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ModularMovement
{
    // Switches the menu screens and keeps keyboard and controller focus on a visible button.
    public sealed class MainMenuNavigation : MonoBehaviour
    {
        [SerializeField] private GameObject[] screens;
        [SerializeField] private Selectable[] firstSelections;
        private int currentScreen;
        private bool pendingSelection;

        private void Start() => ShowHome();
        public void ShowHome() => Show(0);
        public void ShowPlay() => Show(1);
        public void ShowOptions() => Show(2);
        public void ShowCredits() => Show(3);

        public void Show(int index)
        {
            if (screens == null || index < 0 || index >= screens.Length) return;
            currentScreen = index;
            pendingSelection = MenuInputMode.UsingNavigation;
            for (int screen = 0; screen < screens.Length; screen++)
                if (screens[screen] != null) screens[screen].SetActive(screen == index);
            // Home can already be active at startup, so activation alone is not enough to start its entrance.
            if (screens[index] != null && screens[index].TryGetComponent<MenuPanelEntrance>(out var entrance)) entrance.Play();
            if (EventSystem.current != null)
            {
                EventSystem.current.firstSelectedGameObject = null;
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        private void LateUpdate()
        {
            if(screens==null || currentScreen<0 || currentScreen>=screens.Length || screens[currentScreen]==null) return;
            MenuInputMode.ReadNavigationInput();
            bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (back && !MenuInputMode.BackConsumedThisFrame)
            {
                foreach(var field in screens[currentScreen].GetComponentsInChildren<MenuTextField>())
                    if(field.IsEditing) { field.FinishEditing(true); return; }
                // Native dropdowns close through the UI module before returning to their parent screen.
                foreach(var dropdown in screens[currentScreen].GetComponentsInChildren<Dropdown>())
                    if(dropdown.transform.Find("Dropdown List")!=null) return;
                if(currentScreen!=0) { ShowHome(); return; }
            }
            if(Gamepad.current!=null && Gamepad.current.buttonSouth.wasPressedThisFrame)
                foreach(var field in screens[currentScreen].GetComponentsInChildren<MenuTextField>())
                    if(field.CanConfirmWithController) { field.FinishEditing(false); return; }
            if(!MenuInputMode.UsingNavigation) { pendingSelection=false; return; }
            var selected=EventSystem.current!=null ? EventSystem.current.currentSelectedGameObject : null;
            var control=selected!=null ? selected.GetComponent<Selectable>() : null;
            if(pendingSelection || control==null || !control.IsActive() || !control.IsInteractable()) SelectFirst();
        }

        private void SelectFirst()
        {
            if (EventSystem.current == null || firstSelections == null || currentScreen >= firstSelections.Length) return;
            Selectable target = firstSelections[currentScreen];
            var scope=screens[currentScreen].GetComponent<MenuNavigationScope>();
            if((target==null || !target.IsActive() || !target.IsInteractable()) && scope!=null) target=scope.FirstAvailable;
            if (target != null && target.IsActive() && target.IsInteractable())
            {
                EventSystem.current.SetSelectedGameObject(target.gameObject);
                pendingSelection=false;
            }
        }

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
