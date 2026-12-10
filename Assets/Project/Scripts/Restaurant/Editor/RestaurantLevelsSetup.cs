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

// Installs three online restaurant scenes and nine editable pacing profiles without copying scenes per duration.
public static class RestaurantLevelsSetup
{
    public const string Data = "Assets/Project/Gameplay/Restaurant/Levels";
    public static readonly string[] Scenes = { ProjectAssetPaths.BurgerRestaurantScene, ProjectAssetPaths.PizzaRestaurantScene, ProjectAssetPaths.KebabRestaurantScene };
    private static readonly string[] Families = { "Burger", "Pizza", "Kebab" };
    public static string ProbeBuild => Path.Combine(Path.GetTempPath(), "KucharzeRestaurantVariantsProbe", "RestaurantVariants.exe");
    public static void ApplyBatch()
    {
        ProjectAssetPaths.EnsureFolder(Data);
        const string old = "Assets/Project/Scenes/Levels/burger1.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(old) != null)
        {
            string guid = AssetDatabase.AssetPathToGUID(old);
            string error = AssetDatabase.MoveAsset(old, Scenes[0]);
            Require(string.IsNullOrEmpty(error) && AssetDatabase.AssetPathToGUID(Scenes[0]) == guid, "Could not preserve burger scene identity.");
        }
        for (int family = 0; family < 3; family++)
        {
            for (int variant = 0; variant < 3; variant++) CreateVariant(family, variant);
            bool created = AssetDatabase.LoadAssetAtPath<SceneAsset>(Scenes[family]) == null;
            if (created) Require(AssetDatabase.CopyAsset(Scenes[0], Scenes[family]), "Could not create " + Scenes[family]);
            var scene = EditorSceneManager.OpenScene(Scenes[family]);
            var grid = Object.FindAnyObjectByType<RestaurantGrid>();
            var shift = Object.FindAnyObjectByType<RestaurantServiceShift>();
            var variant3 = Variant(family, 0);
            RestaurantInteractionSetup.SetReference(shift, "defaultVariant", variant3);
            RestaurantInteractionSetup.SetReference(shift, "service", variant3.Service);
            if (family > 0)
            {
                string root = ProjectAssetPaths.RestaurantAssets + "/" + Families[family] + "/Definitions/";
                var dining = AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(root + Families[family] + "Dining.asset");
                Require(dining != null, "Missing dish-specific dining rules.");
                RestaurantInteractionSetup.SetReference(shift, "dining", dining);
                RestaurantInteractionSetup.SetReference(Object.FindAnyObjectByType<RestaurantGuestSchedule>(), "dining", dining);
                if (created || Environment.GetCommandLineArgs().Contains("-restaurant-rebuild-kitchens")) ConfigureEquipment(grid, family, ServiceTable(family));
            }
            RestaurantDiningSetup.ConfigureOnline(scene);
            RestaurantLevelAuthoring.Rebuild(grid, false);
            foreach (var rig in Object.FindObjectsByType<RestaurantCameraRig>()) { rig.RefreshRoomBounds(); rig.FrameNow(); }
            EditorSceneManager.SaveScene(scene);
        }
        ConfigureLobby();
        var build = EditorBuildSettings.scenes.Where(entry => entry.path != old && !Scenes.Contains(entry.path)).ToList();
        build.AddRange(Scenes.Select(path => new EditorBuildSettingsScene(path, true)));
        EditorBuildSettings.scenes = build.ToArray();
        AssetDatabase.SaveAssets(); ValidateBatch();
    }
    public static RestaurantLevelVariant Variant(int family, int variant) => AssetDatabase.LoadAssetAtPath<RestaurantLevelVariant>(
        Data + "/" + Families[family] + (3 + 2 * variant) + "Minutes.asset");
    private static void CreateVariant(int family, int index)
    {
        string prefix = Data + "/" + Families[family] + (3 + 2 * index) + "Minutes";
        var timing = AssetDatabase.LoadAssetAtPath<RestaurantServiceDefinition>(prefix + "Timing.asset");
        if (timing == null)
        {
            timing = ScriptableObject.CreateInstance<RestaurantServiceDefinition>();
            AssetDatabase.CreateAsset(timing, prefix + "Timing.asset");
            var data = new SerializedObject(timing);
            data.FindProperty("arrivalSeconds").floatValue = family == 0 ? 10 : family == 1 ? 24 - 2 * index : 22 - 2 * index;
            data.FindProperty("foodPatienceSeconds").floatValue = family == 0 ? 50 : family == 1 ? 90 - 5 * index : 80 - 5 * index;
            data.FindProperty("queuePatienceSeconds").floatValue = family == 0 ? 45 : 60;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        if (AssetDatabase.LoadAssetAtPath<RestaurantLevelVariant>(prefix + ".asset") != null) return;
        var profile = ScriptableObject.CreateInstance<RestaurantLevelVariant>(); AssetDatabase.CreateAsset(profile, prefix + ".asset");
        var settings = new SerializedObject(profile);
        settings.FindProperty("durationSeconds").floatValue = (3 + 2 * index) * 60;
        settings.FindProperty("service").objectReferenceValue = timing; settings.ApplyModifiedPropertiesWithoutUndo();
    }
    private static RestaurantObjectDefinition ServiceTable(int family)
    {
        string folder = family == 1 ? ProjectAssetPaths.PizzaPrefabs : ProjectAssetPaths.KebabPrefabs;
        string name = Families[family] + "ServiceDiningTable";
        string source = folder + "/" + Families[family] + "DiningTable.prefab", destination = folder + "/" + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(destination) == null)
            Require(AssetDatabase.CopyAsset(source, destination), "Missing restaurant table " + source);
        RestaurantDeliveredModelsSetup.Edit(destination, root => RestaurantInteractionSetup.SetReference(root.GetComponent<RestaurantDiningTable>(), "service", Variant(family, 0).Service));
        string path = Data + "/" + name + ".asset";
        var definition = RestaurantInteractionSetup.Asset<RestaurantObjectDefinition>(path);
        RestaurantInteractionSetup.SetReference(definition, "prefab", AssetDatabase.LoadAssetAtPath<GameObject>(destination));
        return definition;
    }
    private static void ConfigureEquipment(RestaurantGrid grid, int family, RestaurantObjectDefinition table)
    {
        string root = ProjectAssetPaths.RestaurantAssets + "/" + Families[family] + "/Definitions/";
        foreach (var tile in RestaurantLevelAuthoring.Tiles(grid))
        {
            int x = tile.Cell.x, z = tile.Cell.y;
            RestaurantObjectDefinition equipment = null;
            string name = null;
            if (x == -3 && (z == 3 || z == 0 || z == -2)) equipment = table;
            else if (x == 0 && (z == 0 || z == 1)) name = family == 1 ? "PizzaCounter" : "KebabCounter";
            else if (x == 2 && z == 1) name = family == 1 ? "PizzaPlateRack" : "KebabPlateRack";
            else if (z == 4 && x >= 1 && x <= 5)
                name = (family == 1 ? new[] { "DoughSupply", "TomatoSupply", "CheeseSupply", "PizzaOven", "ChocolateCounter" }
                    : new[] { "TortillaSupply", "MeatSpit", "SaladSupply", "KebabWarmer", "KebabChocolateStation" })[x - 1];
            else if (x == 5 && z >= 0 && z <= 2)
                name = (family == 1 ? new[] { "PizzaCounter", "RollingCounter", "PreparationCounter" }
                    : new[] { "HotSauceStation", "MagicCauldron", "KebabCounter" })[z];
            else if (z == -3 && (x == 1 || x == 4)) name = family == 1 ? "PizzaCounter" : "KebabCounter";
            else if (z == -3 && x == 2) name = family == 1 ? "PizzaSink" : "KebabSink";
            else if (z == -3 && x == 3) equipment = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(ProjectAssetPaths.RestaurantAssets + "/Definitions/TrashBin.asset");
            if (name != null)
            {
                string path = root + name + ".asset";
                equipment = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(path);
                Require(equipment != null, "Missing equipment: " + path);
            }
            RestaurantInteractionSetup.SetReference(tile, "equipment", equipment);
            var data = new SerializedObject(tile);
            data.FindProperty("quarterTurns").intValue = equipment == table ? 0 : z == 4 ? 0 : x == 5 ? 1 : z == -3 ? 2 : 0;
            data.FindProperty("equipmentOffset").vector3Value = Vector3.zero; data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    internal static void ConfigureLobby()
    {
        RestaurantDeliveredModelsSetup.Edit(ProjectAssetPaths.NetworkPrefabs + "/LobbySession.prefab", root =>
        {
            var session = new SerializedObject(root.GetComponent<LobbySession>());
            session.FindProperty("gameScene").stringValue = Scenes[0]; session.ApplyModifiedPropertiesWithoutUndo();
            var settings = new SerializedObject(root.GetComponent<LobbyLevelSelection>());
            var levels = settings.FindProperty("levels"); levels.arraySize = 9;
            for (int i = 0; i < 9; i++)
            {
                var item = levels.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("title").stringValue = Families[i / 3] + " " + (3 + 2 * (i % 3)) + " min";
                item.FindPropertyRelative("scenePath").stringValue = Scenes[i / 3];
                item.FindPropertyRelative("variant").objectReferenceValue = Variant(i / 3, i % 3);
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
        });
    }
    public static void ValidateBatch()
    {
        foreach (string path in Scenes)
        {
            EditorSceneManager.OpenScene(path);
            Require(Object.FindObjectsByType<PlayerContext>().Length == 0 && Object.FindObjectsByType<NetworkManager>().Length == 0, "Level contains test players/connections.");
            Require(Object.FindObjectsByType<RestaurantDiningTable>().Length == 3, "Missing restaurant dining room.");
            var layout = Object.FindAnyObjectByType<LobbyLayout>();
            for (int slot = 0; slot < 4; slot++) Require(layout != null && layout.TryGetSpawn(slot, out _), "Missing spawn.");
            foreach (var station in Object.FindObjectsByType<RestaurantStation>()) Require(station.GetComponent<RestaurantStationNetwork>() != null, "Missing station network adapter.");
            Require(RestaurantLevelAuthoring.Validate(Object.FindAnyObjectByType<RestaurantGrid>()).Count == 0, "Invalid restaurant grid.");
            Require(Object.FindAnyObjectByType<RestaurantServiceShift>().Variant != null, "Missing default variant.");
            Debug.Log("PASS saved restaurant: " + path);
        }
        var selection = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.NetworkPrefabs + "/LobbySession.prefab").GetComponent<LobbyLevelSelection>();
        for (int i = 0; i < 9; i++)
        {
            Require(selection.GetScenePath(i) == Scenes[i / 3] && selection.GetVariant(i) == Variant(i / 3, i % 3), "Incorrect lobby variant.");
            Require(Mathf.Approximately(selection.GetVariant(i).DurationSeconds, (3 + 2 * (i % 3)) * 60), "Incorrect duration.");
        }
        Debug.Log("PASS nine variants: three scenes with independent 180/300/420-second profiles.");
    }
    public static void BuildProbeBatch()
    {
        ValidateBatch();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ProjectAssetPaths.LobbyScene }.Concat(Scenes).ToArray(),
            locationPathName = ProbeBuild, target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development });
        Require(report.summary.result == BuildResult.Succeeded, "Variant test build failed.");
    }
    public static void ApplyAndBuildProbeBatch() { ApplyBatch(); BuildProbeBatch(); }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
