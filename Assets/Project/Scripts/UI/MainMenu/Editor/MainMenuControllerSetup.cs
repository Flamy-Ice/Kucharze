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

// Adds controller focus order and text-field feedback to the saved menu without rebuilding its artwork.
public static class MainMenuControllerSetup
{
    [MenuItem("Tools/Kucharze/Main Menu/Configure Controller Navigation")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        var scene=SceneManager.GetSceneByPath(ProjectAssetPaths.MenuScene);
        if(scene.IsValid() && scene.isDirty) throw new InvalidOperationException("Save Main Menu first.");
        if(!scene.IsValid() || !scene.isLoaded) scene=EditorSceneManager.OpenScene(ProjectAssetPaths.MenuScene);
        ApplyToScene(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        Debug.Log("PASS: Main Menu controller navigation and focused text fields saved.");
    }
    public static void ApplyToScene(Scene scene)
    {
        var navigation=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MainMenuNavigation>(true)).Single();
        var settings=new SerializedObject(navigation); var screens=settings.FindProperty("screens");
        for(int index=0;index<screens.arraySize;index++)
        {
            var screen=(GameObject)screens.GetArrayElementAtIndex(index).objectReferenceValue;
            // Inactive dropdown templates are cloned at runtime and must never receive screen-level focus borders.
            foreach(var dropdown in screen.GetComponentsInChildren<Dropdown>(true))
                foreach(var focus in dropdown.template.GetComponentsInChildren<MenuControlFocus>(true))
                {
                    var generated=focus.transform.Find("Control Focus");
                    if(generated!=null) UnityEngine.Object.DestroyImmediate(generated.gameObject);
                    UnityEngine.Object.DestroyImmediate(focus);
                }
            var controls=screen.GetComponentsInChildren<Selectable>(true)
                .Where(control=>control.GetComponentInParent<Dropdown>(true)==null || control is Dropdown)
                .OrderByDescending(control=>control.transform.position.y).ThenBy(control=>control.transform.position.x).ToArray();
            if(index==1)
            {
                var panel=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<MainMenuOnlinePanel>(true)).Single();
                var online=new SerializedObject(panel);
                controls=new Selectable[]{controls.OfType<InputField>().Single(field=>field.name=="Nickname"),
                    (Selectable)online.FindProperty("hostButton").objectReferenceValue,
                    (Selectable)online.FindProperty("joinCode").objectReferenceValue,
                    (Selectable)online.FindProperty("joinButton").objectReferenceValue,
                    (Selectable)online.FindProperty("cancelButton").objectReferenceValue,
                    controls.Single(control=>control is Button && control.name.StartsWith("Back",StringComparison.Ordinal))};
            }
            var scope=screen.GetComponent<MenuNavigationScope>() ?? screen.AddComponent<MenuNavigationScope>();
            var order=new SerializedObject(scope); var array=order.FindProperty("controls"); array.arraySize=controls.Length;
            for(int item=0;item<controls.Length;item++) array.GetArrayElementAtIndex(item).objectReferenceValue=controls[item];
            order.ApplyModifiedPropertiesWithoutUndo();
            foreach(var field in screen.GetComponentsInChildren<InputField>(true)) ConfigureField(field);
            if(index==2) foreach(var control in controls) ConfigureOption(control);
            if(index==0)
            {
                var play=controls.FirstOrDefault(control=>control.name=="Play");
                if(play!=null) settings.FindProperty("firstSelections").GetArrayElementAtIndex(index).objectReferenceValue=play;
            }
        }
        settings.ApplyModifiedPropertiesWithoutUndo();
        var events=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<EventSystem>(true)).Single();
        if(events.GetComponent<MenuDpadTiming>()==null) events.gameObject.AddComponent<MenuDpadTiming>();
        events.firstSelectedGameObject=null;
        EditorSceneManager.MarkSceneDirty(scene);
    }
    private static void ConfigureField(InputField field)
    {
        field.shouldActivateOnSelect=false; field.lineType=InputField.LineType.SingleLine;
        field.keyboardType=field.name=="JoinCode" ? TouchScreenKeyboardType.ASCIICapable : TouchScreenKeyboardType.Default;
        var outline=field.transform.Find("Field Focus");
        if(outline==null) { outline=new GameObject("Field Focus",typeof(RectTransform),typeof(MenuRoundedPanel)).transform; outline.SetParent(field.transform,false); }
        var rect=(RectTransform)outline; rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
        rect.offsetMin=new Vector2(-5,-5); rect.offsetMax=new Vector2(5,5);
        var graphic=outline.GetComponent<MenuRoundedPanel>(); graphic.color=Color.clear; graphic.raycastTarget=false;
        var style=new SerializedObject(graphic); style.FindProperty("cornerRadius").floatValue=18;
        style.FindProperty("borderWidth").floatValue=4; style.FindProperty("borderColor").colorValue=new Color32(7,171,153,255); style.ApplyModifiedPropertiesWithoutUndo();
        var card=field.GetComponentsInParent<RectTransform>(true).Single(item=>item.name=="PlayCard");
        var hint=card.Find("Typing Hint - "+field.name);
        if(hint!=null) UnityEngine.Object.DestroyImmediate(hint.gameObject);
        hint=field.transform.Find("Typing Hint");
        if(hint!=null) UnityEngine.Object.DestroyImmediate(hint.gameObject);
        var interaction=field.GetComponent<MenuTextField>() ?? field.gameObject.AddComponent<MenuTextField>();
        var serialized=new SerializedObject(interaction); serialized.FindProperty("focusOutline").objectReferenceValue=graphic;
        serialized.FindProperty("typingHint").objectReferenceValue=null; serialized.ApplyModifiedPropertiesWithoutUndo();
        outline.gameObject.SetActive(false);
    }
    private static void ConfigureOption(Selectable control)
    {
        var outline=control.transform.Find("Control Focus");
        if(outline==null) { outline=new GameObject("Control Focus",typeof(RectTransform),typeof(MenuRoundedPanel)).transform; outline.SetParent(control.transform,false); }
        var rect=(RectTransform)outline; rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
        rect.offsetMin=new Vector2(-7,-7); rect.offsetMax=new Vector2(7,7);
        var graphic=outline.GetComponent<MenuRoundedPanel>(); graphic.color=Color.clear; graphic.raycastTarget=false;
        var style=new SerializedObject(graphic); style.FindProperty("cornerRadius").floatValue=14;
        style.FindProperty("borderWidth").floatValue=4; style.FindProperty("borderColor").colorValue=new Color32(7,171,153,255); style.ApplyModifiedPropertiesWithoutUndo();
        var focus=control.GetComponent<MenuControlFocus>() ?? control.gameObject.AddComponent<MenuControlFocus>();
        var settings=new SerializedObject(focus); settings.FindProperty("focusOutline").objectReferenceValue=graphic; settings.ApplyModifiedPropertiesWithoutUndo();
        outline.gameObject.SetActive(false);
    }
    public static void RefreshAll()
    {
        RestaurantControlsSetup.Setup(); Setup();
    }
}
#endif
