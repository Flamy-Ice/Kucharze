#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Builds a separate editable restaurant while preserving the original burger mechanics example.
public static class BurgerRestaurantSetup
{
    private const string Visuals = "Assets/Project/Placeholders/Restaurant/BurgerRestaurant";
    private const string Definitions = "Assets/Project/Gameplay/Restaurant/BurgerRestaurant";

    [MenuItem("Tools/Kucharze/Restaurant/Create Burger Restaurant")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectAssetPaths.BurgerRestaurantScene) != null)
            throw new InvalidOperationException("BurgerRestaurant already exists. Open it; this tool never replaces your work.");
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.CopyAsset(ProjectAssetPaths.BurgerExampleScene, ProjectAssetPaths.BurgerRestaurantScene))
            throw new InvalidOperationException("Could not copy the burger example.");
        var scene = EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene);
        var grid = Object.FindAnyObjectByType<RestaurantGrid>();
        grid.name = "Restaurant - Editable Tiles";
        // Keep the grid component so the copied camera retains its serialized room reference.
        foreach (Transform child in grid.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        Floor("DiningCream", new Color(0.76f, 0.65f, 0.45f));
        Floor("DiningClay", new Color(0.51f, 0.29f, 0.19f));
        var partition = Partition();
        for (int z = -3; z <= 4; z++)
        for (int x = -5; x <= 5; x++)
        {
            var tile = new GameObject($"Tile_{x}_{z}").AddComponent<RestaurantTile>();
            tile.transform.SetParent(grid.transform, false);
            tile.transform.localPosition = grid.CellToLocal(new Vector2Int(x, z));
            ConfigureTile(tile, partition);
        }
        RestaurantLevelAuthoring.Rebuild(grid, false);
        var decor = new GameObject("Architecture and Wayfinding"); decor.transform.SetParent(grid.transform, false);
        var green = Material("Leaves", new Color(0.14f, 0.3f, 0.17f));
        var pot = Material("PlantPot", new Color(0.58f, 0.27f, 0.16f));
        foreach (int side in new[] { -1, 1 })
        {
            Block("Planter", decor.transform, new Vector3(-9.7f, .3f, side < 0 ? -6 : 7.7f), new Vector3(.65f, .6f, .65f), pot);
            Block("Foliage", decor.transform, new Vector3(-9.7f, .95f, side < 0 ? -6 : 7.7f), new Vector3(.85f, .8f, .85f), green);
        }
        var spawns = new GameObject("Chef Spawn Markers - no extra players");
        for (int i = 0; i < 4; i++)
        {
            var marker = new GameObject("Chef Spawn " + (i + 1)); marker.transform.SetParent(spawns.transform);
            marker.transform.position = Spawn(i);
        }
        var player = Object.FindObjectsByType<RestaurantCarrier>().Single();
        player.transform.position = spawns.transform.GetChild(0).position;
        foreach (var rig in Object.FindObjectsByType<RestaurantCameraRig>()) { rig.RefreshRoomBounds(); rig.FrameNow(); }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Validate();
    }

    private static string Equipment(int x, int z)
    {
        if (x == 0 && IsPass(z)) return "InteractionCounter";
        if (z == 4 && x == 1) return "MeatFridge";
        if (z == 4 && (x == 2 || x == 3)) return "CookingStove";
        if (z == 4 && x == 4) return "BunSupply";
        if (x == 5 && (z == 1 || z == 2 || z == 4)) return "InteractionCounter";
        if (x == 5 && z == 0) return "MatchaStation";
        if (z == 1 && x == 2) return "PlateStack";
        if (z == -3 && x == 2) return "WashingSink";
        if (z == -3 && x == 3) return "TrashBin";
        if (x == -3 && (z == 3 || z == 0 || z == -2)) return "DiningTable";
        return null;
    }

    private static bool IsPass(int z) => z == 0 || z == 1;
    private static Vector3 Spawn(int index) => new Vector3(index % 2 == 0 ? 4 : 6, 1.08f, index < 2 ? 0 : 4);

    private static void ConfigureTile(RestaurantTile tile, RestaurantWallDefinition partition)
    {
        // The door is the only walkable edge; counters fill the other openings in the wall.
        int x = Mathf.RoundToInt(tile.transform.localPosition.x / tile.Grid.CellSize);
        int z = Mathf.RoundToInt(tile.transform.localPosition.z / tile.Grid.CellSize);
        var data = new SerializedObject(tile);
        string equipment = Equipment(x, z);
        var serviceTable = equipment == "DiningTable" ? AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Definitions + "/ServiceDiningTable.asset") : null;
        data.FindProperty("equipment").objectReferenceValue = serviceTable != null ? serviceTable : equipment == null ? null : Load<RestaurantObjectDefinition>(
            ProjectAssetPaths.RestaurantAssets + "/Definitions/" + equipment + ".asset");
        data.FindProperty("quarterTurns").intValue = equipment == "DiningTable" ? 0 : x == 5 ? 3 : z == 4 ? 2 : z == -3 ? 0 : 1;
        data.FindProperty("equipmentOffset").vector3Value = Vector3.zero;
        string wallRoot = ProjectAssetPaths.LevelBuildingAssets + "/Definitions/";
        data.FindProperty("north").objectReferenceValue = z == 4 ? Load<RestaurantWallDefinition>(wallRoot + "HighWall.asset") : null;
        data.FindProperty("south").objectReferenceValue = z == -3 ? Load<RestaurantWallDefinition>(wallRoot + "LowWall.asset") : null;
        if (x == -1 && z == -3 && tile.Grid.transform.Find("Outside Waiting Area") != null) data.FindProperty("south").objectReferenceValue = null;
        data.FindProperty("east").objectReferenceValue = x == 5 ? Load<RestaurantWallDefinition>(wallRoot + "SideWall.asset") : null;
        data.FindProperty("west").objectReferenceValue = x == -5 ? Load<RestaurantWallDefinition>(wallRoot + "SideWall.asset")
            : x == 0 && z != -1 && !IsPass(z) ? partition : null;
        data.FindProperty("floor").objectReferenceValue = x < 0
            ? Load<RestaurantFloorDefinition>(Definitions + (x == -5 || z == -3 ? "/DiningClay.asset" : "/DiningCream.asset"))
            : Load<RestaurantFloorDefinition>(wallRoot + ((x + z) % 2 == 0 ? "FloorA.asset" : "FloorB.asset"));
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // This explicit revision updates only the approved scene and keeps its GUID and services.
    public static void ApplyLayoutBatch()
    {
        var scene = EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene);
        var grid = Object.FindAnyObjectByType<RestaurantGrid>();
        var partition = Partition();
        foreach (var tile in RestaurantLevelAuthoring.Tiles(grid))
        {
            if (tile.Cell.x < -5 || tile.Cell.x > 5 || tile.Cell.y < -3 || tile.Cell.y > 4) Object.DestroyImmediate(tile.gameObject);
            else ConfigureTile(tile, partition);
        }
        var decor = grid.transform.Find("Architecture and Wayfinding");
        if (decor != null)
        {
            string[] oldNames = { "Pass fascia", "SERVICE", "SERVICE board", "DISH RETURN", "DISH RETURN board", "BURGER HOUSE", "BURGER HOUSE board" };
            foreach (Transform child in decor.Cast<Transform>().ToArray())
                if (oldNames.Contains(child.name)) Object.DestroyImmediate(child.gameObject);
        }
        if (decor != null)
        {
            int planter = 0, foliage = 0;
            foreach (Transform child in decor)
            {
                if (child.name == "Planter") child.localPosition = new Vector3(-9.7f, .3f, planter++ == 0 ? -6 : 7.7f);
                if (child.name == "Foliage") child.localPosition = new Vector3(-9.7f, .95f, foliage++ == 0 ? -6 : 7.7f);
            }
        }
        var markers = grid.gameObject.scene.GetRootGameObjects().Single(root => root.name.StartsWith("Chef Spawn Markers", StringComparison.Ordinal));
        for (int i = 0; i < markers.transform.childCount; i++) markers.transform.GetChild(i).position = Spawn(i);
        var localPlayer = Object.FindObjectsByType<RestaurantCarrier>().SingleOrDefault();
        if (localPlayer != null) localPlayer.transform.position = Spawn(0);
        RestaurantLevelAuthoring.Rebuild(grid, false);
        foreach (var rig in Object.FindObjectsByType<RestaurantCameraRig>()) { rig.RefreshRoomBounds(); rig.FrameNow(); }
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene); Validate();
    }

    private static RestaurantWallDefinition Partition()
    {
        string path = Definitions + "/PartitionWall.asset";
        var existing = AssetDatabase.LoadAssetAtPath<RestaurantWallDefinition>(path);
        if (existing != null) return existing;
        ProjectAssetPaths.EnsureFolder(Definitions); ProjectAssetPaths.EnsureFolder(Visuals);
        var root = new GameObject("PartitionWall");
        Block("Wall", root.transform, new Vector3(0, .8f, 0), new Vector3(2, 1.6f, .18f), Material("PartitionGreen", new Color(.25f, .48f, .41f)));
        Block("Cap", root.transform, new Vector3(0, 1.64f, 0), new Vector3(2, .08f, .24f), Material("PartitionCap", new Color(.95f, .85f, .64f)));
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Visuals + "/PartitionWall.prefab"); Object.DestroyImmediate(root);
        var definition = ScriptableObject.CreateInstance<RestaurantWallDefinition>();
        var data = new SerializedObject(definition); data.FindProperty("prefab").objectReferenceValue = prefab; data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(definition, path); return definition;
    }

    [MenuItem("Tools/Kucharze/Restaurant/Validate Burger Restaurant")]
    public static void Validate()
    {
        var grid = Object.FindAnyObjectByType<RestaurantGrid>();
        var tiles = RestaurantLevelAuthoring.Tiles(grid);
        Require(tiles.Length == 88 && tiles.Select(t => t.Cell).Distinct().Count() == 88, "Expected 88 unique cells.");
        Require(RestaurantLevelAuthoring.Validate(grid).Count == 0, "Tile authoring validation failed.");
        Require(Object.FindObjectsByType<RestaurantDiningTable>().Length == 3, "Expected three dining tables.");
        Require(Object.FindObjectsByType<RestaurantPlatePool>().Single().Capacity == 10, "Expected one ten-plate pool.");
        Require(Object.FindObjectsByType<RestaurantGuestSchedule>().Length == 1, "Expected one guest schedule.");
        bool online = Object.FindAnyObjectByType<LobbyLayout>() != null;
        Require(Object.FindObjectsByType<RestaurantCarrier>().Length == (online ? 0 : 1), "Unexpected scene-authored player count.");
        foreach (var root in grid.gameObject.scene.GetRootGameObjects())
        foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0, "Missing scene script.");
        // Flood walkable edges, respecting tile walls and counter footprints.
        var open = tiles.Where(t => t.Equipment == null).Select(t => t.Cell).ToHashSet();
        var visited = new System.Collections.Generic.HashSet<Vector2Int>();
        var queue = new System.Collections.Generic.Queue<Vector2Int>(); queue.Enqueue(new Vector2Int(2, 0));
        while (queue.Count > 0)
        {
            var cell = queue.Dequeue(); if (!open.Contains(cell) || !visited.Add(cell)) continue;
            for (int side = 0; side < 4; side++)
            {
                var direction = new[] { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left }[side];
                var next = cell + direction;
                var a = tiles.Single(t => t.Cell == cell);
                var b = tiles.FirstOrDefault(t => t.Cell == next);
                if (b != null && a.Wall((RestaurantSide)side) == null && b.Wall((RestaurantSide)((side + 2) % 4)) == null) queue.Enqueue(next);
            }
        }
        Require(visited.Count == open.Count, "An empty cell is isolated.");
        var crossings = tiles.Where(t => t.Cell.x == 0 && t.Equipment == null && t.Wall(RestaurantSide.West) == null).ToArray();
        Require(crossings.Length == 1 && crossings[0].Cell.y == -1, "Expected one kitchen/dining doorway.");
        Debug.Log("PASS burger restaurant: 88 touching cells, connected rooms, three tables, one doorway, ten plates, valid player setup, no missing scripts.");
    }

    public static void PlayBatch()
    {
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene);
        Validate(); EditorApplication.EnterPlaymode();
    }
    public static void ApplyAndPlayBatch()
    {
        ApplyLayoutBatch();
        PlayBatch();
    }
    private static RestaurantFloorDefinition Floor(string name, Color color)
    {
        ProjectAssetPaths.EnsureFolder(Definitions); ProjectAssetPaths.EnsureFolder(Visuals);
        var root = new GameObject(name);
        Block("Surface", root.transform, new Vector3(0, -.1f, 0), new Vector3(2, .2f, 2), Material(name, color));
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Visuals + "/" + name + ".prefab"); Object.DestroyImmediate(root);
        var definition = ScriptableObject.CreateInstance<RestaurantFloorDefinition>();
        var data = new SerializedObject(definition); data.FindProperty("prefab").objectReferenceValue = prefab; data.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(definition, Definitions + "/" + name + ".asset"); return definition;
    }
    private static Material Material(string name, Color color)
    {
        ProjectAssetPaths.EnsureFolder(Visuals);
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, Visuals + "/" + name + ".mat"); return material;
    }
    private static void Block(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube); block.name = name; block.transform.SetParent(parent, false);
        block.transform.localPosition = position; block.transform.localScale = scale; block.GetComponent<Renderer>().sharedMaterial = material;
        if (parent.name == "Architecture and Wayfinding") Object.DestroyImmediate(block.GetComponent<Collider>());
    }
    private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path)
        ?? throw new InvalidOperationException("Missing asset: " + path);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif

