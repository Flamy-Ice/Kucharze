#if KUCHARZE_ONLINE
using System;
using Unity.Netcode;

namespace ModularMovement
{
    // Sends confirmed work progress as one value, including its busy state.
    public struct RestaurantPreparationNetworkState : INetworkSerializable, IEquatable<RestaurantPreparationNetworkState>
    {
        public float Seconds;
        public bool Working;
        public RestaurantPreparationNetworkState(RestaurantPreparationStation station)
        { Seconds = station != null ? station.Seconds : 0; Working = station != null && station.IsWorking; }
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        { serializer.SerializeValue(ref Seconds); serializer.SerializeValue(ref Working); }
        public bool Equals(RestaurantPreparationNetworkState other) => Seconds.Equals(other.Seconds) && Working == other.Working;
        public override bool Equals(object obj) => obj is RestaurantPreparationNetworkState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Seconds, Working);
    }
}
#endif
