#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps restaurant authoring examples to one local actor without changing network spawning.
public static class RestaurantAuthoringPlayerSetup
{
    public static void Ensure(Scene scene)
    {
        var roots=scene.GetRootGameObjects();
        var legacy=roots.SelectMany(root=>root.GetComponentsInChildren<MonoBehaviour>(true))
            .Where(item=>item!=null && item.GetType().Name=="RestaurantExampleControls").ToArray();
        foreach(var controls in legacy) UnityEngine.Object.DestroyImmediate(controls.gameObject);
        var players=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<PlayerContext>(true)).ToArray();
        foreach(var player in players)
            if(player.name.StartsWith("Player 2 -",StringComparison.Ordinal)) UnityEngine.Object.DestroyImmediate(player.gameObject);
        foreach(var player in scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<PlayerContext>(true)))
            if(player.name.StartsWith("Player 1 -",StringComparison.Ordinal)) player.name="Player";
    }
    public static void Apply()
    {
        RestaurantControlsSetup.Setup();
        Check();
        ProjectAssetUsageAudit.WriteReport();
        Debug.Log("PASS: one local authoring Player in Burger/Pizza/Kebab, no shared-keyboard adapter or second actor; online spawning is unchanged.");
    }
    public static void Check()
    {
        foreach(string path in RestaurantControlsSetup.Scenes)
        {
            var scene=EditorSceneManager.OpenScene(path);
            var objects=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Transform>(true)).ToArray();
            int expected=path.Contains("/Scenes/Restaurant/")?1:0;
            if(objects.Count(item=>item.GetComponent<PlayerContext>()!=null)!=expected) throw new InvalidOperationException("Wrong saved authoring player count: "+path);
            if(objects.Any(item=>item.name.StartsWith("Player 2",StringComparison.Ordinal)
                || item.GetComponents<MonoBehaviour>().Any(component=>component==null || component.GetType().Name=="RestaurantExampleControls")))
                throw new InvalidOperationException("A second authoring actor, legacy adapter or missing script remains: "+path);
        }
        EditorSceneManager.OpenScene(ProjectAssetPaths.KebabExampleScene);
    }
}
#endif