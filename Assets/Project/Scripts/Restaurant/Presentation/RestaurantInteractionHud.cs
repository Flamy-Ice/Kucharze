using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Shows the local interaction hint and routes the mobile button to the same action.
    public sealed class RestaurantInteractionHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text prompt;
        [SerializeField] private Button interactButton;
        [SerializeField] private RestaurantInteractionController localController;
        private float nextSearch;
        private void OnEnable() { if (interactButton != null) interactButton.onClick.AddListener(Interact); }
        private void OnDisable() { if (interactButton != null) interactButton.onClick.RemoveListener(Interact); }
        private void Interact() { if (localController != null) localController.Interact(); }
        private void Update()
        {
            if ((localController == null || !localController.CanRequest) && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 0.25f;
                localController = null;
                foreach (RestaurantInteractionController candidate in FindObjectsByType<RestaurantInteractionController>())
                    if (candidate.CanRequest) { localController = candidate; break; }
            }
            RestaurantStation target = localController != null && localController.CanRequest ? localController.Target : null;
            if (interactButton != null) interactButton.interactable = target != null;
            if (prompt == null) return;
            if (target == null) { prompt.text = "Approach a fridge or counter"; return; }
            bool handsEmpty = localController.GetComponent<RestaurantCarrier>().Item.IsEmpty;
            string button = localController.GetComponent<RestaurantInteractionInput>()?.ButtonHint ?? "E / A";
            if (target.Kind == RestaurantStationKind.IngredientSupply) prompt.text = handsEmpty ? button + ": Take raw meat"
                : localController.GetComponent<RestaurantCarrier>().Item.Definition == target.SuppliedIngredient ? button + ": Return to fridge" : "This ingredient belongs elsewhere";
            else prompt.text = handsEmpty ? (target.Item.IsEmpty ? "Counter is empty" : button + ": Pick up")
                : target.Item.IsEmpty ? button + ": Place on counter" : "Counter occupied";
        }
    }
}
