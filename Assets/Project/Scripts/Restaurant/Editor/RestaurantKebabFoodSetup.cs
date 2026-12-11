#if UNITY_EDITOR
using System;
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Authors kebab food stages and recipes using the existing restaurant data types.
public static class RestaurantKebabFoodSetup
{
    private static string Root => RestaurantKebabSetup.Root;
    public static void Prepare(RestaurantItemCatalog catalog)
    {
        string[] names = { "MeatOnSpit", "KebabMeat", "Tortilla", "Salad", "TortillaWithMeat", "TortillaWithSalad", "FilledTortilla",
            "SpicyOpenKebab", "ChocolateOpenKebab", "RolledSpicyKebab", "SpicyKebab", "BurntKebab", "RolledMagicKebab", "MagicKebab", "OverenchantedKebab",
            "SpicyKebabOnPlate", "BurntKebabOnPlate", "MagicKebabOnPlate", "OverenchantedKebabOnPlate" };
        string[] labels = { "Meat to Collect", "Kebab Meat", "Tortilla", "Salad", "Tortilla with Meat", "Tortilla with Salad", "Filled Tortilla",
            "Spicy Tortilla to Roll", "Chocolate Tortilla to Roll", "Spicy Kebab to Heat", "Its Toilet Time", "Burnt Kebab", "Magic Kebab to Enchant", "Sultan Princess", "Overenchanted Kebab",
            "Its Toilet Time on Plate", "Burnt Kebab on Plate", "Sultan Princess on Plate", "Overenchanted Kebab on Plate" };
        var data = new SerializedObject(catalog); var entries = data.FindProperty("ingredients");
        for (int index = 0; index < names.Length; index++)
        {
            int id = 36 + index; var definition = Item(names[index], labels[index], id, catalog);
            if (catalog.Find(id) != null && catalog.Find(id) != definition) throw new InvalidOperationException("Kebab item identifier already used: " + id);
            if (catalog.Find(id) == null) { int slot = entries.arraySize++; entries.GetArrayElementAtIndex(slot).objectReferenceValue = definition; }
            data.ApplyModifiedPropertiesWithoutUndo(); data.Update();
        }
        var recipe = RestaurantInteractionSetup.Asset<RestaurantAssemblyDefinition>(Root + "/Definitions/KebabAssembly.asset");
        data = new SerializedObject(recipe); data.FindProperty("allowReversedInputs").boolValue = true;
        int[,] pairs = { {38,37,40}, {38,39,41}, {40,39,42}, {41,37,42}, {5,46,51}, {5,47,52}, {5,49,53}, {5,50,54} };
        for (int index = 0; index < pairs.GetLength(0); index++) RestaurantBurgerSetup.EnsureStep(data.FindProperty("steps"), catalog.Find(pairs[index,0]), catalog.Find(pairs[index,1]), catalog.Find(pairs[index,2]));
        data.ApplyModifiedPropertiesWithoutUndo();
        Profile("MeatCollecting", catalog, 36, 37, 1, "Collect meat from spit");
        Profile("HotSauce", catalog, 42, 43, 1, "Prepare and pour hot sauce");
        Profile("ChocolateSauce", catalog, 42, 44, 1, "Prepare and pour chocolate");
        var rolling = Profile("KebabWrapping", catalog, 43, 45, 1, "Roll tortilla");
        data = new SerializedObject(rolling); var variants = data.FindProperty("variants");
        if (variants.arraySize == 0)
        {
            variants.arraySize = 1; var variant = variants.GetArrayElementAtIndex(0);
            variant.FindPropertyRelative("input").objectReferenceValue = catalog.Find(44);
            variant.FindPropertyRelative("result").objectReferenceValue = catalog.Find(48); data.ApplyModifiedPropertiesWithoutUndo();
        }
        Cooking("KebabHeating", catalog, 45, 46, 47, 3, 2, "BURNT");
        Cooking("KebabEnchanting", catalog, 48, 49, 50, 4, 1, "OVERENCHANTED");
        string path = Root + "/Definitions/KebabDining.asset"; bool create = AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(path) == null;
        var dining = RestaurantInteractionSetup.Asset<RestaurantDiningDefinition>(path); data = new SerializedObject(dining);
        var dishes = data.FindProperty("dishes"); if (dishes.arraySize == 0)
        { dishes.arraySize = 2; dishes.GetArrayElementAtIndex(0).objectReferenceValue = catalog.Find(51); dishes.GetArrayElementAtIndex(1).objectReferenceValue = catalog.Find(53); }
        if (create) data.FindProperty("customerCount").intValue = 4;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
    private static RestaurantPreparationDefinition Profile(string name, RestaurantItemCatalog catalog, int input, int output, float duration, string label)
    {
        string path = Root + "/Definitions/" + name + ".asset"; bool create = AssetDatabase.LoadAssetAtPath<RestaurantPreparationDefinition>(path) == null;
        var profile = RestaurantInteractionSetup.Asset<RestaurantPreparationDefinition>(path); var data = new SerializedObject(profile);
        data.FindProperty("input").objectReferenceValue = catalog.Find(input); data.FindProperty("result").objectReferenceValue = catalog.Find(output);
        data.FindProperty("actionLabel").stringValue = label; if (create) data.FindProperty("duration").floatValue = duration;
        data.ApplyModifiedPropertiesWithoutUndo(); return profile;
    }
    private static void Cooking(string name, RestaurantItemCatalog catalog, int raw, int ready, int failed, float cook, float burn, string label)
    {
        string path = Root + "/Definitions/" + name + ".asset"; bool create = AssetDatabase.LoadAssetAtPath<RestaurantCookingDefinition>(path) == null;
        var profile = RestaurantInteractionSetup.Asset<RestaurantCookingDefinition>(path); var data = new SerializedObject(profile);
        data.FindProperty("raw").objectReferenceValue = catalog.Find(raw); data.FindProperty("cooked").objectReferenceValue = catalog.Find(ready); data.FindProperty("burnt").objectReferenceValue = catalog.Find(failed);
        data.FindProperty("overheatedLabel").stringValue = label;
        if (create) { data.FindProperty("cookSeconds").floatValue = cook; data.FindProperty("burnSeconds").floatValue = burn; }
        data.ApplyModifiedPropertiesWithoutUndo();
    }
    private static RestaurantItemDefinition Item(string name, string label, int id, RestaurantItemCatalog catalog)
    {
        string path = ProjectAssetPaths.PrefabPath(ProjectAssetPaths.KebabPrefabs, name); var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var root = new GameObject(label);
            try { Model(root.transform, id, catalog); prefab = PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
        var item = RestaurantInteractionSetup.Asset<RestaurantItemDefinition>(Root + "/Definitions/" + name + ".asset"); var data = new SerializedObject(item);
        data.FindProperty("identifier").intValue = id; data.FindProperty("displayName").stringValue = label; data.FindProperty("visualPrefab").objectReferenceValue = prefab;
        data.FindProperty("plateState").enumValueIndex = (int)(id >= 51 ? RestaurantPlateState.Clean : RestaurantPlateState.None);
        data.ApplyModifiedPropertiesWithoutUndo(); return item;
    }
    private static void Model(Transform root, int id, RestaurantItemCatalog catalog)
    {
        if (id == 36) return; // The spit has its own permanent model; only the collected portion appears in the slot.
        if (id >= 51)
        {
            int loose = id == 51 ? 46 : id == 52 ? 47 : id == 53 ? 49 : 50;
            var plate = (GameObject)PrefabUtility.InstantiatePrefab(catalog.Find(5).VisualPrefab, root); plate.transform.localPosition = Vector3.zero;
            var food = (GameObject)PrefabUtility.InstantiatePrefab(catalog.Find(loose).VisualPrefab, root); food.transform.localPosition = Vector3.up * 0.06f; return;
        }
        var tortilla = Mat("KebabTortilla", new Color(0.9f,0.77f,0.48f));
        var meat = Mat("KebabMeat", new Color(0.4f,0.18f,0.07f)); var salad = Mat("KebabSalad", new Color(0.25f,0.65f,0.12f));
        if (id == 37 || id == 39) { Pieces(root, id == 37 ? meat : salad, 0.04f); return; }
        if (id >= 45)
        {
            bool magic = id >= 48, failed = id == 47 || id == 50;
            var wrap = failed ? Mat("KebabFailed", magic ? new Color(0.28f,0.1f,0.34f) : new Color(0.07f,0.04f,0.02f))
                : magic && id == 49 ? Mat("KebabMagic", new Color(0.57f,0.3f,0.82f)) : tortilla;
            var body = Shape(root,"Rolled tortilla",PrimitiveType.Cylinder,new Vector3(0,0.17f,0),new Vector3(0.36f,0.43f,0.36f),wrap);
            body.transform.localRotation = Quaternion.Euler(90,0,0);
            Shape(root,"Visible filling",PrimitiveType.Sphere,new Vector3(0,0.17f,-0.43f),new Vector3(0.24f,0.22f,0.07f),failed?wrap:salad);
            return;
        }
        Shape(root,"Open tortilla",PrimitiveType.Cylinder,new Vector3(0,0.025f,0),new Vector3(0.95f,0.025f,0.95f),tortilla);
        if (id == 40 || id >= 42) Pieces(root,meat,0.08f);
        if (id == 41 || id >= 42) Pieces(root,salad,0.13f);
        if (id == 43 || id == 44)
        {
            var sauce = Mat(id == 43 ? "KebabHotSauce" : "KebabChocolate", id == 43 ? new Color(0.85f,0.12f,0.03f) : new Color(0.22f,0.09f,0.035f));
            foreach (float x in new[] {-0.2f,0,0.2f}) Shape(root,"Sauce",PrimitiveType.Cube,new Vector3(x,0.17f,0),new Vector3(0.07f,0.025f,0.6f),sauce);
        }
    }
    private static Material Mat(string name, Color color) => RestaurantInteractionSetup.Material(name,color);
    private static void Pieces(Transform root, Material material, float y)
    {
        for (int index=0;index<6;index++) { float angle=index*Mathf.PI/3; Shape(root,"Filling",PrimitiveType.Cube,new Vector3(Mathf.Cos(angle)*0.23f,y,Mathf.Sin(angle)*0.23f),new Vector3(0.2f,0.06f,0.13f),material); }
    }
    public static GameObject Shape(Transform root, string name, PrimitiveType type, Vector3 position, Vector3 scale, Material material)
    {
        var shape=GameObject.CreatePrimitive(type); shape.name=name; shape.transform.SetParent(root,false); shape.transform.localPosition=position; shape.transform.localScale=scale;
        shape.GetComponent<Renderer>().sharedMaterial=material; UnityEngine.Object.DestroyImmediate(shape.GetComponent<Collider>()); return shape;
    }
}
#endif
