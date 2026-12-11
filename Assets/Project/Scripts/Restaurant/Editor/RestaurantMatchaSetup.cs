#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

// Creates the matcha reservoir, timed recipe and finished dish for the restaurant examples.
public static class RestaurantMatchaSetup
{
    private static string Root => RestaurantInteractionSetup.Root;
    public static void PrepareAssets(RestaurantItemCatalog catalog)
    {
        var green = RestaurantInteractionSetup.Material("Matcha", new Color(0.35f, 0.7f, 0.14f));
        var ceramic = RestaurantInteractionSetup.Material("MatchaJug", new Color(0.82f, 0.93f, 0.71f));
        var magic = CreateMagicBurger(catalog, green);
        var unplatedMagic = CreateUnplatedMagicBurger(magic);
        var entries = new SerializedObject(catalog);
        var list = entries.FindProperty("ingredients");
        foreach (var item in new[] { magic, unplatedMagic })
        {
            if (catalog.Find(item.Identifier) != null && catalog.Find(item.Identifier) != item)
                throw new InvalidOperationException("Magic burger identifier is already in use: " + item.Identifier);
            if (catalog.Find(item.Identifier) == null)
            { int index = list.arraySize++; list.GetArrayElementAtIndex(index).objectReferenceValue = item; }
        }
        entries.ApplyModifiedPropertiesWithoutUndo();
        var recipe = RestaurantInteractionSetup.Asset<RestaurantPreparationDefinition>(Root + "/Definitions/MatchaPreparation.asset");
        var settings = new SerializedObject(recipe);
        settings.FindProperty("input").objectReferenceValue = catalog.Find(7);
        settings.FindProperty("result").objectReferenceValue = magic;
        var variants = settings.FindProperty("variants");
        bool configured = false;
        for (int index = 0; index < variants.arraySize; index++)
        {
            var variant = variants.GetArrayElementAtIndex(index);
            if (variant.FindPropertyRelative("input").objectReferenceValue != catalog.Find(9)) continue;
            if (variant.FindPropertyRelative("result").objectReferenceValue != unplatedMagic)
                throw new InvalidOperationException("Unplated matcha recipe contains a conflicting result.");
            configured = true;
        }
        if (!configured)
        {
            int index = variants.arraySize++; var variant = variants.GetArrayElementAtIndex(index);
            variant.FindPropertyRelative("input").objectReferenceValue = catalog.Find(9);
            variant.FindPropertyRelative("result").objectReferenceValue = unplatedMagic;
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        var assembly = AssetDatabase.LoadAssetAtPath<RestaurantAssemblyDefinition>(Root + "/Definitions/BurgerAssembly.asset");
        settings = new SerializedObject(assembly);
        RestaurantBurgerSetup.EnsureStep(settings.FindProperty("steps"), catalog.Find(5), unplatedMagic, magic);
        settings.ApplyModifiedPropertiesWithoutUndo();
        var jug = Jug(ceramic, green);
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "MatchaStation");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.LevelBuildingPrefabs, "Counter")));
            try
            {
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.name = "Matcha Station";
                var station = instance.AddComponent<RestaurantStation>();
                settings = new SerializedObject(station);
                settings.FindProperty("kind").enumValueIndex = (int)RestaurantStationKind.Preparation;
                settings.FindProperty("catalog").objectReferenceValue = catalog;
                settings.FindProperty("itemOffset").vector3Value = new Vector3(-0.3f, 1.25f, -0.15f);
                settings.ApplyModifiedPropertiesWithoutUndo();
                RestaurantInteractionSetup.SetReference(instance.AddComponent<RestaurantPreparationStation>(), "preparation", recipe);
                instance.AddComponent<RestaurantItemView>();
                var pitcher = (GameObject)PrefabUtility.InstantiatePrefab(jug, instance.transform);
                pitcher.transform.localPosition = new Vector3(0.55f, 1.25f, 0.3f);
                var stream = Shape(instance.transform, "Matcha Stream", PrimitiveType.Cylinder,
                    new Vector3(-0.3f, 1.85f, -0.15f), new Vector3(0.055f, 0.4f, 0.055f), green);
                RestaurantInteractionSetup.SetReference(instance.AddComponent<RestaurantPreparationView>(), "pouringStream", stream);
                // This reservoir supplies matcha without needing another inventory slot.
                Shape(instance.transform, "Reservoir Spout", PrimitiveType.Cube, new Vector3(0.07f, 2.25f, 0.075f), new Vector3(0.9f, 0.08f, 0.11f), ceramic);
                stream.SetActive(false);
                RestaurantCounterWrappingSetup.Configure(instance);
                prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        var equipment = RestaurantInteractionSetup.Asset<RestaurantObjectDefinition>(Root + "/Definitions/MatchaStation.asset");
        RestaurantInteractionSetup.SetReference(equipment, "prefab", prefab);
        PrepareAnimation();
    }
    public static bool UpgradeScene(RestaurantGrid grid)
    {
        bool changed = false;
        foreach (var actor in grid.gameObject.scene.GetRootGameObjects().Where(root => root.name == "Animation Preview - rig_interact"))
        { UnityEngine.Object.DestroyImmediate(actor); changed = true; }
        var tiles = RestaurantLevelAuthoring.Tiles(grid).ToArray();
        var definition = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/MatchaStation.asset");
        if (tiles.Any(tile => tile.Equipment == definition)) return changed;
        var counter = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/InteractionCounter.asset");
        var destination = tiles.Where(tile => tile.Equipment == counter).OrderByDescending(tile => tile.Cell.y).ThenByDescending(tile => tile.Cell.x).FirstOrDefault();
        if (destination == null) throw new InvalidOperationException("Choose a tile for the MatchaStation definition.");
        RestaurantInteractionSetup.SetReference(destination, "equipment", definition);
        return true;
    }
    public static void RemovePreviewAssets()
    {
        const string folder = "Assets/Project/Development/AnimationPreview";
        AssetDatabase.DeleteAsset(folder + "/InteractLoop.anim");
        AssetDatabase.DeleteAsset(folder + "/InteractPreview.controller");
        if (AssetDatabase.IsValidFolder(folder) && AssetDatabase.FindAssets(string.Empty, new[] { folder }).Length == 0)
            AssetDatabase.DeleteAsset(folder);
        AssetDatabase.DeleteAsset("Assets/Project/Scripts/Restaurant/Editor/RestaurantInteractPreviewSetup.cs");
    }
    private static RestaurantItemDefinition CreateMagicBurger(RestaurantItemCatalog catalog, Material green)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "MagicBurger");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = UnityEngine.Object.Instantiate(catalog.Find(7).VisualPrefab);
            try
            {
                instance.name = "Heisenburger";
                Shape(instance.transform, "Matcha Glaze", PrimitiveType.Sphere, new Vector3(0, 0.385f, 0), new Vector3(0.65f, 0.12f, 0.65f), green);
                for (int index = 0; index < 3; index++)
                {
                    float angle = index * Mathf.PI * 2 / 3;
                    var sparkle = Shape(instance.transform, "Magic Crystal", PrimitiveType.Cube,
                        new Vector3(Mathf.Cos(angle) * 0.2f, 0.49f, Mathf.Sin(angle) * 0.2f), Vector3.one * 0.075f, green);
                    sparkle.transform.localRotation = Quaternion.Euler(35, 45, 20);
                }
                prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        var item = RestaurantInteractionSetup.Asset<RestaurantItemDefinition>(Root + "/Definitions/MagicBurger.asset");
        var data = new SerializedObject(item);
        data.FindProperty("identifier").intValue = 12;
        data.FindProperty("displayName").stringValue = "Heisenburger";
        data.FindProperty("visualPrefab").objectReferenceValue = prefab;
        data.ApplyModifiedPropertiesWithoutUndo();
        return item;
    }
    private static RestaurantItemDefinition CreateUnplatedMagicBurger(RestaurantItemDefinition plated)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "MagicBurgerWithoutPlate");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = UnityEngine.Object.Instantiate(plated.VisualPrefab);
            try
            {
                instance.name = "Heisenburger without Plate";
                foreach (var child in instance.GetComponentsInChildren<Transform>().Where(child => child.name.StartsWith("Plate ")).ToArray())
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }
        }
        var item = RestaurantInteractionSetup.Asset<RestaurantItemDefinition>(Root + "/Definitions/MagicBurgerWithoutPlate.asset");
        var settings = new SerializedObject(item);
        settings.FindProperty("identifier").intValue = 13;
        settings.FindProperty("displayName").stringValue = "Heisenburger without Plate";
        settings.FindProperty("visualPrefab").objectReferenceValue = prefab;
        settings.ApplyModifiedPropertiesWithoutUndo();
        return item;
    }
    private static GameObject Jug(Material ceramic, Material green)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "MatchaJug");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab;
        var instance = new GameObject("Matcha Reservoir");
        try
        {
            Shape(instance.transform, "Jug", PrimitiveType.Cylinder, new Vector3(0, 0.38f, 0), new Vector3(0.45f, 0.38f, 0.45f), ceramic);
            Shape(instance.transform, "Matcha", PrimitiveType.Cylinder, new Vector3(0, 0.765f, 0), new Vector3(0.38f, 0.006f, 0.38f), green);
            Shape(instance.transform, "Handle", PrimitiveType.Cube, new Vector3(0.28f, 0.4f, 0), new Vector3(0.15f, 0.35f, 0.13f), ceramic);
            return PrefabUtility.SaveAsPrefabAsset(instance, path);
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }
    }
    private static void PrepareAnimation()
    {
        string folder = Root + "/Animations";
        ProjectAssetPaths.EnsureFolder(folder);
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + "/PrepareInteract.anim");
        if (clip == null)
        {
            var original = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/Project/Shared/Characters/Animations/Clips/rig_interact.anim");
            if (original == null) throw new InvalidOperationException("rig_interact is missing.");
            clip = UnityEngine.Object.Instantiate(original); clip.name = "Prepare Interact";
            var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AssetDatabase.CreateAsset(clip, folder + "/PrepareInteract.anim");
        }
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Project/Shared/Characters/Animations/Controllers/Player.controller");
        if (controller.layers.Any(layer => layer.name == RestaurantPreparationAnimation.LayerName)) return;
        controller.AddLayer(RestaurantPreparationAnimation.LayerName);
        var layers = controller.layers; var preparation = layers[layers.Length - 1];
        preparation.defaultWeight = 0; preparation.blendingMode = AnimatorLayerBlendingMode.Override;
        var state = preparation.stateMachine.AddState("Interact"); state.motion = clip; state.writeDefaultValues = false;
        preparation.stateMachine.defaultState = state;
        controller.layers = layers; EditorUtility.SetDirty(controller);
    }
    private static GameObject Shape(Transform root, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var shape = GameObject.CreatePrimitive(type); shape.name = name;
        shape.transform.SetParent(root, false); shape.transform.localPosition = position; shape.transform.localScale = scale;
        shape.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
        return shape;
    }
}
#endif
