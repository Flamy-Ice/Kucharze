using System;
using UnityEngine;

namespace ModularMovement
{
    // A carried item keeps its identity when it moves between hands and a counter.
    public readonly struct RestaurantItem
    {
        public readonly ulong Identifier;
        public readonly RestaurantItemDefinition Definition;
        public readonly float HeatingSeconds;
        public bool IsEmpty => Identifier == 0 || Definition == null;
        public RestaurantItem(ulong identifier, RestaurantItemDefinition definition, float heatingSeconds = 0)
        {
            Identifier = identifier; Definition = definition;
            HeatingSeconds = float.IsNaN(heatingSeconds) || float.IsInfinity(heatingSeconds) ? 0 : Mathf.Max(0, heatingSeconds);
        }
    }

    // Presentation reads a slot without knowing whether it belongs to hands or furniture.
    public interface IRestaurantItemSlot
    {
        RestaurantItem Item { get; }
        Vector3 ItemPosition { get; }
        Quaternion ItemRotation { get; }
        event Action ItemChanged;
    }
}
