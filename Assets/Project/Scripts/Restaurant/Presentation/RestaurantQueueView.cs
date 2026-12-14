using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Shows the waiting guests at authored outside positions; it never chooses seats or changes patience.
    public sealed class RestaurantQueueView : MonoBehaviour
    {
        [SerializeField] private RestaurantServiceShift shift;
        [SerializeField] private GameObject guestPrefab;
        [SerializeField] private Transform[] places = System.Array.Empty<Transform>();
        private GameObject[] guests;
        private TMP_Text label;
        private Image progress;
        private void OnEnable()
        {
            if (!Application.isPlaying || shift == null) return;
            guests = new GameObject[guestPrefab != null ? places.Length : 0];
            for (int i = 0; i < guests.Length; i++)
            {
                guests[i] = Instantiate(guestPrefab, places[i], false); guests[i].transform.localPosition = Vector3.zero;
                guests[i].SetActive(false);
            }
            label = RestaurantWorldLabel.Create(transform, "Queue patience"); progress = RestaurantProgressBar.Create(label.transform.parent);
        }
        private void LateUpdate()
        {
            if (label == null) return;
            for (int i = 0; i < guests.Length; i++) guests[i].SetActive(i < shift.QueueCount);
            label.transform.parent.gameObject.SetActive(shift.QueueCount > 0);
            label.text = "Waiting outside: " + shift.QueueCount;
            RestaurantProgressBar.Set(progress, shift.QueueProgress, true);
            RestaurantWorldLabel.Position(label, (places.Length > 0 ? places[0].position : transform.position) + Vector3.up * 2.4f);
        }
        private void OnDisable()
        {
            if (guests != null) foreach (var guest in guests) if (guest != null) Destroy(guest);
            if (label != null) Destroy(label.transform.parent.gameObject);
        }
    }
}
