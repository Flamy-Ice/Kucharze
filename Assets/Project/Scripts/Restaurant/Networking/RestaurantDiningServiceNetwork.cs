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
            public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
            { serializer.SerializeValue(ref Clean); serializer.SerializeValue(ref Dirty); serializer.SerializeValue(ref Arrived); serializer.SerializeValue(ref Completed); }
            public bool Equals(ServiceState other) => Clean == other.Clean && Dirty == other.Dirty && Arrived == other.Arrived && Completed == other.Completed;
        }
        private readonly NetworkVariable<ServiceState> state = new NetworkVariable<ServiceState>();
        private RestaurantPlatePool pool;
        private RestaurantGuestSchedule schedule;
        private void Awake()
        {
            pool = GetComponent<RestaurantPlatePool>(); schedule = GetComponent<RestaurantGuestSchedule>();
            pool.SetAuthority(false); schedule.SetAuthority(false);
        }
        public override void OnNetworkSpawn()
        {
            pool.SetAuthority(IsServer); schedule.SetAuthority(IsServer);
            if (IsServer)
            { pool.Changed += Publish; schedule.Changed += Publish; pool.Initialize(); Publish(); }
            else { state.OnValueChanged += Changed; Changed(default, state.Value); }
        }
        private void Publish() => state.Value = new ServiceState { Clean = pool.AvailableCount, Dirty = pool.RecoveryCount, Arrived = schedule.Arrived, Completed = schedule.Completed };
        private void Changed(ServiceState previous, ServiceState current)
        { pool.ApplyReplica(current.Clean, current.Dirty); schedule.ApplyReplica(current.Arrived, current.Completed); }
        public override void OnNetworkDespawn()
        {
            pool.Changed -= Publish; schedule.Changed -= Publish; state.OnValueChanged -= Changed;
            pool.SetAuthority(false); schedule.SetAuthority(false);
        }
    }
}
#endif
