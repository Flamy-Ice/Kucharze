#if KUCHARZE_ONLINE
using System;
using Unity.Netcode;

namespace ModularMovement
{
    // Sends a guest's confirmed order and eating progress alongside the table's food slot.
    public struct RestaurantDiningNetworkState : INetworkSerializable, IEquatable<RestaurantDiningNetworkState>
    {
        public int Phase, Dish, Guest;
        public float Seconds, Stage;
        public RestaurantDiningNetworkState(RestaurantDiningTable table)
        {
            Phase = table != null ? (int)table.Phase : 0;
            Dish = table != null && table.RequestedDish != null ? table.RequestedDish.Identifier : 0;
            Guest = table != null ? table.GuestNumber : 0; Seconds = table != null ? table.EatingSeconds : 0;
            Stage = table != null ? table.StageSeconds : 0;
        }
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Phase);
            serializer.SerializeValue(ref Dish);
            serializer.SerializeValue(ref Guest);
            serializer.SerializeValue(ref Seconds);
            serializer.SerializeValue(ref Stage);
        }
        public bool Equals(RestaurantDiningNetworkState other) => Phase == other.Phase && Dish == other.Dish && Guest == other.Guest && Seconds.Equals(other.Seconds) && Stage.Equals(other.Stage);
        public override bool Equals(object obj) => obj is RestaurantDiningNetworkState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Phase, Dish, Guest, Seconds);
    }
}
#endif
