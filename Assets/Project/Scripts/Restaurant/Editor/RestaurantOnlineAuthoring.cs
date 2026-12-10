#if UNITY_EDITOR && KUCHARZE_ONLINE
using System.Linq;
using ModularMovement;
using Unity.Netcode;
using UnityEditor;

// Restores scene networking on regenerated equipment without changing the offline authoring prefabs.
[InitializeOnLoad]
public static class RestaurantOnlineAuthoring
{
    static RestaurantOnlineAuthoring() => RestaurantLevelAuthoring.SceneryRebuilt += Configure;

    public static void Configure(RestaurantGrid grid, bool undo)
    {
        if (!grid.gameObject.scene.GetRootGameObjects().Any(root => root.GetComponent<RestaurantDiningServiceNetwork>() != null)) return;
        foreach (var station in grid.GetComponentsInChildren<RestaurantStation>(true))
        {
            Add<NetworkObject>(station.gameObject, undo);
            Add<RestaurantStationNetwork>(station.gameObject, undo);
        }
    }
    private static void Add<T>(UnityEngine.GameObject target, bool undo) where T : UnityEngine.Component
    {
        if (target.GetComponent<T>() != null) return;
        if (undo) Undo.AddComponent<T>(target); else target.AddComponent<T>();
    }
}
#endif
