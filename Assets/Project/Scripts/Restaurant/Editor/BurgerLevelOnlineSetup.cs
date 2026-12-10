#if UNITY_EDITOR && KUCHARZE_ONLINE
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Promotes the existing restaurant to the first online level, preserving its scene GUID and authored layout.
public static class BurgerLevelOnlineSetup
{
    private const string PreviousScene = "Assets/Project/Placeholders/Scenes/Restaurant/BurgerRestaurant.unity";
    public static string ProbeBuild => Path.Combine(Path.GetTempPath(), "KucharzeBurger1Probe", "Burger1Probe.exe");

    public static void ApplyBatch()
    {
        ProjectAssetPaths.EnsureFolder(ProjectAssetPaths.ReadyLevelScenes);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PreviousScene) != null)
        {
            string guid = AssetDatabase.AssetPathToGUID(PreviousScene);
            string error = AssetDatabase.MoveAsset(PreviousScene, ProjectAssetPaths.BurgerRestaurantScene);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
            Require(AssetDatabase.AssetPathToGUID(ProjectAssetPaths.BurgerRestaurantScene) == guid, "Scene GUID changed.");
        }
        ConfigurePlayer();
        ConfigureSelection();
        var scene = EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene);
        foreach (var player in Object.FindObjectsByType<PlayerContext>()) Object.DestroyImmediate(player.gameObject);
        var markers = scene.GetRootGameObjects().Single(root => root.name.StartsWith("Chef Spawn Markers", StringComparison.Ordinal));
        markers.name = "Chef Spawn Markers";
        var layout = markers.GetComponent<LobbyLayout>() ?? markers.AddComponent<LobbyLayout>();
        var settings = new SerializedObject(layout);
        var spawns = settings.FindProperty("roomSpawns"); spawns.arraySize = 4;
        for (int i = 0; i < 4; i++) spawns.GetArrayElementAtIndex(i).objectReferenceValue = markers.transform.GetChild(i);
        settings.ApplyModifiedPropertiesWithoutUndo();
        RestaurantDiningSetup.ConfigureOnline(scene);
        RestaurantLevelAuthoring.Rebuild(Object.FindAnyObjectByType<RestaurantGrid>(), false);
        EditorSceneManager.SaveScene(scene);
        var scenes = EditorBuildSettings.scenes.Where(entry => entry.path != PreviousScene && entry.path != ProjectAssetPaths.BurgerRestaurantScene).ToList();
        scenes.Add(new EditorBuildSettingsScene(ProjectAssetPaths.BurgerRestaurantScene, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene);
        ValidateBatch();
    }
    private static void ConfigurePlayer()
    {
        RestaurantDeliveredModelsSetup.Edit(ProjectAssetPaths.LobbyPlayer, root =>
        {
            var catalog = AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(ProjectAssetPaths.RestaurantAssets + "/Definitions/IngredientCatalog.asset");
            Require(catalog != null, "Missing burger catalog.");
            RestaurantInteractionSetup.AddPlayerComponents(root, catalog);
            if (root.GetComponent<RestaurantPlayerInteractionNetwork>() == null) root.AddComponent<RestaurantPlayerInteractionNetwork>();
            if (root.GetComponent<RestaurantCameraTarget>() == null) root.AddComponent<RestaurantCameraTarget>();
        });
    }
    private static void ConfigureSelection()
    {
        RestaurantLevelsSetup.ConfigureLobby();
    }
    public static void ValidateBatch()
    {
        var scene = EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene);
        Require(!Object.FindObjectsByType<PlayerContext>().Any(), "A local test player remains.");
        Require(!Object.FindObjectsByType<NetworkManager>().Any(), "The level must reuse the persistent lobby connection.");
        var layout = Object.FindAnyObjectByType<LobbyLayout>();
        for (int i = 0; i < 4; i++) Require(layout != null && layout.TryGetSpawn(i, out _), "Missing chef spawn.");
        foreach (var station in Object.FindObjectsByType<RestaurantStation>())
            Require(station.GetComponent<RestaurantStationNetwork>() != null && station.GetComponent<NetworkObject>() != null, "Station lacks networking: " + station.name);
        Require(Object.FindAnyObjectByType<RestaurantDiningServiceNetwork>() != null, "Missing networked service.");
        Require(EditorBuildSettings.scenes.Any(entry => entry.enabled && entry.path == scene.path), "Level not enabled in build.");
        Require(RestaurantLevelAuthoring.Validate(Object.FindAnyObjectByType<RestaurantGrid>()).Count == 0, "Invalid restaurant tiles.");
        Debug.Log("PASS burger1: saved online level, no local player, four spawns, networked equipment/service and enabled build entry.");
    }
    public static void BuildProbeBatch()
    {
        ValidateBatch();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { ProjectAssetPaths.LobbyScene, ProjectAssetPaths.BurgerRestaurantScene },
            locationPathName = ProbeBuild, target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development
        });
        Require(report.summary.result == BuildResult.Succeeded, "Online probe build failed.");
    }
    public static void ValidateRebuildBatch()
    {
        ValidateBatch();
        var grid = Object.FindAnyObjectByType<RestaurantGrid>();
        var tile = RestaurantLevelAuthoring.Tiles(grid).First(t => t.Equipment != null && t.Equipment.Prefab.GetComponent<RestaurantStation>() != null);
        var original = tile.Equipment;
        try
        {
            RestaurantInteractionSetup.SetReference(tile, "equipment", null);
            RestaurantLevelAuthoring.Rebuild(grid, false);
            RestaurantInteractionSetup.SetReference(tile, "equipment", original);
            RestaurantLevelAuthoring.Rebuild(grid, false);
            foreach (var station in Object.FindObjectsByType<RestaurantStation>())
                Require(station.GetComponent<RestaurantStationNetwork>() != null, "Regenerated equipment lost its adapter.");
            Debug.Log("PASS burger1 rebuild: removed/recreated equipment retains networking without changing offline prefabs.");
        }
        finally { EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene); }
        ValidateBatch();
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
