using UnityEngine;

namespace ModularMovement
{
    // Gives one lobby choice its own shift length and pacing while reusing the restaurant scene.
    [CreateAssetMenu(menuName = "Kucharze/Restaurant/Level Variant")]
    public sealed class RestaurantLevelVariant : ScriptableObject
    {
        [SerializeField, Min(1)] private float durationSeconds = 180;
        [SerializeField] private RestaurantServiceDefinition service;
        public float DurationSeconds => float.IsFinite(durationSeconds) ? Mathf.Max(1, durationSeconds) : 180;
        public RestaurantServiceDefinition Service => service;
    }
}
