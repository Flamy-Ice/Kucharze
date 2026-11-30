using UnityEngine;

namespace ModularMovement
{
    // Finds a safe camera distance while leaving the same screen margins as the lobby.
    public static class RestaurantCameraFraming
    {
        public static float RequiredDistance(Bounds bounds, Vector3 focus, Quaternion rotation,
            float fieldOfView, float aspect, float padding)
        {
            float tangent = Mathf.Tan(Mathf.Clamp(fieldOfView, 10, 100) * Mathf.Deg2Rad * 0.5f);
            Quaternion inverse = Quaternion.Inverse(rotation);
            float distance = 1;
            bounds.Expand(Mathf.Max(0, padding) * 2);
            for (int index = 0; index < 8; index++)
            {
                Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3(
                    (index & 1) == 0 ? -1 : 1, (index & 2) == 0 ? -1 : 1, (index & 4) == 0 ? -1 : 1));
                Vector3 local = inverse * (corner - focus);
                distance = Mathf.Max(distance, Mathf.Abs(local.x) / (tangent * Mathf.Max(0.1f, aspect) * 0.98f) - local.z,
                    Mathf.Abs(local.y) / (tangent * (local.y >= 0 ? 0.78f : 0.80f)) - local.z);
            }
            return distance + 0.5f;
        }
    }
}
