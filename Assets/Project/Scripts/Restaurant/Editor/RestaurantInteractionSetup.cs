#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if KUCHARZE_ONLINE
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
#endif
using Object = UnityEngine.Object;

// Adds the first ingredient interactions while preserving the existing authored room and assets.
public static class RestaurantInteractionSetup
{
    public const string Root = ProjectAssetPaths.RestaurantAssets;
    public const string OnlineScene = ProjectAssetPaths.RestaurantInteractionScene;
    public const string TestPlayer = ProjectAssetPaths.RestaurantTestPlayer;
    public static string TestBuild => Path.Combine(Path.GetTempPath(), "KucharzeRestaurantInteraction", "RestaurantInteraction.exe");

    [MenuItem("Tools/Kucharze/Restaurant/Prepare Ingredient Interaction")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        ProjectAssetPaths.EnsureFolder(ProjectAssetPaths.RestaurantPrefabs);
        ProjectAssetPaths.EnsureFolder(Root + "/Definitions");
        ProjectAssetPaths.EnsureFolder(ProjectAssetPaths.RestaurantMaterials);
        RestaurantItemCatalog catalog = CreateIngredient();
        RestaurantObjectDefinition stove = RestaurantCookingSetup.PrepareAssets(catalog);
        RestaurantObjectDefinition trash = RestaurantTrashSetup.PrepareAssets(catalog);
        RestaurantCarryAnimationSetup.Prepare();
        RestaurantObjectDefinition counter = CreateStation("InteractionCounter", catalog, false);
        RestaurantObjectDefinition fridge = CreateStation("MeatFridge", catalog, true);
        RestaurantBurgerSetup.PrepareAssets(catalog);
        RestaurantMatchaSetup.PrepareAssets(catalog);
        RestaurantDiningSetup.PrepareAssets(catalog);
        RestaurantBurgerSetup.ConfigureCounter(AssetDatabase.LoadAssetAtPath<RestaurantAssemblyDefinition>(Root + "/Definitions/BurgerAssembly.asset"));
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ProjectAssetPaths.GameplayExampleScene);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (!opened && scene.isDirty) throw new InvalidOperationException("Save Burger.unity before adding ingredient interactions.");
        if (opened) scene = EditorSceneManager.OpenScene(ProjectAssetPaths.GameplayExampleScene, OpenSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var grid = Components<RestaurantGrid>(scene).Single();
            var originalCounter = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(ProjectAssetPaths.LevelBuildingAssets + "/Definitions/Counter.asset");
            RestaurantCookingSetup.UpgradeTiles(grid, stove);
            RestaurantTrashSetup.UpgradeTiles(grid, trash);
            RestaurantBurgerSetup.UpgradeTiles(grid);
            foreach (RestaurantTile tile in RestaurantLevelAuthoring.Tiles(grid))
            {
                if (tile.Equipment != originalCounter && tile.Equipment != counter) continue;
                SetReference(tile, "equipment", tile.Cell == new Vector2Int(-3, 2) ? fridge : counter);
            }
            if (!RestaurantLevelAuthoring.Tiles(grid).Any(tile => tile.Equipment == fridge))
                throw new InvalidOperationException("Choose a tile for MeatFridge; the example's original fridge position is no longer available.");
            RestaurantMatchaSetup.UpgradeScene(grid);
            RestaurantDiningSetup.UpgradeScene(grid);
            RestaurantLevelAuthoring.Rebuild(grid, false);
            RestaurantAuthoringPlayerSetup.Ensure(scene);
            var players = Components<PlayerContext>(scene).OrderBy(player => player.name).ToArray();
            foreach (PlayerContext player in players) AddPlayerComponents(player.gameObject, catalog);
            AddHud(scene, players.FirstOrDefault()?.GetComponent<RestaurantInteractionController>());
            RequireSave(scene, ProjectAssetPaths.GameplayExampleScene);
#if KUCHARZE_ONLINE
            CreateOnlineExample(scene, catalog);
#endif
            AssetDatabase.SaveAssets();
            RestaurantMatchaSetup.RemovePreviewAssets();
            Debug.Log("Ingredient interaction ready in Burger and the separate RestaurantInteractionOnline prototype.");
        }
        finally
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    public static void PrepareBatch()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("PrepareBatch is for command-line use.");
        EditorSceneManager.OpenScene(ProjectAssetPaths.GameplayExampleScene, OpenSceneMode.Single);
        Prepare();
    }

    private static RestaurantItemCatalog CreateIngredient()
    {
        Material meat = Material("RawMeat", new Color(0.7f, 0.16f, 0.20f));
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "RawMeat");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var root = new GameObject("Raw Meat");
            Block(root.transform, "Meat", Vector3.zero, new Vector3(0.65f, 0.18f, 0.48f), meat, false);
            prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
        RestaurantItemDefinition ingredient = Asset<RestaurantItemDefinition>(Root + "/Definitions/RawMeat.asset");
        var settings = new SerializedObject(ingredient);
        settings.FindProperty("identifier").intValue = 1;
        settings.FindProperty("displayName").stringValue = "Raw Meat";
        settings.FindProperty("visualPrefab").objectReferenceValue = prefab;
        settings.ApplyModifiedPropertiesWithoutUndo();
        RestaurantItemCatalog catalog = Asset<RestaurantItemCatalog>(Root + "/Definitions/IngredientCatalog.asset");
        settings = new SerializedObject(catalog);
        SerializedProperty list = settings.FindProperty("ingredients");
        if (list.arraySize == 0) { list.arraySize = 1; list.GetArrayElementAtIndex(0).objectReferenceValue = ingredient; }
        settings.ApplyModifiedPropertiesWithoutUndo();
        Material("StationHighlight", new Color(1, 0.85f, 0.15f), "Universal Render Pipeline/Unlit");
        return catalog;
    }

    private static RestaurantObjectDefinition CreateStation(string name, RestaurantItemCatalog catalog, bool supply)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, name);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            GameObject root;
            if (supply)
            {
                root = new GameObject(name);
                Block(root.transform, "Cabinet", new Vector3(0, 1, 0), new Vector3(1.8f, 2, 1.8f), Material("Fridge", new Color(0.80f, 0.86f, 0.86f)), true);
                Block(root.transform, "Door", new Vector3(0, 1.05f, -0.93f), new Vector3(1.64f, 1.75f, 0.08f), Material("FridgeDoor", new Color(0.65f, 0.74f, 0.76f)), false);
                Block(root.transform, "Handle", new Vector3(0.55f, 1.1f, -1), new Vector3(0.08f, 0.6f, 0.08f), Material("Handle", new Color(0.18f, 0.22f, 0.23f)), false);
            }
            else
            {
                root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.LevelBuildingPrefabs, "Counter")));
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                root.name = name;
            }
            var station = root.AddComponent<RestaurantStation>();
            SetReference(station, "catalog", catalog);
            var settings = new SerializedObject(station);
            settings.FindProperty("kind").enumValueIndex = supply ? 1 : 0;
            settings.FindProperty("suppliedIngredient").objectReferenceValue = supply ? catalog.Find(1) : null;
            settings.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<RestaurantItemView>();
            RestaurantCounterWrappingSetup.Configure(root);
            prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
        RestaurantObjectDefinition definition = Asset<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset");
        SetReference(definition, "prefab", prefab);
        return definition;
    }

    public static void AddPlayerComponents(GameObject player, RestaurantItemCatalog catalog)
    {
        PlayerDash dash = player.GetComponent<PlayerDash>();
        if (dash != null && ((Mathf.Approximately(dash.PushSpeed, 2) && Mathf.Approximately(dash.PushDuration, 0.18f))
            || (Mathf.Approximately(dash.PushSpeed, 5) && Mathf.Approximately(dash.PushDuration, 0.3f))))
        {
            dash.PushSpeed = 8;
            dash.PushDuration = 0.4f;
            if (PrefabUtility.IsPartOfPrefabInstance(dash)) PrefabUtility.RecordPrefabInstancePropertyModifications(dash);
        }
        PlayerRotation rotation = player.GetComponent<PlayerRotation>();
        if (rotation != null && (Mathf.Approximately(rotation.RotationSpeed, 0) || Mathf.Approximately(rotation.RotationSpeed, 800) || Mathf.Approximately(rotation.RotationSpeed, 720)))
        {
            rotation.RotationSpeed = 1080;
            if (PrefabUtility.IsPartOfPrefabInstance(rotation)) PrefabUtility.RecordPrefabInstancePropertyModifications(rotation);
        }
        RestaurantCarrier carrier = GetOrAdd<RestaurantCarrier>(player);
        SetReference(carrier, "catalog", catalog);
        var carrySettings = new SerializedObject(carrier);
        SerializedProperty offset = carrySettings.FindProperty("carryOffset");
        if (offset.vector3Value == new Vector3(0, 0.3f, 0.75f) || offset.vector3Value == new Vector3(0, 0.85f, 0.9f)
            || offset.vector3Value == new Vector3(-0.18f, 0.38f, 0.48f) || offset.vector3Value == new Vector3(0, -0.22f, 0.85f)
            || offset.vector3Value == new Vector3(0, -0.04f, 0.85f))
        {
            offset.vector3Value = new Vector3(0, 0.12f, 0.85f);
            carrySettings.ApplyModifiedPropertiesWithoutUndo();
        }
        RestaurantCarryPointSetup.Prepare(carrier);
        GetOrAdd<RestaurantInteractionController>(player);
        GetOrAdd<RestaurantInteractionInput>(player);
        GetOrAdd<RestaurantItemView>(player);
        GetOrAdd<RestaurantCarryAnimation>(player);
        GetOrAdd<RestaurantPreparationAction>(player);
        GetOrAdd<RestaurantPreparationAnimation>(player);
        SetReference(GetOrAdd<RestaurantTargetHighlight>(player), "highlightMaterial", AssetDatabase.LoadAssetAtPath<Material>(ProjectAssetPaths.RestaurantMaterials + "/StationHighlight.mat"));
    }

    private static void AddHud(Scene scene, RestaurantInteractionController local)
    {
        RestaurantInteractionHud existing = Components<RestaurantInteractionHud>(scene).FirstOrDefault();
        if (existing != null) { SetReference(existing, "localController", local); RestaurantControlsSetup.Configure(scene); return; }
        var canvas = new GameObject("Restaurant Interaction HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        var safe = new GameObject("Safe Area", typeof(RectTransform), typeof(HudSafeArea));
        safe.transform.SetParent(canvas.transform, false);
        var label = new GameObject("Interaction Hint", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(safe.transform, false);
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
        rect.anchoredPosition = new Vector2(0, -55);
        rect.sizeDelta = new Vector2(900, 70);
        label.fontSize = 30;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = "Approach a fridge or counter";
        var mobile = new GameObject("Mobile", typeof(RectTransform));
        mobile.transform.SetParent(safe.transform, false);
        var mobileRect = (RectTransform)mobile.transform;
        mobileRect.anchorMin = Vector2.zero; mobileRect.anchorMax = Vector2.one; mobileRect.offsetMin = mobileRect.offsetMax = Vector2.zero;
        var button = new GameObject("Interact", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Button>();
        button.transform.SetParent(mobile.transform, false);
        rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = Vector2.right;
        rect.anchoredPosition = new Vector2(-160, 180); rect.sizeDelta = new Vector2(150, 150);
        var image = button.GetComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Gameplay/UI/HUD/Controls/pickup-button.png");
        image.preserveAspect = true;
        SetReference(canvas.AddComponent<PlatformUI>(), "mobileControls", mobile);
        var hud = canvas.AddComponent<RestaurantInteractionHud>();
        SetReference(hud, "prompt", label); SetReference(hud, "interactButton", button); SetReference(hud, "localController", local);
        if (!Components<EventSystem>(scene).Any()) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        RestaurantControlsSetup.Configure(scene);
    }

#if KUCHARZE_ONLINE
    private static void CreateOnlineExample(Scene source, RestaurantItemCatalog catalog)
    {
        ProjectAssetPaths.EnsureFolder(ProjectAssetPaths.DevelopmentPlayerPrefabs);
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TestPlayer);
        if (prefab == null)
        {
            var player = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Project/Gameplay/Prefabs/Characters/Player.prefab"));
            PrefabUtility.UnpackPrefabInstance(player, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            player.name = "InteractionPlayer";
            player.transform.position = new Vector3(-2, 1.08f, -3);
            GetOrAdd<NetworkObject>(player);
            var movement = GetOrAdd<NetworkTransform>(player);
            movement.AuthorityMode = NetworkTransform.AuthorityModes.Server;
            movement.SyncRotAngleX = movement.SyncRotAngleY = movement.SyncRotAngleZ = false;
            movement.SyncScaleX = movement.SyncScaleY = movement.SyncScaleZ = false;
            GetOrAdd<PlayerNetworkInput>(player); GetOrAdd<PlayerNetworkState>(player); GetOrAdd<PlayerNetworkSpawn>(player);
            GetOrAdd<RestaurantCameraTarget>(player);
            AddPlayerComponents(player, catalog);
            GetOrAdd<RestaurantPlayerInteractionNetwork>(player);
            var debug = player.GetComponent<PlayerMovementDebug>(); if (debug != null) debug.enabled = false;
            prefab = PrefabUtility.SaveAsPrefabAsset(player, TestPlayer);
            Object.DestroyImmediate(player);
        }
        else
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(TestPlayer);
            try { AddPlayerComponents(contents, catalog); prefab = PrefabUtility.SaveAsPrefabAsset(contents, TestPlayer); }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(OnlineScene) == null) RequireSave(source, OnlineScene, true);
        Scene scene = SceneManager.GetSceneByPath(OnlineScene);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (!opened && scene.isDirty) throw new InvalidOperationException("Save the online interaction prototype before preparing it.");
        if (opened) scene = EditorSceneManager.OpenScene(OnlineScene, OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            foreach (RestaurantGrid grid in Components<RestaurantGrid>(scene))
            {
                bool changed = RestaurantCookingSetup.UpgradeTiles(grid, AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/CookingStove.asset"));
                changed |= RestaurantTrashSetup.UpgradeTiles(grid, AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/TrashBin.asset"));
                changed |= RestaurantBurgerSetup.UpgradeTiles(grid);
                changed |= RestaurantMatchaSetup.UpgradeScene(grid);
                changed |= RestaurantDiningSetup.UpgradeScene(grid);
                if (changed)
                    RestaurantLevelAuthoring.Rebuild(grid, false);
            }
            foreach (RestaurantCarrier carrier in Components<RestaurantCarrier>(scene))
                if (carrier.GetComponent<NetworkObject>() == null) Object.DestroyImmediate(carrier.gameObject);
            foreach (RestaurantStation station in Components<RestaurantStation>(scene))
            {
                GetOrAdd<NetworkObject>(station.gameObject);
                GetOrAdd<RestaurantStationNetwork>(station.gameObject);
            }
            RestaurantDiningSetup.ConfigureOnline(scene);
            AddHud(scene, null);
            NetworkManager manager = Components<NetworkManager>(scene).FirstOrDefault();
            if (manager == null)
            {
                var connection = new GameObject("Restaurant Interaction Connection");
                var transport = connection.AddComponent<UnityTransport>();
                manager = connection.AddComponent<NetworkManager>();
                manager.NetworkConfig.NetworkTransport = transport;
                manager.NetworkConfig.EnableSceneManagement = true;
                manager.NetworkConfig.ConnectionApproval = false;
                manager.NetworkConfig.PlayerPrefab = prefab;
                var list = Asset<NetworkPrefabsList>(ProjectAssetPaths.RestaurantNetworkPrefabs);
                if (!list.PrefabList.Any(entry => entry.Prefab == prefab)) list.Add(new NetworkPrefab { Prefab = prefab });
                EditorUtility.SetDirty(list);
                manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Clear();
                manager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(list);
                connection.AddComponent<RelayConnection>(); connection.AddComponent<RelayConnectionMenu>();
                var settings = new SerializedObject(manager);
                settings.FindProperty("RunInBackground").boolValue = true;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
            RequireSave(scene, OnlineScene);
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); SceneManager.SetActiveScene(source); }
    }
#endif

    [MenuItem("Tools/Kucharze/Restaurant/Build Interaction Test (Windows)")]
    public static void BuildTest()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(TestBuild));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { OnlineScene }, locationPathName = TestBuild, target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Interaction test build failed: " + report.summary.result);
        Debug.Log("Interaction test build: " + TestBuild);
    }

    private static T[] Components<T>(Scene scene) where T : Component => scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();
    private static T GetOrAdd<T>(GameObject target) where T : Component => target.TryGetComponent(out T value) ? value : target.AddComponent<T>();
    internal static T Asset<T>(string path) where T : ScriptableObject
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset != null) return asset;
        ProjectAssetPaths.EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
    }
    internal static Material Material(string name, Color color, string shader = "Universal Render Pipeline/Simple Lit")
    {
        string path = ProjectAssetPaths.RestaurantMaterials + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        ProjectAssetPaths.EnsureFolder(ProjectAssetPaths.RestaurantMaterials);
        material = new Material(Shader.Find(shader)) { color = color }; AssetDatabase.CreateAsset(material, path); return material;
    }
    internal static void Block(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool collider)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube); block.name = name; block.transform.SetParent(parent, false);
        block.transform.localPosition = position; block.transform.localScale = scale; block.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) Object.DestroyImmediate(block.GetComponent<Collider>());
    }
    public static void SetReference(Object target, string field, Object value)
    {
        var settings = new SerializedObject(target); settings.FindProperty(field).objectReferenceValue = value; settings.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void RequireSave(Scene scene, string path, bool copy = false)
    {
        if (!EditorSceneManager.SaveScene(scene, path, copy)) throw new InvalidOperationException("Could not save " + path);
    }
}
#endif
