#if UNITY_EDITOR
using System;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Checks interchangeable combinations, plate identity and rejected ingredient races without running a match.
public static class RestaurantBurgerValidation
{
    [MenuItem("Tools/Kucharze/Restaurant/Validate Burger Assembly")]
    public static void CheckRules()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
        var recipe = AssetDatabase.LoadAssetAtPath<RestaurantAssemblyDefinition>(RestaurantInteractionSetup.Root + "/Definitions/BurgerAssembly.asset");
        Require(catalog != null && recipe != null, "Prepare burger assets first.");
        for (int id = 4; id <= 11; id++) Require(catalog.Find(id) != null && catalog.Find(id).VisualPrefab != null, "Missing burger stage " + id);
        var plate = new RestaurantItem(100, catalog.Find(5)); var bun = new RestaurantItem(101, catalog.Find(4));
        Require(RestaurantAssemblyRules.TryAssemble(recipe, plate, bun, out var plated) && plated.Identifier == 100 && plated.Definition == catalog.Find(6), "Plate + bun failed.");
        Require(RestaurantAssemblyRules.TryAssemble(recipe, plated, new RestaurantItem(102, catalog.Find(2)), out var burger)
            && burger.Identifier == 100 && burger.Definition == catalog.Find(7) && burger.HeatingSeconds == 0, "Plated bun + cooked meat failed.");
        foreach (int id in new[] { 1, 3, 4, 5, 6, 7 })
            Require(!RestaurantAssemblyRules.TryAssemble(recipe, plated, new RestaurantItem((ulong)(200 + id), catalog.Find(id)), out _), "Wrong food completed a burger.");
        Require(RestaurantAssemblyRules.TryAssemble(recipe, plate, new RestaurantItem(103, catalog.Find(2)), out var platedMeat)
            && platedMeat.Definition == catalog.Find(8), "Plate + meat failed.");
        Require(RestaurantAssemblyRules.TryAssemble(recipe, bun, new RestaurantItem(104, catalog.Find(2)), out var unplated)
            && unplated.Definition == catalog.Find(9), "Bun + meat failed.");
        foreach (var order in new[] { new[] { 2, 4, 5 }, new[] { 2, 5, 4 }, new[] { 4, 2, 5 }, new[] { 4, 5, 2 }, new[] { 5, 2, 4 }, new[] { 5, 4, 2 } })
        {
            for (int orientation = 0; orientation < 4; orientation++)
            {
                var first = new RestaurantItem((ulong)(200 + order[0]), catalog.Find(order[0]));
                var second = new RestaurantItem((ulong)(200 + order[1]), catalog.Find(order[1]));
                var third = new RestaurantItem((ulong)(200 + order[2]), catalog.Find(order[2]));
                bool reverseFirst = (orientation & 1) != 0, reverseSecond = (orientation & 2) != 0;
                Require(RestaurantAssemblyRules.TryAssemble(recipe, reverseFirst ? second : first, reverseFirst ? first : second, out var partial), "A first-pair orientation failed.");
                Require(RestaurantAssemblyRules.TryAssemble(recipe, reverseSecond ? third : partial, reverseSecond ? partial : third, out var completed)
                    && completed.Definition == catalog.Find(7) && completed.Identifier == 205, "A permutation lost the complete burger or plate identity.");
            }
        }
        foreach (int bad in new[] { 1, 3 })
            for (int id = 1; id <= 11; id++)
            {
                var invalid = new RestaurantItem(500, catalog.Find(bad)); var target = new RestaurantItem(600, catalog.Find(id));
                if (id == 5)
                {
                    int expected = bad == 1 ? 10 : 11;
                    Require(RestaurantAssemblyRules.TryAssemble(recipe, invalid, target, out var first) && first.Definition == catalog.Find(expected) && first.Identifier == target.Identifier
                        && RestaurantAssemblyRules.TryAssemble(recipe, target, invalid, out var second) && second.Definition == catalog.Find(expected) && second.Identifier == target.Identifier,
                        "Raw/burnt meat did not plate in both directions.");
                }
                else Require(!RestaurantAssemblyRules.TryAssemble(recipe, invalid, target, out _) && !RestaurantAssemblyRules.TryAssemble(recipe, target, invalid, out _), "Raw/burnt meat combined with a non-plate item.");
            }
        foreach (int terminal in new[] { 10, 11 })
            for (int id = 1; id <= 11; id++)
                Require(!RestaurantAssemblyRules.TryAssemble(recipe, new RestaurantItem(700, catalog.Find(terminal)), new RestaurantItem(701, catalog.Find(id)), out _), "Unsafe plated meat accepted another component.");
        Require(!RestaurantAssemblyRules.TryAssemble(recipe, default, bun, out _) && !RestaurantAssemblyRules.TryAssemble(recipe, plate, default, out _)
            && !RestaurantAssemblyRules.TryAssemble(null, plate, bun, out _) && !RestaurantAssemblyRules.TryAssemble(recipe, plate, new RestaurantItem(100, catalog.Find(4)), out _), "Invalid or duplicated input assembled.");
        var root = new GameObject("Temporary burger rule checks"); root.transform.position = new Vector3(1500, 0, 1500);
        try
        {
            var first = Actor(root, "First", catalog, -0.3f); var second = Actor(root, "Second", catalog, 0.3f);
            var plates = Station(root, "Plates", catalog, RestaurantStationKind.IngredientSupply, catalog.Find(5));
            var buns = Station(root, "Buns", catalog, RestaurantStationKind.IngredientSupply, catalog.Find(4));
            var meat = Station(root, "Cooked meat fixture", catalog, RestaurantStationKind.IngredientSupply, catalog.Find(2));
            var counter = Station(root, "Assembly counter", catalog, RestaurantStationKind.Counter);
            var assembly = counter.gameObject.AddComponent<RestaurantAssemblyCounter>(); var data = new SerializedObject(assembly);
            var recipes = data.FindProperty("recipes"); recipes.arraySize = 1; recipes.GetArrayElementAtIndex(0).objectReferenceValue = recipe; data.ApplyModifiedPropertiesWithoutUndo();
            Require(RestaurantInteractionRules.TryInteract(first, plates), "Could not take clean plate."); ulong identity = first.Item.Identifier;
            Require(RestaurantInteractionRules.TryInteract(first, counter) && counter.Item.Identifier == identity, "Could not put plate on counter.");
            Require(RestaurantInteractionRules.TryInteract(first, buns) && RestaurantInteractionRules.TryInteract(second, buns), "Could not take independent buns.");
            var incompleteCatalog = ScriptableObject.CreateInstance<RestaurantItemCatalog>();
            try
            {
                var incomplete = new SerializedObject(incompleteCatalog); var allowed = incomplete.FindProperty("ingredients"); allowed.arraySize = 5;
                for (int index = 0; index < 5; index++) allowed.GetArrayElementAtIndex(index).objectReferenceValue = catalog.Find(index + 1);
                incomplete.ApplyModifiedPropertiesWithoutUndo();
                RestaurantInteractionSetup.SetReference(counter, "catalog", incompleteCatalog);
                Require(!RestaurantInteractionRules.TryInteract(first, counter) && first.Item.Definition == catalog.Find(4)
                    && counter.Item.Definition == catalog.Find(5), "Unregistered recipe output consumed food.");
                RestaurantInteractionSetup.SetReference(counter, "catalog", null);
                Require(!RestaurantInteractionRules.TryInteract(first, counter), "Missing catalog allowed assembly.");
            }
            finally { RestaurantInteractionSetup.SetReference(counter, "catalog", catalog); UnityEngine.Object.DestroyImmediate(incompleteCatalog); }
            assembly.enabled = false;
            Require(!RestaurantInteractionRules.TryInteract(first, counter), "Disabled assembly accepted an ingredient."); assembly.enabled = true;
            bool atomic = true;
            Action observe = () => { if (!first.Item.IsEmpty || counter.Item.Definition != catalog.Find(6)) atomic = false; };
            first.ItemChanged += observe; counter.ItemChanged += observe;
            Require(RestaurantInteractionRules.TryInteract(first, counter), "Adding bun failed.");
            first.ItemChanged -= observe; counter.ItemChanged -= observe;
            Require(atomic && first.Item.IsEmpty && counter.Item.Identifier == identity, "Assembly exposed a partial ownership update.");
            ulong secondBun = second.Item.Identifier;
            Require(!RestaurantInteractionRules.TryInteract(second, counter) && second.Item.Identifier == secondBun, "A second bun was consumed after the first won.");
            Require(RestaurantInteractionRules.TryInteract(second, buns), "Could not return rejected bun.");
            Require(RestaurantInteractionRules.TryInteract(first, meat) && RestaurantInteractionRules.TryInteract(second, meat), "Could not prepare cooked ingredient race.");
            Require(RestaurantInteractionRules.TryInteract(first, counter) && counter.Item.Definition == catalog.Find(7), "Burger did not complete.");
            ulong secondMeat = second.Item.Identifier;
            Require(!RestaurantInteractionRules.TryInteract(second, counter) && second.Item.Identifier == secondMeat && counter.Item.Identifier == identity, "A second meat addition duplicated the burger or consumed its loser.");
            Require(RestaurantInteractionRules.TryInteract(first, counter) && first.Item.Identifier == identity, "Could not carry the finished plate.");
            var otherCounter = Station(root, "Ordinary counter", catalog, RestaurantStationKind.Counter);
            Require(RestaurantInteractionRules.TryInteract(first, otherCounter) && RestaurantInteractionRules.TryInteract(first, otherCounter)
                && first.Item.Definition == catalog.Find(7), "Finished burger did not survive normal transfers.");
            var trash = Station(root, "Trash", catalog, RestaurantStationKind.Trash);
            Require(RestaurantInteractionRules.TryInteract(first, trash) && first.Item.IsEmpty, "Could not discard assembled food.");
            var profile = AssetDatabase.LoadAssetAtPath<RestaurantCookingDefinition>(RestaurantInteractionSetup.Root + "/Definitions/MeatCooking.asset");
            for (int id = 4; id <= 11; id++) Require(!profile.Supports(new RestaurantItem((ulong)(400 + id), catalog.Find(id))), "Stove heated an assembled item.");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log("PASS: all ingredient orders/orientations, plate identity, raw/burnt limited to empty plates, terminal plated unsafe meat, duplicate rejection, atomic inventory and competing additions.");
    }
    private static RestaurantCarrier Actor(GameObject root, string name, RestaurantItemCatalog catalog, float offset)
    {
        var obj = new GameObject(name); obj.transform.SetParent(root.transform, false); obj.transform.localPosition = new Vector3(offset, 1.08f, 0);
        var actor = obj.AddComponent<RestaurantCarrier>(); RestaurantInteractionSetup.SetReference(actor, "catalog", catalog); return actor;
    }
    private static RestaurantStation Station(GameObject root, string name, RestaurantItemCatalog catalog, RestaurantStationKind kind, RestaurantItemDefinition supply = null)
    {
        var obj = new GameObject(name); obj.transform.SetParent(root.transform, false); obj.transform.localPosition = new Vector3(0, 0, 1.8f);
        var station = obj.AddComponent<RestaurantStation>(); var data = new SerializedObject(station);
        data.FindProperty("kind").enumValueIndex = (int)kind; data.FindProperty("catalog").objectReferenceValue = catalog;
        data.FindProperty("suppliedIngredient").objectReferenceValue = supply; data.ApplyModifiedPropertiesWithoutUndo(); return station;
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
