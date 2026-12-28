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
        [SerializeField] private Button pickupButton;
        [SerializeField] private RestaurantInteractionController localController;
        private float nextSearch;
        private RestaurantInteractionTouchButton touch;
        private RestaurantInteractionTouchButton pickupTouch;
        private DashButtonCooldown dashCooldown;
        private void OnEnable()
        {
            if (interactButton == null) return;
            touch = interactButton.GetComponent<RestaurantInteractionTouchButton>();
            if (touch == null) touch = interactButton.gameObject.AddComponent<RestaurantInteractionTouchButton>();
            if (pickupButton != null) pickupTouch = pickupButton.GetComponent<RestaurantInteractionTouchButton>();
            dashCooldown = GetComponentInChildren<DashButtonCooldown>(true);
        }
        private void OnDisable() { if (touch != null) touch.Bind(null); if (pickupTouch != null) pickupTouch.Bind(null); }
        private void Update()
        {
            // A temporary menu/focus block must not hand this HUD to another local test player.
            if (localController == null && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 0.25f;
                localController = null;
                foreach (RestaurantInteractionController candidate in FindObjectsByType<RestaurantInteractionController>())
                    if (candidate.CanRequest) { localController = candidate; break; }
            }
            RestaurantStation target = localController != null && localController.CanRequest ? localController.Target : null;
            if (touch != null) touch.Bind(localController);
            if (pickupTouch != null) pickupTouch.Bind(localController);
            if (dashCooldown != null) dashCooldown.Bind(localController != null ? localController.GetComponent<PlayerDash>() : null);
            if (pickupButton != null) pickupButton.interactable = target != null
                && RestaurantInteractionRules.CanInteract(localController.GetComponent<RestaurantCarrier>(), target);
            if (interactButton != null) interactButton.interactable = target != null && localController.TargetAllowsWork
                && (target.TryGetComponent(out RestaurantDiningTable orderTable) && orderTable.CanTakeOrder
                || target.TryGetComponent(out RestaurantPreparationStation availableWork) && availableWork.CanPrepare
                && availableWork.CanWorkWith(localController.GetComponent<RestaurantCarrier>()));
            if (prompt == null) return;
            if (target == null) { prompt.text = "Approach a station"; return; }
            bool handsEmpty = localController.GetComponent<RestaurantCarrier>().Item.IsEmpty;
            var input = localController.GetComponent<RestaurantInteractionInput>();
            string button = input != null ? input.ButtonHint : "E";
            string workButton = input != null ? input.WorkButtonHint : "F";
            if (!localController.TargetAllowsWork)
            {
                prompt.text = target.Item.IsEmpty ? "Approach a station"
                    : target.TryGetComponent(out RestaurantPreparationStation workAcrossWall) && workAcrossWall.IsWorking
                        ? "Item is being prepared" : button + ": Pick up " + target.Item.Definition.DisplayName;
                return;
            }
            if (target.TryGetComponent(out RestaurantPreparationStation preparation)
                && (target.Kind == RestaurantStationKind.Preparation || preparation.CanPrepare || preparation.IsWorking))
            {
                if (!preparation.IsWorking && target.TryGetComponent(out RestaurantPreparationSupply timedSupply)
                    && timedSupply.isActiveAndEnabled && preparation.CanPrepare)
                {
                    var carrier = localController.GetComponent<RestaurantCarrier>();
                    prompt.text = !timedSupply.CanReceive(carrier) ? "This item cannot receive another portion — free your hands"
                        : "Hold " + workButton + ": " + preparation.Preparation.ActionLabel + " (" + preparation.Preparation.Duration.ToString("0.#") + "s)"
                            + (handsEmpty ? " into hands" : " onto " + carrier.Item.Definition.DisplayName);
                    return;
                }
                if (target.Kind != RestaurantStationKind.DiningTable && !preparation.IsWorking && !handsEmpty && !target.Item.IsEmpty
                    && target.TryGetComponent(out RestaurantAssemblyCounter matchaAssembly)
                    && matchaAssembly.TryGetResult(target.Item, localController.GetComponent<RestaurantCarrier>().Item, out var matchaResult))
                { prompt.text = button + ": Assemble " + matchaResult.Definition.DisplayName + " on " + (preparation != null ? preparation.StationLabel : "station"); return; }
                string stationName = preparation != null ? preparation.StationLabel : "Preparation station";
                string action = preparation != null && preparation.Preparation != null ? preparation.Preparation.ActionLabel : "Prepare";
                prompt.text = preparation != null && preparation.IsWorking ? action + " " + Mathf.RoundToInt(preparation.Progress * 100) + "% — keep holding"
                    : !handsEmpty ? target.Item.IsEmpty && preparation != null && preparation.CanAccept(localController.GetComponent<RestaurantCarrier>().Item)
                        ? button + ": Place on " + stationName : stationName + " occupied or item not accepted"
                    : target.Item.IsEmpty ? stationName + " — place an item"
                    : preparation != null && preparation.CanPrepare ? "Hold " + workButton + ": " + action + " (" + preparation.Preparation.Duration.ToString("0.#") + "s)"
                        + (target.TryGetComponent<RestaurantPreparationSupply>(out _) ? "" : " · " + button + ": Pick up")
                    : button + ": Take " + target.Item.Definition.DisplayName;
                return;
            }
            if (target.TryGetComponent(out RestaurantDiningTable table))
            {
                prompt.text = table.Phase == RestaurantDiningPhase.Eating ? "Guest is eating"
                    : !target.Item.IsEmpty ? handsEmpty ? button + ": Pick up " + target.Item.Definition.DisplayName : "Table occupied — free your hands"
                    : !handsEmpty ? button + ": Place on table"
                    : table.Phase == RestaurantDiningPhase.Waiting ? "Guest wants " + table.RequestedDish.DisplayName + " on a plate" : "Table is empty";
                return;
            }
            if (target.TryGetComponent(out RestaurantPlateRack rack) && rack.Pool != null)
            {
                var held = localController.GetComponent<RestaurantCarrier>().Item;
                prompt.text = handsEmpty ? rack.Pool.RecoveryCount > 0 ? button + ": Collect dirty return"
                        : rack.Pool.AvailableCount > 0 ? button + ": Take plate" : "No clean plates — wash used plates"
                    : held.Definition == rack.Pool.CleanPlate ? button + ": Return clean plate"
                    : held.Definition == rack.Pool.DirtyPlate ? "Wash this plate at the sink first"
                    : rack.Pool.AvailableCount > 0 && rack.Pool.RecoveryCount == 0 && target.TryGetComponent(out RestaurantAssemblyCounter plateAssembly)
                        && plateAssembly.TryGetSupplyPreview(held, out _) ? button + ": Add a plate" : "Return only empty clean plates here";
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
