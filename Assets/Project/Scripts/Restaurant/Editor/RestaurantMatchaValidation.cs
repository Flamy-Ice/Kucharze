#if UNITY_EDITOR
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Builds isolated actors to check the matcha rules without changing an authored scene.
public static class RestaurantMatchaValidation
{
    [MenuItem("Tools/Kucharze/Restaurant/Validate Matcha Preparation")]
    public static void CheckRules()
    {
        string rootPath = RestaurantInteractionSetup.Root;
        var catalog = AssetDatabase.LoadAssetAtPath<RestaurantItemCatalog>(rootPath + "/Definitions/IngredientCatalog.asset");
        var profile = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(rootPath + "/Definitions/MatchaPreparation.asset");
        var root = new GameObject("Temporary matcha rule checks"); root.transform.position = new Vector3(1000, 0, 1000);
        try
        {
            var first = Actor(root.transform, "First", catalog, -0.3f);
            var second = Actor(root.transform, "Second", catalog, 0.3f);
            RestaurantInteractionSetup.SetReference(first, "carryPoint", second.transform);
            if (first.CarryPoint != null || !Mathf.Approximately(first.ItemPosition.y - first.transform.position.y, 0.12f))
                throw new System.InvalidOperationException("A carry point belonging to another player was accepted.");
            RestaurantInteractionSetup.SetReference(first, "carryPoint", null);
            var furniture = new GameObject("Preparation"); furniture.transform.SetParent(root.transform, false);
            furniture.transform.localPosition = new Vector3(0, 0, 1.8f);
            var station = furniture.AddComponent<RestaurantStation>();
            var settings = new SerializedObject(station); settings.FindProperty("kind").enumValueIndex = (int)RestaurantStationKind.Preparation;
            settings.FindProperty("catalog").objectReferenceValue = catalog; settings.ApplyModifiedPropertiesWithoutUndo();
            var work = furniture.AddComponent<RestaurantPreparationStation>();
            RestaurantInteractionSetup.SetReference(work, "preparation", profile);
            RestaurantMatchaChecks.Run(first, second, work);
            var recipe = AssetDatabase.LoadAssetAtPath<RestaurantAssemblyDefinition>(rootPath + "/Definitions/BurgerAssembly.asset");
            var plate = new RestaurantItem(81000, catalog.Find(5));
            var burger = new RestaurantItem(81001, catalog.Find(13));
            if (!RestaurantAssemblyRules.TryAssemble(recipe, plate, burger, out var plated)
                || plated.Definition != catalog.Find(12) || plated.Identifier != plate.Identifier
                || !RestaurantAssemblyRules.TryAssemble(recipe, burger, plate, out plated) || plated.Identifier != plate.Identifier)
                throw new System.InvalidOperationException("Adding a plate after matcha failed.");
        }
        finally { Object.DestroyImmediate(root); }
    }
    private static RestaurantCarrier Actor(Transform root, string name, RestaurantItemCatalog catalog, float offset)
    {
        var obj = new GameObject(name); obj.transform.SetParent(root, false); obj.transform.localPosition = new Vector3(offset, 1.08f, 0);
        var carrier = obj.AddComponent<RestaurantCarrier>(); RestaurantInteractionSetup.SetReference(carrier, "catalog", catalog);
        obj.AddComponent<RestaurantPreparationAction>(); return carrier;
    }
    public static void PrepareBatch()
    {
        RestaurantInteractionSetup.PrepareBatch();
        RestaurantInteractionValidation.CheckRules();
        RestaurantCookingValidation.CheckRules();
        RestaurantBurgerValidation.CheckRules();
        CheckRules();
    }
    public static void PlayBatch()
    {
        PrepareBatch();
        EditorApplication.EnterPlaymode();
    }
    public static void BuildBatch()
    {
        PrepareBatch();
        RestaurantInteractionSetup.BuildTest();
    }
    public static void BuildAndPlayBatch()
    {
        BuildBatch();
        EditorApplication.EnterPlaymode();
    }
}
#endif
