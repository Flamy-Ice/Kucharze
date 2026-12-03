#if UNITY_EDITOR
using ModularMovement;
using UnityEditor;
using UnityEngine;

// Saves a movable carry point on each player's visual model, away from animated head bones.
public static class RestaurantCarryPointSetup
{
    public static void Prepare(RestaurantCarrier carrier)
    {
        if (carrier.CarryPoint != null) return;
        var rotation = carrier.GetComponent<PlayerRotation>();
        Transform visual = rotation != null ? rotation.ResolvedModel : null;
        if (visual == null) return;
        var point = visual.Find("CarryPoint");
        if (point == null)
        {
            point = new GameObject("CarryPoint").transform;
            point.SetParent(visual, false);
            var settings = new SerializedObject(carrier);
            Vector3 offset = settings.FindProperty("carryOffset").vector3Value;
            Quaternion facing = Quaternion.LookRotation(carrier.Facing, Vector3.up);
            point.SetPositionAndRotation(carrier.transform.position + facing * offset, facing);
        }
        RestaurantInteractionSetup.SetReference(carrier, "carryPoint", point);
    }
}
#endif
