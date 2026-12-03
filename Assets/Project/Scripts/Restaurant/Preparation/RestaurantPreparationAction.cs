using System;
using UnityEngine;

namespace ModularMovement
{
    // Lets online requests use the same timed-work rules without adding Netcode to them.
    public interface IRestaurantPreparationRequester
    {
        void RequestPreparation(RestaurantStation station, bool held);
    }

    // Tracks one player's confirmed work and requires fresh held-button requests.
    [DisallowMultipleComponent, RequireComponent(typeof(RestaurantCarrier))]
    public sealed class RestaurantPreparationAction : MonoBehaviour
    {
        private RestaurantCarrier carrier;
        private PlayerStates movement;
        private RestaurantPreparationStation current;
        private IRestaurantPreparationRequester requester;
        private float refreshedAt;
        public RestaurantCarrier Carrier => carrier != null ? carrier : carrier = GetComponent<RestaurantCarrier>();
        public bool IsWorking { get; private set; }
        public event Action WorkingChanged;
        private void Awake() { carrier = GetComponent<RestaurantCarrier>(); movement = GetComponent<PlayerStates>(); }
        public void SetRequester(IRestaurantPreparationRequester value) => requester = value;
        public void RequestHold(RestaurantStation station, bool held)
        {
            if (requester != null) requester.RequestPreparation(station, held);
            else if (held) RefreshAuthoritative(station);
            else CancelAuthoritative();
        }
        public bool RefreshAuthoritative(RestaurantStation station)
        {
            if (!isActiveAndEnabled || !Carrier.HasAuthority || station == null || !station.HasAuthority
                || !station.TryGetComponent(out RestaurantPreparationStation work)) return false;
            if (current != null && current != work) CancelAuthoritative();
            if (!work.TryAssign(this)) return false;
            current = work;
            refreshedAt = Time.unscaledTime;
            ApplyWorking(true);
            return true;
        }
        public bool CanContinue(RestaurantPreparationStation work) => isActiveAndEnabled && Carrier.HasAuthority
            && current == work && Time.unscaledTime - refreshedAt <= 0.4f && Carrier.Item.IsEmpty
            && (movement == null || movement.RequestedHorizontalVelocity.sqrMagnitude < 0.01f)
            && RestaurantInteractionRules.CanReach(Carrier, work.Station);
        public void CancelAuthoritative()
        {
            if (!Carrier.HasAuthority) return;
            if (current != null) current.Release(this);
            current = null;
            ApplyWorking(false);
        }
        internal void Complete(RestaurantPreparationStation work)
        {
            if (current == work) current = null;
            ApplyWorking(false);
        }
        public void ApplyWorking(bool value)
        {
            if (IsWorking == value) return;
            IsWorking = value;
            WorkingChanged?.Invoke();
        }
        private void OnDisable()
        {
            if (Carrier.HasAuthority) CancelAuthoritative();
            else ApplyWorking(false);
        }
    }
}
