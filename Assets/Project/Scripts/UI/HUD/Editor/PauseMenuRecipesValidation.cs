#if UNITY_EDITOR && KUCHARZE_ONLINE
using System;
using System.IO;
using System.Linq;
using ModularMovement;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Checks the saved recipe menus and renders disposable previews without changing authored scenes.
public static class PauseMenuRecipesValidation
{
    public static void Check()
    {
        foreach(string path in new[]{ProjectAssetPaths.LobbyScene,ProjectAssetPaths.GameScene})
        {
            var scene=EditorSceneManager.OpenScene(path);
            var menu=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<HudGameMenu>(true)).Single();
            var settings=new SerializedObject(menu);
            var panel=(GameObject)settings.FindProperty("panel").objectReferenceValue;
            Require(!panel.activeSelf,"Pause menu starts open.");
            var book=panel.GetComponentInChildren<HudRecipeBook>(true); Require(book!=null && book.RecipeCount==6,"Expected six recipe tutorials.");
            Require(book.GetComponent<HudRecipeNavigation>()!=null,"Recipe controller links are missing.");
            Require(scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MenuDpadTiming>(true)).Count()==1,"Expected one menu D-pad timing component.");
            var options=(GameObject)settings.FindProperty("optionsPanel").objectReferenceValue;
            Require(options.GetComponent<MenuNavigationScope>()!=null,"Options has no controller scope.");
            foreach(var control in panel.GetComponentsInChildren<Selectable>(true))
                if(control!=(Button)settings.FindProperty("resumeButton").objectReferenceValue
                    && (control.GetComponentInParent<Dropdown>(true)==null || control is Dropdown))
                    Require(control.GetComponent<MenuControlFocus>()!=null,"A pause control has no controller focus indicator: "+control.name);
            var fits=panel.GetComponentsInChildren<HudPanelFit>(true);
            Require(fits.Length==2,"Options and Recipes must both fit the safe-area viewport.");
            foreach(var fit in fits)
            {
                Require(fit.GetComponentInParent<HudSafeArea>(true)!=null,"Pause card bypasses the safe area.");
                CheckFitSizes(fit.GetComponent<RectTransform>());
            }
            Require(((Button)settings.FindProperty("recipesButton").objectReferenceValue).interactable,"Recipes button is disabled.");
            var data=new SerializedObject(book); var recipes=data.FindProperty("recipes");
            for(int i=0;i<recipes.arraySize;i++)
            {
                var recipe=(RestaurantRecipeTutorial)recipes.GetArrayElementAtIndex(i).objectReferenceValue;
                Require(recipe!=null && recipe.StepCount>=3 && !string.IsNullOrWhiteSpace(recipe.Ingredients),"Incomplete tutorial.");
                Require(new SerializedObject(recipe).FindProperty("icon")!=null,"Recipe icon field is missing.");
                for(int step=0;step<recipe.StepCount;step++)
                {
                    string text=recipe.GetStep(step);
                    Require(!string.IsNullOrWhiteSpace(text),"Empty recipe step.");
                    Require(!text.Contains("Work") && !text.Contains("Pickup") && !text.Contains("dirty plate"),"Recipe contains control or washing instructions.");
                }
            }
            Require(!book.GetComponentsInChildren<Transform>(true).Any(item=>item.name=="Controls"),"Control legend remains visible.");
            Require(book.GetComponentsInChildren<Image>(true).Count(image=>image.name=="SelectedDishIcon" || image.name=="DishIcon")==7,"Expected six list icon slots and a title icon.");
            var content=(GameObject)settings.FindProperty("menuContent").objectReferenceValue;
            foreach(var button in content.GetComponentsInChildren<Button>(true))
                Require(button.targetGraphic is MenuRoundedPanel && button.targetGraphic.color.a==1 && button.transform.Find("Caption")!=null,"Pause button lacks Main Menu styling.");
            if(path==ProjectAssetPaths.GameScene) { Preview(menu,false,1280); Preview(menu,true,1280); Preview(menu,true,1560); }
            if(path==ProjectAssetPaths.GameScene)
            {
                Preview(menu,true,1280,960,false,true); Preview(menu,false,1280,960,true,true);
                Preview(menu,true,1560,720,false,true); Preview(menu,false,1560,720,true,true);
            }
        }
        Debug.Log("PASS: saved Lobby/Kuba recipe guides, six complete recipes, opaque button backings and closed startup state.");
    }
    public static void PlayBatch() { Check(); EditorApplication.EnterPlaymode(); }
    private static void CheckFitSizes(RectTransform source)
    {
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var viewport=new GameObject("Temporary fitting viewport",typeof(RectTransform)).GetComponent<RectTransform>(); SceneManager.MoveGameObjectToScene(viewport.gameObject,scene);
            var card=UnityEngine.Object.Instantiate(source.gameObject,viewport,false).GetComponent<RectTransform>();
            var fit=card.GetComponent<HudPanelFit>();
            foreach(var size in new[]{new Vector2(1920,1080),new Vector2(1340,980),new Vector2(1040,780),new Vector2(2200,900),new Vector2(1300,620),new Vector2(1920,1080)})
            {
                viewport.sizeDelta=size; fit.Refresh();
                var corners=new Vector3[4]; card.GetWorldCorners(corners);
                foreach(var corner in corners)
                {
                    var point=viewport.InverseTransformPoint(corner);
                    Require(point.x>=viewport.rect.xMin+23.5f && point.x<=viewport.rect.xMax-23.5f
                        && point.y>=viewport.rect.yMin+23.5f && point.y<=viewport.rect.yMax-23.5f,"Fitted card crosses viewport padding: "+source.name+" "+size);
                }
                Require(card.anchoredPosition.sqrMagnitude<0.01f && Mathf.Approximately(card.localScale.x,card.localScale.y),"Card is offset or stretched.");
            }
        }
        finally { EditorSceneManager.ClosePreviewScene(scene); }
    }
    private static void Preview(HudGameMenu source,bool recipes,int width,int height=720,bool options=false,bool safeArea=false)
    {
        var scene=EditorSceneManager.NewPreviewScene(); var target=new RenderTexture(width,height,24);
        var texture=new Texture2D(width,height,TextureFormat.RGB24,false); var previous=RenderTexture.active;
        try
        {
            var copy=UnityEngine.Object.Instantiate(source.GetComponent<Canvas>().gameObject); SceneManager.MoveGameObjectToScene(copy,scene);
            var menu=copy.GetComponent<HudGameMenu>(); menu.enabled=false;
            var settings=new SerializedObject(menu); var panel=(GameObject)settings.FindProperty("panel").objectReferenceValue;
            panel.GetComponent<HudMenuBackdrop>().enabled=false; panel.SetActive(true);
            ((GameObject)settings.FindProperty("optionsPanel").objectReferenceValue).SetActive(options);
            ((GameObject)settings.FindProperty("menuContent").objectReferenceValue).SetActive(!recipes && !options);
            ((GameObject)settings.FindProperty("recipesPanel").objectReferenceValue).SetActive(recipes);
            if(recipes) panel.GetComponentInChildren<HudRecipeBook>().SelectRecipe(2);
            Transform focus=recipes ? panel.GetComponentsInChildren<Button>(true).Single(button=>button.name=="Recipe 2").transform
                : options ? panel.GetComponentsInChildren<Slider>(true).Single(slider=>slider.name=="MusicSlider").transform
                : ((GameObject)settings.FindProperty("menuContent").objectReferenceValue).transform.Find("Options");
            if(focus.Find("Control Focus")!=null) focus.Find("Control Focus").gameObject.SetActive(true);
            var camera=new GameObject("Temporary recipe preview camera").AddComponent<Camera>(); SceneManager.MoveGameObjectToScene(camera.gameObject,scene);
            camera.scene=scene; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=new Color(0.25f,0.28f,0.32f); camera.targetTexture=target; camera.aspect=width/(float)height;
            var canvas=copy.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceCamera; canvas.worldCamera=camera; canvas.planeDistance=5;
            var scaler=copy.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize; scaler.scaleFactor=height/1080f;
            foreach(var safe in copy.GetComponentsInChildren<HudSafeArea>(true))
            {
                safe.enabled=false; var area=(RectTransform)safe.transform;
                area.anchorMin=safeArea ? new Vector2(0.06f,0.04f) : Vector2.zero; area.anchorMax=safeArea ? new Vector2(0.96f,0.95f) : Vector2.one;
                area.offsetMin=area.offsetMax=Vector2.zero;
            }
            foreach(var group in panel.GetComponentsInChildren<CanvasGroup>(true)) group.alpha=1;
            Canvas.ForceUpdateCanvases(); foreach(var fit in panel.GetComponentsInChildren<HudPanelFit>(true)) fit.Refresh(); Canvas.ForceUpdateCanvases();
            RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest{destination=target});
            RenderTexture.active=target; texture.ReadPixels(new Rect(0,0,width,height),0,0); texture.Apply();
            string suffix=safeArea ? "-"+height+"-safe" : string.Empty;
            File.WriteAllBytes(Path.Combine(Path.GetTempPath(),"Kucharze-pause-"+(recipes?"recipes":options?"options":"opaque")+"-"+width+suffix+".png"),texture.EncodeToPNG());
        }
        finally { RenderTexture.active=previous; UnityEngine.Object.DestroyImmediate(texture); UnityEngine.Object.DestroyImmediate(target); EditorSceneManager.ClosePreviewScene(scene); }
    }
    private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
}
#endif
