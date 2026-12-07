using TMPro;
using UnityEngine;

namespace ModularMovement
{
    // Shows a seated guest and their confirmed order, meal or abandoned dirty plate.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantDiningTable))]
    public sealed class RestaurantDiningView : MonoBehaviour
    {
        [SerializeField] private GameObject guestVisual;
        private RestaurantDiningTable table;
        private TMP_Text label;
        private void OnEnable() { if (Application.isPlaying) { table = GetComponent<RestaurantDiningTable>(); label = RestaurantWorldLabel.Create(transform, "Guest Order"); } }
        private void LateUpdate()
        {
            if (label == null) return;
            if (guestVisual != null) guestVisual.SetActive(table.HasGuest);
            label.text = table.Phase == RestaurantDiningPhase.Waiting ? "Guest " + table.GuestNumber + " orders\n" + (table.RequestedDish != null ? table.RequestedDish.DisplayName : "...")
                : table.Phase == RestaurantDiningPhase.Eating ? "Eating " + Mathf.RoundToInt(table.EatingProgress * 100) + "%"
                : table.Phase == RestaurantDiningPhase.Dirty ? "Dirty plate\nCollect and wash" : "Table available";
            label.color = table.Phase == RestaurantDiningPhase.Dirty ? new Color(1, 0.7f, 0.3f) : Color.white;
            RestaurantWorldLabel.Position(label, table.Station.ItemPosition + Vector3.up * 1.3f);
        }
        private void OnDisable() { if (label != null) Destroy(label.transform.parent.gameObject); }
    }
}
