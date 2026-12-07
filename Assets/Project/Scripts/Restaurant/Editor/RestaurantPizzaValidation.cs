#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Checks the new dish assets and scene separation before running the shared preparation workflow.
public static class RestaurantPizzaValidation
{
    [MenuItem("Tools/Kucharze/Restaurant/Validate Pizza Kitchen")]
    public static void CheckRules()
    {
        RestaurantPizzaRecipeValidation.Check();
        // The isolated dining fixture needs a saved active scene in a fresh batch editor.
        EditorSceneManager.OpenScene(ProjectAssetPaths.PizzaExampleScene);
        RestaurantDiningValidation.CheckRules();
        var catalog = AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
        var recipe = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(RestaurantPizzaSetup.Root + "/Definitions/DoughRolling.asset");
        Require(recipe != null && Mathf.Approximately(recipe.Duration, 1), "Expected a one-second rolling profile.");
        Require(recipe.TryGetResult(new RestaurantItem(1, catalog.Find(15)), catalog, out var output) && output == catalog.Find(16), "Dough rolling pair is missing.");
        for (int id = 1; id <= 16; id++) if (id != 15)
                Require(!recipe.Supports(new RestaurantItem((ulong)(100 + id), catalog.Find(id)), catalog), "A different ingredient could be rolled.");
        Require(AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectAssetPaths.GameScenes + "/Gameplay.unity") == null, "Old Gameplay scene still exists.");
        Require(AssetDatabase.AssetPathToGUID(ProjectAssetPaths.BurgerExampleScene) != AssetDatabase.AssetPathToGUID(ProjectAssetPaths.PizzaExampleScene), "Scene copies share a GUID.");
        foreach (string path in new[] { ProjectAssetPaths.PizzaExampleScene, ProjectAssetPaths.PizzaInteractionScene })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var roots = scene.GetRootGameObjects();
            Require(roots.SelectMany(root => root.GetComponentsInChildren<RestaurantDiningTable>()).Count() == 1
                && roots.Count(root => root.GetComponent<RestaurantPlatePool>() != null) == 1, "Pizza service is missing.");
            Require(roots.SelectMany(root => root.GetComponentsInChildren<RestaurantTile>()).Count() == 48, "Pizza room grid is incomplete.");
            Require(roots.SelectMany(root => root.GetComponentsInChildren<RestaurantPreparationStation>()).Single(work => work.Preparation.Input.Identifier == 15).Preparation == recipe, "Pizza rolling station has the wrong profile.");
            var workStations = roots.SelectMany(root => root.GetComponentsInChildren<RestaurantPreparationStation>()).ToArray();
            foreach (var station in roots.SelectMany(root => root.GetComponentsInChildren<RestaurantStation>()))
                if (station.Kind != RestaurantStationKind.IngredientSupply && station.Kind != RestaurantStationKind.Trash)
                    Require(station.GetComponent<RestaurantPreparationStation>()?.GetPreparation(new RestaurantItem(100, catalog.Find(21))) != null,
                        "Spreading is unavailable on " + station.name);
            var cutting = workStations.Single(work => work.GetPreparation(new RestaurantItem(100, catalog.Find(17))) != null);
            Require(cutting.GetPreparation(new RestaurantItem(100, catalog.Find(19)))?.Duration == 1.5f
                && cutting.GetPreparation(new RestaurantItem(100, catalog.Find(21)))?.Duration == 0.5f, "The shared board is missing a recipe.");
            Require(workStations.Single(work => work.Preparation.Input.Identifier == 26).Preparation.Duration == 1, "Chocolate preparation and pouring must share one station.");
            Require(roots.SelectMany(root => root.GetComponentsInChildren<RestaurantStove>()).Single().Cooking.Raw.Identifier == 25, "Pizza oven has the wrong recipe.");
        }
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerExampleScene);
        Require(UnityEngine.Object.FindObjectsByType<RestaurantDiningTable>().Length == 1 && UnityEngine.Object.FindObjectsByType<RestaurantPlatePool>().Length == 1,
            "Burger dining was changed during scene separation.");
        EditorSceneManager.OpenScene(ProjectAssetPaths.PizzaExampleScene);
        Debug.Log("PASS: pizza recipes, separate scene GUIDs, complete grids, pizza equipment/service and preserved Burger dining.");
    }
    public static void PlayBatch() { RestaurantPizzaSetup.Prepare(); CheckRules(); EditorApplication.EnterPlaymode(); }
    public static void BuildBatch() { RestaurantPizzaSetup.Prepare(); CheckRules(); RestaurantPizzaSetup.BuildTest(); }
    public static void BurgerRegressionBatch()
    {
        RestaurantBurgerValidation.CheckRules(); RestaurantCookingValidation.CheckRules();
        RestaurantMatchaValidation.CheckRules();
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerExampleScene);
        EditorApplication.EnterPlaymode();
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
