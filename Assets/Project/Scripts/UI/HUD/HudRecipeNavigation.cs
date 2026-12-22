using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ModularMovement
{
    // Connects the recipe list to its page buttons and supports quick page changes with controller bumpers.
    [DisallowMultipleComponent, RequireComponent(typeof(HudRecipeBook))]
    public sealed class HudRecipeNavigation : MonoBehaviour
    {
        [SerializeField] private Button[] recipeButtons;
        [SerializeField] private Button backButton, previousButton, nextButton;
        private HudRecipeBook book;
        private MenuNavigationScope scope;
        private int lastSignature=int.MinValue;
        private static bool Available(Selectable control)=>control!=null && control.IsActive() && control.IsInteractable();
        private void OnEnable()
        {
            book=GetComponent<HudRecipeBook>(); scope=GetComponent<MenuNavigationScope>();
            if(scope!=null) scope.SetDirectionManagement(false);
            lastSignature=int.MinValue; Refresh();
        }
        private void OnDisable() { if(scope!=null) scope.SetDirectionManagement(true); }
        private void Update()
        {
            var pad=Gamepad.current; if(pad==null) return;
            if(pad.leftShoulder.wasPressedThisFrame && Available(previousButton)) { MenuInputMode.UseNavigation(); previousButton.onClick.Invoke(); }
            else if(pad.rightShoulder.wasPressedThisFrame && Available(nextButton)) { MenuInputMode.UseNavigation(); nextButton.onClick.Invoke(); }
        }
        private void LateUpdate()=>Refresh();
        private void Refresh()
        {
            if(book==null || recipeButtons==null || recipeButtons.Length==0) return;
            int signature=book.SelectedRecipe;
            foreach(var button in recipeButtons) signature=unchecked(signature*31+(Available(button)?1:0));
            signature=unchecked(signature*31+(Available(previousButton)?1:0)); signature=unchecked(signature*31+(Available(nextButton)?1:0));
            if(signature==lastSignature) return; lastSignature=signature;
            var page=Available(nextButton) ? nextButton : Available(previousButton) ? previousButton : backButton;
            for(int i=0;i<recipeButtons.Length;i++)
                Links(recipeButtons[i],Neighbor(i,-1),Neighbor(i,1) ?? backButton,null,page);
            var current=recipeButtons[Mathf.Clamp(book.SelectedRecipe,0,recipeButtons.Length-1)];
            Links(backButton,Neighbor(recipeButtons.Length,-1),null,null,Available(previousButton)?previousButton:page);
            Links(previousButton,current,null,backButton,nextButton);
            Links(nextButton,current,null,Available(previousButton)?previousButton:backButton,null);
        }
        private Button Neighbor(int index,int direction)
        {
            for(int i=index+direction;i>=0 && i<recipeButtons.Length;i+=direction)
                if(Available(recipeButtons[i])) return recipeButtons[i];
            return null;
        }
        private static void Links(Selectable control,Selectable up,Selectable down,Selectable left,Selectable right)
        {
            if(control==null) return;
            control.navigation=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=Available(up)?up:null,
                selectOnDown=Available(down)?down:null,selectOnLeft=Available(left)?left:null,selectOnRight=Available(right)?right:null};
        }
    }
}
