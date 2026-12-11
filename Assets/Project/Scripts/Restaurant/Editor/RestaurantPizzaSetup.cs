#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Authors the pizza example with shared restaurant rules and separate dish equipment.
public static class RestaurantPizzaSetup
{
    public const string Root = RestaurantInteractionSetup.Root + "/Pizza";
    private const string OldScene = ProjectAssetPaths.GameScenes + "/Gameplay.unity";
    public static string TestBuild => Path.Combine(Path.GetTempPath(), "KucharzePizzaDough", "PizzaDough.exe");

    [MenuItem("Tools/Kucharze/Restaurant/Prepare Pizza Kitchen")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        foreach (var scene in Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt))
            if (scene.isDirty) throw new InvalidOperationException("Save open scenes before preparing pizza.");
        RenameBurger();
        var catalog = AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
        if (catalog == null) throw new InvalidOperationException("Prepare the burger example first.");
        ProjectAssetPaths.EnsureFolder(Root + "/Definitions"); ProjectAssetPaths.EnsureFolder(ProjectAssetPaths.PizzaPrefabs);
        PrepareAssets(catalog);
        RestaurantPizzaFoodSetup.Prepare(catalog);
        RestaurantPizzaKitchenSetup.Prepare(catalog);
        PrepareScene(ProjectAssetPaths.BurgerExampleScene, ProjectAssetPaths.PizzaExampleScene);
        PrepareScene(ProjectAssetPaths.RestaurantInteractionScene, ProjectAssetPaths.PizzaInteractionScene);
        AssetDatabase.SaveAssets();
        RestaurantCarryPointSetup.UpgradeExamples();
        EditorSceneManager.OpenScene(ProjectAssetPaths.PizzaExampleScene);
        Debug.Log("Pizza kitchen ready: two dishes, baking, guests and finite plates. Normal build and lobby scene lists are unchanged.");
    }
    private static void RenameBurger()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(OldScene) == null)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectAssetPaths.BurgerExampleScene) == null)
                throw new InvalidOperationException("The burger authoring scene is missing.");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectAssetPaths.BurgerExampleScene) != null)
            throw new InvalidOperationException("Both Gameplay and Burger scenes exist; no scene was overwritten.");
        string guid = AssetDatabase.AssetPathToGUID(OldScene);
        string error = AssetDatabase.MoveAsset(OldScene, ProjectAssetPaths.BurgerExampleScene);
        if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        if (AssetDatabase.AssetPathToGUID(ProjectAssetPaths.BurgerExampleScene) != guid)
            throw new InvalidOperationException("The burger scene GUID changed.");
    }
    private static void PrepareAssets(RestaurantItemCatalog catalog)
    {
        var material = RestaurantInteractionSetup.Material("PizzaDough", new Color(0.94f, 0.81f, 0.54f));
        var raw = Item("RawDough", "Dough Ball", 15, material, false);
        var rolled = Item("RolledDough", "Rolled Dough", 16, material, true);
        var settings = new SerializedObject(catalog); var entries = settings.FindProperty("ingredients");
        foreach (var item in new[] { raw, rolled })
        {
            if (catalog.Find(item.Identifier) != null && catalog.Find(item.Identifier) != item)
                throw new InvalidOperationException("Dough identifier is already in use: " + item.Identifier);
            if (catalog.Find(item.Identifier) == null)
            { int index = entries.arraySize++; entries.GetArrayElementAtIndex(index).objectReferenceValue = item; }
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        string path = Root + "/Definitions/DoughRolling.asset";
        bool create = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(path) == null;
        var recipe = RestaurantInteractionSetup.Asset<RestaurantPreparationDefinition>(path);
        settings = new SerializedObject(recipe); settings.FindProperty("input").objectReferenceValue = raw;
        settings.FindProperty("result").objectReferenceValue = rolled; settings.FindProperty("actionLabel").stringValue = "Roll dough";
        if (create) settings.FindProperty("duration").floatValue = 1;
        settings.ApplyModifiedPropertiesWithoutUndo();
        Equipment("DoughSupply", catalog, raw, null);
        Equipment("RollingCounter", catalog, null, recipe);
    }
    private static RestaurantItemDefinition Item(string name, string label, int id, Material material, bool rolled)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.PizzaPrefabs, name);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = new GameObject(label);
            try
            {
                Shape(instance.transform, label, rolled ? PrimitiveType.Cylinder : PrimitiveType.Sphere,
                    new Vector3(0, rolled ? 0.04f : 0.21f, 0), rolled ? new Vector3(0.95f, 0.04f, 0.95f) : new Vector3(0.62f, 0.42f, 0.62f), material);
                prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        var item = RestaurantInteractionSetup.Asset<RestaurantItemDefinition>(Root + "/Definitions/" + name + ".asset");
        var settings = new SerializedObject(item); settings.FindProperty("identifier").intValue = id;
        settings.FindProperty("displayName").stringValue = label; settings.FindProperty("visualPrefab").objectReferenceValue = prefab;
        settings.ApplyModifiedPropertiesWithoutUndo(); return item;
    }
    private static void Equipment(string name, RestaurantItemCatalog catalog, RestaurantItemDefinition supplied, RestaurantPreparationDefinition recipe)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.PizzaPrefabs, name);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.LevelBuildingPrefabs, "Counter")));
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); instance.name = name;
                var station = instance.AddComponent<RestaurantStation>(); var settings = new SerializedObject(station);
                settings.FindProperty("catalog").objectReferenceValue = catalog;
                settings.FindProperty("kind").enumValueIndex = (int)(supplied != null ? RestaurantStationKind.IngredientSupply : RestaurantStationKind.Preparation);
                settings.FindProperty("suppliedIngredient").objectReferenceValue = supplied;
                settings.FindProperty("itemOffset").vector3Value = new Vector3(0, 1.25f, -0.2f); settings.ApplyModifiedPropertiesWithoutUndo();
                var wood = RestaurantInteractionSetup.Material("RollingPin", new Color(0.54f, 0.31f, 0.12f));
                if (supplied != null)
                {
                    Shape(instance.transform, "Flour sack", PrimitiveType.Cube, new Vector3(0.2f, 1.6f, 0.2f), new Vector3(0.85f, 0.7f, 0.65f),
                        RestaurantInteractionSetup.Material("FlourSack", new Color(0.8f, 0.71f, 0.53f)));
                    var dough = (GameObject)PrefabUtility.InstantiatePrefab(supplied.VisualPrefab, instance.transform);
                    dough.transform.localPosition = new Vector3(-0.45f, 1.25f, -0.3f);
                }
                else
                {
                    var work = instance.AddComponent<RestaurantPreparationStation>(); settings = new SerializedObject(work);
                    settings.FindProperty("preparation").objectReferenceValue = recipe; settings.FindProperty("stationLabel").stringValue = "Rolling counter";
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    var body = Shape(instance.transform, "Rolling pin", PrimitiveType.Cylinder, new Vector3(0, 1.4f, 0.4f), new Vector3(0.16f, 0.45f, 0.16f), wood);
                    body.transform.localRotation = Quaternion.Euler(0, 0, 90);
                    foreach (float x in new[] { -0.58f, 0.58f })
                        Shape(instance.transform, "Handle", PrimitiveType.Cube, new Vector3(x, 1.4f, 0.4f), new Vector3(0.32f, 0.07f, 0.07f), wood);
                    var view = instance.AddComponent<RestaurantPreparationView>(); settings = new SerializedObject(view);
                    settings.FindProperty("progressLabel").stringValue = "ROLLING"; settings.ApplyModifiedPropertiesWithoutUndo();
                }
                instance.AddComponent<RestaurantItemView>(); RestaurantCounterWrappingSetup.Configure(instance);
                prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        RestaurantInteractionSetup.SetReference(RestaurantInteractionSetup.Asset<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset"), "prefab", prefab);
    }
    private static void PrepareScene(string source, string destination)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(source) == null) throw new InvalidOperationException("Missing room source: " + source);
        bool created = AssetDatabase.LoadAssetAtPath<SceneAsset>(destination) == null;
        if (created && !AssetDatabase.CopyAsset(source, destination)) throw new InvalidOperationException("Could not create " + destination);
        var scene = EditorSceneManager.OpenScene(destination);
        var grid = Components<RestaurantGrid>(scene).Single();
        var counter = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(RestaurantInteractionSetup.Root + "/Definitions/InteractionCounter.asset");
        var trash = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(RestaurantInteractionSetup.Root + "/Definitions/TrashBin.asset");
        var dining = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(RestaurantInteractionSetup.Root + "/Definitions/DiningTable.asset");
        var tiles = RestaurantLevelAuthoring.Tiles(grid).ToArray();
        if (created)
        {
            foreach (var tile in tiles)
            {
                if (tile.Equipment == null || tile.Equipment == trash || tile.Equipment == counter) continue;
                RestaurantInteractionSetup.SetReference(tile, "equipment", tile.Equipment == dining ? null : counter);
            }
            foreach (var root in scene.GetRootGameObjects().Where(root => root.GetComponent<RestaurantPlatePool>() != null))
                UnityEngine.Object.DestroyImmediate(root);
        }
        AddEquipment(tiles, "DoughSupply", new Vector2Int(-3, 2), counter);
        AddEquipment(tiles, "RollingCounter", new Vector2Int(-2, 2), counter);
        RestaurantPizzaKitchenSetup.UpgradeScene(grid);
        RestaurantLevelAuthoring.Rebuild(grid, false);
