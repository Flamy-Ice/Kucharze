using TMPro;
using UnityEngine;

namespace ModularMovement
{
    // Shows the number of served guests and whether the restaurant is closing.
    public sealed class RestaurantServiceHud : MonoBehaviour
    {
        [SerializeField] private RestaurantServiceShift shift;
        [SerializeField] private TMP_Text status;
        private void LateUpdate()
        {
            if (shift == null) return;
            if (status != null && status.isActiveAndEnabled)
                status.text = shift.Status == RestaurantServiceStatus.Closing ? "CLOSED — finish serving guests"
                    : "Served " + shift.Completed;
        }
    }
}
