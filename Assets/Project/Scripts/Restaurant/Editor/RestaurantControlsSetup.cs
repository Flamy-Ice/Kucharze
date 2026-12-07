#if UNITY_EDITOR
using System;
using System.Linq;
using ModularMovement;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Saves separate mobile controls in existing examples without rebuilding their kitchens.
public static class RestaurantControlsSetup
{
    public static readonly string[] Scenes = { ProjectAssetPaths.BurgerExampleScene, ProjectAssetPaths.PizzaExampleScene,
        ProjectAssetPaths.KebabExampleScene, ProjectAssetPaths.RestaurantInteractionScene,
        ProjectAssetPaths.PizzaInteractionScene, ProjectAssetPaths.KebabInteractionScene };
    [MenuItem("Tools/Kucharze/Restaurant/Configure Platform Controls")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
        foreach(string path in Scenes)
        {
            var scene=EditorSceneManager.OpenScene(path);
            Configure(scene);
            EditorSceneManager.SaveScene(scene);
        }
#if KUCHARZE_ONLINE
        foreach(string path in new[]{ProjectAssetPaths.GameScene,ProjectAssetPaths.LobbyScene})
        {
            var scene=EditorSceneManager.OpenScene(path);
            var roster=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<HudPlayerRoster>(true)).Single();
            ConfigureDash(Find(roster.transform,"Dash Icon").gameObject);
            // Lobby keeps navigation/menu controls, with Dash as its only action button.
            Find(roster.transform,"Pick Up Icon").gameObject.SetActive(false);
            Find(roster.transform,"Interact Icon").gameObject.SetActive(false);
            if(path==ProjectAssetPaths.LobbyScene) LobbyUISetup.Ensure(scene);
            EditorSceneManager.SaveScene(scene);
        }
#endif
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(ProjectAssetPaths.KebabExampleScene);
        Debug.Log("PASS: separate pickup/work/dash controls saved in six restaurant examples; lobby has Dash only and a white outlined join code.");
    }
    public static void Configure(Scene scene)
    {
        RestaurantAuthoringPlayerSetup.Ensure(scene);
        var hud=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<RestaurantInteractionHud>(true)).Single();
        var local=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<RestaurantInteractionController>(true))
            .OrderBy(player=>player.name,StringComparer.Ordinal).FirstOrDefault();
        RestaurantInteractionSetup.SetReference(hud,"localController",local);
        foreach(var safeArea in hud.GetComponentsInChildren<HudSafeArea>(true)) Stretch((RectTransform)safeArea.transform);
        Transform mobile=Find(hud.transform,"Mobile");
        var old=mobile.Find("Interact");
        if(old!=null && mobile.Find("Pickup")==null) old.name="Pickup";
        Button pickup=ActionButton(mobile,"Pickup","pickup-button.png",new Vector2(-130,130));
        Button work=ActionButton(mobile,"Work","Interact-button.png",new Vector2(-330,130));
        SetEnum(pickup.gameObject.GetComponent<RestaurantInteractionTouchButton>(),"action",(int)RestaurantTouchAction.Pickup);
        SetEnum(work.gameObject.GetComponent<RestaurantInteractionTouchButton>(),"action",(int)RestaurantTouchAction.Work);
        RestaurantInteractionSetup.SetReference(hud,"pickupButton",pickup);
        RestaurantInteractionSetup.SetReference(hud,"interactButton",work);
        var dash=mobile.Find("Dash");
        if(dash==null)
        {
            var item=new GameObject("Dash",typeof(RectTransform),typeof(Image),typeof(OnScreenButton));
            dash=item.transform; dash.SetParent(mobile,false);
            var image=item.GetComponent<Image>(); image.sprite=Sprite("dash-button.png"); image.preserveAspect=true;
        }
        Place((RectTransform)dash,new Vector2(1,0),new Vector2(-130,335),new Vector2(150,150));
        ConfigureDash(dash.gameObject);
        if(mobile.Find("Joystick")==null) CopyJoystick(scene,mobile);
    }
    private static void CopyJoystick(Scene destination,Transform mobile)
    {
        Scene source=SceneManager.GetSceneByPath(ProjectAssetPaths.GameScene);
        bool opened=!source.IsValid() || !source.isLoaded;
        if(opened) source=EditorSceneManager.OpenScene(ProjectAssetPaths.GameScene,OpenSceneMode.Additive);
        try
        {
            var original=source.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<FloatingJoystick>(true)).Single();
            var copy=UnityEngine.Object.Instantiate(original.gameObject,mobile); copy.name="Joystick";
            var rect=(RectTransform)copy.transform; rect.anchorMin=Vector2.zero; rect.anchorMax=new Vector2(0.48f,0.66f); rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        finally { if(opened) EditorSceneManager.CloseScene(source,true); SceneManager.SetActiveScene(destination); }
    }
    public static void ConfigureDash(GameObject button)
    {
        var input=Get<OnScreenButton>(button); input.controlPath="<Gamepad>/buttonEast";
        var fill=button.transform.Find("Recovery");
        if(fill==null)
        {
            fill=new GameObject("Recovery",typeof(RectTransform),typeof(Image)).transform; fill.SetParent(button.transform,false); Stretch((RectTransform)fill);
        }
        var image=fill.GetComponent<Image>(); image.sprite=button.GetComponent<Image>().sprite;
        image.color=new Color(0,0,0,0.6f); image.type=Image.Type.Filled; image.fillMethod=Image.FillMethod.Radial360; image.fillAmount=0; image.raycastTarget=false;
        var oldText=button.transform.Find("Cooldown");
        if(oldText!=null) UnityEngine.Object.DestroyImmediate(oldText.gameObject);
        var view=Get<DashButtonCooldown>(button);
        RestaurantInteractionSetup.SetReference(view,"recoveryFill",image);
        RestaurantInteractionSetup.SetReference(view,"remainingText",null);
    }
    private static Button ActionButton(Transform parent,string name,string sprite,Vector2 position)
    {
        var child=parent.Find(name);
        if(child==null) { child=new GameObject(name,typeof(RectTransform),typeof(Image),typeof(Button)).transform; child.SetParent(parent,false); }
        Place((RectTransform)child,new Vector2(1,0),position,new Vector2(170,170));
        var image=Get<Image>(child.gameObject); image.sprite=Sprite(sprite); image.preserveAspect=true;
        var button=Get<Button>(child.gameObject); button.targetGraphic=image;
        Get<RestaurantInteractionTouchButton>(child.gameObject);
        var oldLabel=child.Find("Action Label");
        if(oldLabel!=null) UnityEngine.Object.DestroyImmediate(oldLabel.gameObject);
        return button;
    }
    private static TMP_Text Label(Transform parent,string name,string caption)
    {
        var child=parent.Find(name);
        if(child==null) { child=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).transform; child.SetParent(parent,false); Stretch((RectTransform)child); }
        var text=child.GetComponent<TMP_Text>(); text.text=caption; text.alignment=TextAlignmentOptions.Bottom; text.raycastTarget=false;
        text.color=Color.white; return text;
    }
    private static Sprite Sprite(string file)
    {
        string path="Assets/Project/Gameplay/UI/HUD/Controls/"+file;
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    private static T Get<T>(GameObject item) where T:Component => item.GetComponent<T>() ?? item.AddComponent<T>();
    private static Transform Find(Transform parent,string name)=>parent.GetComponentsInChildren<Transform>(true).Single(item=>item.name==name);
    private static void Place(RectTransform rect,Vector2 anchor,Vector2 position,Vector2 size)
    { rect.anchorMin=rect.anchorMax=anchor; rect.pivot=new Vector2(0.5f,0.5f); rect.anchoredPosition=position; rect.sizeDelta=size; }
    private static void Stretch(RectTransform rect) { rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=rect.offsetMax=Vector2.zero; }
    private static void SetEnum(UnityEngine.Object target,string field,int value)
    { var serialized=new SerializedObject(target); serialized.FindProperty(field).enumValueIndex=value; serialized.ApplyModifiedPropertiesWithoutUndo(); }
}
#endif
