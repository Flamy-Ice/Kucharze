#if UNITY_EDITOR
using System;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Authors pizza ingredient stages and data-driven assembly, preparation and oven recipes.
public static class RestaurantPizzaFoodSetup
{
    private static string Root => RestaurantPizzaSetup.Root;
    public static void Prepare(RestaurantItemCatalog catalog)
    {
        string[] names = { "Tomato", "CrushedTomato", "CheeseBlock", "CutCheese", "TomatoDoughPending", "SaucedDough", "CheeseDough",
            "CheeseTomatoDoughPending", "RawPizza", "BakedPizza", "BurntPizza", "PizzaOnPlate", "BurntPizzaOnPlate", "Chocolate", "ShakenChocolate",
            "ChocolatePizzaPending", "ChocolatePizza", "ChocolatePizzaOnPlate", "ChocolatePlatedPizzaPending" };
        string[] labels = { "Tomato", "Crushed Tomato", "Cheese Block", "Cut Cheese", "Dough with Tomato to Spread", "Dough with Tomato Sauce", "Dough with Cheese",
            "Cheese Dough with Tomato to Spread", "Unbaked Margherita", "Margherita", "Burnt Pizza", "Margherita on Plate", "Burnt Pizza on Plate", "Chocolate Sauce", "Shaken Chocolate Sauce",
            "Pizza with Chocolate to Spread", "Chocolate Pizza", "Chocolate Pizza on Plate", "Plated Pizza with Chocolate to Spread" };
        var settings = new SerializedObject(catalog); var entries = settings.FindProperty("ingredients");
        for (int index = 0; index < names.Length; index++)
        {
            int id = index + 17;
            var item = Item(names[index], labels[index], id, catalog);
            if (catalog.Find(id) != null && catalog.Find(id) != item) throw new InvalidOperationException("Pizza item identifier already used: " + id);
            if (catalog.Find(id) == null) { int slot = entries.arraySize++; entries.GetArrayElementAtIndex(slot).objectReferenceValue = item; }
            settings.ApplyModifiedPropertiesWithoutUndo(); settings.Update();
        }
        var recipe = RestaurantInteractionSetup.Asset<RestaurantAssemblyDefinition>(Root + "/Definitions/PizzaAssembly.asset");
        settings = new SerializedObject(recipe); settings.FindProperty("allowReversedInputs").boolValue = true;
        RemoveEarlyCheeseSteps(settings.FindProperty("steps"), catalog);
        int[,] pairs = { {16,18,21}, {22,20,25}, {5,26,28}, {5,27,29},
            {26,31,32}, {28,31,35}, {5,32,35}, {5,33,34} };
        for (int index = 0; index < pairs.GetLength(0); index++) RestaurantBurgerSetup.EnsureStep(settings.FindProperty("steps"),
            catalog.Find(pairs[index,0]), catalog.Find(pairs[index,1]), catalog.Find(pairs[index,2]));
        settings.ApplyModifiedPropertiesWithoutUndo();
        Profile("TomatoCrushing", catalog.Find(17), catalog.Find(18), 1, "Crush tomato");
        Profile("CheeseCutting", catalog.Find(19), catalog.Find(20), 1.5f, "Cut cheese");
        var spreading = Profile("TomatoSpreading", catalog.Find(21), catalog.Find(22), 0.5f, "Spread tomato sauce");
        Variant(spreading, catalog.Find(24), catalog.Find(25));
        Profile("ChocolateShaking", catalog.Find(30), catalog.Find(31), 0.5f, "Shake chocolate sauce");
        var chocolate = Profile("ChocolateSpreading", catalog.Find(32), catalog.Find(33), 0.5f, "Pour chocolate sauce");
        Variant(chocolate, catalog.Find(35), catalog.Find(34));
        var finishing = Profile("ChocolateFinishing", catalog.Find(26), catalog.Find(33), 1, "Prepare and pour chocolate");
        Variant(finishing, catalog.Find(28), catalog.Find(34));
        string path = Root + "/Definitions/PizzaBaking.asset";
        bool create = AssetDatabase.LoadAssetAtPath<RestaurantCookingDefinition>(path) == null;
        var baking = RestaurantInteractionSetup.Asset<RestaurantCookingDefinition>(path); settings = new SerializedObject(baking);
        settings.FindProperty("raw").objectReferenceValue = catalog.Find(25); settings.FindProperty("cooked").objectReferenceValue = catalog.Find(26);
        settings.FindProperty("burnt").objectReferenceValue = catalog.Find(27);
        if (create) { settings.FindProperty("cookSeconds").floatValue = 4; settings.FindProperty("burnSeconds").floatValue = 1.5f; }
        settings.ApplyModifiedPropertiesWithoutUndo();
        path = Root + "/Definitions/PizzaDining.asset"; create = AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(path) == null;
        var dining = RestaurantInteractionSetup.Asset<RestaurantDiningDefinition>(path); settings = new SerializedObject(dining);
        var dishes = settings.FindProperty("dishes"); if (dishes.arraySize == 0)
        { dishes.arraySize = 2; dishes.GetArrayElementAtIndex(0).objectReferenceValue = catalog.Find(28); dishes.GetArrayElementAtIndex(1).objectReferenceValue = catalog.Find(34); }
        if (create) settings.FindProperty("customerCount").intValue = 5;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void RemoveEarlyCheeseSteps(SerializedProperty steps, RestaurantItemCatalog catalog)
    {
        // Remove the former shortcuts from existing recipes as well as newly generated ones.
        for (int index = steps.arraySize - 1; index >= 0; index--)
        {
            var step = steps.GetArrayElementAtIndex(index);
            var first = step.FindPropertyRelative("baseItem").objectReferenceValue;
            var second = step.FindPropertyRelative("ingredient").objectReferenceValue;
            bool Pair(int a, int b) => first == catalog.Find(a) && second == catalog.Find(b)
                || first == catalog.Find(b) && second == catalog.Find(a);
            if (Pair(16, 20) || Pair(21, 20) || Pair(23, 18)) steps.DeleteArrayElementAtIndex(index);
        }
    }
    private static RestaurantPreparationDefinition Profile(string name, RestaurantItemDefinition input, RestaurantItemDefinition result, float seconds, string label)
    {
        string path = Root + "/Definitions/" + name + ".asset"; bool create = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(path) == null;
        var profile = RestaurantInteractionSetup.Asset<RestaurantPreparationDefinition>(path); var settings = new SerializedObject(profile);
        settings.FindProperty("input").objectReferenceValue = input; settings.FindProperty("result").objectReferenceValue = result;
        settings.FindProperty("actionLabel").stringValue = label; if (create) settings.FindProperty("duration").floatValue = seconds;
        settings.ApplyModifiedPropertiesWithoutUndo(); return profile;
    }
    private static void Variant(RestaurantPreparationDefinition profile, RestaurantItemDefinition input, RestaurantItemDefinition output)
    {
        var settings = new SerializedObject(profile); var variants = settings.FindProperty("variants");
        for (int index = 0; index < variants.arraySize; index++)
        {
            var variant = variants.GetArrayElementAtIndex(index);
            if (variant.FindPropertyRelative("input").objectReferenceValue != input) continue;
            if (variant.FindPropertyRelative("result").objectReferenceValue != output) throw new InvalidOperationException("Conflicting pizza work variant.");
            return;
        }
        int slot = variants.arraySize++; var added = variants.GetArrayElementAtIndex(slot);
        added.FindPropertyRelative("input").objectReferenceValue = input; added.FindPropertyRelative("result").objectReferenceValue = output;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
    private static RestaurantItemDefinition Item(string name, string label, int id, RestaurantItemCatalog catalog)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.PizzaPrefabs, name); var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var root = new GameObject(label);
            try { Model(root.transform, id, catalog); prefab = PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        var item = RestaurantInteractionSetup.Asset<RestaurantItemDefinition>(Root + "/Definitions/" + name + ".asset"); var data = new SerializedObject(item);
        data.FindProperty("identifier").intValue = id; data.FindProperty("displayName").stringValue = label; data.FindProperty("visualPrefab").objectReferenceValue = prefab;
        data.FindProperty("plateState").enumValueIndex = (int)(id == 28 || id == 29 || id == 34 || id == 35 ? RestaurantPlateState.Clean : RestaurantPlateState.None);
        data.ApplyModifiedPropertiesWithoutUndo(); return item;
    }
    private static void Model(Transform root, int id, RestaurantItemCatalog catalog)
    {
        Material dough = Mat("PizzaDough", new Color(0.94f,0.81f,0.54f)), tomato = Mat("PizzaTomato", new Color(0.8f,0.08f,0.03f));
        Material cheese = Mat("PizzaCheese", new Color(1,0.82f,0.15f)), chocolate = Mat("PizzaChocolate", new Color(0.22f,0.09f,0.035f));
        if (id == 17) { Shape(root,"Tomato",PrimitiveType.Sphere,new Vector3(0,0.22f,0),Vector3.one*0.44f,tomato); return; }
        if (id == 18) { Disc(root,"Crushed tomato",0.04f,0.5f,0.04f,tomato); return; }
        if (id == 19) { Shape(root,"Cheese block",PrimitiveType.Cube,new Vector3(0,0.15f,0),new Vector3(0.5f,0.3f,0.4f),cheese); return; }
        if (id == 20) { Cheese(root,0.04f,cheese); return; }
        if (id == 30 || id == 31)
        { Shape(root,"Sauce bottle",PrimitiveType.Cylinder,new Vector3(0,0.22f,0),new Vector3(0.25f,0.22f,0.25f),chocolate); if(id==31) Disc(root,"Shaken cap",0.46f,0.18f,0.02f,cheese); return; }
        int unplated = id == 28 ? 26 : id == 29 ? 27 : id == 34 ? 33 : id == 35 ? 32 : 0;
        if (unplated != 0)
        {
            var plate = (GameObject)PrefabUtility.InstantiatePrefab(catalog.Find(5).VisualPrefab,root); plate.transform.localPosition = Vector3.zero;
            var pizza = (GameObject)PrefabUtility.InstantiatePrefab(catalog.Find(unplated).VisualPrefab,root); pizza.transform.localPosition = Vector3.up*0.06f; return;
        }
        bool baked = id >= 26; bool burnt = id == 27;
        Material crust = burnt ? Mat("PizzaBurnt",new Color(0.08f,0.05f,0.025f)) : baked ? Mat("PizzaCrust",new Color(0.72f,0.4f,0.12f)) : dough;
        Disc(root,"Pizza base",0.055f,0.95f,0.055f,crust);
        bool pendingTomato = id == 21 || id == 24;
        if (id != 23)
        {
            if (pendingTomato) Shape(root,"Tomato to spread",PrimitiveType.Sphere,new Vector3(0,0.14f,0),new Vector3(0.3f,0.12f,0.3f),tomato);
            else Disc(root,"Tomato sauce",0.115f,0.8f,0.008f,burnt?crust:tomato);
        }
        if (id == 23 || id == 24 || id >= 25) Cheese(root,0.14f,burnt?crust:cheese);
        if (id == 32) Shape(root,"Chocolate to spread",PrimitiveType.Sphere,new Vector3(0,0.19f,0),new Vector3(0.25f,0.08f,0.25f),chocolate);
        if (id == 33)
            foreach (float x in new[] {-0.2f,0,0.2f}) Shape(root,"Chocolate drizzle",PrimitiveType.Cube,new Vector3(x,0.17f,0),new Vector3(0.07f,0.02f,0.65f),chocolate);
    }
    private static Material Mat(string name, Color color) => RestaurantInteractionSetup.Material(name,color);
    private static void Disc(Transform root,string name,float y,float width,float height,Material material) => Shape(root,name,PrimitiveType.Cylinder,new Vector3(0,y,0),new Vector3(width,height,width),material);
    private static void Cheese(Transform root,float y,Material material)
    {
        for(int index=0;index<6;index++) { float angle=index*Mathf.PI/3; Shape(root,"Cheese piece",PrimitiveType.Cube,new Vector3(Mathf.Cos(angle)*0.25f,y,Mathf.Sin(angle)*0.25f),new Vector3(0.18f,0.04f,0.15f),material); }
    }
    private static void Shape(Transform root,string name,PrimitiveType type,Vector3 position,Vector3 scale,Material material)
    {
        var shape=GameObject.CreatePrimitive(type); shape.name=name; shape.transform.SetParent(root,false); shape.transform.localPosition=position; shape.transform.localScale=scale;
        shape.GetComponent<Renderer>().sharedMaterial=material; UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>());
    }
}
#endif
