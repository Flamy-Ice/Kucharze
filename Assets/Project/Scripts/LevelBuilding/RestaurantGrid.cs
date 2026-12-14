using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Defines cell spacing and the room bounds used by the camera.
    [DisallowMultipleComponent, AddComponentMenu("Kucharze/Level Building/Restaurant Grid")]
    public sealed class RestaurantGrid : MonoBehaviour
    {
        [SerializeField, Min(0.25f), Tooltip("Cell width and depth in meters. Floors fill this exact size.")]
        private float cellSize = 2f;
        [SerializeField, Min(0.1f), Tooltip("Room height included when fitting the camera, in meters.")]
        private float framingHeight = 3f;
        [SerializeField, HideInInspector] private Transform generatedWalls;
        [SerializeField, HideInInspector] private string bakedSignature;

        public float CellSize => Mathf.Max(0.25f, cellSize);
        public Transform GeneratedWalls { get => generatedWalls; set => generatedWalls = value; }
        public string BakedSignature { get => bakedSignature; set => bakedSignature = value; }
        public Vector2Int LocalToCell(Vector3 position) => new Vector2Int(
            Mathf.RoundToInt(position.x / CellSize), Mathf.RoundToInt(position.z / CellSize));
        public Vector3 CellToLocal(Vector2Int cell) => new Vector3(cell.x * CellSize, 0, cell.y * CellSize);

        public Bounds GetWorldBounds() => GetWorldBounds(null);

        public Bounds GetWorldBounds(List<Bounds> framingParts)
        {
            framingParts?.Clear();
            var bounds = new Bounds(transform.position, Vector3.zero);
            bool found = false;
            foreach (RestaurantTile tile in GetComponentsInChildren<RestaurantTile>())
            {
                if (tile.Grid != this) continue;
                Vector3 center = CellToLocal(tile.Cell);
                var part = new Bounds();
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = transform.TransformPoint(center + new Vector3(
                        (corner & 1) == 0 ? -CellSize / 2 : CellSize / 2,
                        (corner & 2) == 0 ? -0.2f : Mathf.Max(0.1f, framingHeight),
                        (corner & 4) == 0 ? -CellSize / 2 : CellSize / 2));
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; }
                    else bounds.Encapsulate(point);
                    if (corner == 0) part = new Bounds(point, Vector3.zero);
                    else part.Encapsulate(point);
                }
                framingParts?.Add(part);
            }
            // Include decorative overhangs and walls as well as the playable floor.
            foreach (Renderer item in GetComponentsInChildren<Renderer>())
            {
                Bounds part = item.bounds;
                bounds.Encapsulate(part);
                framingParts?.Add(part);
            }
            return bounds;
        }
    }
}
