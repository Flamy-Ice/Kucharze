#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
#if KUCHARZE_ONLINE
using Unity.Netcode;
#endif

// Creates reusable guest furniture, a finite plate service and a washing sink for both examples.
public static class RestaurantDiningSetup
{
    private static string Root => RestaurantInteractionSetup.Root;
    public static void PrepareAssets(RestaurantItemCatalog catalog)
    {
        var dirty = DirtyPlate(catalog);
        foreach (int id in new[] { 5, 6, 7, 8, 10, 11, 12 })
        {
            var item = new SerializedObject(catalog.Find(id)); item.FindProperty("plateState").enumValueIndex = (int)RestaurantPlateState.Clean;
            item.ApplyModifiedPropertiesWithoutUndo();
        }
        var settings = new SerializedObject(catalog); var entries = settings.FindProperty("ingredients");
        if (catalog.Find(14) != null && catalog.Find(14) != dirty) throw new InvalidOperationException("Dirty plate identifier 14 is in use.");
        if (catalog.Find(14) == null) { int index = entries.arraySize++; entries.GetArrayElementAtIndex(index).objectReferenceValue = dirty; settings.ApplyModifiedPropertiesWithoutUndo(); }
        var profile = RestaurantInteractionSetup.Asset<RestaurantDiningDefinition>(Root + "/Definitions/BurgerDining.asset");
        settings = new SerializedObject(profile); var dishes = settings.FindProperty("dishes");
        if (dishes.arraySize == 0)
        { dishes.arraySize = 2; dishes.GetArrayElementAtIndex(0).objectReferenceValue = catalog.Find(7); dishes.GetArrayElementAtIndex(1).objectReferenceValue = catalog.Find(12); settings.ApplyModifiedPropertiesWithoutUndo(); }
        var washing = RestaurantInteractionSetup.Asset<RestaurantPreparationDefinition>(Root + "/Definitions/PlateWashing.asset");
        settings = new SerializedObject(washing);
        settings.FindProperty("input").objectReferenceValue = dirty; settings.FindProperty("result").objectReferenceValue = catalog.Find(5);
        settings.FindProperty("actionLabel").stringValue = "Wash plate";
        // A new washing profile starts at three seconds; authored timings are preserved afterwards.
        if (settings.FindProperty("duration").floatValue == 2 && !AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "WashingSink")))
            settings.FindProperty("duration").floatValue = 3;
        settings.ApplyModifiedPropertiesWithoutUndo();
        Rack(catalog);
        Sink(catalog, washing);
        Table(catalog, profile);
    }
    public static bool UpgradeScene(RestaurantGrid grid)
    {
        bool changed = false;
        var tiles = RestaurantLevelAuthoring.Tiles(grid).ToArray();
        var table = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/DiningTable.asset");
        if (!tiles.Any(tile => tile.Equipment == table))
        {
            var target = tiles.Where(tile => tile.Equipment == null).OrderBy(tile => (tile.Cell - new Vector2Int(-3, -2)).sqrMagnitude).FirstOrDefault();
            if (target == null) throw new InvalidOperationException("No empty tile for the dining table.");
            RestaurantInteractionSetup.SetReference(target, "equipment", table); changed = true;
        }
        var sink = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/WashingSink.asset");
        if (!tiles.Any(tile => tile.Equipment == sink))
        {
            var original = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(ProjectAssetPaths.LevelBuildingAssets + "/Definitions/Sink.asset");
            var counter = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/InteractionCounter.asset");
            var target = tiles.FirstOrDefault(tile => tile.Equipment == original)
                ?? tiles.Where(tile => tile.Equipment == counter).OrderBy(tile => (tile.Cell - new Vector2Int(-2, 2)).sqrMagnitude).FirstOrDefault();
            if (target == null) throw new InvalidOperationException("No tile for the washing sink.");
            RestaurantInteractionSetup.SetReference(target, "equipment", sink); changed = true;
        }
        var service = grid.gameObject.scene.GetRootGameObjects().FirstOrDefault(root => root.GetComponent<RestaurantPlatePool>() != null);
        if (service == null)
        {
            service = new GameObject("Restaurant Dining Services"); SceneManager.MoveGameObjectToScene(service, grid.gameObject.scene);
            var pool = service.AddComponent<RestaurantPlatePool>();
            RestaurantInteractionSetup.SetReference(pool, "cleanPlate", AssetDatabase.LoadAssetAtPath<RestaurantItemDefinition>(Root + "/Definitions/CleanPlate.asset"));
            RestaurantInteractionSetup.SetReference(pool, "dirtyPlate", AssetDatabase.LoadAssetAtPath<RestaurantItemDefinition>(Root + "/Definitions/DirtyPlate.asset"));
            RestaurantInteractionSetup.SetReference(service.AddComponent<RestaurantGuestSchedule>(), "dining", AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(Root + "/Definitions/BurgerDining.asset"));
            changed = true;
        }
        return changed;
    }
