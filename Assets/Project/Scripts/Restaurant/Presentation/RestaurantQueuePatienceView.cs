using UnityEngine;
using UnityEngine.UI;

namespace ModularMovement
{
    // Shows the shared queue patience over the entrance without putting a label on each guest.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantServiceShift))]
    public sealed class RestaurantQueuePatienceView : MonoBehaviour
    {
        private RestaurantServiceShift shift;
        private RectTransform root;
        private Image fill;

        private void LateUpdate()
        {
            if (shift == null) shift = GetComponent<RestaurantServiceShift>();
            if (!shift.QueuePatienceActive || shift.IsFinished || shift.Entrance == null)
            {
                if (root != null) root.gameObject.SetActive(false);
                return;
            }

            var camera = Camera.main;
            if (camera == null || !shift.Entrance.TryGetPatienceAnchor(out var position))
            {
                if (root != null) root.gameObject.SetActive(false);
                return;
            }

            if (root == null) CreateBar();
            root.SetPositionAndRotation(position, camera.transform.rotation);
            root.gameObject.SetActive(true);
            RestaurantProgressBar.Set(fill, shift.QueueProgress, true);
        }

        private void CreateBar()
        {
            var bar = new GameObject("Queue Patience", typeof(RectTransform), typeof(Canvas));
            root = (RectTransform)bar.transform;
            root.SetParent(transform, false);
            root.sizeDelta = new Vector2(220, 22);
            root.localScale = Vector3.one * .008f;
            bar.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            fill = RestaurantProgressBar.Create(root);
            var track = (RectTransform)fill.transform.parent;
            track.anchorMin = Vector2.zero;
            track.anchorMax = Vector2.one;
        }

        private void OnDisable()
        {
            if (root != null) Destroy(root.gameObject);
            root = null;
        }
    }
}
