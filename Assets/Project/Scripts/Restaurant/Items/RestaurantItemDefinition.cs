using UnityEngine;

namespace ModularMovement
{
    public enum RestaurantPlateState { None, Clean, Dirty }
    // Describes an ingredient and its visible model without adding cooking rules.
    [CreateAssetMenu(menuName = "Kucharze/Restaurant/Ingredient")]
    public sealed class RestaurantItemDefinition : ScriptableObject
    {
        [SerializeField, Min(1)] private int identifier = 1;
        [SerializeField] private string displayName = "Raw Meat";
        [SerializeField] private GameObject visualPrefab;
        [SerializeField] private RestaurantPlateState plateState;
        public int Identifier => identifier;
        public string DisplayName => displayName;
        public GameObject VisualPrefab => visualPrefab;
        public RestaurantPlateState PlateState => plateState;
    }
}
