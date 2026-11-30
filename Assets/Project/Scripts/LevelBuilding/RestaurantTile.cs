using UnityEngine;

namespace ModularMovement
{
    // Stores one cell's authoring choices; the editor saves its scenery in the scene.
    [DisallowMultipleComponent, AddComponentMenu("Kucharze/Level Building/Restaurant Tile")]
    public sealed class RestaurantTile : MonoBehaviour
    {
        [SerializeField] private Vector2Int cell;
        [SerializeField] private RestaurantFloorDefinition floor;
        [SerializeField, Tooltip("None means Empty: no equipment on this tile.")]
        private RestaurantObjectDefinition equipment;
        [SerializeField, Range(0, 3), Tooltip("Clockwise quarter turns around the Y axis.")]
        private int quarterTurns;
        [SerializeField, Tooltip("Equipment offset in tile-local meters, applied before its rotation.")]
        private Vector3 equipmentOffset;
        [SerializeField] private RestaurantWallDefinition north;
        [SerializeField] private RestaurantWallDefinition east;
        [SerializeField] private RestaurantWallDefinition south;
        [SerializeField] private RestaurantWallDefinition west;
        [SerializeField, HideInInspector] private Transform generatedVisuals;
        [SerializeField, HideInInspector] private Vector3 bakedLocalPosition;

        public RestaurantFloorDefinition Floor => floor;
        public RestaurantObjectDefinition Equipment => equipment;
        public int QuarterTurns => ((quarterTurns % 4) + 4) % 4;
        public Vector3 EquipmentOffset => equipmentOffset;
        public RestaurantGrid Grid => GetComponentInParent<RestaurantGrid>();
        public Vector2Int Cell => cell;
        public Vector3 BakedLocalPosition => bakedLocalPosition;
        public Transform GeneratedVisuals { get => generatedVisuals; set => generatedVisuals = value; }

        public void CommitCell(Vector2Int value)
        {
            cell = value;
            bakedLocalPosition = transform.localPosition;
        }

        public RestaurantWallDefinition Wall(RestaurantSide side) => side switch
        {
            RestaurantSide.North => north, RestaurantSide.East => east,
            RestaurantSide.South => south, _ => west
        };
    }
}
