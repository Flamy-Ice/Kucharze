#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Installs the approved service loop only in BurgerRestaurant, preserving the other dish examples.
public static class BurgerRestaurantServiceSetup
{
    private const string Data = "Assets/Project/Gameplay/Restaurant/BurgerRestaurant";
    private const string Visuals = "Assets/Project/Placeholders/Restaurant/BurgerRestaurant";
    public static void ApplyBatch()
    {
        var scene = EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene);
        var service = AssetDatabase.LoadAssetAtPath<RestaurantServiceDefinition>(Data + "/ServiceTiming.asset");
        if (service == null) { service = ScriptableObject.CreateInstance<RestaurantServiceDefinition>(); AssetDatabase.CreateAsset(service, Data + "/ServiceTiming.asset"); }
        var tableDefinition = TableDefinition(service);
        var schedule = Object.FindObjectsByType<RestaurantGuestSchedule>().Single(); schedule.enabled = false;
        var shift = schedule.GetComponent<RestaurantServiceShift>();
        if (shift == null) shift = schedule.gameObject.AddComponent<RestaurantServiceShift>();
        Set(shift, "service", service); Set(shift, "dining", AssetDatabase.LoadAssetAtPath<RestaurantDiningDefinition>(ProjectAssetPaths.RestaurantAssets + "/Definitions/BurgerDining.asset"));
        var interactionHud = Object.FindObjectsByType<RestaurantInteractionHud>().Single();
        var hint = new SerializedObject(interactionHud).FindProperty("prompt").objectReferenceValue as TMP_Text;
        if (hint != null) hint.gameObject.SetActive(false);
        foreach (var debug in Object.FindObjectsByType<PlayerMovementDebug>()) debug.enabled = false;
        var safe = interactionHud.transform.Find("Safe Area");
        if (safe == null) throw new InvalidOperationException("Restaurant HUD Safe Area is missing.");
        var old = safe.Find("Service HUD"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var hudRoot = new GameObject("Service HUD", typeof(RectTransform)); hudRoot.transform.SetParent(safe, false);
        Stretch((RectTransform)hudRoot.transform);
        var panel = new GameObject("Clock panel", typeof(RectTransform), typeof(Image)); panel.transform.SetParent(hudRoot.transform, false);
        var rect = (RectTransform)panel.transform; rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0); rect.anchoredPosition = new Vector2(0, 68); rect.sizeDelta = new Vector2(540, 108);
        panel.GetComponent<Image>().color = new Color(.08f, .11f, .13f, .97f); panel.GetComponent<Image>().raycastTarget = false;
        var clockText = Label("Clock", panel.transform, new Vector2(0, .34f), Vector2.one, 48);
        clockText.text = "3:00";
        var timer = panel.AddComponent<CountdownTimer>();
        Set(timer, "timerText", clockText); var clock = new SerializedObject(timer);
        clock.FindProperty("durationSeconds").floatValue = 180; clock.FindProperty("startAutomatically").boolValue = false; clock.ApplyModifiedPropertiesWithoutUndo();
        Set(shift, "timer", timer);
        var status = Label("Service status", panel.transform, Vector2.zero, new Vector2(1, .34f), 23);
        var resultPanel = new GameObject("Service result", typeof(RectTransform), typeof(Image)); resultPanel.transform.SetParent(hudRoot.transform, false);
        Stretch((RectTransform)resultPanel.transform); resultPanel.GetComponent<Image>().color = new Color(.035f, .055f, .065f, .96f);
        var result = Label("Result", resultPanel.transform, new Vector2(.12f, .2f), new Vector2(.88f, .8f), 52);
        resultPanel.SetActive(false);
        var hud = hudRoot.AddComponent<RestaurantServiceHud>(); Set(hud, "shift", shift); Set(hud, "status", status); Set(hud, "resultPanel", resultPanel); Set(hud, "result", result);
        AddQueue(shift);
        var grid = Object.FindAnyObjectByType<RestaurantGrid>();
        foreach (var tile in RestaurantLevelAuthoring.Tiles(grid))
            if (tile.Equipment != null && tile.Equipment.Prefab.GetComponent<RestaurantDiningTable>() != null) Set(tile, "equipment", tableDefinition);
        var entrance = RestaurantLevelAuthoring.Tiles(grid).Single(t => t.Cell == new Vector2Int(-1, -3)); Set(entrance, "south", null);
        RestaurantLevelAuthoring.Rebuild(grid, false);
        foreach (var rig in Object.FindObjectsByType<RestaurantCameraRig>()) { rig.RefreshRoomBounds(); rig.FrameNow(); }
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene);
        BurgerRestaurantSetup.Validate();
        Debug.Log("PASS service setup: hidden debug, 180-second bottom timer, timed guests, external queue and saved references.");
    }
    private static RestaurantObjectDefinition TableDefinition(RestaurantServiceDefinition service)
    {
        string path = Visuals + "/ServiceDiningTable.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            AssetDatabase.CopyAsset(ProjectAssetPaths.PrefabPath(ProjectAssetPaths.RestaurantPrefabs, "DiningTable"), path);
            var root = PrefabUtility.LoadPrefabContents(path);
            try { Set(root.GetComponent<RestaurantDiningTable>(), "service", service); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        string definitionPath = Data + "/ServiceDiningTable.asset";
        var definition = AssetDatabase.LoadAssetAtPath<RestaurantObjectDefinition>(definitionPath);
        if (definition == null)
        {
            definition = ScriptableObject.CreateInstance<RestaurantObjectDefinition>(); Set(definition, "prefab", prefab);
            AssetDatabase.CreateAsset(definition, definitionPath);
        }
        return definition;
    }
    private static void AddQueue(RestaurantServiceShift shift)
    {
        var grid = Object.FindAnyObjectByType<RestaurantGrid>(); var old = grid.transform.Find("Outside Waiting Area");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = new GameObject("Outside Waiting Area"); root.transform.SetParent(grid.transform, false);
        var material = AssetDatabase.LoadAssetAtPath<Material>(Visuals + "/DiningCream.mat");
        Block("Porch", root.transform, new Vector3(-6, -.1f, -9), new Vector3(10, .2f, 4), material, true);
        Block("Left curb", root.transform, new Vector3(-11, .23f, -9), new Vector3(.16f, .46f, 4), material, true);
        Block("Right curb", root.transform, new Vector3(-1, .23f, -9), new Vector3(.16f, .46f, 4), material, true);
        Block("Front curb", root.transform, new Vector3(-6, .23f, -11), new Vector3(10, .46f, .16f), material, true);
        string path = Visuals + "/WaitingGuest.prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null)
        {
            var sample = Object.FindAnyObjectByType<RestaurantDiningView>();
            var guest = new SerializedObject(sample).FindProperty("guestVisual").objectReferenceValue as GameObject;
            var source = Object.Instantiate(guest); source.name = "WaitingGuest"; source.SetActive(true);
            // Recenter the existing placeholder's sitting model onto a queue marker.
            foreach (Transform child in source.transform) child.localPosition -= new Vector3(1.15f, .35f, 0);
            foreach (var collider in source.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(collider);
            prefab = PrefabUtility.SaveAsPrefabAsset(source, path); Object.DestroyImmediate(source);
        }
        var places = new Transform[15];
        for (int i = 0; i < places.Length; i++)
        {
            var marker = new GameObject("Queue place " + (i + 1)); marker.transform.SetParent(root.transform, false);
            int row = i / 5; int column = row % 2 == 0 ? i % 5 : 4 - i % 5;
            marker.transform.localPosition = new Vector3(-2 - column * 2, 0, -8 - row * 1.3f); places[i] = marker.transform;
        }
        var view = root.AddComponent<RestaurantQueueView>(); Set(view, "shift", shift); Set(view, "guestPrefab", prefab);
        var data = new SerializedObject(view); var values = data.FindProperty("places"); values.arraySize = places.Length;
        for (int i = 0; i < places.Length; i++) values.GetArrayElementAtIndex(i).objectReferenceValue = places[i]; data.ApplyModifiedPropertiesWithoutUndo();
    }
    private static TMP_Text Label(string name, Transform parent, Vector2 min, Vector2 max, float size)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>(); label.transform.SetParent(parent, false);
        label.rectTransform.anchorMin = min; label.rectTransform.anchorMax = max; label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        label.fontSize = size; label.alignment = TextAlignmentOptions.Center; label.color = new Color(1, .96f, .79f); label.raycastTarget = false; return label;
    }
    private static void Stretch(RectTransform rect) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero; }
    private static void Set(Object target, string field, Object value) => RestaurantInteractionSetup.SetReference(target, field, value);
    private static void Block(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collision)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube); block.name = name; block.transform.SetParent(parent, false);
        block.transform.localPosition = position; block.transform.localScale = size; block.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision) Object.DestroyImmediate(block.GetComponent<Collider>());
    }
    public static void PlayBatch()
    {
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerRestaurantScene); EditorApplication.EnterPlaymode();
    }
    public static void CheckLegacyBatch()
    {
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerExampleScene);
        RestaurantDiningValidation.CheckRules();
    }
}
#endif
