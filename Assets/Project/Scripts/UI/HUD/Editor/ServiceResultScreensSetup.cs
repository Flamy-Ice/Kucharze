#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Builds editable result-screen drafts and isolated previews without changing match rules or live scenes.
public static class ServiceResultScreensSetup
{
    public const string Art = "Assets/Project/Placeholders/UI/Results/Prefabs";
    public const string Scenes = "Assets/Project/Placeholders/Scenes/Development";
    private static readonly Color Ink = new Color32(37, 33, 56, 255);
    private static readonly Color Paper = new Color32(255, 254, 221, 255);
    private static readonly Color Muted = new Color32(108, 104, 119, 255);
    private static readonly Color Teal = new Color32(20, 117, 101, 255);
    private static readonly Color Coral = new Color32(192, 87, 67, 255);
    private static TMP_FontAsset font;
    private static Material textMaterial;

    [MenuItem("Tools/Kucharze/HUD/Create Result Screen Previews")]
    public static void OpenPreviews()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        CreateBatch();
    }

    public static void CreateBatch()
    {
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Project/Shared/UI/Fonts/TextMeshPro/Jua-Regular SDF.asset");
        if (font == null) throw new InvalidOperationException("The shared Jua font is missing.");
        ProjectAssetPaths.EnsureFolder(Art);
        string materialFolder = "Assets/Project/Placeholders/UI/Results/Materials";
        ProjectAssetPaths.EnsureFolder(materialFolder);
        textMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialFolder + "/ResultText.mat");
        if (textMaterial == null)
        {
            textMaterial = new Material(font.material) { name = "ResultText" };
            textMaterial.DisableKeyword("UNDERLAY_ON");
            textMaterial.DisableKeyword("UNDERLAY_INNER");
            textMaterial.DisableKeyword("OUTLINE_ON");
            textMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0);
            textMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, 0);
            textMaterial.SetColor(ShaderUtilities.ID_FaceColor, Color.white);
            AssetDatabase.CreateAsset(textMaterial, materialFolder + "/ResultText.mat");
        }
        foreach (bool victory in new[] { false, true })
        {
            string name = victory ? "VictoryScreen" : "GameOverScreen";
            string path = Art + "/" + name + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                var root = Build(name, victory);
                try { PrefabUtility.SaveAsPrefabAsset(root, path); }
                finally { Object.DestroyImmediate(root); }
            }
            string scenePath = Scenes + "/" + name + ".unity";
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), scene);
                var camera = new GameObject("Preview Camera").AddComponent<Camera>();
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Ink;
                camera.cullingMask = 0;
                camera.gameObject.AddComponent<AudioListener>();
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
                EditorSceneManager.SaveScene(scene, scenePath);
            }
            var saved = EditorSceneManager.OpenScene(scenePath);
            var canvas = saved.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Canvas>()).Single();
            if (saved.GetRootGameObjects().Length != 3 || canvas.renderMode != RenderMode.ScreenSpaceOverlay
                || canvas.GetComponentsInChildren<HudSafeArea>().Length != 1
                || canvas.GetComponentsInChildren<Button>().Length != (canvas.GetComponent<HudServiceResultScreen>() != null && !victory ? 3 : 1))
                throw new InvalidOperationException("Invalid standalone result preview: " + scenePath);
            if (EditorBuildSettings.scenes.Any(entry => entry.path == scenePath))
                throw new InvalidOperationException("Result previews must not enter the playable build list.");
        }
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Scenes + "/VictoryScreen.unity");
        Debug.Log("PASS two result-screen prefabs and saved/reopened isolated preview scenes. Gameplay scenes and build list unchanged.");
    }

    private static GameObject Build(string name, bool victory)
    {
        Color accent = victory ? Teal : Coral;
        var root = Node(name, null, Vector2.zero, Vector2.zero);
        var canvas = root.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;
        var scaler = root.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        root.gameObject.AddComponent<GraphicRaycaster>();
        var background = Node("Background", root, Vector2.zero, Vector2.zero);
        Stretch(background);
        background.gameObject.AddComponent<Image>().color = Ink;
        var safe = Node("SafeArea", root, Vector2.zero, Vector2.zero);
        Stretch(safe);
        safe.gameObject.AddComponent<HudSafeArea>();
        var fit = Node("ResponsiveFrame", safe, Vector2.zero, new Vector2(1520, 960));
        fit.gameObject.AddComponent<HudPanelFit>();
        var reveal = Node("Presentation", fit, Vector2.zero, fit.sizeDelta);
        reveal.gameObject.AddComponent<CanvasGroup>();
        var entrance = reveal.gameObject.AddComponent<MenuPanelEntrance>();
        var animation = new SerializedObject(entrance);
        animation.FindProperty("durationSeconds").floatValue = .45f;
        animation.FindProperty("intensity").floatValue = .45f;
        animation.FindProperty("startingOffset").vector2Value = new Vector2(0, -70);
        animation.FindProperty("startingScale").floatValue = .94f;
        animation.ApplyModifiedPropertiesWithoutUndo();

        var logo = Node("Game Logo", reveal, new Vector2(0, 440), new Vector2(310, 82));
        var image = logo.gameObject.AddComponent<Image>();
        image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProjectAssetPaths.MenuArtwork + "/Let it Flush!.png");
        image.preserveAspect = true;
        image.raycastTarget = false;
        Panel(reveal, "Card Shadow", new Vector2(0, -35), new Vector2(1480, 790), new Color(0, 0, 0, .22f), 44);
        Panel(reveal, "Cream Card", new Vector2(0, -15), new Vector2(1480, 790), Paper, 44);
        Panel(reveal, "Outcome Sidebar", new Vector2(-470, -15), new Vector2(490, 730), Ink, 30);

        Panel(reveal, "Badge Halo", new Vector2(-470, 160), new Vector2(240, 240), victory
            ? new Color32(42, 59, 65, 255) : new Color32(63, 43, 58, 255), 120);
        Panel(reveal, "Badge Rim", new Vector2(-470, 160), new Vector2(194, 194), Paper, 97);
        Panel(reveal, "Badge Plate", new Vector2(-470, 160), new Vector2(162, 162), new Color32(234, 234, 210, 255), 81);
        if (victory)
        {
            Bar(reveal, "Check Short", new Vector2(-493, 151), new Vector2(24, 58), Teal, 43);
            Bar(reveal, "Check Long", new Vector2(-454, 165), new Vector2(24, 104), Teal, -43);
        }
        else
        {
            Panel(reveal, "Alert Stroke", new Vector2(-470, 180), new Vector2(24, 63), Coral, 12);
            Panel(reveal, "Alert Dot", new Vector2(-470, 122), new Vector2(25, 25), Coral, 13);
        }
        for (int i = 0; i < 6; i++)
        {
            float angle = i * 36 * Mathf.Deg2Rad;
            var spark = Panel(reveal, "Badge Spark " + i, new Vector2(-470 + Mathf.Cos(angle) * 157, 160 + Mathf.Sin(angle) * 147),
                new Vector2(i % 2 == 0 ? 13 : 7, i % 2 == 0 ? 13 : 7), i % 2 == 0 ? accent : Paper, 3);
            spark.localRotation = Quaternion.Euler(0, 0, 45);
        }
        Label(reveal, "Outcome Title", victory ? "VICTORY!" : "GAME\nOVER", new Vector2(-470, -64), new Vector2(460, 190), victory ? 84 : 92, Paper);
        Label(reveal, "Sidebar Caption", victory ? "CHAOS. TEAMWORK. DINNER." : "WELL, THAT GOT MESSY.",
            new Vector2(-470, -230), new Vector2(430, 50), 22, new Color32(223, 220, 207, 255));
        Panel(reveal, "Sidebar Accent", new Vector2(-470, -287), new Vector2(68, 6), accent, 3);

        Panel(reveal, "Outcome Tag", new Vector2(270, 291), new Vector2(300, 44), accent, 22);
        Label(reveal, "Outcome Tag Label", victory ? "SERVICE COMPLETE" : "SERVICE FAILED", new Vector2(270, 291), new Vector2(290, 40), 22, Paper);
        Label(reveal, "Headline", victory ? "Everyone fed. Somehow." : "Someone left hungry.", new Vector2(270, 199), new Vector2(830, 90), 49, Ink);
        Label(reveal, "Description", victory ? "A little chaos. A lot of burgers.\nYour crew made it through the shift."
            : "The guests lost their patience.\nThe kitchen lost its dignity.", new Vector2(270, 108), new Vector2(760, 100), 29, Muted);
        Stat(reveal, "Guests Served", victory ? "12" : "4", "GUESTS SERVED", new Vector2(80, -42));
        Stat(reveal, "Time Worked", victory ? "03:00" : "01:42", "TIME WORKED", new Vector2(460, -42));
        Panel(reveal, "Summary Divider", new Vector2(270, -147), new Vector2(720, 2), new Color32(220, 220, 201, 255), 0);
        Label(reveal, "Outcome Detail", victory ? "ALL GUESTS SERVED" : "PATIENCE RAN OUT", new Vector2(270, -188), new Vector2(720, 52), 24, accent);
        var buttonRoot = Panel(reveal, "Back To Lobby", new Vector2(270, -282), new Vector2(720, 86), Ink, 26);
        var graphic = buttonRoot.GetComponent<MenuRoundedPanel>();
        graphic.raycastTarget = true;
        var button = buttonRoot.gameObject.AddComponent<Button>();
        button.targetGraphic = graphic;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = colors.selectedColor = new Color32(169, 209, 195, 255);
        colors.pressedColor = new Color32(130, 176, 163, 255);
        button.colors = colors;
        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;
        buttonRoot.gameObject.AddComponent<MenuSelectableScale>();
        buttonRoot.gameObject.AddComponent<MenuSoundFeedback>();
        Label(buttonRoot, "Caption", "BACK TO LOBBY", Vector2.zero, new Vector2(690, 74), 34, Paper);
        Label(reveal, "Footer", victory ? "The crew lives to cook another day." : "Same crew. One more try.",
            new Vector2(270, -354), new Vector2(720, 46), 23, Muted);
        Label(reveal, "Brand Footer", "GOOD FOOD. QUESTIONABLE METHODS.", new Vector2(0, -459), new Vector2(1100, 42), 22, new Color32(190, 185, 198, 255));
        return root.gameObject;
    }

    private static void Stat(Transform parent, string name, string value, string caption, Vector2 position)
    {
        var card = Panel(parent, name, position, new Vector2(340, 140), new Color32(239, 239, 222, 255), 22);
        Label(card, "Value", value, new Vector2(0, 20), new Vector2(310, 75), 55, Ink);
        Label(card, "Label", caption, new Vector2(0, -39), new Vector2(310, 35), 21, Muted);
    }

    private static void Bar(Transform parent, string name, Vector2 position, Vector2 size, Color tint, float rotation)
    {
        var bar = Panel(parent, name, position, size, tint, 12);
        bar.localRotation = Quaternion.Euler(0, 0, rotation);
    }

    internal static RectTransform Panel(Transform parent, string name, Vector2 position, Vector2 size, Color tint, float radius)
    {
        var rect = Node(name, parent, position, size);
        var graphic = rect.gameObject.AddComponent<MenuRoundedPanel>();
        graphic.color = tint;
        graphic.raycastTarget = false;
        var data = new SerializedObject(graphic);
        data.FindProperty("cornerRadius").floatValue = radius;
        data.FindProperty("borderWidth").floatValue = 0;
        data.ApplyModifiedPropertiesWithoutUndo();
        return rect;
    }

    internal static void Label(Transform parent, string name, string value, Vector2 position, Vector2 size, float fontSize, Color tint)
    {
        var rect = Node(name, parent, position, size);
        var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSharedMaterial = textMaterial;
        label.text = value;
        label.fontSize = fontSize;
        label.color = tint;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    internal static RectTransform Node(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        if (parent != null) rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * .5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    public static void CreateAndRenderBatch()
    {
        CreateBatch();
        foreach (string name in new[] { "GameOverScreen", "VictoryScreen" })
        foreach (var size in new[] { new Vector2Int(1280, 720), new Vector2Int(2340, 1080) })
        {
            EditorSceneManager.OpenScene(Scenes + "/" + name + ".unity");
            var canvas = Object.FindAnyObjectByType<Canvas>();
            var camera = Object.FindAnyObjectByType<Camera>();
            var target = new RenderTexture(size.x, size.y, 24);
            var texture = new Texture2D(size.x, size.y, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)size.x / size.y;
                camera.cullingMask = ~0;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                Object.FindAnyObjectByType<HudPanelFit>().Refresh();
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(camera, new UniversalRenderPipeline.SingleCameraRequest { destination = target });
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, size.x, size.y), 0, 0);
                texture.Apply();
                File.WriteAllBytes(Path.Combine(Path.GetTempPath(), "KucharzeResults-" + name + "-" + size.x + ".png"), texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                camera.targetTexture = null;
                target.Release();
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(texture);
            }
        }
        EditorSceneManager.OpenScene(Scenes + "/VictoryScreen.unity");
        Debug.Log("PASS rendered both result previews at desktop and wide landscape sizes.");
    }
}
#endif
