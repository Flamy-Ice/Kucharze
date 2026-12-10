#if UNITY_EDITOR
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Bakes one full-height barrier per grid edge, independently of the visible wall model.
public static class RestaurantWallCollisionAuthoring
{
    public static void Apply(Transform wall, float length, bool undo)
    {
        var barrier = wall.GetComponent<BoxCollider>();
        if (barrier == null) barrier = undo ? Undo.AddComponent<BoxCollider>(wall.gameObject) : wall.gameObject.AddComponent<BoxCollider>();
        foreach (var collider in wall.GetComponentsInChildren<Collider>(true))
        {
            if (collider == barrier || !collider.enabled) continue;
            if (undo) Undo.RecordObject(collider, "Unify wall collision");
            collider.enabled = false;
            if (PrefabUtility.IsPartOfPrefabInstance(collider)) PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        }
        if (undo) Undo.RecordObject(barrier, "Unify wall collision");
        Vector3 scale = wall.localScale;
        barrier.size = new Vector3(length / Mathf.Abs(scale.x), RestaurantWallDefinition.CollisionHeight / Mathf.Abs(scale.y),
            RestaurantWallDefinition.CollisionThickness / Mathf.Abs(scale.z));
        barrier.center = new Vector3(0, RestaurantWallDefinition.CollisionHeight / (2 * scale.y), 0);
        barrier.enabled = true; barrier.isTrigger = false;
        if (PrefabUtility.IsPartOfPrefabInstance(barrier)) PrefabUtility.RecordPrefabInstancePropertyModifications(barrier);
    }
}
#endif
