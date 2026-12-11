#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// Builds pizza equipment from shared restaurant furniture without changing the burger prefabs.
public static class RestaurantPizzaKitchenSetup
{
    private static string Root => RestaurantPizzaSetup.Root;
    public static void Prepare(RestaurantItemCatalog catalog)
    {
        Equipment("TomatoSupply", "InteractionCounter", catalog, 17);
        Equipment("CheeseSupply", "InteractionCounter", catalog, 19);
        Equipment("PreparationCounter", "InteractionCounter", catalog, 0, "TomatoCrushing", "Preparation counter");
        Equipment("ChocolateCounter", "InteractionCounter", catalog, 0, "ChocolateFinishing", "Chocolate station");
        Equipment("PizzaCounter", "InteractionCounter", catalog);
        Equipment("PizzaOven", "CookingStove", catalog);
        Equipment("PizzaPlateRack", "PlateStack", catalog);
        Equipment("PizzaSink", "WashingSink", catalog);
        Equipment("PizzaDiningTable", "DiningTable", catalog);
        foreach (string name in new[] { "DoughSupply", "RollingCounter" })
        {
            string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.PizzaPrefabs, name);
            var contents = PrefabUtility.LoadPrefabContents(path);
            try { Assembly(contents); SpreadAnywhere(contents); PrefabUtility.SaveAsPrefabAsset(contents, path); }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
    }
    private static void Equipment(string name, string source, RestaurantItemCatalog catalog, int supplied = 0, string preparation = null, string label = null)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.PizzaPrefabs, name);
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null && !AssetDatabase.CopyAsset(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, source), path))
            throw new InvalidOperationException("Could not clone pizza equipment: " + name);
        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            contents.name = name;
            Assembly(contents);
            var station = contents.GetComponent<RestaurantStation>(); var settings = new SerializedObject(station);
            settings.FindProperty("catalog").objectReferenceValue = catalog;
            if (supplied != 0 || preparation != null)
            {
                settings.FindProperty("kind").enumValueIndex = (int)(supplied != 0 ? RestaurantStationKind.IngredientSupply : RestaurantStationKind.Preparation);
                settings.FindProperty("suppliedIngredient").objectReferenceValue = supplied != 0 ? catalog.Find(supplied) : null;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            if (preparation != null)
            {
                var work = contents.GetComponent<RestaurantPreparationStation>() ?? contents.AddComponent<RestaurantPreparationStation>();
                RestaurantInteractionSetup.SetReference(work, "preparation", AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(Root + "/Definitions/" + preparation + ".asset"));
                settings = new SerializedObject(work); settings.FindProperty("stationLabel").stringValue = label;
                settings.FindProperty("restrictStorageToRecipe").boolValue = false; settings.ApplyModifiedPropertiesWithoutUndo();
                settings = new SerializedObject(work); var extras = settings.FindProperty("additionalPreparations");
                string[] profiles = name == "PreparationCounter" ? new[] { "CheeseCutting", "TomatoSpreading" } : Array.Empty<string>();
                extras.arraySize = profiles.Length;
                for (int index = 0; index < profiles.Length; index++) extras.GetArrayElementAtIndex(index).objectReferenceValue = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(Root + "/Definitions/" + profiles[index] + ".asset");
                settings.ApplyModifiedPropertiesWithoutUndo();
                var view = contents.GetComponent<RestaurantPreparationView>() ?? contents.AddComponent<RestaurantPreparationView>();
                settings = new SerializedObject(view); settings.FindProperty("progressLabel").stringValue = label.ToUpperInvariant(); settings.ApplyModifiedPropertiesWithoutUndo();
                Decorate(contents, name);
            }
            if (supplied != 0 && contents.transform.Find("Ingredient display") == null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(catalog.Find(supplied).VisualPrefab, contents.transform);
                model.name = "Ingredient display"; model.transform.localPosition = new Vector3(0, 1.25f, 0.4f);
            }
            if (name == "PizzaOven")
            {
                RestaurantInteractionSetup.SetReference(contents.GetComponent<RestaurantStove>(), "cooking", AssetDatabase.LoadAssetAtPath<RestaurantCookingDefinition>(Root + "/Definitions/PizzaBaking.asset"));
                if (contents.transform.Find("Oven hood") == null)
                {
                    var hood = GameObject.CreatePrimitive(PrimitiveType.Cube); hood.name = "Oven hood"; hood.transform.SetParent(contents.transform, false);
                    hood.transform.localPosition = new Vector3(0, 1.9f, 0.5f); hood.transform.localScale = new Vector3(1.7f, 0.45f, 0.6f);
                    hood.GetComponent<Renderer>().sharedMaterial = RestaurantInteractionSetup.Material("PizzaOvenSteel", new Color(0.18f, 0.22f, 0.25f));
                }
            }
            if (name == "PizzaDiningTable") RestaurantInteractionSetup.SetReference(contents.GetComponent<RestaurantDiningTable>(), "dining",
                AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(Root + "/Definitions/PizzaDining.asset"));
            SpreadAnywhere(contents);
            RestaurantCounterWrappingSetup.Configure(contents);
            PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        RestaurantInteractionSetup.SetReference(RestaurantInteractionSetup.Asset<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset"), "prefab", AssetDatabase.LoadAssetAtPath<GameObject>(path));
    }
    private static void SpreadAnywhere(GameObject root)
    {
        var station = root.GetComponent<RestaurantStation>();
        if (station.Kind == RestaurantStationKind.IngredientSupply || station.Kind == RestaurantStationKind.Trash) return;
        var profile = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(Root + "/Definitions/TomatoSpreading.asset");
        var work = root.GetComponent<RestaurantPreparationStation>();
        if (work == null)
        {
            work = root.AddComponent<RestaurantPreparationStation>();
            RestaurantInteractionSetup.SetReference(work, "preparation", profile);
            var settings = new SerializedObject(work); settings.FindProperty("stationLabel").stringValue = root.name;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            var settings = new SerializedObject(work); var extras = settings.FindProperty("additionalPreparations");
            bool contains = settings.FindProperty("preparation").objectReferenceValue == profile;
            for (int index = 0; index < extras.arraySize; index++) contains |= extras.GetArrayElementAtIndex(index).objectReferenceValue == profile;
            if (!contains) { int index = extras.arraySize++; extras.GetArrayElementAtIndex(index).objectReferenceValue = profile; settings.ApplyModifiedPropertiesWithoutUndo(); }
        }
        if (root.GetComponent<RestaurantPreparationView>() == null)
        {
            var view = root.AddComponent<RestaurantPreparationView>(); var settings = new SerializedObject(view);
            settings.FindProperty("progressLabel").stringValue = "SPREADING"; settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    private static void Decorate(GameObject root, string name)
    {
        if (root.transform.Find("Work equipment") != null) return;
        if (name != "PreparationCounter" && name != "ChocolateCounter") return;
        var equipment = new GameObject("Work equipment"); equipment.transform.SetParent(root.transform, false);
        void Part(string label, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            var part = GameObject.CreatePrimitive(type); part.name = label; part.transform.SetParent(equipment.transform, false);
            part.transform.localPosition = position; part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = RestaurantInteractionSetup.Material("Pizza" + label.Replace(" ", ""), color);
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
        }
        if (name == "PreparationCounter")
        {
            Part("Cutting board", PrimitiveType.Cube, new Vector3(0,1.22f,0), new Vector3(1.45f,0.06f,1.15f), new Color(0.7f,0.46f,0.22f));
            Part("Knife blade", PrimitiveType.Cube, new Vector3(0.42f,1.29f,0.42f), new Vector3(0.55f,0.025f,0.14f), new Color(0.8f,0.84f,0.88f));
            Part("Knife handle", PrimitiveType.Cube, new Vector3(0.02f,1.29f,0.42f), new Vector3(0.25f,0.06f,0.13f), new Color(0.18f,0.12f,0.08f));
        }
        else
        {
            Part("Chocolate jug", PrimitiveType.Cylinder, new Vector3(0.55f,1.5f,0.45f), new Vector3(0.45f,0.27f,0.45f), new Color(0.24f,0.1f,0.04f));
            Part("Chocolate lid", PrimitiveType.Cylinder, new Vector3(0.55f,1.78f,0.45f), new Vector3(0.49f,0.025f,0.49f), new Color(0.8f,0.6f,0.3f));
        }
    }
    private static void Assembly(GameObject root)
    {
        var assembly = root.GetComponent<RestaurantAssemblyCounter>() ?? root.AddComponent<RestaurantAssemblyCounter>();
        var settings = new SerializedObject(assembly); var recipes = settings.FindProperty("recipes"); recipes.arraySize = 1;
        recipes.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<RestaurantAssemblyDefinition>(Root + "/Definitions/PizzaAssembly.asset");
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
    public static void UpgradeScene(RestaurantGrid grid)
    {
        var tiles = RestaurantLevelAuthoring.Tiles(grid).ToArray();
        var oldCounter = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(RestaurantInteractionSetup.Root + "/Definitions/InteractionCounter.asset");
        var counter = Definition("PizzaCounter");
        foreach (var tile in tiles.Where(tile => tile.Equipment == oldCounter)) RestaurantInteractionSetup.SetReference(tile, "equipment", counter);
        bool hasPreparation = tiles.Any(tile => tile.Equipment == Definition("PreparationCounter"));
        foreach (var tile in tiles)
        {
            if (tile.Equipment == null) continue;
            string path = AssetDatabase.GetAssetPath(tile.Equipment);
            if (path == Root + "/Definitions/TomatoCounter.asset" && !hasPreparation)
            { RestaurantInteractionSetup.SetReference(tile, "equipment", Definition("PreparationCounter")); hasPreparation = true; }
            else if (new[] { "TomatoCounter", "CheeseCounter", "SauceCounter", "ChocolateSupply", "ChocolateShakingCounter" }.Any(name => path == Root + "/Definitions/" + name + ".asset"))
                RestaurantInteractionSetup.SetReference(tile, "equipment", counter);
        }
        Add(tiles, "PizzaPlateRack", -4, 2, counter); Add(tiles, "TomatoSupply", -1, 2, counter);
        Add(tiles, "PreparationCounter", 0, 2, counter); Add(tiles, "CheeseSupply", 1, 2, counter);
        Add(tiles, "ChocolateCounter", 1, 0, counter);
        Add(tiles, "PizzaOven", -4, 0, counter);
        Add(tiles, "PizzaSink", -4, -2, counter); Add(tiles, "PizzaDiningTable", -2, -2, counter);
        var service = grid.gameObject.scene.GetRootGameObjects().FirstOrDefault(root => root.GetComponent<RestaurantPlatePool>() != null);
        if (service != null) return;
        service = new GameObject("Pizza Dining Services"); SceneManager.MoveGameObjectToScene(service, grid.gameObject.scene);
        var pool = service.AddComponent<RestaurantPlatePool>();
        RestaurantInteractionSetup.SetReference(pool, "cleanPlate", AssetDatabase.LoadAssetAtPath<RestaurantItemDefinition>(RestaurantInteractionSetup.Root + "/Definitions/CleanPlate.asset"));
        RestaurantInteractionSetup.SetReference(pool, "dirtyPlate", AssetDatabase.LoadAssetAtPath<RestaurantItemDefinition>(RestaurantInteractionSetup.Root + "/Definitions/DirtyPlate.asset"));
        RestaurantInteractionSetup.SetReference(service.AddComponent<RestaurantGuestSchedule>(), "dining", AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(Root + "/Definitions/PizzaDining.asset"));
    }
    private static RestaurantObjectDefinition Definition(string name) => AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset");
    private static void Add(RestaurantTile[] tiles, string name, int x, int y, RestaurantObjectDefinition counter)
    {
        var definition = Definition(name); if (tiles.Any(tile => tile.Equipment == definition)) return;
        var tile = tiles.Where(tile => tile.Equipment == null || tile.Equipment == counter).OrderBy(tile => (tile.Cell - new Vector2Int(x, y)).sqrMagnitude).FirstOrDefault();
        if (tile == null) throw new InvalidOperationException("No available tile for " + name);
        RestaurantInteractionSetup.SetReference(tile, "equipment", definition);
    }
}
#endif
