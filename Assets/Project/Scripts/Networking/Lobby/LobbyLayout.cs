using System;
using UnityEngine;

namespace ModularMovement
{
    // Keeps movable scene markers together without deciding when a game starts.
    [DisallowMultipleComponent]
    public sealed class LobbyLayout : MonoBehaviour
    {
        [SerializeField] private Transform[] roomSpawns = new Transform[4];
        [SerializeField, Tooltip("Shared readiness area for layouts without circle markers.")]
        private BoxCollider startZone;
        [SerializeField, Tooltip("Centers of the visible readiness circles, at floor height.")]
        private Transform[] readySpots = Array.Empty<Transform>();
        [SerializeField, Min(0.01f), Tooltip("Radius of each readiness circle in world units.")]
        private float readySpotRadius = 0.97f;
        [SerializeField, Min(0.01f), Tooltip("How far above each circle the player root can be to count as ready.")]
        private float readySpotHeight = 2.2f;

        public bool TryGetSpawn(int slot, out Vector3 position)
        {
            position = default;
            if (slot < 0 || slot >= roomSpawns.Length || roomSpawns[slot] == null) return false;
            position = roomSpawns[slot].position;
            return true;
        }

        public bool Contains(Vector3 position) => TryGetReadySpot(position, out _);

        // A legacy shared zone has no individual spot to reserve, so its index stays at -1.
        internal bool TryGetReadySpot(Vector3 position, out int spotIndex)
        {
            spotIndex = -1;
            if (readySpots == null || readySpots.Length == 0) return ContainsLegacyStartZone(position);

            float radiusSquared = readySpotRadius * readySpotRadius;
            for (int index = 0; index < readySpots.Length; index++)
            {
                Transform spot = readySpots[index];
                if (spot == null || !spot.gameObject.activeInHierarchy) continue;
                Vector3 difference = position - spot.position;
                if (difference.y >= 0 && difference.y <= readySpotHeight
                    && difference.x * difference.x + difference.z * difference.z <= radiusSquared)
                {
                    spotIndex = index;
                    return true;
                }
            }
            return false;
        }

        private bool ContainsLegacyStartZone(Vector3 position)
        {
            if (startZone == null || !startZone.gameObject.activeInHierarchy) return false;
            Vector3 local = startZone.transform.InverseTransformPoint(position) - startZone.center;
            Vector3 half = startZone.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y && Mathf.Abs(local.z) <= half.z;
        }

        public bool TryGetStartCenter(out Vector3 position)
        {
            position = default;
            if (readySpots != null && readySpots.Length > 0)
            {
                int count = 0;
                foreach (Transform spot in readySpots)
                {
                    if (spot == null || !spot.gameObject.activeInHierarchy) continue;
                    position += spot.position;
                    count++;
                }
                if (count == 0) return false;
                position = position / count + Vector3.up * (readySpotHeight * 0.5f);
                return true;
            }
            if (startZone == null) return false;
            position = startZone.transform.TransformPoint(startZone.center);
            return true;
        }
    }
}
