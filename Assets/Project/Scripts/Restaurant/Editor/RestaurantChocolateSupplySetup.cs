#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Reuses the existing portable chocolate stages and adds their data to ordinary work surfaces.
public static class RestaurantChocolateSupplySetup
{
    private const string Pizza = "Assets/Project/Gameplay/Restaurant/Pizza/Definitions";
    private const string Kebab = "Assets/Project/Gameplay/Restaurant/Kebab/Definitions";
    public static void ApplyBatch()
    {
        EditorSceneManager.OpenScene(ProjectAssetPaths.PizzaExampleScene);
        var catalog = Load<RestaurantItemCatalog>(ProjectAssetPaths.RestaurantAssets + "/Definitions/IngredientCatalog.asset");
        string pendingPath = Kebab + "/ChocolateKebabPending.asset";
        var pending = AssetDatabase.LoadAssetAtPath<RestaurantItemDefinition>(pendingPath);
        if (pending == null)
        {
            if (catalog.Find(55) != null) throw new InvalidOperationException("Item 55 is already assigned; preserve the existing definition.");
            pending = ScriptableObject.CreateInstance<RestaurantItemDefinition>();
            var data = new SerializedObject(pending); data.FindProperty("identifier").intValue = 55;
            data.FindProperty("displayName").stringValue = "Tortilla with Chocolate to Pour";
            data.FindProperty("visualPrefab").objectReferenceValue = catalog.Find(42).VisualPrefab; data.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(pending, pendingPath);
        }
        var entries = new SerializedObject(catalog); var items = entries.FindProperty("ingredients");
        if (catalog.Find(pending.Identifier) == null) { int i = items.arraySize++; items.GetArrayElementAtIndex(i).objectReferenceValue = pending; entries.ApplyModifiedPropertiesWithoutUndo(); }
        var recipe = Load<RestaurantAssemblyDefinition>(Kebab + "/KebabAssembly.asset");
        var recipeData = new SerializedObject(recipe); recipeData.FindProperty("allowReversedInputs").boolValue = true;
        RestaurantBurgerSetup.EnsureStep(recipeData.FindProperty("steps"), catalog.Find(42), catalog.Find(31), pending); recipeData.ApplyModifiedPropertiesWithoutUndo();
        var pouring = Load<RestaurantPreparationDefinition>(Kebab + "/ChocolateSauce.asset");
        var pourData = new SerializedObject(pouring); pourData.FindProperty("input").objectReferenceValue = pending;
        pourData.FindProperty("duration").floatValue = .5f; pourData.FindProperty("actionLabel").stringValue = "Pour chocolate sauce"; pourData.ApplyModifiedPropertiesWithoutUndo();
        var shaking = Load<RestaurantPreparationDefinition>(Pizza + "/ChocolateShaking.asset");
        var pizzaPour = Load<RestaurantPreparationDefinition>(Pizza + "/ChocolateSpreading.asset");
        foreach (string folder in new[] { ProjectAssetPaths.PizzaPrefabs, ProjectAssetPaths.KebabPrefabs })
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", ProjectAssetPaths.PrefabFolders(folder)))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var station = root.GetComponent<RestaurantStation>();
                if (station == null || station.Kind == RestaurantStationKind.IngredientSupply || station.Kind == RestaurantStationKind.Trash
                    || root.GetComponent<RestaurantPreparationSupply>() != null || path.EndsWith("/ChocolateCounter.prefab", StringComparison.Ordinal)
                    || path.EndsWith("/KebabChocolateStation.prefab", StringComparison.Ordinal)) continue;
                var work = root.GetComponent<RestaurantPreparationStation>() ?? root.AddComponent<RestaurantPreparationStation>();
                var data = new SerializedObject(work); var extras = data.FindProperty("additionalPreparations");
                if (data.FindProperty("preparation").objectReferenceValue == null) data.FindProperty("preparation").objectReferenceValue = shaking;
                foreach (var profile in new[] { shaking, folder == ProjectAssetPaths.PizzaPrefabs ? pizzaPour : pouring })
                {
                    bool found = data.FindProperty("preparation").objectReferenceValue == profile;
                    for (int i = 0; i < extras.arraySize; i++) found |= extras.GetArrayElementAtIndex(i).objectReferenceValue == profile;
                    if (!found) { int i = extras.arraySize++; extras.GetArrayElementAtIndex(i).objectReferenceValue = profile; }
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                if (root.GetComponent<RestaurantPreparationView>() == null) root.AddComponent<RestaurantPreparationView>();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        UpdateTutorials(shaking, pizzaPour, pouring);
        AssetDatabase.SaveAssets();
        RestaurantDeliveredModelsSetup.ApplyBatch();
        RemoveUnusedMaterials();
        Debug.Log("PASS portable chocolate: toilet supplies item 30, preparation 30->31, pizza 32/35 and kebab 55 pouring, standalone delivered models.");
    }
    private static void UpdateTutorials(RestaurantPreparationDefinition shaking, RestaurantPreparationDefinition pizzaPour, RestaurantPreparationDefinition kebabPour)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:RestaurantRecipeTutorial", new[] { ProjectAssetPaths.RestaurantAssets }))
        {
            var tutorial = Load<RestaurantRecipeTutorial>(AssetDatabase.GUIDToAssetPath(guid));
            if (tutorial.Title != "Shitty Special" && tutorial.Title != "Sultan Princess") continue;
            var data = new SerializedObject(tutorial); var steps = data.FindProperty("steps");
            for (int i = 0; i < steps.arraySize; i++)
            {
                var step = steps.GetArrayElementAtIndex(i); string instruction = step.FindPropertyRelative("instruction").stringValue;
                var previous = step.FindPropertyRelative("preparation").objectReferenceValue;
                if (previous != Load<RestaurantPreparationDefinition>(Pizza + "/ChocolateFinishing.asset") && previous != kebabPour) continue;
                // Preserve recipe page count and artwork while replacing only the obsolete station instruction.
                step.FindPropertyRelative("instruction").stringValue = "Take chocolate from the toilet. Prepare it on a counter for " + shaking.Duration.ToString("0.#") + " s, then combine it with "
                    + (tutorial.Title == "Shitty Special" ? "a baked pizza (with or without a plate)" : "a tortilla filled with meat and salad")
                    + ". Pour the chocolate on the counter; " + (tutorial.Title == "Shitty Special" ? "serve on a clean plate." : "then roll the tortilla and use the magic cauldron.");
                step.FindPropertyRelative("preparation").objectReferenceValue = tutorial.Title == "Shitty Special" ? pizzaPour : kebabPour;
                break;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    private static void RemoveUnusedMaterials()
    {
        string[] names = { "Fridge", "FridgeDoor", "Handle", "FlourSack", "DiningTop" };
        var assets = AssetDatabase.FindAssets("t:Scene t:Prefab t:ScriptableObject t:Material t:AnimationClip t:AnimatorController", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => !p.EndsWith(".md", StringComparison.OrdinalIgnoreCase)).ToArray();
        var referenced = new System.Collections.Generic.HashSet<string>();
        foreach (string path in assets) foreach (string dependency in AssetDatabase.GetDependencies(path, false)) if (dependency != path) referenced.Add(dependency);
        foreach (string name in names)
        {
            string path = ProjectAssetPaths.RestaurantMaterials + "/" + name + ".mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) == null) continue;
            if (referenced.Contains(path)) { Debug.Log("KEEP referenced placeholder: " + path); continue; }
            if (!AssetDatabase.DeleteAsset(path)) throw new InvalidOperationException("Could not remove unused material: " + path);
            Debug.Log("REMOVED unreferenced placeholder material: " + path);
        }
    }
    private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset: " + path);
}
#endif
