using UnityEngine;

namespace ModularMovement
{
    // Gives every peer the same ingredient definition for a replicated identifier.
    [CreateAssetMenu(menuName = "Kucharze/Restaurant/Ingredient Catalog")]
    public sealed class RestaurantItemCatalog : ScriptableObject
    {
        [SerializeField] private RestaurantItemDefinition[] ingredients = System.Array.Empty<RestaurantItemDefinition>();
        public RestaurantItemDefinition Find(int identifier)
        {
            foreach (RestaurantItemDefinition ingredient in ingredients)
                if (ingredient != null && ingredient.Identifier == identifier) return ingredient;
            return null;
        }
    }
}
