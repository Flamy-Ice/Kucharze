using UnityEngine;

namespace ModularMovement
{
    // Describes one dish change that needs continuous work at a station.
    [CreateAssetMenu(menuName = "Kucharze/Restaurant/Preparation")]
    public sealed class RestaurantPreparationDefinition : ScriptableObject
    {
        [System.Serializable]
        private struct Variant
        {
            public RestaurantItemDefinition input;
            public RestaurantItemDefinition result;
        }
        [SerializeField] private RestaurantItemDefinition input;
        [SerializeField] private RestaurantItemDefinition result;
        [SerializeField] private Variant[] variants = System.Array.Empty<Variant>();
        [SerializeField] private string actionLabel = "Pour matcha";
        [SerializeField, Min(0.1f), Tooltip("Continuous work needed, in seconds.")] private float duration = 2f;
        public RestaurantItemDefinition Input => input;
        public RestaurantItemDefinition Result => result;
        public string ActionLabel => string.IsNullOrWhiteSpace(actionLabel) ? "Prepare" : actionLabel;
        public float Duration => float.IsFinite(duration) ? Mathf.Max(0.1f, duration) : 2f;
        public bool Supports(RestaurantItem item, RestaurantItemCatalog catalog) => TryGetResult(item, catalog, out _);
        public bool TryGetResult(RestaurantItem item, RestaurantItemCatalog catalog, out RestaurantItemDefinition output)
        {
            output = null;
            if (item.IsEmpty || catalog == null) return false;
            if (input != null && item.Definition == input) output = result;
            else if (variants != null)
                foreach (var variant in variants)
                    if (variant.input != null && item.Definition == variant.input) { output = variant.result; break; }
            if (output != null && catalog.Find(output.Identifier) == output) return true;
            output = null;
            return false;
        }
    }
}
