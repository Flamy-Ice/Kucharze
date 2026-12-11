#if UNITY_EDITOR
using System;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Adds cooking definitions and an interactive variant of the existing stove without editing its original prefab.
public static class RestaurantCookingSetup
{
    public static RestaurantObjectDefinition PrepareAssets(RestaurantItemCatalog catalog)
    {
        RestaurantItemDefinition cooked = Ingredient("CookedMeat", "Cooked Meat", 2, new Color(0.35f, 0.14f, 0.045f));
        RestaurantItemDefinition burnt = Ingredient("BurntMeat", "Burnt Meat", 3, new Color(0.035f, 0.025f, 0.02f));
        var settings = new SerializedObject(catalog);
        var list = settings.FindProperty("ingredients");
        foreach (var ingredient in new[] { cooked, burnt })
        {
            RestaurantItemDefinition existing = catalog.Find(ingredient.Identifier);
            if (existing != null && existing != ingredient) throw new InvalidOperationException("Cooking ingredient identifier is already in use: " + ingredient.Identifier);
            if (existing != null) continue;
            list.InsertArrayElementAtIndex(list.arraySize);
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = ingredient;
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        string root = RestaurantInteractionSetup.Root;
        var profile = RestaurantInteractionSetup.Asset<RestaurantCookingDefinition>(root + "/Definitions/MeatCooking.asset");
        RestaurantInteractionSetup.SetReference(profile, "raw", catalog.Find(1));
        RestaurantInteractionSetup.SetReference(profile, "cooked", cooked);
        RestaurantInteractionSetup.SetReference(profile, "burnt", burnt);
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "CookingStove");
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.LevelBuildingPrefabs, "Stove")));
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = "CookingStove";
            var station = instance.AddComponent<RestaurantStation>();
            RestaurantInteractionSetup.SetReference(station, "catalog", catalog);
            settings = new SerializedObject(station); settings.FindProperty("kind").enumValueIndex = (int)RestaurantStationKind.Stove; settings.ApplyModifiedPropertiesWithoutUndo();
            RestaurantInteractionSetup.SetReference(instance.AddComponent<RestaurantStove>(), "cooking", profile);
            instance.AddComponent<RestaurantItemView>(); instance.AddComponent<RestaurantCookingView>();
            prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            UnityEngine.Object.DestroyImmediate(instance);
        }
        var definition = RestaurantInteractionSetup.Asset<RestaurantObjectDefinition>(root + "/Definitions/CookingStove.asset");
        RestaurantInteractionSetup.SetReference(definition, "prefab", prefab);
        return definition;
    }

    public static bool UpgradeTiles(RestaurantGrid grid, RestaurantObjectDefinition stove)
    {
        var original = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(ProjectAssetPaths.LevelBuildingAssets + "/Definitions/Stove.asset");
        bool changed = false;
        foreach (RestaurantTile tile in RestaurantLevelAuthoring.Tiles(grid))
            if (tile.Equipment == original && stove != null)
            { RestaurantInteractionSetup.SetReference(tile, "equipment", stove); changed = true; }
        return changed;
    }

    private static RestaurantItemDefinition Ingredient(string name, string label, int id, Color color)
    {
        string root = RestaurantInteractionSetup.Root;
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, name);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "RawMeat")));
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            instance.name = label;
            Material material = RestaurantInteractionSetup.Material(name, color);
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
            prefab = PrefabUtility.SaveAsPrefabAsset(instance, path); UnityEngine.Object.DestroyImmediate(instance);
        }
        var definition = RestaurantInteractionSetup.Asset<RestaurantItemDefinition>(root + "/Definitions/" + name + ".asset");
        var settings = new SerializedObject(definition); settings.FindProperty("identifier").intValue = id;
        settings.FindProperty("displayName").stringValue = label; settings.FindProperty("visualPrefab").objectReferenceValue = prefab;
        settings.ApplyModifiedPropertiesWithoutUndo(); return definition;
    }
}
#endif
