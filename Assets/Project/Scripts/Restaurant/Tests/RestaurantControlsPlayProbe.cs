using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.OnScreen;

namespace ModularMovement
{
    // Exercises independent desktop, gamepad and multi-pointer touch actions only when explicitly requested.
    public sealed class RestaurantControlsPlayProbe : MonoBehaviour
    {
        private Keyboard keyboard;
        private Gamepad pad;
        private InputSettings originalSettings, testSettings;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(!Environment.GetCommandLineArgs().Contains("-kucharze-platform-controls")) return;
            new GameObject("Explicit platform controls probe").AddComponent<RestaurantControlsPlayProbe>();
        }
        private IEnumerator Start()
        {
            var scenario=Run();
            while(true)
            {
                object current;
                try { if(!scenario.MoveNext()) break; current=scenario.Current; }
                catch(Exception exception) { Finish("FAILED: "+exception,1); yield break; }
                yield return current;
            }
            Finish("PASS: separate PC/gamepad pickup, immediate held work/release, no automatic transfer, isolated players, Space/B dash input, blocked-menu release gate, independent touch pointers, joystick plus work and dash cooldown UI.",0);
        }
        private IEnumerator Run()
        {
            // Batch editors have no focused window; simulate focus events and retain queued device states.
            originalSettings=InputSystem.settings; testSettings=Instantiate(originalSettings); InputSystem.settings=testSettings;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var actors=RestaurantProbePlayers.EnsurePair();
            Require(actors.Length==2,"Expected two independent players.");
            foreach(var actor in actors) actor.GetComponent<PlayerMovementResolver>().SimulationEnabled=false;
            keyboard=InputSystem.AddDevice<Keyboard>(); pad=InputSystem.AddDevice<Gamepad>();
            var first=actors[0]; var second=actors[1];
            var input=first.GetComponent<PlayerInputActions>(); var secondInput=second.GetComponent<PlayerInputActions>();
            input.AssignDevices(keyboard); secondInput.AssignDevices(pad);
            first.gameObject.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);
            second.gameObject.SendMessage("OnApplicationFocus",true,SendMessageOptions.DontRequireReceiver);
            var stations=FindObjectsByType<RestaurantStation>();
            var fridge=stations.Single(station=>station.Kind==RestaurantStationKind.IngredientSupply && station.SuppliedIngredient.Identifier==1);
            var work=FindObjectsByType<RestaurantPreparationStation>().Single(station=>station.Preparation.Input.Identifier==7);
            Place(first,fridge,-0.5f); Place(second,fridge,0.5f); yield return null; yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F)); yield return new WaitForSeconds(0.06f);
            Require(first.Item.IsEmpty,"Work took food from a source.");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(0.06f);
            Require(!first.Item.IsEmpty && second.Item.IsEmpty,"PC pickup failed or changed the other player. Focus="+Application.isFocused+" input="+input.InputEnabled+" target="+first.GetComponent<RestaurantInteractionController>().Target+" key="+keyboard.eKey.isPressed);
            ulong meat=first.Item.Identifier;
            yield return new WaitForSeconds(0.25f); Require(first.Item.Identifier==meat,"Holding pickup repeated the transfer.");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(0.06f);
            Require(first.Item.IsEmpty,"PC return did not release the hands.");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South)); yield return new WaitForSeconds(0.06f);
            Require(!second.Item.IsEmpty && first.Item.IsEmpty,"Gamepad pickup was not isolated.");
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.West)); yield return new WaitForSeconds(0.06f);
            Require(second.Item.Definition.Identifier==1,"Gamepad work moved an ingredient.");
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return null;
            uint dashBefore=input.CaptureSnapshot().DashPressCount;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space)); yield return new WaitForSeconds(0.06f);
            Require(input.CaptureSnapshot().DashPressCount>dashBefore && first.Item.IsEmpty,"Space did not independently request Dash.");
            uint secondDashBefore=secondInput.CaptureSnapshot().DashPressCount;
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.East)); yield return new WaitForSeconds(0.06f);
            Require(secondInput.CaptureSnapshot().DashPressCount>secondDashBefore && second.Item.Definition.Identifier==1,"B did not independently request Dash.");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); InputSystem.QueueStateEvent(pad,new GamepadState());
            first.SetItem(new RestaurantItem(900001,first.Catalog.Find(9))); first.NotifyChanged();
            Place(first,work.Station); Place(second,fridge,0.5f); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F)); yield return new WaitForSeconds(0.06f);
            Require(first.Item.Identifier==900001 && work.Station.Item.IsEmpty,"Work placed held food.");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E)); yield return new WaitForSeconds(0.06f);
            Require(first.Item.IsEmpty && !work.IsWorking,"Pickup placement also started work.");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F)); yield return new WaitForSeconds(0.06f);
            Require(work.IsWorking && work.Seconds>0,"F did not start work immediately.");
            Require(RestaurantInteractionRules.CanInteract(first,work.Station),"Own work incorrectly disabled pickup cancellation.");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return new WaitForSeconds(0.06f);
            Require(!work.IsWorking && work.Seconds==0 && first.Item.IsEmpty,"Work release transferred food or failed to reset.");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F)); yield return new WaitForSeconds(0.06f);
            input.SetControlsBlocked(true); yield return null;
            Require(!work.IsWorking,"Menu block did not cancel work.");
            input.SetControlsBlocked(false); yield return new WaitForSeconds(0.12f);
            Require(!work.IsWorking,"Held work resumed through the menu release gate.");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState()); yield return null;
            // Run the same preparation through the second player's physical-pad binding.
            second.SetItem(default); second.NotifyChanged(); Place(first,fridge); Place(second,work.Station); yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.West)); yield return new WaitForSeconds(0.06f);
            Require(work.IsWorking && second.GetComponent<RestaurantPreparationAction>().IsWorking,"X did not start the second player's work.");
            InputSystem.QueueStateEvent(pad,new GamepadState()); yield return new WaitForSeconds(0.06f);
            Require(!work.IsWorking && work.Seconds==0,"X release did not cancel work.");
            Place(second,fridge); Place(first,work.Station); yield return null;
            var hud=FindObjectsByType<RestaurantInteractionHud>().Single();
            hud.GetComponent<PlatformUI>().enabled=false;
            var mobile=hud.GetComponentsInChildren<Transform>(true).Single(item=>item.name=="Mobile"); mobile.gameObject.SetActive(true);
            var touch=mobile.Find("Work").GetComponent<RestaurantInteractionTouchButton>();
            var pickup=mobile.Find("Pickup").GetComponent<RestaurantInteractionTouchButton>();
            touch.Bind(first.GetComponent<RestaurantInteractionController>()); pickup.Bind(first.GetComponent<RestaurantInteractionController>());
            var pointer=new PointerEventData(EventSystem.current){pointerId=21,button=PointerEventData.InputButton.Left};
            touch.OnPointerDown(pointer);
            Require(work.IsWorking,"Touch did not immediately start work. Target="+first.GetComponent<RestaurantInteractionController>().Target+" canRequest="+first.GetComponent<RestaurantInteractionController>().CanRequest);
            yield return new WaitForSeconds(0.06f);
            Require(work.IsWorking,"Touch did not stay working. Target="+first.GetComponent<RestaurantInteractionController>().Target+" input="+input.InputEnabled+" item="+work.Station.Item.Definition.Identifier+" request="+first.GetComponent<PlayerStates>().RequestedHorizontalVelocity);
            touch.OnPointerUp(new PointerEventData(EventSystem.current){pointerId=22}); yield return new WaitForSeconds(0.06f);
            Require(work.IsWorking,"A different finger released the work button.");
            var joystick=mobile.GetComponentInChildren<FloatingJoystick>();
            input.AssignDevices(keyboard,joystick.control.device);
            var stickPointer=new PointerEventData(EventSystem.current){pointerId=30,button=PointerEventData.InputButton.Left,position=new Vector2(220,180)};
            joystick.OnPointerDown(stickPointer); stickPointer.position+=Vector2.right*120; joystick.OnDrag(stickPointer);
            yield return new WaitForSeconds(0.06f);
            Require(input.CaptureSnapshot().Move.x>0.2f && work.IsWorking,"Joystick and work did not retain separate fingers.");
            joystick.OnPointerUp(stickPointer); touch.OnPointerUp(pointer); yield return new WaitForSeconds(0.06f);
            Require(!work.IsWorking && first.Item.IsEmpty,"Touch release picked up food.");
            pickup.OnPointerDown(pointer); pickup.OnPointerUp(pointer); yield return new WaitForSeconds(0.06f);
            Require(first.Item.Identifier==900001 && work.Station.Item.IsEmpty,"Dedicated touch pickup failed.");
            var pickupButton=pickup.GetComponent<UnityEngine.UI.Button>();
            Require(pickupButton.interactable,"Valid placement was not enabled.");
            first.SetItem(default); first.NotifyChanged(); yield return null; yield return null;
            Require(!pickupButton.interactable,"An empty station with empty hands still enabled pickup.");
            pickup.OnPointerDown(pointer); pickup.OnPointerUp(pointer);
            Require(first.Item.IsEmpty && work.Station.Item.IsEmpty,"A disabled touch button transferred an item.");
            Place(first,fridge); yield return null; yield return null;
            Require(pickupButton.interactable,"A stocked source did not enable pickup.");
            first.SetItem(new RestaurantItem(900002,first.Catalog.Find(9))); first.NotifyChanged(); yield return null; yield return null;
            Require(!pickupButton.interactable,"A source accepting no held burger still enabled pickup.");
            pickup.OnPointerDown(pointer); pickup.OnPointerUp(pointer);
            Require(first.Item.Identifier==900002,"A disabled source button changed the held dish.");
            var dashButton=mobile.Find("Dash");
            Require(dashButton.GetComponent<OnScreenButton>().controlPath=="<Gamepad>/buttonEast" && dashButton.GetComponent<DashButtonCooldown>()!=null,"Mobile Dash feedback is missing.");
            var firstDash=first.GetComponent<PlayerDash>(); var secondDash=second.GetComponent<PlayerDash>();
            var firstState=firstDash.CaptureSimulation(); firstState.Cooldown=0.6f; firstDash.RestoreSimulation(firstState);
            var secondState=secondDash.CaptureSimulation(); secondState.Cooldown=0.2f; secondDash.RestoreSimulation(secondState);
            yield return null;
            var recovery=dashButton.Find("Recovery").GetComponent<UnityEngine.UI.Image>();
            Require(recovery.fillAmount==1,"Dash was not fully gray during recovery.");
            firstState.Cooldown=0; firstState.Remaining=0.1f; firstState.Duration=0.15f; firstDash.RestoreSimulation(firstState);
            yield return null;
            Require(recovery.fillAmount==1,"Dash stayed bright during its active burst.");
            firstState.Remaining=0; firstDash.RestoreSimulation(firstState); yield return null;
            Require(recovery.fillAmount==0,"Ready dash did not immediately regain its normal appearance.");
            Require(dashButton.Find("Cooldown")==null,"The dash button still has a countdown label.");
            firstDash.enabled=false; yield return null;
            Require(recovery.fillAmount==0,"Disabling local Dash borrowed another player's cooldown.");
            firstDash.enabled=true;
            RestaurantLocalInteractionProbe.Capture(Camera.main,"Kucharze-controls-mobile.png");
        }
        private static void Place(RestaurantCarrier carrier,RestaurantStation station,float x=0)
        {
            var motor=carrier.GetComponent<PlayerMotor>(); var state=motor.CaptureSimulation(); state.Position=station.transform.position+new Vector3(x,1.08f,-1.7f);
            state.Velocity=state.RequestedHorizontalVelocity=state.ImpulseVelocity=state.AppliedImpulseVelocity=Vector3.zero; state.ImpulseRemaining=state.ImpulseDuration=0;
            motor.RestoreSimulation(state); var rotation=carrier.GetComponent<PlayerRotation>(); rotation.enabled=false; rotation.ResolvedModel.rotation=Quaternion.identity; Physics.SyncTransforms();
        }
        private static void Require(bool condition,string message) { if(!condition) throw new InvalidOperationException(message); }
        private void Finish(string message,int code)
        {
            if(keyboard!=null) InputSystem.RemoveDevice(keyboard); if(pad!=null) InputSystem.RemoveDevice(pad);
            if(originalSettings!=null) InputSystem.settings=originalSettings;
            if(testSettings!=null) Destroy(testSettings);
            Debug.Log(message); File.WriteAllText(Path.Combine(Path.GetTempPath(),"Kucharze-controls.result"),message);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }
    }
}
