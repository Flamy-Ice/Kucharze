using System;
using UnityEngine;

namespace ModularMovement
{
    // Owns this player's single item slot; it never reads controls or moves the player.
    [DisallowMultipleComponent, AddComponentMenu("Kucharze/Restaurant/Carrier")]
    public sealed class RestaurantCarrier : MonoBehaviour, IRestaurantItemSlot
    {
        [SerializeField] private RestaurantItemCatalog catalog;
        [SerializeField, Min(0.1f), Tooltip("Maximum station-center distance on the XZ plane, in meters.")]
        private float interactionRange = 2.4f;
        [SerializeField, Tooltip("Optional point on this player's visual model. Place it in front of the torso.")]
        private Transform carryPoint;
        [SerializeField, Tooltip("Fallback position relative to the player's center, in meters, when no Carry Point is assigned.")]
        private Vector3 carryOffset = new Vector3(0, -0.22f, 0.85f);
        private PlayerRotation rotation;
        public RestaurantItemCatalog Catalog => catalog;
        public RestaurantItem Item { get; private set; }
        public bool HasAuthority { get; private set; } = true;
        public float InteractionRange => Mathf.Max(0.1f, interactionRange);
        public event Action ItemChanged;
        public Transform CarryPoint => carryPoint != null && carryPoint.IsChildOf(transform)
            && carryPoint.GetComponentInParent<RestaurantCarrier>() == this ? carryPoint : null;
        public Quaternion ItemRotation => CarryPoint != null ? CarryPoint.rotation : Quaternion.LookRotation(Facing, Vector3.up);
        public Vector3 ItemPosition => CarryPoint != null ? CarryPoint.position : transform.position + ItemRotation * carryOffset;
        public Vector3 Facing
        {
            get
            {
                if (rotation == null) rotation = GetComponent<PlayerRotation>();
                Transform visual = rotation != null ? rotation.ResolvedModel : null;
                Vector3 forward = Vector3.ProjectOnPlane(visual != null ? visual.forward : transform.forward, Vector3.up);
                return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
            }
        }
        public void SetAuthority(bool value) => HasAuthority = value;
        internal void SetItem(RestaurantItem item) => Item = item;
        internal void NotifyChanged() => ItemChanged?.Invoke();
        internal void ApplyReplica(RestaurantItem item) { Item = item; NotifyChanged(); }
    }
}
