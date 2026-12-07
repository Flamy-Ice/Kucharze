#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Verifies saved controls and creates temporary visual previews and builds for explicit tests.
public static class RestaurantControlsValidation
{
    public static void PlayBatch()
    {
        EditorSceneManager.OpenScene(ProjectAssetPaths.BurgerExampleScene);
        EditorApplication.EnterPlaymode();
    }
    public static void CheckBatch()
    {
        ProjectMaintenanceValidation.Check();
        RestaurantAuthoringPlayerSetup.Check();
        var input=AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Project/Scripts/Player/Movement/Input/PlayerControls.inputactions");
        var dash=input.FindAction("Player/Dash",true);
        Require(dash.bindings.Any(binding=>binding.path=="<Keyboard>/space") && dash.bindings.Any(binding=>binding.path=="<Gamepad>/buttonEast"),"Dash bindings differ from the approved map.");
        foreach(string path in RestaurantControlsSetup.Scenes)
        {
            var scene=EditorSceneManager.OpenScene(path);
            var hud=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<RestaurantInteractionHud>(true)).Single();
            var settings=new SerializedObject(hud);
            var pickup=(Button)settings.FindProperty("pickupButton").objectReferenceValue;
            var work=(Button)settings.FindProperty("interactButton").objectReferenceValue;
            Require(pickup!=null && work!=null && pickup!=work,"Pickup and work must be separate buttons.");
            Require(pickup.transform.Find("Action Label")==null && work.transform.Find("Action Label")==null,"Mobile action captions remain.");
            var mobile=hud.GetComponentsInChildren<Transform>(true).Single(item=>item.name=="Mobile");
            Require(pickup.transform.IsChildOf(mobile) && work.transform.IsChildOf(mobile),"Actions are outside the mobile area.");
            Require(mobile.GetComponentsInChildren<RestaurantInteractionTouchButton>(true).Length==2
                && mobile.GetComponentsInChildren<FloatingJoystick>(true).Length==1,"Duplicate or missing mobile controls.");
            Require(new SerializedObject(pickup.GetComponent<RestaurantInteractionTouchButton>()).FindProperty("action").enumValueIndex==1
                && new SerializedObject(work.GetComponent<RestaurantInteractionTouchButton>()).FindProperty("action").enumValueIndex==0,"Touch actions were swapped.");
            Require(pickup.GetComponent<Image>().sprite!=null && work.GetComponent<Image>().sprite!=null,"Supplied action artwork was not assigned.");
            Require(mobile.Find("Dash").GetComponent<OnScreenButton>().controlPath=="<Gamepad>/buttonEast"
                && mobile.Find("Dash").GetComponent<DashButtonCooldown>()!=null,"Dash input or recovery feedback is missing.");
            if(path==ProjectAssetPaths.BurgerExampleScene) Preview(hud.GetComponent<Canvas>(),"restaurant");
        }
#if KUCHARZE_ONLINE
        var lobby=EditorSceneManager.OpenScene(ProjectAssetPaths.LobbyScene);
        var roster=lobby.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<HudPlayerRoster>(true)).Single();
        Require(!Find(roster.transform,"Pick Up Icon").gameObject.activeSelf && !Find(roster.transform,"Interact Icon").gameObject.activeSelf
            && Find(roster.transform,"Dash Icon").gameObject.activeSelf,"Lobby must have Dash as its only action button.");
        var code=lobby.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<LobbyCodeDisplay>(true)).Single().GetComponent<TMP_Text>();
        Require(code.color==Color.white && code.fontSharedMaterial.GetFloat(ShaderUtilities.ID_OutlineWidth)>=0.1f
            && code.fontSharedMaterial.IsKeywordEnabled("OUTLINE_ON"),"Lobby code lacks white text or dark outline.");
        code.text=LobbyCodeDisplay.FormatCode("ABC123");
        Preview(code.GetComponentInParent<Canvas>(),"lobby-code");
#endif
        EditorSceneManager.OpenScene(ProjectAssetPaths.KebabExampleScene);
        Debug.Log("PASS: six saved mobile layouts, independent action bindings, unique touch controls/artwork, lobby Dash-only actions and white outlined join code.");
    }
    private static void Preview(Canvas source,string suffix)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        var target=new RenderTexture(1280,720,24);
        var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);
        var oldActive=RenderTexture.active;
        try
        {
            var copy=UnityEngine.Object.Instantiate(source.gameObject); SceneManager.MoveGameObjectToScene(copy,scene);
            var platform=copy.GetComponent<PlatformUI>(); if(platform!=null) platform.enabled=false;
            foreach(var item in copy.GetComponentsInChildren<Transform>(true))
                if(item.name=="Mobile" || item.name=="Joystick Body") item.gameObject.SetActive(true);
            var camera=new GameObject("Temporary controls preview").AddComponent<Camera>(); SceneManager.MoveGameObjectToScene(camera.gameObject,scene);
            camera.scene=scene; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(0.12f,0.16f,0.2f);
            camera.targetTexture=target; camera.aspect=1280f/720;
            var canvas=copy.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=5;
            Canvas.ForceUpdateCanvases();
            RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
            RenderTexture.active=target; texture.ReadPixels(new Rect(0,0,1280,720),0,0); texture.Apply();
            File.WriteAllBytes(Path.Combine(Path.GetTempPath(),"Kucharze-controls-"+suffix+".png"),texture.EncodeToPNG());
        }
        finally { RenderTexture.active=oldActive; UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(target); EditorSceneManager.ClosePreviewScene(scene); }
    }
    public static void BuildBatch() { CheckBatch(); RestaurantKebabSetup.BuildTest(); }
    public static void PrepareLobbyBatch() { RestaurantControlsSetup.Setup(); CheckBatch(); BuildLobbyBatch(); }
    public static void BuildLobbyBatch()
    {
        string path=Path.Combine(Path.GetTempPath(),"KucharzeControlsLobby","Lobby.exe"); Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{ProjectAssetPaths.LobbyScene,ProjectAssetPaths.GameScene,ProjectAssetPaths.MenuScene},
            locationPathName=path,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development });
        Require(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Controls lobby build failed.");
    }
    private static Transform Find(Transform parent,string name)=>parent.GetComponentsInChildren<Transform>(true).Single(item=>item.name==name);
    private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
}
#endif
