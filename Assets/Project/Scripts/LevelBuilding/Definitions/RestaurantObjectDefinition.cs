using UnityEngine;

namespace ModularMovement
{
    // Adds a new kind of furniture without changing the tile code.
    [CreateAssetMenu(menuName = "Kucharze/Level Building/Equipment")]
    public sealed class RestaurantObjectDefinition : ScriptableObject
    {
        [SerializeField] private GameObject prefab;
        public GameObject Prefab => prefab;
    }
}
