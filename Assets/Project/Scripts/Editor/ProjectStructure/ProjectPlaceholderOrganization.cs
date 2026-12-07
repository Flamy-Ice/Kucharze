#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Moves provisional visuals and scenes while preserving GUIDs, import settings and scene consumers.
public static class ProjectPlaceholderOrganization
{
    private static readonly string[,] Moves =
    {
        { "Assets/Project/Gameplay/Restaurant/Prefabs/InteractionPlayer.prefab", ProjectAssetPaths.RestaurantTestPlayer },
        { "Assets/Project/Gameplay/Restaurant/Definitions/InteractionNetworkPrefabs.asset", ProjectAssetPaths.RestaurantNetworkPrefabs },
        { "Assets/Project/Gameplay/Restaurant/Prefabs", ProjectAssetPaths.RestaurantPrefabs },
        { "Assets/Project/Gameplay/Restaurant/Pizza/Prefabs", ProjectAssetPaths.PizzaPrefabs },
        { "Assets/Project/Gameplay/Restaurant/Kebab/Prefabs", ProjectAssetPaths.KebabPrefabs },
        { "Assets/Project/Gameplay/Restaurant/Materials", ProjectAssetPaths.RestaurantMaterials },
        { "Assets/Project/Gameplay/LevelBuilding/Prefabs", ProjectAssetPaths.LevelBuildingPrefabs },
        { "Assets/Project/Development/Networking", ProjectAssetPaths.DevelopmentNetworking },
        { "Assets/Project/Scenes/Debug/Kuba/Prototypes", ProjectAssetPaths.PrototypeScenes },
        { "Assets/Project/Scenes/Debug/Kuba/Burger.unity", ProjectAssetPaths.BurgerExampleScene },
        { "Assets/Project/Scenes/Debug/Kuba/Pizza.unity", ProjectAssetPaths.PizzaExampleScene },
        { "Assets/Project/Scenes/Debug/Kuba/Kebab.unity", ProjectAssetPaths.KebabExampleScene },
        { "Assets/Project/Scenes/Debug/Kuba/Kuba.unity", ProjectAssetPaths.GameScene },
        { "Assets/Tutaj wstawic prosze", "Assets/Project/Tutaj wstawic prosze" },
        { "Assets/Project/Scripts/UI/MainMenu/Editor/NicknameSetup.result.png", "Assets/Project/Placeholders/ReferenceCaptures/NicknameSetup.result.png" },
        { "Assets/Project/Scripts/UI/MainMenu/Editor/NicknameSetup.result", "Assets/Project/Placeholders/ReferenceCaptures/NicknameSetup.result" },
        { "Assets/Project/Gameplay/UI/HUD/Panels/PlayerTint.shader", ProjectAssetPaths.HudShaders + "/PlayerTint.shader" },
        { "Assets/Project/Gameplay/UI/HUD/Panels/MenuBackdropBlur.shader", ProjectAssetPaths.HudShaders + "/MenuBackdropBlur.shader" },
        { "Assets/Project/Gameplay/UI/HUD/Panels/MenuGaussianBlur.shader", ProjectAssetPaths.HudShaders + "/MenuGaussianBlur.shader" },
        { "Assets/Project/Gameplay/UI/HUD/Panels/MenuGaussianBlur.hlsl", ProjectAssetPaths.HudShaders + "/MenuGaussianBlur.hlsl" },
        { "Assets/Project/Gameplay/UI/HUD/Panels/PlayerTint.mat", ProjectAssetPaths.HudMaterials + "/PlayerTint.mat" },
        { "Assets/Project/Gameplay/UI/HUD/Panels/NicknameText.mat", ProjectAssetPaths.HudMaterials + "/NicknameText.mat" },
        { "Assets/Project/Gameplay/UI/PauseMenu/MenuBackdropBlur.mat", ProjectAssetPaths.HudMaterials + "/MenuBackdropBlur.mat" },
        { "Assets/Project/Gameplay/UI/PauseMenu/MenuGaussianBlur.mat", ProjectAssetPaths.HudMaterials + "/MenuGaussianBlur.mat" }
    };
    private sealed class AssetState { public string guid, path, metaHash; }
    [MenuItem("Tools/Kucharze/Project/Organize Placeholders")]
    public static void Organize()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        for(int index=0;index<SceneManager.sceneCount;index++) if(SceneManager.GetSceneAt(index).isDirty) throw new InvalidOperationException("Save open scenes first.");
        var stage=PrefabStageUtility.GetCurrentPrefabStage(); if(stage!=null && stage.scene.isDirty) throw new InvalidOperationException("Save your open prefab first.");
        if(!File.Exists(ProjectAssetUsageAudit.SnapshotPath)) ProjectAssetUsageAudit.Capture();
        var pending=new List<int>();
        for(int index=0;index<Moves.GetLength(0);index++)
        {
            string source=Moves[index,0],target=Moves[index,1];
            if(string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(source))) continue;
            if(!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(target))) throw new InvalidOperationException("Both source and destination exist: " + source);
            if(AssetDatabase.GetAllAssetPaths().Any(path=>path.StartsWith(source + "/",StringComparison.Ordinal) && ProjectAssetUsageAudit.IsPrivate(path)))
                throw new InvalidOperationException("A protected personal file prevents this folder move.");
            pending.Add(index);
        }
        string[] scenePaths=ProjectAssetUsageAudit.Paths().Where(path=>path.EndsWith(".unity",StringComparison.OrdinalIgnoreCase)).ToArray();
        var sceneDependencies=scenePaths.ToDictionary(AssetDatabase.AssetPathToGUID,path=>new HashSet<string>(AssetDatabase.GetDependencies(path,true)
            .Where(item=>!ProjectAssetUsageAudit.IsPrivate(item)).Select(AssetDatabase.AssetPathToGUID).Where(guid=>!string.IsNullOrEmpty(guid))));
        var states=new List<AssetState>();
        foreach(int index in pending)
            foreach(string path in AssetDatabase.GetAllAssetPaths().Where(path=>!ProjectAssetUsageAudit.IsPrivate(path) && !AssetDatabase.IsValidFolder(path)
                && (path==Moves[index,0] || path.StartsWith(Moves[index,0] + "/",StringComparison.Ordinal))))
                if(!states.Any(state=>state.guid==AssetDatabase.AssetPathToGUID(path))) states.Add(new AssetState { path=path,guid=AssetDatabase.AssetPathToGUID(path),metaHash=Hash(path + ".meta") });
        var build=EditorBuildSettings.scenes.Select(scene=>new EditorBuildSettingsScene(Translate(scene.path),scene.enabled)).ToArray();
        foreach(int index in pending)
        {
            ProjectAssetPaths.EnsureFolder(Path.GetDirectoryName(Moves[index,1]).Replace('\\','/'));
            string error=AssetDatabase.MoveAsset(Moves[index,0],Moves[index,1]); if(!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        }
        RewriteSceneStrings(); EditorBuildSettings.scenes=build; AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach(var state in states)
        {
            string path=AssetDatabase.GUIDToAssetPath(state.guid);
            if(path!=Translate(state.path) || Hash(path + ".meta")!=state.metaHash) throw new InvalidOperationException("GUID or importer settings changed: " + state.path);
        }
        CaptureLobbyGeometry();
        foreach(var pair in sceneDependencies)
        {
            string path=AssetDatabase.GUIDToAssetPath(pair.Key);
            var after=new HashSet<string>(AssetDatabase.GetDependencies(path,true).Where(item=>!ProjectAssetUsageAudit.IsPrivate(item)).Select(AssetDatabase.AssetPathToGUID));
            if(!pair.Value.IsSubsetOf(after)) throw new InvalidOperationException("A scene lost a serialized dependency: " + path);
        }
        foreach(string path in new[]{"Assets/Project/Audio","Assets/Project/Materials","Assets/Project/Models","Assets/Project/Prefabs","Assets/Project/Shaders","Assets/Project/Sprites","Assets/Project/Development"}) RemoveEmpty(path);
        AssetDatabase.SaveAssets();
        int preserved=ProjectAssetUsageAudit.ValidateGuids(); ProjectAssetUsageAudit.WriteReport();
        ProjectStructureValidation.Validate();
        EditorSceneManager.OpenScene(ProjectAssetPaths.KebabExampleScene);
        Debug.Log("Placeholder organization complete: " + pending.Count + " moves, " + states.Count + " unchanged importer checks, " + preserved + " preserved asset GUIDs, all scene dependencies retained.");
    }
    private static string Translate(string path)
    {
        for(int index=0;index<Moves.GetLength(0);index++)
            if(path==Moves[index,0] || path.StartsWith(Moves[index,0] + "/",StringComparison.Ordinal)) return Moves[index,1] + path.Substring(Moves[index,0].Length);
        return path;
    }
    private static void RewriteSceneStrings()
    {
        foreach(string path in ProjectAssetUsageAudit.Paths().Where(path=>path.EndsWith(".unity") || path.EndsWith(".prefab") || path.EndsWith(".asset")))
        {
            if(!File.Exists(path)) continue;
            using(var reader=new StreamReader(path)) if(reader.ReadLine()?.StartsWith("%YAML",StringComparison.Ordinal)!=true) continue;
            string original=File.ReadAllText(path),text=original;
            for(int index=0;index<Moves.GetLength(0);index++)
                if(Moves[index,0].Contains("/Scenes/")) text=text.Replace(Moves[index,0],Moves[index,1]);
            if(text!=original) { File.WriteAllText(path,text,new UTF8Encoding(false)); AssetDatabase.ImportAsset(path); }
        }
    }
    private static void CaptureLobbyGeometry()
    {
#if KUCHARZE_ONLINE
        var scene=EditorSceneManager.OpenScene(ProjectAssetPaths.LobbyScene);
        var scenery=LobbyHierarchySetup.Find(scene,"LobbyPresentation");
        var architecture=scenery!=null?scenery.Find("Architecture"):null;
        if(architecture==null || PrefabUtility.IsPartOfPrefabInstance(architecture)) return;
        if(architecture.GetComponentsInChildren<Component>(true).Any(component=>component==null || !(component is Transform || component is Renderer || component is MeshFilter || component is Collider)))
            throw new InvalidOperationException("Lobby architecture contains logic; it was not converted into a visual placeholder.");
        string folder="Assets/Project/Placeholders/Lobby/Prefabs"; ProjectAssetPaths.EnsureFolder(folder);
        PrefabUtility.SaveAsPrefabAssetAndConnect(architecture.gameObject,folder + "/Architecture.prefab",InteractionMode.AutomatedAction);
        EditorSceneManager.SaveScene(scene);
#endif
    }
    private static string Hash(string path)
    { using(var algorithm=SHA256.Create()) using(var stream=File.OpenRead(path)) return Convert.ToBase64String(algorithm.ComputeHash(stream)); }
    private static void RemoveEmpty(string folder)
    {
        if(!AssetDatabase.IsValidFolder(folder)) return;
        foreach(string child in AssetDatabase.GetSubFolders(folder)) RemoveEmpty(child);
        // Never move, inspect or remove a folder containing a personal document.
        if(AssetDatabase.GetAllAssetPaths().Any(path=>path.StartsWith(folder + "/",StringComparison.Ordinal))) return;
        if(Directory.EnumerateFileSystemEntries(folder).Any()) return;
        AssetDatabase.DeleteAsset(folder);
    }
}
#endif
