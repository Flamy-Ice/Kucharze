#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Reports asset consumers without mistaking development content for disposable files.
public static class ProjectAssetUsageAudit
{
    [Serializable] public sealed class Entry { public string path; public string guid; }
    [Serializable] public sealed class Snapshot { public List<Entry> assets = new List<Entry>(); }
    public static string SnapshotPath => Path.Combine(Path.GetTempPath(), "Kucharze-asset-snapshot.json");
    public const string ReportPath = "Assets/Project/Scripts/Documentation/AssetAudit.md";
    public static bool IsPrivate(string path)
    {
        string name = Path.GetFileName(path);
        return new[] { "todo.md", "tasks.md", "todo.md.meta", "tasks.md.meta" }.Any(item => string.Equals(name,item,StringComparison.OrdinalIgnoreCase));
    }
    public static string[] Paths() => AssetDatabase.GetAllAssetPaths().Where(path => path.StartsWith("Assets/Project/",StringComparison.Ordinal)
        && !IsPrivate(path) && !AssetDatabase.IsValidFolder(path)).OrderBy(path=>path,StringComparer.Ordinal).ToArray();
    public static void Capture()
    {
        var snapshot=new Snapshot();
        foreach(string path in Paths()) snapshot.assets.Add(new Entry { path=path, guid=AssetDatabase.AssetPathToGUID(path) });
        File.WriteAllText(SnapshotPath,JsonUtility.ToJson(snapshot,true));
        Debug.Log("Asset audit snapshot: " + snapshot.assets.Count + " project assets; private files excluded.");
    }
    public static int ValidateGuids()
    {
        var snapshot=JsonUtility.FromJson<Snapshot>(File.ReadAllText(SnapshotPath));
        foreach(var entry in snapshot.assets)
            if(string.IsNullOrEmpty(AssetDatabase.GUIDToAssetPath(entry.guid))) throw new InvalidOperationException("An audited asset lost its GUID: " + entry.path);
        return snapshot.assets.Count;
    }
    [MenuItem("Tools/Kucharze/Project/Audit Asset Usage")]
    public static void WriteReport()
    {
        string[] paths=Paths(); var known=new HashSet<string>(paths,StringComparer.OrdinalIgnoreCase);
        var build=new HashSet<string>(AssetDatabase.GetDependencies(EditorBuildSettings.scenes.Where(scene=>scene.enabled).Select(scene=>scene.path).ToArray(),true),StringComparer.OrdinalIgnoreCase);
        var pipelines=new List<UnityEngine.Object>();
        if(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline!=null) pipelines.Add(UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline);
        var qualityPipeline=typeof(QualitySettings).GetMethod("GetRenderPipelineAssetAt",BindingFlags.Public|BindingFlags.Static);
        if(qualityPipeline!=null) for(int index=0;index<QualitySettings.names.Length;index++)
            if(qualityPipeline.Invoke(null,new object[]{index}) is UnityEngine.Object pipeline) pipelines.Add(pipeline);
        foreach(var pipeline in pipelines) build.UnionWith(AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(pipeline),true).Where(item=>!IsPrivate(item)));
        // Resources and StreamingAssets are loaded without ordinary scene references.
        foreach(string path in paths.Where(path=>path.Contains("/Resources/") || path.Contains("/StreamingAssets/")))
            build.UnionWith(AssetDatabase.GetDependencies(path,true).Where(item=>!IsPrivate(item)));
        var scenes=paths.Where(path=>path.EndsWith(".unity",StringComparison.OrdinalIgnoreCase)).ToArray();
        var sceneUsage=new HashSet<string>(AssetDatabase.GetDependencies(scenes,true),StringComparer.OrdinalIgnoreCase);
        var consumers=paths.ToDictionary(path=>path,path=>new List<string>(),StringComparer.OrdinalIgnoreCase);
        foreach(string path in AssetDatabase.GetAllAssetPaths().Where(path=>path.StartsWith("Assets/",StringComparison.Ordinal) && !IsPrivate(path)
            && !AssetDatabase.IsValidFolder(path) && !IsTextSource(path)))
            foreach(string dependency in AssetDatabase.GetDependencies(path,false))
                if(dependency!=path && known.Contains(dependency)) consumers[dependency].Add(path);
        var codePaths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(string source in paths.Where(path=>path.EndsWith(".cs",StringComparison.OrdinalIgnoreCase)))
            foreach(Match match in Regex.Matches(File.ReadAllText(source),"\"(Assets/[^\"\\r\\n]+)\"")) codePaths.Add(match.Groups[1].Value);
        foreach(var field in typeof(ProjectAssetPaths).GetFields(BindingFlags.Public|BindingFlags.Static))
            if(field.IsLiteral && field.FieldType==typeof(string)) codePaths.Add((string)field.GetRawConstantValue());
        var candidates=paths.Where(path=>!IsTextSource(path) && !path.EndsWith(".unity",StringComparison.OrdinalIgnoreCase)
            && !build.Contains(path) && !sceneUsage.Contains(path) && consumers[path].Count==0 && !codePaths.Contains(path)).ToArray();
        var text=new StringBuilder("# Audyt wykorzystania assetów\n\n");
        text.AppendLine("Raport z AssetDatabase, wszystkich scen Project i aktywnej listy buildu. Brak referencji nie oznacza zgody na usunięcie: narzędzia mogą tworzyć ścieżki z nazw, a biblioteka kafelków służy przyszłym poziomom. Kod, testy, dokumentacja i sceny autorskie są zachowane. Prywatne pliki są wykluczone.");
        text.AppendLine("\n| Zakres | Liczba |\n|---|---:|");
        text.AppendLine("| Wszystkie zasoby Project objęte audytem | " + paths.Length + " |");
        text.AppendLine("| Zależności aktywnych scen, ustawień renderowania i Resources w Project | " + paths.Count(build.Contains) + " |");
        text.AppendLine("| Zasoby używane przez którąkolwiek scenę Project | " + paths.Count(sceneUsage.Contains) + " |");
        text.AppendLine("| Kandydaci bez wykrytego konsumenta | " + candidates.Length + " |");
        text.AppendLine("\n## Zasoby oficjalne i zewnętrzne\n\nKontrola obejmuje też konsumentów w Unity i ThirdParty. Poniższe liczby dotyczą plików, bez folderów. Brak użycia przez sceny nie oznacza zbędności: Resources i biblioteki pakietów mają własne sposoby ładowania. Zasobów dostawców nie przenoszono ani nie usuwano.\n\n| Folder | Pliki | Zależności bieżących scen Project | Zależności aktywnego buildu/renderowania |\n|---|---:|---:|---:|");
        foreach(string folder in new[]{"Assets/Unity/","Assets/ThirdParty/"})
        {
            var supplied=AssetDatabase.GetAllAssetPaths().Where(path=>path.StartsWith(folder,StringComparison.Ordinal) && !IsPrivate(path) && !AssetDatabase.IsValidFolder(path)).ToArray();
            text.AppendLine("| `" + folder + "` | " + supplied.Length + " | " + supplied.Count(sceneUsage.Contains) + " | " + supplied.Count(build.Contains) + " |");
        }
        text.AppendLine("\n## Aktywne sceny buildu\n");
        foreach(var scene in EditorBuildSettings.scenes.Where(scene=>scene.enabled)) text.AppendLine("- `" + scene.path + "`");
        text.AppendLine("\n## Kandydaci do ręcznego przeglądu\n\nPoniższych plików nie usunięto. Ustawienia platformy, importowane źródła, fonty, materiały i wzorce generatorów mogą być potrzebne mimo braku bezpośredniego konsumenta.\n");
        foreach(string path in candidates) text.AppendLine("- `" + path + "`");
        text.AppendLine("\n## Sceny autorskie i testowe\n");
        foreach(string path in scenes.Where(path=>!EditorBuildSettings.scenes.Any(scene=>scene.enabled && scene.path==path))) text.AppendLine("- `" + path + "`");
        text.AppendLine("\n## Biblioteka poza bieżącymi scenami\n\nZasoby mające konsumenta w assetach lub jawną ścieżkę narzędzia, lecz niewykorzystane przez bieżące sceny; zachowane do edycji, testów i zgodności.\n");
        foreach(string path in paths.Where(path=>!IsTextSource(path) && !path.EndsWith(".unity",StringComparison.OrdinalIgnoreCase) && !sceneUsage.Contains(path)
            && (consumers[path].Count>0 || codePaths.Contains(path))))
            text.AppendLine("- `" + path + "` — " + (consumers[path].Count>0 ? "konsument: `" + consumers[path][0] + "`" : "jawna ścieżka w narzędziu") );
        File.WriteAllText(ReportPath,text.ToString(),new UTF8Encoding(false)); AssetDatabase.ImportAsset(ReportPath);
        Debug.Log("Asset usage audit: " + paths.Length + " project assets; " + candidates.Length + " review candidates; no assets deleted.");
    }
    private static bool IsTextSource(string path) => new[] { ".cs", ".md", ".asmdef", ".asmref", ".shader", ".hlsl", ".uss", ".inputactions" }
        .Any(extension=>path.EndsWith(extension,StringComparison.OrdinalIgnoreCase));
    public static void BeforeBatch() { Capture(); WriteReport(); }
}
#endif
