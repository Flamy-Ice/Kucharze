using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace ModularMovement
{
    // Exercises menu navigation and the real InputField editing path only with an explicit probe flag.
    public sealed class MenuControllerProbe : MonoBehaviour
    {
        private Gamepad pad;
        private Keyboard keyboard;
        private Mouse mouse;
        private InputSettings originalSettings,testSettings;
        private bool hadNickname;
        private string savedNickname;
        private float originalMusic;
        private bool capturedMusic;
        private bool originalVsync, capturedVsync, hadVsyncPreference;
        private int savedVsyncPreference;
        private const string NicknameKey="Kucharze.Player.Nickname";
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(Environment.GetCommandLineArgs().Contains("-kucharze-menu-controller")) new GameObject("Explicit menu controller probe").AddComponent<MenuControllerProbe>();
        }
        private IEnumerator Start()
        {
            var stack=new Stack<IEnumerator>(); stack.Push(Run());
            while(stack.Count>0)
            {
                object current;
                try
                {
                    var run=stack.Peek(); if(!run.MoveNext()) { stack.Pop(); continue; }
                    current=run.Current; if(current is IEnumerator nested) { stack.Push(nested); continue; }
                }
                catch(Exception exception) { Finish("FAILED: "+exception,1); yield break; }
                yield return current;
            }
            Finish("PASS: controller-first focus, Home/Play/Options/Credits, explicit skipped-disabled navigation, selected text borders, A edit/confirm, B editing/back/dropdown behavior, native text processing with Polish nickname and code, and Left/Right slider adjustment. Preferences restored.",0);
        }
        private IEnumerator Run()
        {
            hadNickname=PlayerPrefs.HasKey(NicknameKey); savedNickname=PlayerPrefs.GetString(NicknameKey,"");
            originalSettings=InputSystem.settings; testSettings=Instantiate(originalSettings); InputSystem.settings=testSettings;
            testSettings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            testSettings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            pad=InputSystem.AddDevice<Gamepad>(); keyboard=InputSystem.AddDevice<Keyboard>(); mouse=InputSystem.AddDevice<Mouse>();
            yield return new WaitForSeconds(1.1f);
            var navigation=FindObjectsByType<MainMenuNavigation>().Single();
            Require(EventSystem.current.currentSelectedGameObject==null,"Menu unexpectedly selected a control at startup.");
            yield return Tap(GamepadButton.South);
            Require(Selected()!=null && Selected().name=="Play","First controller use did not focus Play.");
            yield return Tap(GamepadButton.South); yield return new WaitForSeconds(0.35f);
            var fields=FindObjectsByType<InputField>();
            var nickname=fields.Single(field=>field.name=="Nickname"); var code=fields.Single(field=>field.name=="JoinCode");
            Require(Selected()==nickname.gameObject && !nickname.isFocused,"Play focus did not return after entrance, or merely selecting a field trapped navigation.");
            Require(nickname.transform.Find("Field Focus").gameObject.activeInHierarchy,"Selected nickname has no visible outline.");
            yield return Tap(GamepadButton.South);
            Require(nickname.isFocused,"A did not start nickname editing.");
            Type(nickname,"Chef Żółć"); yield return null;
            Require(nickname.text=="Chef Żółć" && PlayerNicknameProfile.IsValid(nickname.text),"Native nickname editing rejected supported characters.");
            yield return Tap(GamepadButton.South);
            Require(!nickname.isFocused && Selected()==nickname.gameObject,"A did not finish editing without leaving Play.");
            var host=FindObjectsByType<Button>().Single(button=>button.name.StartsWith("Host",StringComparison.Ordinal));
            yield return NavigateTo(host.name);
            Require(Selected()==host.gameObject,"Valid nickname did not make Host reachable.");
            yield return NavigateTo(code.name);
            Require(Selected()==code.gameObject && !code.isFocused,"Code field could not be reached without activating its editor.");
            Require(code.transform.Find("Field Focus").gameObject.activeInHierarchy && !nickname.transform.Find("Field Focus").gameObject.activeInHierarchy,"Focus outline did not move between fields.");
            yield return Tap(GamepadButton.South); Require(code.isFocused,"A did not start code editing.");
            Type(code,"ABC123"); yield return null;
            Require(code.text=="ABC123","Native code input did not accept the lobby code.");
            yield return Tap(GamepadButton.East);
            Require(code.gameObject.activeInHierarchy && !code.isFocused,"B left Play instead of ending text editing.");
            yield return Tap(GamepadButton.East); yield return new WaitForSeconds(0.3f);
            Require(Selected()!=null && Selected().name=="Play","Back did not restore Home focus.");
            yield return NavigateTo("Options");
            Require(Selected().name=="Options","Home controls do not form a reachable controller order.");
            yield return Tap(GamepadButton.South); yield return new WaitForSeconds(0.35f);
            Require(Selected()!=null && Selected().GetComponent<Slider>()!=null,"Options did not focus its first available slider.");
            var slider=Selected().GetComponent<Slider>(); originalMusic=slider.value; capturedMusic=true;
            Require(slider.transform.Find("Control Focus").gameObject.activeInHierarchy,"Selected slider has no outline.");
            yield return Tap(originalMusic>0.5f?GamepadButton.DpadLeft:GamepadButton.DpadRight);
            Require(Mathf.Abs(slider.value-originalMusic)>0.001f,"Left/Right did not adjust the selected slider.");
            slider.value=originalMusic;
            // Held D-pad repeats sooner, fresh clicks remain immediate, and analog timing stays unchanged.
            var module=EventSystem.current.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            var timing=EventSystem.current.GetComponent<MenuDpadTiming>();
            Require(timing!=null,"D-pad timing is missing.");
            float initialDelay=module.moveRepeatDelay, initialInterval=module.moveRepeatRate;
            float startValue=originalMusic>0.5f ? 0.8f : 0.2f;
            var direction=originalMusic>0.5f ? GamepadButton.DpadLeft : GamepadButton.DpadRight;
            slider.SetValueWithoutNotify(startValue);
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(direction));
            yield return new WaitForSeconds(0.08f);
            float firstStep=slider.value;
            Require(Mathf.Abs(firstStep-startValue)>0.001f,"A fresh D-pad press did not immediately adjust the slider.");
            Require(module.moveRepeatDelay<0.25f && module.moveRepeatRate<0.11f,"D-pad still has a long initial repeat delay.");
            yield return new WaitForSeconds(0.22f);
            Require(Mathf.Abs(slider.value-firstStep)>0.001f,"Held D-pad did not repeat within 0.3 seconds.");
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return new WaitForSeconds(0.06f);
            float releasedValue=slider.value; yield return new WaitForSeconds(0.16f);
            Require(Mathf.Approximately(slider.value,releasedValue),"D-pad continued moving after release.");
            for(int click=0;click<3;click++)
            {
                float before=slider.value; yield return Tap(direction);
                Require(Mathf.Abs(slider.value-before)>0.001f,"A repeated D-pad click was skipped.");
            }
            float beforeReverse=slider.value;
            yield return Tap(direction==GamepadButton.DpadLeft ? GamepadButton.DpadRight : GamepadButton.DpadLeft);
            Require(direction==GamepadButton.DpadLeft ? slider.value>beforeReverse : slider.value<beforeReverse,"D-pad reversal did not respond immediately.");
            InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=new Vector2(0.8f,0)});
            yield return new WaitForSeconds(0.06f);
            Require(Mathf.Approximately(module.moveRepeatDelay,initialDelay) && Mathf.Approximately(module.moveRepeatRate,initialInterval),"Analog timing was changed by the D-pad override.");
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return null;
            timing.enabled=false; yield return null;
            Require(Mathf.Approximately(module.moveRepeatDelay,initialDelay) && Mathf.Approximately(module.moveRepeatRate,initialInterval),"Disabling D-pad timing did not restore native settings.");
            timing.enabled=true; slider.value=originalMusic;
            var video=FindObjectsByType<MenuVideoOptions>().Single();
            var sync=(Toggle)typeof(MenuVideoOptions).GetField("verticalSync",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(video);
            originalVsync=MenuVideoSettings.Instance.VSyncEnabled; capturedVsync=true;
            hadVsyncPreference=PlayerPrefs.HasKey("Kucharze.Video.VSync"); savedVsyncPreference=PlayerPrefs.GetInt("Kucharze.Video.VSync");
            yield return NavigateTo(sync.name);
            Require(sync.transform.Find("Control Focus").gameObject.activeInHierarchy
                && !slider.transform.Find("Control Focus").gameObject.activeInHierarchy,"Options focus did not move to VSync.");
            var fullscreen=FindObjectsByType<Toggle>().Single(toggle=>toggle.name=="Fullscreen");
            Require(sync.navigation.selectOnLeft==fullscreen && fullscreen.navigation.selectOnRight==sync,"Side-by-side toggles do not navigate left/right.");
            yield return Tap(GamepadButton.South);
            Require(sync.isOn!=originalVsync,"A did not toggle VSync.");
            if(sync.isOn) yield return Tap(GamepadButton.South);
            var dropdown=(Dropdown)typeof(MenuVideoOptions).GetField("frameLimit",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(video);
            Require(dropdown.IsInteractable(),"Frame limit did not become available after disabling VSync.");
            yield return NavigateTo(dropdown.name);
            Require(dropdown.transform.Find("Control Focus").gameObject.activeInHierarchy,"Selected dropdown has no outline.");
            yield return Tap(GamepadButton.South);
            Require(dropdown.transform.Find("Dropdown List")!=null,"A did not open the frame limit list.");
            for(int step=0;step<9;step++) yield return Tap(GamepadButton.DpadDown);
            var list=dropdown.transform.Find("Dropdown List"); var scroll=list.GetComponentInChildren<ScrollRect>();
            var selectedRect=Selected().GetComponent<RectTransform>();
            var viewport=scroll.viewport!=null?scroll.viewport:(RectTransform)scroll.transform;
            var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(viewport,selectedRect);
            Require(bounds.min.y>=viewport.rect.yMin-2 && bounds.max.y<=viewport.rect.yMax+2,"Controller dropdown focus scrolled out of view: "+Selected().name+" bounds="+bounds+" viewport="+viewport.rect+" scroll="+scroll.verticalNormalizedPosition);
            yield return Tap(GamepadButton.East); yield return new WaitForSeconds(0.25f);
            Require(dropdown.gameObject.activeInHierarchy && dropdown.transform.Find("Dropdown List")==null,"B did not close the dropdown before its screen.");
            yield return Tap(GamepadButton.East); yield return new WaitForSeconds(0.3f);
            Require(Selected()!=null && Selected().name=="Play","Options Back did not restore Home.");
            yield return NavigateTo("Credits");
            Require(Selected().name=="Credits","Credits cannot be reached from Home.");
            yield return Tap(GamepadButton.South); yield return new WaitForSeconds(0.35f);
            Require(Selected()!=null && Selected().GetComponent<Button>()!=null,"Credits has no focused Back control.");
            yield return Tap(GamepadButton.East); yield return new WaitForSeconds(0.3f);
            yield return Tap(GamepadButton.South); yield return new WaitForSeconds(0.35f);
            nickname=FindObjectsByType<InputField>().Single(field=>field.name=="Nickname");
            code=FindObjectsByType<InputField>().Single(field=>field.name=="JoinCode");
            nickname.text=""; yield return null; yield return null;
            EventSystem.current.SetSelectedGameObject(nickname.gameObject);
            yield return Tap(GamepadButton.DpadDown); Require(Selected()==code.gameObject,"Navigation did not skip disabled Host for an empty nickname.");
            yield return Tap(GamepadButton.DpadDown); Require(Selected().name.StartsWith("Back",StringComparison.Ordinal),"Navigation did not skip disabled Join.");
        }
        private IEnumerator NavigateTo(string name)
        {
            var queue=new Queue<(Selectable control,List<GamepadButton> path)>();
            var visited=new HashSet<Selectable>();
            queue.Enqueue((Selected().GetComponent<Selectable>(),new List<GamepadButton>()));
            while(queue.Count>0)
            {
                var entry=queue.Dequeue(); if(!visited.Add(entry.control)) continue;
                if(entry.control.name==name) { foreach(var direction in entry.path) yield return Tap(direction); yield break; }
                var nav=entry.control.navigation;
                var links=new[]{(nav.selectOnUp,GamepadButton.DpadUp),(nav.selectOnDown,GamepadButton.DpadDown),(nav.selectOnLeft,GamepadButton.DpadLeft),(nav.selectOnRight,GamepadButton.DpadRight)};
                foreach(var link in links) if(link.Item1!=null) { var path=new List<GamepadButton>(entry.path){link.Item2}; queue.Enqueue((link.Item1,path)); }
            }
            throw new InvalidOperationException("No directional path to "+name);
        }
        private IEnumerator Tap(GamepadButton button)
        {
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button)); yield return new WaitForSeconds(0.06f);
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return new WaitForSeconds(0.06f);
        }
        private static void Type(InputField field,string text)
        {
            field.text=""; field.MoveTextEnd(false);
            foreach(char character in text) field.ProcessEvent(new Event{type=EventType.KeyDown,keyCode=KeyCode.None,character=character});
        }
        private static GameObject Selected()=>EventSystem.current.currentSelectedGameObject;
        private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
        private void Finish(string message,int code)
        {
            if(capturedMusic && MenuAudioSettings.Instance!=null) { MenuAudioSettings.Instance.SetMusicVolume(originalMusic); MenuAudioSettings.Instance.Save(); }
            if(capturedVsync && MenuVideoSettings.Instance!=null)
            {
                MenuVideoSettings.Instance.SetVSync(originalVsync);
                if(hadVsyncPreference) PlayerPrefs.SetInt("Kucharze.Video.VSync",savedVsyncPreference); else PlayerPrefs.DeleteKey("Kucharze.Video.VSync");
            }
            if(hadNickname) PlayerPrefs.SetString(NicknameKey,savedNickname); else PlayerPrefs.DeleteKey(NicknameKey); PlayerPrefs.Save();
            if(pad!=null) InputSystem.RemoveDevice(pad); if(keyboard!=null) InputSystem.RemoveDevice(keyboard); if(mouse!=null) InputSystem.RemoveDevice(mouse);
            if(originalSettings!=null) InputSystem.settings=originalSettings; if(testSettings!=null) Destroy(testSettings);
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(),"Kucharze-menu-controller.result"),message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}

