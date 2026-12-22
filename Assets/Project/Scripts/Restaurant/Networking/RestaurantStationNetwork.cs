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
        private readonly NetworkVariable<RestaurantDiningNetworkState> diningState = new NetworkVariable<RestaurantDiningNetworkState>();
        private RestaurantStation station;
        private RestaurantPreparationStation preparation;
        private RestaurantDiningTable dining;
        private void Awake() { station = GetComponent<RestaurantStation>(); preparation = GetComponent<RestaurantPreparationStation>(); dining = GetComponent<RestaurantDiningTable>(); station.SetAuthority(false); }
        public override void OnNetworkSpawn()
        {
            station.SetAuthority(IsServer);
            if (IsServer)
            {
                station.ApplyReplica(default, 0);
                station.ItemChanged += Publish;
                station.InteractionConfirmed += InteractionRpc;
                Publish();
                if (preparation != null) { preparation.ProgressChanged += PublishPreparation; PublishPreparation(); }
                if (dining != null) { dining.Changed += PublishDining; PublishDining(); }
            }
            else
            {
                state.OnValueChanged += Changed; Changed(default, state.Value);
                preparationState.OnValueChanged += PreparationChanged; PreparationChanged(default, preparationState.Value);
                diningState.OnValueChanged += DiningChanged; DiningChanged(default, diningState.Value);
            }
        }
        private void PublishDining() => diningState.Value = new RestaurantDiningNetworkState(dining);
        private void DiningChanged(RestaurantDiningNetworkState previous, RestaurantDiningNetworkState current)
        {
            if (dining == null) return;
            dining.ApplyReplica((RestaurantDiningPhase)current.Phase, station.Catalog.Find(current.Dish),
                current.Guest, current.Seconds, current.Stage);
        }
        private void PublishPreparation() => preparationState.Value = new RestaurantPreparationNetworkState(preparation);
        private void PreparationChanged(RestaurantPreparationNetworkState previous, RestaurantPreparationNetworkState current)
        { if (preparation != null) preparation.ApplyReplica(current.Seconds, current.Working); }
        private void Publish() => state.Value = new RestaurantItemNetworkState(station.Item, station.Revision);

        // A confirmed interaction is a one-shot event, separate from the replicated slot snapshot.
        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void InteractionRpc(RestaurantStationInteraction interaction)
        {
            if (!IsServer) station.NotifyInteraction(interaction);
        }

        private void Changed(RestaurantItemNetworkState previous, RestaurantItemNetworkState current)
            => station.ApplyReplica(current.Resolve(station.Catalog), current.Revision);
        public override void OnNetworkDespawn()
        {
            station.ItemChanged -= Publish;
            station.InteractionConfirmed -= InteractionRpc;
            state.OnValueChanged -= Changed;
            preparationState.OnValueChanged -= PreparationChanged;
            if (preparation != null) preparation.ProgressChanged -= PublishPreparation;
            diningState.OnValueChanged -= DiningChanged;
            if (dining != null) dining.Changed -= PublishDining;
            station.SetAuthority(false);
        }
    }
}
#endif