#if KUCHARZE_ONLINE
    public static void ConfigureOnline(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponent<RestaurantPlatePool>() == null) continue;
            if (root.GetComponent<NetworkObject>() == null) root.AddComponent<NetworkObject>();
            if (root.GetComponent<RestaurantDiningServiceNetwork>() == null) root.AddComponent<RestaurantDiningServiceNetwork>();
        }
    }
#endif
    private static RestaurantItemDefinition DirtyPlate(RestaurantItemCatalog catalog)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "DirtyPlate");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = UnityEngine.Object.Instantiate(catalog.Find(5).VisualPrefab);
            try
            {
                instance.name = "Dirty Plate";
                var material = RestaurantInteractionSetup.Material("PlateScraps", new Color(0.35f, 0.21f, 0.08f));
                for (int index = 0; index < 3; index++) Shape(instance.transform, "Food scraps", PrimitiveType.Sphere,
                    new Vector3(index * 0.2f - 0.2f, 0.065f, index % 2 == 0 ? 0.15f : -0.15f), new Vector3(0.23f, 0.025f, 0.18f), material);
                prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        var item = RestaurantInteractionSetup.Asset<RestaurantItemDefinition>(Root + "/Definitions/DirtyPlate.asset");
        var settings = new SerializedObject(item); settings.FindProperty("identifier").intValue = 14;
        settings.FindProperty("displayName").stringValue = "Dirty Plate"; settings.FindProperty("visualPrefab").objectReferenceValue = prefab;
        settings.FindProperty("plateState").enumValueIndex = (int)RestaurantPlateState.Dirty; settings.ApplyModifiedPropertiesWithoutUndo();
        return item;
    }
    private static void Rack(RestaurantItemCatalog catalog)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "PlateStack");
        var instance = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (instance.GetComponent<RestaurantPlateRack>() == null) instance.AddComponent<RestaurantPlateRack>();
            var view = instance.GetComponent<RestaurantPlateRackView>();
            if (view == null)
            {
                view = instance.AddComponent<RestaurantPlateRackView>();
                foreach (var child in instance.transform.Cast<Transform>().Where(child => child.name == "Supply display").ToArray()) UnityEngine.Object.DestroyImmediate(child.gameObject);
                for (int index = 0; index < 10; index++)
                {
                    var plate = (GameObject)PrefabUtility.InstantiatePrefab(catalog.Find(5).VisualPrefab, instance.transform);
                    plate.name = "Supply display"; plate.transform.localPosition = new Vector3(0, 1.2f + index * 0.04f, 0);
                }
                var settings = new SerializedObject(view); var displays = settings.FindProperty("displayPlates");
                var plates = instance.transform.Cast<Transform>().Where(child => child.name == "Supply display").ToArray();
                displays.arraySize = plates.Length;
                for (int index = 0; index < plates.Length; index++) displays.GetArrayElementAtIndex(index).objectReferenceValue = plates[index];
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            PrefabUtility.SaveAsPrefabAsset(instance, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(instance); }
    }
    private static void Sink(RestaurantItemCatalog catalog, RestaurantPreparationDefinition washing)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "WashingSink");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.LevelBuildingPrefabs, "Sink")));
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); instance.name = "Washing Sink";
                var station = instance.AddComponent<RestaurantStation>(); var settings = new SerializedObject(station);
                settings.FindProperty("catalog").objectReferenceValue = catalog; settings.FindProperty("kind").enumValueIndex = (int)RestaurantStationKind.Preparation;
                settings.ApplyModifiedPropertiesWithoutUndo();
                var work = instance.AddComponent<RestaurantPreparationStation>(); settings = new SerializedObject(work);
                settings.FindProperty("preparation").objectReferenceValue = washing; settings.FindProperty("stationLabel").stringValue = "Sink";
                settings.FindProperty("restrictStorageToRecipe").boolValue = false; settings.ApplyModifiedPropertiesWithoutUndo();
                instance.AddComponent<RestaurantItemView>();
                var view = instance.AddComponent<RestaurantPreparationView>(); settings = new SerializedObject(view);
                settings.FindProperty("progressLabel").stringValue = "WASHING"; settings.FindProperty("progressColor").colorValue = new Color(0.1f, 0.55f, 0.85f);
                settings.ApplyModifiedPropertiesWithoutUndo();
                prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        var contents = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var settings = new SerializedObject(contents.GetComponent<RestaurantPreparationStation>());
            if (settings.FindProperty("restrictStorageToRecipe").boolValue)
            {
                settings.FindProperty("restrictStorageToRecipe").boolValue = false;
                settings.ApplyModifiedPropertiesWithoutUndo(); PrefabUtility.SaveAsPrefabAsset(contents, path);
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        Equipment("WashingSink", prefab);
    }
    private static void Table(RestaurantItemCatalog catalog, RestaurantDiningDefinition profile)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "DiningTable");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = new GameObject("Dining Table and Chairs");
            try
            {
                var wood = RestaurantInteractionSetup.Material("DiningWood", new Color(0.43f, 0.22f, 0.10f));
                var top = RestaurantInteractionSetup.Material("DiningTop", new Color(0.82f, 0.63f, 0.35f));
                Shape(instance.transform, "Table top", PrimitiveType.Cube, new Vector3(0, 1.05f, 0), new Vector3(1.65f, 0.15f, 1.5f), top, true);
                Shape(instance.transform, "Table base", PrimitiveType.Cube, new Vector3(0, 0.5f, 0), new Vector3(0.5f, 1, 0.5f), wood, true);
                for (int side = -1; side <= 1; side += 2)
                {
                    Shape(instance.transform, "Chair seat", PrimitiveType.Cube, new Vector3(side * 1.2f, 0.5f, 0), new Vector3(0.65f, 0.12f, 0.7f), wood, true);
                    Shape(instance.transform, "Chair back", PrimitiveType.Cube, new Vector3(side * 1.5f, 0.95f, 0), new Vector3(0.12f, 0.9f, 0.7f), wood, true);
                    foreach (float z in new[] { -0.25f, 0.25f }) Shape(instance.transform, "Chair legs", PrimitiveType.Cube,
                        new Vector3(side * 1.2f, 0.23f, z), new Vector3(0.5f, 0.46f, 0.09f), wood, true);
                }
                var guest = new GameObject("Seated Guest"); guest.transform.SetParent(instance.transform, false);
                var clothing = RestaurantInteractionSetup.Material("GuestClothes", new Color(0.2f, 0.45f, 0.72f));
                var skin = RestaurantInteractionSetup.Material("GuestSkin", new Color(0.9f, 0.69f, 0.48f));
                Shape(guest.transform, "Body", PrimitiveType.Capsule, new Vector3(1.15f, 0.99f, 0), new Vector3(0.43f, 0.33f, 0.43f), clothing);
                Shape(guest.transform, "Head", PrimitiveType.Sphere, new Vector3(1.15f, 1.53f, 0), Vector3.one * 0.42f, skin);
                foreach (float z in new[] { -0.19f, 0.19f })
                {
                    Shape(guest.transform, "Arm", PrimitiveType.Cube, new Vector3(0.9f, 1.02f, z), new Vector3(0.45f, 0.14f, 0.14f), clothing);
                    Shape(guest.transform, "Leg", PrimitiveType.Cube, new Vector3(0.98f, 0.48f, z * 0.7f), new Vector3(0.2f, 0.7f, 0.17f), clothing);
                }
                var station = instance.AddComponent<RestaurantStation>(); var settings = new SerializedObject(station);
                settings.FindProperty("catalog").objectReferenceValue = catalog; settings.FindProperty("kind").enumValueIndex = (int)RestaurantStationKind.DiningTable;
                settings.FindProperty("itemOffset").vector3Value = new Vector3(0, 1.15f, 0); settings.ApplyModifiedPropertiesWithoutUndo();
                RestaurantInteractionSetup.SetReference(instance.AddComponent<RestaurantDiningTable>(), "dining", profile);
                RestaurantInteractionSetup.SetReference(instance.AddComponent<RestaurantDiningView>(), "guestVisual", guest);
                instance.AddComponent<RestaurantItemView>(); prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        Equipment("DiningTable", prefab);
    }
    private static void Equipment(string name, GameObject prefab) => RestaurantInteractionSetup.SetReference(
        RestaurantInteractionSetup.Asset<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset"), "prefab", prefab);
    private static void Shape(Transform root, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material, bool collider = false)
    {
        var shape = GameObject.CreatePrimitive(type); shape.name = name; shape.transform.SetParent(root, false);
        shape.transform.localPosition = position; shape.transform.localScale = scale; shape.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
    }
}
#endif
