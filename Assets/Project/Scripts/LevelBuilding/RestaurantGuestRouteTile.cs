using UnityEngine;

namespace ModularMovement
{
    // Marks equipment that supplies a hidden origin or an entrance for the guest route.
    [DisallowMultipleComponent]
    public sealed class RestaurantGuestRouteTile : MonoBehaviour
    {
        [SerializeField] private bool concealedOrigin;
        public bool ConcealedOrigin => concealedOrigin;
        public int FootprintLength => concealedOrigin ? 2 : 1;
        public Vector2Int CoveredNeighbor(RestaurantTile anchor)
        {
            var direction = anchor.QuarterTurns switch
            {
                1 => Vector2Int.down,
                2 => Vector2Int.left,
                3 => Vector2Int.up,
                _ => Vector2Int.right
            };
            return anchor.Cell + direction;
        }
    }
}
