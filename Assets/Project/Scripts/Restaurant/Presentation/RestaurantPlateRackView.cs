using TMPro;
using UnityEngine;

namespace ModularMovement
{
    // Displays the real shared plate stock instead of an unlimited decorative stack.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantPlateRack))]
    public sealed class RestaurantPlateRackView : MonoBehaviour
    {
        [SerializeField] private Transform[] displayPlates = System.Array.Empty<Transform>();
        private RestaurantPlateRack rack;
        private TMP_Text label;
        private void OnEnable() { if (Application.isPlaying) { rack = GetComponent<RestaurantPlateRack>(); label = RestaurantWorldLabel.Create(transform, "Plate Stock"); } }
        private void LateUpdate()
        {
            if (label == null || rack.Pool == null) return;
            var pool = rack.Pool;
            label.text = "Clean plates " + pool.AvailableCount + " / " + pool.Capacity
                + (pool.RecoveryCount > 0 ? "\nDirty returns " + pool.RecoveryCount : "\nReturn washed plates here");
            for (int index = 0; index < displayPlates.Length; index++)
                if (displayPlates[index] != null) displayPlates[index].gameObject.SetActive(index < pool.AvailableCount);
            RestaurantWorldLabel.Position(label, transform.position + Vector3.up * 2.4f);
        }
        private void OnDisable() { if (label != null) Destroy(label.transform.parent.gameObject); }
    }
}
