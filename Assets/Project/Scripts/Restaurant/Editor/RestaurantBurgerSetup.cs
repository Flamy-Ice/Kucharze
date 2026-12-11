#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Creates the burger's interchangeable ingredient pairs, visible stages and reusable supplies.
public static class RestaurantBurgerSetup
{
    private static string Root => RestaurantInteractionSetup.Root;
    public static void PrepareAssets(RestaurantItemCatalog catalog)
    {
        var bun = Item("Bun", "Bun", 4, root => Bun(root, 0));
        var plate = Item("CleanPlate", "Clean Plate", 5, Plate);
        var platedBun = Item("BunOnPlate", "Bun on Plate", 6, root => { Plate(root); Bun(root, 0.06f); });
        var burger = Item("Burger", "Burger", 7, root =>
        {
            Plate(root);
            Shape(root, "Bottom bun", PrimitiveType.Cylinder, new Vector3(0, 0.1f, 0), new Vector3(0.69f, 0.04f, 0.69f), Bread());
            var meat = (GameObject)PrefabUtility.InstantiatePrefab(catalog.Find(2).VisualPrefab, root);
            meat.transform.localPosition = new Vector3(0, 0.19f, 0); meat.transform.localRotation = Quaternion.identity;
            meat.transform.localScale = new Vector3(1, 0.65f, 1.2f);
            Shape(root, "Top bun", PrimitiveType.Sphere, new Vector3(0, 0.31f, 0), new Vector3(0.74f, 0.24f, 0.74f), Bread());
        });
        var platedMeat = Item("MeatOnPlate", "Cooked Meat on Plate", 8, root =>
        {
            Plate(root);
            var meat = (GameObject)PrefabUtility.InstantiatePrefab(catalog.Find(2).VisualPrefab, root);
            meat.transform.localPosition = new Vector3(0, 0.13f, 0);
        });
        var unplatedBurger = Item("BurgerWithoutPlate", "Burger without Plate", 9, root =>
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(burger.VisualPrefab, root);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (Transform child in model.transform.Cast<Transform>().Where(child => child.name.StartsWith("Plate ")).ToArray())
                UnityEngine.Object.DestroyImmediate(child.gameObject);
        });
        var platedRaw = Item("RawMeatOnPlate", "Raw Meat on Plate", 10, root => MeatOnPlate(root, catalog.Find(1).VisualPrefab));
        var platedBurnt = Item("BurntMeatOnPlate", "Burnt Meat on Plate", 11, root => MeatOnPlate(root, catalog.Find(3).VisualPrefab));
        var data = new SerializedObject(catalog); var entries = data.FindProperty("ingredients");
        foreach (var item in new[] { bun, plate, platedBun, burger, platedMeat, unplatedBurger, platedRaw, platedBurnt })
        {
            var existing = catalog.Find(item.Identifier);
            if (existing != null && existing != item) throw new InvalidOperationException("Burger item identifier is already in use: " + item.Identifier);
            if (existing != null) continue;
            int index = entries.arraySize; entries.arraySize++; entries.GetArrayElementAtIndex(index).objectReferenceValue = item;
        }
        data.ApplyModifiedPropertiesWithoutUndo();
        var recipe = RestaurantInteractionSetup.Asset<RestaurantAssemblyDefinition>(Root + "/Definitions/BurgerAssembly.asset");
        data = new SerializedObject(recipe); var steps = data.FindProperty("steps");
        data.FindProperty("allowReversedInputs").boolValue = true;
        EnsureStep(steps, plate, bun, platedBun);
        EnsureStep(steps, platedBun, catalog.Find(2), burger);
        EnsureStep(steps, plate, catalog.Find(2), platedMeat);
        EnsureStep(steps, bun, catalog.Find(2), unplatedBurger);
        EnsureStep(steps, platedMeat, bun, burger);
        EnsureStep(steps, plate, unplatedBurger, burger);
        EnsureStep(steps, plate, catalog.Find(1), platedRaw);
        EnsureStep(steps, plate, catalog.Find(3), platedBurnt);
        data.ApplyModifiedPropertiesWithoutUndo();
        Supply("BunSupply", bun, catalog);
        Supply("PlateStack", plate, catalog);
    }
    public static void ConfigureCounter(RestaurantAssemblyDefinition recipe)
    {
        foreach (string name in new[] { "InteractionCounter", "CookingStove", "MeatFridge", "BunSupply", "PlateStack", "MatchaStation" })
            ConfigureStation(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, name), recipe);
    }
    private static void ConfigureStation(string path, RestaurantAssemblyDefinition recipe)
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var counter = contents.GetComponent<RestaurantAssemblyCounter>();
            if (counter == null) counter = contents.AddComponent<RestaurantAssemblyCounter>();
            var data = new SerializedObject(counter); var recipes = data.FindProperty("recipes");
            for (int index = 0; index < recipes.arraySize; index++)
                if (recipes.GetArrayElementAtIndex(index).objectReferenceValue == recipe) return;
            int slot = recipes.arraySize; recipes.arraySize++; recipes.GetArrayElementAtIndex(slot).objectReferenceValue = recipe;
            data.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
    }
    public static bool UpgradeTiles(RestaurantGrid grid)
    {
        bool changed = false;
        foreach (string name in new[] { "BunSupply", "PlateStack" })
        {
            var definition = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset");
            var tiles = RestaurantLevelAuthoring.Tiles(grid).ToArray();
            if (definition == null || tiles.Any(tile => tile.Equipment == definition)) continue;
            var destination = tiles.Where(tile => tile.Equipment == null).OrderByDescending(tile => tile.Cell.y).ThenByDescending(tile => tile.Cell.x).FirstOrDefault();
            if (destination == null) continue;
            RestaurantInteractionSetup.SetReference(destination, "equipment", definition); changed = true;
        }
        return changed;
    }
    private static void SetStep(SerializedProperty step, RestaurantItemDefinition baseItem, RestaurantItemDefinition ingredient, RestaurantItemDefinition result)
    {
        step.FindPropertyRelative("baseItem").objectReferenceValue = baseItem;
        step.FindPropertyRelative("ingredient").objectReferenceValue = ingredient;
        step.FindPropertyRelative("result").objectReferenceValue = result;
    }
    internal static void EnsureStep(SerializedProperty steps, RestaurantItemDefinition baseItem, RestaurantItemDefinition ingredient, RestaurantItemDefinition result)
    {
        for (int index = 0; index < steps.arraySize; index++)
        {
            var step = steps.GetArrayElementAtIndex(index);
            var first = step.FindPropertyRelative("baseItem").objectReferenceValue;
            var second = step.FindPropertyRelative("ingredient").objectReferenceValue;
            if (!(first == baseItem && second == ingredient || first == ingredient && second == baseItem)) continue;
            if (step.FindPropertyRelative("result").objectReferenceValue != result)
                throw new InvalidOperationException("Burger recipe contains a conflicting ingredient pair.");
            return;
        }
        int slot = steps.arraySize; steps.arraySize++; SetStep(steps.GetArrayElementAtIndex(slot), baseItem, ingredient, result);
    }
    private static RestaurantItemDefinition Item(string name, string label, int id, Action<Transform> build)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, name);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = new GameObject(name);
            try { build(instance.transform); prefab = PrefabUtility.SaveAsPrefabAsset(instance, path); }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        var item = RestaurantInteractionSetup.Asset<RestaurantItemDefinition>(Root + "/Definitions/" + name + ".asset");
        var data = new SerializedObject(item); data.FindProperty("identifier").intValue = id;
        data.FindProperty("displayName").stringValue = label; data.FindProperty("visualPrefab").objectReferenceValue = prefab;
        data.ApplyModifiedPropertiesWithoutUndo(); return item;
    }
    private static void Supply(string name, RestaurantItemDefinition ingredient, RestaurantItemCatalog catalog)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, name);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.LevelBuildingPrefabs, "Counter")));
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = name;
                var station = instance.AddComponent<RestaurantStation>();
                var data = new SerializedObject(station); data.FindProperty("kind").enumValueIndex = (int)RestaurantStationKind.IngredientSupply;
                data.FindProperty("catalog").objectReferenceValue = catalog; data.FindProperty("suppliedIngredient").objectReferenceValue = ingredient;
                data.ApplyModifiedPropertiesWithoutUndo();
                int count = ingredient.Identifier == 5 ? 4 : 2;
                for (int index = 0; index < count; index++)
                {
                    var display = (GameObject)PrefabUtility.InstantiatePrefab(ingredient.VisualPrefab, instance.transform);
                    display.name = "Supply display";
                    display.transform.localPosition = ingredient.Identifier == 5 ? new Vector3(0, 1.2f + index * 0.075f, 0)
                        : new Vector3(index == 0 ? -0.4f : 0.4f, 1.2f, 0);
                }
                prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        var definition = RestaurantInteractionSetup.Asset<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset");
        RestaurantInteractionSetup.SetReference(definition, "prefab", prefab);
    }
    private static Material Bread() => RestaurantInteractionSetup.Material("Bread", new Color(0.9f, 0.54f, 0.16f));
    private static void MeatOnPlate(Transform root, GameObject prefab)
    {
        Plate(root);
        var meat = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
        meat.transform.localPosition = new Vector3(0, 0.13f, 0);
    }
    private static void Bun(Transform root, float height)
    {
        Shape(root, "Bottom bun", PrimitiveType.Cylinder, new Vector3(0, height + 0.05f, 0), new Vector3(0.69f, 0.04f, 0.69f), Bread());
        Shape(root, "Top bun", PrimitiveType.Sphere, new Vector3(0, height + 0.16f, 0), new Vector3(0.74f, 0.24f, 0.74f), Bread());
    }
    private static void Plate(Transform root)
    {
        var material = RestaurantInteractionSetup.Material("Plate", new Color(0.95f, 0.95f, 0.9f));
        Shape(root, "Plate rim", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.05f, 0.025f, 1.05f), material);
        Shape(root, "Plate center", PrimitiveType.Cylinder, new Vector3(0, 0.03f, 0), new Vector3(0.87f, 0.01f, 0.87f), material);
    }
    private static void Shape(Transform root, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var obj = GameObject.CreatePrimitive(type); obj.name = name; obj.transform.SetParent(root, false);
        obj.transform.localPosition = position; obj.transform.localScale = scale; obj.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
    }
}
#endif
