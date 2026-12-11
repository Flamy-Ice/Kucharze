#if UNITY_EDITOR
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Runs dining rules in a temporary scene so the authored stock and tables are untouched.
public static class RestaurantDiningValidation
{
    [MenuItem("Tools/Kucharze/Restaurant/Validate Dining and Plates")]
    public static void CheckRules()
    {
        var previous = SceneManager.GetActiveScene(); var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            var catalog = AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
            var service = new GameObject("Fixture pool"); SceneManager.MoveGameObjectToScene(service, scene);
            var pool = service.AddComponent<RestaurantPlatePool>();
            RestaurantInteractionSetup.SetReference(pool, "cleanPlate", catalog.Find(5)); RestaurantInteractionSetup.SetReference(pool, "dirtyPlate", catalog.Find(14));
            RestaurantStation Station(string name, float x)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, name)), scene);
                instance.transform.position = new Vector3(1000 + x, 0, 1000); return instance.GetComponent<RestaurantStation>();
            }
            var rack = Station("PlateStack", 0); var table = Station("DiningTable", 5); var sink = Station("WashingSink", 10); var trash = Station("TrashBin", 15);
            var actor = new GameObject("Fixture actor"); SceneManager.MoveGameObjectToScene(actor, scene);
            var carrier = actor.AddComponent<RestaurantCarrier>(); RestaurantInteractionSetup.SetReference(carrier, "catalog", catalog); actor.AddComponent<RestaurantPreparationAction>();
            RestaurantDiningChecks.Run(carrier, pool, rack, table.GetComponent<RestaurantDiningTable>(), sink.GetComponent<RestaurantPreparationStation>(), trash, catalog.Find(7), catalog.Find(12));
        }
        finally { EditorSceneManager.CloseScene(scene, true); SceneManager.SetActiveScene(previous); }
    }
    public static void PrepareBatch()
    {
        RestaurantInteractionSetup.PrepareBatch();
        RestaurantInteractionValidation.CheckRules(); RestaurantCookingValidation.CheckRules(); RestaurantBurgerValidation.CheckRules();
        CheckRules();
    }
    public static void PlayBatch() { PrepareBatch(); EditorApplication.EnterPlaymode(); }
    public static void BuildAndPlayBatch() { PrepareBatch(); RestaurantInteractionSetup.BuildTest(); EditorApplication.EnterPlaymode(); }
    public static void BuildBatch() { PrepareBatch(); RestaurantInteractionSetup.BuildTest(); }
}
#endif
