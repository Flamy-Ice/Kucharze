#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

// Keeps editor generators pointed at the same organized asset folders.
public static class ProjectAssetPaths
{
    public const string BuildProfiles = "Assets/Project/Settings/BuildProfiles";
    public const string DefaultNetworkPrefabs = "Assets/Project/Shared/Networking/DefaultNetworkPrefabs.asset";
    public const string UnityTextMeshPro = "Assets/Unity/TextMesh Pro";
    public const string GameScenes = "Assets/Project/Scenes/Debug/Kuba";
    public const string PlaceholderScenes = "Assets/Project/Placeholders/Scenes";
    public const string PrototypeScenes = PlaceholderScenes + "/Networking";
    public const string MenuScene = GameScenes + "/Main Menu.unity";
    public const string LobbyScene = GameScenes + "/Lobby.unity";
    public const string GameScene = PlaceholderScenes + "/Development/Kuba.unity";
    public const string BurgerExampleScene = PlaceholderScenes + "/Restaurant/Burger.unity";
    public const string ReadyLevelScenes = "Assets/Project/Scenes/Levels";
    public const string BurgerRestaurantScene = ReadyLevelScenes + "/burgerlevels.unity";
    public const string PizzaRestaurantScene = ReadyLevelScenes + "/pizzalevels.unity";
    public const string KebabRestaurantScene = ReadyLevelScenes + "/kebablevels.unity";
    public const string PizzaExampleScene = PlaceholderScenes + "/Restaurant/Pizza.unity";
    public const string KebabExampleScene = PlaceholderScenes + "/Restaurant/Kebab.unity";
    public const string GameplayExampleScene = BurgerExampleScene;
    public const string LevelBuildingAssets = "Assets/Project/Gameplay/LevelBuilding";
    public const string RestaurantAssets = "Assets/Project/Gameplay/Restaurant";
    public const string RestaurantPrefabs = "Assets/Project/Placeholders/Restaurant/Shared/Prefabs";
    public const string PizzaPrefabs = "Assets/Project/Placeholders/Restaurant/Pizza/Prefabs";
    public const string KebabPrefabs = "Assets/Project/Placeholders/Restaurant/Kebab/Prefabs";
    public const string RestaurantMaterials = "Assets/Project/Placeholders/Restaurant/Materials";
    public const string LevelBuildingPrefabs = "Assets/Project/Placeholders/LevelBuilding/Prefabs";
    public const string DevelopmentPlayerPrefabs = "Assets/Project/Gameplay/Prefabs/Networking/Development";
    public const string RestaurantTestPlayer = DevelopmentPlayerPrefabs + "/InteractionPlayer.prefab";
    public const string LegacyTestPlayer = DevelopmentPlayerPrefabs + "/OnlinePlayer.prefab";
    public const string RestaurantNetworkPrefabs = "Assets/Project/Placeholders/Networking/Restaurant/InteractionNetworkPrefabs.asset";
    public const string HudShaders = "Assets/Project/Shared/UI/Shaders";
    public const string HudMaterials = "Assets/Project/Shared/UI/Materials";
    public const string RestaurantInteractionScene = PrototypeScenes + "/RestaurantInteractionOnline.unity";
    public const string PizzaInteractionScene = PrototypeScenes + "/PizzaInteractionOnline.unity";
    public const string KebabInteractionScene = PrototypeScenes + "/KebabInteractionOnline.unity";
    public const string LocalPrototypeScene = PrototypeScenes + "/Kuba.unity";
    public const string OnlineTestScene = PrototypeScenes + "/OnlineTest.unity";
    public const string NetworkPrefabs = "Assets/Project/Lobby/Prefabs/Networking";
    public const string CharacterPrefabs = "Assets/Project/Lobby/Prefabs/Characters";
    public const string CameraPrefabs = "Assets/Project/Lobby/Prefabs/Cameras";
    public const string LobbyPlayer = CharacterPrefabs + "/LobbyPlayer.prefab";
    public const string LobbyCamera = CameraPrefabs + "/LobbyCamera.prefab";
    public const string DevelopmentNetworking = "Assets/Project/Placeholders/Networking/Legacy";
    public const string LobbyMaterials = "Assets/Project/Placeholders/Lobby/Materials";
    public const string CharacterMaterials = "Assets/Project/Placeholders/Lobby/Characters/Materials";
    public const string CharacterMeshes = "Assets/Project/Placeholders/Lobby/Characters/Meshes";
    public const string MenuArtwork = "Assets/Project/MainMenu/UI/Artwork";
    public const string MenuButtons = "Assets/Project/MainMenu/UI/Buttons";
    public const string MenuAudioClips = "Assets/Project/MainMenu/Audio";
    public const string FontSources = "Assets/Project/Shared/UI/Fonts/Sources";

