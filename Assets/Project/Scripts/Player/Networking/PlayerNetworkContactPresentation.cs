#if KUCHARZE_ONLINE
using Unity.Netcode;
using UnityEngine;

namespace ModularMovement
{
    // Keeps a predicted chef's visual correction on their side of the displayed player capsules.
    internal static class PlayerNetworkContactPresentation
    {
        internal static Vector3 LimitOffset(NetworkObject owner, CharacterController controller, Vector3 offset,
            Vector3 previousCenter)
        {
            Vector3 center = controller.transform.TransformPoint(controller.center);
            Vector2 start = Flat(center);
            Vector2 end = start + Flat(offset);
            Vector2 previous = Flat(previousCenter);
            foreach (var other in owner.NetworkManager.SpawnManager.SpawnedObjects.Values)
            {
                if (other == owner || !other.IsPlayerObject || !other.TryGetComponent(out CharacterController body)
                    || !body.enabled || !body.gameObject.activeInHierarchy) continue;

                Vector3 otherCenter = body.transform.TransformPoint(body.center);
                float verticalReach = (controller.height * Mathf.Abs(controller.transform.lossyScale.y)
                    + body.height * Mathf.Abs(body.transform.lossyScale.y)) * 0.5f;
                if (Mathf.Abs(center.y + offset.y - otherCenter.y) >= verticalReach) continue;

                float clearance = VisibleRadius(controller) + VisibleRadius(body);
                end = LimitAgainstPlayer(start, end, previous, Flat(otherCenter), clearance);
            }
            return new Vector3(end.x - start.x, offset.y, end.y - start.y);
        }

        private static Vector2 LimitAgainstPlayer(Vector2 start, Vector2 end, Vector2 previous, Vector2 target, float radius)
        {
            Vector2 separation = start - target;
            float outside = separation.sqrMagnitude - radius * radius;
            if (outside < 0f)
            {
                // A server checkpoint can briefly overlap the opponent's older displayed position.
                Vector2 side = previous - target;
                if (side.sqrMagnitude < 0.000001f) side = separation;
                if (side.sqrMagnitude < 0.000001f) side = Vector2.right;
                side.Normalize();
                return end + side * Mathf.Max(0f, radius - Vector2.Dot(end - target, side));
            }

            Vector2 travel = end - start;
            float length = travel.sqrMagnitude;
            float approach = Vector2.Dot(separation, travel);
            if (length < 0.000001f || approach >= 0f) return end;
            float discriminant = approach * approach - length * outside;
            if (discriminant <= 0f) return end;
            float contact = (-approach - Mathf.Sqrt(discriminant)) / length;
            return contact < 1f ? start + travel * Mathf.Max(0f, contact) : end;
        }

        private static float VisibleRadius(CharacterController body)
        {
            Vector3 scale = body.transform.lossyScale;
            // Allow the same small skin overlap as the controller contact.
            return Mathf.Max(0f, body.radius - body.skinWidth) * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
        }

        private static Vector2 Flat(Vector3 value) => new Vector2(value.x, value.z);
    }
}
#endif
