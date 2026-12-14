#if KUCHARZE_ONLINE
using System;
using Unity.Netcode;
using UnityEngine;

namespace ModularMovement
{
    // Carries one server-owned guest pose from the hidden entrance to the final exit.
    internal struct RestaurantGuestNetworkState : INetworkSerializable, IEquatable<RestaurantGuestNetworkState>
    {
        public int Id;
        public Vector3 Position;
        public Quaternion Rotation;
        public bool Walking, Seated, Eating;

        public RestaurantGuestNetworkState(int id, RestaurantGuestBody guest)
        {
            Id = id;
            Position = guest.Position;
            Rotation = guest.Rotation;
            Walking = guest.Walking;
            Seated = guest.Seated;
            Eating = guest.Eating;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Rotation);
            serializer.SerializeValue(ref Walking);
            serializer.SerializeValue(ref Seated);
            serializer.SerializeValue(ref Eating);
        }

        public bool Equals(RestaurantGuestNetworkState other) => Id == other.Id
            && Position.Equals(other.Position) && Rotation.Equals(other.Rotation)
            && Walking == other.Walking && Seated == other.Seated && Eating == other.Eating;
    }
}
#endif
