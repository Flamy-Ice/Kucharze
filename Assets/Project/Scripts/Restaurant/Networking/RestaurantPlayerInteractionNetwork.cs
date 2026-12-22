#if KUCHARZE_ONLINE
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ModularMovement
{
    // Accepts owner interaction requests; only the server may change food ownership.
    [DisallowMultipleComponent, RequireComponent(typeof(NetworkObject), typeof(RestaurantCarrier), typeof(RestaurantInteractionController))]
    public sealed class RestaurantPlayerInteractionNetwork : NetworkBehaviour, IRestaurantInteractionRequester, IRestaurantPreparationRequester
    {
        private readonly NetworkVariable<RestaurantItemNetworkState> held = new NetworkVariable<RestaurantItemNetworkState>();
        private readonly NetworkVariable<bool> working = new NetworkVariable<bool>();
        private RestaurantCarrier carrier;
        private RestaurantPreparationAction preparation;
        private PlayerMovementResolver movement;
        private uint nextSequence;
        private uint lastSequence;
        private float nextAcceptedTime;
        public bool CanRequest => IsSpawned && IsOwner;
        private void Awake()
        {
            carrier = GetComponent<RestaurantCarrier>();
            movement = GetComponent<PlayerMovementResolver>();
            carrier.SetAuthority(false);
            preparation = GetComponent<RestaurantPreparationAction>();
            if (preparation != null) preparation.SetRequester(this);
            GetComponent<RestaurantInteractionController>().SetRequester(this);
        }
        public override void OnNetworkSpawn()
        {
            SceneManager.activeSceneChanged += SceneChanged;
            carrier.SetAuthority(IsServer);
            if (IsServer)
            {
                carrier.ApplyReplica(default); carrier.ItemChanged += Publish; Publish();
                if (preparation != null) { preparation.WorkingChanged += PublishWorking; PublishWorking(); }
            }
            else
            {
                held.OnValueChanged += Changed; Changed(default, held.Value);
                working.OnValueChanged += WorkingChanged; WorkingChanged(false, working.Value);
            }
        }
        private void PublishWorking() => working.Value = preparation != null && preparation.IsWorking;
        private void WorkingChanged(bool previous, bool current) { if (preparation != null) preparation.ApplyWorking(current); }
        private void Publish() => held.Value = new RestaurantItemNetworkState(carrier.Item);
        private void SceneChanged(Scene previous, Scene current)
        {
            // The same network player survives level changes; food belongs to the restaurant being left.
            if (!IsServer) return;
            if (preparation != null) preparation.CancelAuthoritative();
            carrier.ApplyReplica(default);
        }
        private void Changed(RestaurantItemNetworkState previous, RestaurantItemNetworkState current) => carrier.ApplyReplica(current.Resolve(carrier.Catalog));
        public void RequestInteraction(RestaurantStation station)
        {
            if (!CanRequest || station == null) return;
            var adapter = station.GetComponent<RestaurantStationNetwork>();
            if (adapter == null || !adapter.IsSpawned) return;
            InteractRpc(adapter.NetworkObjectId, station.Revision, carrier.Item.IsEmpty ? 0 : carrier.Item.Identifier, ++nextSequence);
        }
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void InteractRpc(ulong stationIdentifier, uint expectedRevision, ulong expectedHeldIdentifier, uint sequence, RpcParams rpcParams = default)
        {
            if (!IsServer || rpcParams.Receive.SenderClientId != OwnerClientId || sequence <= lastSequence) return;
            lastSequence = sequence;
            if (movement != null && !movement.SimulationEnabled) return;
            if ((carrier.Item.IsEmpty ? 0 : carrier.Item.Identifier) != expectedHeldIdentifier) return;
            if (Time.unscaledTime < nextAcceptedTime || !NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(stationIdentifier, out NetworkObject target)) return;
            RestaurantStation station = target.GetComponent<RestaurantStation>();
            if (station == null || target.GetComponent<RestaurantStationNetwork>() == null
                || (station.Kind == RestaurantStationKind.Counter || station.Kind == RestaurantStationKind.Stove || station.Kind == RestaurantStationKind.Preparation
                    || station.Kind == RestaurantStationKind.DiningTable)
                    && expectedRevision != station.Revision) return;
            nextAcceptedTime = Time.unscaledTime + 0.12f;
            RestaurantInteractionRules.TryInteract(carrier, station);
        }
        public void RequestPreparation(RestaurantStation station, bool pressed)
        {
            if (!CanRequest || preparation == null) return;
            if (!pressed) { PrepareRpc(0, 0, 0, false, ++nextSequence); return; }
            var adapter = station != null ? station.GetComponent<RestaurantStationNetwork>() : null;
            if (adapter == null || !adapter.IsSpawned || station.Item.IsEmpty && !station.TryGetComponent<RestaurantDiningTable>(out _)) return;
            PrepareRpc(adapter.NetworkObjectId, station.Revision, station.Item.Identifier, true, ++nextSequence);
        }
        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void PrepareRpc(ulong stationIdentifier, uint revision, ulong itemIdentifier, bool pressed, uint sequence, RpcParams rpcParams = default)
        {
            if (!IsServer || preparation == null || rpcParams.Receive.SenderClientId != OwnerClientId || sequence <= lastSequence) return;
            lastSequence = sequence;
            if (!pressed) { preparation.CancelAuthoritative(); return; }
            if (movement != null && !movement.SimulationEnabled) return;
            if (!NetworkManager.SpawnManager.SpawnedObjects.TryGetValue(stationIdentifier, out var target)) return;
            var station = target.GetComponent<RestaurantStation>();
            if (station == null || target.GetComponent<RestaurantStationNetwork>() == null || station.Revision != revision
                || station.Item.Identifier != itemIdentifier) return;
            if (station.TryGetComponent(out RestaurantDiningTable table) && table.CanTakeOrder) { table.TryTakeOrder(preparation.Carrier); return; }
            if (station.Item.IsEmpty) return;
            preparation.RefreshAuthoritative(station);
        }
        public override void OnNetworkDespawn()
        {
            SceneManager.activeSceneChanged -= SceneChanged;
            carrier.ItemChanged -= Publish;
            held.OnValueChanged -= Changed;
            working.OnValueChanged -= WorkingChanged;
            if (preparation != null)
            {
                preparation.WorkingChanged -= PublishWorking;
                if (IsServer) preparation.CancelAuthoritative();
                preparation.ApplyWorking(false);
            }
            carrier.SetAuthority(false);
            if (IsServer)
            {
                var abandoned = carrier.Item;
                carrier.ApplyReplica(default);
                RestaurantPlatePool.FindForScene(gameObject.scene)?.RecoverAbandoned(abandoned);
            }
            carrier.ApplyReplica(default);
        }
    }
}
#endif
