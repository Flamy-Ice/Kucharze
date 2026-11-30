using UnityEngine;

namespace ModularMovement
{
    // Describes a floor prefab made to fill one square cell without gaps.
    [CreateAssetMenu(menuName = "Kucharze/Level Building/Floor")]
    public sealed class RestaurantFloorDefinition : ScriptableObject
    {
        [SerializeField] private GameObject prefab;
        [SerializeField, Min(0.01f), Tooltip("Width and depth of the prefab in meters before cell scaling.")]
        private float authoredCellSize = 2f;
        public GameObject Prefab => prefab;
        public float AuthoredCellSize => Mathf.Max(0.01f, authoredCellSize);
    }
}
