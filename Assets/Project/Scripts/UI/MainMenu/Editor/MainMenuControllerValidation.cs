#if UNITY_EDITOR && KUCHARZE_ONLINE
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Verifies the saved menu and creates temporary visual previews/builds for explicit controller tests.
public static class MainMenuControllerValidation
{
    public static void PlayBatch()
    {
        Check();
        EditorApplication.EnterPlaymode();
    }
    public static void Check()
    {
        MainMenuSceneSetup.Validate();
        var scene=EditorSceneManager.OpenScene(ProjectAssetPaths.MenuScene);
        var roots=scene.GetRootGameObjects();
        var fields=roots.SelectMany(root=>root.GetComponentsInChildren<InputField>(true)).ToArray();
        Require(fields.Length==2,"Expected nickname and lobby-code fields.");
        foreach(var field in fields)
        {
            var view=field.GetComponent<MenuTextField>(); Require(view!=null && !field.shouldActivateOnSelect,"Desktop field activation is not explicit.");
            var settings=new SerializedObject(view);
            Require(settings.FindProperty("focusOutline").objectReferenceValue!=null && settings.FindProperty("typingHint").objectReferenceValue==null,"Field must have an outline without typing hints.");
            Require(field.transform.Cast<Transform>().Count(item=>item.name=="Field Focus")==1,"Duplicate field outline.");
            Require(field.keyboardType==(field.name=="JoinCode"?TouchScreenKeyboardType.ASCIICapable:TouchScreenKeyboardType.Default),"Wrong mobile keyboard layout.");
        }
        Require(roots.SelectMany(root=>root.GetComponentsInChildren<MenuNavigationScope>(true)).Count()==4,"A menu screen lacks controller focus order.");
        Require(roots.SelectMany(root=>root.GetComponentsInChildren<EventSystem>(true)).Single().firstSelectedGameObject==null,"Pointer startup must not select a button.");
        Require(roots.SelectMany(root=>root.GetComponentsInChildren<MenuDpadTiming>(true)).Count()==1,"Expected one D-pad timing override on the menu EventSystem.");
        Preview(scene);
        Preview(scene,true);
        Require(roots.SelectMany(root=>root.GetComponentsInChildren<MenuControlFocus>(true)).Count()==7,"Options must have seven control outlines, excluding dropdown templates.");
        Require(!roots.SelectMany(root=>root.GetComponentsInChildren<Text>(true)).Any(text=>text.name.StartsWith("Typing Hint",StringComparison.Ordinal)),"Typing hints remain in the menu.");
        Debug.Log("PASS: saved menu scopes, explicit desktop text activation, phone keyboard layouts, unique field/option outlines without typing hints.");
    }
    public static void CheckAll() { MainMenuControllerSetup.Setup(); RestaurantControlsValidation.CheckBatch(); RestaurantInteractionValidation.CheckRules(); Check(); }
    private static void Preview(Scene source,bool options=false)
    {
        var scene=EditorSceneManager.NewPreviewScene(); var target=new RenderTexture(1280,720,24); var texture=new Texture2D(1280,720,TextureFormat.RGB24,false); var previous=RenderTexture.active;
        try
        {
            var original=source.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Canvas>(true)).Single(canvas=>canvas.name=="MainMenuCanvas");
            var copy=UnityEngine.Object.Instantiate(original.gameObject); SceneManager.MoveGameObjectToScene(copy,scene);
            foreach(var item in copy.GetComponentsInChildren<Transform>(true))
                if(new[]{"HomeCanvas","PlayCanvas","OptionsCanvas","CreditsCanvas"}.Contains(item.name)) item.gameObject.SetActive(item.name==(options?"OptionsCanvas":"PlayCanvas"));
            foreach(var group in copy.GetComponentsInChildren<CanvasGroup>(true)) group.alpha=1;
            var code=copy.GetComponentsInChildren<InputField>(true).Single(field=>field.name=="JoinCode"); code.text="ABC123";
            var nickname=copy.GetComponentsInChildren<InputField>(true).Single(field=>field.name=="Nickname"); nickname.text="Chef Żółć";
            code.transform.Find("Field Focus").gameObject.SetActive(!options);
            if(options) copy.GetComponentsInChildren<Toggle>(true).Single(toggle=>toggle.name=="VSync").transform.Find("Control Focus").gameObject.SetActive(true);
            var camera=new GameObject("Temporary menu focus preview").AddComponent<Camera>(); SceneManager.MoveGameObjectToScene(camera.gameObject,scene);
            camera.scene=scene; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Color.black; camera.targetTexture=target; camera.aspect=1280f/720;
            var canvas=copy.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=5;
            Canvas.ForceUpdateCanvases(); RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
            RenderTexture.active=target; texture.ReadPixels(new Rect(0,0,1280,720),0,0); texture.Apply();
            File.WriteAllBytes(Path.Combine(Path.GetTempPath(),options?"Kucharze-options-focus-preview.png":"Kucharze-menu-focus-preview.png"),texture.EncodeToPNG());
        }
        finally { RenderTexture.active=previous; UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(target); EditorSceneManager.ClosePreviewScene(scene); }
    }
    public static void BuildAll()
    {
        RestaurantControlsValidation.CheckBatch(); Check();
        BuildMenu(); RestaurantKebabSetup.BuildTest();
    }
    public static void RefreshAndBuildMenu() { MainMenuControllerSetup.Setup(); Check(); BuildMenu(); }
    private static void BuildMenu()
    {
        string path=Path.Combine(Path.GetTempPath(),"KucharzeMenuControls","Menu.exe"); Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{ scenes=new[]{ProjectAssetPaths.MenuScene,ProjectAssetPaths.LobbyScene,ProjectAssetPaths.GameScene},
            locationPathName=path,target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development });
        Require(report.summary.result==UnityEditor.Build.Reporting.BuildResult.Succeeded,"Menu controls build failed.");
    }
    private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
}
#endif
