using System;
using UnityEngine;

namespace ModularMovement
{
    // Stores readable recipe steps and reads their timings from the actual cooking definitions.
    [CreateAssetMenu(menuName="Kucharze/Restaurant/Recipe Tutorial")]
    public sealed class RestaurantRecipeTutorial : ScriptableObject
    {
        [Serializable]
        private struct Step
        {
            [TextArea(2,6)] public string instruction;
            public RestaurantPreparationDefinition preparation;
            public RestaurantCookingDefinition cooking;
        }
        [SerializeField] private string title;
        [SerializeField, Tooltip("Optional dish artwork, shown beside its name in the recipe book.")] private Sprite icon;
        [SerializeField, TextArea] private string ingredients;
        [SerializeField] private Step[] steps=Array.Empty<Step>();
        public string Title=>title;
        public Sprite Icon=>icon;
        public string Ingredients=>ingredients;
        public int StepCount=>steps!=null ? steps.Length : 0;
        public string GetStep(int index)
            =>GetInstruction(index)+(string.IsNullOrEmpty(GetTiming(index)) ? string.Empty : "\n\n"+GetTiming(index));
        public string GetInstruction(int index)=>index>=0 && index<StepCount ? steps[index].instruction : string.Empty;
        public string GetTiming(int index)
        {
            if(index<0 || index>=StepCount) return string.Empty;
            var step=steps[index]; string text=string.Empty;
            if(step.preparation!=null) text="Preparation: "+step.preparation.Duration.ToString("0.##")+" s";
            if(step.cooking!=null) text="Cook: "+step.cooking.CookSeconds.ToString("0.##")+" s  /  "
                +step.cooking.OverheatedLabel+": +"+step.cooking.BurnSeconds.ToString("0.##")+" s";
            return text;
        }
    }
}
