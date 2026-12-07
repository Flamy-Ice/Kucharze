using UnityEngine;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.UI;

namespace ModularMovement
{
    // Gives held D-pad navigation a shorter repeat delay while preserving the UI module's analog timing.
    [DefaultExecutionOrder(-50), DisallowMultipleComponent, RequireComponent(typeof(InputSystemUIInputModule))]
    public sealed class MenuDpadTiming : MonoBehaviour
    {
        [SerializeField, Min(0.05f)] private float repeatDelay=0.22f;
        [SerializeField, Min(0.05f)] private float repeatInterval=0.09f;
        private InputSystemUIInputModule module;
        private float originalDelay, originalInterval;
        private void OnEnable()
        {
            module=GetComponent<InputSystemUIInputModule>();
            originalDelay=module.moveRepeatDelay; originalInterval=module.moveRepeatRate;
        }
        private void Update()
        {
            var action=module.move!=null ? module.move.action : null;
            var control=action!=null ? action.activeControl : null;
            bool dpad=false;
            for(var current=action!=null && action.ReadValue<Vector2>().sqrMagnitude>0.001f ? control : null; current!=null; current=current.parent)
                if(current is DpadControl) { dpad=true; break; }
            module.moveRepeatDelay=dpad ? repeatDelay : originalDelay;
            module.moveRepeatRate=dpad ? repeatInterval : originalInterval;
        }
        private void OnDisable()
        {
            if(module==null) return;
            module.moveRepeatDelay=originalDelay; module.moveRepeatRate=originalInterval;
        }
    }
}
