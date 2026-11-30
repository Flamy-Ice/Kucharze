#if KUCHARZE_ONLINE
using Unity.Netcode;

namespace ModularMovement
{
    // Publishes the server's counter slot and restores it for clients, including late joiners.
    [UnityEngine.DisallowMultipleComponent, UnityEngine.RequireComponent(typeof(NetworkObject), typeof(RestaurantStation))]
    public sealed class RestaurantStationNetwork : NetworkBehaviour
    {
        private readonly NetworkVariable<RestaurantItemNetworkState> state = new NetworkVariable<RestaurantItemNetworkState>();
        private RestaurantStation station;
        private void Awake() { station = GetComponent<RestaurantStation>(); station.SetAuthority(false); }
        public override void OnNetworkSpawn()
        {
            station.SetAuthority(IsServer);
            if (IsServer)
            {
                station.ApplyReplica(default, 0);
                station.ItemChanged += Publish;
                Publish();
            }
            else { state.OnValueChanged += Changed; Changed(default, state.Value); }
        }
        private void Publish() => state.Value = new RestaurantItemNetworkState(station.Item, station.Revision);
        private void Changed(RestaurantItemNetworkState previous, RestaurantItemNetworkState current)
            => station.ApplyReplica(current.Resolve(station.Catalog), current.Revision);
        public override void OnNetworkDespawn()
        {
            station.ItemChanged -= Publish;
            state.OnValueChanged -= Changed;
            station.SetAuthority(false);
        }
    }
}
#endif
