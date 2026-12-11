#if UNITY_EDITOR
using System;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Copies only the existing loading UI into a standalone scene for visual inspection.
public static class LoadingScreenPreviewSetup
{
    public const string ScenePath = "Assets/Project/Placeholders/Scenes/Development/LoadingScreen.unity";

    [MenuItem("Tools/Kucharze/HUD/Open Loading Screen Preview")]
    public static void OpenPreview()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CreateBatch();
    }

    public static void CreateBatch()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(ProjectAssetPaths.NetworkPrefabs + "/LobbySession.prefab");
            var sourceView = source != null ? source.GetComponentInChildren<HudLoadingScreen>(true) : null;
            if (sourceView == null) throw new InvalidOperationException("The session loading screen is missing.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Instantiate only the Canvas child: the preview needs no session, network or Players.
            var view = UnityEngine.Object.Instantiate(sourceView);
            view.name = "LoadingScreen";
            view.Present(true, false);
            var camera = new GameObject("Preview Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.15f, .13f, .22f, 1);
            camera.cullingMask = 0;
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        var saved = EditorSceneManager.OpenScene(ScenePath);
        var screens = UnityEngine.Object.FindObjectsByType<HudLoadingScreen>();
        if (saved.GetRootGameObjects().Length != 2 || screens.Length != 1 || !screens[0].IsVisible
            || screens[0].GetComponentInChildren<Text>().text != "Loading...")
            throw new InvalidOperationException("The saved preview must contain only the visible loading UI and its camera.");
        if (EditorBuildSettings.scenes.Length > 0 && Array.Exists(EditorBuildSettings.scenes, entry => entry.path == ScenePath))
            throw new InvalidOperationException("The preview must remain outside the playable build scene list.");
        Debug.Log("PASS saved/reopened standalone loading screen preview: " + ScenePath);
    }
}
#endif
