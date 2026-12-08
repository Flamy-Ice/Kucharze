using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ModularMovement
{
    // Presents one recipe step at a time without changing any food or online game state.
    public sealed class HudRecipeBook : MonoBehaviour
    {
        [SerializeField] private RestaurantRecipeTutorial[] recipes;
        [SerializeField] private TMP_Text title, ingredients, instruction, stepNumber;
        [SerializeField] private Button previousButton, nextButton;
        [SerializeField] private TMP_Text timing, stepBadge;
        [SerializeField] private Image dishIcon;
        [SerializeField] private Image[] recipeIcons;
        [SerializeField] private Button[] recipeButtons;
        private int selectedRecipe, selectedStep;
        public int SelectedRecipe=>selectedRecipe;
        public int SelectedStep=>selectedStep;
        public int RecipeCount=>recipes!=null ? recipes.Length : 0;
        private void OnEnable() { RefreshIcons(); SelectRecipe(0); }
        public void RefreshIcons()
        {
            if(recipeIcons==null) return;
            for(int i=0;i<recipeIcons.Length;i++)
                if(recipeIcons[i]!=null) SetIcon(recipeIcons[i],i<RecipeCount && recipes[i]!=null ? recipes[i].Icon : null);
        }
        private static void SetIcon(Image image,Sprite icon)
        {
            if(image==null) return;
            image.sprite=icon; image.enabled=icon!=null;
        }
        public void SelectRecipe(int index)
        {
            if(index<0 || index>=RecipeCount || recipes[index]==null) return;
            selectedRecipe=index; selectedStep=0; Refresh();
        }
        public void PreviousStep() { if(selectedStep>0) { selectedStep--; Refresh(); } }
        public void NextStep()
        {
            if(RecipeCount==0 || recipes[selectedRecipe]==null) return;
            if(selectedStep+1<recipes[selectedRecipe].StepCount) { selectedStep++; Refresh(); }
        }
        private void Refresh()
        {
            var events=EventSystem.current;
            var selected=events!=null ? events.currentSelectedGameObject : null;
            var recipe=recipes[selectedRecipe];
            if(title!=null) title.text=recipe.Title;
            if(ingredients!=null) ingredients.text=recipe.Ingredients;
            if(instruction!=null) instruction.text=recipe.GetInstruction(selectedStep);
            if(timing!=null) timing.text=recipe.GetTiming(selectedStep);
            if(stepBadge!=null) stepBadge.text=(selectedStep+1).ToString("00");
            SetIcon(dishIcon,recipe.Icon);
            if(recipeButtons!=null)
                for(int i=0;i<recipeButtons.Length;i++)
                    if(recipeButtons[i]!=null) recipeButtons[i].targetGraphic.color=i==selectedRecipe
                        ? new Color32(29,109,96,255) : new Color32(48,46,66,255);
            if(stepNumber!=null) stepNumber.text="STEP "+(selectedStep+1)+" / "+recipe.StepCount;
            SetPageButton(previousButton,selectedStep>0);
            SetPageButton(nextButton,selectedStep+1<recipe.StepCount);
            // Reaching an end must not leave controller focus on a newly disabled page button.
            if(events!=null && previousButton!=null && nextButton!=null)
            {
                if(selected==previousButton.gameObject && !previousButton.interactable && nextButton.interactable)
                    events.SetSelectedGameObject(nextButton.gameObject);
                else if(selected==nextButton.gameObject && !nextButton.interactable && previousButton.interactable)
                    events.SetSelectedGameObject(previousButton.gameObject);
            }
        }
        private static void SetPageButton(Button button,bool available)
        {
            if(button==null) return;
            if(button.targetGraphic!=null) button.targetGraphic.color=available
                ? new Color32(37,33,56,255) : new Color32(221,224,214,255);
            var label=button.GetComponentInChildren<TMP_Text>();
            if(label!=null) label.color=available ? new Color32(255,254,221,255) : new Color32(92,99,94,255);
            button.interactable=available;
        }
    }
}
