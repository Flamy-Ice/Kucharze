using UnityEngine;

namespace ModularMovement
{
    // Draws the ingredient from a slot; its model has no gameplay or ownership rules.
    [DisallowMultipleComponent]
    public sealed class RestaurantItemView : MonoBehaviour
    {
        private IRestaurantItemSlot slot;
        private GameObject visual;
        private RestaurantItemDefinition shownDefinition;
        private void OnEnable() { slot = GetComponent<IRestaurantItemSlot>(); if (slot != null) slot.ItemChanged += Refresh; Refresh(); }
        private void OnDisable() { if (slot != null) slot.ItemChanged -= Refresh; if (visual != null) Destroy(visual); shownDefinition = null; }
        private void Refresh()
        {
            RestaurantItemDefinition definition = slot != null && !slot.Item.IsEmpty ? slot.Item.Definition : null;
            if (definition == shownDefinition && (definition == null || visual != null)) return;
            if (visual != null) Destroy(visual);
            shownDefinition = definition;
            if (definition != null && definition.VisualPrefab != null) visual = Instantiate(definition.VisualPrefab, transform);
            Position();
        }
        private void LateUpdate() => Position();
        private void Position() { if (visual != null && slot != null) visual.transform.SetPositionAndRotation(slot.ItemPosition, slot.ItemRotation); }
    }
}
