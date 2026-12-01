#if UNITY_EDITOR
using System;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Checks exact heating boundaries and identity without waiting for real-time animation.
public static class RestaurantCookingValidation
{
    [MenuItem("Tools/Kucharze/Restaurant/Validate Cooking Rules")]
    public static void CheckRules()
    {
        var profile = AssetDatabase.LoadAssetAtPath<RestaurantCookingDefinition>(RestaurantInteractionSetup.Root + "/Definitions/MeatCooking.asset");
        Require(profile != null && profile.IsValid && profile.CookSeconds == 2 && profile.BurnSeconds == 3, "Expected the example's 2s/3s meat profile.");
        var raw = new RestaurantItem(123, profile.Raw);
        var almost = RestaurantCookingRules.Advance(profile, raw, 1.99f);
        Require(almost.Definition == profile.Raw && almost.Identifier == 123, "Meat cooked too soon or changed identity.");
        var ready = RestaurantCookingRules.Advance(profile, raw, 2);
        Require(ready.Definition == profile.Cooked && ready.HeatingSeconds == 2, "Meat was not ready at exactly 2 seconds.");
        var warning = RestaurantCookingRules.Advance(profile, ready, 2.99f);
        var resetReady = new RestaurantItem(ready.Identifier, ready.Definition);
        Require(RestaurantCookingRules.Advance(profile, resetReady, 2.99f).Definition == profile.Cooked
            && RestaurantCookingRules.Advance(profile, resetReady, 3).Definition == profile.Burnt,
            "Reset cooked meat did not receive exactly three fresh seconds before burning.");
        Require(warning.Definition == profile.Cooked, "Meat burned before 3 extra seconds.");
        var burnt = RestaurantCookingRules.Advance(profile, ready, 3);
        Require(burnt.Definition == profile.Burnt && burnt.Identifier == 123 && burnt.HeatingSeconds == 5, "Meat did not burn at exactly 5 seconds.");
        Require(RestaurantCookingRules.Advance(profile, raw, 10).Definition == profile.Burnt, "A long frame skipped the burn stage.");
        Require(RestaurantCookingRules.Advance(profile, burnt, 10).HeatingSeconds == 5, "Burnt food kept advancing.");
        foreach (float invalid in new[] { -1f, 0, float.NaN, float.PositiveInfinity })
            Require(RestaurantCookingRules.Advance(profile, almost, invalid).HeatingSeconds == almost.HeatingSeconds, "Invalid elapsed time changed food.");
        Require(RestaurantCookingRules.Advance(profile, default, 3).IsEmpty, "An empty slot produced food.");
        Require(RestaurantCookingRules.Advance(null, raw, 3).Definition == profile.Raw, "An invalid profile changed food.");
        foreach (int rate in new[] { 30, 60, 120 })
        {
            var item = raw;
            for (int step = 0; step < 6 * rate; step++) item = RestaurantCookingRules.Advance(profile, item, 1f / rate);
            Require(item.Definition == profile.Burnt && item.Identifier == raw.Identifier, "Heating differed across step rates.");
        }
        var other = ScriptableObject.CreateInstance<RestaurantItemDefinition>();
        try { Require(!profile.Supports(new RestaurantItem(99, other)), "The stove accepted an unrelated ingredient."); }
        finally { UnityEngine.Object.DestroyImmediate(other); }
#if KUCHARZE_ONLINE
        var catalog = AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
        var packet = new RestaurantItemNetworkState(warning, 7);
        var restored = packet.Resolve(catalog);
        Require(restored.Identifier == warning.Identifier && restored.Definition == warning.Definition && restored.HeatingSeconds == warning.HeatingSeconds,
            "The network slot dropped cooking state.");
#endif
        Debug.Log("PASS: cooking 2s/3s boundaries, identity, partial progress, invalid time/profile/ingredient, long frames, 30/60/120 steps and network state roundtrip.");
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
