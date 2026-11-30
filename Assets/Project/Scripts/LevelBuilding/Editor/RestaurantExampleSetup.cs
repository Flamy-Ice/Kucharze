#if UNITY_EDITOR
using System;
using ModularMovement;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Creates a separate authoring example without replacing the lobby or gameplay assets.
public static class RestaurantExampleSetup
{
    public const string ScenePath = ProjectAssetPaths.GameplayExampleScene;
    public const string AssetRoot = ProjectAssetPaths.LevelBuildingAssets;

    public static void CreateBatch()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("CreateBatch is for the command line only.");
        EditorSceneManager.OpenScene(ProjectAssetPaths.LobbyScene, OpenSceneMode.Single);
        Create();
    }

    [MenuItem("Tools/Kucharze/Level Building/Create Gameplay Example")]
    public static void Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            throw new InvalidOperationException("Gameplay.unity already exists. Open it instead; your scene will not be overwritten.");
        Scene previous = SceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(previous.path))
            throw new InvalidOperationException("Save your current untitled scene before creating the example.");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            ProjectAssetPaths.EnsureFolder(AssetRoot + "/Prefabs");
            ProjectAssetPaths.EnsureFolder(AssetRoot + "/Definitions");
            var floorA = Floor("FloorA", Material("Architecture/TileA"));
            var floorB = Floor("FloorB", Material("Architecture/TileB"));
            var counter = Equipment("Counter");
            var stove = Equipment("Stove");
            var sink = Equipment("Sink");
            var highWall = Wall("HighWall", 2.4f);
            var sideWall = Wall("SideWall", 1.2f);
            var lowWall = Wall("LowWall", 0.6f);
            var grid = new GameObject("Restaurant Grid").AddComponent<RestaurantGrid>();
            for (int z = -3; z <= 2; z++)
                for (int x = -4; x <= 3; x++)
                {
                    var tile = new GameObject($"Tile_{x}_{z}").AddComponent<RestaurantTile>();
                    tile.transform.SetParent(grid.transform, false);
                    tile.transform.localPosition = grid.CellToLocal(new Vector2Int(x, z));
                    var settings = new SerializedObject(tile);
                    settings.FindProperty("floor").objectReferenceValue = (x + z) % 2 == 0 ? floorA : floorB;
                    if (z == 2 && x >= -3 && x <= 2)
                    {
                        settings.FindProperty("equipment").objectReferenceValue = x == 0 ? stove : x == 2 ? sink : counter;
                        settings.FindProperty("quarterTurns").intValue = 2;
                    }
                    if (z == 0 && x >= -1 && x <= 1) settings.FindProperty("equipment").objectReferenceValue = counter;
                    if (z == 2) settings.FindProperty("north").objectReferenceValue = highWall;
                    if (x == -4) settings.FindProperty("west").objectReferenceValue = sideWall;
                    if (x == 3) settings.FindProperty("east").objectReferenceValue = sideWall;
                    if (z == -3 && x != -1 && x != 0) settings.FindProperty("south").objectReferenceValue = lowWall;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
            RestaurantLevelAuthoring.Rebuild(grid, false);
            AddCamera(grid);
            AddLighting();
            AddPlayers();
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save Gameplay.unity.");
            AssetDatabase.SaveAssets();
            Debug.Log("Gameplay example created: 48 touching tiles, saved equipment, shared walls and a lobby-style Cinemachine camera.");
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }
    }

    private static Material Material(string relative) => AssetDatabase.LoadAssetAtPath<Material>(
        ProjectAssetPaths.LobbyMaterials + "/" + relative + ".mat")
        ?? throw new InvalidOperationException("Missing existing lobby material: " + relative);

    private static RestaurantFloorDefinition Floor(string name, Material material)
    {
        GameObject prefab = Prefab(name, root => Block("Surface", root, new Vector3(0, -0.1f, 0), new Vector3(2, 0.2f, 2), material));
        return Definition<RestaurantFloorDefinition>(name, prefab);
    }

    private static RestaurantObjectDefinition Equipment(string name)
    {
        GameObject prefab = Prefab(name, root =>
        {
            Block("Cabinet", root, new Vector3(0, 0.5f, 0), new Vector3(1.8f, 1, 1.8f), Material("Furnishings/FurnitureWood"));
            Block("Worktop", root, new Vector3(0, 1.05f, 0), new Vector3(1.9f, 0.15f, 1.9f), Material("Furnishings/Linen"));
            if (name == "Stove")
            {
                for (int x = -1; x <= 1; x += 2)
                    for (int z = -1; z <= 1; z += 2)
                        Block("Burner", root, new Vector3(x * 0.4f, 1.15f, z * 0.4f), new Vector3(0.5f, 0.06f, 0.5f), Material("Furnishings/Ink"));
            }
            if (name == "Sink")
            {
                Block("Basin", root, new Vector3(0, 1.14f, 0), new Vector3(1.25f, 0.04f, 1.05f), Material("Furnishings/Ink"));
                Block("Water", root, new Vector3(0, 1.17f, 0), new Vector3(1.05f, 0.02f, 0.85f), Material("Architecture/TileB"));
                Block("Tap", root, new Vector3(0, 1.35f, 0.65f), new Vector3(0.12f, 0.5f, 0.12f), Material("Architecture/WallCap"));
            }
        });
        return Definition<RestaurantObjectDefinition>(name, prefab);
    }

    private static RestaurantWallDefinition Wall(string name, float height)
    {
        GameObject prefab = Prefab(name, root =>
        {
            Block("Wall", root, new Vector3(0, height / 2, 0), new Vector3(2, height, 0.18f), Material("Architecture/WallFace"));
            Block("Cap", root, new Vector3(0, height + 0.04f, 0), new Vector3(2, 0.08f, 0.22f), Material("Architecture/WallCap"));
        });
        return Definition<RestaurantWallDefinition>(name, prefab);
    }

    private static T Definition<T>(string name, GameObject prefab) where T : ScriptableObject
    {
        string path = AssetRoot + "/Definitions/" + name + ".asset";
        T existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing != null) return existing;
        T item = ScriptableObject.CreateInstance<T>();
        var settings = new SerializedObject(item);
        settings.FindProperty("prefab").objectReferenceValue = prefab;
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.CreateAsset(item, path);
        return item;
    }

    private static GameObject Prefab(string name, Action<Transform> populate)
    {
        string path = AssetRoot + "/Prefabs/" + name + ".prefab";
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;
        var root = new GameObject(name);
        try { populate(root.transform); return PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { Object.DestroyImmediate(root); }
    }

    private static void Block(string name, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = position;
        block.transform.localScale = size;
        block.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void AddCamera(RestaurantGrid grid)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.LobbyCamera);
        if (source == null) throw new InvalidOperationException("The lobby camera prefab is missing.");
        var output = (GameObject)PrefabUtility.InstantiatePrefab(source);
        PrefabUtility.UnpackPrefabInstance(output, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        output.name = "Main Camera";
        Object.DestroyImmediate(output.GetComponent<LobbyCameraFraming>());
        Camera camera = output.GetComponent<Camera>();
        CinemachineBrain brain = output.AddComponent<CinemachineBrain>();
        brain.UpdateMethod = CinemachineBrain.UpdateMethods.LateUpdate;
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
        var rig = new GameObject("Restaurant Cinemachine Camera").AddComponent<RestaurantCameraRig>();
        var settings = new SerializedObject(rig);
        settings.FindProperty("room").objectReferenceValue = grid;
        settings.FindProperty("outputCamera").objectReferenceValue = camera;
        settings.ApplyModifiedPropertiesWithoutUndo();
        rig.FrameNow();
        output.transform.SetPositionAndRotation(rig.transform.position, rig.transform.rotation);
        camera.fieldOfView = 25;
        camera.farClipPlane = rig.GetComponent<CinemachineCamera>().Lens.FarClipPlane;
    }

    private static void AddLighting()
    {
        var light = new GameObject("Restaurant Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(50, -30, 0);
        light.intensity = 1.1f;
        light.color = new Color(1, 0.96f, 0.88f);
        light.shadows = LightShadows.Soft;
        light.shadowStrength = 0.7f;
        light.shadowBias = 0.03f;
        light.shadowNormalBias = 0.2f;
        RenderSettings.sun = light;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.4f, 0.43f, 0.46f);
    }

    private static void AddPlayers()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Gameplay/Prefabs/Characters/Player.prefab");
        if (prefab == null) throw new InvalidOperationException("The existing player prefab is missing.");
        var controls = new GameObject("Development Controls - Two Players").AddComponent<RestaurantExampleControls>();
        var settings = new SerializedObject(controls);
        for (int index = 0; index < 2; index++)
        {
            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.name = index == 0 ? "Player 1 - Keyboard" : "Player 2 - Arrows or Gamepad";
            player.transform.position = new Vector3(-2 + index * 4, 1.08f, -3);
            player.AddComponent<RestaurantCameraTarget>();
            PlayerMovementDebug debug = player.GetComponent<PlayerMovementDebug>();
            if (debug != null) debug.enabled = false;
            settings.FindProperty(index == 0 ? "keyboardPlayer" : "gamepadPlayer").objectReferenceValue = player.GetComponent<PlayerInputActions>();
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
