#if UNITY_EDITOR
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Creates one reusable trash station and places it on an unused tile in each example.
public static class RestaurantTrashSetup
{
    public static RestaurantObjectDefinition PrepareAssets(RestaurantItemCatalog catalog)
    {
        string root = RestaurantInteractionSetup.Root;
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "TrashBin");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var instance = new GameObject("TrashBin");
            Material metal = RestaurantInteractionSetup.Material("TrashMetal", new Color(0.25f, 0.4f, 0.42f));
            Material hole = RestaurantInteractionSetup.Material("TrashOpening", new Color(0.035f, 0.045f, 0.04f));
            RestaurantInteractionSetup.Block(instance.transform, "Bin", new Vector3(0, 0.55f, 0), new Vector3(1.05f, 1.1f, 1.05f), metal, true);
            RestaurantInteractionSetup.Block(instance.transform, "Rim", new Vector3(0, 1.12f, 0), new Vector3(1.2f, 0.14f, 1.2f), metal, false);
            RestaurantInteractionSetup.Block(instance.transform, "Opening", new Vector3(0, 1.195f, 0), new Vector3(0.86f, 0.02f, 0.86f), hole, false);
            for (int stripe = -1; stripe <= 1; stripe++)
                RestaurantInteractionSetup.Block(instance.transform, "Front stripe", new Vector3(stripe * 0.25f, 0.55f, -0.53f), new Vector3(0.035f, 0.65f, 0.025f), hole, false);
            var station = instance.AddComponent<RestaurantStation>();
            RestaurantInteractionSetup.SetReference(station, "catalog", catalog);
            var settings = new SerializedObject(station); settings.FindProperty("kind").enumValueIndex = (int)RestaurantStationKind.Trash; settings.ApplyModifiedPropertiesWithoutUndo();
            prefab = PrefabUtility.SaveAsPrefabAsset(instance, path); Object.DestroyImmediate(instance);
        }
        var definition = RestaurantInteractionSetup.Asset<RestaurantObjectDefinition>(root + "/Definitions/TrashBin.asset");
        RestaurantInteractionSetup.SetReference(definition, "prefab", prefab);
        return definition;
    }
    public static bool UpgradeTiles(RestaurantGrid grid, RestaurantObjectDefinition trash)
    {
        var tiles = RestaurantLevelAuthoring.Tiles(grid).ToArray();
        if (trash == null || tiles.Any(tile => tile.Equipment == trash)) return false;
        var destination = tiles.Where(tile => tile.Equipment == null).OrderByDescending(tile => tile.Cell.y).ThenByDescending(tile => tile.Cell.x).FirstOrDefault();
        if (destination == null) return false;
        RestaurantInteractionSetup.SetReference(destination, "equipment", trash);
        return true;
    }
}
#endif