#if KUCHARZE_ONLINE
        if (destination == ProjectAssetPaths.PizzaInteractionScene)
        {
            foreach (var station in Components<RestaurantStation>(scene))
            {
                if (station.GetComponent<Unity.Netcode.NetworkObject>() == null) station.gameObject.AddComponent<Unity.Netcode.NetworkObject>();
                if (station.GetComponent<RestaurantStationNetwork>() == null) station.gameObject.AddComponent<RestaurantStationNetwork>();
            }
            RestaurantDiningSetup.ConfigureOnline(scene);
        }
#endif
        if (!EditorSceneManager.SaveScene(scene, destination)) throw new InvalidOperationException("Could not save " + destination);
    }
    private static void AddEquipment(RestaurantTile[] tiles, string name, Vector2Int target, RestaurantObjectDefinition counter)
    {
        var definition = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset");
        if (tiles.Any(tile => tile.Equipment == definition)) return;
        var tile = tiles.Where(tile => tile.Equipment == null || tile.Equipment == counter).OrderBy(tile => (tile.Cell - target).sqrMagnitude).FirstOrDefault();
        if (tile == null) throw new InvalidOperationException("Choose a tile for " + name);
        RestaurantInteractionSetup.SetReference(tile, "equipment", definition);
    }
    private static T[] Components<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    private static GameObject Shape(Transform root, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var shape = GameObject.CreatePrimitive(type); shape.name = name; shape.transform.SetParent(root, false);
        shape.transform.localPosition = position; shape.transform.localScale = scale; shape.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>()); return shape;
    }
    public static void BuildTest()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(TestBuild));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ProjectAssetPaths.PizzaInteractionScene },
            locationPathName = TestBuild, target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development });
        if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Pizza test build failed.");
    }
}
#endif
