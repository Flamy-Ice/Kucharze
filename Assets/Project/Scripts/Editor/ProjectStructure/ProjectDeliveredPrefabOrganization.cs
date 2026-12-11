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

// Audits visible prefab meshes so delivered art can be separated from remaining temporary visuals.
public static class ProjectDeliveredPrefabOrganization
{
    [MenuItem("Tools/Kucharze/Project/Move Delivered Prefabs Out Of Placeholders")]
    public static void ApplyBatch()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
        var stage = PrefabStageUtility.GetCurrentPrefabStage();
        if (stage != null && stage.scene.isDirty) throw new InvalidOperationException("Save the open prefab first.");
        var moves = ProjectAssetPaths.DeliveredPrefabMoves;
        var pending = new List<string>();
        foreach (var pair in moves)
        {
            if (ProjectAssetPaths.PrefabPath(Path.GetDirectoryName(pair.Key).Replace('\\', '/'), Path.GetFileNameWithoutExtension(pair.Key)) != pair.Value)
                throw new InvalidOperationException("The editor prefab path no longer resolves to its delivered location: " + pair.Key);
            bool source = AssetDatabase.LoadAssetAtPath<GameObject>(pair.Key) != null;
            bool destination = AssetDatabase.LoadAssetAtPath<GameObject>(pair.Value) != null;
            if (source == destination) throw new InvalidOperationException("Expected exactly one prefab location: " + pair.Key);
            if (!FullyDelivered(AssetDatabase.LoadAssetAtPath<GameObject>(source ? pair.Key : pair.Value)))
                throw new InvalidOperationException("Visible placeholder geometry remains: " + pair.Key);
            if (source) pending.Add(pair.Key);
        }
        var consumers = AssetDatabase.FindAssets("t:Scene t:Prefab t:ScriptableObject", new[] { "Assets/Project" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(path => !ProjectAssetUsageAudit.IsPrivate(path)).ToArray();
        var dependencies = consumers.ToDictionary(AssetDatabase.AssetPathToGUID, Dependencies);
        var states = pending.ToDictionary(path => path, path => new[]
            { AssetDatabase.AssetPathToGUID(path), Hash(path), Hash(path + ".meta") });
        int prefabCount = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Project" }).Length;
        foreach (string source in pending)
        {
            string destination = moves[source];
            ProjectAssetPaths.EnsureFolder(Path.GetDirectoryName(destination).Replace('\\', '/'));
            string error = AssetDatabase.MoveAsset(source, destination);
            if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        }
        AssetDatabase.SaveAssets();
        foreach (var state in states)
        {
            string destination = moves[state.Key];
            if (AssetDatabase.AssetPathToGUID(destination) != state.Value[0] || Hash(destination) != state.Value[1]
                || Hash(destination + ".meta") != state.Value[2])
                throw new InvalidOperationException("Prefab identity or contents changed: " + destination);
        }
        foreach (var consumer in dependencies)
            if (!consumer.Value.SetEquals(Dependencies(AssetDatabase.GUIDToAssetPath(consumer.Key))))
                throw new InvalidOperationException("Serialized dependencies changed: " + consumer.Key);
        if (AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Project" }).Length != prefabCount)
            throw new InvalidOperationException("The move duplicated or removed a prefab.");
        // Opening saved scenes checks their references without rebuilding or resaving level content.
        foreach (string scene in consumers.Where(path => path.EndsWith(".unity", StringComparison.Ordinal)))
            EditorSceneManager.OpenScene(scene);
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene);
        AuditBatch();
        Debug.Log("PASS delivered prefab organization: " + pending.Count + " moved; GUIDs, prefab/meta hashes, "
            + consumers.Length + " consumer dependency sets and prefab count preserved; saved scenes reopened.");
    }

    private static HashSet<string> Dependencies(string path)
        => new HashSet<string>(AssetDatabase.GetDependencies(path, true).Where(item => !ProjectAssetUsageAudit.IsPrivate(item))
            .Select(AssetDatabase.AssetPathToGUID).Where(guid => !string.IsNullOrEmpty(guid)));

    private static string Hash(string path)
    {
        using (var algorithm = SHA256.Create())
            return Convert.ToBase64String(algorithm.ComputeHash(File.ReadAllBytes(path)));
    }

    private static bool FullyDelivered(GameObject root)
    {
        bool found = false;
        foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer.enabled || !IsActive(renderer.transform, root.transform)) continue;
            Mesh mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
            if (mesh == null) continue;
            found = true;
            string path = AssetDatabase.GetAssetPath(mesh);
            if (!path.StartsWith("Assets/Project/Models/", StringComparison.Ordinal)
                && !path.StartsWith("Assets/Project/Shared/Characters/", StringComparison.Ordinal)) return false;
        }
        return found;
    }

    public static void AuditBatch()
    {
        var report = new StringBuilder();
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Project/Placeholders" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var delivered = new List<string>();
            var temporary = new List<string>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || !IsActive(renderer.transform, root.transform)) continue;
                Mesh mesh = renderer is SkinnedMeshRenderer skinned ? skinned.sharedMesh
                    : renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh == null) continue;
                string meshPath = AssetDatabase.GetAssetPath(mesh);
                bool supplied = meshPath.StartsWith("Assets/Project/Models/", StringComparison.Ordinal)
                    || meshPath.StartsWith("Assets/Project/Shared/Characters/", StringComparison.Ordinal);
                (supplied ? delivered : temporary).Add(renderer.name + " => " + meshPath);
            }
            string status = delivered.Count == 0 ? "TEMP" : temporary.Count == 0 ? "DELIVERED" : "MIXED";
            report.AppendLine(status + " " + path);
            foreach (string detail in delivered) report.AppendLine("  ART " + detail);
            foreach (string detail in temporary) report.AppendLine("  TEMP " + detail);
        }
        File.WriteAllText(Path.Combine(Path.GetTempPath(), "KucharzeDeliveredPrefabs-audit.txt"), report.ToString());
        Debug.Log("PASS audited prefab visible meshes.");
    }

    private static bool IsActive(Transform current, Transform root)
    {
        while (current != null)
        {
            if (!current.gameObject.activeSelf) return false;
            if (current == root) return true;
            current = current.parent;
        }
        return false;
    }
}
#endif
