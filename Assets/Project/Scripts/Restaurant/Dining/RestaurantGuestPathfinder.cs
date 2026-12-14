using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Plans paths on the authored floors and checks the guest's width against actual scene colliders.
    internal sealed class RestaurantGuestPathfinder
    {
        private static readonly Vector2Int[] Neighbors =
            { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        private static readonly Vector3 Center = new Vector3(0, 1.21f, 0);
        private static readonly Vector3 Clearance = new Vector3(.3f, 1.18f, .3f);
        private readonly RestaurantGrid grid;
        private readonly HashSet<Vector2Int> floors = new();
        private readonly Collider[] overlaps = new Collider[32];
        private readonly RaycastHit[] hits = new RaycastHit[32];
        private readonly Queue<Vector2Int> frontier = new();
        private readonly Dictionary<Vector2Int, Vector2Int> previous = new();
        private readonly List<Vector3> corners = new();
        private readonly float spacing;

        public RestaurantGuestPathfinder(RestaurantGrid grid)
        {
            this.grid = grid;
            spacing = grid.CellSize / 4f;
            foreach (var tile in grid.GetComponentsInChildren<RestaurantTile>())
                if (tile.Floor != null) floors.Add(tile.Cell);
        }

        public bool Find(Vector3 start, Vector3 goal, HashSet<Collider> ignored, List<Vector3> path)
        {
            if (Clear(start, goal, ignored))
            {
                path.Add(goal);
                return true;
            }

            var local = grid.transform.InverseTransformPoint(start) / spacing;
            var center = new Vector2Int(Mathf.RoundToInt(local.x), Mathf.RoundToInt(local.z));
            frontier.Clear();
            previous.Clear();
            for (int z = -1; z <= 1; z++)
                for (int x = -1; x <= 1; x++)
                {
                    var node = center + new Vector2Int(x, z);
                    if (!Clear(start, Point(node), ignored)) continue;
                    frontier.Enqueue(node);
                    previous.Add(node, node);
                }

            while (frontier.Count > 0)
            {
                var node = frontier.Dequeue();
                Vector3 point = Point(node);
                if (Clear(point, goal, ignored))
                {
                    corners.Clear();
                    while (true)
                    {
                        corners.Add(Point(node));
                        var parent = previous[node];
                        if (parent == node) break;
                        node = parent;
                    }
                    for (int i = corners.Count - 1; i >= 0; i--) path.Add(corners[i]);
                    path.Add(goal);
                    return true;
                }

                foreach (var direction in Neighbors)
                {
                    var next = node + direction;
                    if (previous.ContainsKey(next) || !Clear(point, Point(next), ignored)) continue;
                    previous.Add(next, node);
                    frontier.Enqueue(next);
                }
            }
            return false;
        }

        private Vector3 Point(Vector2Int node) =>
            grid.transform.TransformPoint(new Vector3(node.x * spacing, 0, node.y * spacing));

        private bool OnFloor(Vector3 point) =>
            floors.Contains(grid.LocalToCell(grid.transform.InverseTransformPoint(point)));

        internal bool Clear(Vector3 start, Vector3 goal, HashSet<Collider> ignored)
        {
            var delta = goal - start;
            float distance = delta.magnitude;
            int samples = Mathf.Max(1, Mathf.CeilToInt(distance / (spacing * .5f)));
            for (int i = 1; i <= samples; i++)
                if (!OnFloor(start + delta * ((float)i / samples))) return false;

            int count = Physics.OverlapBoxNonAlloc(goal + Center, Clearance, overlaps, Quaternion.identity,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length) return false;
            for (int i = 0; i < count; i++)
                if (Blocks(overlaps[i], ignored)) return false;
            if (distance < .001f) return true;

            count = Physics.BoxCastNonAlloc(start + Center, Clearance, delta / distance, hits,
                Quaternion.identity, distance, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (count == hits.Length) return false;
            for (int i = 0; i < count; i++)
                if (Blocks(hits[i].collider, ignored)) return false;
            return true;
        }

        private static bool Blocks(Collider other, HashSet<Collider> ignored) =>
            other != null && !ignored.Contains(other) && other is not CharacterController
            && !other.TryGetComponent<RestaurantGuestBody>(out _);
    }
}
