using UnityEngine;

namespace ModularMovement
{
    // Collects the pacing settings for a timed restaurant without changing recipe definitions.
    [CreateAssetMenu(menuName = "Kucharze/Restaurant/Service Timing")]
    public sealed class RestaurantServiceDefinition : ScriptableObject
    {
        [SerializeField, Min(.1f)] private float arrivalSeconds = 10;
        [SerializeField, Min(0)] private float firstArrivalSeconds = 2;
        [SerializeField, Min(.1f)] private float thinkingSeconds = 3;
        [SerializeField, Min(.1f)] private float orderPatienceSeconds = 35;
        [SerializeField, Min(.1f)] private float foodPatienceSeconds = 50;
        [SerializeField, Min(.1f)] private float eatingSeconds = 8;
        [SerializeField, Min(.1f)] private float queuePatienceSeconds = 45;
        [SerializeField, Min(0)] private float queueRecoverySeconds = 5;
        public float ArrivalSeconds => Safe(arrivalSeconds, 10);
        public float FirstArrivalSeconds => Mathf.Max(0, float.IsFinite(firstArrivalSeconds) ? firstArrivalSeconds : 2);
        public float ThinkingSeconds => Safe(thinkingSeconds, 3);
        public float OrderPatienceSeconds => Safe(orderPatienceSeconds, 35);
        public float FoodPatienceSeconds => Safe(foodPatienceSeconds, 50);
        public float EatingSeconds => Safe(eatingSeconds, 8);
        public float QueuePatienceSeconds => Safe(queuePatienceSeconds, 45);
        public float QueueRecoverySeconds => Mathf.Max(0, float.IsFinite(queueRecoverySeconds) ? queueRecoverySeconds : 5);
        private static float Safe(float value, float fallback) => float.IsFinite(value) ? Mathf.Max(.1f, value) : fallback;
    }
}
