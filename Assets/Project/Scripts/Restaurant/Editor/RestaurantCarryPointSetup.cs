#if UNITY_EDITOR
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Saves a movable carry point on each player's visual model, away from animated head bones.
public static class RestaurantCarryPointSetup
{
    public static void Prepare(RestaurantCarrier carrier)
    {
        var settings = new SerializedObject(carrier);
        var offsetProperty = settings.FindProperty("carryOffset");
        if (IsPreviousDefault(offsetProperty.vector3Value))
        { offsetProperty.vector3Value = new Vector3(0, 0.12f, 0.85f); settings.ApplyModifiedPropertiesWithoutUndo(); }
        if (carrier.CarryPoint != null)
        {
            var carryPoint = carrier.CarryPoint;
            Vector3 offset = Quaternion.Inverse(carryPoint.rotation) * (carryPoint.position - carrier.transform.position);
            if (IsPreviousDefault(offset))
            {
                carryPoint.position += Vector3.up * (0.12f - offset.y);
                if (PrefabUtility.IsPartOfPrefabInstance(carryPoint)) PrefabUtility.RecordPrefabInstancePropertyModifications(carryPoint);
            }
            return;
        }
        var rotation = carrier.GetComponent<PlayerRotation>();
        Transform visual = rotation != null ? rotation.ResolvedModel : null;
        if (visual == null) return;
        var point = visual.Find("CarryPoint");
        if (point == null)
        {
            point = new GameObject("CarryPoint").transform;
            point.SetParent(visual, false);
            Vector3 offset = settings.FindProperty("carryOffset").vector3Value;
            Quaternion facing = Quaternion.LookRotation(carrier.Facing, Vector3.up);
            point.SetPositionAndRotation(carrier.transform.position + facing * offset, facing);
        }
        RestaurantInteractionSetup.SetReference(carrier, "carryPoint", point);
    }
    private static bool IsPreviousDefault(Vector3 offset) => Vector3.Distance(offset, new Vector3(0, -0.22f, 0.85f)) < 0.001f
        || Vector3.Distance(offset, new Vector3(0, -0.04f, 0.85f)) < 0.001f;
    public static void UpgradeExamples()
    {
        string path = ProjectAssetPaths.RestaurantTestPlayer;
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try { Prepare(prefab.GetComponent<RestaurantCarrier>()); PrefabUtility.SaveAsPrefabAsset(prefab, path); }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        foreach (string scenePath in new[] { ProjectAssetPaths.BurgerExampleScene, ProjectAssetPaths.PizzaExampleScene })
        {
            var scene = EditorSceneManager.OpenScene(scenePath);
            foreach (var root in scene.GetRootGameObjects())
                foreach (var carrier in root.GetComponentsInChildren<RestaurantCarrier>(true)) Prepare(carrier);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
#endif
