using TMPro;
using UnityEngine;

namespace ModularMovement
{
    // Presents closing and end-of-service information while the shared CountdownTimer displays the clock.
    public sealed class RestaurantServiceHud : MonoBehaviour
    {
        [SerializeField] private RestaurantServiceShift shift;
        [SerializeField] private TMP_Text status;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text result;
        public bool ExternalResults { get; set; }
        private void LateUpdate()
        {
            if (shift == null) return;
            if (status != null && status.isActiveAndEnabled)
                status.text = shift.Status == RestaurantServiceStatus.Closing ? "CLOSED — finish serving guests"
                    : "Served " + shift.Completed + "  |  Queue " + shift.QueueCount;
            resultPanel.SetActive(shift.IsFinished && !ExternalResults);
            if (!shift.IsFinished || ExternalResults) return;
            string reason = shift.Failure == RestaurantServiceFailure.Queue ? "A guest waited outside too long."
                : shift.Failure == RestaurantServiceFailure.TakingOrder ? "A guest waited too long to order."
                : "A guest waited too long for food.";
            result.text = (shift.Status == RestaurantServiceStatus.Failed ? "GAME OVER\n" + reason : "SERVICE COMPLETE")
                + "\n\nGuests served: " + shift.Completed;
        }
    }
}
