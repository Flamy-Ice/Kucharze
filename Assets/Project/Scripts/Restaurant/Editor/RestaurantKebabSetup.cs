#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Creates independent kebab examples while preserving the original burger and pizza scenes.
public static class RestaurantKebabSetup
{
    public const string Root = RestaurantInteractionSetup.Root + "/Kebab";
    public static string TestBuild => Path.Combine(Path.GetTempPath(),"KucharzeKebab","Kebab.exe");
    [MenuItem("Tools/Kucharze/Restaurant/Prepare Kebab Kitchen")]
    public static void Prepare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        for (int index=0;index<SceneManager.sceneCount;index++) if (SceneManager.GetSceneAt(index).isDirty) throw new InvalidOperationException("Save open scenes first.");
        ProjectAssetPaths.EnsureFolder(Root + "/Definitions"); ProjectAssetPaths.EnsureFolder(ProjectAssetPaths.KebabPrefabs);
        var catalog=AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
        if (catalog == null || catalog.Find(35) == null) throw new InvalidOperationException("Prepare the existing pizza example first.");
        RestaurantKebabFoodSetup.Prepare(catalog); RestaurantKebabKitchenSetup.Prepare(catalog); AssetDatabase.SaveAssets();
        Scene(ProjectAssetPaths.PizzaExampleScene,ProjectAssetPaths.KebabExampleScene);
        Scene(ProjectAssetPaths.PizzaInteractionScene,ProjectAssetPaths.KebabInteractionScene);
        AssetDatabase.SaveAssets(); EditorSceneManager.OpenScene(ProjectAssetPaths.KebabExampleScene);
        Debug.Log("Kebab kitchen ready: two dishes, timed spit, sauces, wrapping, warmer/cauldron, guests and ten plates.");
    }
    private static RestaurantObjectDefinition Definition(string name) => AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset");
    private static void Scene(string source, string destination)
    {
        bool created=AssetDatabase.LoadAssetAtPath<SceneAsset>(destination)==null;
        if (created && !AssetDatabase.CopyAsset(source,destination)) throw new InvalidOperationException("Could not create " + destination);
        var scene=EditorSceneManager.OpenScene(destination); var grid=Components<RestaurantGrid>(scene).Single(); var tiles=RestaurantLevelAuthoring.Tiles(grid);
        var counter=Definition("KebabCounter"); var trash=AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(RestaurantInteractionSetup.Root + "/Definitions/TrashBin.asset");
        if (created) foreach (var tile in tiles) if (tile.Equipment != null && tile.Equipment != trash) RestaurantInteractionSetup.SetReference(tile,"equipment",counter);
        void Place(string name,int x,int y)
        {
            var definition=Definition(name); if (tiles.Any(tile=>tile.Equipment==definition)) return;
            var tile=tiles.Where(tile=>tile.Equipment==null || tile.Equipment==counter).OrderBy(tile=>(tile.Cell-new Vector2Int(x,y)).sqrMagnitude).FirstOrDefault();
            if (tile==null) throw new InvalidOperationException("No tile for " + name);
            RestaurantInteractionSetup.SetReference(tile,"equipment",definition);
        }
        Place("KebabPlateRack",-4,2); Place("TortillaSupply",-3,2); Place("MeatSpit",-2,2); Place("SaladSupply",-1,2);
        Place("HotSauceStation",-1,0); Place("KebabChocolateStation",1,0); Place("KebabWarmer",-4,0); Place("MagicCauldron",3,0);
        Place("KebabSink",-4,-2); Place("KebabDiningTable",-2,-2);
        var service=scene.GetRootGameObjects().FirstOrDefault(root=>root.GetComponent<RestaurantPlatePool>()!=null);
        if (service==null)
        {
            service=new GameObject("Kebab Dining Services"); SceneManager.MoveGameObjectToScene(service,scene);
            var pool=service.AddComponent<RestaurantPlatePool>();
            var catalog=AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
            RestaurantInteractionSetup.SetReference(pool,"cleanPlate",catalog.Find(5)); RestaurantInteractionSetup.SetReference(pool,"dirtyPlate",catalog.Find(14)); service.AddComponent<RestaurantGuestSchedule>();
        }
        service.name="Kebab Dining Services";
        RestaurantInteractionSetup.SetReference(service.GetComponent<RestaurantGuestSchedule>(),"dining",AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(Root + "/Definitions/KebabDining.asset"));
        RestaurantLevelAuthoring.Rebuild(grid,false);
#if KUCHARZE_ONLINE
        if (destination==ProjectAssetPaths.KebabInteractionScene)
        {
            foreach(var station in Components<RestaurantStation>(scene))
            {
                if(station.GetComponent<Unity.Netcode.NetworkObject>()==null) station.gameObject.AddComponent<Unity.Netcode.NetworkObject>();
                if(station.GetComponent<RestaurantStationNetwork>()==null) station.gameObject.AddComponent<RestaurantStationNetwork>();
            }
            RestaurantDiningSetup.ConfigureOnline(scene);
        }
#endif
        if(!EditorSceneManager.SaveScene(scene,destination)) throw new InvalidOperationException("Could not save " + destination);
    }
    private static T[] Components<T>(UnityEngine.SceneManagement.Scene scene) where T:Component => scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<T>(true)).ToArray();
    public static void BuildTest()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(TestBuild));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{ProjectAssetPaths.KebabInteractionScene}, locationPathName=TestBuild, target=BuildTarget.StandaloneWindows64, options=BuildOptions.Development });
        if(report.summary.result!=BuildResult.Succeeded) throw new InvalidOperationException("Kebab build failed.");
    }
}
#endif
