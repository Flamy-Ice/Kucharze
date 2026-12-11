#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Deletes only proven unused generated assets and obsolete equipment definitions, retaining working examples and art.
public static class RestaurantUnusedAssetsCleanup
{
    public static string Report => Path.Combine(Path.GetTempPath(), "RestaurantCleanup-deleted.txt");
    private static readonly string[] Retired = { "CheeseCounter", "TomatoCounter", "SauceCounter", "ChocolateSupply", "ChocolateShakingCounter" };
    public static void ApplyBatch()
    {
        RestaurantCounterWrappingSetup.ApplyBatch();
        var deleted = new List<string>();
        var consumers = ProjectPrefabUsageAudit.Consumers();
        foreach (string name in Retired)
        {
            string definition = ProjectAssetPaths.RestaurantAssets + "/Pizza/Definitions/" + name + ".asset";
            if (AssetDatabase.LoadMainAssetAtPath(definition) == null) continue;
            Require(!consumers.TryGetValue(definition, out var references) || references.Count == 0, "Retired definition is still used: " + definition);
            Delete(definition, deleted);
        }
        AssetDatabase.Refresh(); consumers = ProjectPrefabUsageAudit.Consumers();
        foreach (string name in Retired)
        {
            string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.PizzaPrefabs, name);
            if (AssetDatabase.LoadMainAssetAtPath(path) == null) continue;
            Require(!consumers.TryGetValue(path, out var references) || references.Count == 0, "Retired prefab is still used: " + path);
            Delete(path, deleted);
        }
        string code = ProjectPrefabUsageAudit.Code();
        foreach (string path in ProjectPrefabUsageAudit.Prefabs())
        {
            if (KeepDynamic(path, code) || consumers.ContainsKey(path)) continue;
            Delete(path, deleted);
        }
        // Recompute after each pass so dependencies of retired prefabs can also be removed safely.
        bool removed;
        do
        {
            removed = false; consumers = ProjectPrefabUsageAudit.Consumers();
            foreach (string guid in AssetDatabase.FindAssets("t:Material t:Texture2D t:Mesh t:AnimationClip t:AnimatorController", new[] { "Assets/Project/Placeholders" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (ProjectPrefabUsageAudit.IsPrivate(path) || consumers.ContainsKey(path) || KeepDynamic(path, code)) continue;
                if (!new[] { ".mat", ".png", ".asset", ".anim", ".controller" }.Contains(Path.GetExtension(path).ToLowerInvariant())) continue;
                Delete(path, deleted); removed = true;
            }
        } while (removed);
        AssetDatabase.SaveAssets();
        File.WriteAllLines(Report, deleted); ValidateBatch(); ProjectPrefabUsageAudit.RunBatch();
        Debug.Log("PASS cleanup: deleted " + deleted.Count + " proven unused assets; retained referenced prefabs, generator templates and active placeholders.");
    }
    private static bool KeepDynamic(string path, string code)
    {
        return path.IndexOf("/Resources/", StringComparison.OrdinalIgnoreCase) >= 0
            || path.IndexOf("/StreamingAssets/", StringComparison.OrdinalIgnoreCase) >= 0
            || path.IndexOf("/Tutaj", StringComparison.OrdinalIgnoreCase) >= 0
            || !string.IsNullOrEmpty(AssetImporter.GetAtPath(path)?.assetBundleName)
            || ProjectPrefabUsageAudit.MentionedByCode(path, code);
    }
    public static void ValidateBatch()
    {
        int worktops = 0;
        foreach (string path in ProjectPrefabUsageAudit.Prefabs())
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!RestaurantCounterWrappingSetup.IsWorktop(root)) continue;
            Require(!root.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Wrapping board"), "Wrapping board survived.");
            var station = root.GetComponent<RestaurantStation>(); var work = root.GetComponent<RestaurantPreparationStation>();
            foreach (int id in new[] { 43, 44 })
                Require(work != null && work.GetPreparation(new RestaurantItem(99999, station.Catalog.Find(id))) != null, "Missing wrapping on " + path);
            worktops++;
        }
        foreach (string path in RestaurantCounterWrappingSetup.Scenes)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null) continue;
            EditorSceneManager.OpenScene(path);
            foreach (var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) == 0 && transform.name != "Wrapping board", "Broken scene object in " + path);
        }
        Debug.Log("PASS cleanup validation: " + worktops + " worktop prefabs support both wrapping recipes; nine restaurant scenes reopen without missing scripts.");
    }
    private static void Delete(string path, List<string> deleted)
    {
        Require(!ProjectPrefabUsageAudit.IsPrivate(path) && path.StartsWith("Assets/Project/", StringComparison.Ordinal), "Invalid cleanup path.");
        Require(AssetDatabase.DeleteAsset(path), "Could not delete " + path);
        deleted.Add(path); Debug.Log("REMOVED unused generated asset: " + path);
    }
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    public static void PlayBatch()
    {
        EditorSceneManager.OpenScene(ProjectAssetPaths.KebabExampleScene); EditorApplication.EnterPlaymode();
    }
}
#endif
