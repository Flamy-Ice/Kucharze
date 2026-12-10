#if UNITY_EDITOR && KUCHARZE_ONLINE
using System;
using System.Linq;
using ModularMovement;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Updates only the existing pause buttons and recipe guide, preserving the world and settings panels.
public static class PauseMenuRecipesSetup
{
    public const string DataRoot="Assets/Project/Gameplay/Restaurant/Tutorials";
    private const string Food="Assets/Project/Gameplay/Restaurant/";
    private static readonly Color Ink=new Color32(37,33,56,255), Paper=new Color32(255,254,221,255);
    [MenuItem("Tools/Kucharze/HUD/Configure Pause Recipes")]
    public static void Setup()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        foreach(string path in new[]{ProjectAssetPaths.GameScene,ProjectAssetPaths.LobbyScene})
        {
            var scene=SceneManager.GetSceneByPath(path);
            if(scene.IsValid() && scene.isDirty) throw new InvalidOperationException("Save "+path+" first.");
        }
        foreach(string path in new[]{ProjectAssetPaths.GameScene,ProjectAssetPaths.LobbyScene})
        {
            var scene=EditorSceneManager.OpenScene(path);
            Configure(scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<HudGameMenu>(true)).Single());
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("PASS: opaque pause buttons and six recipe tutorials saved in Lobby and Kuba.");
    }
    public static void Configure(HudGameMenu menu)
    {
        var settings=new SerializedObject(menu);
        var panel=((GameObject)settings.FindProperty("panel").objectReferenceValue).transform;
        var content=((GameObject)settings.FindProperty("menuContent").objectReferenceValue).transform;
        foreach(var button in content.GetComponentsInChildren<Button>(true)) StylePauseButton(button);
        var recipesButton=content.Find("Recipes").GetComponent<Button>(); recipesButton.interactable=true;
        var recipeData=CreateRecipes();
        foreach(var recipe in recipeData) CleanLegacyInstructions(recipe);
        var old=(GameObject)settings.FindProperty("recipesPanel").objectReferenceValue;
        if(old!=null) UnityEngine.Object.DestroyImmediate(old);
        var root=new GameObject("PauseRecipes",typeof(RectTransform)).transform; root.SetParent(panel,false); Stretch((RectTransform)root);
        var card=Panel(root,"RecipeCard",Vector2.zero,new Vector2(1500,900),new Color32(239,237,222,255),36);
        card.GetComponent<MenuRoundedPanel>().raycastTarget=true;
        Panel(card,"RecipeList",new Vector2(-505,0),new Vector2(460,850),Ink,28);
        Text(card,"Heading","RECIPES",new Vector2(-505,365),new Vector2(400,60),38).color=Paper;
        Panel(card,"DishDetail",new Vector2(235,0),new Vector2(960,850),new Color32(255,254,246,255),28);
        var book=root.gameObject.AddComponent<HudRecipeBook>();
        var data=new SerializedObject(book); var array=data.FindProperty("recipes"); array.arraySize=recipeData.Length;
        var icons=data.FindProperty("recipeIcons"); icons.arraySize=recipeData.Length;
        var recipeButtons=data.FindProperty("recipeButtons"); recipeButtons.arraySize=recipeData.Length;
        var buttons=new System.Collections.Generic.List<Selectable>();
        for(int i=0;i<recipeData.Length;i++)
        {
            array.GetArrayElementAtIndex(i).objectReferenceValue=recipeData[i];
            var button=Button(card,"Recipe "+i,recipeData[i].Title,new Vector2(-505,250-i*100),new Vector2(410,82));
            var label=button.GetComponentInChildren<TMP_Text>(); Place(label.rectTransform,new Vector2(39,0),new Vector2(285,74)); label.alignment=TextAlignmentOptions.MidlineLeft; label.fontSize=26;
            icons.GetArrayElementAtIndex(i).objectReferenceValue=IconSlot(button.transform,"DishIcon",new Vector2(-161,0),new Vector2(60,60),recipeData[i].Icon);
            recipeButtons.GetArrayElementAtIndex(i).objectReferenceValue=button;
            UnityEventTools.AddIntPersistentListener(button.onClick,book.SelectRecipe,i); buttons.Add(button);
        }
        Set(data,"dishIcon",IconSlot(card,"SelectedDishIcon",new Vector2(-125,310),new Vector2(106,106),recipeData[0].Icon));
        var title=Text(card,"RecipeTitle",recipeData[0].Title,new Vector2(327,310),new Vector2(675,105),46); title.alignment=TextAlignmentOptions.MidlineLeft; Set(data,"title",title);
        Panel(card,"IngredientCard",new Vector2(235,150),new Vector2(855,130),new Color32(239,241,226,255),20);
        var heading=Text(card,"IngredientHeading","INGREDIENTS",new Vector2(235,187),new Vector2(790,32),22); heading.alignment=TextAlignmentOptions.MidlineLeft;
        var ingredients=Text(card,"Ingredients","",new Vector2(235,141),new Vector2(790,62),28); ingredients.alignment=TextAlignmentOptions.MidlineLeft; Set(data,"ingredients",ingredients);
        Panel(card,"StepCard",new Vector2(235,-93),new Vector2(855,295),new Color32(245,242,230,255),20);
        Panel(card,"StepBadge",new Vector2(-133,0),new Vector2(58,58),new Color32(29,109,96,255),17);
        var badge=Text(card,"StepBadgeText","01",new Vector2(-133,0),new Vector2(58,58),28); badge.color=Paper; Set(data,"stepBadge",badge);
        var preparation=Text(card,"PreparationHeading","PREPARATION",new Vector2(150,0),new Vector2(450,45),23); preparation.alignment=TextAlignmentOptions.MidlineLeft;
        var instruction=Text(card,"Instruction","",new Vector2(235,-115),new Vector2(785,170),32); instruction.alignment=TextAlignmentOptions.MidlineLeft; Set(data,"instruction",instruction);
        var timing=Text(card,"Timing","",new Vector2(235,-282),new Vector2(855,64),26); timing.color=new Color32(29,109,96,255); Set(data,"timing",timing);
        Set(data,"stepNumber",Text(card,"StepNumber","",new Vector2(235,-360),new Vector2(300,45),24));
        var previous=Button(card,"PreviousStep","PREVIOUS",new Vector2(-70,-360),new Vector2(190,72));
        var next=Button(card,"NextStep","NEXT",new Vector2(540,-360),new Vector2(190,72));
        var back=Button(card,"BackButton","BACK",new Vector2(-505,-365),new Vector2(410,72));
        foreach(var navigationButton in new[]{previous,next,back}) AddHover(navigationButton);
        back.targetGraphic.color=Paper;
        back.GetComponentInChildren<TMP_Text>().color=Ink;
        UnityEventTools.AddPersistentListener(previous.onClick,book.PreviousStep); UnityEventTools.AddPersistentListener(next.onClick,book.NextStep);
        Set(data,"previousButton",previous); Set(data,"nextButton",next); data.ApplyModifiedPropertiesWithoutUndo();
        buttons.Add(previous); buttons.Add(next); buttons.Add(back); Scope(root.gameObject,buttons.ToArray());
        Scope(content.gameObject,new Selectable[]{content.Find("Options").GetComponent<Button>(),recipesButton,content.Find("Leave").GetComponent<Button>()});
        settings.FindProperty("recipesPanel").objectReferenceValue=root.gameObject;
        settings.FindProperty("recipesButton").objectReferenceValue=recipesButton;
        settings.FindProperty("recipesBackButton").objectReferenceValue=back;
        settings.ApplyModifiedPropertiesWithoutUndo(); root.gameObject.SetActive(false);
        PauseMenuLayoutSetup.Configure(menu);
        PauseMenuControllerSetup.Configure(menu);
    }
    [MenuItem("Tools/Kucharze/HUD/Match Pause Buttons To Main Menu")]
    public static void StyleButtons()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
        foreach(string path in new[]{ProjectAssetPaths.GameScene,ProjectAssetPaths.LobbyScene})
        {
            var scene=EditorSceneManager.OpenScene(path);
            var menu=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<HudGameMenu>(true)).Single();
            var content=(GameObject)new SerializedObject(menu).FindProperty("menuContent").objectReferenceValue;
            foreach(var button in content.GetComponentsInChildren<Button>(true)) StylePauseButton(button);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets(); Debug.Log("PASS: pause buttons now match Main Menu styling in Lobby and Kuba.");
    }
    [MenuItem("Tools/Kucharze/HUD/Enable Recipe Navigation Hover")]
    public static void UpdateRecipeHover()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Exit Play Mode first.");
        for(int i=0;i<SceneManager.sceneCount;i++) if(SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
        foreach(string path in new[]{ProjectAssetPaths.GameScene,ProjectAssetPaths.LobbyScene})
        {
            var scene=EditorSceneManager.OpenScene(path);
            var book=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<HudRecipeBook>(true)).Single();
            foreach(var button in book.GetComponentsInChildren<Button>(true))
                if(button.name=="BackButton" || button.name=="PreviousStep" || button.name=="NextStep") AddHover(button);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets(); Debug.Log("PASS: Back/Previous/Next use existing menu hover feedback in Lobby and Kuba.");
    }
    private static void AddHover(Button button)
    {
        if(button.GetComponent<MenuSelectableScale>()==null) button.gameObject.AddComponent<MenuSelectableScale>();
        if(button.GetComponent<MenuSoundFeedback>()==null) button.gameObject.AddComponent<MenuSoundFeedback>();
    }
    private static void StylePauseButton(Button button)
    {
        var image=button.GetComponent<Image>(); if(image==null) return;
        var artwork=button.transform.Find("Artwork");
        if(artwork!=null) UnityEngine.Object.DestroyImmediate(artwork.gameObject);
        var rect=(RectTransform)button.transform; rect.sizeDelta=new Vector2(342,126);
        if(button.transform.Find("OpaqueFill")==null)
            Panel(button.transform,"OpaqueFill",Vector2.zero,rect.sizeDelta,Ink,36);
        var fill=button.transform.Find("OpaqueFill").GetComponent<MenuRoundedPanel>(); Stretch((RectTransform)fill.transform);
        fill.color=Ink;
        var style=new SerializedObject(fill); style.FindProperty("cornerRadius").floatValue=36; style.FindProperty("borderWidth").floatValue=0;
        style.FindProperty("borderColor").colorValue=Ink; style.ApplyModifiedPropertiesWithoutUndo();
        var face=fill.transform.Find("Face");
        if(face==null) face=Panel(fill.transform,"Face",Vector2.zero,rect.sizeDelta,new Color32(75,71,86,255),26);
        Stretch((RectTransform)face); ((RectTransform)face).offsetMin=new Vector2(10,10); ((RectTransform)face).offsetMax=new Vector2(-10,-10);
        var caption=button.transform.Find("Caption")?.GetComponent<TMP_Text>();
        if(caption==null) caption=Text(button.transform,"Caption",string.Empty,Vector2.zero,new Vector2(310,104),60);
        caption.text=button.name=="Leave" ? "end session" : button.name.ToLowerInvariant();
        caption.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Project/Shared/UI/Fonts/TextMeshPro/Jua-Regular SDF.asset");
        caption.fontSize=button.name=="Leave" ? 53 : 60; caption.fontSharedMaterial=CaptionMaterial(caption.font); caption.color=Paper;
        image.sprite=null; image.color=Color.clear; image.raycastTarget=true;
        button.targetGraphic=face.GetComponent<MenuRoundedPanel>();
        var colors=button.colors; colors.normalColor=colors.highlightedColor=colors.selectedColor=Color.white;
        colors.pressedColor=new Color(0.9f,0.9f,0.9f,1); colors.disabledColor=new Color(0.64f,0.64f,0.64f,1); button.colors=colors;
        if(button.GetComponent<MenuSelectableScale>()==null) button.gameObject.AddComponent<MenuSelectableScale>();
        if(button.GetComponent<MenuSoundFeedback>()==null) button.gameObject.AddComponent<MenuSoundFeedback>();
    }
    private static Material CaptionMaterial(TMP_FontAsset font)
    {
        string path=ProjectAssetPaths.HudMaterials+"/PauseButtonCaption.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(material==null)
        {
            ProjectAssetPaths.EnsureFolder(ProjectAssetPaths.HudMaterials);
            material=new Material(font.material) { name="PauseButtonCaption" }; AssetDatabase.CreateAsset(material,path);
        }
        material.DisableKeyword("UNDERLAY_ON"); material.DisableKeyword("UNDERLAY_INNER");
        material.SetColor(ShaderUtilities.ID_OutlineColor,Ink); material.SetFloat(ShaderUtilities.ID_OutlineWidth,0.25f);
        material.SetFloat(ShaderUtilities.ID_FaceDilate,0.5f); material.EnableKeyword("OUTLINE_ON"); EditorUtility.SetDirty(material); return material;
    }
    private static Image IconSlot(Transform parent,string name,Vector2 position,Vector2 size,Sprite sprite)
    {
        var frame=Panel(parent,name+"Slot",position,size,new Color32(226,227,207,255),18);
        var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>(); image.transform.SetParent(frame,false);
        Stretch(image.rectTransform); image.rectTransform.offsetMin=new Vector2(6,6); image.rectTransform.offsetMax=new Vector2(-6,-6);
        image.sprite=sprite; image.enabled=sprite!=null; image.preserveAspect=true; image.raycastTarget=false; return image;
    }
    private static Transform Panel(Transform parent,string name,Vector2 position,Vector2 size,Color color,float radius)
    {
        var rect=new GameObject(name,typeof(RectTransform),typeof(MenuRoundedPanel)).GetComponent<RectTransform>(); rect.SetParent(parent,false); Place(rect,position,size);
        var graphic=rect.GetComponent<MenuRoundedPanel>(); graphic.color=color; graphic.raycastTarget=false;
        var style=new SerializedObject(graphic); style.FindProperty("cornerRadius").floatValue=radius; style.FindProperty("borderWidth").floatValue=0;
        style.FindProperty("borderColor").colorValue=Ink; style.ApplyModifiedPropertiesWithoutUndo(); return rect;
    }
    private static TMP_Text Text(Transform parent,string name,string value,Vector2 position,Vector2 size,int fontSize)
    {
        var text=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>(); text.transform.SetParent(parent,false);
        Place(text.rectTransform,position,size); text.text=value; text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Project/Shared/UI/Fonts/TextMeshPro/NicknameFont.asset");
        text.fontSize=fontSize; text.color=Ink; text.alignment=TextAlignmentOptions.Center; text.raycastTarget=false; return text;
    }
    private static Button Button(Transform parent,string name,string label,Vector2 position,Vector2 size)
    {
        var root=Panel(parent,name,position,size,Ink,22); root.GetComponent<MenuRoundedPanel>().raycastTarget=true;
        var button=root.gameObject.AddComponent<Button>(); button.targetGraphic=root.GetComponent<MenuRoundedPanel>();
        var colors=button.colors; colors.selectedColor=colors.highlightedColor=new Color32(115,210,190,255); colors.disabledColor=Color.white; button.colors=colors;
        var text=Text(root,"Label",label,Vector2.zero,size-new Vector2(20,6),28); text.color=Paper;
        root.gameObject.AddComponent<MenuSoundFeedback>(); return button;
    }
    private static void Scope(GameObject root,Selectable[] controls)
    {
        var scope=root.GetComponent<MenuNavigationScope>() ?? root.AddComponent<MenuNavigationScope>();
        var settings=new SerializedObject(scope); var array=settings.FindProperty("controls"); array.arraySize=controls.Length;
        for(int i=0;i<controls.Length;i++) array.GetArrayElementAtIndex(i).objectReferenceValue=controls[i]; settings.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Set(SerializedObject data,string name,UnityEngine.Object value)=>data.FindProperty(name).objectReferenceValue=value;
    private static void Stretch(RectTransform rect) { rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=rect.offsetMax=Vector2.zero; }
    private static void Place(RectTransform rect,Vector2 position,Vector2 size) { rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*0.5f; rect.anchoredPosition=position; rect.sizeDelta=size; }
    private static RestaurantRecipeTutorial[] CreateRecipes()
    {
        ProjectAssetPaths.EnsureFolder(DataRoot);
        var ordinary=Burger(false); var magic=Burger(true); var pizza=Pizza(false); var chocolate=Pizza(true); var hot=Kebab(false); var enchanted=Kebab(true);
        return new[]{ordinary,magic,pizza,chocolate,hot,enchanted};
    }
    private static RestaurantRecipeTutorial Recipe(string name,string title,string ingredients,params (string text,string timing)[] steps)
    {
        string path=DataRoot+"/"+name+".asset"; var recipe=AssetDatabase.LoadAssetAtPath<RestaurantRecipeTutorial>(path);
        if(recipe!=null) return recipe;
        recipe=ScriptableObject.CreateInstance<RestaurantRecipeTutorial>(); AssetDatabase.CreateAsset(recipe,path);
        var data=new SerializedObject(recipe); data.FindProperty("title").stringValue=title; data.FindProperty("ingredients").stringValue=ingredients;
        var array=data.FindProperty("steps"); array.arraySize=steps.Length;
        for(int i=0;i<steps.Length;i++)
        {
            var step=array.GetArrayElementAtIndex(i); step.FindPropertyRelative("instruction").stringValue=FoodOnly(steps[i].text);
            if(string.IsNullOrEmpty(steps[i].timing)) continue;
            var definition=AssetDatabase.LoadMainAssetAtPath(Food+steps[i].timing+".asset");
            if(definition==null) throw new InvalidOperationException("Missing recipe timing: "+steps[i].timing);
            step.FindPropertyRelative(definition is RestaurantPreparationDefinition ? "preparation" : "cooking").objectReferenceValue=definition;
        }
        data.ApplyModifiedPropertiesWithoutUndo(); return recipe;
    }
    // Removes only the old generated control prompts, leaving recipe identities, icons and timings intact.
    private static void CleanLegacyInstructions(RestaurantRecipeTutorial recipe)
    {
        var data=new SerializedObject(recipe); var steps=data.FindProperty("steps");
        for(int i=steps.arraySize-1;i>=0;i--)
        {
            var step=steps.GetArrayElementAtIndex(i); var text=step.FindPropertyRelative("instruction");
            if(text.stringValue.StartsWith("After the guest eats, collect the dirty plate",StringComparison.Ordinal)) { steps.DeleteArrayElementAtIndex(i); continue; }
            if(text.stringValue.Contains("After eating, wash the dirty plate"))
            {
                text.stringValue="Place the finished dish on a clean plate and serve it to a guest who ordered it.";
                step.FindPropertyRelative("preparation").objectReferenceValue=null;
            }
            text.stringValue=FoodOnly(text.stringValue);
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }
    private static string FoodOnly(string text)=>text
        .Replace("Hold Work to pour matcha.","Pour matcha over the burger.")
        .Replace("and hold Work to flatten it.","and roll it flat.")
        .Replace("and hold Work to crush it.","and crush it into sauce.")
        .Replace("and hold Work to spread the sauce", "and spread the sauce")
        .Replace("and hold Work. Shaking and pouring happen together; no bottle needs carrying.","and coat it with chocolate sauce.")
        .Replace("hold Work: the portion goes straight into empty hands or onto the tortilla you are holding.","collect a portion of meat for the tortilla.")
        .Replace("Hold Work to shake and pour the sauce.","Shake and pour the sauce.")
        .Replace("Hold Work to wrap the seasoned tortilla", "Wrap the seasoned tortilla")
        .Replace(" Pick it up with the separate Pickup action.",string.Empty);
    private static RestaurantRecipeTutorial Burger(bool magic)
    {
        var steps=new System.Collections.Generic.List<(string,string)>{
            ("Take raw meat from the fridge. Place it alone on the stove; heating starts automatically.","Definitions/MeatCooking"),
            ("Take the cooked meat off the stove. Get a bun and combine them on a counter, in either order. Raw or burnt meat cannot make a burger.",null)};
        if(magic) steps.Add(("Place the completed burger at the matcha station. Hold Work to pour matcha. It may already be on a plate.","Definitions/MatchaPreparation"));
        steps.Add(("Add a clean plate from the rack and serve the matching order at the guest's table. Adding a bun or plate on the stove stops frying.",null));
        steps.Add(("After the guest eats, collect the dirty plate, place it in the sink and hold Work. Collect the clean plate and return it to the rack. There are ten shared plates.","Definitions/PlateWashing"));
        return Recipe(magic?"MagicBurger":"Burger",magic?"Heisenburger":"Nothing Burger",magic?"Bun + cooked meat + matcha + clean plate":"Bun + cooked meat + clean plate",steps.ToArray());
    }
    private static RestaurantRecipeTutorial Pizza(bool chocolate)
    {
        var steps=new System.Collections.Generic.List<(string,string)>{
            ("Take dough from the flour supply. Put it on the rolling counter and hold Work to flatten it.","Pizza/Definitions/DoughRolling"),
            ("Take a tomato. Place it on the preparation counter with the cutting board and hold Work to crush it.","Pizza/Definitions/TomatoCrushing"),
            ("Combine the crushed tomato with flat dough. Place it on any storage surface and hold Work to spread the sauce BEFORE adding cheese.","Pizza/Definitions/TomatoSpreading"),
            ("Take cheese, cut it at the preparation counter, then combine the cut cheese with the dough covered in spread sauce.","Pizza/Definitions/CheeseCutting"),
            ("Put the assembled pizza in the oven WITHOUT a plate. Heating is automatic. Remove it when ready; a plate stops baking.","Pizza/Definitions/PizzaBaking")};
        if(chocolate) steps.Add(("Take chocolate from the toilet. Prepare it on a counter for 0.5 s, combine it with the BAKED pizza, then pour it. A plate is optional at this step.","Pizza/Definitions/ChocolateSpreading"));
        steps.Add(("Add a clean plate and serve only the matching order. After eating, wash the dirty plate in the sink, collect it and return it to the rack.","Definitions/PlateWashing"));
        return Recipe(chocolate?"ChocolatePizza":"Pizza",chocolate?"Shitty Special":"Regular Dude",chocolate?"Dough + tomato + cut cheese + chocolate + clean plate":"Dough + tomato + cut cheese + clean plate",steps.ToArray());
    }
    private static RestaurantRecipeTutorial Kebab(bool magic)
    {
        return Recipe(magic?"MagicKebab":"HotKebab",magic?"Sultan Princess":"It's Toilet Time",magic?"Tortilla + spit meat + salad + chocolate sauce + clean plate":"Tortilla + spit meat + salad + hot sauce + clean plate",
            ("Take a tortilla. At the meat spit, hold Work: the portion goes straight into empty hands or onto the tortilla you are holding.","Kebab/Definitions/MeatCollecting"),
            ("Combine tortilla, spit meat and salad on a counter. Meat and salad may be added in either order; each ingredient fits only once.",null),
            (magic?"Take chocolate from the toilet. Prepare it on a counter for 0.5 s, combine it with the filled tortilla, then pour it.":"Place the filled tortilla at the HOT sauce station. Hold Work to shake and pour the sauce.",magic?"Kebab/Definitions/ChocolateSauce":"Kebab/Definitions/HotSauce"),
            ("Hold Work to wrap the seasoned tortilla at a kebab counter or sauce station. Pick it up with the separate Pickup action.","Kebab/Definitions/KebabWrapping"),
            (magic?"Place the wrapped chocolate kebab in the MAGIC CAULDRON without a plate. Remove it when ready; leaving it longer overenchants it.":"Place the wrapped hot kebab in the WARMER without a plate. Remove it when ready; leaving it longer burns it.",magic?"Kebab/Definitions/KebabEnchanting":"Kebab/Definitions/KebabHeating"),
            ("Add a clean plate and serve the matching order. After eating, wash the dirty plate in the sink, collect it and return it to the rack.","Definitions/PlateWashing"));
    }
}
#endif

