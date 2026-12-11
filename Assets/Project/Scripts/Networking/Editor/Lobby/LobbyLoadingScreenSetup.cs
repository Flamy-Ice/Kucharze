#if UNITY_EDITOR && KUCHARZE_ONLINE
using System;
using ModularMovement;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// Installs the shared loading artwork on the persistent session, without editing restaurant scenes.
public static class LobbyLoadingScreenSetup
{
    public static void ApplyAndBuildProbeBatch()
    {
        ApplyBatch();
        RestaurantLevelsSetup.BuildProbeBatch();
    }

    [MenuItem("Tools/Kucharze/HUD/Configure Loading Screen")]
    public static void ApplyBatch()
    {
        string path = ProjectAssetPaths.NetworkPrefabs + "/LobbySession.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var old = root.transform.Find("LoadingScreen");
            if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject);
            var adapter = root.GetComponent<LobbyLoadingScreen>() ?? root.AddComponent<LobbyLoadingScreen>();
            var canvasRoot = Node("LoadingScreen", root.transform);
            var view = canvasRoot.gameObject.AddComponent<HudLoadingScreen>();
            var canvas = canvasRoot.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var scaler = canvasRoot.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            canvasRoot.gameObject.AddComponent<GraphicRaycaster>();
            var content = Node("Content", canvasRoot);
            var background = content.gameObject.AddComponent<Image>();
            background.color = new Color(.15f, .13f, .22f, 1);
            var safe = Node("SafeArea", content);
            safe.gameObject.AddComponent<HudSafeArea>();
            var card = Node("Card", safe);
            card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
            card.sizeDelta = new Vector2(1050, 680);
            card.gameObject.AddComponent<HudPanelFit>();
            var logo = Node("Logo", card);
            logo.anchorMin = logo.anchorMax = new Vector2(.5f, .5f);
            logo.sizeDelta = new Vector2(850, 360);
            logo.anchoredPosition = new Vector2(0, 110);
            var image = logo.gameObject.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/MainMenu/UI/Artwork/Let it Flush!.png");
            if (image.sprite == null) throw new InvalidOperationException("Loading logo sprite is missing.");
            image.preserveAspect = true;
            image.raycastTarget = false;
            var label = Node("Status", card);
            label.anchorMin = label.anchorMax = new Vector2(.5f, .5f);
            label.sizeDelta = new Vector2(1000, 100);
            label.anchoredPosition = new Vector2(0, -160);
            var text = label.gameObject.AddComponent<Text>();
            text.font = AssetDatabase.LoadAssetAtPath<Font>(ProjectAssetPaths.FontSources + "/Jua-Regular.ttf");
            text.fontSize = 42;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(1, 1, .87f);
            text.raycastTarget = false;
            var spinner = Node("LoadingMark", card);
            spinner.anchorMin = spinner.anchorMax = new Vector2(.5f, .5f);
            spinner.sizeDelta = new Vector2(22, 22);
            spinner.anchoredPosition = new Vector2(0, -255);
            spinner.gameObject.AddComponent<Image>().color = new Color(.1f, .7f, .6f);
            var data = new SerializedObject(view);
            data.FindProperty("content").objectReferenceValue = content.gameObject;
            data.FindProperty("status").objectReferenceValue = text;
            data.FindProperty("spinner").objectReferenceValue = spinner;
            data.ApplyModifiedPropertiesWithoutUndo();
            data = new SerializedObject(adapter);
            data.FindProperty("view").objectReferenceValue = view;
            data.ApplyModifiedPropertiesWithoutUndo();
            view.Present(false, false);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        Debug.Log("Loading screen configured on LobbySession.");
    }

    private static RectTransform Node(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
#endif
