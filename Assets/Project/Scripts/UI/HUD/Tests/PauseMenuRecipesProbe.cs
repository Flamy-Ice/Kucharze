using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace ModularMovement
{
    // Exercises recipe pages, controller buttons and local pause navigation only with an explicit test flag.
    public sealed class PauseMenuRecipesProbe : MonoBehaviour
    {
        private Gamepad pad;
        private InputSettings originalSettings, testSettings;
        private float originalMusic;
        private bool capturedMusic;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(Environment.GetCommandLineArgs().Contains("-kucharze-pause-recipes")) new GameObject("Explicit pause recipes probe").AddComponent<PauseMenuRecipesProbe>();
        }
        private IEnumerator Start()
        {
            var runs=new Stack<IEnumerator>(); runs.Push(Run());
            while(runs.Count>0)
            {
                object current;
                try { var run=runs.Peek(); if(!run.MoveNext()) { runs.Pop(); continue; } current=run.Current; if(current is IEnumerator nested) { runs.Push(nested); continue; } }
                catch(Exception exception) { Finish("FAILED: "+exception,1); yield break; }
                yield return current;
            }
            Finish("PASS: six recipe selections/pages, end bounds and focus recovery, native controller Next/Back/Start, options/back, no time pause, opaque buttons and safe recipe-book disable/reopen.",0);
        }
        private IEnumerator Run()
        {
            originalSettings=InputSystem.settings; testSettings=Instantiate(originalSettings); InputSystem.settings=testSettings;
            testSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            testSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            pad=InputSystem.AddDevice<Gamepad>(); yield return new WaitForSeconds(0.8f);
            var menu=FindObjectsByType<HudGameMenu>().Single();
            yield return CheckController(menu);
            Require(menu.GetComponentsInChildren<HudPanelFit>(true).Length==2,"Pause cards have no responsive fitting.");
            var viewport=new GameObject("Explicit fit resize fixture",typeof(RectTransform)).GetComponent<RectTransform>(); viewport.sizeDelta=new Vector2(1040,780);
            var card=new GameObject("Explicit fit card",typeof(RectTransform)).GetComponent<RectTransform>(); card.SetParent(viewport,false); card.sizeDelta=new Vector2(1500,900);
            var fitting=card.gameObject.AddComponent<HudPanelFit>(); yield return null; yield return null;
            Require(card.localScale.x<0.9f && Mathf.Approximately(card.localScale.x,card.localScale.y),"Runtime fit did not shrink a narrow viewport uniformly.");
            viewport.sizeDelta=new Vector2(1920,1080); yield return null; yield return null;
            Require(Mathf.Approximately(card.localScale.x,1),"Runtime fit did not restore desktop size after resizing.");
            fitting.enabled=false; viewport.sizeDelta=new Vector2(1040,780); yield return null; yield return null;
            Require(Mathf.Approximately(card.localScale.x,1),"Disabled fitter continued changing layout."); Destroy(viewport.gameObject);
            Transform Find(string name)=>menu.GetComponentsInChildren<Transform>(true).Single(item=>item.name==name);
            float scale=Time.timeScale; float started=Time.time;
            menu.Open(); yield return null;
            Require(menu.IsOpen && Time.timeScale==scale,"Local menu changed the world clock.");
            foreach(var button in Find("MenuContent").GetComponentsInChildren<Button>())
                Require(button.targetGraphic.color.a==1,"Pause button backing is transparent.");
            Find("Recipes").GetComponent<Button>().onClick.Invoke(); yield return null;
            var book=Find("PauseRecipes").GetComponent<HudRecipeBook>();
            Require(book.isActiveAndEnabled && book.RecipeCount==6 && !Find("MenuContent").gameObject.activeSelf,"Recipes did not replace the main pause content.");
            var instruction=Find("Instruction").GetComponent<TMP_Text>(); var next=Find("NextStep").GetComponent<Button>(); var previous=Find("PreviousStep").GetComponent<Button>();
            for(int recipe=0;recipe<6;recipe++)
            {
                Find("Recipe "+recipe).GetComponent<Button>().onClick.Invoke();
                Require(book.SelectedRecipe==recipe && book.SelectedStep==0 && !previous.interactable && next.interactable,"Recipe selection did not reset the guide.");
                instruction.ForceMeshUpdate(); Require(!instruction.isTextOverflowing,"First recipe step overflows its panel.");
                int count=0;
                while(next.interactable && count++<20)
                {
                    string before=instruction.text; EventSystem.current.SetSelectedGameObject(next.gameObject);
                    next.onClick.Invoke(); Require(instruction.text!=before,"Next did not advance the instruction.");
                    instruction.ForceMeshUpdate(); Require(!instruction.isTextOverflowing,"Recipe instruction overflows its panel.");
                }
                Require(count<20 && previous.interactable,"Tutorial has no valid end.");
                Require(EventSystem.current.currentSelectedGameObject==previous.gameObject,"Last page left focus on disabled Next.");
                int last=book.SelectedStep; book.NextStep(); Require(book.SelectedStep==last,"Next exceeded the last page.");
                while(previous.interactable) previous.onClick.Invoke();
                book.PreviousStep(); Require(book.SelectedStep==0,"Previous exceeded the first page.");
            }
            book.SelectRecipe(5); EventSystem.current.SetSelectedGameObject(next.gameObject);
            yield return Tap(GamepadButton.South); Require(book.SelectedStep==1,"Controller A did not advance the recipe.");
            yield return Tap(GamepadButton.East); Require(menu.IsOpen && !book.gameObject.activeSelf && Find("MenuContent").gameObject.activeSelf,"Controller Back did not return to pause menu.");
            Find("MenuContent").Find("Options").GetComponent<Button>().onClick.Invoke(); yield return null;
            Require(Find("PauseOptions").gameObject.activeSelf,"Options no longer opens.");
            menu.BackToMenu(); menu.OpenRecipes(); book.enabled=false; menu.Close();
            Require(!menu.IsOpen,"Disabling the recipe viewer broke menu close.");
            book.enabled=true; menu.Open(); menu.OpenRecipes(); yield return null;
            Require(book.SelectedRecipe==0 && book.SelectedStep==0,"Reopening the book did not reset its selection.");
            Require(Time.timeScale==scale && Time.time>started,"Recipe browsing paused the world.");
            yield return Tap(GamepadButton.Start); Require(!menu.IsOpen,"Start did not close pause menu.");
        }
        private IEnumerator CheckController(HudGameMenu menu)
        {
            Transform Find(string name)=>menu.GetComponentsInChildren<Transform>(true).Single(item=>item.name==name);
            void Selected(string name)=>Require(EventSystem.current.currentSelectedGameObject!=null
                && EventSystem.current.currentSelectedGameObject.name==name,"Expected controller focus on "+name+", got "+EventSystem.current.currentSelectedGameObject);
            Require(!menu.IsOpen,"Pause unexpectedly starts open.");
            yield return Tap(GamepadButton.Start); Require(menu.IsOpen,"Controller Start did not open pause menu."); Selected("Options");
            // Centered stick reports must not overwrite a D-pad press during the same input update.
            for(int click=0;click<5;click++)
            {
                yield return NoisyTap(GamepadButton.DpadDown); Selected("Recipes");
                yield return NoisyTap(GamepadButton.DpadUp); Selected("Options");
            }
            for(int report=0;report<20;report++)
            {
                var held=new GamepadState().WithButton(GamepadButton.DpadDown);
                held.leftStick=new Vector2(report%2==0?0.2f:-0.2f,0); InputSystem.QueueStateEvent(pad,held);
                yield return new WaitForSeconds(0.02f);
            }
            Selected("Leave");
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return new WaitForSeconds(0.08f);
            yield return NoisyTap(GamepadButton.DpadUp); Selected("Recipes");
            yield return NoisyTap(GamepadButton.DpadUp); Selected("Options");
            Require(Find("MenuContent").Find("Options/Control Focus").gameObject.activeInHierarchy,"Start did not show a visible selection border.");
            yield return Tap(GamepadButton.South);
            float until=Time.realtimeSinceStartup+2;
            while(Time.realtimeSinceStartup<until && (EventSystem.current.currentSelectedGameObject==null
                || EventSystem.current.currentSelectedGameObject.GetComponent<Slider>()==null)) yield return null;
            yield return null; Selected("MusicSlider");
            var slider=EventSystem.current.currentSelectedGameObject.GetComponent<Slider>();
            Require(slider.transform.Find("Control Focus").gameObject.activeInHierarchy,"Options focus did not return after entrance.");
            originalMusic=slider.value; capturedMusic=true;
            yield return Tap(originalMusic>0.5f?GamepadButton.DpadLeft:GamepadButton.DpadRight);
            Require(Mathf.Abs(slider.value-originalMusic)>0.001f,"Controller did not adjust the slider."); slider.value=originalMusic;
            yield return Tap(GamepadButton.DpadDown); Selected("SoundsSlider");
            yield return Tap(GamepadButton.DpadDown);
            var dropdown=EventSystem.current.currentSelectedGameObject.GetComponent<Dropdown>();
            Require(dropdown!=null,"Options row navigation skipped the display controls.");
            yield return Tap(GamepadButton.South); Require(dropdown.transform.Find("Dropdown List")!=null,"A did not open a pause dropdown.");
            yield return Tap(GamepadButton.DpadDown); yield return Tap(GamepadButton.East); yield return new WaitForSeconds(0.25f);
            Require(Find("PauseOptions").gameObject.activeSelf && dropdown.transform.Find("Dropdown List")==null,"B did not close the dropdown before Options.");
            yield return Tap(GamepadButton.East); Require(Find("MenuContent").gameObject.activeSelf,"B did not leave Options."); Selected("Options");
            yield return Tap(GamepadButton.DpadDown); Selected("Recipes"); yield return Tap(GamepadButton.South);
            var book=Find("PauseRecipes").GetComponent<HudRecipeBook>(); Require(book.isActiveAndEnabled,"A did not open Recipes."); Selected("Recipe 0");
            yield return Tap(GamepadButton.DpadRight); Selected("NextStep"); yield return Tap(GamepadButton.South);
            Require(book.SelectedStep==1,"A did not advance a recipe page.");
            yield return Tap(GamepadButton.LeftShoulder); Require(book.SelectedStep==0,"LB did not move to the previous page.");
            yield return Tap(GamepadButton.RightShoulder); Require(book.SelectedStep==1,"RB did not move to the next page.");
            yield return Tap(GamepadButton.DpadUp); Selected("Recipe 0");
            yield return Tap(GamepadButton.DpadDown); Selected("Recipe 1"); yield return Tap(GamepadButton.South);
            Require(book.SelectedRecipe==1,"A did not select another dish.");
            InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(0,-0.8f)}); yield return new WaitForSeconds(0.08f);
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return new WaitForSeconds(0.08f); Selected("Recipe 2");
            yield return Tap(GamepadButton.South); Require(book.SelectedRecipe==2,"Analog navigation did not select another dish.");
            yield return Tap(GamepadButton.DpadRight); Selected("NextStep"); yield return Tap(GamepadButton.DpadUp); Selected("Recipe 2");
            for(int i=0;i<4;i++) yield return Tap(GamepadButton.DpadDown); Selected("BackButton");
            yield return Tap(GamepadButton.DpadUp); Selected("Recipe 5");
            var navigation=book.GetComponent<HudRecipeNavigation>(); navigation.enabled=false; yield return null;
            navigation.enabled=true; yield return null;
            yield return Tap(GamepadButton.DpadRight); Selected("NextStep");
            yield return Tap(GamepadButton.East); Selected("Recipes");
            yield return Tap(GamepadButton.DpadDown); Selected("Leave"); yield return Tap(GamepadButton.DpadUp); Selected("Recipes");
            yield return Tap(GamepadButton.East); Require(!menu.IsOpen,"B did not resume from the main pause menu.");
            yield return Tap(GamepadButton.Start); Require(menu.IsOpen,"Start did not reopen pause menu."); Selected("Options");
        }
        private IEnumerator Tap(GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button)); yield return new WaitForSeconds(0.08f);
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return new WaitForSeconds(0.08f);
        }
        private IEnumerator NoisyTap(GamepadButton button)
        {
            var state=new GamepadState().WithButton(button); InputSystem.QueueStateEvent(pad,state);
            state.leftStick=new Vector2(0.2f,0); InputSystem.QueueStateEvent(pad,state);
            state.leftStick=new Vector2(-0.2f,0); InputSystem.QueueStateEvent(pad,state);
            yield return new WaitForSeconds(0.08f);
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return new WaitForSeconds(0.08f);
        }
        private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
        private void Finish(string message,int code)
        {
            if(capturedMusic && MenuAudioSettings.Instance!=null) { MenuAudioSettings.Instance.SetMusicVolume(originalMusic); MenuAudioSettings.Instance.Save(); }
            if(pad!=null) InputSystem.RemoveDevice(pad); if(originalSettings!=null) InputSystem.settings=originalSettings; if(testSettings!=null) Destroy(testSettings);
            File.WriteAllText(Path.Combine(Path.GetTempPath(),"Kucharze-pause-recipes.result"),message); Debug.Log(message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
