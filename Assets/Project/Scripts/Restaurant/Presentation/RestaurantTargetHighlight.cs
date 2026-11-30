using UnityEngine;

namespace ModularMovement
{
    // Marks only this player's local target without changing shared station materials.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantInteractionController))]
    public sealed class RestaurantTargetHighlight : MonoBehaviour
    {
        [SerializeField] private Material highlightMaterial;
        [SerializeField] private Color highlightColor = new Color(1, 0.85f, 0.2f);
        private RestaurantInteractionController controller;
        private LineRenderer outline;
        private void Awake()
        {
            controller = GetComponent<RestaurantInteractionController>();
            outline = new GameObject("Local Station Highlight").AddComponent<LineRenderer>();
            outline.transform.SetParent(transform, false);
            outline.sharedMaterial = highlightMaterial;
            outline.startColor = outline.endColor = highlightColor;
            outline.startWidth = outline.endWidth = 0.07f;
            outline.loop = true;
            outline.positionCount = 4;
            outline.enabled = false;
        }
        private void LateUpdate()
        {
            RestaurantStation target = controller.CanRequest ? controller.Target : null;
            outline.enabled = target != null && highlightMaterial != null;
            if (!outline.enabled) return;
            Vector3 center = target.transform.position + Vector3.up * 0.04f;
            outline.SetPosition(0, center + new Vector3(-1, 0, -1));
            outline.SetPosition(1, center + new Vector3(-1, 0, 1));
            outline.SetPosition(2, center + new Vector3(1, 0, 1));
            outline.SetPosition(3, center + new Vector3(1, 0, -1));
        }
        private void OnDisable() { if (outline != null) outline.enabled = false; }
    }
}
