using UnityEngine;

namespace ModularMovement
{
    // Restocks timed portions and delivers each completed portion into the worker's hands.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantStation), typeof(RestaurantPreparationStation))]
    [AddComponentMenu("Kucharze/Restaurant/Preparation Supply")]
    public sealed class RestaurantPreparationSupply : MonoBehaviour
    {
        private RestaurantStation station;
        private RestaurantPreparationStation work;
        public bool CanCollect => isActiveAndEnabled && work != null && work.Preparation != null
            && !station.Item.IsEmpty && station.Item.Definition == work.Preparation.Result && !work.IsWorking;
        private void Awake() { station = GetComponent<RestaurantStation>(); work = GetComponent<RestaurantPreparationStation>(); }
        public bool CanReceive(RestaurantCarrier carrier)
        {
            var profile = work != null ? work.Preparation : null;
            return isActiveAndEnabled && profile != null && !station.Item.IsEmpty
                && TryResolveDelivery(carrier, new RestaurantItem(station.Item.Identifier, profile.Result), out _);
        }
        private bool TryResolveDelivery(RestaurantCarrier carrier, RestaurantItem portion, out RestaurantItem delivered)
        {
            delivered = default;
            if (carrier == null || portion.IsEmpty || carrier.Catalog == null || carrier.Catalog.Find(portion.Definition.Identifier) != portion.Definition) return false;
            if (carrier.Item.IsEmpty) { delivered = portion; return true; }
            return station.TryGetComponent(out RestaurantAssemblyCounter assembly) && assembly.TryGetResult(portion, carrier.Item, out delivered);
        }
        internal bool TryDeliver(RestaurantCarrier carrier, RestaurantItem portion)
        {
            if (!isActiveAndEnabled || !station.HasAuthority || carrier == null || !carrier.HasAuthority
                || !TryResolveDelivery(carrier, portion, out var delivered)) return false;
            // The preparation station publishes both slots after it clears the worker state.
            station.SetItem(default); carrier.SetItem(delivered); return true;
        }
        private void Update()
        {
            if (!station.isActiveAndEnabled || !station.HasAuthority || !station.Item.IsEmpty || work.IsWorking) return;
            var profile = work.Preparation;
            if (profile == null || profile.Input == null || station.Catalog == null || station.Catalog.Find(profile.Input.Identifier) != profile.Input) return;
            station.SetItem(RestaurantInteractionRules.CreateItem(profile.Input)); station.NotifyChanged();
        }
    }
}
