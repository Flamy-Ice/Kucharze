using UnityEngine;

namespace ModularMovement
{
    // Lets a network adapter replace local requests without coupling restaurant rules to Netcode.
    public interface IRestaurantInteractionRequester
    {
        bool CanRequest { get; }
        void RequestInteraction(RestaurantStation station);
    }

    // Selects the nearest reachable station and sends the player's chosen action.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantCarrier), typeof(RestaurantPreparationAction))]
    public sealed class RestaurantInteractionController : MonoBehaviour
    {
        private RestaurantCarrier carrier;
        private PlayerInputActions movementInput;
        private IRestaurantInteractionRequester requester;
        private RestaurantPreparationAction preparation;
        private RestaurantStation pressedStation;
        private bool held;
        private bool requestedWork;
        private float nextHoldRequest;
        public RestaurantStation Target { get; private set; }
        public bool TargetAllowsWork { get; private set; }
        public bool CanRequest => isActiveAndEnabled && (requester == null || requester.CanRequest)
            && (movementInput == null || movementInput.InputEnabled);
        private void Awake() { carrier = GetComponent<RestaurantCarrier>(); movementInput = GetComponent<PlayerInputActions>(); preparation = GetComponent<RestaurantPreparationAction>(); }
        public void SetRequester(IRestaurantInteractionRequester value) => requester = value;
        private void Update()
        {
            Target = null;
            TargetAllowsWork = false;
            if (!CanRequest) { CancelInteraction(); return; }
            float bestDistance = float.PositiveInfinity;
            foreach (RestaurantStation station in RestaurantStation.Active)
            {
                if (station == null) continue;
                float distance = (station.transform.position - transform.position).sqrMagnitude;
                if (distance >= bestDistance) continue;
                if (!RestaurantInteractionRules.CanReachForInteraction(carrier, station, out bool canReachForWork)) continue;
                bestDistance = distance;
                Target = station;
                TargetAllowsWork = canReachForWork;
            }
            UpdateHeldInteraction();
        }
        public void SetInteractionHeld(bool value)
        {
            if (!CanRequest) { CancelInteraction(); return; }
            if (held == value) return;
            if (value)
            {
                held = true;
                pressedStation = Target;
                nextHoldRequest = Time.unscaledTime;
                UpdateHeldInteraction();
            }
            else
            {
                CancelInteraction();
            }
        }
        private void UpdateHeldInteraction()
        {
            if (!held || preparation == null) return;
            if (TargetAllowsWork && pressedStation != null && Target == pressedStation
                && pressedStation.TryGetComponent(out RestaurantDiningTable table) && table.CanTakeOrder)
            {
                if (Time.unscaledTime < nextHoldRequest) return;
                nextHoldRequest = Time.unscaledTime + .1f;
                preparation.RequestHold(pressedStation, true);
                return;
            }
            if (!TargetAllowsWork || pressedStation == null || Target != pressedStation
                || !pressedStation.TryGetComponent(out RestaurantPreparationStation work) || !work.CanPrepare || !work.CanWorkWith(carrier))
            {
                if (requestedWork) { preparation.RequestHold(null, false); requestedWork = false; }
                return;
            }
            if (Time.unscaledTime < nextHoldRequest) return;
            nextHoldRequest = Time.unscaledTime + 0.1f;
            requestedWork = true;
            preparation.RequestHold(pressedStation, true);
        }
        public void CancelInteraction()
        {
            if (requestedWork && preparation != null) preparation.RequestHold(null, false);
            requestedWork = false;
            held = false;
            pressedStation = null;
        }
        private void OnDisable() => CancelInteraction();
        public void Interact()
        {
            if (!CanRequest || Target == null) return;
            // Pickup has its own button and explicitly releases this player's current work.
            CancelInteraction();
            if (requester != null) requester.RequestInteraction(Target);
            else RestaurantInteractionRules.TryInteract(carrier, Target);
        }
    }
}
