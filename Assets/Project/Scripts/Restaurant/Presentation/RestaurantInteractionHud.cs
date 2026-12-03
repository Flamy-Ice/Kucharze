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
        private RestaurantInteractionTouchButton touch;
        private void OnEnable()
        {
            if (interactButton == null) return;
            touch = interactButton.GetComponent<RestaurantInteractionTouchButton>();
            if (touch == null) touch = interactButton.gameObject.AddComponent<RestaurantInteractionTouchButton>();
        }
        private void OnDisable() { if (touch != null) touch.Bind(null); }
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
            if (touch != null) touch.Bind(localController);
            if (interactButton != null) interactButton.interactable = target != null;
            if (prompt == null) return;
            if (target == null) { prompt.text = "Approach a station"; return; }
            bool handsEmpty = localController.GetComponent<RestaurantCarrier>().Item.IsEmpty;
            string button = localController.GetComponent<RestaurantInteractionInput>()?.ButtonHint ?? "E / A";
            if (target.Kind == RestaurantStationKind.Preparation)
            {
                var preparation = target.GetComponent<RestaurantPreparationStation>();
                if ((preparation == null || !preparation.IsWorking) && !handsEmpty && !target.Item.IsEmpty
                    && target.TryGetComponent(out RestaurantAssemblyCounter matchaAssembly)
                    && matchaAssembly.TryGetResult(target.Item, localController.GetComponent<RestaurantCarrier>().Item, out var matchaResult))
                { prompt.text = button + ": Assemble " + matchaResult.Definition.DisplayName + " on matcha station"; return; }
                prompt.text = preparation != null && preparation.IsWorking ? "Pouring matcha " + Mathf.RoundToInt(preparation.Progress * 100) + "% — keep holding"
                    : !handsEmpty ? target.Item.IsEmpty && preparation != null && preparation.CanAccept(localController.GetComponent<RestaurantCarrier>().Item)
                        ? button + ": Place on matcha station" : "Matcha station occupied"
                    : target.Item.IsEmpty ? "Matcha station — bring a burger"
                    : preparation != null && preparation.CanPrepare ? "Hold " + button + ": Pour matcha (" + preparation.Preparation.Duration.ToString("0.#") + "s) · Tap: Pick up"
                    : button + ": Take " + target.Item.Definition.DisplayName;
                return;
            }
            if (target.Kind == RestaurantStationKind.Trash)
            { prompt.text = handsEmpty ? "Nothing to discard" : button + ": Discard food"; return; }
            if (target.Kind == RestaurantStationKind.Stove)
            {
                var held = localController.GetComponent<RestaurantCarrier>().Item;
                if (!held.IsEmpty && !target.Item.IsEmpty && target.TryGetComponent(out RestaurantAssemblyCounter stoveAssembly)
                    && stoveAssembly.TryGetResult(target.Item, held, out var stoveResult))
                { prompt.text = button + ": Place " + stoveResult.Definition.DisplayName + " on stove"; return; }
                prompt.text = handsEmpty ? target.Item.IsEmpty ? "Stove is empty" : button + ": Take " + target.Item.Definition.DisplayName
                    : !target.Item.IsEmpty ? "Stove occupied" : target.TryGetComponent(out RestaurantStove stove) && stove.CanAccept(held)
                        ? button + ": Place on stove" : "Stove unavailable";
                return;
            }
            if (target.Kind == RestaurantStationKind.IngredientSupply)
            {
                var held = localController.GetComponent<RestaurantCarrier>().Item;
                if (!held.IsEmpty && held.Definition != target.SuppliedIngredient && target.TryGetComponent(out RestaurantAssemblyCounter supplyAssembly)
                    && supplyAssembly.TryGetSupplyPreview(held, out var suppliedResult))
                { prompt.text = button + ": Assemble " + suppliedResult.DisplayName + " in hands"; return; }
                prompt.text = target.SuppliedIngredient == null ? "Supply unavailable" : handsEmpty ? button + ": Take " + target.SuppliedIngredient.DisplayName
                    : localController.GetComponent<RestaurantCarrier>().Item.Definition == target.SuppliedIngredient ? button + ": Return to supply" : "This item belongs elsewhere";
                return;
            }
            if (!handsEmpty && !target.Item.IsEmpty && target.TryGetComponent(out RestaurantAssemblyCounter assembly)
                && assembly.TryGetResult(target.Item, localController.GetComponent<RestaurantCarrier>().Item, out var result))
            { prompt.text = button + ": Assemble " + result.Definition.DisplayName; return; }
            prompt.text = handsEmpty ? (target.Item.IsEmpty ? "Counter is empty" : button + ": Pick up " + target.Item.Definition.DisplayName)
                : target.Item.IsEmpty ? button + ": Place on counter" : "This ingredient cannot be added here";
        }
    }
}
