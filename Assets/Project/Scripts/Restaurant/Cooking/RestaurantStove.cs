using UnityEngine;

namespace ModularMovement
{
    // Heats the station's current item only while this peer owns restaurant simulation.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantStation))]
    [AddComponentMenu("Kucharze/Restaurant/Stove")]
    public sealed class RestaurantStove : MonoBehaviour
    {
        [SerializeField] private RestaurantCookingDefinition cooking;
        private RestaurantStation station;
        public RestaurantCookingDefinition Cooking => cooking;
        public bool CanAccept(RestaurantItem item) => isActiveAndEnabled && !item.IsEmpty;
        public bool CanHeat(RestaurantItem item) => isActiveAndEnabled && cooking != null && cooking.Supports(item);
        private void Awake() => station = GetComponent<RestaurantStation>();
        private void Update()
        {
            if (station == null || !station.isActiveAndEnabled || !station.HasAuthority || station.Kind != RestaurantStationKind.Stove || !CanHeat(station.Item)) return;
            RestaurantItem next = RestaurantCookingRules.Advance(cooking, station.Item, Time.deltaTime);
            if (next.Definition != station.Item.Definition || next.HeatingSeconds != station.Item.HeatingSeconds) station.ApplyCooking(next);
        }
    }
}
