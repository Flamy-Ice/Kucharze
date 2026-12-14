#if KUCHARZE_ONLINE
using System;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ModularMovement
{
    // Adds a controllable chef when a restaurant is opened directly in the Unity Editor.
    [InitializeOnLoad]
    internal static class RestaurantPlayModeChef
    {
        private const string Levels = "Assets/Project/Scenes/Levels/";
        private const string ChefPrefab = "Assets/Project/Lobby/Prefabs/Characters/LobbyPlayer.prefab";

        static RestaurantPlayModeChef() => EditorApplication.playModeStateChanged += OnPlayModeChanged;

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) SceneManager.sceneLoaded -= OnSceneLoaded;
            if (state != PlayModeStateChange.EnteredPlayMode) return;
            SceneManager.sceneLoaded += OnSceneLoaded;
            AddLocalChef(SceneManager.GetActiveScene());
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => AddLocalChef(scene);

        private static void AddLocalChef(Scene scene)
        {
            if (NetworkManager.Singleton != null) return;
            if (scene.path != Levels + "burgerlevels.unity" &&
                scene.path != Levels + "pizzalevels.unity" &&
                scene.path != Levels + "kebablevels.unity")
                return;

            var markers = Array.Find(scene.GetRootGameObjects(), root => root.name == "Chef Spawn Markers");
            var spawn = markers != null ? markers.transform.Find("Chef Spawn 1") : null;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChefPrefab);
            if (spawn == null || prefab == null)
            {
                Debug.LogError($"Cannot start the test chef in {scene.name}. Check the chef prefab and first spawn marker.");
                return;
            }

            SpawnChef(prefab, spawn);
            EnableLocalService(scene);
        }

        private static void SpawnChef(GameObject prefab, Transform spawn)
        {
            // Strip the network adapters before Awake can disable local controls.
            var staging = new GameObject("Test Chef Setup");
            staging.SetActive(false);
            var chef = Object.Instantiate(prefab, spawn.position, spawn.rotation, staging.transform);
            chef.name = "Test Chef";
            if (chef.TryGetComponent(out PlayerNetworkState networkState))
                Object.DestroyImmediate(networkState);
            foreach (var adapter in chef.GetComponentsInChildren<NetworkBehaviour>(true))
                Object.DestroyImmediate(adapter);
            foreach (var networkObject in chef.GetComponentsInChildren<NetworkObject>(true))
                Object.DestroyImmediate(networkObject);
            chef.transform.SetParent(null, true);
            Object.Destroy(staging);
        }

        private static void EnableLocalService(Scene scene)
        {
            foreach (var station in RestaurantStation.Active)
                if (station.gameObject.scene == scene)
                    station.SetAuthority(true);

            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var pool in root.GetComponentsInChildren<RestaurantPlatePool>())
                    pool.SetAuthority(true);
                foreach (var schedule in root.GetComponentsInChildren<RestaurantGuestSchedule>())
                    schedule.SetAuthority(true);
                foreach (var shift in root.GetComponentsInChildren<RestaurantServiceShift>())
                {
                    shift.SetAuthority(true);
                    shift.Begin();
                }
            }
        }
    }
}
#endif
