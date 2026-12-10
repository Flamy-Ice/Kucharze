#if KUCHARZE_ONLINE
using System;
using Unity.Netcode;
using UnityEngine;

namespace ModularMovement
{
    // Replicates the shared plate stock and guest totals; only the server runs their rules.
    [DisallowMultipleComponent, RequireComponent(typeof(NetworkObject), typeof(RestaurantPlatePool), typeof(RestaurantGuestSchedule))]
    public sealed class RestaurantDiningServiceNetwork : NetworkBehaviour
    {
        private struct ServiceState : INetworkSerializable, IEquatable<ServiceState>
        {
            public int Clean, Dirty, Arrived, Completed;
            public int Status, Failure, Queued, ServiceArrived, ServiceCompleted;
            public float Patience, Remaining;
            public bool StockInitialized;
            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
            {
                serializer.SerializeValue(ref Clean); serializer.SerializeValue(ref Dirty); serializer.SerializeValue(ref Arrived); serializer.SerializeValue(ref Completed);
                serializer.SerializeValue(ref Status); serializer.SerializeValue(ref Failure); serializer.SerializeValue(ref Queued);
                serializer.SerializeValue(ref ServiceArrived); serializer.SerializeValue(ref ServiceCompleted);
                serializer.SerializeValue(ref Patience); serializer.SerializeValue(ref Remaining);
                serializer.SerializeValue(ref StockInitialized);
            }
            public bool Equals(ServiceState other) => Clean == other.Clean && Dirty == other.Dirty && Arrived == other.Arrived && Completed == other.Completed
                && Status == other.Status && Failure == other.Failure && Queued == other.Queued && ServiceArrived == other.ServiceArrived
                && ServiceCompleted == other.ServiceCompleted && Patience.Equals(other.Patience) && Remaining.Equals(other.Remaining)
                && StockInitialized == other.StockInitialized;
        }
        private readonly NetworkVariable<ServiceState> state = new NetworkVariable<ServiceState>();
        private RestaurantPlatePool pool;
        private RestaurantGuestSchedule schedule;
        private RestaurantServiceShift shift;
        private float nextPublish;
        private bool waitingForPlayers;
        private bool variantConfigured;
        private void Awake()
        {
            pool = GetComponent<RestaurantPlatePool>(); schedule = GetComponent<RestaurantGuestSchedule>();
            shift = GetComponent<RestaurantServiceShift>();
            if (shift != null) shift.SetAuthority(false);
            pool.SetAuthority(false); schedule.SetAuthority(false);
        }
        public override void OnNetworkSpawn()
        {
            pool.SetAuthority(IsServer); schedule.SetAuthority(IsServer);
            if (shift != null) waitingForPlayers = IsServer;
            if (IsServer)
            { pool.Changed += Publish; schedule.Changed += Publish; pool.Initialize(); Publish(); }
            else { state.OnValueChanged += Changed; Changed(default, state.Value); }
        }
        private void Update()
        {
            if (IsSpawned && shift != null && !variantConfigured)
            {
                var session = FindAnyObjectByType<LobbySession>();
                if (session != null && (session.IsLoading || session.IsLobby)) return;
                if (session != null && session.LevelSelection.SelectedScenePath == gameObject.scene.path)
                    shift.ConfigureVariant(session.LevelSelection.SelectedVariant);
                variantConfigured = true;
            }
            if (IsSpawned && IsServer && waitingForPlayers)
            {
                var session = FindAnyObjectByType<LobbySession>();
                // Do not spend restaurant time or guest patience while peers are still loading the level.
                if (session != null && (session.IsLoading || session.IsLobby)) return;
                shift.SetAuthority(true); shift.Begin(); waitingForPlayers = false;
            }
            if (IsSpawned && IsServer && shift != null && Time.unscaledTime >= nextPublish)
            { nextPublish = Time.unscaledTime + .1f; Publish(); }
        }
        private void Publish() => state.Value = new ServiceState
        {
            Clean = pool.AvailableCount, Dirty = pool.RecoveryCount, StockInitialized = pool.HasStockState,
            Arrived = schedule.Arrived, Completed = schedule.Completed,
            Status = shift != null ? (int)shift.Status : 0, Failure = shift != null ? (int)shift.Failure : 0,
            Queued = shift != null ? shift.QueueCount : 0, ServiceArrived = shift != null ? shift.Arrived : 0,
            ServiceCompleted = shift != null ? shift.Completed : 0, Patience = shift != null ? shift.QueueSeconds : 0,
            Remaining = shift != null ? shift.RemainingSeconds : 0
        };
        private void Changed(ServiceState previous, ServiceState current)
        {
            // A default spawn snapshot is not a confirmed empty rack; wait for initialized server stock.
            if (current.StockInitialized) pool.ApplyReplica(current.Clean, current.Dirty);
            schedule.ApplyReplica(current.Arrived, current.Completed);
            if (shift != null) shift.ApplyReplica((RestaurantServiceStatus)current.Status, (RestaurantServiceFailure)current.Failure,
                current.ServiceArrived, current.ServiceCompleted, current.Queued, current.Patience, current.Remaining);
        }
        public override void OnNetworkDespawn()
        {
            pool.Changed -= Publish; schedule.Changed -= Publish; state.OnValueChanged -= Changed;
            pool.SetAuthority(false); schedule.SetAuthority(false);
            if (shift != null) shift.SetAuthority(false);
        }
    }
}
#endif
