using System;
using System.Collections;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace ModularMovement
{
    // Exercises the two example key layouts with a synthetic keyboard, without physical key presses.
    public static class RestaurantKeyboardControlsChecks
    {
        public static IEnumerator Run(RestaurantCarrier first, RestaurantCarrier second)
        {
            RestaurantExampleControls controls = UnityEngine.Object.FindAnyObjectByType<RestaurantExampleControls>();
            if (controls == null) throw new InvalidOperationException("Example controls are missing.");
            Keyboard original = Keyboard.current;
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>("Restaurant Synthetic Keyboard");
            var previousBackground = InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var previousEditorRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
#endif
            var firstResolver = first.GetComponent<PlayerMovementResolver>();
            var secondResolver = second.GetComponent<PlayerMovementResolver>();
            bool firstManual = firstResolver.ManualSimulation, secondManual = secondResolver.ManualSimulation;
            try
            {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                controls.enabled = false; keyboard.MakeCurrent(); controls.enabled = true;
                first.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver);
                second.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver);
                first.SendMessage("OnApplicationPause", false, SendMessageOptions.DontRequireReceiver);
                second.SendMessage("OnApplicationPause", false, SendMessageOptions.DontRequireReceiver);
                firstResolver.ManualSimulation = secondResolver.ManualSimulation = true;
                yield return null;
                first.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver);
                second.SendMessage("OnApplicationFocus", true, SendMessageOptions.DontRequireReceiver);
                var a = first.GetComponent<PlayerInputActions>(); var b = second.GetComponent<PlayerInputActions>();
                // A hidden editor may disable the synthetic keyboard before test routing is applied.
                InputSystem.EnableDevice(keyboard);
                a.CaptureSnapshot(); b.CaptureSnapshot();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.RightArrow)); InputSystem.Update();
                Vector2 firstMove = a.CaptureSnapshot().Move, secondMove = b.CaptureSnapshot().Move;
                Require(firstMove == Vector2.up && secondMove == Vector2.right,
                    "WASD and arrows did not control independent players: first=" + firstMove + ", second=" + secondMove
                    + ", W=" + keyboard.wKey.isPressed + ", right=" + keyboard.rightArrowKey.isPressed + ", device=" + keyboard.enabled
                    + ", first enabled=" + a.InputEnabled + ", second enabled=" + b.InputEnabled
                    + ", first raw=" + a.RuntimeActions?.FindAction("Player/Move")?.ReadValue<Vector2>()
                    + ", second raw=" + b.RuntimeActions?.FindAction("Player/Move")?.ReadValue<Vector2>());
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightShift, Key.RightCtrl)); InputSystem.Update();
                Require(!a.CaptureSnapshot().RunHeld && b.CaptureSnapshot().RunHeld && b.CaptureSnapshot().DashPressCount > 0,
                    "Second-player run/dash keys leaked or failed.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E)); InputSystem.Update();
                Require(Action(first).WasPressedThisFrame() && !Action(second).WasPressedThisFrame(), "E activated both interaction layouts.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter)); InputSystem.Update();
                Require(!Action(first).WasPressedThisFrame() && Action(second).WasPressedThisFrame(), "Enter did not exclusively select the second player's interaction.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                yield return null;
                Debug.Log("PASS: synthetic shared keyboard: independent WASD/arrows, E/Enter, right Shift and right Ctrl.");
            }
            finally
            {
                firstResolver.ManualSimulation = firstManual; secondResolver.ManualSimulation = secondManual;
                controls.enabled = false;
                InputSystem.RemoveDevice(keyboard);
                if (original != null && original.added) original.MakeCurrent();
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorRouting;
#endif
                controls.enabled = true;
            }
        }
        private static InputAction Action(RestaurantCarrier actor) => (InputAction)typeof(RestaurantInteractionInput)
            .GetField("interact", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(actor.GetComponent<RestaurantInteractionInput>());
        private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}
