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
        public RestaurantItemNetworkState(RestaurantItem item, uint revision = 0)
        {
            ItemIdentifier = item.IsEmpty ? 0 : item.Identifier;
            IngredientIdentifier = item.IsEmpty ? 0 : item.Definition.Identifier;
            Revision = revision;
        }
        public RestaurantItem Resolve(RestaurantItemCatalog catalog) => new RestaurantItem(ItemIdentifier,
            catalog != null ? catalog.Find(IngredientIdentifier) : null);
        public bool Equals(RestaurantItemNetworkState other) => ItemIdentifier == other.ItemIdentifier
            && IngredientIdentifier == other.IngredientIdentifier && Revision == other.Revision;
        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ItemIdentifier);
            serializer.SerializeValue(ref IngredientIdentifier);
            serializer.SerializeValue(ref Revision);
        }
    }
}
#endif
