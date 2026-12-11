#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Checks saved kitchen worktops against the two-metre grid, including rotated neighbouring modules.
public static class RestaurantEquipmentFitValidation
{
    public static void ApplyAndValidateBatch()
    {
        RestaurantAtlasModelsSetup.ApplyBatch();
        int checkedModules = 0;
        Bounds? referenceBody = null;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ProjectAssetPaths.LevelBuildingPrefabs,
            ProjectAssetPaths.RestaurantPrefabs, ProjectAssetPaths.PizzaPrefabs, ProjectAssetPaths.KebabPrefabs }
            .SelectMany(ProjectAssetPaths.PrefabFolders).Distinct().ToArray()))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var board = root.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r =>
                    r.name == "top_blank" || r.name == "top_sink" || r.name == "top_stove");
                if (board == null) continue;
                Bounds bounds = RestaurantDeliveredModelsSetup.BoundsIn(root.transform, board.gameObject);
                Require(Mathf.Abs(bounds.min.x + 1) < .001f && Mathf.Abs(bounds.max.x - 1) < .001f &&
                    Mathf.Abs(bounds.min.z + 1) < .001f && Mathf.Abs(bounds.max.z - 1) < .001f, path + " worktop footprint");
                var body = board.transform.parent.GetComponentsInChildren<Renderer>(true).Single(r => r.name == "Body");
                Bounds currentBody = RestaurantDeliveredModelsSetup.BoundsIn(root.transform, body.gameObject);
                if (referenceBody.HasValue)
                    Require(Mathf.Abs(referenceBody.Value.min.y - currentBody.min.y) < .001f &&
                        Mathf.Abs(referenceBody.Value.max.y - currentBody.max.y) < .001f, path + " cabinet height");
                else referenceBody = currentBody;
                // Rotating a neighbour must preserve both shared grid edges, independent of drawer direction.
                for (int turns = 0; turns < 4; turns++)
                {
                    root.transform.rotation = Quaternion.Euler(0, turns * 90, 0);
                    Bounds world = board.bounds;
                    Require(Mathf.Abs(world.min.x + 1) < .001f && Mathf.Abs(world.max.x - 1) < .001f &&
                        Mathf.Abs(world.min.z + 1) < .001f && Mathf.Abs(world.max.z - 1) < .001f, path + " rotated edge");
                }
                checkedModules++;
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        Require(checkedModules >= 6, "Expected modular kitchen prefabs");
        Debug.Log("PASS kitchen seams: " + checkedModules + " saved modules have centred 2x2 m worktops, matching cabinet heights and all four rotations.");
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
#endif
