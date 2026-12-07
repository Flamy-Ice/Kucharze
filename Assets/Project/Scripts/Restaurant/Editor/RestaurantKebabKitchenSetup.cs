#if UNITY_EDITOR
using System;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Creates kebab equipment from shared furniture and assigns only kebab recipes.
public static class RestaurantKebabKitchenSetup
{
    private static string Root => RestaurantKebabSetup.Root;
    public static void Prepare(RestaurantItemCatalog catalog)
    {
        Equipment("TortillaSupply", "InteractionCounter", RestaurantStationKind.IngredientSupply, catalog, 38);
        Equipment("SaladSupply", "InteractionCounter", RestaurantStationKind.IngredientSupply, catalog, 39);
        Equipment("KebabCounter", "InteractionCounter", RestaurantStationKind.Counter, catalog, 0, "KebabWrapping");
        Equipment("MeatSpit", "InteractionCounter", RestaurantStationKind.Preparation, catalog, 0, "MeatCollecting");
        Equipment("HotSauceStation", "InteractionCounter", RestaurantStationKind.Preparation, catalog, 0, "HotSauce");
        Equipment("KebabChocolateStation", "InteractionCounter", RestaurantStationKind.Preparation, catalog, 0, "ChocolateSauce");
        Equipment("KebabWarmer", "CookingStove", RestaurantStationKind.Stove, catalog);
        Equipment("MagicCauldron", "CookingStove", RestaurantStationKind.Stove, catalog);
        Equipment("KebabPlateRack", "PlateStack", RestaurantStationKind.IngredientSupply, catalog, 5);
        Equipment("KebabSink", "WashingSink", RestaurantStationKind.Preparation, catalog);
        Equipment("KebabDiningTable", "DiningTable", RestaurantStationKind.DiningTable, catalog);
    }
    private static void Equipment(string name, string source, RestaurantStationKind kind, RestaurantItemCatalog catalog, int supplied = 0, string profile = null)
    {
        string path = ProjectAssetPaths.KebabPrefabs + "/" + name + ".prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null && !AssetDatabase.CopyAsset(ProjectAssetPaths.RestaurantPrefabs + "/" + source + ".prefab",path)) throw new InvalidOperationException("Could not clone " + name);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            root.name = name; var station = root.GetComponent<RestaurantStation>(); var data = new SerializedObject(station);
            data.FindProperty("catalog").objectReferenceValue = catalog; data.FindProperty("kind").enumValueIndex = (int)kind;
            data.FindProperty("suppliedIngredient").objectReferenceValue = supplied == 0 ? null : catalog.Find(supplied);
            data.FindProperty("itemOffset").vector3Value = new Vector3(0, name == "MagicCauldron" ? 1.8f : 1.25f, -0.2f); data.ApplyModifiedPropertiesWithoutUndo();
            var assembly = root.GetComponent<RestaurantAssemblyCounter>() ?? root.AddComponent<RestaurantAssemblyCounter>();
            data = new SerializedObject(assembly); var recipes = data.FindProperty("recipes"); recipes.arraySize = 1;
            recipes.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<RestaurantAssemblyDefinition>(Root + "/Definitions/KebabAssembly.asset"); data.ApplyModifiedPropertiesWithoutUndo();
            if (profile != null)
            {
                var work = root.GetComponent<RestaurantPreparationStation>() ?? root.AddComponent<RestaurantPreparationStation>();
                RestaurantInteractionSetup.SetReference(work,"preparation",AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(Root + "/Definitions/" + profile + ".asset"));
                data = new SerializedObject(work); data.FindProperty("stationLabel").stringValue = name; data.FindProperty("restrictStorageToRecipe").boolValue = false;
                var extras = data.FindProperty("additionalPreparations"); bool sauce = name == "HotSauceStation" || name == "KebabChocolateStation";
                extras.arraySize = sauce ? 1 : 0;
                if (sauce) extras.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(Root + "/Definitions/KebabWrapping.asset");
                data.ApplyModifiedPropertiesWithoutUndo();
                var view = root.GetComponent<RestaurantPreparationView>() ?? root.AddComponent<RestaurantPreparationView>();
                data = new SerializedObject(view); data.FindProperty("progressLabel").stringValue = name == "MeatSpit" ? "COLLECTING" : "PREPARING"; data.ApplyModifiedPropertiesWithoutUndo();
            }
            if (name == "MeatSpit" && root.GetComponent<RestaurantPreparationSupply>() == null) root.AddComponent<RestaurantPreparationSupply>();
            if (name == "KebabWarmer" || name == "MagicCauldron")
                RestaurantInteractionSetup.SetReference(root.GetComponent<RestaurantStove>(),"cooking",AssetDatabase.LoadAssetAtPath<RestaurantCookingDefinition>(Root + "/Definitions/" + (name == "KebabWarmer" ? "KebabHeating" : "KebabEnchanting") + ".asset"));
            if (name == "KebabDiningTable") RestaurantInteractionSetup.SetReference(root.GetComponent<RestaurantDiningTable>(),"dining",AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(Root + "/Definitions/KebabDining.asset"));
            Decorate(root,name,catalog,supplied);
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        RestaurantInteractionSetup.SetReference(RestaurantInteractionSetup.Asset<RestaurantObjectDefinition>(Root + "/Definitions/" + name + ".asset"),"prefab",AssetDatabase.LoadAssetAtPath<GameObject>(path));
    }
    private static void Decorate(GameObject root, string name, RestaurantItemCatalog catalog, int supplied)
    {
        if (root.transform.Find("Kebab equipment") != null) return;
        var props = new GameObject("Kebab equipment"); props.transform.SetParent(root.transform,false);
        var steel = RestaurantInteractionSetup.Material("KebabSteel",new Color(0.25f,0.29f,0.32f));
        var brown = RestaurantInteractionSetup.Material("KebabSpitMeat",new Color(0.48f,0.23f,0.08f));
        void Part(string label, PrimitiveType type, Vector3 position, Vector3 scale, Material material) => RestaurantKebabFoodSetup.Shape(props.transform,label,type,position,scale,material);
        if (supplied == 38 || supplied == 39)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(catalog.Find(supplied).VisualPrefab,props.transform); model.transform.localPosition = new Vector3(0,1.25f,0.4f);
        }
        if (name == "MeatSpit")
        {
            Part("Spit rod",PrimitiveType.Cylinder,new Vector3(0,1.9f,0.5f),new Vector3(0.08f,0.8f,0.08f),steel);
            Part("Roasted meat",PrimitiveType.Cylinder,new Vector3(0,1.9f,0.5f),new Vector3(0.62f,0.55f,0.62f),brown);
        }
        else if (name == "HotSauceStation" || name == "KebabChocolateStation")
        {
            var color = name == "HotSauceStation" ? new Color(0.85f,0.1f,0.03f) : new Color(0.22f,0.09f,0.03f);
            var material = RestaurantInteractionSetup.Material(name + "Sauce",color);
            Part("Sauce jug",PrimitiveType.Cylinder,new Vector3(0.55f,1.55f,0.45f),new Vector3(0.4f,0.3f,0.4f),material);
            Part("Jug lid",PrimitiveType.Cylinder,new Vector3(0.55f,1.86f,0.45f),new Vector3(0.44f,0.02f,0.44f),steel);
        }
        else if (name == "MagicCauldron")
        {
            Part("Cauldron",PrimitiveType.Cylinder,new Vector3(0,1.4f,0.15f),new Vector3(1.35f,0.4f,1.35f),steel);
            Part("Magic liquid",PrimitiveType.Cylinder,new Vector3(0,1.81f,0.15f),new Vector3(1.2f,0.015f,1.2f),RestaurantInteractionSetup.Material("KebabMagicLiquid",new Color(0.4f,0.1f,0.8f)));
        }
        else if (name == "KebabWarmer") Part("Warmer hood",PrimitiveType.Cube,new Vector3(0,1.85f,0.55f),new Vector3(1.7f,0.45f,0.6f),steel);
        else if (name == "KebabCounter") Part("Wrapping board",PrimitiveType.Cube,new Vector3(0,1.22f,0),new Vector3(1.5f,0.04f,1.15f),RestaurantInteractionSetup.Material("KebabBoard",new Color(0.65f,0.45f,0.25f)));
    }
}
#endif
