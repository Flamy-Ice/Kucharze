#if UNITY_EDITOR && KUCHARZE_ONLINE
using System;
using System.Linq;
using ModularMovement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

// Reuses Main Menu focus feedback and input timing for the local pause screens.
public static class PauseMenuControllerSetup
{
    [MenuItem("Tools/Kucharze/HUD/Configure Pause Controller Navigation")]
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
        AssetDatabase.SaveAssets(); Debug.Log("PASS: pause controller navigation, focus borders and D-pad timing saved in Lobby/Kuba.");
    }
    public static void Configure(HudGameMenu menu)
    {
        var settings=new SerializedObject(menu); var panel=(GameObject)settings.FindProperty("panel").objectReferenceValue;
        var dismiss=(Button)settings.FindProperty("resumeButton").objectReferenceValue;
        foreach(var control in panel.GetComponentsInChildren<Selectable>(true))
            if(control!=dismiss && (control.GetComponentInParent<Dropdown>(true)==null || control is Dropdown))
            {
                MainMenuControllerSetup.ConfigureOption(control);
                var surface=control.GetComponent<MenuRoundedPanel>() ?? control.transform.Find("OpaqueFill")?.GetComponent<MenuRoundedPanel>();
                if(surface!=null)
                {
                    float radius=new SerializedObject(surface).FindProperty("cornerRadius").floatValue;
                    var outline=new SerializedObject(control.transform.Find("Control Focus").GetComponent<MenuRoundedPanel>());
                    outline.FindProperty("cornerRadius").floatValue=radius+7; outline.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        SetScope((GameObject)settings.FindProperty("menuContent").objectReferenceValue,new Selectable[]{
            (Button)settings.FindProperty("optionsButton").objectReferenceValue,(Button)settings.FindProperty("recipesButton").objectReferenceValue,
            (Button)settings.FindProperty("leaveButton").objectReferenceValue});
        var options=(GameObject)settings.FindProperty("optionsPanel").objectReferenceValue;
        if(options!=null)
        {
            SetScope(options,options.GetComponentsInChildren<Selectable>(true)
                .Where(control=>control.GetComponentInParent<Dropdown>(true)==null || control is Dropdown)
                .OrderBy(control=>control.name=="MusicSlider"?0:control.name=="SoundsSlider"?1:2).ThenByDescending(control=>control.transform.position.y).ToArray());
            var rows=new SerializedObject(options.GetComponent<MenuNavigationScope>()); rows.FindProperty("followVerticalRows").boolValue=true; rows.ApplyModifiedPropertiesWithoutUndo();
        }
        var events=menu.gameObject.scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<EventSystem>(true)).Single();
        StabilizeNavigation(events.GetComponent<InputSystemUIInputModule>());
        events.firstSelectedGameObject=null;
        if(events.GetComponent<MenuDpadTiming>()==null) events.gameObject.AddComponent<MenuDpadTiming>();
        var book=panel.GetComponentInChildren<HudRecipeBook>(true); if(book==null) return;
        var scope=new SerializedObject(book.GetComponent<MenuNavigationScope>()); scope.FindProperty("manageDirections").boolValue=true; scope.ApplyModifiedPropertiesWithoutUndo();
        var navigation=book.GetComponent<HudRecipeNavigation>() ?? book.gameObject.AddComponent<HudRecipeNavigation>();
        var data=new SerializedObject(navigation); var source=new SerializedObject(book);
        var buttons=source.FindProperty("recipeButtons"); var destination=data.FindProperty("recipeButtons"); destination.arraySize=buttons.arraySize;
        for(int i=0;i<buttons.arraySize;i++) destination.GetArrayElementAtIndex(i).objectReferenceValue=buttons.GetArrayElementAtIndex(i).objectReferenceValue;
        data.FindProperty("previousButton").objectReferenceValue=source.FindProperty("previousButton").objectReferenceValue;
        data.FindProperty("nextButton").objectReferenceValue=source.FindProperty("nextButton").objectReferenceValue;
        data.FindProperty("backButton").objectReferenceValue=settings.FindProperty("recipesBackButton").objectReferenceValue;
        data.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void SetScope(GameObject root,Selectable[] controls)
    {
        if(root==null) return;
        var scope=root.GetComponent<MenuNavigationScope>() ?? root.AddComponent<MenuNavigationScope>();
        var settings=new SerializedObject(scope); var array=settings.FindProperty("controls"); array.arraySize=controls.Length;
        for(int i=0;i<controls.Length;i++) array.GetArrayElementAtIndex(i).objectReferenceValue=controls[i];
        settings.FindProperty("manageDirections").boolValue=true; settings.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void StabilizeNavigation(InputSystemUIInputModule module)
    {
        const string path="Assets/Project/Gameplay/UI/PauseMenu/PauseNavigation.asset";
        var asset=AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
        if(asset==null)
        {
            // Value arbitration keeps a held D-pad active when another binding reports a centered stick.
            // Keep the existing binding layout and all pointer/submit/cancel references unchanged.
            var source=module.move.action;
            asset=ScriptableObject.CreateInstance<InputActionAsset>(); asset.name="PauseNavigation";
            var action=asset.AddActionMap("UI").AddAction("Navigate",InputActionType.Value,expectedControlLayout:"Vector2");
            foreach(var binding in source.bindings) action.AddBinding(binding);
            AssetDatabase.CreateAsset(asset,path);
        }
        var move=asset.FindAction("UI/Navigate",true);
        var reference=AssetDatabase.LoadAllAssetsAtPath(path).OfType<InputActionReference>().FirstOrDefault(item=>item.action==move);
        if(reference==null)
        {
            reference=InputActionReference.Create(move); reference.name="UI/Navigate";
            AssetDatabase.AddObjectToAsset(reference,asset);
        }
        module.move=reference;
    }
}
#endif
