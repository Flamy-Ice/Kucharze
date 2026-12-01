using UnityEngine;

namespace ModularMovement
{
    // Advances food through heating stages, keeping the same item identity across every stage.
    public static class RestaurantCookingRules
    {
        public static RestaurantItem Advance(RestaurantCookingDefinition definition, RestaurantItem item, float seconds)
        {
            if (definition == null || !definition.Supports(item) || item.Definition == definition.Burnt
                || seconds <= 0 || float.IsNaN(seconds) || float.IsInfinity(seconds)) return item;
            float elapsed = item.Definition == definition.Cooked ? Mathf.Max(definition.CookSeconds, item.HeatingSeconds) : item.HeatingSeconds;
            float total = definition.CookSeconds + definition.BurnSeconds;
            elapsed = Mathf.Min(total, elapsed + seconds);
            RestaurantItemDefinition result = elapsed >= total ? definition.Burnt : elapsed >= definition.CookSeconds ? definition.Cooked : definition.Raw;
            return new RestaurantItem(item.Identifier, result, elapsed);
        }
    }
}