    public static readonly IReadOnlyDictionary<string, string> DeliveredPrefabMoves = CreateDeliveredPrefabMoves();

    // Both art groups remain searchable, while each named prefab has one canonical creation/load path.
    public static string PrefabPath(string folder, string name)
    {
        string path = folder + "/" + name + ".prefab";
        return DeliveredPrefabMoves.TryGetValue(path, out string destination) ? destination : path;
    }

    public static string[] PrefabFolders(string folder)
        => new[] { folder }.Concat(DeliveredPrefabMoves.Where(pair => pair.Key.StartsWith(folder + "/", StringComparison.Ordinal))
            .Select(pair => System.IO.Path.GetDirectoryName(pair.Value).Replace('\\', '/'))).Distinct()
            .Where(AssetDatabase.IsValidFolder).ToArray();

    private static IReadOnlyDictionary<string, string> CreateDeliveredPrefabMoves()
    {
        var moves = new Dictionary<string, string>(StringComparer.Ordinal);
        void Group(string source, string destination, params string[] names)
        {
            foreach (string name in names) moves.Add(source + "/" + name + ".prefab", destination + "/" + name + ".prefab");
        }
        Group(LevelBuildingPrefabs, LevelBuildingAssets + "/Prefabs", "Counter", "Sink", "Stove");
        Group(RestaurantPrefabs, RestaurantAssets + "/Shared/Prefabs",
            "BunSupply", "CookingStove", "InteractionCounter", "MeatFridge", "WashingSink");
        Group(PizzaPrefabs, RestaurantAssets + "/Pizza/Prefabs",
            "ChocolateCounter", "DoughSupply", "PizzaCounter", "PizzaOven", "PizzaSink");
        Group(KebabPrefabs, RestaurantAssets + "/Kebab/Prefabs",
            "KebabChocolateStation", "KebabCounter", "KebabSink", "KebabWarmer", "MagicCauldron");
        moves.Add("Assets/Project/Placeholders/Networking/Restaurant/InteractionPlayer.prefab", RestaurantTestPlayer);
        moves.Add(DevelopmentNetworking + "/OnlinePlayer.prefab", LegacyTestPlayer);
        return moves;
    }

    public static string MenuImage(string name)
        => (name.StartsWith("MainMenu_Button_", StringComparison.Ordinal) || name == "Main_Menu_Button_Play.png"
            ? MenuButtons : MenuArtwork) + "/" + name;

    public static string LobbyMaterialPath(string name)
    {
        string group = name.StartsWith("Room", StringComparison.Ordinal) || name.StartsWith("Player", StringComparison.Ordinal)
            || name == "StartZone" || name.StartsWith("Ready", StringComparison.Ordinal) ? "RoomColors"
            : name == "FurnitureWood" || name == "Linen" || name == "Leaves" || name == "Clay" || name == "Ink" || name == "ContactShadow"
                ? "Furnishings" : "Architecture";
        return LobbyMaterials + "/" + group + "/" + name + ".mat";
    }

    public static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int separator = path.LastIndexOf('/');
        if (separator < 0) throw new ArgumentException("An asset folder must be below Assets.", nameof(path));
        string parent = path.Substring(0, separator);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(separator + 1));
    }
}
#endif
