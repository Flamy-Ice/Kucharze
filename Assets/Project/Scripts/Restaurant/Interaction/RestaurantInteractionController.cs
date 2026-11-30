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
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantCarrier))]
    public sealed class RestaurantInteractionController : MonoBehaviour
    {
        private RestaurantCarrier carrier;
        private PlayerInputActions movementInput;
        private IRestaurantInteractionRequester requester;
        public RestaurantStation Target { get; private set; }
        public bool CanRequest => isActiveAndEnabled && (requester == null || requester.CanRequest)
            && (movementInput == null || movementInput.InputEnabled);
        private void Awake() { carrier = GetComponent<RestaurantCarrier>(); movementInput = GetComponent<PlayerInputActions>(); }
        public void SetRequester(IRestaurantInteractionRequester value) => requester = value;
        private void Update()
        {
            Target = null;
            if (!CanRequest) return;
            float bestDistance = float.PositiveInfinity;
            foreach (RestaurantStation station in RestaurantStation.Active)
            {
                if (!RestaurantInteractionRules.CanReach(carrier, station)) continue;
                float distance = (station.transform.position - transform.position).sqrMagnitude;
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                Target = station;
            }
        }
        public void Interact()
        {
            if (!CanRequest || Target == null) return;
            if (requester != null) requester.RequestInteraction(Target);
            else RestaurantInteractionRules.TryInteract(carrier, Target);
        }
    }
}
