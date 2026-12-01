#if KUCHARZE_ONLINE
using System;
using Unity.Netcode;

namespace ModularMovement
{
    // Replicates item identity and slot revision without sending prefab references.
    public struct RestaurantItemNetworkState : INetworkSerializable, IEquatable<RestaurantItemNetworkState>
    {
        public ulong ItemIdentifier;
        public int IngredientIdentifier;
        public uint Revision;
        public float HeatingSeconds;
        public RestaurantItemNetworkState(RestaurantItem item, uint revision = 0)
        {
            ItemIdentifier = item.IsEmpty ? 0 : item.Identifier;
            IngredientIdentifier = item.IsEmpty ? 0 : item.Definition.Identifier;
            Revision = revision;
            HeatingSeconds = item.IsEmpty ? 0 : item.HeatingSeconds;
        }
        public RestaurantItem Resolve(RestaurantItemCatalog catalog) => new RestaurantItem(ItemIdentifier,
            catalog != null ? catalog.Find(IngredientIdentifier) : null, HeatingSeconds);
        public bool Equals(RestaurantItemNetworkState other) => ItemIdentifier == other.ItemIdentifier
            && IngredientIdentifier == other.IngredientIdentifier && Revision == other.Revision && HeatingSeconds.Equals(other.HeatingSeconds);
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ItemIdentifier);
            serializer.SerializeValue(ref IngredientIdentifier);
            serializer.SerializeValue(ref Revision);
            serializer.SerializeValue(ref HeatingSeconds);
        }
    }
}
#endif
