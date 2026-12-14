using System.Collections.Generic;
using UnityEngine;

namespace ModularMovement
{
    // Fits the room in perspective and leaves space below it for the restaurant clock.
    public static class RestaurantCameraFraming
    {
        public static float RequiredDistance(IReadOnlyList<Bounds> parts, Vector3 focus, Quaternion rotation,
            float fieldOfView, float aspect, Vector3 margin, out float verticalOffset)
        {
            float tangent = Mathf.Tan(Mathf.Clamp(fieldOfView, 10, 100) * Mathf.Deg2Rad * 0.5f);
            float side = tangent * Mathf.Max(0.1f, aspect) * 0.96f;
            float top = tangent * 0.94f;
            float bottom = tangent * 0.78f;
            Quaternion inverse = Quaternion.Inverse(rotation);
            float distance = 1;
            float lowestCenter = float.NegativeInfinity;
            float highestCenter = float.PositiveInfinity;
            foreach (Bounds part in parts)
            {
                Vector3 extents = part.extents + margin;
                Vector3 center = part.center - focus;
                for (int index = 0; index < 8; index++)
                {
                    Vector3 local = inverse * (center + new Vector3(
                        (index & 1) == 0 ? -extents.x : extents.x,
                        (index & 2) == 0 ? -extents.y : extents.y,
                        (index & 4) == 0 ? -extents.z : extents.z));
                    distance = Mathf.Max(distance, Mathf.Max(Mathf.Abs(local.x) / side, 0.5f) - local.z);
                    lowestCenter = Mathf.Max(lowestCenter, local.y - top * local.z);
                    highestCenter = Mathf.Min(highestCenter, local.y + bottom * local.z);
                }
            }
            if (parts.Count == 0) { verticalOffset = 0; return distance; }
            // Slide the camera along its up axis so the top and bottom can share the available height.
            distance = Mathf.Max(distance, (lowestCenter - highestCenter) / (top + bottom));
            verticalOffset = (lowestCenter - top * distance + highestCenter + bottom * distance) * 0.5f;
            return distance;
        }
    }
}
