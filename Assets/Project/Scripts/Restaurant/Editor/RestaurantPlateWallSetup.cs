#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Saves the spawn-side plate rack and consistent restaurant wall barriers without changing their artwork.
public static class RestaurantPlateWallSetup
{
    private static readonly string[] Scenes = { ProjectAssetPaths.BurgerExampleScene, ProjectAssetPaths.BurgerRestaurantScene,
        ProjectAssetPaths.PizzaExampleScene, ProjectAssetPaths.KebabExampleScene };
    public static void ApplyBatch()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:RestaurantWallDefinition", new[] { "Assets/Project/Gameplay" }))
        {
            var definition = AssetDatabase.LoadAssetAtPath<RestaurantWallDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            string path = AssetDatabase.GetAssetPath(definition.Prefab);
            if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
            RestaurantDeliveredModelsSetup.Edit(path, root => RestaurantWallCollisionAuthoring.Apply(root.transform, definition.AuthoredLength, false));
        }
        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var grid = Object.FindAnyObjectByType<RestaurantGrid>();
            if (path == ProjectAssetPaths.BurgerRestaurantScene)
            {
                var tiles = RestaurantLevelAuthoring.Tiles(grid);
                var rack = tiles.Single(tile => tile.Equipment != null && tile.Equipment.Prefab.GetComponent<RestaurantPlateRack>() != null);
                var destination = tiles.Single(tile => tile.Cell == new Vector2Int(2, 1));
                if (rack != destination)
                {
                    Require(destination.Equipment == null, "The spawn-side tile is occupied; refusing to overwrite authored equipment.");
                    RestaurantInteractionSetup.SetReference(destination, "equipment", rack.Equipment);
                    RestaurantInteractionSetup.SetReference(rack, "equipment", null);
                }
            }
            RestaurantLevelAuthoring.Rebuild(grid, false);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets(); ValidateBatch();
    }
    public static void ValidateBatch()
    {
        foreach (string path in Scenes)
        {
            EditorSceneManager.OpenScene(path);
            var grid = Object.FindAnyObjectByType<RestaurantGrid>();
            foreach (Transform wall in grid.GeneratedWalls)
            {
                var enabled = wall.GetComponentsInChildren<Collider>(true).Where(c => c.enabled).ToArray();
                Require(enabled.Length == 1 && enabled[0].transform == wall && !enabled[0].isTrigger, "Wall has inconsistent collision: " + wall.name);
                Require(Mathf.Abs(enabled[0].bounds.size.y - RestaurantWallDefinition.CollisionHeight) < .001f, "Incorrect wall height.");
            }
            Require(RestaurantLevelAuthoring.Validate(grid).Count == 0, "Invalid restaurant tiles.");
            var pool = Object.FindAnyObjectByType<RestaurantPlatePool>();
            Require(pool.Capacity == 10 && pool.CleanPlate != null && pool.DirtyPlate != null, "Invalid initial plate setup.");
            if (path == ProjectAssetPaths.BurgerRestaurantScene)
            {
                var rack = RestaurantLevelAuthoring.Tiles(grid).Single(tile => tile.Equipment != null && tile.Equipment.Prefab.GetComponent<RestaurantPlateRack>() != null);
                Require(rack.Cell == new Vector2Int(2, 1), "Rack is not by the spawns.");
                BurgerRestaurantSetup.Validate();
            }
            Debug.Log("PASS plate/wall saved configuration: " + path);
        }
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    public static void PlayWallsBatch()
    {
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerExampleScene);
        EditorApplication.EnterPlaymode();
    }
}
#endif
