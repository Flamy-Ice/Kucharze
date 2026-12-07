#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Checks kebab recipe boundaries and saved equipment before explicit play or network tests.
public static class RestaurantKebabValidation
{
    [MenuItem("Tools/Kucharze/Restaurant/Validate Kebab Kitchen")]
    public static void CheckRules()
    {
        string root=RestaurantKebabSetup.Root + "/Definitions/";
        var catalog=AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(RestaurantInteractionSetup.Root + "/Definitions/IngredientCatalog.asset");
        for(int id=1;id<=54;id++) Require(catalog.Find(id)!=null && catalog.Find(id).VisualPrefab!=null,"Missing food " + id);
        var assembly=AssetDatabase.LoadAssetAtPath<RestaurantAssemblyDefinition>(root + "KebabAssembly.asset");
        int[,] pairs={{38,37,40},{38,39,41},{40,39,42},{41,37,42},{5,46,51},{5,47,52},{5,49,53},{5,50,54}};
        for(int first=1;first<=54;first++) for(int second=1;second<=54;second++)
        {
            int expected=0; bool reversed=false;
            for(int index=0;index<pairs.GetLength(0);index++)
                if(pairs[index,0]==first && pairs[index,1]==second || pairs[index,1]==first && pairs[index,0]==second)
                { expected=pairs[index,2]; reversed=pairs[index,0]!=first; break; }
            bool accepted=RestaurantAssemblyRules.TryAssemble(assembly,new RestaurantItem(100,catalog.Find(first)),new RestaurantItem(200,catalog.Find(second)),out var output);
            Require(accepted==(expected!=0),"Unexpected kebab combination " + first + "/" + second);
            if(accepted) Require(output.Definition.Identifier==expected && output.Identifier==(reversed?200ul:100ul),"Kebab assembly lost its base/plate identity.");
        }
        string[] names={"MeatCollecting","HotSauce","ChocolateSauce","KebabWrapping"}; int[] inputs={36,42,42,43}, outputs={37,43,44,45};
        for(int index=0;index<names.Length;index++)
        {
            var profile=AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(root + names[index] + ".asset");
            Require(profile.Duration==1,"Wrong work duration " + names[index]);
            for(int id=1;id<=54;id++)
            {
                int expected=id==inputs[index]?outputs[index]:index==3 && id==44?48:0;
                bool accepted=profile.TryGetResult(new RestaurantItem(300,catalog.Find(id)),catalog,out var output);
                Require(accepted==(expected!=0) && (!accepted || output.Identifier==expected),"Wrong preparation input " + names[index] + "/" + id);
            }
        }
        foreach(string name in new[]{"KebabHeating","KebabEnchanting"})
        {
            var profile=AssetDatabase.LoadAssetAtPath<RestaurantCookingDefinition>(root + name + ".asset");
            bool magic=name=="KebabEnchanting"; Require(profile.CookSeconds==(magic?4:3) && profile.BurnSeconds==(magic?1:2),"Wrong kebab heating times.");
            var raw=new RestaurantItem(400,profile.Raw);
            Require(RestaurantCookingRules.Advance(profile,raw,profile.CookSeconds-0.01f).Definition==profile.Raw,"Kebab finished early.");
            Require(RestaurantCookingRules.Advance(profile,raw,profile.CookSeconds).Definition==profile.Cooked,"Kebab did not finish at its boundary.");
            Require(RestaurantCookingRules.Advance(profile,raw,5).Definition==profile.Burnt,"Kebab failed state did not occur at five seconds.");
            if(magic) Require(profile.OverheatedLabel=="OVERENCHANTED","Magic failure is labelled as ordinary burning.");
            for(int id=1;id<=54;id++) Require(profile.Supports(new RestaurantItem(400,catalog.Find(id)))==(catalog.Find(id)==profile.Raw || catalog.Find(id)==profile.Cooked || catalog.Find(id)==profile.Burnt),"Wrong oven input.");
        }
        var dining=AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(root + "KebabDining.asset");
        Require(dining.CustomerCount==4 && dining.Dish(0)==catalog.Find(51) && dining.Dish(1)==catalog.Find(53),"Wrong kebab guest menu.");
        foreach(string path in new[]{ProjectAssetPaths.KebabExampleScene,ProjectAssetPaths.KebabInteractionScene})
        {
            var scene=EditorSceneManager.OpenScene(path); var roots=scene.GetRootGameObjects();
            var tiles=roots.SelectMany(item=>item.GetComponentsInChildren<RestaurantTile>(true)).ToArray(); Require(tiles.Length==48,"Incomplete kebab floor.");
            foreach(var tile in tiles) if(tile.Equipment!=null) Require(AssetDatabase.GetAssetPath(tile.Equipment).StartsWith(root) || tile.Equipment.name=="TrashBin","Another dish's equipment leaked into Kebab.");
            Require(roots.SelectMany(item=>item.GetComponentsInChildren<RestaurantPreparationSupply>(true)).Count()==1,"Missing or duplicated spit.");
            Require(roots.SelectMany(item=>item.GetComponentsInChildren<RestaurantStove>(true)).Count()==2,"Kebab needs warmer and cauldron.");
            Require(roots.SelectMany(item=>item.GetComponentsInChildren<RestaurantDiningTable>(true)).Count()==1 && roots.Count(item=>item.GetComponent<RestaurantPlatePool>()!=null)==1,"Kebab dining service is missing.");
#if KUCHARZE_ONLINE
            if(path==ProjectAssetPaths.KebabInteractionScene)
                foreach(var station in roots.SelectMany(item=>item.GetComponentsInChildren<RestaurantStation>(true))) Require(station.GetComponent<RestaurantStationNetwork>()!=null,"Online station lacks its adapter.");
#endif
        }
        Require(AssetDatabase.AssetPathToGUID(ProjectAssetPaths.KebabExampleScene)!=AssetDatabase.AssetPathToGUID(ProjectAssetPaths.PizzaExampleScene),"Kebab scene shares a GUID.");
        RestaurantBurgerValidation.CheckRules(); RestaurantPizzaRecipeValidation.Check();
        EditorSceneManager.OpenScene(ProjectAssetPaths.KebabExampleScene);
        Debug.Log("PASS: kebab combinations/exclusions, identity, all work profiles, warmer/cauldron boundaries, menu and independent saved scenes; burger/pizza recipe regressions.");
    }
    public static void PlayBatch() { RestaurantKebabSetup.Prepare(); CheckRules(); EditorApplication.EnterPlaymode(); }
    public static void BuildBatch() { RestaurantKebabSetup.Prepare(); CheckRules(); RestaurantKebabSetup.BuildTest(); }
    private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
}
#endif
