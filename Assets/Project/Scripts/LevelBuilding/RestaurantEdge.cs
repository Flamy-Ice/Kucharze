using System;
using UnityEngine;

namespace ModularMovement
{
    // Gives both sides of a shared wall the same address.
    public enum RestaurantSide { North, East, South, West }

    public readonly struct RestaurantEdge : IEquatable<RestaurantEdge>
    {
        public readonly Vector2Int Cell;
        public readonly bool AlongZ;

        public RestaurantEdge(Vector2Int cell, RestaurantSide side)
        {
            AlongZ = side == RestaurantSide.East || side == RestaurantSide.West;
            Cell = cell + (side == RestaurantSide.North ? Vector2Int.up
                : side == RestaurantSide.East ? Vector2Int.right : Vector2Int.zero);
        }

        public Vector3 Center(float size) => new Vector3(
            (Cell.x - (AlongZ ? 0.5f : 0)) * size, 0,
            (Cell.y - (AlongZ ? 0 : 0.5f)) * size);

        public bool Equals(RestaurantEdge other) => Cell == other.Cell && AlongZ == other.AlongZ;
        public override bool Equals(object other) => other is RestaurantEdge edge && Equals(edge);
        public override int GetHashCode() => unchecked(Cell.GetHashCode() * 397 ^ AlongZ.GetHashCode());
        public override string ToString() => $"{Cell.x}_{Cell.y}_{(AlongZ ? "Z" : "X")}";
    }
}
