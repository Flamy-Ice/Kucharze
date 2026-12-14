using System;
using UnityEngine;

namespace ModularMovement
{
    public enum RestaurantDiningPhase { Available, Waiting, Eating, Dirty, Thinking, AwaitingOrder, Lost, Approaching }

    // Owns one seated guest's order, meal and dirty plate; food still lives in the station slot.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantStation))]
    public sealed class RestaurantDiningTable : MonoBehaviour
    {
        [SerializeField] private RestaurantDiningDefinition dining;
        [SerializeField] private RestaurantServiceDefinition service;
        private RestaurantStation station;
        private RestaurantPlatePool pool;
        private RestaurantGuestBody guest;
        private RestaurantGuestBody departingGuest;
        private RestaurantGuestEntrance entrance;
        public RestaurantGuestBody Guest => guest;
        public bool CanSeat => isActiveAndEnabled && Station.HasAuthority
            && Phase == RestaurantDiningPhase.Available && Station.Item.IsEmpty
            && (departingGuest == null || departingGuest.ClearedFirstPoint);
        public RestaurantStation Station => station != null ? station : station = GetComponent<RestaurantStation>();
        public RestaurantDiningPhase Phase { get; private set; }
        public RestaurantItemDefinition RequestedDish { get; private set; }
        public int GuestNumber { get; private set; }
        public int MealsFinished { get; private set; }
        public float EatingSeconds { get; private set; }
        public float StageSeconds { get; private set; }
        public RestaurantDiningPhase LastFailurePhase { get; private set; }
        public float EatingProgress => Mathf.Clamp01(EatingSeconds / (service != null ? service.EatingSeconds : dining != null ? dining.EatingSeconds : 4));
        public float StageProgress => service == null ? 1 : Phase == RestaurantDiningPhase.Thinking ? Mathf.Clamp01(StageSeconds / service.ThinkingSeconds)
            : Phase == RestaurantDiningPhase.AwaitingOrder ? Mathf.Clamp01(1 - StageSeconds / service.OrderPatienceSeconds)
            : Phase == RestaurantDiningPhase.Waiting ? Mathf.Clamp01(1 - StageSeconds / service.FoodPatienceSeconds) : EatingProgress;
        public bool HasGuest => Phase == RestaurantDiningPhase.Waiting || Phase == RestaurantDiningPhase.Eating
            || Phase == RestaurantDiningPhase.Thinking || Phase == RestaurantDiningPhase.AwaitingOrder;
        public event Action Changed;
        public event Action<RestaurantDiningTable> GuestLost;
        public bool CanTakeOrder => isActiveAndEnabled && !Station.ServiceStopped && Phase == RestaurantDiningPhase.AwaitingOrder;
        internal void ConfigureService(RestaurantServiceDefinition settings)
        {
            if (!HasGuest && Phase != RestaurantDiningPhase.Approaching) service = settings;
        }
        public bool TryTakeOrder(RestaurantCarrier carrier)
        {
            if (!CanTakeOrder || !Station.HasAuthority || carrier == null || !carrier.HasAuthority || !RestaurantInteractionRules.CanReach(carrier, Station)) return false;
            Phase = RestaurantDiningPhase.Waiting; StageSeconds = 0;
            TryBeginEating(); Station.MarkChanged(); Changed?.Invoke(); return true;
        }
        public bool TrySeat(RestaurantItemDefinition dish, int guestNumber)
            => TrySeat(dish, guestNumber, null);

        internal bool TrySeat(RestaurantItemDefinition dish, int guestNumber, RestaurantGuestEntrance entrance)
        {
            if (!CanSeat
                || dish == null || Station.Catalog == null || Station.Catalog.Find(dish.Identifier) != dish) return false;
            if (entrance != null && !entrance.TryAssignHead(this)) return false;
            RequestedDish = dish; GuestNumber = guestNumber; StageSeconds = 0;
            if (entrance != null)
            {
                this.entrance = entrance;
                guest = entrance.Guests[guestNumber];
                Phase = RestaurantDiningPhase.Approaching;
            }
            else Phase = service != null ? RestaurantDiningPhase.Thinking : RestaurantDiningPhase.Waiting;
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
            if (!isActiveAndEnabled || !Station.HasAuthority || dining == null
                || !float.IsFinite(deltaTime) || deltaTime <= 0) return;
            if (guest != null)
            {
                guest.SetDiningPose(HasGuest, Phase == RestaurantDiningPhase.Eating);
                if (Phase == RestaurantDiningPhase.Approaching)
                {
                    if (!guest.AtDestination) return;
                    Phase = service != null ? RestaurantDiningPhase.Thinking : RestaurantDiningPhase.Waiting;
                    guest.SetDiningPose(true, false);
                    Station.MarkChanged();
                    Changed?.Invoke();
                    return;
                }
            }
            if (service != null && (Phase == RestaurantDiningPhase.Thinking || Phase == RestaurantDiningPhase.AwaitingOrder || Phase == RestaurantDiningPhase.Waiting))
            {
                StageSeconds += deltaTime;
                if (Phase == RestaurantDiningPhase.Thinking && StageSeconds >= service.ThinkingSeconds)
                { Phase = RestaurantDiningPhase.AwaitingOrder; StageSeconds = 0; Station.MarkChanged(); }
                else if (Phase == RestaurantDiningPhase.AwaitingOrder && StageSeconds >= service.OrderPatienceSeconds
                    || Phase == RestaurantDiningPhase.Waiting && StageSeconds >= service.FoodPatienceSeconds)
                { LastFailurePhase = Phase; Phase = RestaurantDiningPhase.Lost; RemoveGuest(); Station.MarkChanged(); GuestLost?.Invoke(this); }
                Changed?.Invoke(); return;
            }
            if (Phase != RestaurantDiningPhase.Eating) return;
            float duration = service != null ? service.EatingSeconds : dining.EatingSeconds;
            EatingSeconds = Mathf.Min(duration, EatingSeconds + deltaTime);
            if (EatingSeconds >= duration)
            {
                if (pool == null) pool = RestaurantPlatePool.FindForScene(gameObject.scene);
                if (pool == null || !pool.Owns(Station.Item)) return;
                Station.SetItem(new RestaurantItem(Station.Item.Identifier, pool.DirtyPlate));
                Phase = RestaurantDiningPhase.Dirty; MealsFinished++;
                if (guest != null && entrance != null)
                {
                    departingGuest = guest;
                    entrance.SendHome(GuestNumber);
                    guest = null;
                }
                Station.NotifyChanged();
            }
            Changed?.Invoke();
        }
        private void OnDisable()
        {
            RemoveGuest();
            if (Phase == RestaurantDiningPhase.Approaching) Phase = RestaurantDiningPhase.Available;
        }

        private void RemoveGuest()
        {
            if (guest != null && entrance != null) entrance.Remove(GuestNumber);
            guest = null;
        }

        public void ApplyReplica(RestaurantDiningPhase phase, RestaurantItemDefinition dish, int guestNumber, float seconds, float stageSeconds = 0)
        {
            if (Station.HasAuthority) return;
            Phase = phase; RequestedDish = dish; GuestNumber = guestNumber; EatingSeconds = seconds; StageSeconds = stageSeconds; Changed?.Invoke();
        }
    }
}
