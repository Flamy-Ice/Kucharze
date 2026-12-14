using UnityEngine;

namespace ModularMovement
{
    // Displays the real shared plate stock instead of an unlimited decorative stack.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantPlateRack))]
    public sealed class RestaurantPlateRackView : MonoBehaviour
    {
        [SerializeField] private Transform[] displayPlates = System.Array.Empty<Transform>();
        private RestaurantPlateRack rack;
        private void OnEnable() => rack = GetComponent<RestaurantPlateRack>();
        private void LateUpdate()
        {
            var pool = rack.Pool;
            int available = pool != null && pool.HasStockState ? pool.AvailableCount : 0;
            for (int index = 0; index < displayPlates.Length; index++)
                if (displayPlates[index] != null) displayPlates[index].gameObject.SetActive(index < available);
        }
    }
}
