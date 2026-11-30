using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Marks a player for room-camera tracking without adding a networking dependency.
    [DisallowMultipleComponent, AddComponentMenu("Kucharze/Camera/Restaurant Camera Target")]
    public sealed class RestaurantCameraTarget : MonoBehaviour
    {
        private static readonly HashSet<RestaurantCameraTarget> active = new HashSet<RestaurantCameraTarget>();
        public static IEnumerable<RestaurantCameraTarget> Active => active;
        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTargets() => active.Clear();
    }
}
