using System;
using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Holds one counter slot or describes an unlimited ingredient supply.
    public enum RestaurantStationKind { Counter, IngredientSupply, Stove, Trash, Preparation, DiningTable }
    internal enum RestaurantStationInteraction : byte { PlacedItem, UsedSupply, DiscardedItem }

    [DisallowMultipleComponent, AddComponentMenu("Kucharze/Restaurant/Station")]
    public sealed class RestaurantStation : MonoBehaviour, IRestaurantItemSlot
    {
        [SerializeField] private RestaurantStationKind kind;
        [SerializeField] private RestaurantItemCatalog catalog;
        [SerializeField] private RestaurantItemDefinition suppliedIngredient;
        [SerializeField, Tooltip("Stored ingredient position in local meters.")]
        private Vector3 itemOffset = new Vector3(0, 1.25f, 0);
        private static readonly HashSet<RestaurantStation> active = new HashSet<RestaurantStation>();
        public static IEnumerable<RestaurantStation> Active => active;
        public RestaurantStationKind Kind => kind;
        public RestaurantItemCatalog Catalog => catalog;
        public RestaurantItemDefinition SuppliedIngredient => suppliedIngredient;
        public RestaurantItem Item { get; private set; }
        public uint Revision { get; private set; }
        private bool hasAuthority = true;
        public bool ServiceStopped { get; private set; }
        public bool HasAuthority => hasAuthority && !ServiceStopped;
        public Vector3 ItemPosition => transform.TransformPoint(itemOffset);
        public Quaternion ItemRotation => transform.rotation;
        public Vector3 InteractionPoint => transform.position + Vector3.up * 0.8f;
        public event Action ItemChanged;
        internal event Action<RestaurantStationInteraction> InteractionConfirmed;
        private void OnEnable() => active.Add(this);
        private void OnDisable() => active.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => active.Clear();
        public void SetAuthority(bool value) => hasAuthority = value;
        public void SetServiceStopped(bool value) => ServiceStopped = value;
        internal void SetItem(RestaurantItem item) { Item = item; Revision++; }
        internal void NotifyChanged() => ItemChanged?.Invoke();
        internal void NotifyInteraction(RestaurantStationInteraction interaction) => InteractionConfirmed?.Invoke(interaction);
        internal void MarkChanged() { Revision++; NotifyChanged(); }
        internal void ApplyCooking(RestaurantItem item)
        {
            // Progress alone does not invalidate a pending pickup; state transitions still do.
            if (Item.Definition != item.Definition) Revision++;
            Item = item;
            NotifyChanged();
        }
        internal void ApplyReplica(RestaurantItem item, uint revision) { Item = item; Revision = revision; NotifyChanged(); }
    }
}
