using UnityEngine;

namespace ModularMovement
{
    // Configures the dishes guests request and how quickly they arrive and eat.
    [CreateAssetMenu(menuName = "Kucharze/Restaurant/Dining")]
    public sealed class RestaurantDiningDefinition : ScriptableObject
    {
        [SerializeField] private RestaurantItemDefinition[] dishes = System.Array.Empty<RestaurantItemDefinition>();
        [SerializeField, Min(1)] private int customerCount = 6;
        [SerializeField, Min(0.1f)] private float arrivalSeconds = 2;
        [SerializeField, Min(0.1f)] private float eatingSeconds = 4;
        public int CustomerCount => Mathf.Max(1, customerCount);
        public float ArrivalSeconds => float.IsFinite(arrivalSeconds) ? Mathf.Max(0.1f, arrivalSeconds) : 2;
        public float EatingSeconds => float.IsFinite(eatingSeconds) ? Mathf.Max(0.1f, eatingSeconds) : 4;
        internal RestaurantItemDefinition RandomDish() => dishes != null && dishes.Length > 0 ? dishes[Random.Range(0, dishes.Length)] : null;
        public RestaurantItemDefinition Dish(int index) => dishes != null && dishes.Length > 0 ? dishes[index % dishes.Length] : null;
    }
}
