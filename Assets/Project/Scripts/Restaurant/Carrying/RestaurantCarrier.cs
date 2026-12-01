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
        [SerializeField, Tooltip("Item position relative to the player's center, in meters.")]
        private Vector3 carryOffset = new Vector3(-0.18f, 0.38f, 0.48f);
        private PlayerRotation rotation;
        public RestaurantItemCatalog Catalog => catalog;
        public RestaurantItem Item { get; private set; }
        public bool HasAuthority { get; private set; } = true;
        public float InteractionRange => Mathf.Max(0.1f, interactionRange);
        public event Action ItemChanged;
        public Quaternion ItemRotation => Quaternion.LookRotation(Facing, Vector3.up);
        public Vector3 ItemPosition => transform.position + ItemRotation * carryOffset;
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
