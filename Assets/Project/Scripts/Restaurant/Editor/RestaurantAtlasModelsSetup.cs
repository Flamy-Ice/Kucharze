#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Moves the team's atlas-based restaurant delivery into its permanent asset folders without changing GUIDs.
public static class RestaurantAtlasModelsSetup
{
    public const string Root = "Assets/Project/Models/Environment";
    public const string AtlasPath = Root + "/RestaurantAtlas.png";
    public static void ImportBatch()
    {
        ProjectAssetPaths.EnsureFolder(Root + "/Materials");
        Move("blat.fbx", "Counter.fbx"); Move("cauldron.fbx", "Cauldron.fbx"); Move("crate.fbx", "ProduceCrate.fbx");
        Move("zlew.fbx", "Sink.fbx"); Move("oven.fbx", "PizzaOven.fbx"); Move("kuchenka.fbx", "GasStove.fbx"); Move("Atlas.png", "RestaurantAtlas.png");
        var importer = (TextureImporter)AssetImporter.GetAtPath(AtlasPath);
        if (importer.filterMode != FilterMode.Point || importer.mipmapEnabled || importer.wrapMode != TextureWrapMode.Clamp)
        { importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.wrapMode = TextureWrapMode.Clamp; importer.SaveAndReimport(); }
        var material = AtlasMaterial();
        foreach (string model in new[] { "Counter", "Cauldron", "ProduceCrate", "Sink", "PizzaOven", "GasStove" })
        {
            string path = Root + "/" + model + ".fbx";
            var modelImporter = (ModelImporter)AssetImporter.GetAtPath(path); bool changed = false;
            foreach (var sourceMaterial in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Material>())
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), sourceMaterial.name);
                if (modelImporter.GetExternalObjectMap().TryGetValue(id, out var current) && current == material) continue;
                modelImporter.AddRemap(id, material); changed = true;
            }
            if (changed) modelImporter.SaveAndReimport();
        }
        AssetDatabase.SaveAssets();
    }
    private static void Move(string incoming, string final)
    {
        string source = "Assets/Tutaj Wstawic Prosze/" + incoming, destination = Root + "/" + final;
        string guid = AssetDatabase.AssetPathToGUID(source);
        if (string.IsNullOrEmpty(guid))
        { if (AssetDatabase.LoadMainAssetAtPath(destination) == null) throw new InvalidOperationException("Missing delivery: " + source); return; }
        if (AssetDatabase.LoadMainAssetAtPath(destination) != null) throw new InvalidOperationException("Destination already exists: " + destination);
        string error = AssetDatabase.MoveAsset(source, destination); if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
        if (AssetDatabase.AssetPathToGUID(destination) != guid) throw new InvalidOperationException("Asset GUID changed: " + incoming);
        Debug.Log("Moved with GUID preserved: " + source + " -> " + destination);
    }
    public static Material AtlasMaterial()
    {
        string path = Root + "/Materials/RestaurantAtlas.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        material.SetColor("_BaseColor", Color.white); material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath));
        material.SetFloat("_Metallic", 0); material.SetFloat("_Smoothness", .2f); EditorUtility.SetDirty(material); return material;
    }
    public static void ApplyIfAvailable()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Counter.fbx") == null) return;
        var material = AtlasMaterial();
        Bounds cabinetBody = ReferenceCabinetBody(material);
        foreach (string folder in new[] { ProjectAssetPaths.RestaurantPrefabs, ProjectAssetPaths.PizzaPrefabs, ProjectAssetPaths.KebabPrefabs })
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", ProjectAssetPaths.PrefabFolders(folder)))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var station = asset.GetComponent<RestaurantStation>(); if (station == null) continue;
            var stove = asset.GetComponent<RestaurantStove>();
            var preparation = asset.GetComponent<RestaurantPreparationStation>();
            bool washing = preparation != null && preparation.GetPreparation(new RestaurantItem(99999, station.Catalog.Find(14)))?.Result?.Identifier == 5;
            int supply = station.SuppliedIngredient != null ? station.SuppliedIngredient.Identifier : 0;
            if (stove != null)
            {
                int raw = stove.Cooking != null ? stove.Cooking.Raw.Identifier : 0;
                string model = raw == 48 ? "Cauldron" : raw == 25 || raw == 45 ? "PizzaOven" : "GasStove";
                RestaurantDeliveredModelsSetup.Edit(path, root => Body(root, model, material, cabinetBody));
            }
            else if (washing) RestaurantDeliveredModelsSetup.Edit(path, root => Body(root, "Sink", material, cabinetBody));
            else if (supply == 17 || supply == 39) RestaurantDeliveredModelsSetup.Edit(path, root => Crate(root, material));
            else if (station.Kind != RestaurantStationKind.DiningTable && asset.transform.Find("Cabinet") != null && asset.transform.Find("Worktop") != null)
                RestaurantDeliveredModelsSetup.Edit(path, root => Counter(root, material));
        }
        foreach (string name in new[] { "Counter", "Stove", "Sink" })
        {
            string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.LevelBuildingPrefabs, name);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
                RestaurantDeliveredModelsSetup.Edit(path, root =>
                { if (name == "Counter") Counter(root, material); else Body(root, name == "Sink" ? "Sink" : "GasStove", material, cabinetBody); });
        }
        AssetDatabase.SaveAssets();
    }
    private static void Counter(GameObject root, Material material)
    {
        // Keep colliders and child props referenced by plate/matcha views; replace just the cabinet appearance.
        RestaurantDeliveredModelsSetup.Hide(root, "Cabinet", "Worktop");
        RestaurantDeliveredModelsSetup.Model(root, "Counter", material, new Vector3(1.9f, 1.125f, 1.9f), new Vector3(0, .5625f, 0), 0, "Delivered Counter");
        FitWorktop(root, "Delivered Counter", "top_blank");
        var worktop = root.transform.Find("Worktop");
        if (worktop != null) worktop.localScale = new Vector3(2, worktop.localScale.y, 2);
    }
    private static Bounds ReferenceCabinetBody(Material material)
    {
        var reference = new GameObject("Cabinet fitting reference");
        try
        {
            Counter(reference, material);
            return PartBounds(reference, "Delivered Counter", "Body");
        }
        finally { Object.DestroyImmediate(reference); }
    }
    private static Bounds PartBounds(GameObject root, string holderName, string partName)
    {
        var part = root.transform.Find(holderName).GetComponentsInChildren<Renderer>(true).Single(r => r.name == partName);
        return RestaurantDeliveredModelsSetup.BoundsIn(root.transform, part.gameObject);
    }
    private static void FitWorktop(GameObject root, string holderName, string partName)
    {
        // Handles extend beyond the board: fitting the whole model would leave a seam behind each worktop.
        var holder = root.transform.Find(holderName);
        Bounds bounds = PartBounds(root, holderName, partName);
        holder.localScale = Vector3.Scale(holder.localScale, new Vector3(2 / bounds.size.x, 1, 2 / bounds.size.z));
        bounds = PartBounds(root, holderName, partName);
        holder.localPosition -= new Vector3(bounds.center.x, 0, bounds.center.z);
    }
    private static void Body(GameObject root, string model, Material material, Bounds cabinetBody)
    {
        foreach (Transform child in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        Vector3 size = model == "Sink" ? new Vector3(1.9f, 1.56f, 1.9f)
            : model == "GasStove" ? new Vector3(1.9f, 1.2f, 1.9f)
            : model == "Cauldron" ? new Vector3(1.8f, 1.65f, 1.7f) : new Vector3(1.8f, 2.35f, 1.8f);
        RestaurantDeliveredModelsSetup.Model(root, model, material, size, Vector3.up * size.y / 2, 0);
        if (model == "Sink" || model == "GasStove")
        {
            FitWorktop(root, "Delivered Model", model == "Sink" ? "top_sink" : "top_stove");
            var holder = root.transform.Find("Delivered Model");
            Bounds body = PartBounds(root, "Delivered Model", "Body");
            holder.localScale = Vector3.Scale(holder.localScale, new Vector3(1, cabinetBody.size.y / body.size.y, 1));
            body = PartBounds(root, "Delivered Model", "Body");
            holder.localPosition += Vector3.up * (cabinetBody.min.y - body.min.y);
            size.x = size.z = 2;
        }
        // The tall tap/chimney does not enlarge the footprint; use cheap fixed bodies instead of mesh collision.
        float height = model == "Sink" ? 1.125f : size.y;
        RestaurantDeliveredModelsSetup.Collision(root, "Equipment collision", new Vector3(0, height / 2, 0), new Vector3(size.x, height, size.z));
        var station = root.GetComponent<RestaurantStation>();
        if (station != null && model == "Cauldron")
        {
            var data = new SerializedObject(station); data.FindProperty("itemOffset").vector3Value = new Vector3(0, 1.45f, 0); data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    private static void Crate(GameObject root, Material material)
    {
        foreach (Transform child in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        RestaurantDeliveredModelsSetup.Model(root, "ProduceCrate", material, new Vector3(1.7f, 1.1f, 1.7f), new Vector3(0, .55f, 0), 0);
        RestaurantDeliveredModelsSetup.Collision(root, "Crate collision", new Vector3(0, .55f, 0), new Vector3(1.7f, 1.1f, 1.7f));
        var station = root.GetComponent<RestaurantStation>();
        var display = (GameObject)PrefabUtility.InstantiatePrefab(station.SuppliedIngredient.VisualPrefab, root.transform);
        display.name = "Ingredient display"; display.transform.localPosition = new Vector3(0, 1.12f, .15f);
        foreach (var collider in display.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
    }
    public static void ApplyBatch()
    {
        ImportBatch(); ApplyIfAvailable();
        foreach (string path in new[] { ProjectAssetPaths.BurgerExampleScene, ProjectAssetPaths.BurgerRestaurantScene, ProjectAssetPaths.PizzaExampleScene, ProjectAssetPaths.KebabExampleScene })
        {
            var scene = EditorSceneManager.OpenScene(path);
            foreach (var grid in Object.FindObjectsByType<RestaurantGrid>())
            {
                var tiles = RestaurantLevelAuthoring.Tiles(grid);
                int minX = tiles.Min(t => t.Cell.x), maxX = tiles.Max(t => t.Cell.x), minZ = tiles.Min(t => t.Cell.y), maxZ = tiles.Max(t => t.Cell.y);
                foreach (var tile in tiles)
                {
                    if (tile.Equipment == null) continue;
                    var prefab = tile.Equipment.Prefab;
                    bool directional = prefab.transform.Find("Delivered Counter") != null || prefab.GetComponent<RestaurantStove>() != null
                        || prefab.transform.Find("Equipment collision") != null;
                    if (!directional) continue;
                    int turns = tile.Cell.y == maxZ ? 0 : tile.Cell.x == minX ? 3 : tile.Cell.x == maxX ? 1 : tile.Cell.y == minZ ? 2 : tile.QuarterTurns;
                    var data = new SerializedObject(tile); data.FindProperty("quarterTurns").intValue = turns; data.ApplyModifiedPropertiesWithoutUndo();
                }
                RestaurantLevelAuthoring.Rebuild(grid, false);
            }
            foreach (var camera in Object.FindObjectsByType<RestaurantCameraRig>()) { camera.RefreshRoomBounds(); camera.FrameNow(); }
            EditorSceneManager.SaveScene(scene);
        }
        RestaurantDeliveredModelsSetup.ValidateBatch();
        RemoveUnusedPlaceholderMaterials();
        Debug.Log("PASS atlas delivery: supplied counters, sinks, gas stove, oven/warmer, cauldron and produce crates saved in four restaurant scenes.");
    }
    private static void RemoveUnusedPlaceholderMaterials()
    {
        var dependencies = new System.Collections.Generic.HashSet<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:Scene t:Prefab t:ScriptableObject t:Material t:AnimationClip t:AnimatorController", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            foreach (string dependency in AssetDatabase.GetDependencies(path, false)) if (dependency != path) dependencies.Add(dependency);
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Project/Placeholders/Restaurant" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (dependencies.Contains(path)) continue;
            if (!AssetDatabase.DeleteAsset(path)) throw new InvalidOperationException("Could not remove unused placeholder: " + path);
            Debug.Log("REMOVED unreferenced placeholder material: " + path);
        }
    }
    public static void ApplyAndPlayPizzaBatch()
    {
        ApplyBatch(); RestaurantDeliveredModelsSetup.PlayPizzaBatch();
    }
}
#endif
