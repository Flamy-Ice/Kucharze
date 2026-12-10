#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Reports prefab consumers before cleanup, including saved examples, data libraries and editor generators.
public static class ProjectPrefabUsageAudit
{
    public static string Report => Path.Combine(Path.GetTempPath(), "RestaurantCleanup-audit.txt");
    public static Dictionary<string, List<string>> Consumers()
    {
        var result = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (string guid in AssetDatabase.FindAssets("t:Scene t:Prefab t:ScriptableObject t:Material t:AnimationClip t:AnimatorController t:Shader t:SpriteAtlas t:ShaderVariantCollection", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (string dependency in AssetDatabase.GetDependencies(path, false))
            {
                if (dependency == path || IsPrivate(dependency)) continue;
                if (!result.TryGetValue(dependency, out var consumers)) result.Add(dependency, consumers = new List<string>());
                consumers.Add(path);
            }
        }
        return result;
    }
    public static bool IsPrivate(string path) => string.Equals(Path.GetFileName(path), "todo.md", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Path.GetFileName(path), "tasks.md", StringComparison.OrdinalIgnoreCase);
    public static string[] Prefabs() => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Project" })
        .Select(AssetDatabase.GUIDToAssetPath).Where(path => path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)).ToArray();
    public static string Code()
    {
        return string.Join("\n", AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Project" }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)).Select(File.ReadAllText));
    }
    public static bool MentionedByCode(string path, string code)
        => code.Contains(path) || code.Contains("\"" + Path.GetFileNameWithoutExtension(path) + "\"") || code.Contains("/" + Path.GetFileName(path));
    public static void RunBatch()
    {
        var consumers = Consumers(); string code = Code(); var lines = new List<string>();
        var sceneDependencies = new HashSet<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
            foreach (string dependency in AssetDatabase.GetDependencies(AssetDatabase.GUIDToAssetPath(guid), true))
                if (!IsPrivate(dependency)) sceneDependencies.Add(dependency);
        foreach (string path in Prefabs().OrderBy(path => path))
        {
            consumers.TryGetValue(path, out var users);
            if (users == null || users.Count == 0)
                lines.Add("ORPHAN\t" + (MentionedByCode(path, code) ? "CODE" : "NO_CODE") + "\t" + path);
            else if (!sceneDependencies.Contains(path) && path.StartsWith("Assets/Project/Placeholders/", StringComparison.Ordinal))
                lines.Add("NOT_IN_SCENE\t" + path + "\t" + string.Join(";", users.Take(4)));
        }
        File.WriteAllLines(Report, lines);
        Debug.Log("PASS prefab usage audit: " + Prefabs().Length + " prefabs checked; report at " + Report);
    }
}
#endif
