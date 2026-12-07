#if UNITY_EDITOR
using System;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Checks ingredient exclusions, reversible assembly, plate identity and exact pizza timings.
public static class RestaurantPizzaRecipeValidation
{
    public static void Check()
    {
        string root = RestaurantPizzaSetup.Root + "/Definitions/";
        var catalog = AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
        var recipe = AssetDatabase.LoadAssetAtPath<RestaurantAssemblyDefinition>(root + "PizzaAssembly.asset");
        int[,] pairs = { {16,18,21}, {22,20,25}, {5,26,28}, {5,27,29}, {26,31,32}, {28,31,35}, {5,32,35}, {5,33,34} };
        for (int first = 1; first <= 35; first++)
        for (int second = 1; second <= 35; second++)
        {
            int expected = 0; bool reversed = false;
            for (int index = 0; index < pairs.GetLength(0); index++)
                if (pairs[index,0] == first && pairs[index,1] == second || pairs[index,1] == first && pairs[index,0] == second)
                { expected = pairs[index,2]; reversed = pairs[index,0] != first; break; }
            bool accepted = RestaurantAssemblyRules.TryAssemble(recipe, new RestaurantItem(100, catalog.Find(first)), new RestaurantItem(200, catalog.Find(second)), out var output);
            Require(accepted == (expected != 0), "Unexpected pizza combination: " + first + "/" + second);
            if (accepted) Require(output.Definition.Identifier == expected && output.Identifier == (reversed ? 200ul : 100ul), "Assembly result or base identity changed.");
        }
        string[] names = { "DoughRolling", "TomatoCrushing", "CheeseCutting", "TomatoSpreading", "ChocolateShaking", "ChocolateSpreading", "ChocolateFinishing" };
        int[] inputs = { 15,17,19,21,30,32,26 }, outputs = {16,18,20,22,31,33,33};
        float[] times = {1,1,1.5f,0.5f,0.5f,0.5f,1};
        for (int index = 0; index < names.Length; index++)
        {
            var profile = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(root + names[index] + ".asset");
            Require(Mathf.Approximately(profile.Duration, times[index]), "Wrong preparation time: " + names[index]);
            for (int id = 1; id <= 35; id++)
            {
                int expected = id == inputs[index] ? outputs[index] : index == 3 && id == 24 ? 25 : index == 5 && id == 35 ? 34 : index == 6 && id == 28 ? 34 : 0;
                bool accepted = profile.TryGetResult(new RestaurantItem(300, catalog.Find(id)), catalog, out var output);
                Require(accepted == (expected != 0) && (!accepted || output.Identifier == expected), "Wrong work input: " + names[index] + "/" + id);
            }
        }
        var baking = AssetDatabase.LoadAssetAtPath<RestaurantCookingDefinition>(root + "PizzaBaking.asset");
        Require(baking.CookSeconds == 4 && baking.BurnSeconds == 1.5f, "Wrong baking times.");
        var raw = new RestaurantItem(400, catalog.Find(25));
        Require(RestaurantCookingRules.Advance(baking, raw, 3.99f).Definition.Identifier == 25, "Pizza baked early.");
        Require(RestaurantCookingRules.Advance(baking, raw, 4).Definition.Identifier == 26, "Pizza is not ready at four seconds.");
        Require(RestaurantCookingRules.Advance(baking, raw, 5.5f).Definition.Identifier == 27, "Pizza did not burn at 5.5 seconds.");
        for (int id = 15; id <= 35; id++) Require(baking.Supports(new RestaurantItem(400, catalog.Find(id))) == (id >= 25 && id <= 27), "Oven heats an unsupported item.");
        var dining = AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(root + "PizzaDining.asset");
        Require(dining.CustomerCount == 5 && dining.Dish(0) == catalog.Find(28) && dining.Dish(1) == catalog.Find(34), "Pizza guest menu is wrong.");
        Debug.Log("PASS: exhaustive pizza combinations/exclusions, reversible base identity, preparation profiles/variants, baking thresholds and two-dish guest menu.");
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
