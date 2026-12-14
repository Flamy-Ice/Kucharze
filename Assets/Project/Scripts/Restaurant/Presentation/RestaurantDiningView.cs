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
        private bool movingGuests;
        private TMP_Text label;
        private UnityEngine.UI.Image progress;
        private void OnEnable()
        {
            if (!Application.isPlaying) return;
            foreach (var root in gameObject.scene.GetRootGameObjects())
                if (root.GetComponentInChildren<RestaurantGuestEntrance>() != null) { movingGuests = true; break; }
            table = GetComponent<RestaurantDiningTable>(); label = RestaurantWorldLabel.Create(transform, "Guest Order");
            progress = RestaurantProgressBar.Create(label.transform.parent);
        }
        private void LateUpdate()
        {
            if (label == null) return;
            if (guestVisual != null) guestVisual.SetActive(table.HasGuest && !movingGuests);
            label.text = table.Phase == RestaurantDiningPhase.Waiting ? "Guest " + table.GuestNumber + " orders\n" + (table.RequestedDish != null ? table.RequestedDish.DisplayName : "...")
                : table.Phase == RestaurantDiningPhase.Eating ? "Eating " + Mathf.RoundToInt(table.EatingProgress * 100) + "%"
                : table.Phase == RestaurantDiningPhase.Thinking ? "Thinking..."
                : table.Phase == RestaurantDiningPhase.AwaitingOrder ? "Ready to order"
                : table.Phase == RestaurantDiningPhase.Lost ? "Guest left angry"
                : table.Phase == RestaurantDiningPhase.Dirty ? "Dirty plate\nCollect and wash" : "";
            bool timed = table.HasGuest;
            progress.transform.parent.gameObject.SetActive(timed);
            RestaurantProgressBar.Set(progress, table.Phase == RestaurantDiningPhase.Eating ? table.EatingProgress : table.StageProgress,
                table.Phase == RestaurantDiningPhase.Waiting || table.Phase == RestaurantDiningPhase.AwaitingOrder);
            label.transform.parent.gameObject.SetActive(table.Phase != RestaurantDiningPhase.Available
                && table.Phase != RestaurantDiningPhase.Approaching);
            label.color = table.Phase == RestaurantDiningPhase.Dirty ? new Color(1, 0.7f, 0.3f) : Color.white;
            RestaurantWorldLabel.Position(label, table.Station.ItemPosition + Vector3.up * 1.3f);
        }
        private void OnDisable() { if (label != null) Destroy(label.transform.parent.gameObject); }
    }
}
