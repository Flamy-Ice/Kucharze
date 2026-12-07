using UnityEngine;
using UnityEngine.InputSystem;

namespace ModularMovement
{
    // Reads independent pickup and work buttons from this player's assigned devices.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantInteractionController))]
    public sealed class RestaurantInteractionInput : MonoBehaviour
    {
        [SerializeField, Tooltip("Press once to pick up, place, combine or serve an item.")]
        private string keyboardBinding = "<Keyboard>/e";
        [SerializeField, Tooltip("Hold to work on the targeted station.")]
        private string workKeyboardBinding = "<Keyboard>/f";
        private InputAction pickup, interact;
        private InputActionMap actionMap;
        private RestaurantInteractionController controller;
        private PlayerInputActions movementInput;
        private InputDevice lastActionDevice;
        private double lastActionTime;
        private bool wasHeld, requireRelease;
        private bool hasFocus;
        private bool paused;
        public string KeyboardBinding => keyboardBinding;
        public string WorkKeyboardBinding => workKeyboardBinding;
        public string ButtonHint => Hint(pickup, "A", "Cross");
        public string WorkButtonHint => Hint(interact, "X", "Square");
        public void SetKeyboardBinding(string binding) => SetKeyboardBindings(binding, workKeyboardBinding);
        public void SetKeyboardBindings(string pickupBinding, string workBinding)
        {
            if (string.IsNullOrEmpty(pickupBinding) || string.IsNullOrEmpty(workBinding)
                || keyboardBinding == pickupBinding && workKeyboardBinding == workBinding) return;
            keyboardBinding = pickupBinding;
            workKeyboardBinding = workBinding;
            controller?.CancelInteraction();
            if (actionMap != null) { actionMap.Dispose(); BuildActions(); }
        }
        private string Hint(InputAction action, string xbox, string playStation)
        {
            if (UnityEngine.Device.Application.isMobilePlatform) return action == pickup ? "Pickup" : "Work";
            InputDevice device = movementInput != null && movementInput.LastDeviceTime > lastActionTime
                ? movementInput.LastUsedDevice : lastActionDevice;
            if (device is Gamepad)
            {
                bool dualShock = device.layout.Contains("DualShock") || device.layout.Contains("DualSense");
                return dualShock ? playStation : xbox;
            }
            return action != null ? action.GetBindingDisplayString(0) : "Button";
        }
        private void OnEnable()
        {
            hasFocus = Application.isFocused;
            controller = GetComponent<RestaurantInteractionController>();
            movementInput = GetComponent<PlayerInputActions>();
            BuildActions();
        }
        private void BuildActions()
        {
            actionMap = new InputActionMap("Restaurant");
            pickup = actionMap.AddAction("Pickup", InputActionType.Button);
            pickup.AddBinding(keyboardBinding);
            pickup.AddBinding("<Gamepad>/buttonSouth");
            interact = actionMap.AddAction("Work", InputActionType.Button);
            interact.AddBinding(workKeyboardBinding);
            interact.AddBinding("<Gamepad>/buttonWest");
            pickup.performed += RememberDevice;
            interact.performed += RememberDevice;
            actionMap.devices = movementInput != null ? movementInput.AssignedDevices : null;
            wasHeld = false;
            requireRelease = true;
            actionMap.Enable();
        }
        private void RememberDevice(InputAction.CallbackContext context)
        {
            lastActionDevice = context.control.device;
            lastActionTime = context.time;
        }
        private void Update()
        {
            actionMap.devices = movementInput != null ? movementInput.AssignedDevices : null;
            if (!controller.CanRequest || !hasFocus || paused)
            {
                controller.CancelInteraction(); wasHeld = false; requireRelease = true; return;
            }
            bool pressed = interact.IsPressed();
            if (requireRelease)
            {
                if (!pressed && !pickup.IsPressed()) requireRelease = false;
                return;
            }
            if (pickup.WasPressedThisFrame()) controller.Interact();
            if (pressed != wasHeld) controller.SetInteractionHeld(pressed);
            wasHeld = pressed;
        }
        private void OnApplicationFocus(bool focused)
        {
            hasFocus = focused;
            if (!focused) { controller?.CancelInteraction(); wasHeld = false; requireRelease = true; }
        }
        private void OnApplicationPause(bool value)
        {
            paused = value;
            if (value) { controller?.CancelInteraction(); wasHeld = false; requireRelease = true; }
        }
        private void OnDisable()
        {
            controller?.CancelInteraction(); wasHeld = false;
            actionMap?.Dispose(); actionMap = null; pickup = interact = null;
        }
    }
}
