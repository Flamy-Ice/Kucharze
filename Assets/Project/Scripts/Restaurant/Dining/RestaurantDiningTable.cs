using System;
using UnityEngine;

namespace ModularMovement
{
    public enum RestaurantDiningPhase { Available, Waiting, Eating, Dirty }

    // Owns one seated guest's order, meal and dirty plate; food still lives in the station slot.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantStation))]
    public sealed class RestaurantDiningTable : MonoBehaviour
    {
        [SerializeField] private RestaurantDiningDefinition dining;
        private RestaurantStation station;
        private RestaurantPlatePool pool;
        public RestaurantStation Station => station != null ? station : station = GetComponent<RestaurantStation>();
        public RestaurantDiningPhase Phase { get; private set; }
        public RestaurantItemDefinition RequestedDish { get; private set; }
        public int GuestNumber { get; private set; }
        public int MealsFinished { get; private set; }
        public float EatingSeconds { get; private set; }
        public float EatingProgress => dining != null ? Mathf.Clamp01(EatingSeconds / dining.EatingSeconds) : 0;
        public bool HasGuest => Phase == RestaurantDiningPhase.Waiting || Phase == RestaurantDiningPhase.Eating;
        public event Action Changed;
        public bool TrySeat(RestaurantItemDefinition dish, int guestNumber)
        {
            if (!isActiveAndEnabled || !Station.HasAuthority || Phase != RestaurantDiningPhase.Available
                || dish == null || Station.Catalog == null || Station.Catalog.Find(dish.Identifier) != dish) return false;
            RequestedDish = dish; GuestNumber = guestNumber; Phase = RestaurantDiningPhase.Waiting;
            TryBeginEating();
            Station.MarkChanged(); Changed?.Invoke(); return true;
        }
        internal bool TryInteract(RestaurantCarrier carrier)
        {
            if (!isActiveAndEnabled || !Station.HasAuthority || !carrier.HasAuthority || !RestaurantInteractionRules.CanReach(carrier, Station)) return false;
            if (Phase == RestaurantDiningPhase.Eating || carrier.Item.IsEmpty == Station.Item.IsEmpty) return false;
            bool collecting = carrier.Item.IsEmpty;
            var held = carrier.Item;
            carrier.SetItem(Station.Item); Station.SetItem(held);
            if (collecting && Phase == RestaurantDiningPhase.Dirty)
            {
                Phase = RestaurantDiningPhase.Available;
                RequestedDish = null; EatingSeconds = 0;
            }
            TryBeginEating();
            carrier.NotifyChanged(); Station.NotifyChanged(); Changed?.Invoke(); return true;
        }
        private void TryBeginEating()
        {
            if (pool == null) pool = RestaurantPlatePool.FindForScene(gameObject.scene);
            // Storage accepts everything; only the guest's exact plated order starts a meal.
            if (Phase != RestaurantDiningPhase.Waiting || Station.Item.IsEmpty || Station.Item.Definition != RequestedDish
                || pool == null || !pool.Owns(Station.Item)) return;
            Phase = RestaurantDiningPhase.Eating; EatingSeconds = 0;
        }
        private void Update() => Advance(Time.deltaTime);
        internal void Advance(float deltaTime)
        {
            if (!isActiveAndEnabled || !Station.HasAuthority || Phase != RestaurantDiningPhase.Eating || dining == null
                || !float.IsFinite(deltaTime) || deltaTime <= 0) return;
            EatingSeconds = Mathf.Min(dining.EatingSeconds, EatingSeconds + deltaTime);
            if (EatingSeconds >= dining.EatingSeconds)
            {
                if (pool == null) pool = RestaurantPlatePool.FindForScene(gameObject.scene);
                if (pool == null || !pool.Owns(Station.Item)) return;
                Station.SetItem(new RestaurantItem(Station.Item.Identifier, pool.DirtyPlate));
                Phase = RestaurantDiningPhase.Dirty; MealsFinished++;
                Station.NotifyChanged();
            }
            Changed?.Invoke();
        }
        public void ApplyReplica(RestaurantDiningPhase phase, RestaurantItemDefinition dish, int guestNumber, float seconds)
        {
            if (Station.HasAuthority) return;
            Phase = phase; RequestedDish = dish; GuestNumber = guestNumber; EatingSeconds = seconds; Changed?.Invoke();
        }
    }
}
