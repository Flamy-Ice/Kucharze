using UnityEngine;
using UnityEngine.InputSystem;

namespace ModularMovement
{
    // Gives the authoring example two separate device inputs; this is not a game mode.
    [AddComponentMenu("")]
    public sealed class RestaurantExampleControls : MonoBehaviour
    {
        [SerializeField] private PlayerInputActions keyboardPlayer;
        [SerializeField] private PlayerInputActions gamepadPlayer;
        private void OnEnable() { InputSystem.onDeviceChange += DevicesChanged; AssignDevices(); }
        private void OnDisable() => InputSystem.onDeviceChange -= DevicesChanged;
        private void DevicesChanged(InputDevice device, InputDeviceChange change) => AssignDevices();
        private void AssignDevices()
        {
            if (keyboardPlayer != null) keyboardPlayer.AssignDevices(Keyboard.current == null
                ? System.Array.Empty<InputDevice>() : new InputDevice[] { Keyboard.current });
            if (gamepadPlayer != null) gamepadPlayer.AssignDevices(Gamepad.all.Count == 0
                ? System.Array.Empty<InputDevice>() : new InputDevice[] { Gamepad.all[0] });
        }
    }
}
