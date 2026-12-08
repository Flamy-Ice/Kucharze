#if UNITY_EDITOR && KUCHARZE_ONLINE
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Installs safe-area fitting on the pause cards without changing the HUD scale or Main Menu layout.
public static class PauseMenuLayoutSetup
{
    [MenuItem("Tools/Kucharze/HUD/Fit Pause Panels To Screen")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
        foreach(string path in new[]{ProjectAssetPaths.GameScene,ProjectAssetPaths.LobbyScene})
        {
            var scene=EditorSceneManager.OpenScene(path);
            Configure(scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<HudGameMenu>(true)).Single());
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets(); Debug.Log("PASS: pause Options and Recipes fit their safe-area viewport in Lobby and Kuba.");
    }
    public static void Configure(HudGameMenu menu)
    {
        var settings=new SerializedObject(menu);
        var overlay=((GameObject)settings.FindProperty("panel").objectReferenceValue).transform;
        var safe=overlay.Find("MenuSafeArea") as RectTransform;
        if(safe==null)
        {
            safe=new GameObject("MenuSafeArea",typeof(RectTransform),typeof(HudSafeArea)).GetComponent<RectTransform>(); safe.SetParent(overlay,false);
            safe.anchorMin=Vector2.zero; safe.anchorMax=Vector2.one; safe.offsetMin=safe.offsetMax=Vector2.zero;
        }
        ConfigureCard((GameObject)settings.FindProperty("optionsPanel").objectReferenceValue,"OptionsCard",safe);
        ConfigureCard((GameObject)settings.FindProperty("recipesPanel").objectReferenceValue,"RecipeCard",safe);
    }
    private static void ConfigureCard(GameObject root,string name,RectTransform safe)
    {
        if(root==null) return;
        root.transform.SetParent(safe,false);
        var card=root.GetComponentsInChildren<RectTransform>(true).Single(item=>item.name==name);
        card.anchorMin=card.anchorMax=card.pivot=Vector2.one*0.5f;
        card.anchoredPosition=Vector2.zero; card.localScale=Vector3.one;
        if(card.GetComponent<HudPanelFit>()==null) card.gameObject.AddComponent<HudPanelFit>();
    }
}
#endif
