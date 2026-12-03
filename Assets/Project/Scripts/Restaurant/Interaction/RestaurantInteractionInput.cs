using UnityEngine;
using UnityEngine.InputSystem;

namespace ModularMovement
{
    // Reads the interaction button using the same device assignment as this player's movement.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantInteractionController))]
    public sealed class RestaurantInteractionInput : MonoBehaviour
    {
        [SerializeField] private string keyboardBinding = "<Keyboard>/e";
        private InputAction interact;
        private InputActionMap actionMap;
        private RestaurantInteractionController controller;
        private PlayerInputActions movementInput;
        private bool wasHeld;
        public string KeyboardBinding => keyboardBinding;
        public string ButtonHint => interact != null ? interact.GetBindingDisplayString(0) + " / A" : "Interact";
        public void SetKeyboardBinding(string binding)
        {
            if (string.IsNullOrEmpty(binding) || keyboardBinding == binding) return;
            keyboardBinding = binding;
            if (actionMap != null) { actionMap.Dispose(); BuildActions(); }
        }
        private void OnEnable()
        {
            controller = GetComponent<RestaurantInteractionController>();
            movementInput = GetComponent<PlayerInputActions>();
            BuildActions();
        }
        private void BuildActions()
        {
            actionMap = new InputActionMap("Restaurant");
            interact = actionMap.AddAction("Interact", InputActionType.Button);
            interact.AddBinding(keyboardBinding);
            interact.AddBinding("<Gamepad>/buttonSouth");
            interact.Enable();
        }
        private void Update()
        {
            if (!controller.CanRequest || !Application.isFocused) { controller.CancelInteraction(); wasHeld = false; return; }
            actionMap.devices = movementInput != null ? movementInput.AssignedDevices : null;
            bool pressed = interact.IsPressed();
            if (pressed != wasHeld) controller.SetInteractionHeld(pressed);
            wasHeld = pressed;
        }
        private void OnDisable() { if (controller != null) controller.CancelInteraction(); wasHeld = false; actionMap?.Dispose(); actionMap = null; interact = null; }
    }
}
