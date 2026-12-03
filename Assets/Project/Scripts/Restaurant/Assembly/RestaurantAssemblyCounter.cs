using UnityEngine;

namespace ModularMovement
{
    // Selects recipes for a station; inventory changes remain in the shared interaction rules.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantStation))]
    [AddComponentMenu("Kucharze/Restaurant/Assembly Counter")]
    public sealed class RestaurantAssemblyCounter : MonoBehaviour
    {
        [SerializeField] private RestaurantAssemblyDefinition[] recipes = System.Array.Empty<RestaurantAssemblyDefinition>();
        public bool TryGetResult(RestaurantItem stored, RestaurantItem held, out RestaurantItem result)
        {
            result = default;
            if (!isActiveAndEnabled || recipes == null) return false;
            var station = GetComponent<RestaurantStation>();
            if (station == null || !station.isActiveAndEnabled || station.Catalog == null
                || station.Kind == RestaurantStationKind.Trash) return false;
            foreach (var recipe in recipes)
                if (RestaurantAssemblyRules.TryAssemble(recipe, stored, held, out result)
                    && station.Catalog.Find(result.Definition.Identifier) == result.Definition) return true;
            result = default;
            return false;
        }
        public bool TryGetSupplyPreview(RestaurantItem held, out RestaurantItemDefinition result)
        {
            result = null;
            var station = GetComponent<RestaurantStation>();
            if (station == null || station.Kind != RestaurantStationKind.IngredientSupply || station.SuppliedIngredient == null || held.IsEmpty) return false;
            // Preview needs a distinct temporary identity, but must never allocate real food.
            ulong previewId = held.Identifier == ulong.MaxValue ? ulong.MaxValue - 1 : ulong.MaxValue;
            if (!TryGetResult(new RestaurantItem(previewId, station.SuppliedIngredient), held, out var item)) return false;
            result = item.Definition;
            return true;
        }
    }
}
