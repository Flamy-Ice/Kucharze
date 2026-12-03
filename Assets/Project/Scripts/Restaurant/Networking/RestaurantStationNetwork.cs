#if KUCHARZE_ONLINE
using Unity.Netcode;

namespace ModularMovement
{
    // Publishes the server's counter slot and restores it for clients, including late joiners.
    [UnityEngine.DisallowMultipleComponent, UnityEngine.RequireComponent(typeof(NetworkObject), typeof(RestaurantStation))]
    public sealed class RestaurantStationNetwork : NetworkBehaviour
    {
        private readonly NetworkVariable<RestaurantItemNetworkState> state = new NetworkVariable<RestaurantItemNetworkState>();
        private readonly NetworkVariable<RestaurantPreparationNetworkState> preparationState = new NetworkVariable<RestaurantPreparationNetworkState>();
        private RestaurantStation station;
        private RestaurantPreparationStation preparation;
        private void Awake() { station = GetComponent<RestaurantStation>(); preparation = GetComponent<RestaurantPreparationStation>(); station.SetAuthority(false); }
        public override void OnNetworkSpawn()
        {
            station.SetAuthority(IsServer);
            if (IsServer)
            {
                station.ApplyReplica(default, 0);
                station.ItemChanged += Publish;
                Publish();
                if (preparation != null) { preparation.ProgressChanged += PublishPreparation; PublishPreparation(); }
            }
            else
            {
                state.OnValueChanged += Changed; Changed(default, state.Value);
                preparationState.OnValueChanged += PreparationChanged; PreparationChanged(default, preparationState.Value);
            }
        }
        private void PublishPreparation() => preparationState.Value = new RestaurantPreparationNetworkState(preparation);
        private void PreparationChanged(RestaurantPreparationNetworkState previous, RestaurantPreparationNetworkState current)
        { if (preparation != null) preparation.ApplyReplica(current.Seconds, current.Working); }
        private void Publish() => state.Value = new RestaurantItemNetworkState(station.Item, station.Revision);
        private void Changed(RestaurantItemNetworkState previous, RestaurantItemNetworkState current)
            => station.ApplyReplica(current.Resolve(station.Catalog), current.Revision);
        public override void OnNetworkDespawn()
        {
            station.ItemChanged -= Publish;
            state.OnValueChanged -= Changed;
            preparationState.OnValueChanged -= PreparationChanged;
            if (preparation != null) preparation.ProgressChanged -= PublishPreparation;
            station.SetAuthority(false);
        }
    }
}
#endif
