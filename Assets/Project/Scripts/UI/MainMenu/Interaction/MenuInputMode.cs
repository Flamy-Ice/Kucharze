using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace ModularMovement
{
    // Distinguishes mouse interaction from deliberate keyboard or controller navigation.
    public static class MenuInputMode
    {
        public static bool UsingNavigation { get; private set; }
        private static int consumedBackFrame=-1;
        public static bool BackConsumedThisFrame=>consumedBackFrame==Time.frameCount;
        public static void ConsumeBack()=>consumedBackFrame=Time.frameCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { UsingNavigation = false; consumedBackFrame=-1; }

        public static void UsePointer() => UsingNavigation = false;
        public static void UseNavigation() => UsingNavigation = true;

        public static bool ReadNavigationInput()
        {
            Mouse mouse = Mouse.current;
            if (MenuPlatform.IsMobile || (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)))
            {
                UsePointer();
                return false;
            }
            var module = EventSystem.current != null ? EventSystem.current.currentInputModule as InputSystemUIInputModule : null;
            var action = module != null && module.move != null ? module.move.action : null;
            bool navigating = action != null && action.enabled && action.ReadValue<Vector2>().sqrMagnitude > 0.01f
                || Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame
                || Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);
            if (navigating) UsingNavigation = true;
            else if(mouse!=null && mouse.delta.ReadValue().sqrMagnitude>0.25f) UsePointer();
            return navigating;
        }
    }
}
