using UnityEngine;

namespace ModularMovement
{
    // Describes an ingredient and its visible model without adding cooking rules.
    [CreateAssetMenu(menuName = "Kucharze/Restaurant/Ingredient")]
    public sealed class RestaurantItemDefinition : ScriptableObject
    {
        [SerializeField, Min(1)] private int identifier = 1;
        [SerializeField] private string displayName = "Raw Meat";
        [SerializeField] private GameObject visualPrefab;
        public int Identifier => identifier;
        public string DisplayName => displayName;
        public GameObject VisualPrefab => visualPrefab;
    }
}
