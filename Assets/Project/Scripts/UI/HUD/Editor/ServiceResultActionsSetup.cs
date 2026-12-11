#if UNITY_EDITOR && KUCHARZE_ONLINE
using System.Linq;
using ModularMovement;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static ServiceResultScreensSetup;
using Object = UnityEngine.Object;

// Wires the reviewed result cards to online choices and upgrades only their requested content.
public static class ServiceResultActionsSetup
{
    private static readonly Color Ink = new Color32(37, 33, 56, 255), Paper = new Color32(255, 254, 221, 255);
    private static readonly Color Teal = new Color32(20, 117, 101, 255), Muted = new Color32(108, 104, 119, 255);

    [MenuItem("Tools/Kucharze/HUD/Configure Online Result Actions")]
    public static void ConfigureBatch()
    {
        CreateBatch();
        foreach (bool victory in new[] { false, true })
        {
            string path = Art + "/" + (victory ? "VictoryScreen" : "GameOverScreen") + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var body = root.transform.Find("SafeArea/ResponsiveFrame/Presentation");
                var view = root.GetComponent<HudServiceResultScreen>() ?? root.AddComponent<HudServiceResultScreen>();
                var back = body.Find("Back To Lobby").GetComponent<Button>();
                Button retry = null, leave = null;
                TMP_Text voteStatus = null, retryCaption = null, money = null;
                TMP_Text guests = body.Find("Guests Served/Value")?.GetComponent<TMP_Text>();
                TMP_Text time = body.Find("Time Worked/Value")?.GetComponent<TMP_Text>();
                if (victory)
                {
                    foreach (string retired in new[] { "Guests Served", "Time Worked", "Summary Divider" })
                    { var child = body.Find(retired); if (child != null) Object.DestroyImmediate(child.gameObject); }
                    guests = time = null;
                    var earnings = body.Find("Money Earned") as RectTransform;
                    if (earnings == null)
                    {
                        earnings = Panel(body, "Money Earned", new Vector2(270, -40), new Vector2(720, 180), new Color32(239, 239, 222, 255), 24);
                        var icon = Node("Coin Icon", earnings, new Vector2(-190, 15), new Vector2(88, 88)).gameObject.AddComponent<Image>();
                        icon.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Project/Gameplay/UI/HUD/Icons/coin-icon.png");
                        icon.preserveAspect = true; icon.raycastTarget = false;
                        Label(earnings, "Value", "120", new Vector2(30, 15), new Vector2(340, 96), 76, Ink);
                        Label(earnings, "Label", "MONEY EARNED", new Vector2(0, -57), new Vector2(650, 38), 23, Muted);
                    }
                    money = earnings.Find("Value").GetComponent<TMP_Text>();
                }
                else
                {
                    Place(back.transform, new Vector2(75, -339), new Vector2(340, 66));
                    var backLabel = back.transform.Find("Caption").GetComponent<TMP_Text>();
                    Place(backLabel.transform, Vector2.zero, new Vector2(320, 60)); backLabel.fontSize = 26;
                    var footer = body.Find("Footer"); if (footer != null) footer.gameObject.SetActive(false);
                    Place(body.Find("Summary Divider"), new Vector2(270, -125), new Vector2(720, 2));
                    Place(body.Find("Outcome Detail"), new Vector2(270, -151), new Vector2(720, 38));
                    body.Find("Outcome Detail").GetComponent<TMP_Text>().fontSize = 20;
                    retry = ActionButton(body, "Try Again", "TRY AGAIN", new Vector2(270, -252), new Vector2(720, 76), Teal, 30);
                    leave = ActionButton(body, "Leave Party", "LEAVE PARTY", new Vector2(465, -339), new Vector2(340, 66), Ink, 26);
                    if (body.Find("Retry Votes") == null)
                        Label(body, "Retry Votes", "RETRY: 0 / 4 READY", new Vector2(270, -195), new Vector2(720, 38), 22, Teal);
                    voteStatus = body.Find("Retry Votes").GetComponent<TMP_Text>();
                    retryCaption = retry.transform.Find("Caption").GetComponent<TMP_Text>();
                }
                var data = new SerializedObject(view);
                void Reference(string field, Object value) => data.FindProperty(field).objectReferenceValue = value;
                Reference("lobbyButton", back); Reference("retryButton", retry); Reference("leaveButton", leave);
                Reference("retryCaption", retryCaption); Reference("voteStatus", voteStatus); Reference("money", money);
                Reference("guests", guests); Reference("timeWorked", time); Reference("detail", body.Find("Outcome Detail").GetComponent<TMP_Text>());
                data.ApplyModifiedPropertiesWithoutUndo();
                var scope = body.GetComponent<MenuNavigationScope>() ?? body.gameObject.AddComponent<MenuNavigationScope>();
                data = new SerializedObject(scope);
                var controls = new[] { retry, back, leave }.Where(button => button != null).ToArray();
                var array = data.FindProperty("controls"); array.arraySize = controls.Length;
                for (int i = 0; i < controls.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = controls[i];
                data.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        RestaurantDeliveredModelsSetup.Edit(ProjectAssetPaths.NetworkPrefabs + "/LobbySession.prefab", root =>
        { if (root.GetComponent<LobbyResultActions>() == null) root.AddComponent<LobbyResultActions>(); });
        foreach (string scenePath in RestaurantLevelsSetup.Scenes)
        {
            var scene = EditorSceneManager.OpenScene(scenePath);
            var shift = Object.FindAnyObjectByType<RestaurantServiceShift>();
            if (shift.GetComponent<CoinWallet>() == null) shift.gameObject.AddComponent<CoinWallet>();
            if (shift.GetComponent<CoinWalletNetwork>() == null) shift.gameObject.AddComponent<CoinWalletNetwork>();
            var adapter = shift.GetComponent<RestaurantResultScreenNetwork>() ?? shift.gameObject.AddComponent<RestaurantResultScreenNetwork>();
            var data = new SerializedObject(adapter);
            data.FindProperty("gameOverPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/GameOverScreen.prefab").GetComponent<HudServiceResultScreen>();
            data.FindProperty("victoryPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "/VictoryScreen.prefab").GetComponent<HudServiceResultScreen>();
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene);
        }
        foreach (string name in new[] { "GameOverScreen", "VictoryScreen" })
        {
            var scene = EditorSceneManager.OpenScene(Scenes + "/" + name + ".unity");
            var events = Object.FindAnyObjectByType<EventSystem>();
            if (events.GetComponent<MenuDpadTiming>() == null) events.gameObject.AddComponent<MenuDpadTiming>();
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("PASS configured result choices, retry voting, victory earnings and three online restaurant scenes.");
    }

    public static void ConfigureAndBuildBatch()
    {
        ConfigureBatch();
        RestaurantLevelsSetup.BuildProbeBatch();
    }

    private static void Place(Transform target, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)target;
        rect.anchoredPosition = position; rect.sizeDelta = size;
    }

    private static Button ActionButton(Transform parent, string name, string caption, Vector2 position, Vector2 size, Color tint, float fontSize)
    {
        var existing = parent.Find(name);
        if (existing != null) return existing.GetComponent<Button>();
        var rect = Panel(parent, name, position, size, tint, 22);
        var graphic = rect.GetComponent<MenuRoundedPanel>(); graphic.raycastTarget = true;
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = graphic;
        var colors = button.colors; colors.highlightedColor = colors.selectedColor = new Color32(169, 209, 195, 255);
        colors.disabledColor = new Color32(190, 204, 198, 255); button.colors = colors;
        rect.gameObject.AddComponent<MenuSelectableScale>(); rect.gameObject.AddComponent<MenuSoundFeedback>();
        Label(rect, "Caption", caption, Vector2.zero, size - new Vector2(20, 6), fontSize, Paper);
        return button;
    }
}
#endif
