using System;
using UnityEngine;

namespace ModularMovement
{
    // Describes ingredient combinations without knowing about hands, counters or networking.
    [CreateAssetMenu(menuName = "Kucharze/Restaurant/Assembly Recipe")]
    public sealed class RestaurantAssemblyDefinition : ScriptableObject
    {
        [Serializable]
        private sealed class Step
        {
            [SerializeField] internal RestaurantItemDefinition baseItem;
            [SerializeField] internal RestaurantItemDefinition ingredient;
            [SerializeField] internal RestaurantItemDefinition result;
        }
        [SerializeField] private Step[] steps = Array.Empty<Step>();
        [SerializeField, Tooltip("Accepts each step with either item in hands. The configured base item's identity is retained.")]
        private bool allowReversedInputs;
        public bool TryFindResult(RestaurantItemDefinition baseItem, RestaurantItemDefinition ingredient, out RestaurantItemDefinition result)
            => TryFindResult(baseItem, ingredient, out result, out _);
        public bool TryFindResult(RestaurantItemDefinition baseItem, RestaurantItemDefinition ingredient, out RestaurantItemDefinition result, out bool reversed)
        {
            result = null;
            reversed = false;
            if (baseItem == null || ingredient == null || steps == null) return false;
            foreach (Step step in steps)
            {
                if (step == null || step.result == null
                    || step.result == step.baseItem || step.result == step.ingredient) continue;
                bool direct = step.baseItem == baseItem && step.ingredient == ingredient;
                bool reverse = allowReversedInputs && step.baseItem == ingredient && step.ingredient == baseItem;
                if (!direct && !reverse) continue;
                result = step.result;
                reversed = !direct;
                return true;
            }
            return false;
        }
    }
}
