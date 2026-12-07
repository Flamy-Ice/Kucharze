using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Connects available controls in their visible directions without wrapping across the screen.
    public sealed class MenuNavigationScope : MonoBehaviour
    {
        [SerializeField] private Selectable[] controls;
        private int lastSignature=int.MinValue;
        public Selectable FirstAvailable
        {
            get { if(controls!=null) foreach(var control in controls) if(Available(control)) return control; return null; }
        }
        private static bool Available(Selectable control)=>control!=null && control.IsActive() && control.IsInteractable();
        private void OnEnable() { lastSignature=int.MinValue; Refresh(); }
        private void LateUpdate()=>Refresh();
        public void Refresh()
        {
            if(controls==null) return;
            int signature=17;
            foreach(var control in controls) signature=unchecked(signature*31+(Available(control)?1:0));
            if(signature==lastSignature) return;
            lastSignature=signature;
            for(int index=0;index<controls.Length;index++)
            {
                var control=controls[index]; if(!Available(control)) continue;
                var navigation=new Navigation{mode=Navigation.Mode.Explicit};
                navigation.selectOnUp=Neighbor(control,Vector2.up); navigation.selectOnDown=Neighbor(control,Vector2.down);
                if(!(control is Slider)) { navigation.selectOnLeft=Neighbor(control,Vector2.left); navigation.selectOnRight=Neighbor(control,Vector2.right); }
                // Sliders retain Left/Right for their value rather than changing focus.
                control.navigation=navigation;
            }
        }
        private Vector2 Center(Selectable control)
        {
            var rect=(RectTransform)control.transform;
            return transform.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
        }
        private Selectable Neighbor(Selectable origin,Vector2 direction)
        {
            Selectable best=null; float bestScore=float.PositiveInfinity;
            Vector2 start=Center(origin);
            foreach(var candidate in controls)
            {
                if(candidate==origin || !Available(candidate)) continue;
                Vector2 delta=Center(candidate)-start;
                float forward=Vector2.Dot(delta,direction);
                if(forward<=1) continue;
                float sideways=Mathf.Abs(delta.x*direction.y-delta.y*direction.x);
                // Prefer the same row/column, then the closest available diagonal control.
                if(sideways>forward*2) continue;
                float score=forward+sideways*2;
                if(score<bestScore) { best=candidate; bestScore=score; }
            }
            return best;
        }
    }
}
