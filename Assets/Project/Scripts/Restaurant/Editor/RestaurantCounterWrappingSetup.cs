#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Makes ordinary worktops support the existing wrapping recipe without a special board or new runtime rules.
public static class RestaurantCounterWrappingSetup
{
    public static bool IsWorktop(GameObject root)
    {
        var station = root.GetComponent<RestaurantStation>();
        if (station == null || station.Catalog == null || root.GetComponent<RestaurantStove>() != null
            || root.GetComponent<RestaurantPreparationSupply>() != null
            || station.Kind != RestaurantStationKind.Counter && station.Kind != RestaurantStationKind.Preparation) return false;
        var preparation = root.GetComponent<RestaurantPreparationStation>()?.Preparation;
        return preparation == null || preparation.Input == null || preparation.Input.PlateState != RestaurantPlateState.Dirty;
    }
    public static void Configure(GameObject root)
    {
        foreach (var board in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Wrapping board" && t.parent != null && t.parent.name == "Kebab equipment").ToArray())
            Object.DestroyImmediate(board.gameObject);
        if (!IsWorktop(root)) return;
        var profile = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(ProjectAssetPaths.RestaurantAssets + "/Kebab/Definitions/KebabWrapping.asset");
        if (profile == null) return;
        var work = root.GetComponent<RestaurantPreparationStation>() ?? root.AddComponent<RestaurantPreparationStation>();
        var settings = new SerializedObject(work);
        var primary = settings.FindProperty("preparation"); var extras = settings.FindProperty("additionalPreparations");
        bool present = primary.objectReferenceValue == profile;
        for (int i = 0; i < extras.arraySize; i++) present |= extras.GetArrayElementAtIndex(i).objectReferenceValue == profile;
        if (!present)
        {
            if (primary.objectReferenceValue == null) primary.objectReferenceValue = profile;
            else { int index = extras.arraySize++; extras.GetArrayElementAtIndex(index).objectReferenceValue = profile; }
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        if (root.GetComponent<RestaurantPreparationView>() == null)
        {
            var view = new SerializedObject(root.AddComponent<RestaurantPreparationView>());
            view.FindProperty("progressLabel").stringValue = "PREPARING"; view.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    public static string[] Scenes => new[] { ProjectAssetPaths.BurgerExampleScene, ProjectAssetPaths.PizzaExampleScene, ProjectAssetPaths.KebabExampleScene,
        ProjectAssetPaths.BurgerRestaurantScene, ProjectAssetPaths.PizzaRestaurantScene, ProjectAssetPaths.KebabRestaurantScene,
        ProjectAssetPaths.RestaurantInteractionScene, ProjectAssetPaths.PizzaInteractionScene, ProjectAssetPaths.KebabInteractionScene };
    public static void ApplyBatch()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Project/Placeholders/Restaurant", ProjectAssetPaths.RestaurantAssets }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!IsWorktop(asset) && !asset.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Wrapping board")) continue;
            RestaurantDeliveredModelsSetup.Edit(path, Configure);
        }
        AssetDatabase.SaveAssets();
        foreach (string path in Scenes)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
            var scene = EditorSceneManager.OpenScene(path);
            foreach (var grid in Object.FindObjectsByType<RestaurantGrid>()) RestaurantLevelAuthoring.Rebuild(grid, false);
            EditorSceneManager.SaveScene(scene);
        }
        Debug.Log("PASS wrapping setup: ordinary worktops support spicy/magic wrapping; special wrapping boards removed.");
    }
}
#endif
