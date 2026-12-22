using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Keeps one physical guest alive through the outside line, table visit and departure.
    [DisallowMultipleComponent]
    public sealed class RestaurantGuestEntrance : MonoBehaviour
    {
        [SerializeField] private GameObject guestModel;
        private readonly Dictionary<int, RestaurantGuestBody> guests = new();
        private readonly List<RestaurantGuestBody> line = new();
        private readonly List<int> departures = new();
        private RestaurantGrid grid;
        private Transform origin;
        private Transform door;
        private Vector3 doorForward;
        private int lastSpawned;
        private RestaurantGuestPathfinder pathfinder;
        private readonly HashSet<Collider> chairColliders = new();
        private readonly List<Vector3> preview = new();
        private readonly List<Vector3> lineSlots = new();

        internal IReadOnlyDictionary<int, RestaurantGuestBody> Guests => guests;
        internal event System.Action<Vector3> GuestAppeared;
        internal bool HasDepartures => departures.Count > 0;
        internal bool IsConfigured => origin != null && door != null && pathfinder != null && lineSlots.Count > 0 && guestModel != null;
        internal bool HeadIsReady => HeadAtEntrance && !ExitNeedsRoom();
        internal int PhysicalWaitingCount => line.Count;
        internal bool HeadAtEntrance => line.Count > 0 && line[0].AtDestination;
        private Vector3 DoorOutside => DoorPoint(-.36f, 0, -1.45f);
        private Vector3 ExitOutside => DoorPoint(.30f, 0, -1.45f);
        private Vector3 Inbound => DoorPoint(-.36f, 0, .35f);
        private Vector3 Outbound => DoorPoint(.30f, 0, .35f);
        private Vector3 OutsideExit => DoorPoint(.30f, 0, -3.27f);
        private Vector3 Hidden => origin.TransformPoint(0, 0, -.48f);
        private Vector3 Opening => origin.TransformPoint(0, 0, 1.18f);

        private void FindMarkers()
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
                foreach (var marker in root.GetComponentsInChildren<RestaurantGuestRouteTile>())
                    if (marker.ConcealedOrigin) origin = marker.transform;
                    else door = marker.transform;
        }

        internal bool TryGetPatienceAnchor(out Vector3 position)
        {
            if (door == null) FindMarkers();
            position = Vector3.zero;
            if (door == null || origin == null) return false;
            Vector3 outward = Vector3.Dot(origin.position - door.position, door.forward) > 0 ? door.forward : -door.forward;
            var room = door.GetComponentInParent<RestaurantGrid>();
            position = door.position + outward * (room != null ? room.CellSize * .5f : 1f) + Vector3.up * 2.85f;
            return true;
        }

        internal void FindRoute()
        {
            FindMarkers();
            grid = door != null ? door.GetComponentInParent<RestaurantGrid>() : null;
            if (grid == null || origin == null) return;
            // The canopy identifies the outside even when the marker was rotated half a turn.
            doorForward = Vector3.Dot(origin.position - door.position, door.forward) > 0
                ? -door.forward : door.forward;
            pathfinder = new RestaurantGuestPathfinder(grid);
            BuildLineSlots(grid);
        }

        private void BuildLineSlots(RestaurantGrid grid)
        {
            lineSlots.Clear();
            var floors = new HashSet<Vector2Int>();
            foreach (var tile in grid.GetComponentsInChildren<RestaurantTile>())
                if (tile.Floor != null) floors.Add(tile.Cell);
            var anchor = origin.GetComponentInParent<RestaurantTile>();
            var covered = origin.GetComponent<RestaurantGuestRouteTile>().CoveredNeighbor(anchor);
            Vector3 head = door.position - doorForward * grid.CellSize;
            Vector2Int cell = grid.LocalToCell(grid.transform.InverseTransformPoint(head));
            var step = grid.LocalToCell(grid.transform.InverseTransformDirection(-origin.forward) * grid.CellSize);
            if (step == Vector2Int.zero) return;

            while (floors.Contains(cell) && cell != anchor.Cell && cell != covered)
            {
                lineSlots.Add(grid.transform.TransformPoint(grid.CellToLocal(cell)));
                cell += step;
            }
        }

        internal float DistanceTo(RestaurantDiningTable table)
        {
            Vector3 seat = Seat(table);
            return Mathf.Abs(seat.z - Inbound.z) + Mathf.Abs(seat.x - Inbound.x);
        }

        internal void UpdateDoorTraffic()
        {
            for (int i = departures.Count - 1; i >= 0; i--)
            {
                int id = departures[i];
                if (guests[id] != null && !guests[id].AtDestination) continue;
                Remove(id);
                departures.RemoveAt(i);
            }

            if (line.Count > 0)
                line[0].SetQueueYield(ExitNeedsRoom() ? lineSlots[0] - origin.forward * (grid.CellSize * .32f) : null);
        }

        private bool ExitNeedsRoom()
        {
            foreach (int id in departures)
                if (guests.TryGetValue(id, out var guest) && guest != null)
                {
                    Vector3 delta = guest.Position - lineSlots[0];
                    float depth = Vector3.Dot(delta, doorForward);
                    float across = Vector3.Dot(delta, Vector3.Cross(Vector3.up, doorForward));
                    if (depth > -1.65f && depth < 2.1f && Mathf.Abs(across) < 1.05f) return true;
                }
            return false;
        }

        internal void SpawnWaitingGuest(Queue<int> waiting)
        {
            // The interval belongs to the shift. Only a full line or an occupied spawn holds an arrival.
            if (line.Count >= waiting.Count || line.Count >= lineSlots.Count) return;
            var nextCell = CellAt(lineSlots[line.Count]);
            foreach (var actor in guests.Values)
                if (actor != null && (CellAt(actor.Position) == nextCell
                    || (actor.Position - Hidden).sqrMagnitude < .72f * .72f)) return;

            foreach (int id in waiting)
            {
                if (id <= lastSpawned) continue;
                var guest = Create(id, Hidden, origin.rotation, true);
                line.Add(guest);
                Vector3 target = lineSlots[line.Count - 1];
                guest.SetRoute(pathfinder, new[] { target }, doorForward);
                lastSpawned = id;
                break;
            }
        }

        internal bool TryAssignHead(RestaurantDiningTable table)
        {
            var guest = line[0];
            Vector3 seat = Seat(table);
            chairColliders.Clear();
            foreach (var collider in table.GetComponentsInChildren<Collider>())
                if (collider.name.StartsWith("Chair ", System.StringComparison.Ordinal)) chairColliders.Add(collider);

            preview.Clear();
            if (!pathfinder.Clear(DoorOutside, Inbound, chairColliders)
                || !pathfinder.Find(Inbound, seat, chairColliders, preview)) return false;

            line.RemoveAt(0);
            foreach (var chair in chairColliders) guest.IgnoreChair(chair);
            guest.SetRoute(pathfinder, new[] { DoorOutside, Inbound, seat }, table.transform.position - seat);
            for (int i = 0; i < line.Count; i++)
                line[i].SetRoute(pathfinder, new[] { lineSlots[i] }, doorForward);
            return true;
        }

        internal void SendHome(int id)
        {
            if (!guests.TryGetValue(id, out var guest) || guest == null) return;
            Vector3 hidden = Hidden + origin.right * .68f;
            Vector3 corner = Opening + origin.right * 1.27f;
            guest.SetDiningPose(false, false);
            guest.IsDeparting = true;
            guest.SetRoute(pathfinder, new[] { Outbound, ExitOutside, OutsideExit, corner, hidden }, -origin.forward);
            departures.Add(id);
        }

        internal RestaurantGuestBody Create(int id, Vector3 position, Quaternion rotation, bool authoritative, bool announce = true)
        {
            var root = new GameObject("Restaurant Guest " + id);
            root.transform.SetParent(transform, false);
            root.transform.position = position;
            var body = root.AddComponent<RestaurantGuestBody>();
            var model = Instantiate(guestModel, root.transform, false);
            body.Initialize(authoritative, model.transform, rotation);
            model.AddComponent<RestaurantGuestAnimation>().Bind(body);
            guests.Add(id, body);
            if (announce) GuestAppeared?.Invoke(position);
            return body;
        }

        internal void Remove(int id)
        {
            if (!guests.Remove(id, out var guest) || guest == null) return;
            guest.gameObject.SetActive(false);
            Destroy(guest.gameObject);
        }

        private Vector2Int CellAt(Vector3 position) => grid.LocalToCell(grid.transform.InverseTransformPoint(position));

        private Vector3 DoorPoint(float lateral, float height, float depth) => door.position
            + Vector3.Cross(Vector3.up, doorForward) * lateral + Vector3.up * height + doorForward * depth;

        private static Vector3 Seat(RestaurantDiningTable table) => table.transform.TransformPoint(1.2f, 0, 0);
    }
}
