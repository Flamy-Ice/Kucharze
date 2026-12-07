using UnityEngine;

namespace ModularMovement
{
    // Describes one ingredient's heating stages without controlling a station or its visuals.
    [CreateAssetMenu(menuName = "Kucharze/Restaurant/Cooking Definition")]
    public sealed class RestaurantCookingDefinition : ScriptableObject
    {
        [SerializeField] private RestaurantItemDefinition raw;
        [SerializeField] private RestaurantItemDefinition cooked;
        [SerializeField] private RestaurantItemDefinition burnt;
        [SerializeField] private string overheatedLabel = "BURNT";
        [SerializeField, Min(0.01f), Tooltip("Heating time until ready, in seconds.")] private float cookSeconds = 2;
        [SerializeField, Min(0.01f), Tooltip("Extra heating time after ready until burnt, in seconds.")] private float burnSeconds = 3;
        public RestaurantItemDefinition Raw => raw;
        public RestaurantItemDefinition Cooked => cooked;
        public RestaurantItemDefinition Burnt => burnt;
        public string OverheatedLabel => string.IsNullOrWhiteSpace(overheatedLabel) ? "BURNT" : overheatedLabel;
        public float CookSeconds => SafeTime(cookSeconds, 2);
        public float BurnSeconds => SafeTime(burnSeconds, 3);
        public bool IsValid => raw != null && cooked != null && burnt != null && raw != cooked && raw != burnt && cooked != burnt;
        public bool Supports(RestaurantItem item) => IsValid && !item.IsEmpty && (item.Definition == raw || item.Definition == cooked || item.Definition == burnt);
        private static float SafeTime(float value, float fallback) => float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Max(0.01f, value);
    }
}
