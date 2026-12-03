namespace ModularMovement
{
    // Builds the next item while retaining the configured base identity on either side of the transfer.
    public static class RestaurantAssemblyRules
    {
        public static bool TryAssemble(RestaurantAssemblyDefinition recipe, RestaurantItem baseItem, RestaurantItem ingredient, out RestaurantItem result)
        {
            result = default;
            if (recipe == null || baseItem.IsEmpty || ingredient.IsEmpty || baseItem.Identifier == ingredient.Identifier
                || !recipe.TryFindResult(baseItem.Definition, ingredient.Definition, out var definition, out bool reversed)) return false;
            result = new RestaurantItem(reversed ? ingredient.Identifier : baseItem.Identifier, definition);
            return true;
        }
    }
}
