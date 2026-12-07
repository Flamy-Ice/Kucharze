using UnityEngine;
using UnityEngine.InputSystem;
using System.Linq;
using System.Collections.Generic;

namespace ModularMovement
{
    public enum RestaurantSecondPlayerControls { SharedKeyboard, Gamepad }

    // Gives the two authoring players separate keys or a keyboard/gamepad device pair.
    [AddComponentMenu("")]
    public sealed class RestaurantExampleControls : MonoBehaviour
    {
        [SerializeField] private PlayerInputActions keyboardPlayer;
        [SerializeField, InspectorName("Second Player")] private PlayerInputActions gamepadPlayer;
        [SerializeField] private RestaurantSecondPlayerControls secondPlayerControls;
        private RestaurantSecondPlayerControls appliedMode;
        private InputActionAsset originalSecondAsset;
        private InputActionAsset keyboardAsset;
        private RestaurantInteractionInput secondInteraction;
        private string originalInteractionBinding;
        private string originalWorkBinding;
        private void OnEnable()
        {
            originalSecondAsset = gamepadPlayer != null ? gamepadPlayer.InputActionAsset : null;
            secondInteraction = gamepadPlayer != null ? gamepadPlayer.GetComponent<RestaurantInteractionInput>() : null;
            originalInteractionBinding = secondInteraction != null ? secondInteraction.KeyboardBinding : null;
            originalWorkBinding = secondInteraction != null ? secondInteraction.WorkKeyboardBinding : null;
            InputSystem.onDeviceChange += DevicesChanged;
            ApplyMode();
        }
        private void OnDisable()
        {
            InputSystem.onDeviceChange -= DevicesChanged;
            RestoreAsset();
            if (secondInteraction != null && originalInteractionBinding != null) secondInteraction.SetKeyboardBindings(originalInteractionBinding, originalWorkBinding);
            keyboardPlayer?.AssignDevices(null);
            gamepadPlayer?.AssignDevices(null);
        }
        private void Update() { if (appliedMode != secondPlayerControls) ApplyMode(); }
        private void DevicesChanged(InputDevice device, InputDeviceChange change) => AssignDevices();
        private void ApplyMode()
        {
            RestoreAsset();
            appliedMode = secondPlayerControls;
            if (secondPlayerControls == RestaurantSecondPlayerControls.SharedKeyboard && gamepadPlayer != null && originalSecondAsset != null)
            {
                // Change paths on a private template; the saved PlayerControls asset remains untouched.
                keyboardAsset = Instantiate(originalSecondAsset);
                keyboardAsset.name = "Second Player Arrow Controls (Runtime)";
                keyboardAsset.Disable();
                foreach (InputActionMap map in keyboardAsset.actionMaps)
                    for (int index = 0; index < map.bindings.Count; index++)
                    {
                        string replacement = map.bindings[index].path switch
                        {
                            "<Keyboard>/w" => "<Keyboard>/upArrow", "<Keyboard>/s" => "<Keyboard>/downArrow",
                            "<Keyboard>/a" => "<Keyboard>/leftArrow", "<Keyboard>/d" => "<Keyboard>/rightArrow",
                            "<Keyboard>/space" => "<Keyboard>/rightCtrl", "<Keyboard>/leftShift" => "<Keyboard>/rightShift",
                            "<Keyboard>/f3" => "<Keyboard>/f4", _ => null
                        };
                        if (replacement != null) map.ChangeBinding(index).WithPath(replacement);
                    }
                gamepadPlayer.InputActionAsset = keyboardAsset;
            }
            if (secondInteraction != null) secondInteraction.SetKeyboardBindings(secondPlayerControls == RestaurantSecondPlayerControls.SharedKeyboard
                ? "<Keyboard>/enter" : originalInteractionBinding ?? "<Keyboard>/e", secondPlayerControls == RestaurantSecondPlayerControls.SharedKeyboard
                ? "<Keyboard>/rightAlt" : originalWorkBinding ?? "<Keyboard>/f");
            AssignDevices();
        }
        private void RestoreAsset()
        {
            if (keyboardAsset == null) return;
            if (gamepadPlayer != null) gamepadPlayer.InputActionAsset = originalSecondAsset;
            Destroy(keyboardAsset);
            keyboardAsset = null;
        }
        private void AssignDevices()
        {
            var firstDevices = new List<InputDevice>();
            if (Keyboard.current != null) firstDevices.Add(Keyboard.current);
            firstDevices.AddRange(Gamepad.all.Where(pad => pad.usages.Any(usage => usage == "OnScreen")));
            if (keyboardPlayer != null) keyboardPlayer.AssignDevices(firstDevices.ToArray());
            if (gamepadPlayer != null) gamepadPlayer.AssignDevices(secondPlayerControls == RestaurantSecondPlayerControls.SharedKeyboard
                ? Keyboard.current == null ? System.Array.Empty<InputDevice>() : new InputDevice[] { Keyboard.current }
                : Gamepad.all.FirstOrDefault(pad => !pad.usages.Any(usage => usage == "OnScreen")) is Gamepad physical
                    ? new InputDevice[] { physical } : System.Array.Empty<InputDevice>());
        }
    }
}
