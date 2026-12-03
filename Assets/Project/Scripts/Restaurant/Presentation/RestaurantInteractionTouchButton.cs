using UnityEngine;
using UnityEngine.EventSystems;

namespace ModularMovement
{
    // Keeps a touch held until release, exit or loss of the button.
    [DisallowMultipleComponent]
    public sealed class RestaurantInteractionTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ICancelHandler
    {
        private RestaurantInteractionController controller;
        private int? pointer;
        public void Bind(RestaurantInteractionController value)
        {
            if (controller == value) return;
            Cancel();
            controller = value;
        }
        public void OnPointerDown(PointerEventData data)
        {
            if (pointer.HasValue || controller == null || !controller.CanRequest || data.button != PointerEventData.InputButton.Left) return;
            pointer = data.pointerId;
            controller.SetInteractionHeld(true);
        }
        public void OnPointerUp(PointerEventData data)
        {
            if (pointer != data.pointerId) return;
            pointer = null;
            if (controller != null) controller.SetInteractionHeld(false);
        }
        public void OnPointerExit(PointerEventData data) { if (pointer == data.pointerId) Cancel(); }
        public void OnCancel(BaseEventData data) => Cancel();
        private void Cancel() { if (pointer.HasValue && controller != null) controller.CancelInteraction(); pointer = null; }
        private void OnDisable() => Cancel();
    }
}
