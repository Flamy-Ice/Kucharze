using UnityEngine;

namespace ModularMovement
{
    // Describes a wall centered on an edge, with its length along local X.
    [CreateAssetMenu(menuName = "Kucharze/Level Building/Wall")]
    public sealed class RestaurantWallDefinition : ScriptableObject
    {
        [SerializeField] private GameObject prefab;
        [SerializeField, Min(0.01f)] private float authoredLength = 2f;
        public GameObject Prefab => prefab;
        public float AuthoredLength => Mathf.Max(0.01f, authoredLength);
    }
}
