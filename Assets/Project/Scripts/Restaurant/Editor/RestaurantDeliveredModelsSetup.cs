#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Replaces restaurant display geometry with the delivered art while retaining station identities and rules.
public static class RestaurantDeliveredModelsSetup
{
    private const string Models = "Assets/Project/Models/Environment";
    private const string Textures = "Assets/Project/textures";
    private const string Materials = Models + "/Materials";
    private const string VisualName = "Delivered Model";
    private static readonly string[] Scenes = { ProjectAssetPaths.BurgerExampleScene, ProjectAssetPaths.BurgerRestaurantScene, ProjectAssetPaths.PizzaExampleScene, ProjectAssetPaths.KebabExampleScene };

    public static void ApplyBatch()
    {
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerExampleScene);
        ProjectAssetPaths.EnsureFolder(Materials);
        var basket = Material("BunBasket", "LowPollyBunCasket_DefaultMaterial");
        var flour = Material("Flour", "Flour_low_DefaultMaterial");
        var fridge = Material("Fridge", "LowPolly fridge_DefaultMaterial");
        var table = Material("DiningTable", "LowPollyTable_Material");
        var toilet = Material("ChocolateToilet", "toilet01_DefaultMaterial");
        Edit(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "MeatFridge"), root =>
        {
            Hide(root, "Cabinet", "Door", "Handle");
            foreach (string name in new[] { "Door", "Handle" })
            { var part = root.transform.Find(name); if (part != null && part.GetComponentsInChildren<Collider>().Length == 0) Object.DestroyImmediate(part.gameObject); }
            var cabinet = root.transform.Find("Cabinet"); cabinet.localPosition = new Vector3(0, 1.05f, 0); cabinet.localScale = new Vector3(1.55f, 2.1f, 1.35f);
            Model(root, "F_Fridge_01", fridge, new Vector3(1.55f, 2.1f, 1.35f), new Vector3(0, 1.05f, 0), 180);
        });
        Edit(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "BunSupply"), root =>
        {
            foreach (Transform child in root.transform.Cast<Transform>().ToArray())
                if (child.name != "Cabinet" && child.name != "Worktop") Object.DestroyImmediate(child.gameObject);
            Model(root, "F_BunCasket_01", basket, new Vector3(1.2f, .92f, 1.1f), new Vector3(0, 1.585f, .1f), 90);
        });
        Edit(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.PizzaPrefabs, "DoughSupply"), root =>
        {
            foreach (Transform child in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            Model(root, "F_Flour_01", flour, new Vector3(1.35f, 1.4f, 1.13f), new Vector3(0, .7f, 0), 0);
            Collision(root, "Sack collision", new Vector3(0, .675f, 0), new Vector3(1.25f, 1.35f, 1.08f));
        });
        foreach (string path in new[]
        {
            ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "DiningTable"),
            ProjectAssetPaths.PrefabPath(ProjectAssetPaths.PizzaPrefabs, "PizzaDiningTable"),
            ProjectAssetPaths.PrefabPath(ProjectAssetPaths.KebabPrefabs, "KebabDiningTable"),
            "Assets/Project/Placeholders/Restaurant/BurgerRestaurant/ServiceDiningTable.prefab"
        })
            Edit(path, root =>
            {
                Hide(root, "Table top", "Table base");
                root.transform.Find("Table top").localScale = new Vector3(1.75f, .15f, 1.2f);
                Model(root, "F_Table_01", table, new Vector3(1.75f, 1.125f, 1.2f), new Vector3(0, .5625f, 0), 90);
            });
        foreach (string path in new[] { ProjectAssetPaths.PrefabPath(ProjectAssetPaths.PizzaPrefabs, "ChocolateCounter"), ProjectAssetPaths.PrefabPath(ProjectAssetPaths.KebabPrefabs, "KebabChocolateStation") })
            Edit(path, root =>
            {
                foreach (Transform child in root.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
                var view = root.GetComponent<RestaurantPreparationView>(); if (view != null) Object.DestroyImmediate(view);
                var work = root.GetComponent<RestaurantPreparationStation>(); if (work != null) Object.DestroyImmediate(work);
                Model(root, "F_toilet_01", toilet, new Vector3(1.1f, 1.4f, 1.65f), new Vector3(0, .7f, 0), -90);
                Collision(root, "Toilet collision", new Vector3(0, .7f, 0), new Vector3(1.1f, 1.4f, 1.65f));
                var data = new SerializedObject(root.GetComponent<RestaurantStation>());
                data.FindProperty("kind").enumValueIndex = (int)RestaurantStationKind.IngredientSupply;
                data.FindProperty("suppliedIngredient").objectReferenceValue = root.GetComponent<RestaurantStation>().Catalog.Find(30);
                data.FindProperty("itemOffset").vector3Value = new Vector3(0, 1.25f, -.2f); data.ApplyModifiedPropertiesWithoutUndo();
            });
        AssetDatabase.SaveAssets();
        RestaurantAtlasModelsSetup.ApplyIfAvailable();
        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path);
            foreach (var grid in Object.FindObjectsByType<RestaurantGrid>())
            {
                var tiles = RestaurantLevelAuthoring.Tiles(grid);
                int back = tiles.Max(t => t.Cell.y);
                foreach (var tile in tiles)
                    if (tile.Cell.y == back && tile.Equipment != null && tile.Equipment.Prefab.GetComponent<RestaurantStation>()?.SuppliedIngredient?.Identifier == 1)
                    {
                        var data = new SerializedObject(tile); data.FindProperty("quarterTurns").intValue = 0; data.ApplyModifiedPropertiesWithoutUndo();
                    }
                RestaurantLevelAuthoring.Rebuild(grid, false);
            }
            foreach (var rig in Object.FindObjectsByType<RestaurantCameraRig>()) { rig.RefreshRoomBounds(); rig.FrameNow(); }
            EditorSceneManager.SaveScene(scene);
        }
        ValidateBatch();
    }

    private static Material Material(string name, string textureName)
    {
        string normalPath = Textures + "/" + textureName + "_Normal.png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(normalPath);
        if (importer.textureType != TextureImporterType.NormalMap) { importer.textureType = TextureImporterType.NormalMap; importer.sRGBTexture = false; importer.SaveAndReimport(); }
        string path = Materials + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material, path); }
        material.SetColor("_BaseColor", Color.white);
        material.SetTexture("_BaseMap", Load<Texture2D>(Textures + "/" + textureName + "_BaseMap.png"));
        var mask = Load<Texture2D>(Textures + "/" + textureName + "_MaskMap.png");
        // Delivered mask maps pack metallic in R, occlusion in G and smoothness in A; URP uses those same channels.
        material.SetTexture("_MetallicGlossMap", mask); material.SetTexture("_OcclusionMap", mask); material.SetTexture("_BumpMap", Load<Texture2D>(normalPath));
        material.SetFloat("_Smoothness", 1); material.SetFloat("_SmoothnessTextureChannel", 0); material.SetFloat("_Metallic", 1);
        material.EnableKeyword("_METALLICSPECGLOSSMAP"); material.EnableKeyword("_OCCLUSIONMAP"); material.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(material); return material;
    }
    internal static void Edit(string path, Action<GameObject> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try { edit(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    internal static void Collision(GameObject root, string name, Vector3 center, Vector3 size)
    {
        var collision = new GameObject(name, typeof(BoxCollider)); collision.transform.SetParent(root.transform, false);
        collision.transform.localPosition = center; collision.GetComponent<BoxCollider>().size = size;
    }
    internal static void Hide(GameObject root, params string[] names)
    {
        foreach (string name in names)
        {
            var part = root.transform.Find(name);
            if (part == null) continue;
            var renderer = part.GetComponent<Renderer>(); if (renderer != null) Object.DestroyImmediate(renderer);
            var filter = part.GetComponent<MeshFilter>(); if (filter != null) Object.DestroyImmediate(filter);
        }
    }
    internal static void Model(GameObject root, string source, Material material, Vector3 size, Vector3 center, float yaw, string visualName = VisualName)
    {
        var old = root.transform.Find(visualName); if (old != null) Object.DestroyImmediate(old.gameObject);
        var holder = new GameObject(visualName); holder.transform.SetParent(root.transform, false);
        var model = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Models + "/" + source + ".fbx"), holder.transform);
        model.transform.localRotation = Quaternion.Euler(0, yaw, 0) * model.transform.localRotation;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterials = Enumerable.Repeat(material, renderer.sharedMaterials.Length).ToArray();
        foreach (var collider in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
        Bounds bounds = BoundsIn(root.transform, holder);
        holder.transform.localScale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
        bounds = BoundsIn(root.transform, holder); holder.transform.localPosition += center - bounds.center;
    }
    internal static Bounds BoundsIn(Transform root, GameObject model)
    {
        var result = new Bounds(); bool found = false;
        foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Bounds bounds = renderer.bounds;
            for (int i = 0; i < 8; i++)
            {
                var point = root.InverseTransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                if (!found) { result = new Bounds(point, Vector3.zero); found = true; } else result.Encapsulate(point);
            }
        }
        return result;
    }
    public static void ValidateBatch()
    {
        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path); var grid = Object.FindAnyObjectByType<RestaurantGrid>();
            if (RestaurantLevelAuthoring.Validate(grid).Count != 0) throw new InvalidOperationException("Invalid tiles in " + path);
            foreach (var station in Object.FindObjectsByType<RestaurantStation>())
            {
                if (station.Catalog == null) throw new InvalidOperationException("Missing station catalog.");
                foreach (var renderer in station.GetComponentsInChildren<Renderer>(true))
                    if (renderer.sharedMaterials.Any(m => m == null || m.shader == null)) throw new InvalidOperationException("Missing material in " + station.name);
                if (station.GetComponentsInChildren<Transform>(true).Count(t => t.name == VisualName) > 1)
                    throw new InvalidOperationException("Duplicated delivered visual in " + station.name);
            }
            Debug.Log("PASS delivered art saved/reopened: " + path);
        }
    }
    public static void PlayPizzaBatch() { EditorSceneManager.OpenScene(ProjectAssetPaths.PizzaExampleScene); EditorApplication.EnterPlaymode(); }
    public static void PlayKebabBatch() { EditorSceneManager.OpenScene(ProjectAssetPaths.KebabExampleScene); EditorApplication.EnterPlaymode(); }
    private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset: " + path);
}
#endif
